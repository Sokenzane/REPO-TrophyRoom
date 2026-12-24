"""Second texture: one wallpaper per mod, the shame room's walls and the painted signs. 4 x 3 papers of 512, then 16 signs of 512 x 128."""
from math import *
import numpy as np
from PIL import Image, ImageDraw, ImageFont

# id, name on the sign, accent, wall, motif. The order is the order of the alcoves: a new mod goes at the end.
MODS=[
    ('casino','CASINO HEIST','#2fbf71','#1d5a3d'),
    ('safes','SAFE CRACKING','#f08a2c','#6b3d1c'),
    ('lottery','DEATH LOTTERY','#e9d9b6','#57313f'),
    ('castle','BOUNCY CASTLE','#ffd23f','#2c5596'),
    ('vending','VENDING MACHINES','#ff4b3e','#7a2622'),
    ('bait','MONSTER BAIT','#ff4fa0','#6e2850'),
    ('cursed','CURSED VALUABLES','#a773ff','#452c71'),
    ('taxman','TAXMAN CONTRACTS','#ffc22e','#6a5220'),
    ('market','BLACK MARKET','#ff3b3b','#3a2026'),
    ('pet','COMPANY PET','#4fe3b0','#1f6153'),
]
PAPERS=[m[0] for m in MODS]+['shame','hoarding']
SIGNS=[m[0] for m in MODS]+['shame','soon']


def cell(name,u,v):
    """u to the right, v down, both from 0 to 1."""
    kind,key=name.split(':')
    if kind=='paper':
        i=PAPERS.index(key)
        return (i%4+.004+.992*u)/4,1-(i//4+.004+.992*v)/4
    i=SIGNS.index(key)
    return (i%4+.01+.98*u)/4,1-(12+i//4+.03+.94*v)/16


def mix(a,b,t):
    a,b=[np.array([int(c[i:i+2],16) for i in (1,3,5)]) for c in (a,b)]
    return '#%02x%02x%02x'%tuple(int(x) for x in a+(b-a)*t)


def motif(d,key,x,y,c,k):
    """A small repeating drawing, tone on tone."""
    def dia(w,h,f=c): d.polygon([(x-w,y),(x,y-h),(x+w,y),(x,y+h)],f)
    def disc(r,f=c,ox=0,oy=0): d.ellipse((x+ox-r,y+oy-r,x+ox+r,y+oy+r),f)
    if key=='casino':
        if (k%2)==0: dia(15,21)
        else:
            disc(9,c,-9,3); disc(9,c,9,3); d.polygon([(x-17,y+1),(x+17,y+1),(x,y-22)],c); d.polygon([(x-7,y+22),(x+7,y+22),(x,y+2)],c)
    elif key=='safes':
        d.ellipse((x-19,y-19,x+19,y+19),outline=c,width=4)
        for i in range(8): d.line([(x+11*cos(i*pi/4),y+11*sin(i*pi/4)),(x+17*cos(i*pi/4),y+17*sin(i*pi/4))],c,3)
        disc(4)
    elif key=='lottery':
        d.rounded_rectangle((x-23,y-13,x+23,y+13),5,c); d.line([(x-9,y-10),(x-9,y+10)],MODS[2][3],3)
    elif key=='castle':
        d.polygon([(x-18,y+17),(x-18,y-14),(x-9,y-14),(x-9,y-5),(x-4,y-5),(x-4,y-14),(x+4,y-14),(x+4,y-5),(x+9,y-5),(x+9,y-14),(x+18,y-14),(x+18,y+17)],c)
    elif key=='vending':
        d.rounded_rectangle((x-11,y-19,x+11,y+19),6,c); d.line([(x-11,y+2),(x+11,y+2)],MODS[4][3],6)
    elif key=='bait':
        for r in (20,13,6): d.arc((x-r,y-r+6,x+r,y+r+6),200,340,c,4)
        disc(3,c,0,7)
    elif key=='cursed':
        dia(19,23); d.ellipse((x-9,y-5,x+9,y+5),MODS[6][3]); disc(3)
    elif key=='taxman':
        disc(19); disc(14,MODS[7][3]); d.text((x,y),'$',c,font=ImageFont.truetype(FONT,24),anchor='mm')
    elif key=='market':
        d.line([(x-15,y-15),(x+15,y+15)],c,5); d.line([(x+15,y-15),(x-15,y+15)],c,5)
    elif key=='pet':
        disc(11,c,0,6)
        for ox,oy in ((-14,-4),(-5,-13),(6,-13),(15,-4)): disc(5.5,c,ox,oy)


FONT='/tmp/anton.ttf'


def picture(font=None):
    global FONT
    if font: FONT=font
    out=Image.new('RGB',(2048,2048),'#201a18')
    for i,key in enumerate(PAPERS):
        rng=np.random.default_rng(90+i)
        if key=='hoarding':
            im=Image.new('RGB',(512,512))
            d=ImageDraw.Draw(im)
            for j in range(5):
                c=['#8a6238','#9b7143','#7d5730','#94693b','#855c33'][j]
                d.rectangle((j*102.4,0,(j+1)*102.4,512),c)
                for _ in range(60):
                    x=j*102.4+rng.uniform(4,98); y=rng.uniform(0,480)
                    d.line([(x,y),(x+rng.uniform(-2,2),y+rng.uniform(20,110))],mix(c,'#3a2413',.35),1)
                d.line([(j*102.4,0),(j*102.4,512)],'#2a1a10',5)
                for y in (26,486): d.ellipse((j*102.4+46,y-4,j*102.4+54,y+4),'#2b2420')
        else:
            base,accent=('#4a434b','#322d35') if key=='shame' else (MODS[i][3],MODS[i][2])
            im=Image.new('RGB',(512,512),base)
            d=ImageDraw.Draw(im)
            if key=='shame':
                for _ in range(2600):
                    x,y=rng.integers(512,size=2); r=rng.uniform(1,6)
                    d.ellipse((x-r,y-r,x+r,y+r),mix(base,'#6b626b' if rng.random()<.5 else accent,rng.uniform(.1,.5)))
                for _ in range(9):
                    x,y=rng.uniform(0,512),rng.uniform(-60,300); a=1.4
                    for _ in range(14):
                        a+=rng.uniform(-.5,.5); X,Y=x+26*cos(a),y+26*sin(a); d.line([(x,y),(X,Y)],'#262127',3); x,y=X,Y
                for g in range(4):
                    x=60+g*125; y=rng.uniform(300,420)
                    for t in range(5):
                        if t<4: d.line([(x+t*11,y),(x+t*11+rng.uniform(-3,3),y+38)],'#8c828a',3)
                        else: d.line([(x-7,y+31),(x+42,y+7)],'#8c828a',3)
            else:
                for s in range(0,512,128): d.rectangle((s,0,s+63,512),mix(base,'#000000',.10))
                c=mix(base,accent,.42)
                for r in range(6):
                    for q in range(5):
                        x=(q*128+(64 if r%2 else 0))
                        y=43+r*85.3
                        motif(d,key,x,y,c,q+r)
                        if x==0: motif(d,key,512,y,c,q+r)
        a=np.asarray(im,float)
        y,x=np.mgrid[:512,:512]/511
        gain=1.05-.38*y**5-.12*(1-y)**6
        for scale,amp in ((7,.07),(40,.035)):
            gain+=np.asarray(Image.fromarray(rng.normal(0,amp,(scale,scale)).astype('f')).resize((512,512),Image.Resampling.BICUBIC))
        gain+=rng.normal(0,.03,(512,512))
        out.paste(Image.fromarray((a*gain[:,:,None]).clip(0,255).astype('u1')),(i%4*512,i//4*512))
    for i,key in enumerate(SIGNS):
        text,accent=('WALL OF SHAME','#d9cfd6') if key=='shame' else ('COMING SOON','#ffd23f') if key=='soon' else (MODS[i][1],MODS[i][2])
        im=Image.new('RGB',(1024,256),'#171314')
        d=ImageDraw.Draw(im)
        d.rounded_rectangle((16,16,1007,239),26,outline=accent,width=9)
        size=150
        while d.textlength(text,ImageFont.truetype(FONT,size))>850: size-=2
        d.text((512,128),text,accent,font=ImageFont.truetype(FONT,size),anchor='mm')
        for x in (52,972): d.ellipse((x-9,119,x+9,137),accent)
        out.paste(im.resize((512,128),Image.Resampling.LANCZOS),(i%4*512,1536+i//4*128))
    return out


if __name__=='__main__':
    import sys
    picture(sys.argv[2] if len(sys.argv)>2 else None).save(sys.argv[1])
