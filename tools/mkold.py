#!/usr/bin/env python3
import struct,sys
from pathlib import Path
def convert(src,dst,version):
 b=bytearray(Path(src).read_bytes()); size={3:70,4:102}[version]; out=b[:72]; struct.pack_into('<h',out,4,version)
 for i in range(64):
  f=b[72+i*134:72+(i+1)*134]
  out+=f[:70] if version==3 else f[:78]+f[110:134]
 Path(dst).write_bytes(out)
if __name__=='__main__': convert(sys.argv[1],sys.argv[2],int(sys.argv[3]))
