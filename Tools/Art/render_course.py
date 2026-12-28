"""Stage the checked-in Harbor Shift meshes in Blender for close, chase and aerial asset inspection."""
import bpy, math, json, sys
from pathlib import Path
from mathutils import Vector
here=Path(__file__).resolve().parent;sys.path.insert(0,str(here))
from meshkit import ROOT,MODELS,read
from palette import slots,col
bpy.ops.wm.read_factory_settings(use_empty=True); scene=bpy.context.scene
data=json.loads((ROOT/'Assets/Resources/Coastal/Courses/HarborShift.json').read_text())
materials={}; meshes={}
def linear(c):return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
for name,(colour,metal,gloss,emission,grain) in slots.items():
    m=bpy.data.materials.new(name);m.diffuse_color=(*col(colour),1);m.use_nodes=True;b=m.node_tree.nodes['Principled BSDF']
    rgb=tuple(linear(x) for x in col(colour));b.inputs['Base Color'].default_value=(*rgb,1);b.inputs['Metallic'].default_value=metal;b.inputs['Roughness'].default_value=1-gloss
    b.inputs['Emission Color'].default_value=(*rgb,1);b.inputs['Emission Strength'].default_value=emission
    if name=='CarPaint':b.inputs['Coat Weight'].default_value=.67;b.inputs['Coat Roughness'].default_value=.18
    if name=='Asphalt':
        img=bpy.data.images.load(str(ROOT/'Assets/Resources/Asphalt001_Color.jpg'));tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=img
        uv=m.node_tree.nodes.new('ShaderNodeTexCoord');vec=m.node_tree.nodes.new('ShaderNodeVectorMath');vec.operation='SCALE';vec.inputs['Scale'].default_value=.34
        mix=m.node_tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[1].default_value=(.39,.40,.41,1)
        links=m.node_tree.links;links.new(uv.outputs['Object'],vec.inputs[0]);links.new(vec.outputs[0],tex.inputs[0]);links.new(tex.outputs[0],mix.inputs[2]);links.new(mix.outputs[0],b.inputs['Base Color'])
    materials[name]=m
def geom(n):
    if n not in meshes:
        vs,fs,ms=read(MODELS/(n+'.ply'));me=bpy.data.meshes.new(n)
        me.from_pydata(vs[:,[0,2,1]].tolist(),[],fs[:,[0,2,1]].tolist())
        for s in ms:me.materials.append(materials[s])
        me.polygons.foreach_set('material_index',fs[:,3].astype('int32'))
        if n in ('Coupe','Wheel','CoupeFar','WheelFar'):
            for face in me.polygons:face.use_smooth=True
            me.normals_split_custom_set_from_vertices(vs[:,[3,5,4]].tolist())
        me.update();meshes[n]=me
    return meshes[n]
def place(n,x=0,y=0,z=0,yaw=0,scale=1,parent=None):
    ob=bpy.data.objects.new(n,geom(n));scene.collection.objects.link(ob);ob.parent=parent;ob.location=(x,z,y);ob.rotation_euler[2]=-math.radians(yaw);ob.scale=(scale,)*3;return ob
def box(n,x,y,z,w,h,l,mat,yaw=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,z,y));o=bpy.context.object;o.name=n;o.scale=(w,l,h);o.rotation_euler.z=-math.radians(yaw);o.data.materials.append(materials[mat]);return o
def root(n):o=bpy.data.objects.new(n,None);scene.collection.objects.link(o);return o
def vehicle(t,lane=0,body='Coupe'):
    p=point(t);ob=root('Car');ob.location=(p['x']+lane*p['rx'],p['z']+lane*p['rz'],p['y']+.035+p['bank']*lane);ob.rotation_euler.z=-math.atan2(-p['rz'],p['rx'])
    place(body,parent=ob)
    for side in (-1,1):
        for z in (1.486,-1.31):
            wh=place('Wheel',side*.975,.384,z,0 if side==1 else 180,parent=ob)
    return ob
def point(t):return min(data['main'],key=lambda p:abs(p['t']-t))
for nm in ['Road','RoadPaint','Freight','FreightPaint','Launch','Landing','Aprons','ApronPaint']:place('HarborShift'+nm)
box('Port ground',0,-.68,0,1400,.8,1400,'Earth');box('Sea',391,-.2,0,466,.15,1100,'Water');box('Quay coping',157,-.03,15,2,.9,485,'Concrete')
start=point(0);yaw=math.degrees(math.atan2(-start['rz'],start['rx']))
arch=place('TimingGantry',start['x'],start['y'],start['z'],yaw)
for i in range(3):place('StartLamp',(i-1)*.84,5.31,-.43,parent=arch)
for p in data['props']:place(p['model'],p['x'],p['y'],p['z'],p['yaw'],p['scale'])
vessel=place('PassengerFerry',181,0,45,8)
def sign(p):
    a=math.radians(p['yaw']);r=(math.cos(a),-math.sin(a));x,y,z=p['x'],p['y'],p['z']
    for d in (-2.65,2.65):box('Sign post',x+r[0]*d,y+1.7,z+r[1]*d,.14,3.4,.15,'Galvanized',p['yaw'])
    box('Route board',x,y+3.7,z,6.2,1.15,.14,'Marine',p['yaw'])
    cu=bpy.data.curves.new('Sign letters','FONT');cu.body=p['text'];cu.align_x='CENTER';cu.align_y='CENTER';cu.size=.44
    ob=bpy.data.objects.new('Route label',cu);scene.collection.objects.link(ob);ob.location=(x-math.sin(a)*.13,z-math.cos(a)*.13,y+3.7);ob.rotation_euler=(math.pi/2,0,-a);cu.materials.append(materials['Bone'])
for p in data['signs']:sign(p)
world=bpy.data.worlds.new('Coastal morning');scene.world=world;world.use_nodes=True
sky=world.node_tree.nodes.new('ShaderNodeTexSky');sky.sky_type='NISHITA';sky.sun_elevation=math.radians(14);sky.sun_rotation=math.radians(112);sky.air_density=1.1;sky.dust_density=.8;sky.sun_disc=False
bg=world.node_tree.nodes.get('Background');bg.inputs[1].default_value=.33;world.node_tree.links.new(sky.outputs[0],bg.inputs[0])
bpy.ops.object.light_add(type='SUN');sun=bpy.context.object;sun.data.energy=3.1;sun.data.color=(1,.85,.69);sun.data.angle=math.radians(3.3);sun.rotation_euler=(math.radians(64),math.radians(-24),math.radians(-40))
camera=bpy.data.cameras.new('Driving camera');ob=bpy.data.objects.new('Driving camera',camera);scene.collection.objects.link(ob);scene.camera=ob;camera.clip_end=1100
scene.render.engine='CYCLES';scene.cycles.samples=96;scene.cycles.use_denoising=False;scene.render.resolution_x=960;scene.render.resolution_y=540;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='JPEG';scene.render.image_settings.quality=89
scene.view_settings.view_transform='AgX'
car=vehicle(.039)
def shot(name,eye,target,lens):
    ob.location=Vector(eye);ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler();camera.lens=lens
    scene.render.filepath=str(ROOT/'docs/previews'/(name+'.jpg'));bpy.ops.render.render(write_still=True)
p=point(.039);f=Vector((-p['rz'],p['rx'],0));r=Vector((p['rx'],p['rz'],0));c=car.location
gridcars=[vehicle(.05,-2.1), vehicle(.056,2.2),vehicle(.066,-1.25)]
for idx,rr in enumerate(gridcars):
    place(['NightfallTouring','VortexAero','AfterburnTrack'][idx],parent=rr)
    for body in rr.children:
        if body.name.startswith('Coupe'):
            body.data=body.data.copy()
            for mat_id,material in enumerate(body.data.materials):
                if material.name=='CarPaint':body.data.materials[mat_id]=materials[['Marine','Bone','Sage'][idx]]
shot('harbor-grid',c-f*7.6+Vector((0,0,3.05)),c+f*6.5+Vector((0,0,.66)),29)
for rr in gridcars:
    for child in rr.children:child.hide_render=True
shot('starter-coupe',c+f*4.9+r*4.2+Vector((0,0,1.75)),c+Vector((0,0,.60)),43)
shot('freight-yard',(157,11,46),(85,102,4),34)

# Broadside view of the ferry as it passes the working quay.
clock=19.9;angle=.45+clock*.046
vessel.location=(185+13*math.cos(angle),49+57*math.sin(angle),-.28)
heading=Vector((-13*math.sin(angle),57*math.cos(angle),0)).normalized()
vessel.rotation_euler.z=-math.atan2(heading.x,heading.y)
right=Vector((heading.y,-heading.x,0));ship=vessel.location.copy();dolly=1.25
eye=ship+right*(22.75-dolly*.36)-heading*(5.65+dolly*.45)+Vector((0,0,5.2+dolly*.10))
shot('ferry-terminal',eye,ship+Vector((-1.7,1.4,2.48)),37)
