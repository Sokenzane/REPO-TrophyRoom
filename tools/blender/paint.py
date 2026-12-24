"""Hand-drawn atlas tiles. Print coordinates start at the upper left."""
import sys
from pathlib import Path
from math import *
import numpy as np
sys.path.append(str(Path(sys.base_prefix)/'Lib/site-packages'))
from PIL import Image, ImageDraw, ImageFont

palette=dict(zip('ink coal steel silver cream bone gold brass ochre wood oak red wine orange blue teal mint aqua ice purple green moss lamp linen hem plaster rust paper copper velvet cord dark'.split(),
    ('13151d 28272b 515967 a4b0b3 fff1cf d5c19d ffcd64 b67a37 c79250 522e25 955439 '
     'cf3831 762334 e66b2b 3656a0 217976 65ad88 50e5d5 abe2e7 674377 23473a 767841 '
     'eeeeee a69a84 71604e a69774 783e27 b18958 cd6b3d 952639 9a886b 301f1e').split()))
palette={k:'#'+v for k,v in palette.items()}
tiles='wall parquet carpet door panel ceiling portrait sign banner shame velvetback'.split()
labels='coin timer skull rip one queen king ace dial roulette vend contract box vent exit guest'.split()


def uv(name,u,v):
    if ':' in name:
        from gallery_paint import cell
        return cell(name,u,v)
    if name in palette:
        i=list(palette).index(name)
        return ((i%8+.08+.84*u)/8,1-(i//8+.12+.76*v)/16)
    if name in labels:
        i=labels.index(name)
        return ((12+i%4+.08+.84*u)/16,1-(12+i//4+.08+.84*v)/16)
    i=tiles.index(name)+4
    return ((i%4+.035+.93*u)/4,1-(i//4+.035+.93*v)/4)


def draw(name):
    rng=np.random.default_rng(358+sum(map(ord,name)))
    im=Image.new('RGB',(480,480),'#352321')
    d=ImageDraw.Draw(im)
    gold,red,ink,white,brass,bone,green,wood=[palette[k] for k in 'gold red ink cream brass bone green wood'.split()]
    def box(x,y,w,h,c,r=0):
        d.rounded_rectangle((x,y,x+w,y+h),radius=r,fill=c)
    def oval(x,y,w,h,c): d.ellipse((x-w,y-h,x+w,y+h),c)
    def line(p,c,w=3): d.line(p,c,w,joint='curve')
    def poly(p,c): d.polygon(p,c)
    def text(x,y,s,size,c,font='impact'):
        f=ImageFont.truetype('C:/Windows/Fonts/'+font+'.ttf',size)
        d.text((x,y),s,c,font=f,anchor='mm')
    def diamond(x,y,w,h,c): poly([(x-w,y),(x,y-h),(x+w,y),(x,y+h)],c)
    def star(x,y,r,c,n=5):
        poly([(x+sin(pi*i/n)*r*(.46 if i%2 else 1),y-cos(pi*i/n)*r*(.46 if i%2 else 1))
              for i in range(2*n)],c)
    def trophy(x,y,k,c):
        for s in (-1,1):
            line([(x+s*k*a,y+k*b) for a,b in [(67,-78),(120,-78),(107,-28),(40,12)]],c,int(15*k))
        poly([(x+a*k,y+b*k) for a,b in [(-83,-101),(83,-101),(62,-14),(20,21),(10,22),(10,70),
              (67,82),(67,106),(-67,106),(-67,82),(-10,70),(-10,22),(-20,21),(-62,-14)]],c)
    def skull(x,y,k,c,b):
        oval(x,y-20*k,143*k,126*k,c)
        box(x-76*k,y+25*k,152*k,126*k,c,12*k)
        for s in (-1,1):
            oval(x+s*61*k,y,41*k,49*k,b)
            box(x+(s*28-8)*k,y+102*k,16*k,53*k,b)
        diamond(x,y+57*k,19*k,26*k,b)
    if name=='wall':
        box(0,0,480,480,'#375747')
        for x in range(0,481,80):
            line([(x,0),(x,480)],'#516248',2)
            for y in range((x//80%2)*80,481,160):
                for s in (-1,1):
                    line([(x,y-80),(x+s*76,y),(x,y+80)],'#67704b',2)
                    line([(x,y+38),(x+s*27,y+4),(x+s*20,y-12),(x+s*11,y-1)],'#70805c',4)
                    oval(x+s*16,y+27,6,6,'#707a56')
                diamond(x,y-12,9,26,'#81865a')
                diamond(x,y+45,5,8,'#96895d')
        for j in range(33):
            x=rng.integers(10,470)
            h=rng.integers(5,68)
            poly([(x-4,0),(x+8,0),(x,2*h),(x-2,h)],'#344634')
    if name=='parquet':
        for i in range(8):
            for j in range(8):
                x,y=i*60,j*60
                if (i+j)%2: continue
                for a,b in [(0,0),(60,0)]:
                    X=x+a
                    if X==480: X=0
                    c=['#805138','#724834','#925d3c','#83573d'][rng.integers(4)]
                    box(X+1,y+1,58,58,c)
                    for k in range(5,60,10):
                        p=[(X+1,y+k),(X+58,y+k)] if a else [(X+k,y+1),(X+k,y+58)]
                        line(p,'#493122',2)
                        line([(m+1,n+1) for m,n in p],'#9c6443',1)
        for i in range(550):
            x,y=rng.integers(480,size=2)
            line([(x,y),(x+14,y+1)],'#73462e',1)
    if name=='carpet':
        box(0,0,480,480,'#9b2730')
        for x in range(0,481,40):
            for y in range(0,481,40): diamond(x,y,17,17,'#842331')
        for x in (4,13,51,60,420,429,467,476):
            line([(x,0),(x,480)],'#d39a52',5 if x in (13,467) else 2)
        for y in range(0,481,40):
            for x in (32,448):
                diamond(x,y,12,17,'#dca650')
                diamond(x,y,6,10,'#823428')
        for y in (0,240,480):
            for w,c in [(107,'#b7673c'),(98,'#782730'),(88,'#b7673c'),(80,'#8e2632')]:
                diamond(240,y,w*1.52,w,c)
            star(240,y,70,'#c58a4d',8)
            star(240,y,51,'#742528',8)
            diamond(240,y,18,30,'#d6a35c')
        for j in range(980):
            x,y=rng.integers(480,size=2)
            line([(x,y),(x+rng.integers(2,20),y+1)],'#a74c3a',1)
    if name=='door':
        box(0,0,480,480,'#526461')
        for i in range(430):
            x,y=rng.integers(480,size=2)
            if i<355: x=rng.choice([rng.integers(24),480-rng.integers(21)])
            oval(x,y,rng.uniform(1,13),rng.uniform(1,6),'#824627' if i%3 else '#a26c41')
            line([(x,y),(x-2,y+rng.integers(1,45))],'#714936',2)
        for x,y in [(96,216),(311,102),(315,394),(125,284)]:
            for j in range(7):
                a=x+rng.integers(40)
                line([(a,y+j*3),(a-54,y+j*3+12)],'#adac8b',1)
        for x in (21,454):
            for y in range(22,465,70):
                oval(x,y,6,3,ink)
                oval(x,y-1,4,2,bone)
    if name in ('panel','ceiling','velvetback','sign','banner','shame'):
        base={'panel':'#5e3626','ceiling':'#655341','velvetback':'#592631','sign':'#303f39',
              'banner':'#742335','shame':'#383132'}[name]
        rim='#ac7740' if name!='ceiling' else '#876847'
        for a,c in [(0,ink),(6,rim),(11,wood),(32,base),(43,ink),(52,rim),(57,base)]:
            box(a,a,480-2*a,480-2*a,c,16 if a>35 else 1)
        if name=='panel':
            for j in range(270):
                x,y=rng.integers(470,size=2)
                line([(x,y),(x+1,y+100)],'#663d27',1)
        if name=='ceiling':
            diamond(240,240,140,140,'#574535')
            diamond(240,240,130,130,'#66523e')
            star(240,240,88,rim,8)
        if name in ('sign','banner'):
            trophy(240,234,1.22,gold)
            star(240,170,41,base)
            for s in (-1,1):
                line([(240,405),(240+139*s,349),(240+174*s,262)],brass,6)
                for i in range(5): diamond(240+s*(79+i*23),366-i*19,12,19,brass)
            for x in (25,455):
                for y in (26,454): oval(x,y,10,10,bone)
        if name=='shame':
            skull(240,236,1.06,bone,ink)
            for x in range(65,400,62):
                for y in (63,375): poly([(x,y),(x+31,y),(x+6,y+39),(x-25,y+39)],brass)
        if name=='velvetback':
            for i in range(36):
                a=tau*i/36
                line([(240,305),(240+170*cos(a),305+235*sin(a))],'#692d36',4)
    if name=='portrait':
        # The company collector as a severe, one-eyed tax terminal in tails.
        box(0,0,480,480,'#61392a')
        oval(240,208,171,178,'#a26539')
        for i in range(27):
            a=tau*i/27
            line([(240,208),(240+161*cos(a),208+169*sin(a))],'#bb8552',5)
        poly([(9,480),(48,356),(166,311),(310,311),(436,353),(480,480)],ink)
        for s in (-1,1):
            poly([(240,460),(240+s*136,323),(240+s*68,303)],'#4b4747')
            poly([(240,420),(240+s*63,311),(240,320)],bone)
        diamond(240,381,18,65,red)
        box(120,126,240,192,ink,39)
        box(133,139,215,152,'#80533a',32)
        box(144,149,190,126,ink,26)
        text(234,209,'$',132,gold)
        box(151,59,172,78,ink)
        box(151,107,172,23,'#9d362c')
        box(98,126,282,18,ink,7)
        oval(339,371,22,22,gold)
        star(339,371,18,wood)
        box(77,429,326,45,brass)
        text(240,450,'T A X M A N',36,ink)
    if name in labels:
        if name=='coin':
            box(0,0,480,480,gold)
            oval(240,240,228,228,brass)
            oval(240,240,203,203,gold)
            text(240,238,'$',367,wood)
        if name in ('timer','dial','roulette'):
            box(0,0,480,480,{'timer':white,'dial':brass,'roulette':ink}[name])
            for i in range(24):
                a=tau*i/24
                if name=='roulette':
                    d.pieslice((0,0,480,480),i*15,(i+1)*15,[red,ink,green,ink][i%4],gold,3)
                else:
                    line([(240+r*sin(a),240+r*cos(a)) for r in (150 if i%3==0 else 189,226)],ink,16)
        if name in ('skull','rip','one'):
            box(0,0,480,480,bone if name=='one' else palette['silver'])
            if name=='skull': skull(240,240,1.36,ink,palette['silver'])
            if name=='rip': text(240,232,'RIP',243,ink)
            if name=='one':
                text(240,245,'1',453,ink)
                line([(56,417),(425,60)],red,40)
        if name in ('ace','queen','king','contract'):
            box(0,0,480,480,white)
            if name=='contract':
                for i in range(6): box(44,55+i*43,365,14,ink)
                oval(272,352,118,100,red)
                line([(209,351),(261,398),(348,295)],white,28)
            else:
                c=ink if name!='queen' else red
                text(81,63,name[0].upper(),122,c)
                diamond(240,244,125,133,c)
                if name=='ace':
                    for x in (182,298): oval(x,278,70,55,c)
                    diamond(240,318,24,55,c)
                text(391,408,name[0].upper(),122,c)
        if name=='vend':
            box(0,0,480,480,ink)
            for i in range(3):
                for j in range(3):
                    x,y=54+i*139,22+j*105
                    box(x,y,81,89,[red,gold,green][(i+j)%3],15)
                    box(x,y+37,81,12,white)
            box(145,356,282,63,brass)
        if name in ('box','vent','exit','guest'):
            box(0,0,480,480,palette['paper'] if name=='box' else green)
            if name=='box':
                text(240,192,'↑ ↑',223,ink,'arialbd')
                box(70,344,340,31,ink)
            if name=='vent':
                for y in range(50,471,72): box(28,y,421,40,ink)
            if name=='exit':
                line([(259,94),(121,239),(259,386)],white,48)
                box(137,214,287,54,white)
            if name=='guest':
                for x in (100,240,380): star(x,240,78,gold)
    rgb=np.array(im,dtype=float)
    y,x=np.mgrid[:480,:480]/479
    edge=np.clip(np.minimum.reduce([x,y,1-x,1-y]),0,1)
    if name in tiles:
        gain=1.04-.32*np.exp(-edge*16)
        if name in ('wall','door'): gain-=.32*y**4
        if name=='wall': gain+=.19*np.sin(pi*x)**2*np.sin(pi*y)**3
        if name=='carpet': gain=.91-.24*(2*x-1)**6+.17*np.exp(-((x-.5)**2+(y-.5)**2)*7)
        if name=='parquet': gain=.86+.19*np.sin(x*pi)*np.sin(y*pi)
        for scale,amp in [(9,.075),(48,.041),(168,.04)]:
            cloud=Image.fromarray(rng.normal(0,amp,(scale,scale)).astype('f')).resize((480,480),Image.Resampling.BICUBIC)
            gain+=np.asarray(cloud)
        gain+=rng.normal(0,.067,(480,480))
        rgb*=gain[:,:,None]
        chipped=rng.random((480,480))<(.006+.052*np.exp(-edge*18))
        rgb[chipped]=rgb[chipped]*.47+np.array((95,77,51))
    return Image.fromarray(rgb.clip(0,255).astype('u1'))


def atlas():
    rgb=np.zeros((2048,2048,3),'u1')
    rng=np.random.default_rng(54)
    for i,c in enumerate(palette.values()):
        y,x=np.mgrid[:128,:256]
        light=1.11-.74*np.clip((y/128-.12)/.76,0,1)+.021*np.cos(x*.17)+rng.normal(0,.031,y.shape)
        if i in (list(palette).index('linen'),list(palette).index('hem')):
            # Plain cloth: a soft vertical shade and a fine weave, no streaks that read as wood grain.
            light=1.08-.5*np.clip((y/128-.12)/.76,0,1)+.018*((x//2+y//2)%2)+rng.normal(0,.012,y.shape)
        if i==list(palette).index('brass'):
            # The plaques are engraved in dark letters: plain aged metal, no grain behind them.
            light=1.12-.72*np.clip((y/128-.12)/.76,0,1)+rng.normal(0,.01,y.shape)
        tile=light[:,:,None]*Image.new('RGB',(1,1),c).getpixel((0,0))
        a,b=i%8*256,i//8*128
        rgb[b:b+128,a:a+256]=tile.clip(0,255).astype('u1')
    for name in tiles+labels:
        l,t=uv(name,0,0)
        r,b=uv(name,1,1)
        x,y,w=[round(t*2048) for t in (l,1-t,r-l)]
        pad=x%128
        tile=draw(name).resize((w,w),Image.Resampling.LANCZOS)
        n=512 if name in tiles else 128
        rgb[y-pad:y-pad+n,x-pad:x-pad+n]=np.pad(np.asarray(tile),((pad,n-w-pad),(pad,n-w-pad),(0,0)),mode='edge')
    return rgb
