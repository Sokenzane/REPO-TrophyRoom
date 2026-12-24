"""Metre-scale profile cages and sweeps. Local front +Y, up +Z."""
from pathlib import Path
from math import *
from contextlib import contextmanager
import numpy as np
import bpy
from mathutils import Vector, Matrix
from mathutils.geometry import tessellate_polygon

ROOT=Path(__file__).resolve().parents[2]
parts=[]
matrix=Matrix.Identity(4)
X=(1,0,0)
Y=(0,1,0)
Z=(0,0,1)


def node(name):
    global group
    group=name


@contextmanager
def at(p=(0,0,0),angle=0,axis=Z,scale=(1,1,1)):
    global matrix
    prev=matrix
    matrix=prev@Matrix.Translation(p)@Matrix.Rotation(radians(angle),4,axis)@Matrix.Diagonal((*scale,1))
    try: yield
    finally: matrix=prev


def mesh(vertices,faces):
    v=np.asarray(vertices,float)@np.array(matrix)[:3,:3].T+np.array(matrix)[:3,3]
    parts.append((group,v,faces))


def grid(nx,ny,point,paint,reverse=False):
    vs,fs,index=[],[],{}
    def vertex(i,j):
        p=tuple(round(float(x),8) for x in point(i,j))
        if p not in index:
            index[p]=len(vs)
            vs.append(p)
        return index[p]
    ids=[[vertex(i,j) for i in range(nx+1)] for j in range(ny+1)]
    for j in range(ny):
        for i in range(nx):
            col=paint if isinstance(paint,str) else paint(j,i)
            for corners in [[(0,0),(1,0),(1,1)],[(0,0),(1,1),(0,1)]]:
                if reverse: corners.reverse()
                tri=tuple(ids[j+b][i+a] for a,b in corners)
                if len(set(tri))<3: continue
                tex=[((i+a)/nx,1-(j+b)/ny) for a,b in corners]
                fs.append((tri,col,tex))
    mesh(vs,fs)


def loft(p,profile,c,n=12,ex=1,warp=None,phase=0):
    """Profile rows are radius, height, optional depth. Zero radii close to fans."""
    def point(i,j):
        r,z,*d=profile[j]
        a=tau*i/n+phase
        def power(t): return copysign(abs(t)**ex,t) if abs(t)>1e-8 else 0
        q=(power(cos(a))*r,power(sin(a))*(d[0] if d else r),z)
        return np.add(p,warp(a,*q) if warp else q)
    grid(n,len(profile)-1,point,c if isinstance(c,str) else lambda j,i:c[j])


def cyl(p,r,h,c,n=12,b=0):
    profile=[(0,-h/2),(r-b,-h/2)]
    if b: profile.extend([(r,b-h/2),(r,h/2-b)])
    profile.extend([(r-b,h/2),(0,h/2)])
    loft(p,profile,c,n)


def ball(p,r,c,n=10,m=5):
    with at(p,scale=(r,r,r) if np.isscalar(r) else r):
        loft((0,0,0),[(sin(pi*j/m),-cos(pi*j/m)) for j in range(m+1)],c,n)


def tube(path,r,c,n=7,axis=None,closed=False):
    pts=np.array(path,float)
    t=np.roll(pts,-1,axis=0)-np.roll(pts,1,axis=0)
    if not closed: t[0],t[-1]=pts[1]-pts[0],pts[-1]-pts[-2]
    if axis is None: axis=Vector(t[0]).orthogonal()
    v=np.cross(t,axis)
    v/=np.linalg.norm(v,axis=1)[:,None]
    u=np.cross(v,t)
    u/=np.linalg.norm(u,axis=1)[:,None]
    def point(i,j):
        j%=len(path)
        a=tau*i/n
        return pts[j]+(r if np.isscalar(r) else r[j])*(u[j]*cos(a)+v[j]*sin(a))
    grid(n,len(path)-int(not closed),point,c)


def rod(a,b,r,c,n=8):
    d=Vector(b)-Vector(a)
    with at((Vector(a)+Vector(b))*.5,degrees(Vector(Z).angle(d)),Vector(Z).cross(d) if d.xy.length else X):
        cyl((0,0,0),r,d.length,c,n)


def wheel(p,r,h,c,n=12,b=0):
    with at(p,-90,X): cyl((0,0,0),r,h,c,n,b)


def rect(p,d,c,b=0):
    x,y,z=p
    w,l,h=[s/2 for s in d]
    if b:
        b=min(b,min(w,l,h)*.95)
        # Chamfer all twelve edges with a cut-corner ring and bevelled shoulders.
        def point(i,j):
            corner=j in (1,4)
            r=b if corner else 0
            k=0 if corner else b
            a,f=[(w-r,l-r-k),(w-r-k,l-r),(-w+r+k,l-r),(-w+r,l-r-k),
                 (-w+r,-l+r+k),(-w+r+k,-l+r),(w-r-k,-l+r),(w-r,-l+r+k)][i%8]
            if j in (0,5): a=f=0
            return x+a,y+f,z+[-h,-h,b-h,h-b,h,h][j]
        grid(8,5,point,c)
    else:
        vs=[(x+w*i,y+l*j,z+h*k) for k in (-1,1) for i,j in [(1,1),(-1,1),(-1,-1),(1,-1)]]
        faces=[]
        for a,b,e,f in [(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)]:
            for t in ((a,b,e),(a,e,f)): faces.append((t,c,[(0,1),(1,1),(1,0)]))
        mesh(vs,faces)


def cut(path,y,depth,c):
    """Extrude a concave outline in the XZ plane, for reliefs and cut metal."""
    path=list(path)
    if sum(a*d-b*e for (a,b),(e,d) in zip(path,path[1:]+path[:1]))<0: path.reverse()
    n=len(path)
    vs=[(x,y+s*depth/2,z) for s in (-1,1) for x,z in path]
    fs=[]
    def add(t): fs.append((tuple(t),c,[(0,1),(0,0),(1,0)]))
    for t in tessellate_polygon([[Vector((x,z,0)) for x,z in path]]):
        a,b,d=t
        add((a,b,d))
        add((n+d,n+b,n+a))
    for i in range(n):
        j=(i+1)%n
        add((i,i+n,j+n))
        add((i,j+n,j))
    mesh(vs,fs)


def panel(x,y,z,w,h,col,n=1,m=1,bow=None):
    grid(n,m,lambda i,j:(x-w*(i/n-.5),y+(bow(i/n,j/m) if bow else 0),z+h*(j/m-.5)),col)


def floor(x,y,z,w,d,col):
    grid(1,1,lambda i,j:(x+w*(i-.5),y+d*(j-.5),z),col)


def star(p,r,c,depth=.014):
    x,y,z=p
    cut([(x+r*sin(pi*i/5)*(.48 if i%2 else 1),z+r*cos(pi*i/5)*(.48 if i%2 else 1))
         for i in range(10)],y,depth,c)

