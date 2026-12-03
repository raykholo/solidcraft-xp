#!/usr/bin/env python3
"""Check the single-shape VRML 97 mesh emitted by SolidCraft XP."""
import re
import sys
from pathlib import Path


def check(path):
    text = Path(path).read_text(encoding='ascii')
    if not text.startswith('#VRML V2.0 utf8\n'):
        raise ValueError('VRML 97 header required')
    text = re.sub(r'#[^\n]*', '', text)
    def values(name):
        match = re.search(r'\b' + name + r'\s*\[([^\]]*)\]', text)
        if match is None:
            raise ValueError('missing ' + name)
        return match[1].replace(',', ' ').split()
    points = [float(x) for x in values('point')]
    indices = [int(x) for x in values('coordIndex')]
    normals = [float(x) for x in values('vector')]
    if len(points) % 3 or len(indices) % 4:
        raise ValueError('incomplete point or triangle')
    for pos in range(0, len(indices), 4):
        if indices[pos+3] != -1 or any(i < 0 or i >= len(points)//3 for i in indices[pos:pos+3]):
            raise ValueError('invalid triangle index')
    if len(normals) != len(indices)//4*3:
        raise ValueError('one normal required per facet')
    for required in ['normalPerVertex FALSE', 'solid TRUE', 'Viewpoint', 'NavigationInfo', 'Appearance', 'Material']:
        if required not in text:
            raise ValueError('missing ' + required)
    print(f'{len(points)//3} points, {len(indices)//4} triangles: OK')
    return len(points)//3, len(indices)//4


if __name__ == '__main__':
    try:
        check(sys.argv[1])
    except (ValueError, IndexError, OSError) as exc:
        sys.exit(str(exc))
