#!/usr/bin/env python3
"""Draw our original full-colour 24px command icons; no external art."""
import struct
import zlib
from pathlib import Path
names = ['New','Open','Save','Rectangle','Circle','Extrude','Revolve','Hole','Fillet','Chamfer','Shell','Loft']
def png(name, index=0):
 pixels = [[(0,0,0,0) for x in range(24)] for y in range(24)]
 def poly(points, color):
  for y in range(24):
   for x in range(24):
    inside=False
    j=len(points)-1
    for i,(a,b) in enumerate(points):
     c,d=points[j]
     if (b>y)!=(d>y) and x < (c-a)*(y-b)/(d-b)+a: inside=not inside
     j=i
    if inside:pixels[y][x]=color+(255,)
 def box(x,y,w,h,c):poly([(x,y),(x+w,y),(x+w,y+h),(x,y+h)],c)
 def ellipse(cx,cy,rx,ry,c):
  for y in range(24):
   for x in range(24):
    if ((x-cx)/rx)**2+((y-cy)/ry)**2<=1:pixels[y][x]=c+(255,)
 blue=(35,87,164); light=(118,185,237); dark=(30,53,88)
 if name=='New':
  poly([(5,2),(15,2),(20,7),(20,22),(5,22)],dark)
  poly([(6,3),(14,3),(14,8),(19,8),(19,21),(6,21)],(245,248,255))
  poly([(15,3),(19,7),(15,7)],light)
  for y in (12,15,18):box(8,y,8,1,light)
 elif name=='Open':
  box(2,6,9,4,(178,119,23));box(2,9,19,12,(239,174,37))
  poly([(5,11),(23,11),(19,21),(2,21)],(255,211,77))
 elif name=='Save':
  box(3,2,18,20,blue);box(6,2,11,8,(208,225,244));box(13,3,3,6,dark)
  box(6,13,12,8,(245,248,255));box(8,15,8,1,light);box(8,18,8,1,light)
 elif name in ('Circle','Revolve'):
  ellipse(12,12,10,9,blue);ellipse(12,12,7,6,(190,228,248))
  if name=='Revolve':
   box(11,1,2,22,dark);poly([(13,3),(23,5),(18,12)],(238,149,28))
 elif name=='Rectangle':
  box(2,5,20,15,blue);box(4,7,16,11,(177,222,248))
 elif name in ('Fillet','Chamfer'):
  box(3,3,18,18,blue)
  if name=='Fillet':ellipse(20,4,10,10,(255,208,72))
  else:poly([(11,3),(21,3),(21,13)],(255,208,72))
 else:
  poly([(3,8),(14,3),(22,8),(22,19),(11,23),(3,18)],blue)
  poly([(3,8),(14,3),(22,8),(11,13)],light)
  poly([(3,8),(11,13),(11,23),(3,18)],(62,126,196))
  if name in ('Hole','Shell'):ellipse(13,8,6,3,dark)
  if name=='Shell':ellipse(13,7,4,1,(180,220,245))
  if name=='Extrude':
   box(11,6,4,11,(74,178,69));poly([(7,7),(13,0),(19,7)],(83,196,71))
  if name=='Loft':
   poly([(3,19),(7,5),(18,5),(22,19)],(132,196,231));ellipse(12,5,6,3,blue)
 rows=b''.join(b'\0'+bytes(v for pixel in row for v in pixel) for row in pixels)
 def chunk(t,b):return struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b)&0xffffffff)
 return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',24,24,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(rows))+chunk(b'IEND',b'')
if __name__=='__main__':
 target=Path('src/App/Art');target.mkdir(exist_ok=True)
 for i,name in enumerate(names):(target/(name+'.png')).write_bytes(png(name,i))
