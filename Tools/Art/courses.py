"""Bake roads, branch correspondence, set dressing and collision surfaces from editable control points."""
import json, math, random
import numpy as np
from meshkit import Mesh,ROOT
from terrain import Landscape

PORT=[(82,-132,1.4),(102,-82,1.6),(119,-20,2.0),(133,45,2.5),(129,105,2.8),(106,173,2.4),(56,213,2.1),(-14,205,2.3),(-64,175,4.4),(-101,127,5.4),(-100,64,3.8),(-65,25,2.8),(-88,-26,2.5),(-97,-88,2.1),(-56,-140,1.7),(10,-163,1.4)]
RIDGE=[(71,-98,2),(110,-40,4),(107,22,8),(78,90,13),(15,135,16),(-35,107,11),(-79,62,7),(-65,10,4),(-104,-43,8),(-85,-89,7),(-20,-127,3)]
VALLEY=[(75,-100,1),(94,-26,3),(70,42,6),(95,111,9),(47,157,12),(-22,138,9),(-79,90,5),(-66,29,3),(-87,-18,2),(-48,-89,3),(3,-125,2)]
NEON=[(52*math.cos(t),36*math.sin(t),1) for t in np.linspace(0,2*math.pi,13)[:-1]]
def curve(knots,loop=True,n=18):
 p=np.array([[x,y,z] for x,z,y in knots]);out=[]
 for i in range(len(p) if loop else len(p)-1):
  def loc(k):return p[k%len(p)] if loop else p[max(0,min(len(p)-1,k))]
  a,b,c,d=(loc(i+k) for k in [-1,0,1,2])
  for t in np.arange(n)/n:
   out.append(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3))
 out.append(p[0] if loop else p[-1]);return np.array(out)
def lengths(p):return np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
def sample(p,ds,t):
 d=np.clip(t,0,1)*ds[-1];i=min(len(p)-2,max(0,np.searchsorted(ds,d,side='right')-1));f=(d-ds[i])/(ds[i+1]-ds[i]);q=p[i]*(1-f)+p[i+1]*f
 h=p[i+1]-p[i];h/=np.linalg.norm(h);r=np.array([h[2],0,-h[0]]);r/=np.linalg.norm(r);return q,h,r
def rows(p,half,closed=True,lo=0,hi=1):
 ds=lengths(p);n=max(4,int(np.ceil(ds[-1]/4)));out=[]
 for t in np.linspace(0,1,n+1):
  q,h,r=sample(p,ds,t);a=sample(p,ds,(t-.012)%1 if closed else max(0,t-.03))[1];b=sample(p,ds,(t+.012)%1 if closed else min(1,t+.03))[1]
  change=math.atan2(a[2]*b[0]-a[0]*b[2],a[0]*b[0]+a[2]*b[2]);bank=np.clip(-change*.27,-.095,.095)
  out.append(dict(x=round(q[0],3),y=round(q[1],3),z=round(q[2],3),rx=round(r[0],5),rz=round(r[2],5),bank=round(float(bank),5),w=half,t=round(lo+(hi-lo)*t,7)))
 if closed:out[-1]=dict(out[0],t=1.)
 return out
def pt(a,off=0,up=0):return np.array([a['x']+a['rx']*off,a['y']+a['bank']*off+up,a['z']+a['rz']*off])
def ribbon(m,a,b,left,right,name,up=0):
 m.polygon([pt(a,left,up),pt(b,left,up),pt(b,right,up),pt(a,right,up)],name)
def road(key,rr,half,branch=False,terrain=None):
 m=Mesh();marks=Mesh()
 for i,(a,b) in enumerate(zip(rr,rr[1:])):
  ribbon(m,a,b,-half,half,'Asphalt')
  for s in [-1,1]:
   u,v=sorted([s*half,s*(half+.85)]);ribbon(m,a,b,u,v,'Concrete',-.012)
   near=s*(half+.85);outer=s*(half+4)
   aa=pt(a,outer);bb=pt(b,outer)
   for point in (aa,bb):point[1]=terrain.elevation(point[0],point[2])-.04 if terrain else -.27
   quad=[pt(a,near,-.025),pt(b,near,-.025),bb,aa];m.polygon(quad if s==1 else quad[::-1],'Earth')
   if not branch or .13<(a['t']-rr[0]['t'])/(rr[-1]['t']-rr[0]['t'])<.89:
    u,v=sorted([s*(half-.35),s*(half-.19)]);ribbon(marks,a,b,u,v,'Marking',.028)
  if i%4==0 and not branch:ribbon(marks,a,b,-.082,.082,'Marking',.033)
 m.write(key);marks.write(key+'Paint')
def build(key,title,theme,knots,half,laps):
 base=curve(knots);ds=lengths(base);main=rows(base,half);props=[];signs=[]
 def put(model,x,y,z,yaw=0,scale=1): props.append(dict(model=model,x=round(float(x),2),y=round(float(y),2),z=round(float(z),2),yaw=round(float(yaw),2),scale=scale))
 def along(t,side,model,scale=1,angle=0):
  q,h,r=sample(base,ds,t);v=q+r*side;put(model,v[0],-.23,v[2],math.degrees(math.atan2(h[0],h[2]))+angle,scale)
 def sign(t,side,words):
  q,h,r=sample(base,ds,t);q+=r*side;signs.append(dict(text=words,x=round(q[0],2),y=round(q[1],2),z=round(q[2],2),yaw=round(math.degrees(math.atan2(h[0],h[2])),2)))
 def param_at(k):return ds[k*18]/ds[-1]
 freight=[];launch=[];landing=[];lo=hi=0;ground='Sand' if theme=='ridge' else 'Moss' if theme=='valley' else 'Earth'
 terrain=Landscape(main,theme) if theme in ('ridge','valley') else None
 if terrain:terrain.bake(key)
 road(key+'Road',main,half,terrain=terrain)
 if key=='HarborShift':
  lo,hi=param_at(2),param_at(6);fork=[knots[2],(114,9,2.04),(96,43,2.16),(85,79,2.3),(91,130,2.7),(87,172,2.5),(71,199,2.20),knots[6]]
  freight=rows(curve(fork,False),5.5,False,lo,hi)
  for o,e in [(freight[0],main[round(lo*(len(main)-1))]),(freight[-1],main[round(hi*(len(main)-1))])]:o['bank']=e['bank']
  for o in freight:o['y']+=.035
  road(key+'Freight',freight,5.5,True)
  for label,begin,end,heights in [('Launch',.700,.729,(0,1.82)),('Landing',.7404,.805,(.90,0))]:
   arr=[];m=Mesh()
   for t in np.linspace(begin,end,20):
    q,h,r=sample(base,ds,t);s=(t-begin)/(end-begin);offset=half*.52+(1-s)*2.0 if label=='Launch' else half*.52;q+=r*offset
    match=main[round(t*(len(main)-1))];y=q[1]+match['bank']*offset+.065+heights[0]*(1-s)+heights[1]*s
    arr.append(dict(x=round(q[0],3),y=round(y,3),z=round(q[2],3),rx=round(r[0],5),rz=round(r[2],5),bank=0,w=2.85 if label=='Launch' else 3.40,t=round(t,7)))
   for i,(a,b) in enumerate(zip(arr,arr[1:])):
    width=a['w'];ribbon(m,a,b,-width,width,'Concrete')
    for side in [-1,1]:
     u,v=sorted([side*(width-.27),side*(width-.05)]);ribbon(m,a,b,u,v,'Stripe' if i%3 else 'Ink',.018)
     topA=pt(a,side*width);topB=pt(b,side*width);botA=topA.copy();botB=topB.copy();botA[1]-=max(.05,a['y']-sample(base,ds,a['t'])[0][1]+.2);botB[1]-=max(.05,b['y']-sample(base,ds,b['t'])[0][1]+.2)
     m.polygon([topA,topB,botB,botA][::side],'Steel')
   m.write(key+label)
   if label=='Launch':launch=arr
   else:landing=arr
  # Container blocks flank the freight road. Leave a continuous carriageway through the storage yard.
  fpoints=np.array([[a['x'],a['z']] for a in freight])
  centre=np.array([[a['x'],a['z']] for a in main])
  for ix in range(8):
   for iz in range(7):
    x=53+ix*8.0;z=33+iz*18.0
    if np.min(np.linalg.norm(fpoints-[x,z],axis=1))<13 or np.min(np.linalg.norm(centre-[x,z],axis=1))<17:continue
    for level in range(1+(ix*7+iz*3)%3):
     put(['ContainerOxide','ContainerSage','ContainerMarine'][(ix+iz+level)%3],x,-.23+level*2.59,z,8)
  for x,z,yaw in [(150,7,140),(151,104,104),(141,181,120)]:put('GantryCrane',x,-.22,z,yaw)
  put('GantryCrane',77,-.22,-45,68);put('GantryCrane',96,43,-20);put('Spreader',96,7.4,43,-20)
  # Passenger frontage and quayside apron follow the same curb alignment as the road.
  for t,dist in [(.027,19),(.055,-21),(.45,22),(.96,23)]:
   along(t,dist,'TicketHall',1,90 if dist<0 else -90)
   for j in range(4):
    along(t+(j-1.5)*.0038,dist+(-5 if dist>0 else 5),'Passenger' if j%2 else 'Dockhand',.94+.04*j,58*j)
   along(t+.007,dist,'BaggageCart',1.0,56)
  for t in np.arange(.06,.368,.007):
   q,h,r=sample(base,ds,t)
   if q[0]<99:continue
   put('QuayRailing',155.8,.26,q[2],90);put('Bollard',158.0,.30,q[2],0,.88)
  for x,z,ang in [(51,-68,17),(39,110,5),(-53,64,-20),(-132,-59,-15)]:put('TransitShed',x,-.22,z,ang)
  for t in [.035,.12,.155,.41,.58,.69,.83,.94]:along(t,-half-5,'QuayLamp')
  sign(max(.01,lo-.033),-half-2,'SEA WALL  /  FREIGHT');sign(.646,-half-3,'SERVICE RAMP   >')
  sign(.945,-half-2,'FERRY TERMINAL')
 elif theme=='city':
  for t in np.linspace(.06,.98,8):along(t,half+20,'TransitShed',.7)
  for t in [.12,.49,.74]:along(t,half+31,'GantryCrane',.76)
  sign(.10,-half-3,'QUAY CIRCUIT')
 rng=random.Random(21+len(key))
 for i,t in enumerate(np.linspace(.012,.997,54 if key!='NeonLoop' else 18)):
  s=1 if i%2 else -1
  if key=='HarborShift' and .10<t<.5:continue
  along(t,s*(half+6+rng.uniform(1,12)),'Pine' if theme=='valley' else 'CoconutPalm' if theme=='port' or theme=='city' else 'Mesa',round(rng.uniform(.73,1.28),2),rng.randrange(360))
 if terrain:
  for i,t in enumerate(np.linspace(.01,.985,82 if theme=='valley' else 23)):
   side=(-1 if i%3 else 1)*(half+rng.uniform(20,62))
   along(t,side,'Pine' if theme=='valley' else 'Mesa',round(rng.uniform(.86,1.65) if theme=='valley' else rng.uniform(1.9,3.7),2),rng.randrange(360))
 for t in [.22,.52,.69,.89]:
  if not (lo<t<hi):along(t,half+2,'Chevron',.92)
 for i in range(10):
  a=math.tau*(i+.2)/10;rad=360+(i%3)*59
  put('Island',math.sin(a)*rad,-1.6,math.cos(a)*rad,i*37,1.65+(i%3)*.51)
 if theme in ('city','port'):
  for x,z,yaw in [(-9,-56,15),(-19,-66,15),(-44,99,-12),(18,165,14)]:put('PortOffice',x,-.23,z,yaw,.85 if theme=='city' else 1)
 gates=[.085,.46,.68,.925] if freight else [.18,.42,.67,.88]
 # Painted service aprons, seams, crosshatching and parking bays use two shared meshes.
 if theme in ('port','city'):
  paving=Mesh();paint=Mesh()
  def pavement(x,z,w,l,yaw,deck):
   ang=math.radians(yaw)
   def q(u,v,h):return (x+u*math.cos(ang)+v*math.sin(ang),h,z-u*math.sin(ang)+v*math.cos(ang))
   def quad(mesh,u,v,ww,ll,h,mat):mesh.polygon([q(u,v,h),q(u,v+ll,h),q(u+ww,v+ll,h),q(u+ww,v,h)],mat)
   quad(paving,-w/2,-l/2,w,l,-.235,deck)
   for i in np.arange(-w/2+4.2,w/2,4.2):quad(paint,i,-l/2,.035,l,-.217,'Steel')
   for j in np.arange(-l/2+5,l/2,5):quad(paint,-w/2,j,w,.045,-.212,'Steel')
   for i in np.arange(-w/2+1.4,w/2-2,3.1):quad(paint,i,-l/2+.52,.12,4.0,-.193,'Stripe')
   quad(paint,-w/2+.6,-l/2+4.54,w-1.2,.12,-.19,'Stripe')
  for p in props:
   if p['model']=='TicketHall':pavement(p['x'],p['z'],22,13,p['yaw'],'Concrete')
   if p['model']=='TransitShed':pavement(p['x'],p['z'],34,25,p['yaw'],'Concrete')
  if theme=='port':pavement(94,85,84,146,0,'Concrete');pavement(146,32,22,232,0,'Concrete')
  paving.write(key+'Aprons');paint.write(key+'ApronPaint')
 # Slim timing poles mark the sector at both edges, with no collider in the carriageway.
 for t in gates:
  for side in (-1,1):
   q,h,r=sample(base,ds,t);point=q+r*side*(half+.72);rr=main[round(t*(len(main)-1))]
   put('SectorPost',point[0],q[1]+rr['bank']*side*(half+.72),point[2],math.degrees(math.atan2(h[0],h[2])))
 if terrain:
  for p in props:
   if p['model'] not in ('Island','SectorPost'):p['y']=round(float(terrain.elevation(p['x'],p['z']))-.06,3)
 data=dict(id=key,title=title,theme=theme,laps=laps,halfWidth=half,length=round(ds[-1],3),main=main,freight=freight,launch=launch,landing=landing,gates=gates,props=props,signs=signs,ground=ground)
 (ROOT/'Assets/Resources/Coastal/Courses'/(key+'.json')).write_text(json.dumps(data,separators=(',',':'))+'\n')
 print(key,round(ds[-1]),'m',len(props),'placements')
if __name__=='__main__':
 m=Mesh()
 rings=[]
 for h,r in [(0,1.3),(.65,1.08),(1.4,.88),(2.1,.92),(2.4,.75),(3.3,.66),(3.4,.73),(4.35,.52)]:
  ring=[]
  for i in range(18):
   a=i*math.tau/18;f=1+.10*math.sin(a*3+.6)+.08*math.cos(a*5)
   ring.append((4.1*r*f*math.cos(a),h*(1+.055*math.sin(a*4)),3.1*r*f*math.sin(a)))
  rings.append(ring)
 for j,(low,high) in enumerate(zip(rings,rings[1:])):
  for i in range(18):
   k=(i+1)%18;m.polygon([low[i],high[i],high[k],low[k]],'Sand' if j%3 else 'Earth')
 m.polygon(rings[-1][::-1],'Sand')
 m.write('Mesa')
 for args in [('HarborShift','Harbor Shift','port',PORT,7.5,2),('NeonLoop','Neon Harbor','city',NEON,6.,3),('SunsetRidge','Sunset Ridge','ridge',RIDGE,7.0,2),('PineValley','Pine Valley','valley',VALLEY,6.8,2)]:build(*args)
