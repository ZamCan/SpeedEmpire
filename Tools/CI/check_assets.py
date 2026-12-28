"""Check the actual binary meshes, collision corridors, material references and boot scene."""
from pathlib import Path
import json, math, struct, re
from check_jump import sweep
root=Path(__file__).resolve().parents[2];assets=root/'Assets';coast=assets/'Resources/Coastal';models=coast/'Models'
def check_mesh(path):
    with path.open('rb') as f:
        assert f.readline()==b'ply\n' and f.readline()==b'format binary_little_endian 1.0\n',path
        slots=[];nv=nf=0
        for line in f:
            line=line.decode().strip()
            if line.startswith('comment material '):slots.append(line[17:])
            if line.startswith('element vertex '):nv=int(line.split()[-1])
            if line.startswith('element face '):nf=int(line.split()[-1])
            if line=='end_header':break
        assert nf and nv and all((coast/'Materials'/(s+'.mat')).exists() for s in slots),path
        vertices=list(struct.iter_unpack('<8f',f.read(nv*32)));areas=[]
        for n,a,b,c,m in struct.iter_unpack('<BiiiB',f.read()):
            assert n==3 and 0<=min(a,b,c)<=max(a,b,c)<nv and m<len(slots),path
            areas.append(m)
            if path.stem=='TransitShed' and slots[m]=='Roof':
                va,vb,vc=(vertices[i] for i in (a,b,c))
                assert (vb[2]-va[2])*(vc[0]-va[0])-(vb[0]-va[0])*(vc[2]-va[2])>0,(path,'Exterior roof must face skyward')
            if (path.stem.endswith(('Road','Freight')) and slots[m]=='Asphalt') or (path.stem.endswith(('Launch','Landing')) and slots[m]=='Concrete'):
                va,vb,vc=(vertices[i] for i in (a,b,c))
                normal_y=(vb[2]-va[2])*(vc[0]-va[0])-(vb[0]-va[0])*(vc[2]-va[2])
                assert normal_y>0 and va[4]>.75,(path,'Road face must receive wheel rays from above')
        assert len(areas)==nf and all(math.isfinite(s) for v in vertices for s in v),path
        return nv,nf
def corridor(d):
    boxes={'TransitShed':[(0,0,26,14)],'PortOffice':[(0,0,13,9)],'TicketHall':[(0,.64,12.4,3.46)],'GantryCrane':[(x,z,1.5,2.3) for x in (-7.7,7.7) for z in (-6.8,6.8)]}
    faults=[]
    for p in d['props']:
        k=p['model'];assert (models/(k+'.ply')).exists(),k
        bounds=boxes.get(k,[(0,0,2.43,6.08)] if k.startswith('Container') else [(0,0,.44,.44)] if k in ('Pine','CoconutPalm','QuayLamp') else [])
        angle=math.radians(p['yaw']);cs=math.cos(angle);ss=math.sin(angle);scale=p['scale']
        for cx,cz,w,l in bounds:
            for key in ('main','freight'):
                line=d[key];worst=1000
                for a,b in zip(line,line[1:]):
                    for f in (0,.5):
                        x=(a['x']+(b['x']-a['x'])*f)-p['x'];z=(a['z']+(b['z']-a['z'])*f)-p['z']
                        lx=x*cs-z*ss-cx*scale;lz=x*ss+z*cs-cz*scale
                        ds=math.hypot(max(0,abs(lx)-w*scale*.5),max(0,abs(lz)-l*scale*.5))-a['w']
                        worst=min(ds,worst)
                if worst<-.15:faults.append((k,p['x'],p['z'],key,round(worst,2)))
    return faults
def check_terrain(d):
    path=models/(d['id']+'Landscape.ply')
    with path.open('rb') as f:
        for line in f:
            if line.startswith(b'element vertex '):count=int(line.split()[-1])
            if line.strip()==b'end_header':break
        vertices=list(struct.iter_unpack('<8f',f.read(32*count)))
    n=math.isqrt(count);assert n*n==count
    step=vertices[1][0]-vertices[0][0]
    for row in d['main']:
        for lane in (-row['w'],0,row['w']):
            x=(row['x']+row['rx']*lane-vertices[0][0])/step;z=(row['z']+row['rz']*lane-vertices[0][2])/step
            i,j=int(x),int(z);a=x-i;b=z-j
            h0,h1,h2,h3=(vertices[u][1] for u in [j*n+i,j*n+i+1,(j+1)*n+i,(j+1)*n+i+1])
            terrain=h0+(h1-h0)*a+(h2-h0)*b if a+b<=1 else h3+(h2-h3)*(1-a)+(h1-h3)*(1-b)
            assert terrain<row['y']+row['bank']*lane-.09,(d['id'],row['t'],lane,terrain)
if __name__=='__main__':
    sizes={p.stem:check_mesh(p) for p in models.glob('*.ply')}
    for k in ('Coupe','Wheel'):assert sizes[k+'Far'][1]<sizes[k][1]
    for k in ('TimingGantry','StartLamp'):assert k in sizes
    for k in ('NightfallTouring','VortexAero','AfterburnTrack','PhantomTail','WalkerTorso','WalkerArm','WalkerLeg'):assert k in sizes
    for p in sorted((coast/'Courses').glob('*.json')):
        d=json.loads(p.read_text());main=d['main']
        assert d['gates']==sorted(d['gates']) and main[0]['t']==0 and main[-1]['t']==1
        assert all(a['t']<b['t'] for a,b in zip(main,main[1:]))
        assert abs(math.dist([main[0]['x'],main[0]['z']],[main[-1]['x'],main[-1]['z']]))<.01
        assert d['id']+'Road' in sizes and d['id']+'RoadPaint' in sizes
        if d['theme'] in ('ridge','valley'):check_terrain(d)
        errors=corridor(d);assert not errors,(d['id'],errors)
        if d['freight']:
            start,end=d['freight'][0]['t'],d['freight'][-1]['t']
            assert all(not start<g<end for g in d['gates'])
            a,b=d['launch'][-1],d['landing'][0];assert a['t']<b['t'] and d['length']*(b['t']-a['t'])>10
            assert a['y']-min(d['launch'][0]['y'],b['y'])>.65
            assert min(v['w'] for v in d['launch'])>2 and d['halfWidth']-d['launch'][0]['w']>4
            landings=sweep(d,models)
            assert landings[16][0]=='bypass' and all(hit=='landing' for speed,(hit,_) in landings.items() if speed>=20),landings
            print('Baked ramp geometry: 12 sampled takeoffs at 20–60 m/s intersect the landing deck; 16 m/s returns to the road.')
        print(d['title'],round(d['length']),'m',len(d['props']),'placements; racing corridor clear')
    def guid(p):return re.search(r'^guid: ([a-f0-9]{32})$',p.read_text(),re.M).group(1)
    scene=(assets/'Scenes/SpeedEmpire.unity').read_text()
    for name in ('CoastalRaceGame','CoastalStage'):assert guid(assets/('Scripts/Coastal/'+name+'.cs.meta')) in scene
    allmeta=list(assets.rglob('*.meta'));ids=[guid(p) for p in allmeta];assert len(ids)==len(set(ids))
    for p in coast.rglob('*'):
        if p.suffix!='.meta':assert Path(str(p)+'.meta').is_file(),p
    shader=guid(coast/'CoastalSurface.shader.meta')
    for p in (coast/'Materials').glob('*.mat'):assert shader in p.read_text(),p
    print(len(sizes),'binary models verified; starter body',sizes['Coupe'][1],'triangles, distance body',sizes['CoupeFar'][1])
