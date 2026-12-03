#!/usr/bin/env python3
"""Independent decoder of the packed VB6 part record."""
import struct,json,sys
from pathlib import Path
def decode(path):
 b=Path(path).read_bytes(); magic=b[:4].decode(); version,count=struct.unpack_from('<h',b,4)[0],struct.unpack_from('<h',b,70)[0]
 size={3:70,4:102}.get(version,134)
 if magic not in ('SC98','SC2K') or not 3<=version<=7 or not 0<=count<=64 or len(b)!=72+64*size: raise ValueError('Invalid part')
 result={'file':Path(path).name,'title':b[6:70].decode('cp1252').rstrip(' \0'),'features':[]}
 for i in range(count):
  o=72+i*size; kind=struct.unpack_from('<h',b,o)[0]; name=b[o+2:o+26].decode('cp1252').rstrip(' \0'); x,y,z,p1,p2,ref,suppressed=struct.unpack_from('<5dhh',b,o+26)
  p3=struct.unpack_from('<d',b,o+70)[0] if version>=4 else 0
  result['features'].append(dict(kind=kind,name=name,p1=p1,p2=p2,p3=p3,ref=ref))
 return result
if __name__=='__main__':
 for path in sys.argv[1:]: print(json.dumps(decode(path),sort_keys=True))
