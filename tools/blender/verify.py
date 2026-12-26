"""Independently read the packed Unity assets. No scene or source mesh needed."""
from pathlib import Path
import csv
import gzip
import io
import struct
import numpy as np

ROOT=Path(__file__).resolve().parents[2]


def load(prefix="room"):
    size,budget=2048,100000
    def read(key):
        return gzip.decompress((ROOT/f'assets/{prefix}_{key}.bin.gz').read_bytes())
    raw=read('atlas')
    assert raw[:8]==b'BMA1'+struct.pack('<i',size)
    rgb=np.frombuffer(raw[8:],'u1').reshape(size,size,3)
    f=io.BytesIO(read('mesh'))
    meshes={}
    def number(): return struct.unpack('<I',f.read(4))[0]
    assert f.read(4)==b'BMV1'
    for _ in range(number()):
        name=f.read(number()).decode()
        assert name not in meshes
        vc,ic=number(),number()
        assert 0<vc<65000 and 0<ic<3*budget and ic%3==0
        data=np.frombuffer(f.read(vc*32),'<f4').reshape(vc,8).astype(float)
        tri=np.frombuffer(f.read(ic*4),'<i4').reshape(-1,3)
        assert np.isfinite(data).all() and tri.min()==0 and tri.max()<vc
        assert np.allclose(np.linalg.norm(data[:,3:6],axis=1),1)
        assert np.all((data[:,6:]>=0)&(data[:,6:]<=1))
        a,b,c=data[tri,:3].transpose(1,0,2)
        normals=np.cross(b-a,c-a)
        assert np.all((normals[:,None,:]*data[tri,3:6]).sum(axis=2)>0),name
        meshes[name]=(data[:,[0,2,1]],data[:,6:],tri[:,[0,2,1]],data[:,[3,5,4]])
    assert not f.read() and sum(len(m[2]) for m in meshes.values())<budget
    return rgb,meshes





# The contract is independent of the builder, including identifiers and row counts.
EXPECTED="""first_blood hunter mint big_haul clean_shift deepest last_standing crown wardrobe ultra_rare
expensive_oops most_deaths gravity friendly_fire fast_exit day_one bad_beat starved
house_loses soft_touch jackpot party_pooper exact_change dinner_bell bad_idea overachiever regular_customer
good_boy ate_the_quota""".split()
SHOP='RimWood RimStone Cracks VeilWood VeilStone FloorSign'.split()
ALCOVES=10
HALL='Room RoomShame Corridor Exit Lamps ShameTube PaperShame SignShame SignLampShame PaperEnd SignEnd SignLampEnd'.split()+[k+str(i) for i in range(ALCOVES) for k in ('Alcove','Paper','Sign','SignLamp')]
FIXTURES='Pedestal ShameFrame SpotArm SpotHead SpotGlow Rope Stud StudGlow ShameShut ClearBox ClearButton ClearGuard'.split()


def layout():
    rows=[(r['kind'],r['name'],[float(r[k]) for k in ('x','y','z','a','b','c')])
          for r in csv.DictReader((ROOT/'assets/layout.csv').read_text('ascii').splitlines())]
    assert sum(r[0]=='alcove' for r in rows)==ALCOVES
    return rows


def enclosure(m,rows,seen,cell):
    """From wherever one can stand, in every direction, there is a wall and it is seen from its front."""
    import bpy  # brings mathutils
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    ps,ts,o=[],[],0
    for k in HALL:
        if k=='ShameTube' or k.startswith('SignLamp'): continue
        ps.append(m[k][0]); ts.append(m[k][2]+o); o+=len(m[k][0])
    p,t=np.vstack(ps),np.vstack(ts)
    a,b,c=p[t].transpose(1,0,2)
    normal=np.cross(b-a,c-a)
    tree=BVHTree.FromPolygons(p.tolist(),t.tolist(),all_triangles=True)
    n=500
    k=np.arange(n)+.5
    z=1-2*k/n
    g=np.pi*(1+5**.5)*k
    ways=np.stack([np.cos(g)*np.sqrt(1-z*z),np.sin(g)*np.sqrt(1-z*z),z],1)
    spots=[(x,y) for x in np.arange(-10.5,4.6,1.3) for y in np.arange(-22.4,5.9,1.3) if seen[cell(x,y)]]
    assert len(spots)>60
    bad=[]
    for x,y in spots:
        for w in ways:
            hit,_,i,d=tree.ray_cast(Vector((x,y,1.63)),Vector(w))
            # A cloth has two sides in the same place.
            if i is None or normal[i]@w>0 and not any(normal[j]@w<0 for _,_,j,_ in tree.find_nearest_range(hit,.002)): bad.append((round(x,2),round(y,2),w.round(2).tolist(),i if i is None else p[t[i]].mean(0).round(2).tolist()))
    assert len(bad)<=len(spots)*n*.0001,(len(bad),bad[:12])
    print('OK: closed from',len(spots),'places,',n,'directions each')


def load_cloth():
    """Frames (front +Y, up +Z), shades per side, and the three triangle lists."""
    raw=gzip.decompress((ROOT/'assets/room_cloth.bin.gz').read_bytes())
    assert raw[:4]==b'BMC1'
    n,count,fps=struct.unpack_from('<3i',raw,4)
    lo,size=np.frombuffer(raw,'<f4',6,16).reshape(2,3)
    ends=np.frombuffer(raw,'<f4',2,40)
    side=np.frombuffer(raw,'<f4',n,48)
    o=48+4*n
    lists=[]
    for _ in range(3):
        k,=struct.unpack_from('<i',raw,o)
        lists.append(np.frombuffer(raw,'<u2',k,o+4).astype(int).reshape(-1,3)[:,[0,2,1]])
        o+=4+2*k
    q=np.frombuffer(raw,'<i2',n*count*3,o).reshape(count,3,n).astype(int).cumsum(axis=0)
    o+=q.size*2
    shade=np.frombuffer(raw,'u1',n*count*2,o).reshape(count,2,n).astype(int).cumsum(axis=0)%256
    assert o+shade.size==len(raw) and q.min()==0 and q.max()==32767
    p=q.transpose(0,2,1)/32767*size+lo
    return fps,p[:,:,[0,2,1]],shade/255,lists,(side,ends)


def cloth(m):
    fps,frames,shade,lists,(side,ends)=load_cloth()
    assert fps==30 and 1.8<=(len(frames)-1)/fps<=2.6 and len(frames[0])*2<65000
    assert np.all((side>=0)&(side<=1)) and np.all((ends>=0)&(ends<=1))
    sheet=lists[0][:len(lists[0])//2]
    assert np.array_equal(lists[0][len(sheet):]-len(frames[0]),sheet[:,::-1])
    for l in lists[1:]: assert {tuple(t) for t in l}<={tuple(t) for t in lists[0]}
    assert len(lists[1])<6000 and len(lists[2])<4500
    # At rest: over the stand's top, no lower than the plaque's upper edge in front.
    r=frames[0]
    assert -.12<r[:,2].min() and .54<r[:,2].max()<.62 and r[r[:,1]>.33,2].min()>-.10
    # On the floor: flat enough, clear of the stand, short of the visitor's path.
    f=frames[-1]
    assert -1.08<f[:,2].min() and f[:,2].max()<-.80 and .36<f[:,1].min() and f[:,1].max()<1.35
    assert np.abs(frames[-1]-frames[-2]).max()<.002
    # Every award keeps its full size underneath: no triangle ever cuts into any of them.
    from scipy.spatial import ConvexHull
    hull=ConvexHull(np.vstack([m[k][0] for k in EXPECTED])).equations
    worst=1
    for p in frames:
        tri=p[sheet]
        for w in ((1/3,1/3,1/3),(.5,.5,0),(.5,0,.5),(0,.5,.5)):
            worst=min(worst,(np.einsum('i,tij->tj',np.array(w),tri)@hull[:,:3].T+hull[:,3]).max(axis=1).min())
    assert worst>-.004,worst
    # Gone from around the trophy at the moment the light comes on (Room.cs, Bare).
    late=frames[round(.95*fps):]
    assert late[:,:,1][late[:,:,2]>.12].min()>.2
    print('OK: sheet',len(sheet),'triangles,',len(frames),'frames, closest to an award',round(worst*1000,1),'mm')


LOW,STEP=np.array([-11.4,-23.6]),.04


def cell(x,z): return tuple(np.rint((np.array([x,z])-LOW)/STEP).astype(int))


def circulation(boxes,approaches,rows):
    """Test a 1.20 m wide route from the door to every display, over the boxes the game uses as colliders."""
    from collections import deque
    obstacles=boxes+[(x-a/2,z-c/2,x+a/2,z+c/2) for kind,name,(x,y,z,a,b,c) in rows if kind=='solid' and y-b/2<1.9 and y+b/2>.1]
    x,z=np.meshgrid(np.arange(-11.4,5,STEP),np.arange(-23.6,6.3,STEP),indexing='ij')
    clear=np.ones_like(x,bool)
    for l,b,r,t in obstacles:
        dx=np.maximum(0,np.maximum(l-x,x-r))
        dz=np.maximum(0,np.maximum(b-z,z-t))
        clear&=dx**2+dz**2>=.6**2-1e-8
    seen=np.zeros_like(clear)
    todo=deque([cell(0,4.5)])
    while todo:
        i,j=todo.popleft()
        if seen[i,j] or not clear[i,j]: continue
        seen[i,j]=True
        todo.extend(((i+1,j),(i-1,j),(i,j+1),(i,j-1)))
    for key,px,pz in approaches:
        assert np.any(seen&((x-px)**2+(z-pz)**2<.24**2)),('blocked approach',key)
    for px in (-.55,.55):
        for pz in (4.5,3.5,2.5,1.5): assert seen[cell(px,pz)],('spawn',px,pz)
    return seen


def places(m):
    rows=list(csv.DictReader((ROOT/'assets/places.csv').read_text('ascii').splitlines()))
    assert [r['id'] for r in rows]==EXPECTED
    assert len(set(EXPECTED))==29
    plan=layout()
    boxes,approaches=[],[]
    for i,r in enumerate(rows):
        key=r['id']
        stand=r['node']
        assert r['section']==('fame' if i<10 else 'shame' if i<18 else 'guest')
        assert stand==('ShameFrame' if r['section']=='shame' else 'Pedestal')
        x,h,z,yaw,top,px,py,pz,w,d,pitch=[float(r[k]) for k in
            'x y z yaw topY plaqueX plaqueY plaqueZ plaqueWidth plaqueHeight plaquePitch'.split()]
        assert h==0 and yaw in (-90,0,90,180) and np.isclose(top,1.08)
        assert w>=.42 and d>=.16 and pitch==-18
        a=np.radians(yaw)
        front=np.array([np.sin(a),np.cos(a)])
        assert np.allclose([px,py,pz],[x+.362*front[0],.84,z+.362*front[1]])
        # Inner plate is tilted up. Confirm its face is present behind the text anchor.
        standverts=m[stand][0]
        normal=np.array([0,np.cos(np.radians(18)),np.sin(np.radians(18))])
        distance=(np.array([0,.362,.84])-standverts)@normal
        surface=standverts[(distance>.0005)&(distance<.004)]
        assert len(surface)>=4 and np.ptp(surface[:,0])>=w and np.ptp(surface[:,2])>=d*normal[1],key
        assert np.any(np.isclose(standverts[:,2],top)),key
        p=np.vstack([standverts,m[key][0]+[0,0,top]])
        v=p[:,:2]@np.array([[front[1],-front[0]],front])+[x,z]
        l,b=v.min(0)
        right,t=v.max(0)
        assert -11.2<l<right<4.8 and -23.4<b<t<6 and 0<=p[:,2].min()<p[:,2].max()<3,key
        for j,(L,B,R,T) in enumerate(boxes):
            gap=np.maximum([l-R,b-T],[L-right,B-t])
            assert gap.max()>0,(key,EXPECTED[j])
            if stand==rows[j]['node']=='Pedestal' and r['section']=='fame': assert np.linalg.norm(gap.clip(0))>=1.2,(key,EXPECTED[j],gap)
        boxes.append((l,b,right,t))
        approaches.append((key,*([x,z]+front*1.056)))
    enclosure(m,plan,circulation(boxes,approaches,plan),cell)
    return rows


def way_in():
    """The poster covers the hole, falls without entering the wall or the floor, and ends on the ground."""
    raw=gzip.decompress((ROOT/'assets/entrance_paper.bin.gz').read_bytes())
    assert raw[:4]==b'BMP1'
    n,count,fps=struct.unpack_from('<3i',raw,4)
    box=np.frombuffer(raw,'<f4',6,16).reshape(2,3)
    assert len(raw)==40+count*6*(n+1)**2 and fps==30
    p=np.frombuffer(raw,'<i2',count*3*(n+1)**2,40).reshape(count,3,-1).astype(int).cumsum(axis=0).transpose(0,2,1)/32767*box[1]+box[0]
    x,y,z=p.transpose(2,0,1)
    assert np.allclose([x[0].min(),x[0].max(),y[0].min(),y[0].max()],[-.6,.6,.25,2.15],atol=.004) and np.ptp(z[0])<.001
    assert z[y>.16].min()>.0295 and y.min()>=0 and y[-1].max()<.3 and z.max()<1
    # Room.cs lets people in after 1.75 s: the hole is open by then.
    assert y[round(1.75*fps):].max()<.7,y[round(1.75*fps):].max()
    from PIL import Image
    for name,size in (('poster_en',(768,1280)),('poster_fr',(768,1280)),('entrance_tunnel',(1024,1024))):
        assert Image.open(ROOT/f'assets/{name}.png').size==size
    print('OK: poster',count,'frames, rests under',round(y[-1].max(),2),'m, reaches',round(z.max(),2),'m from the wall')


def verify():
    _,m=load()
    assert set(m)==set(EXPECTED+SHOP+HALL+FIXTURES)
    triangles={k:len(v[2]) for k,v in m.items()}
    shop=sum(triangles[k] for k in SHOP)
    assert shop<5200
    # What Placement.cs keeps free, what Depth.cs draws behind, and nothing in front of the closed poster.
    for k in SHOP[:5]:
        p=m[k][0]
        assert abs(p[:,0]).max()<(.60 if 'Veil' not in k else .62) and p[:,2].min()>.2 and p[:,2].max()<2.2 and 0<=p[:,1].min() and p[:,1].max()<.031,(k,p.min(0),p.max(0))
    for k in ('VeilWood','VeilStone'): assert np.allclose(m[k][0][:,1],.028)
    way_in()
    for key in EXPECTED:
        h=m[key][0][:,2]
        assert triangles[key]<=1200 and .35<=h.max()<=.55 and abs(h.min())<1.e-6,key
    cloth(m)
    rows=places(m)
    total=sum(triangles[k] for k in HALL)+sum(triangles[r['node']] for r in rows)
    assert total<60000
    print('OK:',len(m),'nodes, shop',shop,'room with fixtures',total,'triangles')
    print('OK: 29 awards and places, plaques, 1.20 m routes, 8 spawns, sheet')
    for k,(p,u,t,n) in m.items():
        print(k,len(p),len(t),np.ptp(p,axis=0).round(4))


if __name__=='__main__': verify()
