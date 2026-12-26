"""The hole's inside: bricks, rock and a light at the end. Lit once in Cycles, the game only shows the picture.

Depth.cs flattens this mesh onto the wall every frame, from where the player looks. python tunnel.py [samples]
"""
import gzip
import random
import struct
import sys
from math import *
import bpy
import numpy as np
from mathutils import Vector
from bake import ROOT, unity
from entrance import MIDDLE, outline, reach

FRONT=.02   # the wall's surface is at 0, the tunnel is drawn 2.6 cm in front of it
SIZE=1024
vertices,faces,kinds=[],[],[]


def add(vs,fs,kind):
    o=len(vertices)
    vertices.extend(vs)
    faces.extend(tuple(i+o for i in f) for f in fs)
    kinds.extend([kind]*len(fs))


def block(x0,x1,y0,y1,z0,z1,kind,tilt=0):
    c=((x0+x1)/2,(z0+z1)/2)
    vs=[]
    for z in (z0,z1):
        for x,y in ((x1,y1),(x0,y1),(x0,y0),(x1,y0)):
            a,b=x-c[0],z-c[1]
            vs.append((c[0]+a*cos(tilt)-b*sin(tilt),y,c[1]+a*sin(tilt)+b*cos(tilt)))
    add(vs,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)],kind)


def geometry():
    r=random.Random(3)
    ring=outline()
    z,row=.33,0
    while z<2.06:
        e=reach(ring,z+.035)
        for s in (-1,1):
            if not e: continue
            x=e[(s+1)//2]-s*(r.uniform(-.02,.07)+(.045 if row%2 else 0))
            block(*sorted((x,x+s*.29)),-.15,FRONT-.012-r.uniform(0,.02),z,z+.072,'brick%d'%r.randrange(3),r.uniform(-.03,.03))
        z+=.084
        row+=1
    for zz,s in ((MIDDLE+.765,1),(MIDDLE-.765,-1)):
        for i in range(9):
            x=-.54+i*.135+r.uniform(-.01,.01)
            a=zz+r.uniform(-.035,.03) if s>0 else zz-.17+r.uniform(-.05,.02)
            block(x-.06,x+.06,-.15,FRONT-.015,a,a+.17,'brick%d'%r.randrange(3))
    block(-.7,.7,-.15,-.07,.2,.34,'mortar')
    # The wall's own thickness, seen from inside the edge.
    m=len(ring)
    vs=[(x,FRONT,z) for x,z in ring]+[(x*.985,FRONT-.03,MIDDLE+(z-MIDDLE)*.99) for x,z in ring]
    sides=[]
    for i in range(m):
        a,b,c,d=i,(i+1)%m,(i+1)%m+m,i+m
        for f in ((a,b,c),(a,c,d)):
            p=np.array([vs[q] for q in f])
            q=np.cross(p[1]-p[0],p[2]-p[0])
            sides.append(f if q@(np.array([0,p[0][1],MIDDLE])-p[0])>0 else f[::-1])
    add(vs,sides,'mortar')
    # The tunnel turns a little, so that the end is not seen from everywhere.
    n,rows=26,14
    vs=[]
    for k in range(rows+1):
        t=k/rows
        rx,rz=.66-.26*t,1.0-.44*t
        cx,cz=.05*sin(6.3*t)-.40*t*t,MIDDLE-.05*t
        rough=(.105 if k%2==0 else .055)*(k>0)
        for i in range(n):
            a=tau*(i+.5*(k%2))/n
            j=1+r.uniform(-rough,rough)
            vs.append((cx+rx*cos(a)*j,-.08-3.0*t+r.uniform(-.05,.05)*(k>0),cz+rz*sin(a)*j))
    fs=[]
    for k in range(rows):
        for i in range(n):
            a,b=k*n+i,k*n+(i+1)%n
            c,d=a+n,b+n
            if k%2: fs+=[(a,b,d)[::-1],(a,d,c)[::-1]]
            else: fs+=[(a,b,c)[::-1],(b,d,c)[::-1]]
    centre=np.array([0,0,MIDDLE])
    p=np.array(vs)
    # Fronts look at the axis.
    good=[]
    for f in fs:
        a,b,c=p[list(f)]
        m=(a+b+c)/3
        t=-(m[1]+.08)/3
        axis=np.array([.05*sin(6.3*t)-.40*t*t,m[1],MIDDLE-.05*t])
        good.append(f if np.cross(b-a,c-a)@(axis-m)>0 else f[::-1])
    add(vs,good,'rock')
    g=8
    vs=[(-1.2+1.6*i/g,-3.4,.1+2.2*j/g) for j in range(g+1) for i in range(g+1)]
    add(vs,[(j*(g+1)+i+1,j*(g+1)+i,(j+1)*(g+1)+i,(j+1)*(g+1)+i+1) for j in range(g) for i in range(g)],'glow')
    x=-.42
    block(x-.12,x+.12,-3.12,-2.96,.3,1.02,'dark')
    block(x-.15,x+.15,-3.14,-2.94,1.0,1.04,'dark')
    crown=[(-.09,1.04),(.09,1.04),(.125,1.22),(.07,1.13),(0,1.25),(-.07,1.13),(-.125,1.22)]
    vs=[(x+a,-3.02,b) for a,b in crown]
    add(vs,[(0,3,1),(1,3,2),(0,5,3),(3,5,4),(0,6,5)],'dark')
    i=len(faces)-5
    for k in range(i,len(faces)):
        a,b,c=np.array([vertices[q] for q in faces[k]])
        if np.cross(b-a,c-a)[1]<0: faces[k]=faces[k][::-1]


def noisy(c1,c2,scale,rough=.95,bump=.6):
    m=bpy.data.materials.new('m')
    m.use_nodes=True
    N,L=m.node_tree.nodes,m.node_tree.links
    b=N['Principled BSDF']
    b.inputs['Roughness'].default_value=rough
    b.inputs['Specular IOR Level'].default_value=0
    co=N.new('ShaderNodeTexCoord')
    n=N.new('ShaderNodeTexNoise')
    n.inputs['Scale'].default_value=scale
    n.inputs['Detail'].default_value=9
    n.inputs['Roughness'].default_value=.68
    r=N.new('ShaderNodeValToRGB')
    for e,p,c in zip(r.color_ramp.elements,(.36,.64),(c2,c1)): e.position,e.color=p,(*c,1)
    L.new(co.outputs['Object'],n.inputs['Vector'])
    L.new(n.outputs[0],r.inputs[0])
    L.new(r.outputs[0],b.inputs['Base Color'])
    h=N.new('ShaderNodeBump')
    h.inputs['Strength'].default_value=bump
    L.new(n.outputs[0],h.inputs['Height'])
    L.new(h.outputs[0],b.inputs['Normal'])
    return m


def light(p,watts,color,size,target):
    d=bpy.data.lights.new('l','AREA')
    d.energy,d.color,d.size=watts,color,size
    o=bpy.data.objects.new('l',d)
    bpy.context.scene.collection.objects.link(o)
    o.location=p
    o.rotation_euler=(Vector(target)-Vector(p)).to_track_quat('-Z','Y').to_euler()


def bake(samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene
    s.render.engine='CYCLES'
    s.cycles.samples=samples
    s.cycles.use_denoising=False
    s.cycles.max_bounces=4
    s.world=bpy.data.worlds.new('w')
    s.world.color=(0,0,0)
    geometry()
    me=bpy.data.meshes.new('Tunnel')
    me.from_pydata(vertices,[],faces)
    names=sorted(set(kinds))
    image=bpy.data.images.new('bake',SIZE,SIZE,float_buffer=True)
    for k in names:
        if k=='glow':
            m=noisy((0,0,0),(0,0,0),1)
            b=m.node_tree.nodes['Principled BSDF']
            b.inputs['Emission Color'].default_value=(1,.56,.17,1)
            b.inputs['Emission Strength'].default_value=1
        else: m=noisy(*{'rock':((.13,.095,.068),(.045,.032,.024),3.5),'mortar':((.24,.22,.18),(.12,.11,.09),8),'dark':((.03,.022,.016),(.02,.015,.011),5),
            'brick0':((.30,.115,.07),(.13,.05,.03),9),'brick1':((.25,.095,.06),(.11,.042,.026),9),'brick2':((.35,.155,.095),(.155,.07,.043),9)}[k])
        t=m.node_tree.nodes.new('ShaderNodeTexImage')
        t.image=image
        m.node_tree.nodes.active=t
        me.materials.append(m)
    me.polygons.foreach_set('material_index',[names.index(k) for k in kinds])
    o=bpy.data.objects.new('Tunnel',me)
    s.collection.objects.link(o)
    bpy.context.view_layer.objects.active=o
    o.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.quads_convert_to_tris()
    bpy.ops.uv.smart_project(angle_limit=radians(60),island_margin=.004)
    bpy.ops.object.mode_set(mode='OBJECT')
    light((-.42,-2.9,1.15),30,(1,.62,.24),.25,(0,0,1.1))
    # A little of the shop's light on the first bricks.
    light((.7,2.6,2.7),60,(1,.90,.70),.8,(0,0,1.1))
    s.render.bake.use_pass_direct=s.render.bake.use_pass_indirect=True
    bpy.ops.object.bake(type='COMBINED',margin=6)
    a=np.array(image.pixels[:],'f4').reshape(SIZE,SIZE,4)[:,:,:3]
    a=np.clip(a*1.15,0,1)
    a=np.where(a<.0031308,a*12.92,1.055*a**(1/2.4)-.055)
    from PIL import Image,ImageFilter
    im=Image.fromarray((a[::-1]*255+.5).astype('u1')).filter(ImageFilter.MedianFilter(3))
    im.save(ROOT/'assets/entrance_tunnel.png')
    uv=np.empty(len(me.loops)*2,'f4')
    me.uv_layers.active.data.foreach_get('uv',uv)
    uv=uv.reshape(-1,2)
    lookup,rows,index={},[],[]
    for p in me.polygons:
        ids=[]
        for l in p.loop_indices:
            v=me.vertices[me.loops[l].vertex_index].co
            key=struct.pack('<8f',*unity(v),*unity(p.normal),*uv[l])
            if key not in lookup:
                lookup[key]=len(rows)
                rows.append(key)
            ids.append(lookup[key])
        assert len(ids)==3
        index+=[ids[0],ids[2],ids[1]]
    name=b'Tunnel'
    data=b'BMV1'+struct.pack('<i',1)+struct.pack('<i',len(name))+name+struct.pack('<ii',len(rows),len(index))+b''.join(rows)+np.array(index,'<i4').tobytes()
    (ROOT/'assets/entrance_mesh.bin.gz').write_bytes(gzip.compress(data,mtime=0,compresslevel=9))
    print('Tunnel',len(rows),'vertices',len(index)//3,'triangles')


if __name__=='__main__': bake(int(sys.argv[1]) if len(sys.argv)>1 else 96)
