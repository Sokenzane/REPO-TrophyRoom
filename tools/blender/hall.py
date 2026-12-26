"""A fraying private museum in a company basement: a hall for the game's trophies, the shame room, and a gallery with one alcove per mod."""
from model import *
from awards import IDS
from gallery_paint import MODS
import csv
from contextlib import contextmanager
import random

TOP=1.08
HIGH=3.8
# The hall runs from the exit door (y max) to the gallery (y min). The gallery grows by one bay for every two mods.
WIDE,NEAR,FAR=4.8,6.0,-6.6
HALF,PIER,BAY,DEEP=2.0,.36,3.2,2.65
SHAME_ROOM=(-11.2,-7.9,-5.1,-2.9)   # x0, y0, x1, y1
DOOR=-5.4                            # the shame room's opening, along the hall's left wall
OPENING=1.7
BAYS=(len(MODS)+1)//2
END=FAR-PIER-BAYS*BAY-.5
# Which trophies stand in which alcove.
INSIDE={'casino':['house_loses'],'safes':['soft_touch'],'lottery':['jackpot'],'castle':['party_pooper'],'vending':['exact_change'],
    'bait':['dinner_bell'],'cursed':['bad_idea'],'taxman':['overachiever'],'market':['regular_customer'],'pet':['good_boy','ate_the_quota']}
FAME=[(x,y,90 if x<0 else -90) for y in (4.3,2.3,.3,-1.7,-3.7) for x in (-3.5,3.5)]
# Eight niches: the base game's six, then the ones that need a mod.
SHAME=[(-10.75,-4.65,90),(-10.75,-6.15,90)]+[(x,y,a) for x in (-9.25,-7.8,-6.35) for y,a in ((-3.35,180),(-7.45,0))]
CLEAR=(1.72,1.34)                    # the button that clears the trophies: x and height, on the exit door's wall
CLEAR_Z=.055                          # the button in its box
LAMPS=[(0,y) for y in (4.1,.2,-3.7)]
CORRIDOR=[(0,FAR-PIER-BAY*(k+.5)) for k in range(BAYS)]
TUBES=[(-8.1,-4.3),(-8.1,-6.5)]
random.seed(472)


def alcove(i):
    """Side of the corridor (sign of x) and middle of an alcove."""
    return (-1 if i%2==0 else 1),FAR-PIER/2-BAY*(i//2+.5)


def spots():
    """id -> x, y, yaw, node, section, mod"""
    out={}
    fame=IDS[:10]
    shame=IDS[10:18]
    for k,(x,y,a) in zip(fame,FAME): out[k]=(x,y,a,'Pedestal','fame','')
    for k,(x,y,a) in zip(shame,SHAME): out[k]=(x,y,a,'ShameFrame','shame',{'bad_beat':'casino','starved':'pet'}.get(k,''))
    for i,m in enumerate(MODS):
        s,y=alcove(i)
        own=INSIDE[m[0]]
        for j,k in enumerate(own):
            out[k]=(s*(HALF+1.62),y+(j-(len(own)-1)/2)*1.24,-90*s,'Pedestal','guest',m[0])
    return out


def places():
    with (ROOT/'assets/places.csv').open('w',newline='',encoding='ascii') as f:
        rows=csv.writer(f,lineterminator='\n')
        rows.writerow('id,section,node,x,y,z,yaw,topY,plaqueX,plaqueY,plaqueZ,plaqueWidth,plaqueHeight,plaquePitch'.split(','))
        where=spots()
        for key in IDS:
            x,z,yaw,stand,section,_=where[key]
            rows.writerow([key,section,stand,round(x,3),0,round(z,3),yaw,TOP,
                round(x+.362*sin(radians(yaw)),4),.84,round(z+.362*cos(radians(yaw)),4),.52,.184,-18])


def layout():
    """assets/layout.csv: what Room.cs and verify.py need to know about the building. Boxes are centre and size, in Unity's axes."""
    rows=[]
    def solid(x,y,sx,sy,low=0,high=HIGH,name='wall'): rows.append(['solid',name,x,(low+high)/2,y,sx,high-low,sy])
    def light(kind,name,x,y,z,a=0): rows.append([kind,name,x,z,y,a,0,0])
    t=.5
    x0,y0,x1,y1=SHAME_ROOM
    left,right=x0-t,HALF+DEEP+t
    mid,length=(NEAR+END)/2,NEAR-END+2*t
    solid((left+right)/2,mid,right-left,length,-t,0,'floor')
    solid((left+right)/2,mid,right-left,length,HIGH,HIGH+t,'ceiling')
    # Great hall.
    solid(WIDE+t/2,(NEAR+FAR)/2,t,NEAR-FAR)
    solid(0,NEAR+t/2,2*WIDE+2*t,t)
    a,b=DOOR-OPENING/2,DOOR+OPENING/2
    gap=-WIDE-x1
    solid(-WIDE-gap/2,(b+NEAR)/2,gap,NEAR-b)
    solid(-WIDE-gap/2,(a+min(FAR,y0))/2,gap,a-min(FAR,y0))
    solid(-WIDE-gap/2,DOOR,gap,OPENING,2.55)
    for s in (-1,1):
        solid(s*(HALF+DEEP/2+.1),FAR-PIER/2,DEEP+.3,PIER)
        solid(s*(HALF+.02),FAR+.2,.42,.42)
    solid(0,FAR-.1,2*HALF,.2,2.7)
    # Shame room.
    solid((x0+x1)/2,y1+t/2,x1-x0+t,t)
    solid((x0+x1)/2,y0-t/2,x1-x0+t,t)
    solid(x0-t/2,(y0+y1)/2,t,y1-y0+2*t)
    solid(-8.1,-5.4,1.5,.42,0,.48,'bench')
    rows.append(['shut','',-WIDE+.06,1.3,DOOR,.12,2.6,OPENING])
    # Gallery.
    solid(0,END-t/2,2*HALF+t,t)
    for s in (-1,1):
        solid(s*(HALF+DEEP+t/2),(FAR+END)/2,t,FAR-END+t)
        for k in range(1,BAYS+1): solid(s*(HALF+DEEP/2-.05),FAR-PIER/2-BAY*k,DEEP+.16,PIER)
        solid(s*(HALF+DEEP/2),(END+FAR-PIER-BAYS*BAY)/2,DEEP,.5)
        solid(s*1.15,END+.55,.8,.45,0,.95,'barrier')
        solid(s*4.2,5.35,.72,.72,0,1,'plant')
    solid(4.3,-5.66,.75,1.5,0,1.05,'cartons')
    solid(0,NEAR-.15,1.42,.3,0,2.4,'door')
    for x,y in LAMPS: light('lamp','hall',x,y,2.7)
    for x,y in CORRIDOR: light('lamp','corridor',x,y,3.0)
    for x,y in TUBES: light('lamp','tube',x,y,2.4)
    light('exit','',0,NEAR-.26,1.15)
    light('clear','',CLEAR[0],NEAR,CLEAR[1],180)
    for i,m in enumerate(MODS):
        s,y=alcove(i)
        rows.append(['alcove',m[0],s*HALF,0,y,-90*s,BAY-PIER,DEEP])
    with (ROOT/'assets/layout.csv').open('w',newline='',encoding='ascii') as f:
        out=csv.writer(f,lineterminator='\n')
        out.writerow('kind name x y z a b c'.split())
        for r in rows: out.writerow(r[:2]+[round(float(v),4) for v in r[2:]])


def floor_sign():
    node('FloorSign')
    for s in (-1,1):
        with at((s*.159,0,.301),s*7,Y):
            rect((0,0,0),(.038,.044,.596),'oak',.006)
        rect((s*.125,0,.026),(.069,.424,.052),'wood',.009)
    with at((0,0,.809),-4,X):
        rect((0,0,0),(.558,.084,.524),'wood',.017)
        for s in (-1,1):
            with at(angle=90-90*s): panel(0,.043,0,.533,.49,'sign')
    rect((0,0,.294),(.33,.04,.043),'brass')


def plaque():
    with at((0,.34,.833),18,X):
        rect((0,-.021,0),(.638,.074,.25),'dark',.013)
        rect((0,.012,0),(.617,.015,.232),'gold',.005)
        rect((0,.019,0),(.535,.004,.198),'brass')
        for s in (-1,1): wheel((s*.284,.024,0),.012,.01,'wood',6)


def fixtures():
    node('Pedestal')
    loft((0,0,0),[(0,0),(.356,0),(.365,.031),(.365,.094),(.33,.127),(.323,.151),
         (.28,.177),(.242,.76),(.281,.902),(.296,.94),(.343,.965),(.351,1.024),
         (.327,1.044),(.324,TOP),(0,TOP)],
         ['wood','oak','dark','wood','brass','oak','wood','wood','brass','oak','dark','gold','velvet','wine'],12,.26)
    for a in range(0,360,90):
        with at(angle=a):
            for x in (-.179,.179):
                with at((x,.26,.467),4,X):
                    rect((0,0,0),(.044,.045,.58),'oak')
            with at((0,.266,.444),4,X):
                panel(0,0,0,.294,.512,'panel')
            rect((0,.324,1.001),(.14,.045,.043),'brass')
    plaque()
    node('ShameFrame')
    rect((0,-.288,1.445),(1.057,.092,1.592),'dark',.018)
    panel(0,-.239,1.534,.97,1.342,'velvetback')
    for s in (-1,1):
        rect((s*.504,-.222,1.47),(.072,.083,1.55),'oak',.013)
        rect((s*.458,-.195,1.47),(.019,.052,1.53),'brass',.005)
        with at((s*.233,0,.806)):
            tube([(0,-.279,-.257),(0,-.132,-.13),(0,.24,.191)],.034,'steel',6,X)
    rect((0,-.222,2.231),(1.138,.118,.089),'brass',.014)
    with at((0,-.16,1.951),4,Y):
        rect((0,0,0),(.302,.034,.298),'wood',.008)
        panel(0,.018,0,.292,.286,'shame')
    rect((0,.007,1.011),(.845,.704,.123),'wood',.022)
    rect((0,.009,1.067),(.821,.68,.026),'brass',.005)
    plaque()


def paper(x,y,z,w,h,name):
    """A face of the second texture. It lives in a node of its own, next to the one being built, with its own material."""
    with beside('Paper'): panel(x,y,z,w,h,name)


@contextmanager
def beside(kind):
    import model
    kept=model.group
    node(kind+(kept[6:] if kept.startswith('Alcove') else {'RoomShame':'Shame','Room':'Shame','Corridor':'End'}[kept]))
    try: yield
    finally: node(kept)


def wall(x,y,angle,length,skin='wall',low=0,high=HIGH,step=1.6):
    """A straight wall seen from its +Y side: wainscot, rail, paper and cornice. low > 0 is a header over an opening."""
    count=max(1,round(length/step))
    w=length/count
    with at((x,y,0),angle):
        for i in range(count):
            q=-length*.5+(i+.5)*w
            z=max(low,1.14)
            (paper if ':' in skin else panel)(q,0,(z+high)/2,w,high-z,skin)
            if not low:
                for s in (-1,1): panel(q+s*w/4,0,.57,w/2,1.14,'panel')
        trims=[(.161,.091,.081,'dark'),(.036,.105,.167,'oak'),(.12,.07,1.116,'wood'),(.024,.107,1.18,'brass'),(.072,.114,1.224,'oak')] if not low else []
        for h,d,z,c in trims+[(.29,.091,high-.145,'wood'),(.064,.12,high-.305,'brass'),(.124,.204,high-.056,'oak')]:
            rect((0,d*.5,z),(length,d,h),c)
        if low: return
        for i in range(count+1):
            q=-length*.5+i*w
            rect((min(max(q,-length*.5+.028),length*.5-.028),.036,.597),(.056,.067,1.087),'wood')
        if skin!='wall': return
        for i in range(1,count,2):
            for s in (-1,1):
                v=random.uniform(.04,.18)
                with at((-length*.5+i*w+s*.2,.003,random.uniform(1.63,3.1)),random.uniform(-25,25),Y):
                    cut([(-v,0),(-v*.3,v*.53),(-v*.39,v*.79),(v*.28,v*1.84),(v*.61,v*.52),(v,.3*v),(0,-v*.22)],0,.002,'plaster')
                    with at((0,.002,.22*v),-33,X): cut([(-v,.03*v),(0,-.52*v),(v,.06*v)],0,.003,'moss')


def tiled(x0,y0,x1,y1,high=HIGH,lid='ceiling'):
    nx,ny=max(1,round((x1-x0)/1.9)),max(1,round((y1-y0)/1.9))
    w,d=(x1-x0)/nx,(y1-y0)/ny
    for i in range(nx):
        for j in range(ny):
            x,y=x0+(i+.5)*w,y0+(j+.5)*d
            floor(x,y,0,w,d,'parquet')
            with at((x,y,high),180,X): floor(0,0,0,w,d,lid)


def runner(x,y0,y1,w):
    n=max(1,round((y1-y0)/1.83))
    for j in range(n): floor(x,y0+(j+.5)*(y1-y0)/n,.009,w,(y1-y0)/n,'carpet')
    for y,s in ((y0,-1),(y1,1)):
        for i in range(30): rect((x+w*(i/29-.5)*.98,y+s*.03,.006),(.031,random.uniform(.045,.109),.01),'cord')


def arch(w,base,spring,top,rise):
    """The front board over an opening of width w, its lower edge a flat arch."""
    path=[(-w/2,top),(-w/2,spring)]+[(w/2*cos(pi*(1-t/14)),spring+rise*sin(pi*t/14)) for t in range(1,14)]+[(w/2,spring),(w/2,top)]
    cut(path,0,.09,base)
    tube([(x,.052,z) for x,z in path[1:-1]],.022,'gold',6,Y)


def post(x,y,h,r=.2):
    loft((x,y,0),[(0,0),(r*1.18,0),(r*1.18,.1),(r,.13),(r,.29),(r*.75,.34),(r*.64,.4),(r*.56,h-.5),(r*.82,h-.38),(r*1.06,h-.32),(r*1.06,h),(0,h)],
         ['wood','dark','brass','oak','wood','oak','oak','gold','wood','oak','wood'],12,.53)


def sign(x,y,z,w,name,angle=0):
    """A painted board with its own small brass lamp."""
    with at((x,y,z),angle):
        h=w/4
        rect((0,.022,0),(w+.07,.044,h+.07),'dark',.012)
        with beside('Sign'): panel(0,.0455,0,w,h,name)
        for s in (-1,1): tube([(s*w*.3,.03,h/2+.03),(s*w*.3,.10,h/2+.12),(s*w*.3,.21,h/2+.13)],.009,'brass',6,X)
        rod((-w*.36,.21,h/2+.13),(w*.36,.21,h/2+.13),.028,'brass',10)
        with beside('SignLamp'): rect((0,.205,h/2+.10),(w*.68,.03,.012),'lamp')


def hall():
    node('Room')
    tiled(-WIDE,FAR,WIDE,NEAR)
    long=NEAR-FAR
    wall(WIDE,(NEAR+FAR)/2,90,long)
    # The left wall opens onto the shame room.
    a,b=DOOR-OPENING/2,DOOR+OPENING/2
    wall(-WIDE,(b+NEAR)/2,-90,NEAR-b)
    if a-FAR>.05: wall(-WIDE,(a+FAR)/2,-90,a-FAR)
    wall(-WIDE,DOOR,-90,OPENING,low=2.55)
    wall(0,NEAR,180,2*WIDE)
    side=WIDE-HALF
    for s in (-1,1): wall(s*(HALF+side/2),FAR,0,side)
    wall(0,FAR,0,2*HALF,low=2.95)
    rect((0,FAR-.05,3.28),(2*HALF,.08,.68),'oak')
    with at((0,FAR+.05,0)): arch(2*HALF,'wine',2.72,3.05,.26)
    for s in (-1,1): post(s*(HALF+.02),FAR+.2,3.1)
    runner(0,FAR+.15,NEAR-.25,1.9)
    for y in (-4.7,-1.55,1.6,4.75): rect((0,y,3.72),(2*WIDE-.09,.158,.155),'wood',.018)
    for x in (-2.4,2.4):
        rect((x,(NEAR+FAR)/2,3.68),(.2,long-.1,.22),'wood',.025)
        rect((x,(NEAR+FAR)/2,3.56),(.224,long-.1,.045),'brass',.01)
    # Between the pedestals, behind them: pennants on one side, the collector and more pennants on the other.
    for x,a in ((-WIDE,-90),(WIDE,90)):
        for y in (3.3,-.7) if x<0 else (3.3,1.3,-.7,-2.7):
            with at((x+(.13 if x<0 else -.13),y,2.42),a):
                rod((-.5,0,.72),(.5,0,.72),.03,'brass')
                panel(0,.023,0,.8,1.36,'banner',16,5,lambda u,v:.024*sin(u*6*pi+.2*v))
                cut([(-.4,-.68),(.4,-.68),(0,-.9)],.023,.014,'wine')
                for s in (-1,1): ball((s*.51,0,.72),.054,'gold',8,4)


def shame_room():
    node('RoomShame')
    x0,y0,x1,y1=SHAME_ROOM
    skin='paper:shame'
    tiled(x0,y0,x1,y1,3.3,'dark')
    wall(x0,(y0+y1)/2,-90,y1-y0,skin,high=3.3)
    wall((x0+x1)/2,y1,180,x1-x0,skin,high=3.3)
    wall((x0+x1)/2,y0,0,x1-x0,skin,high=3.3)
    a,b=DOOR-OPENING/2,DOOR+OPENING/2
    wall(x1,(b+y1)/2,90,y1-b,skin,high=3.3)
    wall(x1,(a+y0)/2,90,a-y0,skin,high=3.3)
    wall(x1,DOOR,90,OPENING,skin,low=2.55,high=3.3)
    # The passage through the wall.
    m=(x1-WIDE)/2
    t=-WIDE-x1
    floor(m,DOOR,0,t,OPENING,'parquet')
    for s in (-1,1): rect((m,DOOR+s*(OPENING/2+.02),1.3),(t+.16,.09,2.6),'oak',.012)
    rect((m,DOOR,2.57),(t+.16,OPENING+.1,.09),'oak',.012)
    for s,c in ((-1,'wine'),(1,'wine')):
        # A tired curtain, tied back.
        with at((-WIDE+.12,DOOR+s*(OPENING/2-.05),0),-90):
            def fold(i,j,s=s):
                v=j/9
                w=.36-.22*sin(pi*min(1,v*1.25))**2
                return (s*(w*(i/14)-.05),.04+.035*sin(i*1.9),.06+2.42*v)
            grid(14,9,fold,c); grid(14,9,fold,c,True)
    rod((-WIDE+.12,DOOR-OPENING/2-.15,2.5),(-WIDE+.12,DOOR+OPENING/2+.15,2.5),.028,'brass')
    sign(-WIDE+.045,DOOR,2.86,1.5,'sign:shame',-90)
    # A bench for thinking about it.
    rect((-8.1,-5.4,.44),(1.5,.42,.07),'oak',.012)
    for s in (-1,1): rect((-8.1+s*.58,-5.4,.2),(.09,.36,.41),'coal',.01)


def tubes():
    for x,y in TUBES:
        node('RoomShame')
        for s in (-1,1):
            rod((x+s*.85,y,2.75),(x+s*.85,y,3.3),.008,'steel',6)
            rect((x+s*1.11,y,2.66),(.14,.213,.2),'coal',.026)
        rect((x,y,2.75),(2.441,.246,.083),'steel',.018)
        node('ShameTube')
        rod((x-1.071,y,2.64),(x+1.071,y,2.64),.051,'lamp',12)


def gallery():
    node('Corridor')
    tiled(-HALF,END,HALF,FAR,3.6)
    runner(0,END+.3,FAR-.35,1.9)
    for i,m in enumerate(MODS):
        node('Alcove%d'%i)
        s,y=alcove(i)
        x=s*HALF
        w=BAY-PIER
        turn=-90*s   # local +Y looks from the alcove's back towards the corridor
        back=s*(HALF+DEEP)
        skin='paper:'+m[0]
        tiled(min(x,back),y-w/2,max(x,back),y+w/2,3.0,'dark')
        wall(back,y,90 if s>0 else -90,w,skin,high=3.0,step=w)
        for q in (-1,1): wall(s*(HALF+DEEP/2),y+q*w/2,0 if q<0 else 180,DEEP,skin,high=3.0,step=DEEP)
        # The front board, its arch and the sign.
        with at((x,y,0),90 if s>0 else -90):
            arch(w,'wood',2.42,3.6,.30)
            rect((0,.03,3.5),(w,.12,.18),'oak',.02)
            sign(0,.045,3.08,1.72,'sign:'+m[0])
        with at((back-s*.10,y,2.17),90 if s>0 else -90): emblem(m[0])
    node('Corridor')
    # Piers, one before the first bay and one after the last.
    for s in (-1,1):
        for k in range(BAYS+1):
            y=FAR-PIER/2-BAY*k
            rect((s*(HALF+.02),y,1.8),(.30,PIER+.02,3.6),'wood',.02)
            rect((s*(HALF-.12),y,1.55),(.05,.2,2.3),'oak',.012)
            rect((s*(HALF-.10),y,.16),(.10,PIER+.05,.32),'dark',.015)
            rect((s*(HALF-.10),y,2.84),(.09,PIER+.03,.10),'brass',.012)
            rect((s*(HALF+DEEP/2+.1),y,1.5),(DEEP-.1,PIER-.02,3.0),'dark')
        rect((s*(HALF+.05),(END+FAR-PIER-BAYS*BAY)/2,1.8),(.1,.5,3.6),'wood')
    # The end is boarded up: the next alcoves go there.
    with at((0,END,0)):
        for q in (-1,1): paper(q*1.0,0,1.8,2.0,3.6,'paper:hoarding')
        for z,t in ((.95,3),(2.75,-2)):
            with at((0,.05,z),t,Y): rect((0,0,0),(3.9,.05,.2),'ochre',.01)
        with at((0,.06,1.86),-3,Y): sign(0,0,0,1.9,'sign:soon')
        for q in (-1,1):
            with at((q*1.15,.55,0),q*14):
                rect((0,0,.86),(.8,.04,.17),'orange',.01)
                for j in range(4):
                    with at((-.3+j*.2,.023,.86),0): cut([(-.07,-.08),(0,-.08),(.07,.08),(0,.08)],0,.006,'cream')
                for e in (-1,1):
                    for f in (-1,1):
                        rod((e*.33,0,.92),(e*.33,f*.25,0),.018,'steel',6)


def wedge(r0,r1,a0,a1,y,d,c,n=3):
    p=[(r1*cos(a0+(a1-a0)*i/n),r1*sin(a0+(a1-a0)*i/n)) for i in range(n+1)]+[(r0*cos(a1-(a1-a0)*i/n),r0*sin(a1-(a1-a0)*i/n)) for i in range(n+1)]
    cut(p,y,d,c)


def ring(r,h,y,c,n=24,b=.01):
    wheel((0,y,0),r,h,c,n,b)


def emblem(key):
    """The big relief at the back of an alcove, over the trophies: what the mod is about, readable from the corridor. About 1.1 m."""
    def eye(x,z,r,y=.1,c='cream'): 
        with at((x,y,z),scale=(1,.35,1)): ball((0,0,0),r,c,14,8)
    if key=='casino':
        ring(.54,.07,.035,'oak'); ring(.485,.03,.08,'gold')
        for i in range(24): wedge(.25,.455,tau*i/24,tau*(i+1)/24,.103,.02,'green' if i in(0,12) else 'red' if i%2 else 'ink',2)
        ring(.245,.05,.11,'wood'); ring(.10,.10,.14,'gold',16)
        for i in range(4):
            a=pi/4+i*pi/2
            rod((0,.17,0),(.2*cos(a),.15,.2*sin(a)),.016,'brass'); ball((.2*cos(a),.15,.2*sin(a)),.03,'gold',10,6)
        ball((.36*cos(1.1),.135,.36*sin(1.1)),.03,'cream',10,6)
    if key=='safes':
        ring(.54,.09,.045,'steel'); ring(.44,.05,.11,'coal'); ring(.40,.03,.145,'steel')
        for i in range(12): 
            a=tau*i/12; wheel((.49*cos(a),.10,.49*sin(a)),.026,.05,'brass',8,.006)
        ring(.17,.05,.18,'brass')
        for i in range(24):
            a=tau*i/24; r=.125 if i%6 else .105
            rod((r*cos(a),.208,r*sin(a)),(.155*cos(a),.208,.155*sin(a)),.004,'ink',4)
        ring(.06,.07,.23,'coal',16)
        for i in range(5):
            a=tau*i/5+.3; rod((.15*cos(a),.185,.15*sin(a)),(.33*cos(a),.185,.33*sin(a)),.02,'gold'); ball((.33*cos(a),.185,.33*sin(a)),.036,'gold',10,6)
    if key=='lottery':
        ring(.52,.07,.035,'gold')
        for i in range(12): wedge(.11,.45,tau*i/12,tau*(i+1)/12,.08,.03,('red','cream','teal','cream')[i%4],3)
        for i in range(16):
            a=tau*i/16; ball((.485*cos(a),.08,.485*sin(a)),.022,'lamp',8,5)
        ring(.11,.08,.10,'red',18)
        rect((0,.15,0),(.12,.02,.035),'cream'); rect((0,.15,0),(.035,.021,.12),'cream')
        cut([(-.09,.62),(.09,.62),(0,.40)],.13,.04,'gold')
    if key=='castle':
        for s in (-1,1):
            for j in range(4):
                with at((s*.38,.12,-.36+j*.17),scale=(1,1,.62)): ball((0,0,0),.155,('red','lamp')[j%2] if 0 else ('red','blue')[j%2],14,8)
            loft((s*.38,.12,.24),[(0,0),(.19,0),(.17,.05),(.02,.33),(0,.33)],'gold',14)
            rod((s*.38,.12,.56),(s*.38,.12,.68),.008,'steel',6)
            cut([(s*.38,.68),(s*.38,.58),(s*.38+.13,.63)],.12,.01,'orange')
        for j in range(3):
            with at((0,.11,-.36+j*.15)): 
                tube([(-.27,0,0),(-.15,0,.0),(0,0,0),(.15,0,0),(.27,0,0)] if j else [(-.27,0,0),(.27,0,0)],.078,('blue','red')[j%2],12,Y)
        for x in (-.16,0,.16):
            with at((x,.11,.08)): ball((0,0,0),(.066,.066,.09),'gold',12,7)
    if key=='vending':
        for x,c,t in ((-.36,'gold',-7),(0,'red',0),(.36,'mint',7)):
            with at((x,.15,-.02 if x else .04),t,Y):
                loft((0,0,0),[(0,-.33),(.12,-.33),(.145,-.29),(.145,.26),(.11,.33),(0,.33)],['silver','silver',c,'silver','silver'],18)
                loft((0,0,0),[(.147,-.05),(.147,.10)],'cream',18)
                star((0,.152,.025),.055,c,.012)
                rect((0,.0,.335),(.06,.03,.012),'steel')
        rect((0,.13,-.40),(1.1,.26,.05),'coal',.01)
    if key=='bait':
        with at((0,.13,0),scale=(1,.6,1)):
            loft((0,0,-.36),[(0,0),(.26,.02),(.40,.12),(.44,.36),(.40,.58),(.24,.72),(0,.75)],'orange',20,.8)
        cut([(.30*copysign(abs(cos(t))**.6,cos(t)),.01+.19*copysign(abs(sin(t))**.6,sin(t))) for t in [tau*i/28 for i in range(28)]],.345,.10,'ink')
        for s in (-1,1):
            eye(s*.13,.02,.062,.40); rod((s*.44,.13,0),(s*.52,.13,0),.09,'steel',14)
        rod((0,.13,.36),(0,.13,.52),.014,'steel'); ball((0,.13,.55),.05,'red',12,7)
        tube([(-.09,.405,-.10),(0,.408,-.125),(.09,.405,-.10)],.011,'cream',6,Y)
    if key=='cursed':
        g=[(-.5,.12),(-.28,.38),(.28,.38),(.5,.12),(0,-.5)]
        def f(pts,c):
            q=[np.array(v,float) for v in pts]
            n=np.cross(q[1]-q[0],q[2]-q[0])
            if n[1]<0: pts=[pts[0],pts[2],pts[1]]
            mesh(pts,[((0,1,2),c,[(0,.2),(1,.4),(.5,.9)])])
        o=[(x,.0,z) for x,z in g]; t=[(-.2,.24,.27),(.2,.24,.27),(.3,.26,.10),(-.3,.26,.10)]; b=(0,.10,-.42)
        for tri,c in [((o[0],o[1],t[0]),'purple'),((o[0],t[0],t[3]),'purple'),((o[1],o[2],t[1]),'purple'),((o[1],t[1],t[0]),'purple'),((o[2],o[3],t[1]),'purple'),((o[3],t[2],t[1]),'purple'),
              ((t[0],t[1],t[2]),'purple'),((t[0],t[2],t[3]),'purple'),((o[0],t[3],o[4]),'purple'),((t[3],b,o[4]),'purple'),((t[3],t[2],b),'purple'),((t[2],o[3],o[4]),'purple'),((t[2],o[4],b),'purple')]: f(tri,c)
        with at((0,.245,.05),scale=(1,.4,.62)): ball((0,0,0),.20,'cream',18,10)
        with at((0,.315,.05),scale=(1,.3,1)): ball((0,0,0),.085,'aqua',14,8); ball((0,.055,0),.042,'ink',12,7)
    if key=='taxman':
        with at((-.05,.05,.02),4,Y):
            rect((0,0,0),(.72,.05,1.0),'cream',.012)
            for i in range(5): rect((-.05 if i%2 else 0,.03,.33-i*.12),(.46 if i%2 else .56,.008,.034),'ink')
            wheel((.2,.035,-.34),.10,.02,'red',18,.004)
        with at((.30,.14,-.26)):
            wheel((0,0,0),.24,.06,'gold',26,.014); wheel((0,.02,0),.19,.05,'brass',26,.006)
            with at((0,.05,0)): 
                tube([(.07,0,.075),(.0,0,.10),(-.07,0,.06),(0,0,0),(.07,0,-.06),(0,0,-.10),(-.07,0,-.075)],.017,'gold',6,Y); rod((0,0,-.14),(0,0,.14),.012,'gold',6)
    if key=='market':
        cut([(-.5,-.5),(-.44,-.1),(-.33,.22),(-.12,.47),(.02,.60),(.10,.46),(.31,.24),(.44,-.1),(.5,-.5)],.05,.10,'wine')
        cut([(-.40,-.5),(-.35,-.1),(-.25,.18),(-.06,.38),(.06,.38),(.25,.18),(.35,-.1),(.40,-.5)],.115,.05,'red')
        cut([(.235*cos(t),.02+.29*sin(t)) for t in [tau*i/26 for i in range(26)]],.15,.04,'ink')
        for s in (-1,1):
            with at((s*.095,.18,.05),s*-12,Y,(1,.4,.55)): ball((0,0,0),.055,'lamp',12,7)
        with at((0,.19,-.36)): wheel((0,0,0),.115,.04,'gold',20,.01); wheel((0,.02,0),.085,.03,'brass',20)
    if key=='pet':
        with at((0,.12,.08),14,Y):
            rod((-.32,0,0),(.32,0,0),.10,'cream',14)
            for s in (-1,1):
                for q in (-1,1): ball((s*.39,0,q*.105),.135,'cream',14,8)
        with at((.02,.18,-.33)):
            wheel((0,0,0),.17,.035,'mint',22,.008)
            with at((0,.02,-.02),scale=(1,.4,.85)): ball((0,0,0),.07,'ink',12,7)
            for a in (35,72,108,145):
                with at((.105*cos(radians(a)),.02,-.03+.115*sin(radians(a))),scale=(1,.4,1)): ball((0,0,0),.027,'ink',10,6)


def rope():
    """In front of the alcove of a mod that is not installed. Local +Y towards the corridor."""
    node('Rope')
    for s in (-1,1):
        loft((s*.95,0,0),[(0,0),(.15,0),(.16,.035),(.07,.08),(.03,.12),(.024,.82),(.05,.86),(.047,.92),(0,.95)],'brass',12)
        ball((s*.95,0,.97),.055,'gold',10,6)
    tube([(-.95+1.9*j/18,0,.88-.27*sin(j*pi/18)) for j in range(19)],.034,'velvet',8,Y)
    for s in (-1,1): tube([(s*.36,0,.62),(s*.36,0,.66)],.008,'brass',6,Y)
    rect((0,0,.50),(1.0,.026,.31),'wood',.008)
    rect((0,.014,.50),(.965,.008,.275),'gold',.003)
    rect((0,.018,.50),(.93,.005,.24),'brass')


def studs():
    """Small lights in the floor, from the door to a new trophy. See Guide.cs."""
    node('Stud')
    loft((0,0,0),[(0,0),(.062,0),(.060,.012),(.046,.018),(.040,.012),(0,.012)],['brass','brass','gold','brass','ink'],14)
    node('StudGlow')
    loft((0,0,0),[(0,.013),(.039,.013),(.030,.022),(0,.026)],'lamp',12)


def shut():
    """Boards over the shame room's doorway, when the player turns that room off."""
    node('ShameShut')
    with at((-WIDE+.06,DOOR,0),-90):
        for i in range(8): rect((-.75+i*.214,0,1.27),(.208,.04,2.54),'oak' if i%3 else 'wood',.008)
        for z,t in ((.7,5),(1.7,-4)):
            with at((0,.035,z),t,Y): rect((0,0,0),(1.7,.03,.17),'wood',.008)


def lamps():
    for x,y in LAMPS:
        node('Room')
        cyl((x,y,3.54),.021,.52,'coal',8)
        loft((x,y,0),[(0,3.07),(.335,3.07),(.337,3.116),(.148,3.279),(.112,3.355),(0,3.355)],
             ['brass','gold','green','brass','coal'],16)
        node('Lamps')
        loft((x,y,0),[(0,2.973),(.171,2.998),(.247,3.071),(0,3.071)],'lamp',16)
    for x,y in CORRIDOR:
        node('Corridor')
        loft((x,y,0),[(0,3.50),(.17,3.50),(.21,3.57),(.20,3.60),(0,3.60)],['gold','brass','brass','wood'],16)
        node('Lamps')
        loft((x,y,0),[(0,3.41),(.09,3.43),(.15,3.50),(0,3.50)],'lamp',14)


def projector():
    """Over a new trophy, see Spotlight.cs. The head turns around the origin and looks down."""
    node('SpotArm')
    cyl((0,0,.43),.075,.03,'coal',12,.008)
    rod((0,0,.09),(0,0,.42),.013,'steel',8)
    for s in (-1,1): rect((s*.092,0,.03),(.012,.03,.15),'steel',.003)
    rect((0,0,.1),(.196,.03,.012),'steel',.003)
    node('SpotHead')
    # Open at the bottom: the glow sits inside.
    loft((0,0,0),[(0,.115),(.05,.112),(.071,.09),(.075,.03),(.078,-.085),(.094,-.1),(.094,-.118),(.074,-.118),(.07,-.07),(0,-.07)],
         ['steel','coal','coal','coal','brass','brass','brass','ink','ink'],16)
    for s in (-1,1): wheel_x(s*.086,.018,.02,'brass')
    # Four barn doors.
    for i in range(4):
        with at((0,0,-.112),90*i):
            with at((0,.092,0),28,X): rect((0,0,-.045),(.11,.006,.09),'coal',.002)
    node('SpotGlow')
    loft((0,0,0),[(0,-.1),(.045,-.094),(.069,-.078),(0,-.078)],'lamp',16)


def clear_box():
    """The button that clears the trophies, see ClearButton.cs. The wall is at y=0, the box covers its rail."""
    node('ClearBox')
    rect((0,.079,0),(.40,.158,.56),'coal',.02)
    rect((0,.16,0),(.362,.012,.522),'ochre',.005)
    # Warning stripes above and below.
    for z in (.219,-.219):
        rect((0,.164,z),(.352,.008,.066),'gold')
        for i in range(-3,4):
            x=i*.05
            cut([(x-.026,z-.032),(x-.001,z-.032),(x+.026,z+.032),(x+.001,z+.032)],.1695,.003,'ink')
    # The plate the text goes on.
    rect((0,.168,-.131),(.336,.01,.092),'wood',.003)
    rect((0,.174,-.131),(.322,.004,.08),'cream')
    for x in (-.166,.166):
        for z in (-.246,.246): wheel((x,.17,z),.0085,.01,'steel',6)
    # Collar around the button, and the hinge of the guard.
    with at((0,.166,CLEAR_Z),-90,X):
        loft((0,0,0),[(.052,0),(.098,0),(.098,.012),(.086,.022),(.060,.022),(.052,.010)],['coal','silver','steel','silver','coal'],24)
        loft((0,0,0),[(0,.002),(.053,.002)],'ink',24)
    for s in (-1,1): rect((s*.112,.176,.168),(.022,.028,.026),'steel',.004)
    # A conduit up to the cornice.
    tube([(.12,.05,.27),(.12,.05,1.2),(.12,.05,2.12)],.015,'steel',8,X)
    wheel_z((.12,.05,.29),.024,.03,'brass')
    for z in (.75,1.55): rect((.12,.026,z),(.062,.05,.022),'coal',.004)
    node('ClearButton')
    with at(angle=-90,axis=X):
        loft((0,0,0),[(0,0),(.034,0),(.034,.034),(.062,.034),(.071,.041),(.073,.052),(.066,.066),(.046,.076),(.020,.080),(0,.081)],
             ['ink','steel','wine','wine','red','red','red','red','red'],28)
    node('ClearGuard')
    # A cage of bars, hung from its top edge: the origin is the hinge.
    rod((-.1,0,0),(.1,0,0),.0075,'steel',8)
    low=-.198
    def bar(x,d):
        tube([(x,.002,0),(x,d*.7,-.012),(x,d,-.045),(x,d,low+.045),(x,d*.7,low+.012),(x,.004,low)],.0052,'silver',6,X)
    for x,d in ((-.088,.088),(-.044,.112),(0,.118),(.044,.112),(.088,.088)): bar(x,d)
    for z in (-.052,-.099,-.146): tube([(-.088,.004,z),(-.09,.086,z),(-.044,.112,z),(0,.118,z),(.044,.112,z),(.09,.086,z),(.088,.004,z)],.0046,'silver',6,Z)
    rod((-.092,.004,low),(.092,.004,low),.0065,'steel',8)
    # The tab one lifts it by.
    with at((0,.126,low+.03),-24,X): rect((0,0,-.012),(.056,.008,.05),'red',.003)


def wheel_z(p,r,h,c): cyl(p,r,h,c,12,.003)


def wheel_x(x,r,h,c):
    with at((x,0,0),90,Y): cyl((0,0,0),r,h,c,10)


def exit_and_portrait():
    node('Exit')
    with at((0,NEAR-.177,0),180):
        rect((0,0,1.166),(1.286,.122,2.33),'wood',.018)
        for s in (-1,1):
            rect((s*.593,.072,1.174),(.133,.112,2.345),'oak',.019)
            rect((s*.527,.099,1.117),(.018,.064,2.217),'brass')
        rect((0,.091,2.289),(1.411,.12,.143),'oak',.023)
        panel(0,.065,1.121,1.014,2.196,'door')
        rect((0,.091,1.064),(.99,.058,.154),'coal',.016)
        rect((0,.139,1.061),(.851,.056,.084),'brass',.011)
        panel(0,.069,1.65,.304,.304,'sign')
    node('Lamps')
    rect((0,NEAR-.283,.025),(1.04,.031,.034),'lamp')
    rect((0,NEAR-.286,2.479),(.698,.097,.121),'lamp',.014)
    node('Room')
    with at((2.35+.9,FAR+.146,2.35),-4,Y,(.8,)*3):
        rect((0,0,0),(1.017,.087,1.366),'wood',.022)
        panel(0,.045,0,.903,1.216,'portrait')
        for s in (-1,1):
            rect((s*.478,.071,0),(.059,.068,1.348),'gold',.011)
            rect((0,.071,s*.641),(.948,.068,.071),'brass',.012)
        for x in (-.406,.406):
            tube([(x,0,.683),(-.082,-.036,1.07)],.008,'cord',5,Y)


def junk():
    node('Room')
    # Never unpacked: cartons and a thirsty plant in the corner across from the shame room.
    for x,y,z,a in [(4.25,-6.05,0,8),(4.32,-5.25,0,-12),(4.27,-6.02,.534,-14)]:
        with at((x,y,z),a+90):
            rect((0,0,.267),(.691,.578,.534),'paper',.016)
            rect((0,0,.269),(.14,.584,.54),'ochre')
            for s in (-1,1):
                with at(angle=90-90*s):
                    panel(.183,.291,.244,.234,.236,'box')
                    rect((0,.297,.44),(.192,.012,.041),'wood',.005)
    for px,py in ((-4.2,5.35),(4.2,5.35)):
        with at((px,py,0)):
            loft((0,0,0),[(0,0),(.187,0),(.276,.459),(.307,.476),(.302,.572),
                 (.246,.578),(.237,.497),(0,.48)],['rust','copper','rust','copper','ochre','rust','dark'],16)
            for i in range(14):
                with at(angle=i*137):
                    h=random.uniform(.79,1.49)
                    tube([(0,0,.48),(.03,0,h*.72),(.18,0,h),(.311,0,h-.065)],
                         [.022,.017,.011,.006],'oak',5,Y)
                    def leaf(j,k):
                        return (.302+.126*sin(.41*k),.054*(j-1)*sin(pi*k/5),h-.058-.081*k+.021*(j%2))
                    grid(2,5,leaf,'moss' if i%3 else 'ochre')
                    grid(2,5,leaf,'wood',True)
    # Drooping webs span the cornice corners.
    for sx,sy in [(-1,1),(1,1),(1,-1)]:
        anchor=np.array([sx*4.67,(NEAR if sy>0 else -FAR)*sy-sy*.14,3.51])
        rays=[np.array([-sx*1.21,0,-.116]),np.array([-.91*sx,-.15*sy,-.42]),
              np.array([-.31*sx,-.17*sy,-.86]),np.array([-.11*sx,-.086*sy,-1.13]),
              np.array([0,-sy*.47,-.72]),np.array([0,-sy*1.15,-.221])]
        for v in rays: tube([anchor,anchor+v],.004,'cord',3,Y if v[0] else X)
        for t in (.26,.48,.72,1):
            path=[]
            for a,b in zip(rays,rays[1:]):
                path.extend([anchor+t*a,anchor+t*((a+b)*.407)])
            tube(path+[anchor+t*rays[-1]],.003,'cord',3,Z)


def build():
    places()
    floor_sign()
    fixtures()
    hall()
    shame_room()
    gallery()
    rope()
    studs()
    shut()
    layout()
    lamps()
    tubes()
    projector()
    clear_box()
    exit_and_portrait()
    junk()
