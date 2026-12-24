"""Simulate the sheet once: drape it over every award, whip it off from the front hem, let it pile up on the floor.

Position-based cloth with stretch, shear, bend and self contact. Local axes match model.py: front +Y, up +Z, origin on the
stand's top. Needs numpy, scipy and numba. Writes cloth_sim.npz, which bake_cloth.py turns into the mod's asset.
"""
import sys
from pathlib import Path
import numpy as np
from numba import njit
from scipy.spatial import ConvexHull

N=44                       # cells per side
HALF=(.80,.765)            # half size of the cloth, metres
FLOOR=-1.08
FPS=30
STEP=1/60/16
THICK=.012
PULL,DOWN,TIME,AIR=.30,.90,.85,.8


def rest():
    a=np.linspace(-1,1,N+1)
    v,u=np.meshgrid(a,a,indexing='ij')
    top=np.maximum(abs(u),abs(v))
    e=3.2                  # soft corners
    norm=(abs(u)**e+abs(v)**e)**(1/e)
    k=np.where(top>0,top/np.maximum(norm,1e-9),1)
    return np.stack([u*k*HALF[0],v*k*HALF[1]],-1).reshape(-1,2)


def links(flat):
    at=lambda j,i:j*(N+1)+i
    out=[]
    for dj,di,kind in [(0,1,0),(1,0,0),(1,1,1),(1,-1,1),(0,2,2),(2,0,2)]:
        for j in range(N+1-dj):
            for i in range(max(0,-di),N+1-max(0,di)): out.append((at(j,i),at(j+dj,i+di),kind))
    out=np.array(out)
    out=out[np.random.default_rng(3).permutation(len(out))]
    return out[:,:2],out[:,2],np.linalg.norm(flat[out[:,0]]-flat[out[:,1]],axis=1)


@njit(cache=True)
def boxpush(p,lo,hi,r):
    """Nearest way out of a box grown by r; zero when outside."""
    best=1e9; ax=-1; s=0.
    for a in range(3):
        d=p[a]-(lo[a]-r)
        if d<=0: return -1,0.
        if d<best: best=d; ax=a; s=-1.
        d=(hi[a]+r)-p[a]
        if d<=0: return -1,0.
        if d<best: best=d; ax=a; s=1.
    return ax,s*best


@njit(cache=True)
def step(x,v,w,ab,kind,length,planes,lo,hi,comp,h,drag,mu,proxy,contacts):
    n=len(x); old=x.copy()
    for i in range(n):
        if w[i]==0: continue
        sp=np.sqrt((v[i]**2).sum())
        v[i,2]-=9.81*h
        v[i]*=max(0.,1-h*(drag*(1+sp)))
        x[i]+=v[i]*h
    for c in range(len(ab)):
        i,j=ab[c]; wi,wj=w[i],w[j]
        if wi+wj==0: continue
        d=x[i]-x[j]; l=np.sqrt((d*d).sum())+1e-12; k=kind[c]
        a=comp[k]
        if k>0 and l>length[c]: a=comp[3] if k==1 else 1e9
        if k==2 and l>length[c]: continue
        s=(l-length[c])/(wi+wj+a/h/h)/l
        x[i]-=wi*s*d; x[j]+=wj*s*d
    for c in range(len(contacts)):
        i,j=contacts[c]
        d=x[i]-x[j]; l=np.sqrt((d*d).sum())+1e-12
        if l<THICK and w[i]+w[j]>0:
            s=.5*(l-THICK)/l
            x[i]-=s*d; x[j]+=s*d
            dv=(x[i]-old[i])-(x[j]-old[j])
            x[i]-=.12*dv; x[j]+=.12*dv
    for i in range(n):
        if w[i]==0: continue
        nx=np.zeros(3); depth=0.
        if proxy:
            best=1e9;b=0
            for q in range(len(planes)):
                s=-(planes[q,0]*x[i,0]+planes[q,1]*x[i,1]+planes[q,2]*x[i,2]+planes[q,3])
                if s<best: best=s; b=q
                if best<0: break
            if best>0:
                x[i]+=planes[b,:3]*best; nx+=planes[b,:3]; depth+=best
        for b in range(len(lo)):
            ax,s=boxpush(x[i],lo[b],hi[b],.006)
            if ax>=0: x[i,ax]+=s; nx[ax]+=np.sign(s); depth+=abs(s)
        if x[i,2]<FLOOR+.008: depth+=FLOOR+.008-x[i,2]; x[i,2]=FLOOR+.008; nx[2]+=1
        if depth>0:
            nx/=np.sqrt((nx*nx).sum())+1e-12
            m=x[i]-old[i]; t=m-(m*nx).sum()*nx; l=np.sqrt((t*t).sum())+1e-12
            f=mu[1] if x[i,2]<FLOOR+.03 else mu[0]
            x[i]-=t*min(1.,(f*depth+f*2e-5)/l)
    for i in range(n): v[i]=(x[i]-old[i])/h


@njit(cache=True)
def near(x,ids,reach):
    """Pairs closer than reach that are not neighbours in the weave."""
    n=len(x); cell=reach; heads={}
    nxt=np.full(n,-1); out=[]
    for i in range(n):
        k=(int(np.floor(x[i,0]/cell)),int(np.floor(x[i,1]/cell)),int(np.floor(x[i,2]/cell)))
        for a in range(-1,2):
            for b in range(-1,2):
                for c in range(-1,2):
                    q=(k[0]+a,k[1]+b,k[2]+c)
                    if q in heads:
                        j=heads[q]
                        while j>=0:
                            if max(abs(ids[i,0]-ids[j,0]),abs(ids[i,1]-ids[j,1]))>1 and ((x[i]-x[j])**2).sum()<reach*reach: out.append((i,j))
                            j=nxt[j]
        if k in heads: nxt[i]=heads[k]
        heads[k]=i
    if len(out)==0: out.append((0,0))
    return np.array(out)


def hull(points,margin):
    big=ConvexHull(points)
    p=big.equations.copy()
    p[:,3]-=margin
    # Facets of the same face, once.
    return np.unique(p.round(4),axis=0)


def simulate(points,log=print):
    flat=rest(); ab,kind,length=links(flat)
    rng=np.random.default_rng(8)
    x=np.column_stack([flat,np.full(len(flat),.60)+.006*rng.normal(size=len(flat))])
    v=np.zeros_like(x); w=np.ones(len(x))
    ids=np.array([(i//(N+1),i%(N+1)) for i in range(len(x))])
    planes=hull(points,.014)
    # Stand top (the wider of the two), its column, the tilted plaque, the wall of shame's back board.
    lo=np.array([[-.36,-.36,-.12],[-.30,-.30,-1.08],[-.32,.25,-.385],[-2.,-4.,-1.08]])
    hi=np.array([[.36,.36,0.],[.30,.30,-.10],[.32,.405,-.13],[2.,-1.,2.]])
    comp=np.array([1e-8,3e-6,2.5e-4,3e-6])
    def run(seconds,drag,mu,frames=None,move=None,t0=0,proxy=True):
        nonlocal x,v
        count=int(round(seconds/STEP)); contacts=near(x,ids,.03)
        for s in range(count):
            t=t0+s*STEP
            if frames is not None and s%int(round(1/FPS/STEP))==0: frames.append(x.copy())
            if move: move(t)
            if s%6==0: contacts=near(x,ids,.026)
            step(x,v,w,ab,kind,length,planes,lo,hi,comp,STEP,drag,mu,proxy,contacts)
    run(1.4,1.5,(.25,.6))
    # The board arrives once the back has come down, or the cloth would hang over it.
    def board(t): hi[3,1]=-1+.752*min(1,t/.9)
    run(1.9,5,(.35,.6),move=board)
    v[:]=0
    start=x.copy()
    front=np.flatnonzero((ids[:,0]>=N-1)&(abs(flat[:,0])>.13)&(abs(flat[:,0])<.27))
    grip=x[front].copy()
    T=TIME
    def pull(t):
        if t>=T:
            if w[front[0]]==0: w[front]=1
            return
        w[front]=0
        u=t/T; e=u*u*(3-2*u)
        q=grip.copy()
        q[:,1]+=PULL*e
        q[:,2]+=.10*np.sin(np.pi*u)-DOWN*e*e
        q[:,0]*=1-.25*e
        v[front]=0; x[front]=q
    frames=[]
    run(1.7,AIR,(.12,.8),frames,pull)
    # Out of breath: the last folds sink without shivering.
    run(.6,9,(.3,.9),frames)
    frames=np.array(frames); frames[0]=start
    b=frames[-1]; log('heap',b.min(0).round(2),b.max(0).round(2),'front most',frames[:,:,1].max().round(2))
    log('motion of the last frames',np.abs(np.diff(frames[-6:],axis=0)).max())
    return flat,frames


if __name__=='__main__' and len(sys.argv)>2: PULL,DOWN,TIME,AIR=map(float,sys.argv[2].split(','))
if __name__=='__main__':
    from meshfile import load
    m=load(); awards=np.vstack([p for k,(p,_) in m.items() if k[0].islower()])
    flat,frames=simulate(awards)
    np.savez_compressed(sys.argv[1] if len(sys.argv)>1 else Path(__file__).with_name('cloth_sim.npz'),flat=flat,frames=frames,n=N)
