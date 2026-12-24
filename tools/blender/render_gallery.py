"""Shots of the great hall, the shame room and the gallery. Same options as render.py."""
import sys
asked=[a for a in sys.argv[1:] if not a.startswith('-')]
sys.argv=[sys.argv[0],'none']+[a for a in sys.argv[1:] if a.startswith('-')]
from render import *
from render import draft, out
import render
from hall import *
from verify import HALL
ABSENT=('safes','bait','castle','market')
if 'all' in asked: ABSENT=(); asked.remove('all')
SPOTS=spots()
NEW=('ate_the_quota','jackpot')


def GLOW(): return material((1,.7,.3),.3,6)


def second():
    im=bpy.data.images.new('Papers',2048,2048,alpha=False)
    px=np.ones((2048,2048,4),'f'); px[:,:,:3]=np.asarray(Image.open(ROOT/'assets/room_papers.jpg'))[::-1]/255
    im.pixels.foreach_set(px.ravel()); im.update()
    m=material((1,1,1),.55); t=m.node_tree
    x=t.nodes.new('ShaderNodeTexImage'); x.image=im
    t.links.new(x.outputs[0],t.nodes['Principled BSDF'].inputs['Base Color'])
    return m


def board(name,x,y,yaw):
    f=lambda z:ImageFont.FreeTypeFont('/tmp/anton.ttf',z)
    im=Image.new('RGB',(900,250),'#c9a24c'); d=ImageDraw.Draw(im)
    d.rounded_rectangle((14,14,885,235),16,outline='#4a3010',width=6)
    d.text((450,72),'À DÉBLOQUER AVEC',font=f(50),anchor='mm',fill='#4a3010')
    d.text((450,160),name,font=f(92),anchor='mm',fill='#2a1a0c')
    px=np.ones((250,900,4),'f'); px[:,:,:3]=np.asarray(im)[::-1]/255
    b=bpy.data.images.new('b'+name,900,250); b.pixels.foreach_set(px.ravel()); b.update()
    m=material((1,1,1),.5); t=m.node_tree; q=t.nodes.new('ShaderNodeTexImage'); q.image=b
    t.links.new(q.outputs[0],t.nodes['Principled BSDF'].inputs['Base Color'])
    w,h=.455,.115
    me=bpy.data.meshes.new('b'); me.from_pydata([(w,0,-h),(-w,0,-h),(-w,0,h),(w,0,h)],[],[(0,1,2,3)])
    me.uv_layers.new().data.foreach_set('uv',[0,0,1,0,1,1,0,1]); me.materials.append(m)
    a=radians(yaw)
    o=obj('b',me,(x+sin(a)*.0215,y,.50)); o.rotation_euler.z=-a
    light((x+sin(a)*.8,y,1.5),9,(1,.85,.6),.2,(x,y,.5),50)


def scene(name,eye,reach,dim=1):
    start()
    global sc,cache
    sc,cache=render.sc,render.cache
    if not draft: sc.cycles.samples=24
    sc.world.color=(.05,)*3
    sc.view_settings.exposure=.55
    paint=second()
    for part in HALL:
        put(part)
        if part.startswith(('Paper','Sign')):
            cache[part].materials.clear()
            cache[part].materials.append(material((1,.76,.45),.3,.6 if any(part=='SignLamp%d'%i and m[0] in ABSENT for i,m in enumerate(MODS)) else 5) if part.startswith('SignLamp') else paint)
    shadow=material((.004,.004,.005),.5)
    E=Vector((*eye[:2],0))
    def lit(p,*a):
        if (Vector((p[0],p[1],0))-E).length<reach: light(p,*a)
    for k,(x,y,yaw,stand,section,mod) in SPOTS.items():
        put(stand,(x,y,0),yaw)
        if mod in ABSENT:
            o=put(k,(x,y,TOP),yaw)
            o.data=o.data.copy(); o.data.materials.clear(); o.data.materials.append(shadow)
            continue
        won=k not in ('deepest','crown','ultra_rare','starved')
        new=name.startswith('new') and k in NEW
        put(k if won and not new else 'Sheet',(x,y,TOP),yaw)
        if new: beam(x,y,yaw,TOP,eye,3.8 if section=='fame' else 3)
        if section=='fame':
            s=-1 if x<0 else 1
            lit((x-s*1.0,y,3.3),330,(1,.86,.66),.12,(x,y,1.15),40)
        elif section=='shame':
            a=radians(yaw); lit((x+sin(a)*.9,y+cos(a)*.9,2.9),110,(.72,.88,1),.12,(x,y,1.4),46)
    for i,m in enumerate(MODS):
        s,y=alcove(i); x=s*HALF; back=s*(HALF+DEEP)
        rgbc=tuple((int(m[2][j:j+2],16)/255)**2.2 for j in (1,3,5))
        soft=tuple(.55+.45*c for c in rgbc)
        if m[0] in ABSENT:
            lit((back-s*.42,y,1.02),42,soft,.35,(back,y,1.55)); board(m[1],x+s*.17,y,-90*s)
            put('Rope',(x+s*.22,y,0),-90*s)
        else:
            lit((x+s*.55,y,2.72),330,(1,.88,.70),.15,(x+s*1.62,y,1.05),64)
            lit((x+s*.9,y,2.85),480,soft,.2,(back,y,1.9),100)
        lit((x-s*.42,y,3.45),40 if m[0] in ABSENT else 110,(1,.85,.62),.3,(x,y,3.05),80)
    if name.startswith('new'):
        for k in NEW:
            x,y,yaw,*_=SPOTS[k]
            side=1.16 if x>0 else -1.16
            path=[(side,4.3),(side,y),(x+sin(radians(yaw))*.95,y)]
            far=0
            for (a,b),(c,d) in zip(path,path[1:]):
                n=int(hypot(c-a,d-b)/.8)
                for i in range(n):
                    p=(a+(c-a)*i/n,b+(d-b)*i/n,0)
                    put('Stud',p)
                    put('StudGlow',p).data.materials[0]=GLOW()
                    lit((p[0],p[1],.12),.25,(1,.75,.35),.03,(p[0],p[1],0))
    for x,y in LAMPS:
        lit((x,y,2.9),170*dim,WARM,1.0,(x,y,0)); lit((x,y,2.83),36*dim,WARM,2,(x,y,4.1))
    for x,y in CORRIDOR: lit((x,y,3.36),85,WARM,.6,(x,y,0))
    for x,y in TUBES: lit((x,y,2.55),52,COOL,1.4,(x,y,0))
    lit((-WIDE+.7,DOOR,3.2),80,COOL,.4,(-WIDE,DOOR,2.6),80)
    lit((0,NEAR-1.2,2.7),40,WARM,.8,(0,NEAR,1))
    lit((0,END+1.2,3.2),200,(1,.85,.6),.5,(0,END,1.7),90)


shots={
 'hall':((1.5,5.45,1.75),(-.45,-4.0,1.45),19,24,1584,922,0),
 'gallery':((1.1,-9.3,1.7),(-.75,-16.5,1.55),17,20,1584,922,0),
 'absent':((-1.0,-10.0,1.62),(3.0,-13.1,1.6),21,20,1584,922,0),
 'alcoves':((1.25,-7.0,1.62),(-3.2,-9.9,1.6),20,20,1584,922,0),
 'new':((.3,-6.0,1.68),(.25,-13,1.45),22,20,1584,922,0),
 'new-pet':((-1.3,-20.2,1.66),(3.6,-21.3,1.5),24,14,1584,922,0),
 'left':((0,-13,1.7),(-4.35,-12.05,1.6),13,9,1584,922,0),
 'right':((-0,-16.6,1.7),(4.35,-16.6,1.6),13,9,1584,922,0),
 'castle':((-.9,-10.0,1.7),(4.35,-10.2,1.8),16,7,1584,922,0),
 'shame':((-5.45,-5.1,1.68),(-10.2,-5.6,1.42),15,9,1584,922,0),
}
for k,(eye,to,lens,reach,w,h,_) in shots.items():
    if asked and k not in asked: continue
    scene(k,eye,reach)
    shoot(k,eye,to,lens,w,h)
if not asked or 'plan' in asked:
    mid=((-11.3+WIDE)/2,(NEAR+END)/2)
    scene('plan',(*mid,0),99,.8)
    for x,y in LAMPS+CORRIDOR+TUBES: light((x,y,2.35),70,(1,.93,.82),2.5,(x,y,0))
    sc.view_settings.exposure=-.1
    cam=bpy.data.cameras.new('plan'); sc.camera=obj('plan',cam,(*mid,30))
    sc.camera.rotation_euler=(0,0,radians(90))
    cam.type='ORTHO'; cam.ortho_scale=NEAR-END+1.2; cam.clip_start=30-2.38
    sc.render.resolution_x,sc.render.resolution_y=2400,round(2400*17.4/(NEAR-END+1.2))
    sc.render.resolution_percentage=50 if draft else 100
    sc.render.filepath=str(out/'plan.png'); bpy.ops.render.render(write_still=True)
