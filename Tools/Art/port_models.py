"""Reusable original environment models. Unit is one metre, forward is +Z."""
from meshkit import Mesh
import math,random

def container(paint):
    m=Mesh(); m.box((0,1.28,0),(2.36,2.48,6.0),paint)
    for s in (-1,1):
        for k in range(23): m.box((s*1.19,1.28,-2.81+k*.254),(.08,2.29,.10),paint)
        for y in (.13,2.45): m.box((s*1.21,y,0),(.10,.12,6.09),'Steel')
        for z in (-2.99,2.99):
            m.box((s*1.17,1.3,z),(.13,2.58,.13),'Steel')
            for y in (.09,2.48):m.box((s*1.17,y,z),(.19,.17,.17),'Rubber')
        m.box((s*.58,1.28,-3.025),(1.11,2.23,.06),paint)
        for x in (.28,.84):
            m.rod((s*x,.22,-3.09),(s*x,2.35,-3.09),.029,'Galvanized',6)
            m.box((s*x,1.03,-3.13),(.3,.044,.06),'Galvanized')
        m.box((s*.75,1.88,-3.07),(.27,.19,.03),'Bone')
    m.write('Container'+paint)

def crane():
    m=Mesh()
    for x in (-8,8):
        for z in (-7,7):
            m.box((x,.65,z),(2.7,1.3,4),'Rubber')
            m.rod((x,1,z),(x*.79,22,z*.76),.56,'Ochre',8,.42)
        for y in (5,11,18):
            m.rod((x*.9,y,-6.2),(x*.9,y,6.2),.2,'Ochre')
        m.rod((x,4,-7),(x*.82,18,6),.18,'Oxide');m.rod((x,4,7),(x*.82,18,-6),.18,'Oxide')
    for z in (-5.4,5.4):
        m.rod((-6.4,22,z),(6.4,22,z),.52,'Ochre')
        m.rod((0,32,z),(23,22,z),.11,'Cable');m.rod((0,32,z),(-14,22,z),.11,'Cable')
        m.rod((0,22,z),(0,32,z),.35,'Ochre')
    for z in (-1.35,1.35):
        m.box((5,22,z),(42,.42,.38),'Ochre');m.box((5,24.0,z),(42,.25,.25),'Ochre')
        for i in range(14):
            x=-16+i*3;m.rod((x,22,z),(x+1.5,24,z),.105,'Ochre',6);m.rod((x+1.5,24,z),(x+3,22,z),.105,'Ochre',6)
    m.box((-12,22.98,0),(6,2.8,4.8),'Bone');m.box((-5,20.6,1.7),(2.1,2.7,2.7),'Glass')
    m.write('GantryCrane')
    m=Mesh();m.box((0,0,0),(2.6,.62,6.5),'Ochre')
    for x in (-1.0,1.0):
        for z in (-2.7,2.7):m.rod((x,.2,z),(x,12,z),.035,'Cable',5)
    m.write('Spreader')

def shed():
    m=Mesh();m.box((0,3.8,0),(26,7.6,14),'Siding')
    for s in (-1,1):
        for i in range(34):m.box((-12.7+i*.77,3.7,s*7.04),(.09,7.4,.11),'Galvanized')
        m.polygon([(-13,7.55,s*7),(-13,9.65,0),(13,9.65,0),(13,7.55,s*7)][::-s], 'Roof')
    for side in (-1,1):
        x=side*13.03
        m.polygon([(x,7.53,-7),(x,9.64,0),(x,7.53,7)][::side],'Siding')
        m.box((x,7.63,0),(.10,.13,13.9),'Galvanized')
        for i in range(6):
            m.box((x+side*.09,7.90+i*.13,0),(.12,.07,2.50-.18*i),'Steel')
        for i in range(15):
            x0=-12.75+i*1.82
            m.rod((x0,7.58,side*6.98),(x0,9.69,0),.031,'Galvanized',4)
    for x in (-8,0,8):
        m.box((x,2.25,-7.13),(5.15,4.5,.19),'Rubber')
        for j in range(12):m.box((x,.45+j*.31,-7.25),(4.82,.26,.12),'Galvanized')
        m.box((x,.19,-8.2),(6.3,.38,2.2),'Concrete')
        for s in (-1,1):m.rod((x+s*2.92,0,-8.8),(x+s*2.92,1.2,-8.8),.12,'Ochre')
    for i in range(14):m.box((-12+i*1.82,6.35,-7.12),(1.49,.99,.13),'Glass')
    m.write('TransitShed')

def street():
    m=Mesh();m.rod((0,0,0),(0,8.2,0),.14,'Galvanized',10,.07);m.rod((0,8.1,0),(2.1,8.55,0),.07,'Galvanized')
    m.box((2.1,8.48,0),(.95,.17,.39),'Steel');m.box((2.1,8.37,0),(.72,.03,.31),'Lamp');m.write('QuayLamp')
    m=Mesh()
    for y,r,r2 in [(0,.28,.24),(.27,.13,.15),(.62,.23,.24)]:m.rod((0,y,0),(0,y+.27,0),r,'Ochre',12,r2)
    m.write('Bollard')
    m=Mesh()
    for x in (-1.55,1.55):m.rod((x,0,0),(x,2.7,0),.08,'Galvanized')
    m.box((0,2.4,0),(3.75,1.28,.16),'Ink')
    for x in (-.96,.38):
        for a,b in [((x,1.88,-.12),(x+.65,2.4,-.12)),((x+.65,2.4,-.12),(x,2.91,-.12))]:m.rod(a,b,.11,'Bone',5)
    m.write('Chevron')

def foliage():
    m=Mesh();rng=random.Random(43);p=(0,0,0)
    for i in range(13):
        q=(.65*(i+1)**2/169,(i+1)*.62,.12*math.sin(i*.3));m.rod(p,q,.31-i*.011,'Bark',8,.28-i*.01);p=q
    for i in range(14):
        a=i*2.4;length=3.8+rng.random()*1.5
        for j in range(10):
            t=j/10;tt=(j+1)/10
            def pos(k):return [.65+length*k*math.cos(a),8+2.5*math.sin(k*2.6)-1.3*k,k*length*math.sin(a)]
            b=pos(t);e=pos(tt);m.rod(b,e,.055*(1-t)+.01,'Palm',4)
            for side in (-1,1):
                w=(.18+.85*math.sin(math.pi*(t+.04)))*side
                tip=(e[0]-math.sin(a)*w,e[1]-.31-abs(w)*.42,e[2]+math.cos(a)*w)
                m.polygon([b,e,tip],'Palm' if (i+j)%3 else 'LeafLight')
                m.polygon([tip,e,b],'Palm')
    m.write('CoconutPalm')
    m=Mesh()
    m.rod((0,0,0),(0,8.8,0),.35,'Bark',8,.12)
    for j in range(4):
        yy=1.5+j*1.65
        for i in range(13):
            a=i*2*math.pi/13+j;r=(3.0-j*.53)*(1+.13*math.sin(i*11))
            p=(r*math.sin(a),yy+.27*math.sin(i*4),r*math.cos(a));b=a+2*math.pi/13
            q=(r*math.sin(b),yy+.22*math.cos(i*3),r*math.cos(b))
            m.polygon([p,q,(0,yy+3.3,0)],'Pine' if i%3 else 'Palm')
    m.write('Pine')

def ferry():
    m=Mesh()
    for s in (-1,1):
        sections=[(-9,.74,.85),(-7,1.1,1.25),(3,1.13,1.4),(7,.85,1.4),(9,.08,1.65)]
        rings=[]
        for z,w,h in sections:rings.append([(s*2.0-w,.25,z),(s*2.0-w,h,z),(s*2.0+w,h,z),(s*2.0+w,.25,z),(s*2.0,-.36,z)])
        m.polygon(rings[0],'Marine');m.polygon(rings[-1][::-1],'Bone')
        for a,b in zip(rings,rings[1:]):
            for k in range(5):m.polygon([a[k],b[k],b[(k+1)%5],a[(k+1)%5]],'Bone' if k<3 else 'Marine')
    m.box((0,1.36,0),(6.6,.54,14.8),'Bone');m.box((0,2.6,-.55),(5.85,2.22,10.8),'Glass')
    for z in range(-5,6,2):
        for s in (-1,1):m.box((s*2.95,2.6,z),(.15,2.16,.18),'Bone')
    m.box((0,3.81,-.4),(6.6,.27,12.7),'Bone');m.box((0,4.38,1.85),(3.6,1.1,3.9),'Marine')
    m.rod((0,4.9,2),(0,6.9,2),.08,'Galvanized')
    # The passenger cabin has a wraparound glazing ribbon and weatherproof corner mullions.
    for z in (-5.99,4.89):
        for x in (-2.80,-1.48,0,1.48,2.80):m.box((x,2.63,z),(.13,1.98,.14),'Bone')
        for y in (1.88,3.47):m.box((0,y,z),(5.72,.12,.15),'Bone')
    for side in (-1,1):
        for z in (-7.05,5.46,7.15):
            m.rod((side*3.0,1.57,z),(side*3.0,2.42,z),.048,'Galvanized',6)
        for z0,z1 in [(-7.05,-5.95),(4.9,7.15)]:
            for y in (1.99,2.42):m.rod((side*3,y,z0),(side*3,y,z1),.042,'Galvanized',6)
        for y in (1.99,2.42):m.rod((side*.72,y,-7.05),(side*3,y,-7.05),.044,'Galvanized',6)
        m.rod((side*.72,1.57,-7.05),(side*.72,2.42,-7.05),.047,'Galvanized',6)
        m.box((side*2.97,2.04,-3.5),(.22,.53,.72),'Ochre')
        for z in (-4.01,-2.75):
            for xoff in (-.32,.32):
                m.rod((side*1.75+xoff,4.01,z),(side*1.75+xoff,4.20,z),.063,'Steel',6)
        m.rod((side*1.75,4.26,-4.30),(side*1.75,4.26,-2.48),.29,'Bone',12)
        for z in (-4.00,-2.78):m.rod((side*1.75,4.26,z),(side*1.75,4.26,z+.07),.304,'Steel',12)
        for z in (.55,1.72,2.89):m.box((side*1.823,4.51,z),(.12,.57,.91),'CarGlass')
    for x in (-1.18,0,1.18):m.box((x,4.51,3.841),(.97,.56,.12),'CarGlass')
    m.box((0,5.00,1.84),(4.00,.16,4.24),'Bone')
    m.rod((-.96,6.25,2),(.96,6.25,2),.057,'Galvanized',8)
    m.rod((0,5.80,2),(.73,6.25,2),.039,'Galvanized',6)
    m.box((0,6.58,2),(.92,.105,.31),'Bone')
    m.write('PassengerFerry')

if __name__=='__main__':
    for color in ['Oxide','Marine','Sage']:container(color)
    crane();shed();street();foliage();ferry()

def horizon():
    m=Mesh();rings=[]
    for j,(r,h) in enumerate([(1,0),(.86,.27),(.52,.62),(.19,.86)]):
        ring=[]
        for i in range(26):
            a=i*math.tau/26;t=1+.19*math.sin(a*3+.8)+.13*math.cos(a*5);ring.append((45*r*t*math.cos(a),16*h*(1+.35*math.sin(3*a)+.20*math.cos(5*a)),31*r*t*math.sin(a)))
        rings.append(ring)
    for a,b in zip(rings,rings[1:]):
        for i in range(26):
            j=(i+1)%26;m.polygon([a[i],b[i],b[j]],'Haze');m.polygon([a[i],b[j],a[j]],'Haze')
    for i in range(26):m.polygon([rings[-1][i],(0,17,0),rings[-1][(i+1)%26]],'Haze')
    m.write('Island')
    m=Mesh();m.box((0,6,0),(13,12,9),'Concrete');m.box((0,12.2,0),(13.8,.55,9.8),'Bone')
    for s in (-1,1):
        for y in (2.2,5.1,8,10.7):
            for x in (-5,-2.5,0,2.5,5):m.box((x,y,s*4.57),(1.82,1.48,.14),'Glass')
            m.box((0,y-1.04,s*4.68),(13,.19,.48),'Bone')
    m.write('PortOffice')
if __name__=='__main__':horizon()

def terminal():
    m=Mesh()
    m.box((0,.13,0),(15,.26,6.8),'Concrete')
    m.box((0,1.94,.64),(12.4,3.6,3.46),'Bone')
    for x in (-4.85,-1.75,1.75,4.85):
        m.box((x,1.98,-1.13),(2.48,1.48,.17),'Glass')
        m.box((x,.98,-1.34),(2.65,.14,.62),'Steel')
    m.box((0,3.25,-1.15),(12.64,.54,.18),'Marine')
    for i in range(17):
        m.box((-6.4+.8*i,3.43,-2.03),(.805,.16,2.23),'Bone' if i%2==0 else 'Ochre')
        m.box((-6.4+.8*i,3.29,-3.1),(.805,.27,.09),'Bone' if i%2==0 else 'Ochre')
    for x in (-6.2,0,6.2):m.rod((x,.20,-2.90),(x,3.42,-2.90),.065,'Steel',8)
    m.box((0,3.88,.70),(13.05,.30,4.20),'Roof')
    for x in (-3.5,3.5):
        m.box((x,.66,-2.67),(2,.14,.48),'Oxide')
        for k in (-.7,.7):m.box((x+k,.36,-2.67),(.14,.54,.38),'Steel')
    m.write('TicketHall')
    m=Mesh()
    for x in (-3.0,0,3):
        m.rod((x,0,0),(x,1.13,0),.058,'Galvanized',6)
    for y in (.40,1.05):m.rod((-3,y,0),(3,y,0),.047,'Galvanized',6)
    m.write('QuayRailing')
    for variant in (0,1):
        m=Mesh();jacket='Ochre' if variant==0 else 'Sage';pants='Ink' if variant==0 else 'Marine'
        skin='Bark' if variant==0 else 'Oxide'
        for side in (-1,1):
            x=side*.108
            m.rod((x,.12,side*.08),(x*1.2,.90,0),.078,pants,8,.108)
            m.box((x,.075,side*.08+.064),(.17,.12,.30),'Rubber')
            m.rod((side*.227,1.37,.008),(side*.30,1.08,-side*.075),.068,jacket,8,.057)
            m.rod((side*.30,1.08,-side*.075),(side*.33,.91,.11),.052,skin,8,.045)
        m.rod((0,.85,0),(0,1.37,0),.174,jacket,10,.235)
        if variant==0:m.rod((0,1.14,0),(0,1.19,0),.218,'Bone',10)
        m.rod((0,1.37,0),(0,1.48,.014),.085,skin,9);m.rod((0,1.47,.014),(0,1.69,.015),.115,skin,10,.12)
        m.rod((0,1.65,.014),(0,1.725,.014),.135,'Ochre' if variant==0 else 'Graphite',10,.085)
        m.write('Dockhand' if variant==0 else 'Passenger')
    m=Mesh()
    for s in (-1,1):
        m.box((s*.94,.86,0),(.15,1.72,2.62),'Steel');m.box((0,1.80,s*.86),(2.16,.17,2.04),'Bone')
    for x in (-.66,.66):
        for z in (-.79,.79):m.rod((x-.13,.31,z),(x+.13,.31,z),.31,'Rubber',12)
    m.box((0,.53,0),(1.96,.19,2.64),'Concrete')
    for i in range(3):m.box((0,.81+i*.31,.05-i*.13),(1.24,.30,1.63),'Oxide' if i==1 else 'Ochre')
    m.write('BaggageCart')
if __name__=='__main__':terminal()

if __name__=='__main__':
    m=Mesh();m.box((0,1.07,0),(.31,2.14,.18),'Ink')
    for y in (.43,1.56,1.83):m.box((0,y,-.01),(.322,.16,.20),'Marking' if y<1 else 'Ochre')
    m.write('SectorPost')

def walker():
    m=Mesh();m.rod((0,.84,0),(0,1.38,0),.17,'Marine',10,.235)
    m.rod((0,1.37,0),(0,1.49,.012),.078,'Bark',9)
    m.rod((0,1.47,.014),(0,1.69,.015),.114,'Bark',10,.12)
    m.rod((0,1.65,.014),(0,1.724,.014),.135,'Graphite',10,.086)
    m.box((0,1.12,-.16),(.30,.39,.17),'Oxide');m.write('WalkerTorso')
    m=Mesh();m.rod((0,-.75,.025),(0,0,0),.068,'Graphite',8,.10);m.box((0,-.79,.073),(.157,.115,.263),'Rubber');m.write('WalkerLeg')
    m=Mesh();m.rod((0,0,0),(0,-.24,-.024),.070,'Marine',8,.056);m.rod((0,-.24,-.024),(0,-.47,.025),.052,'Bark',8,.047);m.write('WalkerArm')
if __name__=='__main__':walker()

def timing():
    m=Mesh()
    for s in (-1,1):
        x=s*8.65;m.box((x,.14,0),(1.0,.28,1.15),'Concrete')
        for z in (-.34,.34):m.rod((x,.18,z),(x,5.76,z),.127,'Galvanized',8)
        for y in (.8,2.25,3.7,5.15):m.rod((x,y,-.34),(x,y+.61,.34),.07,'Steel',6)
    for z in (-.34,.34):
        for y in (4.95,5.77):m.rod((-8.65,y,z),(8.65,y,z),.11,'Galvanized',8)
        for i in range(13):
            x=-8.65+i*1.33;m.rod((x,4.95,z),(x+.66,5.77,z),.060,'Steel',6);m.rod((x+.66,5.77,z),(x+1.33,4.95,z),.060,'Steel',6)
    m.box((0,5.32,-.03),(3.38,.89,.77),'Ink')
    for s in (-1,1):m.box((s*5,5.33,-.03),(3.13,.74,.62),'Marine')
    m.write('TimingGantry')
    m=Mesh();m.rod((0,0,0),(0,0,-.093),.235,'Lamp',18);m.write('StartLamp')
if __name__=='__main__':timing()
