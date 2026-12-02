"""Small, deterministic ISO 9660 level 1/Joliet writer. No external tools."""
import argparse
import re
import struct
from pathlib import Path

SECTOR = 2048

def both(n, size=4):
    return n.to_bytes(size, 'little') + n.to_bytes(size, 'big')

def record(name, sector, size, directory=False):
    n = 33 + len(name) + (len(name) % 2 == 0)
    return (bytes([n, 0]) + both(sector) + both(size) + bytes([102, 12, 2, 0, 0, 0, 0])
            + bytes([2 if directory else 0, 0, 0]) + both(1, 2) + bytes([len(name)])
            + name + bytes(n - 33 - len(name)))

def packed(records):
    data = bytearray()
    for r in records:
        if len(data) % SECTOR + len(r) > SECTOR:
            data.extend(bytes(SECTOR - len(data) % SECTOR))
        data.extend(r)
    return bytes(data) + bytes((-len(data)) % SECTOR)

def write_iso(source, output, label='SCXP_PRO'):
    source, output = Path(source), Path(output)
    if not source.is_dir():
        raise ValueError('source must be a directory')
    if source.resolve() in output.resolve().parents:
        raise ValueError('output must be outside source')
    dirs = [source]
    for d in dirs:
        dirs.extend(sorted((p for p in d.iterdir() if p.is_dir()), key=lambda p: p.name))
    files = [p for d in dirs for p in sorted(d.iterdir()) if p.is_file()]
    nodes = dirs + files
    names = [{source: b'\0'}, {source: b'\0'}]
    for d in dirs:
        used = set()
        for p in sorted(d.iterdir()):
            if p.is_symlink():
                raise ValueError('symlinks are not supported')
            if not (p.is_file() or p.is_dir()):
                raise ValueError('not a regular file: ' + str(p))
            clean = lambda s: re.sub('[^A-Z0-9_]', '_', s.upper())
            stem = clean(p.name if p.is_dir() else p.stem) or '_'
            ext = '' if p.is_dir() else clean(p.suffix[1:])[:3]
            candidate = stem[:8] + ('.' + ext if ext else '')
            i = 1
            while candidate in used:
                suffix = str(i)
                candidate = stem[:8-len(suffix)] + suffix + ('.' + ext if ext else '')
                i += 1
            used.add(candidate)
            names[0][p] = (candidate + ('' if p.is_dir() else ';1')).encode('ascii')
            if len(p.name.encode('utf-16-be')) > 128:
                raise ValueError('Joliet name exceeds 64 UTF-16 units')
            names[1][p] = p.name.encode('utf-16-be')
    lengths = {}
    for tree in range(2):
        for d in dirs:
            lengths[tree, d] = len(packed([record(b'\0',0,0), record(b'\1',0,0)] +
                [record(names[tree][p],0,0,p.is_dir()) for p in sorted(d.iterdir())]))
    cursor = 19
    extents = {}
    for tree in range(2):
        for d in dirs:
            extents[tree,d] = cursor
            cursor += lengths[tree,d] // SECTOR
    def path_table(tree, endian):
        result = b''
        for d in dirs:
            name = names[tree][d]
            parent = 1 if d == source else dirs.index(d.parent) + 1
            result += (bytes([len(name),0]) + extents[tree,d].to_bytes(4,endian)
                       + parent.to_bytes(2,endian) + name + bytes(len(name)%2))
        return result
    tables = {}
    for tree in range(2):
        for endian in ('little','big'):
            data = path_table(tree,endian)
            tables[tree,endian] = (cursor,data)
            cursor += (len(data)+2047)//2048
    for p in files:
        extents[p] = cursor
        cursor += (p.stat().st_size+2047)//2048
    image = bytearray(cursor*SECTOR)
    for tree in range(2):
        vd = bytearray(SECTOR)
        vd[:7] = bytes([1 if tree == 0 else 2])+b'CD001\1'
        encoding = 'ascii' if tree == 0 else 'utf-16-be'
        vd[8:40] = 'SOLIDCRAFT'.encode(encoding).ljust(32, b' ' if tree == 0 else b'\0')
        vd[40:72] = label.encode(encoding)[:32].ljust(32, b' ' if tree == 0 else b'\0')
        vd[80:88] = both(cursor)
        if tree: vd[88:91] = b'%/E'
        vd[120:128] = both(1,2)*2
        vd[128:132] = both(SECTOR,2)
        vd[132:140] = both(len(tables[tree,'little'][1]))
        vd[140:144] = struct.pack('<I',tables[tree,'little'][0])
        vd[148:152] = struct.pack('>I',tables[tree,'big'][0])
        vd[156:190] = record(b'\0',extents[tree,source],lengths[tree,source],True)
        for offset in (813, 830, 847, 864):
            vd[offset:offset+17] = b'0000000000000000\0'
        vd[881] = 1
        image[(16+tree)*SECTOR:(17+tree)*SECTOR] = vd
        for d in dirs:
            parent = source if d == source else d.parent
            rs = [record(b'\0',extents[tree,d],lengths[tree,d],True),
                  record(b'\1',extents[tree,parent],lengths[tree,parent],True)]
            for p in sorted(d.iterdir(), key=lambda p: names[tree][p]):
                rs.append(record(names[tree][p], extents[tree,p] if p.is_dir() else extents[p],
                                 lengths[tree,p] if p.is_dir() else p.stat().st_size,p.is_dir()))
            start = extents[tree,d]*SECTOR
            image[start:start+lengths[tree,d]] = packed(rs)
        for endian in ('little','big'):
            sector,data = tables[tree,endian]
            image[sector*SECTOR:sector*SECTOR+len(data)] = data
    image[18*SECTOR:18*SECTOR+7] = b'\xffCD001\1'
    for p in files:
        data = p.read_bytes()
        image[extents[p]*SECTOR:extents[p]*SECTOR+len(data)] = data
    if len(image) > 650*1024*1024:
        raise ValueError('CD exceeds 650 MB')
    output.write_bytes(image)

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source'); parser.add_argument('output')
    parser.add_argument('--label', default='SCXP_PRO')
    args = parser.parse_args()
    write_iso(args.source,args.output,args.label)
