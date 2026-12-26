"""The hole behind the poster: its ragged edge, in splintered wood or in broken plaster, laid straight on the shop's wall."""
import random
from math import *
from model import *

MIDDLE=1.2
SIDE,BOTTOM,TOP=.575,.25,2.15   # what Depth.cs draws in
VEIL=.028                       # in front of the flattened tunnel, behind the rim


def outline(seed=11,rx=.47,rz=.80,n=46):
    """Seen from the front."""
    r=random.Random(seed)
    def power(t): return copysign(abs(t)**.62,t)
    out=[]
    for i in range(n):
        a=tau*i/n
        j=1+r.uniform(-.075,.05)
        out.append((rx*power(cos(a))*j,MIDDLE+rz*power(sin(a))*j))
    return out


def reach(ring,z):
    """Left and right ends of the hole at this height."""
    xs=[x0+(x1-x0)*(z-z0)/(z1-z0) for (x0,z0),(x1,z1) in zip(ring,ring[1:]+ring[:1]) if (z0-z)*(z1-z)<=0 and z0!=z1]
    return (min(xs),max(xs)) if xs else None


def out(p,k):
    return (p[0]*k,MIDDLE+(p[1]-MIDDLE)*(1+(k-1)*.62))


def boards(seed=3):
    """The hole in a boarded wall: every board broken at its own place, along the seams of the shop's walls. About as wide as outline()."""
    r=random.Random(seed)
    ring=outline()
    seams=[.40]+[.117+.26*i for i in range(2,7)]+[1.985]
    right,left=[],[]
    for z0,z1 in zip(seams,seams[1:]):
        for s,side in ((1,right),(-1,left)):
            edge=min(abs(reach(ring,z0+(z1-z0)*f)[(s+1)//2]) for f in (.3,.65))-r.choice((.0,.015,.04,.07))
            n=5
            for i in range(n+1):
                z=z0+(z1-z0)*(i+(r.uniform(-.28,.28) if 0<i<n else 0))/n
                side.append((s*(edge-(r.uniform(.03,.085) if i%2 else r.uniform(0,.018))),z))
    return right+left[::-1]


def rim(ring,rows,colors,r):
    """Strips along the edge, from row to row. Own corners for each facet: broken edges are not smooth."""
    n=len(ring)
    vs=[(x,y,z) for row in rows for x,z,y in row]
    for j in range(len(rows)-1):
        for i in range(n):
            a,b,c,d=j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i
            for t in ((a,d,b),(b,d,c)):
                p=[np.array(vs[q]) for q in t]
                f=np.cross(p[1]-p[0],p[2]-p[0])
                if np.linalg.norm(f)<1e-9: continue
                if f[1]<0: t=t[::-1]
                mesh([vs[q] for q in t],[((0,1,2),colors[r.randrange(len(colors))],[(0,r.random()),(1,r.random()),(.5,r.random())])])


def lip(r,colors,wide,high):
    """A crumbling edge all around: it rises from the wall, then drops into the hole."""
    ring=outline()
    rim(ring,[[(*out(p,1+wide*r.uniform(.45,1.3)),.002) for p in ring],
          [(*out(p,1+wide*r.uniform(.1,.4)),high*r.uniform(.72,1)) for p in ring],
          [(*out(p,1-r.uniform(.0,.018)),high*r.uniform(.8,1)) for p in ring],
          [(*out(p,1-r.uniform(.012,.03)),.0265) for p in ring]],colors,r)
    return ring


def sliver(a,b,wide,y,c):
    """A thin splinter from a (thick end) to b (point)."""
    d=Vector((b[0]-a[0],b[1]-a[1])).normalized()*wide/2
    cut([(a[0]-d.y,a[1]+d.x),(a[0]+d.y,a[1]-d.x),b],y,.006,c)


def wood():
    node('RimWood')
    r=random.Random(5)
    ring=boards()
    def inward(p,d): return (p[0]-copysign(min(d,abs(p[0])*.5),p[0]),p[1])
    # The broken end of the boards: a thin pale line, then the dark thickness.
    rim(ring,[[(*p,.0268) for p in ring],[(*inward(p,r.uniform(.004,.016)),.0272) for p in ring]],('oak','cord','oak','plaster'),r)
    # A few long splinters still hang on.
    for i,(x,z) in enumerate(ring):
        if r.random()>.30 or not .45<z<1.94: continue
        s=copysign(1,x)
        sliver((x+s*.012,z),(x-s*r.uniform(.05,.14),z+r.uniform(-.02,.012)),r.uniform(.012,.024),.0262,('oak','cord','oak','ochre')[r.randrange(4)])


def stone():
    node('RimStone')
    r=random.Random(8)
    ring=lip(r,('bone','cream','bone','silver'),.10,.0285)
    for i in range(26):
        p=out(ring[r.randrange(len(ring))],1+r.uniform(.02,.15))
        k=r.uniform(.012,.034)
        a0=r.uniform(0,tau)
        cut([(p[0]+k*r.uniform(.6,1.2)*cos(a0+a),p[1]+k*r.uniform(.6,1.2)*sin(a0+a)) for a in (0,1.2,2.5,3.9,5.2)],.008,.014,('bone','cream','silver')[r.randrange(3)])
    node('Cracks')
    for x,z,a in ((-.45,1.93,2.35),(.44,1.95,.8),(-.12,2.02,1.8),(.47,.62,-.5),(-.47,.75,3.5),(.50,1.35,.15)):
        pts=[(x,z)]
        for _ in range(7):
            a+=r.uniform(-.5,.5)
            pts.append((max(-.585,min(.585,pts[-1][0]+.045*cos(a))),max(.27,min(2.135,pts[-1][1]+.045*sin(a)))))
        for k in range(7):
            w0,w1=.0065*(1-k/7),.0065*(1-(k+1)/7)+.0004
            p,q=pts[k],pts[k+1]
            d=Vector((q[0]-p[0],q[1]-p[1]+1e-6)).normalized()
            t=[(p[0]-d.y*w0,p[1]+d.x*w0),(p[0]+d.y*w0,p[1]-d.x*w0),(q[0]+d.y*w1,q[1]-d.x*w1),(q[0]-d.y*w1,q[1]+d.x*w1)]
            mesh([(u,.0125,v) for u,v in t],[((0,2,1),'ink',[(.5,.9)]*3),((0,3,2),'ink',[(.5,.9)]*3)])


def veil(name,ring):
    """Never seen: it only hides, on the wall's side of the edge, the tunnel drawn in front of the wall."""
    node(name)
    m=.04
    outer=[(-SIDE-m,BOTTOM-m),(SIDE+m,BOTTOM-m),(SIDE+m,TOP+m),(-SIDE-m,TOP+m)]
    pts=outer+ring[::-1]
    t=tessellate_polygon([[Vector((x,z,0)) for x,z in outer],[Vector((x,z,0)) for x,z in ring[::-1]]])
    fs=[]
    for a,b,c in t:
        (x0,z0),(x1,z1),(x2,z2)=pts[a],pts[b],pts[c]
        up=(z1-z0)*(x2-x0)-(x1-x0)*(z2-z0)
        fs.append(((a,b,c) if up>0 else (a,c,b),'ink',[(.5,.5)]*3))
    mesh([(x,VEIL,z) for x,z in pts],fs)


def build():
    wood()
    stone()
    veil('VeilStone',outline())
    veil('VeilWood',boards())
