"""Read the exported BMV1 meshes back in model.py axes (front +Y, up +Z)."""
import gzip
import struct
from pathlib import Path
import numpy as np


def load(path=Path(__file__).resolve().parents[2]/'assets/room_mesh.bin.gz'):
    b=gzip.decompress(Path(path).read_bytes())
    o=8
    out={}
    for _ in range(struct.unpack_from('<i',b,4)[0]):
        l,=struct.unpack_from('<i',b,o)
        name=b[o+4:o+4+l].decode()
        o+=4+l
        n,k=struct.unpack_from('<ii',b,o)
        o+=8
        p=np.frombuffer(b,'<f4',n*8,o).reshape(-1,8)[:,[0,2,1]].astype(float)
        o+=n*32
        t=np.frombuffer(b,'<i4',k,o).reshape(-1,3)[:,[0,2,1]]
        o+=k*4
        out[name]=(p,t)
    return out
