"""Four original aero packages fitted in metres to the project's touring coupe."""
from meshkit import Mesh
def blade(m,z,y,w,depth,arch,mat):
    rows=[]
    for x in (-1,-.70,0,.70,1):
        h=y+arch*x*x;half=w*.5*x
        rows.append([(half,h-.034,z+depth*.50),(half,h+.011,z+depth*.39),(half,h+.046,z-depth*.12),(half,h+.009,z-depth*.50)])
    for a,b in zip(rows,rows[1:]):
        for i in range(4):
            j=(i+1)%4;m.polygon([a[i],a[j],b[j],b[i]],mat)
    m.polygon(rows[0][::-1],mat);m.polygon(rows[-1],mat)
def fittings():
    m=Mesh()
    for z in (-.66,-.10):
        for side in (-1,1):m.rod((side*.54,1.075,z),(side*.49,1.23,z),.034,'Graphite')
        m.rod((-.69,1.23,z),(.69,1.23,z),.032,'Alloy',8)
    blade(m,-1.83,.89,1.75,.24,.03,'Carbon');m.write('NightfallTouring')
    m=Mesh()
    for i in range(6):blade(m,-.93-i*.12,1.12-i*.021,1.31+i*.033,.13,.015,'Graphite')
    for s in (-1,1):m.rod((s*.65,1.10,-.87),(s*.73,.98,-1.66),.032,'Carbon')
    blade(m,-1.88,.95,1.86,.26,.045,'Carbon');m.write('VortexAero')
    m=Mesh()
    for s in (-1,1):
        m.rod((s*.65,.86,-1.62),(s*.66,1.17,-1.88),.045,'Graphite',8)
        m.box((s*1.03,1.19,-1.88),(.037,.23,.41),'Carbon')
    blade(m,-1.9,1.19,2.06,.36,-.045,'Carbon')
    blade(m,2.22,.20,1.77,.34,.034,'Carbon');m.write('AfterburnTrack')
    m=Mesh()
    for s in (-1,1):
        m.rod((s*.79,.82,-1.68),(s*.84,1.04,-1.92),.05,'Graphite')
        for i in range(2):
            m.box((s*(.27+i*.19),.28,-1.92),(.042,.23,.43),'Graphite')
    blade(m,-1.97,1.01,2.20,.48,.095,'Carbon')
    blade(m,2.22,.22,1.97,.37,.07,'Carbon');m.write('PhantomTail')
if __name__=='__main__':fittings()
