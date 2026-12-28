"""Intersect ballistic tyre paths with the actual, baked, upward-facing road and landing triangles."""
import math,struct
from pathlib import Path

def surface(path,slot):
    with path.open('rb') as f:
        mats=[];nv=0
        for row in f:
            line=row.decode().strip()
            if line.startswith('comment material '):mats.append(line[17:])
            if line.startswith('element vertex '):nv=int(line.split()[-1])
            if line=='end_header':break
        vertices=list(struct.iter_unpack('<8f',f.read(nv*32)))
        return [(vertices[a][:3],vertices[b][:3],vertices[c][:3]) for _,a,b,c,m in struct.iter_unpack('<BiiiB',f.read()) if mats[m]==slot]

def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])

def intersects(p,segment,triangle):
    a,b,c=triangle;e1=sub(b,a);e2=sub(c,a);normal=cross(segment,e2);det=dot(e1,normal)
    if det<1.e-9:return 2
    t=sub(p,a);u=dot(t,normal)/det
    if not 0<=u<=1:return 2
    q=cross(t,e1);v=dot(segment,q)/det
    if v<0 or u+v>1:return 2
    k=dot(e2,q)/det
    return k if 0<=k<=1 else 2

def sweep(data,models):
    def point(d):return d['x'],d['y'],d['z']
    takeoff=data['launch'];start=point(takeoff[-1]);direction=sub(start,point(takeoff[-2]))
    norm=math.sqrt(dot(direction,direction));direction=tuple(x/norm for x in direction)
    triangles=[]
    for name,slot,label in [('Landing','Concrete','landing'),('Road','Asphalt','bypass')]:
        for tri in surface(models/(data['id']+name+'.ply'),slot):
            if min(math.dist(start,vertex) for vertex in tri)>145:continue
            xs=[v[0] for v in tri];zs=[v[2] for v in tri];triangles.append((min(xs),max(xs),min(zs),max(zs),tri,label))
    results={}
    for speed in [16,20,23,26,29,32,36,40,44,48,52,56,60]:
        previous=start
        for step in range(1,340):
            t=step*.008
            cur=(start[0]+direction[0]*speed*t,start[1]+direction[1]*speed*t-4.905*t*t,start[2]+direction[2]*speed*t)
            direction_now=sub(cur,previous);hits=[]
            for xmin,xmax,zmin,zmax,tri,label in triangles:
                if max(previous[0],cur[0])<xmin or min(previous[0],cur[0])>xmax or max(previous[2],cur[2])<zmin or min(previous[2],cur[2])>zmax:continue
                k=intersects(previous,direction_now,tri)
                if k<=1:hits.append((k,label))
            if hits:results[speed]=(min(hits)[1],round(t,3));break
            previous=cur
        else:results[speed]=('outside',0)
    return results
