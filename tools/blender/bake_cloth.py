"""Pack the simulated sheet: quantised positions, a shade per vertex and side, and three lists of triangles.

Run cloth.py first. BMC1: vertices, frames, frames per second, origin and size of the box, triangle lists (moving, at rest,
on the floor), then per frame positions as differences with the frame before, and shades.
"""
import gzip
import struct
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
from bake import ROOT, normals, occlusion
from paint import uv
from mathutils import Vector
from mathutils.bvhtree import BVHTree

FPS=30
LAST=66
EVERY=3


def weave(n):
    q=np.arange((n+1)**2).reshape(n+1,n+1)
    a,b,c,d=q[:-1,:-1],q[:-1,1:],q[1:,1:],q[1:,:-1]
    even=(np.add.outer(range(n),range(n))%2==0)[...,None]
    one=np.where(even,np.stack([a,b,c],-1),np.stack([a,b,d],-1))
    two=np.where(even,np.stack([a,c,d],-1),np.stack([b,c,d],-1))
    return np.concatenate([one.reshape(-1,3),two.reshape(-1,3)])


def shade(job):
    p,t=job
    tree=BVHTree.FromPolygons(p.tolist(),t.tolist(),all_triangles=True)
    n=normals(p,t)[1]
    return np.array([[occlusion(tree,a,s*b,.2) for a,b in zip(p,n)] for s in (1,-1)])


def seen(p,t):
    """Sides of triangles that somebody standing around the heap can see."""
    tree=BVHTree.FromPolygons(p.tolist(),t.tolist(),all_triangles=True)
    face=normals(p,t)[0]
    ways=[Vector((np.cos(a)*np.sin(h),np.sin(a)*np.sin(h),np.cos(h))) for h in (.25,.7,1.1,1.4) for a in np.arange(10)*.6283]
    corners=p[t]
    out=[]
    for s in (1,-1):
        keep=np.zeros(len(t),bool)
        for i,(c,n) in enumerate(zip(corners,s*face)):
            spots=[c.mean(0)]+[.8*q+.2*c.mean(0) for q in c]
            nv=Vector(n)
            keep[i]=any(w@nv>.02 and tree.ray_cast(Vector(o)+nv*.0015,w)[3] is None for o in spots for w in ways)
        out.append(keep)
    return out


def bake(path):
    data=np.load(path)
    n=int(data['n'])
    frames=data['frames'][:LAST+1]
    flat=data['flat']
    t=weave(n)
    keys=list(range(0,LAST+1,EVERY))
    with ProcessPoolExecutor(4) as pool:
        some=np.array(list(pool.map(shade,[(frames[k],t) for k in keys])))
    dark=np.empty((LAST+1,2,len(flat)))
    for i in range(LAST+1):
        k,f=divmod(i,EVERY)
        dark[i]=some[k] if not f else some[k]*(1-f/EVERY)+some[k+1]*(f/EVERY)
    ids=np.arange(len(flat))
    row,col=np.divmod(ids,n+1)
    hem=np.minimum(np.minimum(row,n-row),np.minimum(col,n-col))==0
    dark=np.clip(.10+1.05*dark+.22*hem+.05*np.array([0,1])[None,:,None],0,1)

    m=len(flat)
    back=t[:,::-1]+m
    low=(frames[0][:,2]<.10)[t].any(axis=1)
    top,under=seen(frames[LAST],t)
    lists=[np.vstack([t,back]),np.vstack([t,back[low]]),np.vstack([t[top],back[under]])]
    print('triangles: moving, rest, floor',[len(x) for x in lists])
    lo,hi=frames.min(axis=(0,1)),frames.max(axis=(0,1))
    q=np.round((frames-lo)/(hi-lo)*32767).astype('<i4')
    steps=np.diff(q,axis=0,prepend=0).astype('<i2')
    # Unity: X right, Y up, Z front, clockwise fronts.
    order=[0,2,1]
    out=b'BMC1'+struct.pack('<3i',m,LAST+1,FPS)+np.array([*lo[order],*(hi-lo)[order]],'<f4').tobytes()
    x=.5+.36*np.sin(flat@[31,47])
    corner=[uv('linen',0,v) for v in (0,1)]
    side=[uv('linen',u,0)[0] for u in x]
    out+=struct.pack('<2f',corner[0][1],corner[1][1])+np.array(side,'<f4').tobytes()
    for l in lists: out+=struct.pack('<i',l.size)+l[:,order].astype('<u2').tobytes()
    out+=steps[:,:,order].transpose(0,2,1).tobytes()
    out+=np.diff(np.round(dark*255).astype(int),axis=0,prepend=0).astype('u1').tobytes()
    packed=gzip.compress(out,mtime=0,compresslevel=9)
    (ROOT/'assets/room_cloth.bin.gz').write_bytes(packed)
    print('bytes',len(packed),'last step, mm',1000*np.abs(frames[-1]-frames[-2]).max())


if __name__=='__main__': bake(sys.argv[1] if len(sys.argv)>1 else Path(__file__).with_name('cloth_sim.npz'))
