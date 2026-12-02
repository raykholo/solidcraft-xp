"""Read both directory trees independently, including sector-boundary records."""
import struct
import tempfile
import unittest
from pathlib import Path
from mkiso import write_iso

class IsoTest(unittest.TestCase):
    def test_readback(self):
        scratch = Path(__file__).resolve().parents[1] / '.lane'
        with tempfile.TemporaryDirectory(dir=scratch) as tmp:
            root = Path(tmp)/'cd'; root.mkdir()
            expected = {'SETUP.EXE': b'abc'*900, 'empty': b'', 'SAMPLES/Long part name.scxp': b'part',
                        'SAMPLES/Long part next.scxp': b'other', 'EXTRAS/TOUR.EXE': b'tour'}
            expected.update({f'file{i:03}.txt': str(i).encode() for i in range(90)})
            for name, data in expected.items():
                p = root/name; p.parent.mkdir(exist_ok=True); p.write_bytes(data)
            out = Path(tmp)/'test.iso'; write_iso(root,out)
            image = out.read_bytes()
            self.assertEqual(len(image)%2048,0)
            self.assertEqual(image[0x8001:0x8006],b'CD001')
            for tree in range(2):
                found = {}
                def walk(rec, prefix=''):
                    sector,size = struct.unpack_from('<I',rec,2)[0],struct.unpack_from('<I',rec,10)[0]
                    data = image[sector*2048:sector*2048+size]; pos=0
                    while pos < len(data):
                        n=data[pos]
                        if not n: pos=(pos//2048+1)*2048; continue
                        r=data[pos:pos+n]; pos+=n
                        name=r[33:33+r[32]]
                        if name in (b'\0',b'\1'): continue
                        name=name.decode('utf-16-be' if tree else 'ascii').removesuffix(';1')
                        if r[25]&2: walk(r,prefix+name+'/')
                        else:
                            s,l=struct.unpack_from('<I',r,2)[0],struct.unpack_from('<I',r,10)[0]
                            found[prefix+name]=image[s*2048:s*2048+l]
                start=(16+tree)*2048
                walk(image[start+156:start+190])
                self.assertEqual(len(found),len(expected))
                self.assertEqual(sorted(found.values()),sorted(expected.values()))
                if tree: self.assertEqual(found,expected)
            write_iso(root,Path(tmp)/'again.iso')
            self.assertEqual(image,(Path(tmp)/'again.iso').read_bytes())

if __name__ == '__main__': unittest.main()
