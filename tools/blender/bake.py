"""Bake contact shading and export pivot-local BMV1 meshes."""
import gzip
import struct
from math import pi, sqrt, cos, sin
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from model import ROOT, parts
from paint import palette, uv, atlas


# The building is cut in pieces, so that each one is lit by its own few lamps. They still shade each other.
ROOMS=('Room','Corridor','Alcove')
HOUSE=ROOMS+('Exit','Lamps','ShameTube','Paper','Sign')


def unit(a):
    return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-20)


def crosses(p,t):
    a,b,c=p[t].transpose(1,0,2)
    return np.cross(b-a,c-a)


def normals(p,t):
    face=unit(crosses(p,t))
    smooth=np.zeros_like(p)
    for i in range(3):
        a,b,c=p[np.roll(t,-i,axis=1)].transpose(1,0,2)
        w=np.arccos(np.clip((unit(b-a)*unit(c-a)).sum(axis=1),-1,1))
        np.add.at(smooth,t[:,i],face*w[:,None])
    return face,unit(smooth)


def tree(parts):
    points,triangles=[],[]
    for name,p,faces in parts:
        triangles.extend(tuple(i+len(points) for i in t) for t,_,_ in faces)
        points.extend(p.tolist())
    return BVHTree.FromPolygons(points,triangles,all_triangles=True)


def occlusion(bvh,p,n,span):
    p,n=Vector(p),Vector(n)
    x=n.orthogonal().normalized()
    y=n.cross(x)
    total=0.
    for i in range(14):
        a=i*pi*(3-sqrt(5))
        r=sqrt((i+.5)/14)
        v=(x*cos(a)+y*sin(a))*r+n*sqrt(1-r*r)
        d=bvh.ray_cast(p+n*(span*.004),v,span)[3]
        if d is not None: total+=1-d/span
    return total/14


def unity(a):
    return a[0],a[2],a[1]



def encode(name,items,bvh,span):
    lookup,rows,indices={},[],[]
    for _,p,faces in items:
        t=np.array([tri for tri,_,_ in faces])
        f,n=normals(p,t)
        assert np.min(np.linalg.norm(crosses(p,t),axis=1))>1.e-11,(name,p[:4])
        ao={}
        for j,(tri,col,tex) in enumerate(faces):
            ids=[]
            for k,(u,v) in zip(tri,tex):
                a=n[k]
                if a@f[j]<.63 or (len(p)==8 and len(t)==12): a=f[j]
                if col in palette:
                    token=(k,tuple(a))
                    if token not in ao: ao[token]=occlusion(bvh,p[k],a,span)
                    dirt=max(0,1-p[k,2]/(span*1.1))
                    u=.5+.36*sin(p[k]@[14,27,6])
                    light=.104*a[2]+.043*a[1]
                    if name.startswith(ROOMS):
                        from hall import LAMPS,TUBES,CORRIDOR
                        for x,y in LAMPS+TUBES+CORRIDOR:
                            ray=np.array([x,y,2.4 if (x,y) in TUBES else 2.92])-p[k]
                            light+=.17*max(0,a@ray)/(1+ray@ray)**1.5
                    v=np.clip(.92*ao[token]+.21*dirt+.134-light,0,1)
                    if col=='lamp': u,v=.5,.075
                st=uv(col,u,v)
                def row(position,normal):
                    return struct.pack('<8f',*unity(position),*unity(normal),*st)
                key=row(p[k],a)
                if key not in lookup:
                    lookup[key]=len(rows)
                    rows.append(key)
                ids.append(lookup[key])
            indices.extend((ids[0],ids[2],ids[1]))
    key=name.encode()
    print(name,len(rows),len(indices)//3,flush=True)
    return struct.pack('<i',len(key))+key+struct.pack('<ii',len(rows),len(indices))+b''.join(rows)+np.array(indices,'<i4').tobytes()


def bake():
    import awards
    awards.build()
    import hall
    hall.build()
    import entrance
    entrance.build()
    whole=tree([p for p in parts if p[0].startswith(HOUSE)])
    chunks=[]
    for name in dict.fromkeys(k for k,_,_ in parts):
        items=[p for p in parts if p[0]==name]
        bvh=whole if name.startswith(HOUSE) else tree(items)
        span=.53 if name.startswith(ROOMS) else .065 if name in awards.IDS else .16
        chunks.append(encode(name,items,bvh,span))
    mesh=b'BMV1'+struct.pack('<i',len(chunks))+b''.join(chunks)
    rgb=b'BMA1'+struct.pack('<i',2048)+atlas()[::-1].tobytes()
    out=ROOT/'assets'
    out.mkdir(exist_ok=True)
    for key,data in [('mesh',mesh),('atlas',rgb)]:
        (out/f'room_{key}.bin.gz').write_bytes(gzip.compress(data,mtime=0,compresslevel=6))
    picture()


def picture():
    """The atlas the mod ships, half the size of the exact one the tools work with."""
    from PIL import Image
    raw=gzip.decompress((ROOT/'assets/room_atlas.bin.gz').read_bytes())
    Image.fromarray(np.frombuffer(raw[8:],'u1').reshape(2048,2048,3)[::-1]).save(ROOT/'assets/room_atlas.jpg',quality=97,subsampling=0)


if __name__=='__main__': bake()
