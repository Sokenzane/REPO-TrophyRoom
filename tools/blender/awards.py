"""Die-cast keepsakes. Dimensions in millimetres above a 50 mm plinth."""
from model import *

IDS="""first_blood hunter mint big_haul clean_shift deepest last_standing crown wardrobe ultra_rare
expensive_oops most_deaths gravity friendly_fire fast_exit day_one bad_beat starved
house_loses soft_touch jackpot party_pooper exact_change dinner_bell bad_idea overachiever regular_customer
good_boy ate_the_quota""".split()


def base():
    loft((0,0,0),[(0,0),(156,0,108),(170,9,116),(166,32,113),(153,38,103),
                  (154,46,104),(146,50,98),(0,50)],
         ['wood','oak','wood','oak','brass','gold','coal'],12,.45)
    rect((0,112,22),(112,5,16),'brass')


def bot(p,col='teal',size=1,angle=0,dead=False):
    with at(p,angle,Y,(size,)*3):
        loft((0,0,0),[(0,12),(50,14,43),(66,54,51),(72,143,54),(62,178,50),(42,191,34),(0,194)],col,10,.62)
        rect((0,49,82),(72,10,27),'coal')
        rect((0,55,80),(47,4,5),'cream')
        for s in (-1,1):
            ball((s*34,49,141),(35,30,39),'cream',8,4)
            if dead:
                for a in (-40,40):
                    with at((s*34,79,141),a,Y): rect((0,0,0),(8,4,41),'ink')
            else: ball((s*30,76,145),13,'ink',6,3)
            ball((s*36,9,10),(28,43,13),'coal',6,3)


def coin(p,r=48,angle=0):
    with at(p,angle,Y):
        wheel((0,0,0),r,16,'gold',12)
        panel(0,8.2,0,r*1.35,r*1.35,'coin')


def tomb(x,y,z,w,h,art):
    cut([(x-w/2,z),(x-w*.46,z+h*.82),(x-w*.3,z+h*.96),(x,z+h),
         (x+w*.31,z+h*.95),(x+w*.46,z+h*.81),(x+w/2,z)],y,52,'silver')
    panel(x,y+27,z+h*.545,w*.78,w*.8,art)


def fame(key):
    if key=='first_blood':
        rect((0,0,50),(292,168,100),'wood',9)
        rect((0,0,97),(290,166,12),'oak',4)
        for x,y,a in [(-8,53,24),(55,32,-31),(74,44,57),(-44,-43,12),(90,-37,32)]:
            with at((x,y,103),a):
                rect((0,0,0),(86,3,1),'coal')
        with at((-33,0,124),-26,Y):
            cut([(-109,9),(-106,142),(-94,157),(95,157),(90,9)],0,16,'silver')
            cut([(-109,10),(90,10),(89,0),(-108,0)],0,15,'cream')
            wheel((-81,8,131),12,2,'ink',10)
            cut([(91,157),(231,159),(250,165),(256,131),(241,120),(207,127),(92,125)],0,34,'wood')
            rect((102,0,141),(23,39,39),'brass',3)
            for x in (136,183,232): wheel((x,17,142),6,3,'gold',8)
            cut([(-108,0),(-108,65),(-97,36),(-82,71),(-79,39),(-61,48),
                 (-54,21),(-39,30),(-37,12),(-6,16),(15,0)],8,2,'red')
        for x,w,h in [(-98,7,32),(-72,4,62)]:
            tube([(x,8,103),(x,80,103),(x,84,98),(x,84,h+8),(x,84,h),(x,84,h-4)],
                 [w+3,w,w,w*.64,w,0],'red',7,X)
    if key=='hunter':
        # Three-point antlers, a cracked bone mask and one surviving tooth.
        cut([(-54,0),(-115,150),(-95,275),(0,334),(95,275),(115,150),(54,0)],-21,31,'wood')
        for s in (-1,1):
            tube([(s*x,0,z) for x,z in [(36,194),(140,234),(198,316),(185,408)]],
                 [26,23,17,0],'gold',7,Y)
            for x,z in [(105,224),(163,265)]:
                tube([(s*x,1,z),(s*(x-13),3,z+65),(s*(x+1),0,z+120)],[18,12,0],'brass',6,Y)
        loft((0,34,0),[(0,46),(49,54),(59,130),(104,173),(111,231),(69,278),(0,293)],'bone',10)
        for s in (-1,1):
            with at((s*49,119,197),-s*31,Y): ball((0,0,0),(40,22,25),'ink',8,4)
            rod((s*34,53,64),(s*30,65,21 if s==1 else 43),13,'cream',6)
        ball((0,91,104),(23,11,26),'ink',7,3)
    if key=='mint':
        # A flawless stone in an oversize four-prong setting.
        loft((0,0,0),[(0,0),(88,0),(96,26),(55,38),(33,99),(79,142),(103,150),(0,155)],'brass')
        loft((0,0,0),[(0,111),(185,272,132),(185,283,132),(94,369,75),(0,369)],
             ['teal','cream','aqua','ice'],9,phase=.16)
        for a in (42,138,222,318):
            with at(angle=a):
                tube([(55,0,56),(122,0,125),(153,0,279),(140,0,294)],[17,14,10,13],'gold',6,Y)
        for x,z,r in [(103,340,42),(-136,313,28)]: star((x,46,z),r,'cream',9)
    if key=='big_haul':
        # Brimming cash sack and a loose spill.
        loft((-15,0,0),[(0,0),(106,0,78),(162,47,105),(174,151,121),(138,216,98),
             (59,284,48),(48,307),(93,370,66),(64,355,42),(0,333)],
             'ochre',14,warp=lambda a,x,y,z:(x+z*.08,y+sin(a*5)*8,z+sin(3*a)*z*.036))
        cyl((9,0,295),64,33,'red',12,6)
        coin((0,118,144),76)
        for i in range(5): cyl((140,70,7+i*14),47,14.3,'gold' if i%2 else 'brass',10)
        for a in (-24,18):
            with at((8,0,371),a,Y): rect((0,a*.6,0),(61,15,105),'mint')
    if key=='clean_shift':
        cut([(-156,329),(0,381),(156,329),(142,151),(93,64),(0,0),(-93,64),(-142,151)],0,61,'gold')
        cut([(-134,316),(0,357),(134,316),(120,154),(76,77),(0,20),(-76,77),(-120,154)],32,12,'teal')
        cut([(-93,197),(-56,235),(-14,187),(74,290),(107,252),(-12,114)],48,25,'cream')
        for s in (-1,1):
            tube([(0,38,12),(s*133,33,64),(s*181,26,191)],9,'brass',6,Y)
            for j in range(4):
                with at((s*(86+j*30),32,48+j*44),s*(64-j*11),Y):
                    ball((0,0,0),(16,11,49),'gold',6,3)
    if key=='deepest':
        # Pit lift, depth chevrons, bent cage rails.
        for s in (-1,1):
            with at((s*91,0,185),-s*8,Y): rect((0,0,0),(27,66,379),'steel',6)
        rect((0,0,360),(223,90,54),'brass',8)
        wheel((0,47,366),60,32,'steel')
        wheel((0,67,366),33,11,'gold')
        for x in (-32,32): rod((x,0,330),(x,0,141),6,'coal',6)
        rect((0,0,89),(168,116,151),'teal',12)
        rect((0,59,86),(130,9,102),'ink')
        for x in (-40,0,40): rect((x,66,86),(9,9,105),'silver')
        for i in range(2):
            z=233+62*i
            cut([(-63,z+18),(0,z-12),(63,z+18),(63,z-16),(0,z-51),(-63,z-16)],17,30,'gold')
        rect((0,0,15),(278,153,30),'coal')
    if key=='last_standing':
        bot((0,0,0),'orange',1.64)
        for s in (-1,1):
            tube([(s*83,0,136),(s*148,0,175),(s*169,0,257)],15,'coal',6,Y)
            ball((s*170,0,262),30,'orange',7,4)
        rod((-168,2,239),(-168,2,437),7,'brass')
        cut([(-170,430),(-62,414),(-77,382),(-64,359),(-170,367)],3,9,'cream')
    if key=='crown':
        loft((0,0,0),[(0,0),(174,0,112),(208,45,144),(207,55,144),(178,91,116),(0,114)],
             ['wine','red','gold','wine','red'],16,.39,lambda a,x,y,z:(x,y,z+8*sin(4*a)))
        with at((0,0,84),-7,Y):
            def crown(a,x,y,z):
                high=abs(sin(4*a))<.1
                return x*(.86 if x>80 and y>20 else 1),y,z+(87 if high and z>150 else 0)+12*sin(3*a)
            loft((0,0,0),[(0,0),(116,0),(133,29),(124,64),(174,201),(158,197),(109,61),(0,46)],
                 ['ochre','gold','brass','gold','cream','brass','ochre'],16,warp=crown)
            for i in range(8):
                a=tau*i/8
                ball(crown(a,168*cos(a),168*sin(a),201),17,'gold',6,3)
            for i in (-1,0,1):
                with at(angle=i*54):
                    ball((0,127 if i<0 else 139,112),(28,16,39),'red' if not i else 'teal',7,4)
    if key=='wardrobe':
        # A hat stand that never says no.
        rod((0,0,0),(0,0,352),11,'brass',7)
        cyl((0,0,14),72,28,'wood',12,5)
        for z,span,turn in ((262,132,0),(150,146,38)):
            with at((0,0,z),turn):
                rod((-span*.72,0,0),(span*.72,0,0),7,'brass',5)
                for s in (-1,1): ball((s*span*.72,0,0),12,'gold',5,3)
        def hat(p,lean,steps,colours,n=10,ex=1):
            with at(p,lean,Y): loft((0,0,0),steps,colours,n,ex)
        hat((0,0,342),6,[(0,0),(92,0),(94,9),(58,14),(55,30),(56,46),(66,112),(0,116)],
            ['coal','ink','ink','red','red','ink','ink'])
        hat((-99,0,238),-17,[(0,0),(66,0),(64,12),(56,44),(34,68),(0,76)],['wine','red','red','orange','red'])
        with at((-99,0,238),-17,Y): cut([(-60,4),(-128,-6),(-126,6),(-58,20)],-34,68,'red')
        hat((99,0,238),14,[(0,0),(84,0),(88,8),(60,13),(58,22),(56,47),(38,71),(0,78)],
            ['teal','teal','aqua','cream','teal','teal','teal'])
        with at((0,0,150),38):
            hat((-107,0,-24),-10,[(0,0),(56,0),(38,56),(18,112),(0,152)],['purple','purple','gold','purple'],9)
            ball((-133,0,124),17,'gold',6,3)
            hat((107,0,-24),12,[(0,0),(70,0),(76,12),(70,24),(62,28),(50,66),(26,84),(0,88)],
                ['bone','cream','bone','blue','ice','blue','blue'])
            ball((126,0,64),19,'cream',6,3)
    if key=='ultra_rare':
        # The capsule everybody else is still waiting for, popped open.
        cyl((0,0,9),86,18,'brass',14,4)
        loft((0,0,16),[(0,0),(62,5),(108,34),(134,80),(140,112),(152,116),(152,132),(126,132),(108,80),(0,52)],
             ['orange','orange','gold','gold','brass','gold','brass','dark','ink'],16)
        tube([(0,-138,136),(0,-168,220),(0,-150,312),(0,-118,344)],10,'brass',6,X)
        with at((0,-18,352),-24,X):
            loft((0,0,0),[(0,70),(108,34),(126,-14),(152,-14),(152,2),(140,6),(132,40),(106,82),(60,108),(0,114)],
                 ['ice','ice','brass','gold','brass','cream','cream','bone','cream'],16)
        for i in range(8):
            a=tau*i/8
            ball((76*cos(a),76*sin(a),126),(34,34,24),['red','teal','purple','cream'][i%4],5,3)
        star((0,24,232),104,'gold',38)
        star((0,45,232),60,'orange',14)
        for x,z,r in ((-150,226,24),(152,262,28),(134,178,15)): star((x,40,z),r,'cream',10)

def shame(key):
    if key=='bad_beat':
        # Three small debt slips behind a gaping bifold. Eight, eight, six.
        for i in (-1,0,1):
            with at((i*93,-14,225),i*9,Y):
                rect((0,0,0),(94,7,149),'cream')
                for s in (-1,1):
                    for z in ([-35,10,55] if i==1 else [-36,-5,26,57]):
                        x=s*20
                        cut([(x-11,z),(x,z+14),(x+11,z),(x,z-14)],4,2,'ink' if i==0 else 'red')
        for s in (-1,1):
            with at((s*72,0,85),s*17):
                rect((0,0,0),(149,24,170),'wood',9)
                rect((0,14,-16),(139,10,128),'rust')
                rect((0,20,43),(124,4,12),'ink')
                cut([(-60,45),(60,45),(54,-18),(28,-50),(-8,-43),(-40,-31)],27,13,'bone')
                for x in (-34,13,39):
                    cut([(x,42),(x+8,42),(x-7,-17)],34,2,'paper')
        cyl((75,85,8),39,16,'teal',12)
        cyl((75,85,16),26,2,'cream',12)
        for i in range(6):
            with at((75,85,9),i*60): rect((31,0,0),(13,11,16),'cream')
    if key=='starved':
        # On its back beside a bowl nobody filled.
        with at((46,-24,0),-10,Z,(.9,.95,1)):
            ball((0,0,72),(112,74,66),'orange',12,6)
            ball((0,8,118),(74,46,26),'cream',8,3)
            for sx in (-1,1):
                for sy in (-1,1):
                    with at((sx*66,sy*34,104),sx*(9+5*sy),Y):
                        rod((0,0,0),(0,0,118),15,'orange',6)
                        ball((0,0,128),(19,25,17),'cream',6,3)
            cyl((-106,0,74),46,20,'red',10)
            ball((-168,4,66),(70,66,58),'orange',10,5)
            ball((-196,58,60),(36,44,28),'cream',7,3)
            ball((-206,100,64),14,'ink',7,3)
            for s in (-1,1):
                with at((-158+s*30,60,96),0,X):
                    ball((0,-6,0),(25,18,25),'cream',7,3)
                    for a in (-45,45):
                        with at((0,14,0),a,Y): rect((0,0,0),(8,6,36),'ink')
                with at((-226,s*40-4,60),-70+s*14,Y): cut([(-20,0),(-24,46),(0,80),(24,48),(20,0)],0,13,'teal' if s>0 else 'orange')
            tube([(104,0,60),(136,0,40),(168,6,14)],9,'steel',5,Y)
            ball((176,8,16),17,'ink',6,3)
        # The bowl, licked clean, and the spider that moved in.
        with at((88,96,0),0):
            loft((0,0,0),[(0,0),(62,0),(64,8),(52,44),(46,44),(41,14),(0,12)],['steel','steel','steel','cream','steel','steel','steel'],10)
            for a in range(0,180,60):
                with at((0,0,41),a): rod((-46,0,0),(46,0,0),1.6,'cream',4)
            ball((12,6,46),9,'ink',5,3)
        # A little flag to give up with.
        rod((150,-70,0),(150,-70,300),7,'wood')
        cut([(150,300),(150,236),(68,246),(86,270),(68,292)],-70,6,'cream')
    if key=='expensive_oops':
        profile=[(0,0),(83,0),(93,23),(59,48),(135,112),(161,195),(127,264),
                 (55,320),(55,362),(92,381),(93,398),(75,397),(37,363),(0,281)]
        loft((0,0,0),profile,['bone','gold','teal','cream','cream','ice','cream','teal',
             'gold','gold','cream','teal','coal'],14)
        for s in (-1,1):
            tube([(s*x,0,z) for x,z in [(44,334),(148,352),(196,310),(179,270),(122,222)]],
                 13,'gold',7,Y)
        def crack(points):
            def point(a,z):
                r=np.interp(z,[t for _,t in profile[1:11]],[r for r,_ in profile[1:11]])+2
                return (r*sin(a),r*cos(a),z)
            tube([point(a,z) for a,z in points],6,'wood',5,X)
        crack([(.43,395),(.21,362),(-.21,320),(-.07,264),(-.38,195),(.16,112),(.06,48)])
        crack([(-.38,195),(.09,205),(.44,193),(.87,228)])
        with at((0,159,187),-21,Y): rect((0,0,0),(121,8,39),'ochre')
    if key=='most_deaths':
        tomb(0,-29,0,240,337,'skull')
        for s in (-1,1):
            with at((s*128,11,26),s*17,Y):
                rect((0,0,82),(41,30,182),'bone',5)
                rect((0,0,119),(118,36,37),'bone',4)
        rect((0,0,15),(325,159,30),'steel',6)
        for i in range(5):
            with at(((i-2)*25,-1,55),68 if i==4 else -8,Y):
                rect((-10 if i==4 else 0,0,-53 if i==4 else 0),(8,7,90 if i==4 else 39),'red')
    if key=='gravity':
        loft((0,0,0),[(0,0),(126,0),(177,73,125),(176,106,124),(129,106,89),(96,35),(0,30)],
             ['steel','steel','orange','brass','coal','ink'],12)
        bot((7,0,330),'red',1.33,176)
        for s in (-1,1):
            tube([(s*48,0,295),(s*62,1,349),(s*105,1,385+s*36)],19,'ink',6,Y)
            with at((s*108,0,385+s*36),s*38,Y): rect((0,0,0),(74,114,52),'coal',14)
    if key=='friendly_fire':
        bot((48,0,0),'mint',1.42,-12,True)
        # One arrow, still sporting its heart-shaped fletching.
        rod((-168,3,382),(65,3,163),11,'brass')
        with at((-137,3,357),-45,Y):
            cut([(0,-60),(-64,4),(-56,42),(-22,55),(0,33),(22,55),(56,42),(64,4)],0,26,'red')
        tube([(112,0,105),(149,0,66),(133,0,15)],15,'coal',6,Y)
        ball((127,0,24),25,'mint',7,3)
    if key=='fast_exit':
        with at((-42,0,185),-16,Y):
            wheel((0,0,0),153,82,'brass',20,8)
            wheel((0,42,0),135,14,'cream',20)
            panel(0,50,0,190,190,'timer')
            rod((0,53,0),(-77,53,85),8,'red')
            wheel((0,57,0),13,12,'ink')
            cyl((0,0,168),17,45,'steel')
            cyl((0,0,197),39,23,'red')
            for s in (-1,1):
                with at(angle=45*s,axis=Y): cyl((0,0,157),23,32,'steel')
        tomb(94,71,0,137,190,'rip')
        rect((-40,0,20),(166,82,40),'wood',6)
    if key=='day_one':
        # No second page on this desk calendar.
        with at((0,0,167),-9,Y):
            rect((0,0,0),(297,92,303),'red',12)
            rect((0,44,-26),(274,26,231),'bone',7)
            panel(0,58,-26,255,215,'one')
            for x in (-97,0,97):
                tube([(x,-50,118),(x,-46,172),(x,0,194),(x,52,171),(x,54,104)],12,'gold',7,X)
        boxfeet=[(-100,0,22),(100,0,20)]
        for p in boxfeet: rect(p,(61,118,44),'steel')


def guests(key):
    if key=='house_loses':
        for i in (-1,0,1):
            with at((i*74,i*22,157),i*23,Y):
                rect((0,0,0),(165,14,276),'bone',4)
                panel(0,8.5,0,158,266,['queen','king','ace'][i+1])
        for i in range(6): cyl((-99,84,8+i*16),54,16.3,'red' if i%2 else 'cream',10)
        with at((74,69,60),58,Y):
            for i in range(-2,3): cyl((0,0,i*16),51,16.3,'teal' if i%2 else 'cream',10)
        rect((0,0,23),(114,60,46),'brass')
    if key=='soft_touch':
        rect((-25,-24,141.5),(264,151,284),'teal',18)
        rect((-24,49,145),(230,26,245),'coal',8)
        rect((-23,63,145),(209,18,221),'steel',6)
        wheel((-35,86,151),78,36,'brass',16,6)
        panel(-35,105,151,106,106,'dial')
        wheel((-35,116,151),27,26,'ink')
        for z in (80,211): cyl((-139,70,z),15,52,'silver',8)
        # A feather in place of a lock pick.
        with at((46,74,107),24,Y):
            rod((0,0,0),(0,0,292),6,'gold')
            cut([(1,34),(-29,78),(-38,121),(-12,114),(-44,144),(-38,230),(-10,273),(4,308),
                 (34,231),(42,156),(13,169),(36,135),(23,84)],-5,10,'cream')
    if key=='jackpot':
        rect((0,0,82),(91,48,164),'wood',8)
        wheel((0,0,210),181,62,'gold',24,7)
        # Radial wheel art uses the disc's full diameter.
        disc(0,32,210,165,'roulette')
        wheel((0,40,210),49,18,'red',12)
        rect((0,53,210),(61,7,18),'cream')
        rect((0,53,210),(18,8,61),'cream')
        cut([(0,338),(-35,418),(35,418)],30,40,'gold')
        for i in range(12):
            a=tau*i/12
            ball((171*cos(a),34,210+171*sin(a)),9,'cream',5,3)
    if key=='party_pooper':
        loft((0,0,0),[(0,0),(182,0,123),(204,32,143),(177,55,115),(0,46)],'blue',12,.33)
        for s in (-1,1):
            for j in (-1,1):
                with at((s*129,j*71,36),s*(30+13*j),Y):
                    loft((0,0,0),[(0,0),(49,0),(52,38),(33,46),(49,64),(48,83),(0,129)],
                         ['blue','red','wine','red','gold','blue'],8)
        for i in range(2):
            tube([(-132,67,61+i*29),(-51,67,46+i*25),(43,67,43+i*21),(142,67,68+i*29)],22,
                 ['red','gold'][i],7,Y)
        rod((-37,0,43),(119,0,375),9,'silver')
        ball((119,0,375),48,'red')
    if key=='exact_change':
        rect((0,0,176),(231,159,353),'red',16)
        panel(0,80,196,202,280,'vend')
        rect((0,86,57),(160,17,47),'ink',6)
        rect((0,99,63),(135,13,22),'silver')
        for i in range(3): wheel((-74,84,179-31*i),10,10,'gold',8)
        coin((84,0,382),65,-23)
        for i in range(3): cyl((147,70,7+i*14),39,14.3,'gold',9)
    if key=='dinner_bell':
        loft((0,0,0),[(0,0),(115,0),(135,19),(133,40),(0,40)],'wood')
        loft((0,0,0),[(0,39),(174,42),(184,64),(168,78),(125,104),(113,188),(83,243),
             (39,262),(0,262)],['brass','brass','gold','ochre','gold','gold','gold','brass'],16)
        cyl((0,0,286),15,60,'steel')
        cyl((0,0,316),54,22,'red',12,6)
        with at((0,0,359),66,Y):
            ball((0,0,0),(49,48,72),'wine',9,5)
            rod((0,0,-108),(0,0,108),12,'bone')
            for s in (-1,1):
                for i in (-1,1): ball((i*13,0,s*108),19,'bone',6,3)
        for s in (-1,1):
            with at((s*115,0,217),s*21,Y): rect((0,0,0),(19,20,88),'red')
    if key=='bad_idea':
        # The extracted idol watches its new owner.
        for s in (-1,1):
            tube([(0,0,49),(s*126,0,107),(s*158,0,244),(s*114,0,382)],
                 [39,35,26,0],'purple',9,Y)
        loft((0,0,0),[(0,0),(104,0),(85,31),(49,54),(99,111),(0,116)],'brass')
        ball((0,0,192),(134,88,124),'purple',12,6)
        ball((0,70,192),(111,40,66),'aqua',10,5)
        ball((0,107,192),(22,9,65),'ink',7,4)
        star((0,0,345),57,'gold',24)
    if key=='overachiever':
        for i in (-1,0,1):
            with at((i*79,-abs(i)*28,156),i*19,Y):
                rect((0,0,0),(179,21,278),'oak',6)
                panel(0,13,0,166,258,'contract')
                rect((0,11,133),(81,17,33),'silver',4)
        rect((0,0,16),(270,112,32),'brass')
        star((0,20,318),81,'gold',30)
    if key=='regular_customer':
        loft((0,0,0),[(0,0),(151,0,97),(117,106,73),(142,186,118),(122,289,102),
             (75,356,64),(43,409,36),(0,426)],'purple',12,.77,
             lambda a,x,y,z:(x+max(0,z-315)**2*.008,y,z-abs(x)*.13))
        ball((0,83,214),(116,42,88),'ink',12,5)
        for s in (-1,1): ball((s*44,120,222),(17,11,32),'gold',7,4)
        rect((0,105,46),(247,102,92),'oak',6)
        for x in (-90,90): rect((x,106,47),(21,108,98),'brass')
        coin((0,153,76),49)
    if key=='good_boy':
        # A robot dog sitting to attention, an ear short.
        with at((0,0,0),24):
            for s in (-1,1):
                ball((s*72,-58,62),(46,72,62),'orange',8,4)
                ball((s*78,22,17),(27,45,18),'cream',7,3)
                rod((s*46,62,14),(s*42,44,176),19,'orange',8)
                ball((s*47,76,16),(27,40,17),'cream',7,3)
                rod((s*46,64,54),(s*45,58,92),21,'red',8)
            with at((0,0,116),24,X): ball((0,0,18),(79,70,122),'orange',12,6)
            ball((0,60,150),(48,26,66),'cream',7,3)
            cyl((0,30,214),60,20,'red',12)
            wheel((0,97,205),24,10,'gold',10)
            ball((0,40,292),(82,84,70),'orange',12,6)
            ball((0,124,266),(48,62,34),'orange',9,4)
            ball((0,122,246),(46,54,20),'cream',9,3)
            ball((0,186,280),17,'ink',7,3)
            for s in (-1,1):
                ball((s*36,84,340),(31,28,33),'cream',7,3)
                ball((s*33,110,344),12,'ink',6,3)
            with at((62,4,350),-20,Y): cut([(-22,0),(-28,58),(0,98),(27,60),(22,0)],0,15,'teal')
            with at((-64,4,342),58,Y): cut([(-22,0),(-28,58),(0,92),(27,60),(22,0)],0,15,'orange')
            tube([(0,-108,60),(0,-150,96),(0,-158,150)],10,'steel',6,X)
            ball((0,-158,172),25,'mint',8,4)
    if key=='ate_the_quota':
        # An empty bowl and what is left of the money.
        loft((-24,14,0),[(0,0),(122,0),(122,12),(98,88),(88,88),(80,30),(0,28)],['red','red','red','cream','steel','steel','steel'],16)
        rect((-24,14+112,46),(76,9,13),'cream')
        with at((-34,6,52),28,X):
            rod((-70,0,20),(70,0,20),12,'bone')
            for s in (-1,1):
                for i in (-1,1): ball((s*74,0,20+i*13),17,'bone',6,3)
        with at((66,-40,196),-16,Y):
            # The bites are cut out of the coin's edge.
            edge=[]
            for i in range(40):
                a=tau*i/40
                r=132
                for c in (.55,1.25,5.6):
                    d=abs((a-c+pi)%tau-pi)
                    if d<.34: r=min(r,132-46*sqrt(max(0,1-(d/.34)**2)))
                edge.append((r*cos(a),r*sin(a)))
            cut(edge,0,30,'gold')
            panel(0,15.6,-6,120,120,'coin')
        rect((66,-40,40),(70,60,80),'wood',6)
        for x,y,a in ((120,96,20),(150,40,-40),(92,130,70)):
            with at((x,y,7),a): cut([(-16,-7),(-4,12),(17,2),(6,-12)],0,9,'gold')


def disc(x,y,z,r,c):
    def point(i,j):
        a=tau*i/32
        return x+r*j*cos(a),y,z+r*j*sin(a)
    grid(32,1,point,c)
    key,v,fs=parts[-1]
    for tri,_,uv in fs:
        uv[:]=[(.5-(v[k,0]*1000-x)/(2*r),.5-(v[k,2]*1000-z-50)/(2*r)) for k in tri]


def build():
    for i,key in enumerate(IDS):
        node(key)
        with at(scale=(.001,)*3):
            base()
            with at((0,0,50)):
                (fame if i<10 else shame if i<18 else guests)(key)
        # Fill the stand: about a fifth bigger, but no taller than the cloth that hides it.
        mine=[part for part in parts if part[0]==key]
        k=min(1.2,.548/max(part[1][:,2].max() for part in mine))
        for part in mine: part[1][:]*=k
