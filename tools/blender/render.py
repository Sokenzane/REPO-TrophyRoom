"""Cycles inspection of the shipped streams. --draft writes smaller shots under _tmp."""
import sys
import bpy
import numpy as np
from math import cos, radians, sin
from mathutils import Vector, Matrix
from verify import load, load_cloth, ROOT
from awards import IDS

draft='--draft' in sys.argv
requested=[arg for arg in sys.argv[1:] if not arg.startswith('-')]
out=ROOT/('_tmp' if draft else 'docs/preview')
out.mkdir(exist_ok=True,parents=True)


def obj(name,data,p):
    o=bpy.data.objects.new(name,data)
    sc.collection.objects.link(o)
    o.location=p
    return o


def aim(o,target):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()


def light(p,w,col,size,target,angle=0):
    d=bpy.data.lights.new('Light','SPOT' if angle else 'AREA')
    d.energy=w
    d.color=col
    if angle:
        d.spot_size=radians(angle)
        d.spot_blend=.77
        d.shadow_soft_size=size
    else:
        d.size=size
        d.shape='DISK'
    aim(obj('Light',d,p),target)


def material(color,rough=.63,emission=0):
    mat=bpy.data.materials.new('Surface')
    bs=mat.node_tree.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Roughness'].default_value=rough
    if emission:
        bs.inputs['Emission Color'].default_value=(*color,1)
        bs.inputs['Emission Strength'].default_value=emission
    return mat


def box(p,d,mat,bevel=.012):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object
    for v in o.data.vertices:
        v.co=Vector([a*s for a,s in zip(v.co,d)])
    o.data.materials.append(mat)
    if bevel:
        b=o.modifiers.new('Edges','BEVEL')
        b.width=bevel
        b.segments=2
    return o


def figure(x,y):
    # Plain articulated scale reference from the soles to 1.80 m.
    suit=material((.32,.39,.45))
    shoe=material((.067,.095,.126))
    head=material((.75,.71,.64))
    def limb(a,b,r,mat):
        v=Vector(b)-Vector(a)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14,
            location=Vector((x,y,0))+(Vector(a)+Vector(b))*.5)
        o=bpy.context.object
        o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
        o.scale=(r,r,v.length/2)
        o.data.materials.append(mat)
        for f in o.data.polygons: f.use_smooth=True
    limb((0,0,1.49),(0,0,1.8),.117,head)
    limb((0,0,1.31),(0,0,1.6),.072,shoe)
    limb((0,0,.84),(0,0,1.54),.187,suit)
    limb((0,0,.78),(0,0,1.1),.162,shoe)
    for s in (-1,1):
        a,b,c=(s*.1,0,.96),(s*.136,.02*s,.52),(s*.157,s*.095,.10)
        limb(a,b,.099,suit)
        limb(b,c,.074,suit)
        limb((c[0],c[1],.07),(c[0],c[1],.206),.052,shoe)
        limb((b[0],b[1],.45),(b[0],b[1],.59),.065,shoe)
        limb((a[0],0,.84),(a[0],0,1),.076,shoe)
        box((x+c[0],y+c[1]+.045,.06),(.134,.258,.12),shoe,.046)
        limb((.179*s,0,1.47),(.236*s,-s*.057,1.115),.073,suit)
        limb((.236*s,-s*.057,1.165),(.26*s,.074-.081*s,.844),.06,suit)
        limb((.26*s,.074-.081*s,.929),(.26*s,.077-.081*s,.751),.051,head)





from paint import Image, ImageDraw, ImageFont
import csv
rgb,meshes=load()
_,frames,shades,lists,(side,ends)=load_cloth()


def sheet(name,frame,triangles):
    p=frames[frame]
    a,b,c=p[lists[0][:len(lists[0])//2]].transpose(1,0,2)
    n=np.zeros_like(p)
    for i in range(3): np.add.at(n,lists[0][:len(lists[0])//2,i],np.cross(b-a,c-a))
    n/=np.linalg.norm(n,axis=1)[:,None]+1e-12
    uv=[np.column_stack((side,ends[0]+(ends[1]-ends[0])*s)) for s in shades[frame]]
    meshes[name]=(np.vstack([p,p]),np.vstack(uv),lists[triangles],np.vstack([n,-n]))


sheet('Sheet',0,1)
sheet('SheetFallen',len(frames)-1,2)
WARM=(1,.72,.44)
COOL=(.54,.83,1)


def start():
    global sc,mat,cache
    cache={}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc=bpy.context.scene
    sc.render.engine='CYCLES'
    sc.cycles.samples=3 if draft else 10
    sc.cycles.max_bounces=3
    sc.cycles.use_denoising=True
    sc.render.image_settings.color_mode='RGB'
    sc.world=bpy.data.worlds.new('Studio')
    sc.world.color=(.13,.16,.2)
    sc.view_settings.view_transform='AgX'
    sc.view_settings.look='AgX - Medium High Contrast'
    sc.render.use_stamp=False
    size=len(rgb)
    im=bpy.data.images.new('Patina',size,size,alpha=False)
    pixels=np.ones((size,size,4),dtype='f')
    pixels[:,:,:3]=rgb/255
    im.pixels.foreach_set(pixels.ravel())
    im.update()
    mat=material((1,1,1),.408)
    nt=mat.node_tree
    tex=nt.nodes.new('ShaderNodeTexImage')
    tex.image=im
    bs=nt.nodes['Principled BSDF']
    nt.links.new(tex.outputs[0],bs.inputs['Base Color'])
    bs.inputs['Coat Weight'].default_value=.12
    bs.inputs['Coat Roughness'].default_value=.24


def put(name,pos=(0,0,0),yaw=0):
    key=name
    if key not in cache:
        p,uv,t,n=meshes[name]
        me=bpy.data.meshes.new(name)
        me.from_pydata(p.tolist(),[],t.tolist())
        me.update()
        me.polygons.foreach_set('use_smooth',np.ones(len(t),dtype=bool))
        me.normals_split_custom_set_from_vertices(n.tolist())
        me.uv_layers.new().data.foreach_set('uv',uv[t].astype('f').ravel())
        lit={'DoorGlow':WARM,'Lamps':WARM,'ShameTube':COOL}
        me.materials.append(material(lit[name],.28,5) if name in lit else mat)
        cache[key]=me
    o=obj(name,cache[key],pos)
    o.rotation_euler.z=-radians(yaw)
    return o


def shoot(name,p,target,lens,w,h,ortho=0):
    cam=bpy.data.cameras.new(name)
    sc.camera=obj(name,cam,p)
    aim(sc.camera,target)
    cam.lens=lens
    cam.clip_start=.015
    if ortho:
        cam.type='ORTHO'
        cam.ortho_scale=ortho
    sc.render.resolution_x,sc.render.resolution_y=w,h
    sc.render.resolution_percentage=55 if draft else 100
    sc.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)


def write(im,x,y,s,size,color='#ffda91',font='consolab'):
    f=ImageFont.truetype('C:/Windows/Fonts/'+font+'.ttf',int(size))
    ImageDraw.Draw(im).text((round(x),round(y)),s,font=f,anchor='mm',fill=color)


def awards():
    start()
    for i,key in enumerate(IDS):
        put(key,((2.5-i%6)*.60,(i//6)*.184,-(i//6)*.70),-11)
    box((0,-.47,-1.15),(8,.08,6),material((.028,.04,.045)))
    light((-1.7,2.1,1.32),235,(1,.84,.64),2,(0,0,-1))
    light((2,1,-1.26),124,COOL,1.8,(0,0,-1.2))
    light((-.4,1.97,-2.16),64,(1,.82,.59),1.3,(0,0,-2.4))
    light((1,-.28,1.3),135,WARM,1.5,(0,0,-1))
    target=Vector((0,.368,-1.16))
    shoot('trophies',target+Vector((0,10,1.85)),target,45,2250,2350,3.89)
    path=out/'trophies.png'
    im=Image.open(path).convert('RGB')
    w,h=im.size
    for i,key in enumerate(IDS):
        x=w*(.5+(i%6-2.5)*.60/3.725)
        y=h*(.216+.1855*(i//6))
        write(im,x,y,key,w*.014)
    write(im,w*.70,h*.876,'TROPHY ROOM',w*.026,'#e1c08a','impact')
    write(im,w*.70,h*.927,'26  /  EXHIBITS',w*.014,'#dfd2b9')
    im.save(path)


if not requested or 'trophies' in requested: awards()


from hall import LAMPS,TUBES


def stage(name):
    start()
    sc.world.color=(.02,)*3
    for part in ('Room','Lamps','ShameTube','Exit'): put(part)
    for i,row in enumerate(csv.DictReader((ROOT/'assets/places.csv').read_text().splitlines())):
        x,z,y,yaw,top=[float(row[k]) for k in ('x','y','z','yaw','topY')]
        put(row['node'],(x,y,z),yaw)
        new=name=='new' and row['id'] in ('deepest','friendly_fire')
        if new: beam(x,y,yaw,top,shots[name][0])
        won=not new and (name!='new' or row['id'] in ('first_blood','mint','day_one','hunter')) and name!='room-veiled' and (name!='room-half' or (i*7%len(IDS))<12)
        put(row['id'] if won else 'Sheet',(x,y,top),yaw)
        if won and name=='room-half': put('SheetFallen',(x,y,top),yaw)
        if won:
            light((x,y,2.4),10,(1,.84,.64),.33,(x,y,1.08),45)
    dim=.6 if name=='new' else 1
    for x,y in LAMPS:
        light((x,y,2.93),(99 if x<0 else 77)*dim,WARM,1.1,(x,y,0))
        light((x,y,2.83),32,WARM,2,(x,y,4.1))
    for x,y in TUBES:
        light((x,y+.32,2.45),59,COOL,1.43,(x,-4.73,1.24))
    for x in (-3.81,1.83):
        light((x,0,2.91),143*dim,(1,.82,.59),3,(x,0,1.26))
    light((-1.05,4.46,2.45),32,WARM,.79,(-1.05,4.8,1))
    light((-2.13,-3.22,2.97),17,WARM,.51,(-2.16,-4.96,2.85),58)
    if name=='walk': figure(-.09,-1.34)


def beam(x,y,yaw,top,eye):
    """The projector of Spotlight.cs over a new trophy: same places, same strip of light facing the eye."""
    a=radians(yaw)
    lamp=Vector((x+sin(a)*.62,y+cos(a)*.62,3.36))
    d=Vector((x,y,top+.16))-lamp
    length=d.length+.5
    d.normalize()
    put('SpotArm',lamp,yaw)
    for part in ('SpotHead','SpotGlow'):
        o=put(part,lamp)
        o.rotation_mode='QUATERNION'
        o.rotation_quaternion=Vector((0,0,-1)).rotation_difference(d)
    light(lamp+d*.13,1000,(1,.9,.7),.05,lamp+d,40)
    to=Vector(eye)-(lamp+d*length*.6)
    across=d.cross(to).normalized()
    toward=across.cross(d)
    if toward.dot(to)<0: toward=-toward
    n,m=24,24
    vs,cs=[],[]
    for i in range(n+1):
        f=i/n
        t=.1+(length-.1)*f
        half=.085+t*.265
        for j in range(m+1):
            u=2*j/m-1
            vs.append(lamp+d*t+toward*min(half*.8,.4)+across*half*u)
            cs.append(.5*(1-f)**.6*min(1,.55+3*f)*(1-u*u)**2)
    me=bpy.data.meshes.new('Beam')
    me.from_pydata(vs,[],[(i*(m+1)+j,i*(m+1)+j+1,(i+1)*(m+1)+j+1,(i+1)*(m+1)+j) for i in range(n) for j in range(m)])
    c=me.color_attributes.new('a','FLOAT_COLOR','POINT')
    for k,v in enumerate(cs): c.data[k].color=(v,v,v,1)
    air=bpy.data.materials.new('Air')
    t=air.node_tree
    for q in list(t.nodes): t.nodes.remove(q)
    at,mix,clear,glow,end=[t.nodes.new('ShaderNode'+q) for q in ('VertexColor','MixShader','BsdfTransparent','Emission','OutputMaterial')]
    at.layer_name='a'
    glow.inputs[0].default_value=(1,.79,.45,1)
    t.links.new(at.outputs[0],mix.inputs[0])
    t.links.new(clear.outputs[0],mix.inputs[1])
    t.links.new(glow.outputs[0],mix.inputs[2])
    t.links.new(mix.outputs[0],end.inputs[0])
    me.materials.append(air)
    o=obj('Beam',me,(0,0,0))
    o.visible_diffuse=o.visible_glossy=o.visible_shadow=False


def unveil():
    start()
    steps=[0,14,20,26,34,66]
    for i,f in enumerate(steps):
        x=(2.5-i)*1.62
        put('Pedestal',(x,0,0))
        put('wardrobe' if i%2 else 'ultra_rare',(x,0,1.08))
        sheet(f'Sheet{f}',f,0)
        put(f'Sheet{f}',(x,0,1.08))
    box((0,0,-.045),(18,18,.09),material((.053,.052,.048)))
    for x in (-3.2,0,3.2):
        light((x-1.3,2.2,3.4),150,(1,.8,.58),1.1,(x,0,.64))
        light((x+1.6,1.6,2.2),60,COOL,1.2,(x,0,.81))
    shoot('sheet',(-1.2,11,3.1),(0,.3,.86),45,2400,800,9.9)


wide=((-1.18,4.54,2.34),(.41,-1.77,1.27),12.4)
shots={key:wide for key in ('room-veiled','room-won','room-half')}
shots.update(walk=((-1.44,2.84,1.62),(-1.18,-1.89,1.34),22),
             shame=((-2.17,-3.18,1.72),(-2.17,-4.6,1.54),14.7),
             guests=((4.33,4.56,1.64),(4.43,-1.62,1.21),16),
             new=((-.9,2.75,1.66),(-1.35,-2.6,1.62),21),
             exit=((-2.14,-.94,1.62),(-.57,4.48,1.48),20))
if not requested or 'sheet' in requested: unveil()
for name,shot in shots.items():
    if not requested or name in requested:
        stage(name)
        shoot(name,*shot,1584,922 if name!='shame' else 610,8.48 if name=='shame' else 0)
