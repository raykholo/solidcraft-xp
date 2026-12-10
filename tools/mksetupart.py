"""Generate original wizard bitmaps and README sticker without dependencies."""
import math
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

def bmp(path, w, h, sticker=False):
    rows = bytearray()
    for y in reversed(range(h)):
        row = bytearray()
        for x in range(w):
            sky = (42, 107 + int(60*y/h), 214)
            hill = y > h*(.69 + .06*math.sin(x/w*5))
            color = (79,154,46) if hill else sky
            # Calvin: the scale, fixed jaw, slider, and eyes.
            if w*.20 < x < w*.34 and h*.16 < y < h*.76: color=(181,193,204)
            if w*.20 < x < w*.72 and h*.22 < y < h*.26: color=(181,193,204)
            if w*.20 < x < w*.64 and h*.43 < y < h*.48: color=(181,193,204)
            if w*.16 < x < w*.45 and h*.39 < y < h*.51: color=(207,215,221)
            if any((x-w*ex)**2+(y-h*.43)**2 < (w*.025)**2 for ex in (.25,.37)): color=(20,35,60)
            if w*.21 < x < w*.32 and int(y*2)%12 == 0: color=(40,50,60)
            if sticker and (x<5 or y<5 or x>w-6 or y>h-6): color=(231,162,36)
            row.extend(bytes(reversed(color)))
        rows.extend(row + bytes((-len(row))%4))
    header = b'BM'+struct.pack('<IHHI',54+len(rows),0,0,54)
    header += struct.pack('<IiiHHIIiiII',40,w,h,1,24,0,len(rows),2835,2835,0,0)
    path.write_bytes(header+rows)

if __name__ == '__main__':
    bmp(ROOT/'setup/wizard.bmp',164,314)
    bmp(ROOT/'setup/wizard-small.bmp',55,55)
    bmp(ROOT/'docs/README-sticker/sticker.bmp',400,180,True)
    (ROOT/'docs/README-sticker/key.txt').write_text('SolidCraft XP Professional\nBQ2XP-FMTKY-RT3DC-PW7GX-9HV4J\n')

    (ROOT/'docs/README-sticker/sticker.svg').write_text('''<svg xmlns="http://www.w3.org/2000/svg" width="580" height="180" viewBox="0 0 580 180">
<rect x="2" y="2" width="576" height="176" rx="12" fill="#fff4cd" stroke="#c49224" stroke-width="4"/>
<path d="M35 30h14v120H35zM35 40h70v9H35zM30 80h55v14H30z" fill="#aab9c8" stroke="#31455d"/>
<circle cx="43" cy="84" r="3"/><circle cx="55" cy="84" r="3"/>
<g font-family="sans-serif" fill="#0a246a"><text x="125" y="45" font-size="26" font-weight="bold">SolidCraft XP Professional</text>
<text x="125" y="77" font-size="16">Certificate of extra parts</text>
<text x="125" y="130" font-size="22" font-family="monospace">BQ2XP-FMTKY-RT3DC-PW7GX-9HV4J</text>
<text x="125" y="160" font-size="13">Keep this key. Or read the source.</text></g></svg>''', encoding='utf-8')
