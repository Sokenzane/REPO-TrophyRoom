"""Draws the poster, in English or French: python poster.py font.ttf en. The font is Anton (Open Font License)."""
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageChops
from math import *
from pathlib import Path
import numpy as np,sys
W,H=960,1520
F,LANG=sys.argv[1:3]
ROOT=Path(__file__).resolve().parents[2]
LINES=dict(fr=('EMPLOYÉ','DU MOIS','RENDEMENT : ACCEPTABLE','Le Taxman vous remercie.'),en=('EMPLOYEE','OF THE MONTH','PERFORMANCE: ACCEPTABLE','The Taxman thanks you.'))[LANG]
def font(s): return ImageFont.truetype(F,s)
im=Image.new('RGB',(W,H),'#e9d9b0');d=ImageDraw.Draw(im)
R='#b5382c';T='#1f5f5c';K='#231c18';G='#e8b23c';C='#f4e8c8'
d.rectangle((36,36,W-36,H-36),outline=T,width=10);d.rectangle((54,54,W-54,H-54),outline=R,width=4)
def fit(s,y,w,c,mx=200,X=W/2):
    z=mx
    while font(z).getlength(s)>w: z-=2
    d.text((X,y),s,font=font(z),fill=c,anchor='mm')
fit(LINES[0],188,700,R,150);fit(LINES[1],334,700,T,132)
# portrait window with sun rays
x0,y0,x1,y1=130,410,830,1130
p=Image.new('RGB',(x1-x0,y1-y0),T);q=ImageDraw.Draw(p);cx,cy=350,420
for i in range(24):
    a,b=2*pi*i/24,2*pi*(i+.5)/24
    q.polygon([(cx,cy),(cx+900*cos(a),cy+900*sin(a)),(cx+900*cos(b),cy+900*sin(b))],fill='#2e7f78')
q.ellipse((cx-265,cy-265,cx+265,cy+265),fill=G)
# semibot: round-topped can, two big eyes, a hinge of a mouth
O='#d9572e';OD='#a93b20'
q.rounded_rectangle((cx-215,cy+55,cx+215,cy+420),90,fill=OD)
q.rounded_rectangle((cx-165,cy-215,cx+165,cy+90),150,fill=O)
q.rounded_rectangle((cx-165,cy-60,cx+165,cy+90),40,fill=O)
q.rounded_rectangle((cx-190,cy+95,cx+190,cy+420),80,fill=O)
q.line((cx-165,cy+92,cx+165,cy+92),fill=K,width=16)
for s in(-1,1):
    ex=cx+s*74;q.ellipse((ex-66,cy-106,ex+66,cy+26),fill='#fbf6e6',outline=K,width=7)
    q.ellipse((ex-24+s*-6,cy-62,ex+24+s*-6,cy-14),fill=K);q.ellipse((ex-14,cy-56,ex,cy-42),fill='#fff')
q.polygon([(cx-26,cy+120),(cx+26,cy+120),(cx+14,cy+160),(cx+38,cy+300),(cx,cy+350),(cx-38,cy+300),(cx-14,cy+160)],fill=K)
q.rounded_rectangle((cx+70,cy+175,cx+165,cy+235),8,fill=C);q.line((cx+82,cy+195,cx+150,cy+195),fill=K,width=6);q.line((cx+82,cy+214,cx+130,cy+214),fill=K,width=6)
im.paste(p,(x0,y0));d.rectangle((x0,y0,x1,y1),outline=K,width=10)
# little trophy stamp: the only clue
d.rounded_rectangle((170,1172,790,1272),14,fill=K);d.text((W/2,1222),'SEMIBOT',font=font(78),fill=G,anchor='mm')
fit(LINES[2],1336,560,K,64,430);fit(LINES[3],1408,470,R,46,430)
sx,sy=836,1392;d.ellipse((sx-62,sy-62,sx+62,sy+62),outline=R,width=7)
d.polygon([(sx-26,sy-34),(sx+26,sy-34),(sx+18,sy+4),(sx+6,sy+14),(sx+6,sy+26),(sx+22,sy+34),(sx-22,sy+34),(sx-6,sy+26),(sx-6,sy+14),(sx-18,sy+4)],fill=R)
for s in(-1,1): d.arc((sx+s*30-16,sy-30,sx+s*30+16,sy+2),0,360,fill=R,width=6)
# age: folds, stains, worn edges
r=np.random.default_rng(4);a=np.asarray(im).astype('f4')/255
def noise(n): return np.asarray(Image.fromarray((r.random((H//n+2,W//n+2))*255).astype('u1')).resize((W,H),3)).astype('f4')/255
g=.55*noise(120)+.3*noise(30)+.15*noise(5)
y,x=np.mgrid[0:H,0:W];e=np.minimum(np.minimum(x,W-x),np.minimum(y,H-y))
m=1-.38*np.clip(g-.42,0,1)*1.6-.45*np.exp(-e/38.)*(.5+g)
for f in(H*.335,H*.67): m-=.16*np.exp(-((y-f-6*np.sin(x/90))/4.)**2)-.08*np.exp(-((y-f-9)/6.)**2)
m-=.12*np.exp(-((x-W*.5-4*np.sin(y/80))/3.5)**2)
a=a*m[...,None]*np.array([1,.965,.88]);im=Image.fromarray((np.clip(a,0,1)*255).astype('u1'));im=im.resize((768,1216),Image.Resampling.LANCZOS)
# The last rows are the paper's back.
out=Image.new('RGB',(768,1280),'#b9a47c');out.paste(im,(0,0))
b=np.asarray(out).astype('f4').copy();b[1216:]*=(1+.10*(r.random((64,768,1))-.5));b[1216:1220]=np.asarray(im)[-1:]
Image.fromarray(b.clip(0,255).astype('u1')).save(ROOT/f'assets/poster_{LANG}.png')
