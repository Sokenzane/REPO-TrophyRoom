"""Pictures of the way in, on a wall of your choice: python entrance_view.py out.png frame Wood|Stone scale wall.png x,y,z"""
import sys
from math import *
import bpy
import numpy as np
from mathutils import Vector
from meshfile import load
from bake import ROOT
import gzip
import struct

def paper():
    b=gzip.decompress((ROOT/'assets/entrance_paper.bin.gz').read_bytes())
    n,count,fps=struct.unpack_from('<3i',b,4)
    box=np.frombuffer(b,'<f4',6,16).reshape(2,3)
    q=np.frombuffer(b,'<i2',count*3*(n+1)**2,40).reshape(count,3,-1).astype(int).cumsum(axis=0)
    return n,(q.transpose(0,2,1)/32767*box[1]+box[0])[:,:,[0,2,1]]


def mat(image=None,emit=0,color=(1,1,1),back=None):
    m=bpy.data.materials.new('m')
    m.use_nodes=True
    N,L=m.node_tree.nodes,m.node_tree.links
    b=N['Principled BSDF']
    b.inputs['Roughness'].default_value=.8
    b.inputs['Base Color'].default_value=(*color,1)
    if image:
        t=N.new('ShaderNodeTexImage')
        t.image=image
        if emit:
            b.inputs['Base Color'].default_value=(0,0,0,1)
            b.inputs['Specular IOR Level'].default_value=0
            L.new(t.outputs[0],b.inputs['Emission Color'])
            b.inputs['Emission Strength'].default_value=emit
        else: L.new(t.outputs[0],b.inputs['Base Color'])
    return m


def put(p,t,uv,m):
    me=bpy.data.meshes.new('o')
    me.from_pydata(p.tolist(),[],t.tolist())
    if uv is not None: me.uv_layers.new().data.foreach_set('uv',uv[t.ravel()].astype('f').ravel())
    me.materials.append(m)
    o=bpy.data.objects.new('o',me)
    bpy.context.scene.collection.objects.link(o)
    return o


def atlas():
    a=np.frombuffer(gzip.decompress((ROOT/'assets/room_atlas.bin.gz').read_bytes())[8:],'u1').reshape(2048,2048,3)/255
    im=bpy.data.images.new('atlas',2048,2048)
    im.pixels.foreach_set(np.dstack([a,np.ones((2048,2048))]).astype('f').ravel())
    return im


def raw(path,node):
    """With texture coordinates, front +Y."""
    b=gzip.decompress(path.read_bytes())
    o=8
    for _ in range(struct.unpack_from('<i',b,4)[0]):
        l,=struct.unpack_from('<i',b,o)
        name=b[o+4:o+4+l].decode()
        n,k=struct.unpack_from('<ii',b,o+4+l)
        o+=12+l
        if name==node:
            v=np.frombuffer(b,'<f4',n*8,o).reshape(-1,8).astype(float)
            return v[:,[0,2,1]],v[:,6:],np.frombuffer(b,'<i4',k,o+n*32).reshape(-1,3)[:,[0,2,1]]
        o+=n*32+k*4


def view(name,frame,rim,scale,texture,eye,size=(700,700)):
    """rim: Wood or Stone. texture: a picture of the wall, 5 m wide and 4 m high."""
    from entrance import boards, outline
    from mathutils.geometry import tessellate_polygon
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene
    s.render.engine='CYCLES'
    s.cycles.samples=16
    s.cycles.max_bounces=2
    s.world=bpy.data.worlds.new('w')
    s.world.color=(.03,.034,.032)
    s.view_settings.view_transform='Standard'
    skin=atlas()
    outer=[(-2.5/scale,0),(2.5/scale,0),(2.5/scale,4/scale),(-2.5/scale,4/scale)]
    ring=(boards() if rim=='Wood' else outline())[::-1]
    polys=[[Vector((x,z,0)) for x,z in q] for q in (outer,ring) if q]
    v=np.array([(x,0,z) for x,z in outer+ring])
    t=np.array(tessellate_polygon(polys))
    put(v*scale,t,np.column_stack([.5-v[:,0]*scale/5,v[:,2]*scale/4]),mat(bpy.data.images.load(texture)))
    put(np.array([[-9,0,0],[9,0,0],[9,9,0],[-9,9,0]],float),np.array([[0,1,2],[0,2,3]]),None,mat(color=(.09,.10,.08)))
    for node in ('Rim'+rim,)+(('Cracks',) if rim=='Stone' else ()):
        p,uv,t=raw(ROOT/'assets/room_mesh.bin.gz',node)
        put(p*scale,t,uv,mat(skin))
    n,fr=paper()
    g=np.arange((n+1)**2).reshape(n+1,n+1)
    q=np.stack([g[:-1,:-1],g[:-1,1:],g[1:,1:],g[1:,:-1]],-1).reshape(-1,4)
    v,u=np.divmod(np.arange((n+1)**2),n+1)
    put(fr[min(frame,len(fr)-1)]*scale,q,np.column_stack([u/n,.05+.95*v/n]),mat(bpy.data.images.load(str(ROOT/'assets/poster_fr.png'))))
    p,uv,t=raw(ROOT/'assets/entrance_mesh.bin.gz','Tunnel')
    eye=np.array(eye,float)
    a,b,c=(p*scale)[t].transpose(1,0,2)
    t=t[(np.cross(b-a,c-a)*(eye-a)).sum(1)>0]
    # The veil hides what is not behind the hole: here the wall does it.
    put((p-(0,.022,0))*scale,t,uv,mat(bpy.data.images.load(str(ROOT/'assets/entrance_tunnel.png')),1))
    for at,watts,c in (((.9,3.2,3.6),110,(1,.9,.7)),((0,.5*scale,1.1*scale),2,(1,.6,.25))):
        d=bpy.data.lights.new('l','AREA' if watts>9 else 'POINT')
        d.energy,d.color=watts,c
        o=bpy.data.objects.new('l',d)
        o.location=at
        o.rotation_euler=(Vector((0,0,1.2))-Vector(at)).to_track_quat('-Z','Y').to_euler()
        s.collection.objects.link(o)
    c=bpy.data.cameras.new('c')
    c.lens=30
    c.clip_start=.02
    o=bpy.data.objects.new('c',c)
    s.collection.objects.link(o)
    o.location=eye
    o.rotation_euler=(Vector((0,0,1.15*scale+.05))-Vector(eye)).to_track_quat('-Z','Y').to_euler()
    s.camera=o
    s.render.resolution_x,s.render.resolution_y=size
    s.render.filepath=name
    bpy.ops.render.render(write_still=True)


if __name__=='__main__':
    name,frame,rim,scale,texture,eye=sys.argv[1:7]
    view(name,int(frame),rim,float(scale),texture,[float(q) for q in eye.split(',')])
