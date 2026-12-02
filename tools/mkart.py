#!/usr/bin/env python3
"""Original 24px toolbar art, generated without external libraries."""
import struct,zlib
from pathlib import Path
names=['New','Open','Save','Rectangle','Circle','Extrude','Revolve','Hole','Fillet','Chamfer']
def png(name,index):
 rows=[]
 for y in range(24):
  row=bytearray()
  for x in range(24):
   border=(4<=x<=19 and y in (4,19)) or (4<=y<=19 and x in (4,19))
   fill=5<=x<=18 and 5<=y<=18
   if name in ('Circle','Hole','Revolve'):border=45<=(x-12)**2+(y-12)**2<=70;fill=(x-12)**2+(y-12)**2<45
   if border:color=(25,45,80,255)
   elif fill:color=(70+index*13,125+index*6,210-index*12,255)
   else:color=(0,0,0,0)
   row.extend(color)
  rows.append(b'\0'+row)
 def chunk(t,b):return struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b)&0xffffffff)
 return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',24,24,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(rows)))+chunk(b'IEND',b'')
if __name__=='__main__':
 target=Path('src/App/Art');target.mkdir(exist_ok=True)
 for i,name in enumerate(names):(target/(name+'.png')).write_bytes(png(name,i))
