"""The poster: glued paper that lets go from the top right corner, rolls over itself and drops. Same solver as the sheets.

python paper.py writes assets/entrance_paper.bin.gz.
BMP1: cells per side, frames, frames per second, box, then positions as differences with the frame before.
"""
import gzip
import struct
from pathlib import Path
import numpy as np
import cloth as c

c.N=N=46
c.FLOOR=0.
c.THICK=.007
W,H,LOW=1.2,1.9,.25
FACE=.034
FIRST,LAST,FPS=5,83,30


def simulate():
    a=np.linspace(0,1,N+1)
    v,u=[q.ravel() for q in np.meshgrid(a,a,indexing='ij')]
    # Seen from the shop, right is -x.
    x=np.column_stack([W/2-u*W,np.full(len(u),.012),LOW+v*H])
    speed=np.zeros_like(x)
    ids=np.array([(i//(N+1),i%(N+1)) for i in range(len(x))])
    ab,kind,length=c.links(np.column_stack([u*W,v*H]))
    stiff=np.array([1e-10,1e-8,4e-8,1e-8])
    lo,hi=np.array([[-4,-2,-.1]],float),np.array([[4,.004,4]],float)
    floor=np.array([[0,0,1,0.]])
    # When the glue lets go, from the top right corner to the bottom left one.
    d=.74*(1-v)+.26*(1-u)
    d=np.clip(d+(.035*np.sin(9*u+2)+.03*np.sin(13*v+5*u))*(d>.05),0,1)
    free=.18+1.25*(1-(1-d)**1.45)
    w=np.zeros(len(x))
    frames=[]
    for k in range(int((LAST+1)/FPS/c.STEP)+2):
        t=k*c.STEP
        if k%round(1/FPS/c.STEP)==0: frames.append(x.copy())
        new=(free<=t)&(w==0)
        w[new]=1
        speed[new]+=(.10,.55,0)
        if k%6==0: near=c.near(x,ids,.02)
        c.step(x,speed,w,ab,kind,length,floor,lo,hi,stiff,c.STEP,1.1 if t<2.4 else 5.,(.15,.7),False,near)
    return np.array(frames)[FIRST:LAST+1]


def pack(frames):
    frames=frames+(0,FACE-.012,0)
    lo,hi=frames.min(axis=(0,1)),frames.max(axis=(0,1))
    q=np.round((frames-lo)/(hi-lo)*32767).astype('<i4')
    steps=np.diff(q,axis=0,prepend=0).astype('<i2')
    order=[0,2,1]
    out=b'BMP1'+struct.pack('<3i',N,len(frames),FPS)+np.array([*lo[order],*(hi-lo)[order]],'<f4').tobytes()+steps[:,:,order].transpose(0,2,1).tobytes()
    data=gzip.compress(out,mtime=0,compresslevel=9)
    (Path(__file__).resolve().parents[2]/'assets/entrance_paper.bin.gz').write_bytes(data)
    print(len(frames),'frames,',len(data),'bytes, box',lo.round(2),hi.round(2),'last step, mm',1000*np.abs(frames[-1]-frames[-2]).max())


if __name__=='__main__': pack(simulate())
