"""Bake only the awards or loose props (ClearBox...) named on the command line and add them to the shipped mesh: python bake_some.py good_boy ...
Everything else in the file stays as it is, so nothing drawn with Windows fonts has to be baked again."""
import gzip
import struct
import sys
import awards
import bake
import hall
from model import ROOT, parts

names=sys.argv[1:]
awards.build()
if set(names)-set(awards.IDS):
    hall.clear_box()
    hall.layout()
path=ROOT/'assets/room_mesh.bin.gz'
data=gzip.decompress(path.read_bytes())
count,=struct.unpack_from('<i',data,4)
at=8
kept=[]
for _ in range(count):
    begin=at
    size,=struct.unpack_from('<i',data,at)
    name=data[at+4:at+4+size].decode()
    at+=4+size
    n,k=struct.unpack_from('<ii',data,at)
    at+=8+n*32+k*4
    if name not in names: kept.append(data[begin:at])
for name in names:
    items=[p for p in parts if p[0]==name]
    kept.append(bake.encode(name,items,bake.tree(items),.065 if name in awards.IDS else .16))
path.write_bytes(gzip.compress(b'BMV1'+struct.pack('<i',len(kept))+b''.join(kept),mtime=0,compresslevel=6))
hall.places()
