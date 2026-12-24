"""A fraying private gallery in a company basement."""
from model import *
from awards import IDS
import csv
import random

TOP=1.08
FAME=[(x,y,90 if x<0 else -90) for y in (3.26,1.29,-.68,-2.65) for x in (-2.75,.65)]+[(-5.89,y,90) for y in (1.76,-1.19)]
SHAME=[(x,-4.65,0) for x in (-5.77,-4.57,-3.37,-2.17,-.97,.23,1.43)]
GUEST=[(5.89,y,-90) for y in (3.96,1.98,0,-1.98,-3.96)]+[(3.0,y,90) for y in (2.97,.99,-.99,-2.97)]
LAMPS=[(-1.05,y) for y in (3.15,.27,-2.61)]+[(4.43,y) for y in (2.7,0,-2.7)]
TUBES=[(-4.52,-4.43),(.18,-4.43)]
random.seed(472)


def places():
    with (ROOT/'assets/places.csv').open('w',newline='',encoding='ascii') as f:
        rows=csv.writer(f,lineterminator='\n')
        rows.writerow('id,section,node,x,y,z,yaw,topY,plaqueX,plaqueY,plaqueZ,plaqueWidth,plaqueHeight,plaquePitch'.split(','))
        for i,(key,(x,z,yaw)) in enumerate(zip(IDS,FAME+SHAME+GUEST)):
            shame=10<=i<17
            rows.writerow([key,'shame' if shame else 'fame' if i<10 else 'guest',
                'ShameFrame' if shame else 'Pedestal',x,0,z,yaw,TOP,
                round(x+.362*sin(radians(yaw)),4),.84,round(z+.362*cos(radians(yaw)),4),.52,.184,-18])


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


def walls():
    node('Room')
    for a,length,offset in [(0,13,5),(180,13,5),(-90,10,6.5),(90,10,6.5)]:
        with at(angle=a):
            with at((0,-offset,0)):
                # Painted panels share exact edges with the floor and lid.
                count=round(length/1.6)
                for i in range(count):
                    w=length/count
                    x=-length*.5+(i+.5)*w
                    panel(x,0,2.47,w,2.66,'wall')
                    for s in (-1,1): panel(x+s*w/4,0,.57,w/2,1.14,'panel')
                for h,d,z,c in [(.161,.091,.081,'dark'),(.036,.105,.167,'oak'),
                    (.12,.07,1.116,'wood'),(.024,.107,1.18,'brass'),(.072,.114,1.224,'oak'),
                    (.29,.091,3.655,'wood'),(.064,.12,3.495,'brass'),(.124,.204,3.744,'oak')]:
                    rect((0,d*.5,z),(length,d,h),c)
                for i in range(count):
                    x=-length*.5+i*w
                    rect((x+.024,.036,.597),(.056,.067,1.087),'wood')
                    if i%2==1:
                        for s in (-1,1):
                            v=random.uniform(.04,.211)
                            with at((x+s*.2,.003,random.uniform(1.63,3.4)),random.uniform(-25,25),Y):
                                cut([(-v,0),(-v*.3,v*.53),(-v*.39,v*.79),(v*.28,v*1.84),
                                     (v*.61,v*.52),(v,.3*v),(0,-v*.22)],0,.002,'plaster')
                                with at((0,.002,.22*v),-33,X):
                                    cut([(-v,.03*v),(0,-.52*v),(v,.06*v)],0,.003,'moss')
    for i in range(7):
        for j in range(5):
            x,y=(i-3)*13/7,(j-2)*2
            floor(x,y,0,13/7,2,'parquet')
            with at((x,y,3.8),180,X): floor(0,0,0,13/7,2,'ceiling')
    for x in (-1.05,4.43):
        for j in range(5): floor(x,(j-2)*1.83,.009,1.816 if x<0 else 1.53,1.83,'carpet')
        for s in (-1,1):
            for i in range(34):
                w=1.78 if x<0 else 1.49
                rect((x+w*(i/33-.5),s*4.596,.006),(.031,random.uniform(.045,.109),.01),'cord')
    for x in (-4.65,2.322):
        rect((x,0,3.637),(.24,9.82,.31),'wood',.031)
        rect((x,0,3.475),(.264,9.82,.057),'brass',.012)
    for y in (-3.81,-1.2,1.69,4.39):
        rect((0,y,3.72),(12.91,.158,.155),'wood',.018)


def lamps():
    for x,y in LAMPS:
        node('Room')
        cyl((x,y,3.54),.021,.52,'coal',8)
        loft((x,y,0),[(0,3.07),(.335,3.07),(.337,3.116),(.148,3.279),(.112,3.355),(0,3.355)],
             ['brass','gold','green','brass','coal'],16)
        node('Lamps')
        loft((x,y,0),[(0,2.973),(.171,2.998),(.247,3.071),(0,3.071)],'lamp',16)
    for x,y in TUBES:
        node('Room')
        for s in (-1,1):
            rect((x+s*.91,y-.268,2.684),(.086,.548,.074),'steel',.012)
            rect((x+s*1.11,y,2.594),(.14,.213,.234),'coal',.026)
        rect((x,y,2.701),(2.441,.246,.083),'steel',.018)
        node('ShameTube')
        rod((x-1.071,y,2.564),(x+1.071,y,2.564),.051,'lamp',12)
    node('Room')
    # Split the annex with a high scalloped valance and two carved end posts.
    for s in (-1,1):
        with at((2.322,s*4.68,0)):
            loft((0,0,0),[(0,0),(.231,0),(.231,.295),(.173,.341),(.148,.394),(.129,3.033),
                 (.189,3.162),(.244,3.217),(.245,3.54),(0,3.54)],
                 ['wood','dark','brass','oak','wood','oak','gold','wood','wood'],12,.53)
    for i in range(5):
        with at((2.322,(i-2)*1.84,3.47),90):
            path=[(-.921,0),(.921,0)]+[(.92*cos(j*pi/12),-.095-.426*sin(j*pi/12)) for j in range(13)]
            cut(path,0,.043,'wine')
            tube([(x,0,z) for x,z in path[2:]],.027,'gold',6,Y)
    for y in (-2.97,1.02):
        with at((6.432,y,2.433),90):
            rect((0,0,0),(1.052,.053,.614),'oak',.013)
            panel(0,.028,0,1.032,.594,'guest')
    for y in (-2.67,.29,3.23):
        with at((-6.36,y,2.44),-90):
            rod((-.618,0,.8),(.618,0,.8),.035,'brass')
            panel(0,.023,0,.993,1.58,'banner',16,5,lambda u,v:.027*sin(u*6*pi+.2*v))
            cut([(-.496,-.79),(.496,-.79),(0,-1.03)],.023,.014,'wine')
            for s in (-1,1): ball((s*.631,0,.8),.064,'gold',8,4)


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


def wheel_x(x,r,h,c):
    with at((x,0,0),90,Y): cyl((0,0,0),r,h,c,10)


def exit_and_portrait():
    node('Exit')
    with at((-1.05,4.823,0),180):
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
    rect((-1.05,4.717,.025),(1.04,.031,.034),'lamp')
    rect((-1.05,4.714,2.479),(.698,.097,.121),'lamp',.014)
    node('Room')
    with at((-2.17,-4.854,2.85),-7,Y,(.55,)*3):
        rect((0,0,0),(1.017,.087,1.366),'wood',.022)
        panel(0,.045,0,.903,1.216,'portrait')
        for s in (-1,1):
            rect((s*.478,.071,0),(.059,.068,1.348),'gold',.011)
            rect((0,.071,s*.641),(.948,.068,.071),'brass',.012)
        for x in (-.406,.406):
            tube([(x,0,.683),(-.082,-.036,1.07)],.008,'cord',5,Y)


def junk():
    node('Room')
    # A queue of exactly nobody, beside the pennants.
    for y in (-.35,.93):
        loft((-5.49,y,0),[(0,0),(.166,0),(.176,.04),(.081,.095),(.041,.135),
             (.029,.807),(.061,.846),(.057,.906),(0,.93)],'brass',12)
        ball((-5.49,y,.953),.085,'gold',10,5)
    tube([(-5.49,-.35+1.28*j/16,.88-.24*sin(j*pi/16)) for j in range(17)],.047,'velvet',8,X)
    for x,y,z,a in [(-5.986,4.293,0,8),(-5.16,4.361,0,-12),(-5.858,4.32,.534,-14),
                    (-5.041,4.417,.534,4)]:
        with at((x,y,z),a):
            rect((0,0,.267),(.691,.578,.534),'paper',.016)
            rect((0,0,.269),(.14,.584,.54),'ochre')
            for s in (-1,1):
                with at(angle=90-90*s):
                    panel(.183,.291,.244,.234,.236,'box')
                    rect((0,.297,.44),(.192,.012,.041),'wood',.005)
    with at((-5.978,3.456,0)):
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
    for sx,sy in [(-1,1),(1,-1),(-1,-1)]:
        anchor=np.array([sx*6.37,sy*4.86,3.51])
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
    walls()
    lamps()
    projector()
    exit_and_portrait()
    junk()
