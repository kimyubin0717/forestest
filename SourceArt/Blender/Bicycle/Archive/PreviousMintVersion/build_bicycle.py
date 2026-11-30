import bpy, bmesh, math, json, shutil
from pathlib import Path
from mathutils import Vector, Matrix
import codex_unity_bridge as bridge

OUT = Path('C:/Users/pkt10/Documents/Codex3D/Models/Bicycle')
MODEL = 'ForestTownBicycle'
assert not (OUT/'Source/TownBicycle.blend').exists(), 'Preserve the existing bicycle source'
assert bpy.data.collections.get(MODEL) is None, 'Bicycle already exists; edit that part instead of rebuilding'
assert not Path('C:/work/forest/Assets/Generated/Blender/'+MODEL+'.fbx').exists()
old_scene = bpy.context.scene
scene = bpy.data.scenes.new('Bicycle · Mint Town Commuter')
bpy.context.window.scene = scene
scene.codex_unity_auto_export = False
scene.unit_settings.scale_length = 1

def enum(owner, prop, value):
    allowed = [x.identifier for x in owner.bl_rna.properties[prop].enum_items]
    assert value in allowed, (prop, value, allowed)
    setattr(owner, prop, value)

enum(scene.unit_settings, 'system', 'METRIC')
COL = bridge.ensure_collection(MODEL)
assert [name for name, _ in bridge.jobs()] == [MODEL], 'Export only the new bicycle'
assert 'BEVEL' in [x.identifier for x in bpy.types.Modifier.bl_rna.properties['type'].enum_items]
assert 'POLY' in [x.identifier for x in bpy.types.Spline.bl_rna.properties['type'].enum_items]
assert 'AREA' in [x.identifier for x in bpy.types.Light.bl_rna.properties['type'].enum_items]

def material(name, color, roughness=.4, metallic=0):
    m = bpy.data.materials.new('BIC_'+name)
    m.use_nodes = True
    m.diffuse_color = (*color, 1)
    bs = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value = (*color, 1)
    bs.inputs['Roughness'].default_value = roughness
    bs.inputs['Metallic'].default_value = metallic
    return m

paint = material('MintEnamel', (.075,.42,.32), .27, .28)
cream = material('WarmIvory', (.87,.79,.59), .34, .18)
rubber = material('CharcoalRubber', (.018,.023,.023), .82)
leather = material('SaddleLeather', (.34,.135,.050), .52)
stitch = material('LeatherPiping', (.68,.39,.16), .65)
wicker = material('HoneyWicker', (.54,.32,.13), .68)
chrome = material('BrushedAluminium', (.53,.61,.64), .25, .85)
steel = material('DarkMechanism', (.065,.085,.085), .40, .72)
lamp = material('WarmLampGlass', (.96,.82,.49), .22, .1)
bs = next(n for n in lamp.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
bs.inputs['Emission Color'].default_value = (.8,.56,.23,1)
bs.inputs['Emission Strength'].default_value = .35
red = material('RearReflector', (.55,.025,.012), .22, .15)

def link(obj, parent, mat=None):
    bpy.context.view_layer.update()
    for collection in list(obj.users_collection): collection.objects.unlink(obj)
    COL.objects.link(obj)
    matrix = obj.matrix_world.copy()
    obj.parent = parent
    obj.matrix_world = matrix
    if mat is not None: obj.data.materials.append(mat)
    return obj

def empty(name, position, parent=None):
    obj = bpy.data.objects.new(name, None)
    COL.objects.link(obj)
    obj.location = position
    enum(obj, 'empty_display_type', 'PLAIN_AXES')
    obj.empty_display_size = .07
    if parent:
        bpy.context.view_layer.update()
        matrix = obj.matrix_world.copy(); obj.parent = parent; obj.matrix_world = matrix
    return obj

root = empty('Bicycle_Root', (0,0,0))
frame = empty('Frame', (0,0,0), root)
rear = empty('Wheel_Rear', (0,-.62,.34), root)
steering = empty('Steering', (0,.29,1.04), root)
steering.rotation_euler = Vector((0,-.06,.14)).to_track_quat('Z','Y').to_euler()
front = empty('Wheel_Front', (0,.62,.34), steering)
crank = empty('Crank', (0,-.14,.33), root)
saddle = empty('Saddle', (0,-.33,1.05), root)
basket = empty('Front_Basket', (0,.62,1.04), steering)
rack = empty('Rear_Rack', (0,-.69,.76), root)
pedals = []

def cylinder(name, a, b, radius, mat, parent, sides=14):
    a,b = Vector(a),Vector(b)
    assert (b-a).length > 1e-5
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=(b-a).length, location=(a+b)*.5)
    obj=bpy.context.object; obj.name=name; obj.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
    for p in obj.data.polygons: p.use_smooth=True
    return link(obj,parent,mat)

def tube(name, points, radius, mat, parent, closed=False, roundness=1):
    data=bpy.data.curves.new(name,'CURVE');enum(data,'dimensions','3D');enum(data,'fill_mode','FULL')
    data.resolution_u=1;data.bevel_depth=radius;data.bevel_resolution=roundness;data.use_fill_caps=True
    spline=data.splines.new('POLY');spline.points.add(len(points)-1)
    for p,co in zip(spline.points,points):p.co=(*co,1)
    spline.use_cyclic_u=closed
    obj=bpy.data.objects.new(name,data);COL.objects.link(obj);obj.data.materials.append(mat)
    matrix=obj.matrix_world.copy();obj.parent=parent;obj.matrix_world=matrix
    return obj

def bezier(name, points, radius, mat, parent, steps=24):
    a,b,c,d=map(Vector,points)
    return tube(name,[(1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d for t in [i/steps for i in range(steps+1)]],radius,mat,parent)

def torus(name, center, major, minor, mat, parent, segments=64, section=10):
    bpy.ops.mesh.primitive_torus_add(major_segments=segments,minor_segments=section,major_radius=major,minor_radius=minor,location=center)
    obj=bpy.context.object;obj.name=name;obj.rotation_euler.y=math.pi/2
    for p in obj.data.polygons:p.use_smooth=True
    return link(obj,parent,mat)

def box(name, center, size, mat, parent, bevel=.008):
    bpy.ops.mesh.primitive_cube_add(size=1,location=center)
    obj=bpy.context.object;obj.name=name;obj.scale=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=obj.modifiers.new('Soft manufactured edges','BEVEL');mod.width=min(bevel,min(size)*.32);mod.segments=3
    return link(obj,parent,mat)

def profile(name, outline, x, depth, mat, parent, bevel=.008):
    n=len(outline);verts=[(x+s*depth/2,y,z) for s in [-1,1] for y,z in outline]
    faces=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);COL.objects.link(obj);obj.data.materials.append(mat)
    if bevel:mod=obj.modifiers.new('Rounded casing edge','BEVEL');mod.width=bevel;mod.segments=3
    matrix=obj.matrix_world.copy();obj.parent=parent;obj.matrix_world=matrix
    return obj

def wheel(part, y):
    torus('Rounded tyre',(0,y,.34),.304,.036,rubber,part)
    for x in [-.027,.027]:torus('Cream whitewall',(x,y,.34),.303,.009,cream,part,section=6)
    torus('Aluminium rim',(0,y,.34),.272,.012,chrome,part,section=8)
    cylinder('Wheel hub',(-.052,y,.34),(.052,y,.34),.025,chrome,part,20)
    for i in range(24):
        angle=i*math.tau/24;side=1 if i%2 else -1;start=angle+side*.48
        cylinder('Crossed spoke',(side*.027,y+.022*math.cos(start),.34+.022*math.sin(start)),(0,y+.270*math.cos(angle),.34+.270*math.sin(angle)),.00165,chrome,part,6)
    for x in [-.061,.061]:cylinder('Axle cap',(x-.004,y,.34),(x+.004,y,.34),.013,steel,part,12)
    angle=1.12;cylinder('Tyre valve',(0,y+.255*math.cos(angle),.34+.255*math.sin(angle)),(0,y+.276*math.cos(angle),.34+.276*math.sin(angle)),.003,steel,part,8)

wheel(rear,-.62);wheel(front,.62)

BB=(0,-.14,.33);SEAT=(0,-.31,.88);HEAD_LOW=(0,.35,.90);HEAD_HIGH=(0,.29,1.04)
cylinder('Seat tube',BB,SEAT,.027,paint,frame,18)
bezier('Swept lower frame',[HEAD_LOW,(0,.30,.56),(0,.05,.34),BB],.031,paint,frame)
bezier('Low step-through tube',[(0,-.285,.79),(0,-.16,.61),(0,.18,.66),(0,.325,.96)],.024,paint,frame)
cylinder('Head tube',HEAD_LOW,HEAD_HIGH,.037,paint,frame,20)
for side in [-1,1]:
    cylinder('Chain stay',(side*.045,-.14,.33),(side*.060,-.62,.34),.014,paint,frame)
    cylinder('Seat stay',(side*.020,-.29,.83),(side*.060,-.62,.34),.012,paint,frame)
    bezier('Curved front fork',[(side*.05,.35,.89),(side*.055,.42,.64),(side*.060,.51,.37),(side*.063,.62,.34)],.015,paint,steering)
    cylinder('Fork axle bolt',(side*.063,.62,.34),(side*.078,.62,.34),.018,chrome,steering,12)
cylinder('Bottom bracket',(-.083,-.14,.33),(.083,-.14,.33),.036,chrome,frame,20)
cylinder('Seat post',(0,-.31,.86),(0,-.363,1.045),.014,chrome,saddle,16)
cylinder('Seat clamp',(0,-.304,.858),(0,-.312,.884),.031,cream,frame,18)
cylinder('Stem',HEAD_HIGH,(0,.21,1.235),.015,chrome,steering,18)
cylinder('Headset collar',(0,.287,1.035),(0,.279,1.058),.040,chrome,steering,20)
tube('Swept silver handlebar',[(-.30,.12,1.22),(-.21,.21,1.24),(-.13,.28,1.245),(0,.26,1.245),(.13,.28,1.245),(.21,.21,1.24),(.30,.12,1.22)],.012,chrome,steering,roundness=2)
for side in [-1,1]:
    cylinder('Leather handgrip',(side*.225,.192,1.236),(side*.325,.09,1.215),.020,leather,steering,18)
    cylinder('Grip end cap',(side*.319,.096,1.216),(side*.332,.083,1.213),.0205,chrome,steering,16)
    tube('Brake lever',[(side*.21,.22,1.22),(side*.25,.205,1.205),(side*.31,.16,1.20)],.006,chrome,steering)
bezier('Front brake cable',[(.20,.22,1.22),(.12,.38,1.15),(-.045,.43,.86),(-.048,.48,.60)],.0032,rubber,steering)
bezier('Rear brake cable',[(-.20,.22,1.22),(-.11,.32,1.02),(-.045,-.20,.83),(-.045,-.50,.61)],.0031,rubber,frame)
for y,part in [(.45,steering),(-.49,frame)]:
    for side in [-1,1]:cylinder('Rim brake arm',(side*.046,y,.58),(side*.069,y,.64),.006,steel,part,10)

def fender(name, y, part, start, end):
    n,w=44,6;verts=[]
    for layer in [0,1]:
        for i in range(n+1):
            angle=start+(end-start)*i/n
            for j in range(w+1):
                x=-.044+.088*j/w;r=.350+.014*(1-(x/.044)**2)+layer*.005
                verts.append((x,y+r*math.cos(angle),.34+r*math.sin(angle)))
    faces=[];offset=(n+1)*(w+1)
    for i in range(n):
        for j in range(w):
            a=i*(w+1)+j;b=a+1;c=a+w+2;d=a+w+1
            faces.extend([(a,d,c,b),(a+offset,b+offset,c+offset,d+offset)])
    for j in range(w):faces.extend([(j,j+1,j+1+offset,j+offset),(n*(w+1)+j,n*(w+1)+j+offset,n*(w+1)+j+1+offset,n*(w+1)+j+1)])
    for i in range(n):
        for j in [0,w]:
            a=i*(w+1)+j;b=(i+1)*(w+1)+j;faces.append((a,a+offset,b+offset,b))
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update();obj=bpy.data.objects.new(name,mesh);COL.objects.link(obj);obj.data.materials.append(cream)
    matrix=obj.matrix_world.copy();obj.parent=part;obj.matrix_world=matrix
    for p in mesh.polygons:p.use_smooth=True
    return obj

fender('Rear ivory mudguard',-.62,frame,math.radians(-12),math.radians(199))
fender('Front ivory mudguard',.62,steering,math.radians(6),math.radians(176))
for side in [-1,1]:
    cylinder('Rear fender stay',(side*.065,-.62,.34),(side*.044,-.91,.54),.0035,chrome,frame,8)
    cylinder('Front fender stay',(side*.065,.62,.34),(side*.044,.94,.49),.0035,chrome,steering,8)

# The chain and crank remain on the bicycle's right side.
torus('Chainring',(.091,-.14,.33),.091,.008,steel,crank,48,8)
torus('Rear sprocket',(.082,-.62,.34),.044,.007,steel,rear,32,8)
chain=[]
for i in range(13):
    a=math.pi/2+math.pi*i/12;chain.append((.094,-.62+.046*math.cos(a),.34+.046*math.sin(a)))
for i in range(25):
    a=3*math.pi/2+math.pi*i/24;chain.append((.094,-.14+.095*math.cos(a),.33+.095*math.sin(a)))
tube('Visible drive chain',chain,.005,steel,frame,closed=True,roundness=0)
guard=[(-.655,.389),(-.16,.463)]
guard += [(-.14+.123*math.cos(a),.33+.123*math.sin(a)) for a in [math.pi/2-math.radians(205)*i/22 for i in range(23)]]
guard += [(-.49,.315),(-.655,.337)]
profile('Mint chain guard',guard,.120,.016,paint,frame,.005)
for side in [-1,1]:
    end=(side*.15,-.14+side*.075,.33-side*.137)
    cylinder('Polished crank arm',(side*.15,-.14,.33),end,.011,chrome,crank,12)
    pedal=empty('Pedal_Right' if side>0 else 'Pedal_Left',(side*.22,end[1],end[2]),crank);pedals.append(pedal)
    cylinder('Pedal spindle',end,(side*.27,end[1],end[2]),.007,steel,pedal,12)
    box('Pedal platform',(side*.23,end[1],end[2]),(.115,.090,.026),chrome,pedal,.009)
    for dy in [-.023,.023]:box('Pedal rubber tread',(side*.23,end[1]+dy,end[2]+.016),(.10,.012,.007),rubber,pedal,.002)
cylinder('Crank axle fastener',(.151,-.14,.33),(.161,-.14,.33),.018,chrome,crank,12)

outline=[(-.075,-.45),(.075,-.45),(.105,-.408),(.079,-.315),(.030,-.210),(0,-.19),(-.030,-.210),(-.079,-.315),(-.105,-.408)]
verts=[(x,y,z) for z in [1.025,1.080] for x,y in outline];n=len(outline)
mesh=bpy.data.meshes.new('Saddle');mesh.from_pydata(verts,[],[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]);mesh.update()
obj=bpy.data.objects.new('Shaped leather saddle',mesh);COL.objects.link(obj);obj.data.materials.append(leather);mod=obj.modifiers.new('Soft saddle perimeter','BEVEL');mod.width=.012;mod.segments=4;matrix=obj.matrix_world.copy();obj.parent=saddle;obj.matrix_world=matrix
tube('Saddle edge piping',[(x*.94,y,1.077) for x,y in outline],.0022,stitch,saddle,closed=True)
for side in [-1,1]:cylinder('Saddle rail',(side*.040,-.43,1.014),(side*.030,-.24,1.014),.004,steel,saddle,10)

for side in [-1,1]:
    tube('Rear carrier rail',[(side*.105,-.93,.765),(side*.105,-.47,.765)],.009,cream,rack)
    cylinder('Carrier support',(side*.070,-.62,.34),(side*.105,-.89,.76),.006,chrome,rack,12)
for i in range(6):cylinder('Carrier slat',(-.105,-.91+i*.082,.765),(.105,-.91+i*.082,.765),.006,cream,rack,12)

def basket_loop(width,depth,z):
    points=[];radius=.032
    for cx,cy,start in [(width/2-radius,depth/2-radius,0),(-width/2+radius,depth/2-radius,90),(-width/2+radius,-depth/2+radius,180),(width/2-radius,-depth/2+radius,270)]:
        for j in range(6):
            a=math.radians(start+j*18);points.append((cx+radius*math.cos(a),.62+cy+radius*math.sin(a),z))
    return points

bottom=basket_loop(.275,.205,1.038);top=basket_loop(.365,.282,1.263)
for i in range(10):
    t=i/9;tube('Horizontal wicker weave',basket_loop(.275+.090*t,.205+.077*t,1.038+.225*t),.0033,wicker,basket,closed=True,roundness=0)
for a,b in zip(bottom,top):tube('Upright wicker weave',[a,b],.0030,wicker,basket,roundness=0)
tube('Rolled wicker rim',top,.0075,wicker,basket,closed=True)
box('Basket bottom',(0,.62,1.035),(.263,.19,.008),wicker,basket,.003)
for side in [-1,1]:cylinder('Basket mounting stay',(side*.055,.45,.68),(side*.115,.58,1.04),.005,chrome,steering,12)

cylinder('Headlamp chrome body',(0,.800,1.105),(0,.849,1.105),.036,chrome,steering,28)
cylinder('Headlamp lens',(0,.848,1.105),(0,.855,1.105),.029,lamp,steering,28)
cylinder('Lamp bracket',(0,.775,1.08),(0,.74,1.035),.007,chrome,steering,12)
cylinder('Rear reflector mount',(0,-.939,.727),(0,-.966,.727),.025,chrome,rack,20)
cylinder('Red rear reflector',(0,-.967,.727),(0,-.972,.727),.020,red,rack,20)
bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=10,radius=.023,location=(.125,.235,1.27))
obj=bpy.context.object;obj.name='Handlebar bell';obj.scale.z=.65;link(obj,steering,chrome)
cylinder('Bell thumb lever',(.141,.223,1.26),(.159,.205,1.25),.003,steel,steering,8)
cylinder('Kickstand',(-.055,-.31,.35),(-.185,-.45,.019),.008,steel,frame,12)
box('Kickstand foot',(-.185,-.45,.014),(.045,.035,.016),rubber,frame,.004)

# Bake only this bicycle's modifiers, then keep one editable mesh per functional part.
bpy.context.view_layer.update();depsgraph=bpy.context.evaluated_depsgraph_get()
for obj in list(COL.all_objects):
    if obj.type not in {'MESH','CURVE'}:continue
    name=obj.name;matrix=obj.matrix_world.copy();parent=obj.parent
    mesh=bpy.data.meshes.new_from_object(obj.evaluated_get(depsgraph),preserve_all_data_layers=True,depsgraph=depsgraph)
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
    new=bpy.data.objects.new(name+'_baked',mesh);COL.objects.link(new);new.parent=parent;new.matrix_world=matrix;bpy.data.objects.remove(obj,do_unlink=True);new.name=name
parts=[frame,rear,front,steering,crank,saddle,basket,rack]+pedals
for part in parts:
    objects=[o for o in COL.all_objects if o.parent==part and o.type=='MESH']
    if not objects:continue
    for obj in scene.objects:obj.select_set(False)
    for obj in objects:obj.select_set(True)
    bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();obj=bpy.context.object;obj.name=part.name+'_Mesh'
    matrix=part.matrix_world.copy();obj.data.transform(matrix.inverted()@obj.matrix_world);obj.matrix_world=matrix
    obj.data.update()

meshes=[o for o in COL.all_objects if o.type=='MESH']
bpy.context.view_layer.update()
points=[o.matrix_world@v.co for o in meshes for v in o.data.vertices]
dimensions=[max(v[i] for v in points)-min(v[i] for v in points) for i in range(3)]
triangles=sum(len(o.data.polygons) for o in meshes)
assert len(meshes)==10, len(meshes)
assert .55<dimensions[0]<.85 and 1.8<dimensions[1]<2.1 and 1.1<dimensions[2]<1.4, dimensions
assert 5000<triangles<65000, triangles
assert min(p.z for p in points)>-.004
for obj in meshes:
    assert len(obj.data.vertices)>0 and all(math.isfinite(c) for v in obj.data.vertices for c in v.co)
    assert all(len(p.vertices)==3 and p.area>1e-12 for p in obj.data.polygons),obj.name
    assert all(m is not None for m in obj.data.materials),obj.name
assert abs(rear.location.z-.34)<1e-6

preview=bpy.data.collections.new('Bicycle Preview Studio');scene.collection.children.link(preview)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003))
floor=bpy.context.object;floor.name='Preview floor — not exported'
for collection in list(floor.users_collection):collection.objects.unlink(floor)
preview.objects.link(floor);floor.data.materials.append(material('StudioFloor',(.67,.71,.66),.85))
for name,position,power,size in [('Key',(3,4,5),650,4),('Fill',(-3,1,3),380,3),('Rim',(1,-4,4),700,3)]:
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK' if 'DISK' in [x.identifier for x in data.bl_rna.properties['shape'].enum_items] else data.shape;data.size=size
    obj=bpy.data.objects.new(name,data);preview.objects.link(obj);obj.location=position;obj.rotation_euler=(Vector((0,0,.6))-obj.location).to_track_quat('-Z','Y').to_euler()
world=bpy.data.worlds.new('Bicycle soft studio');world.use_nodes=True;bg=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND');bg.inputs['Color'].default_value=(.46,.55,.52,1);bg.inputs['Strength'].default_value=.4;scene.world=world
data=bpy.data.cameras.new('Bicycle hero camera');camera=bpy.data.objects.new('Bicycle hero camera',data);preview.objects.link(camera);camera.location=(3.6,2.8,2.25);camera.rotation_euler=(Vector((0,-.015,.65))-camera.location).to_track_quat('-Z','Y').to_euler();enum(data,'type','ORTHO');data.ortho_scale=2.18;scene.camera=camera
scene.render.resolution_x=1600;scene.render.resolution_y=1200;scene.render.resolution_percentage=100
enum(scene.render.image_settings,'file_format','PNG');scene.render.filepath=str(OUT/'Previews/TownBicycle.png')
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_rotation=camera.rotation_euler.to_quaternion();area.spaces.active.region_3d.view_distance=3.2;area.spaces.active.region_3d.view_location=(0,0,.63)
        area.spaces.active.shading.color_type='MATERIAL' if 'MATERIAL' in [i.identifier for i in area.spaces.active.shading.bl_rna.properties['color_type'].enum_items] else area.spaces.active.shading.color_type
for obj in scene.objects:obj.select_set(False)
root.select_set(True);bpy.context.view_layer.objects.active=root
paths=bridge.export_all();assert len(paths)==1 and Path(paths[0]).name==MODEL+'.fbx'
shutil.copy2(paths[0],OUT/'Exports'/Path(paths[0]).name)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Source/TownBicycle.blend'))
report={'success':True,'model':MODEL,'mesh_parts':len(meshes),'triangles':triangles,'dimensions_m':dimensions,'materials':len({m.name for o in meshes for m in o.data.materials}),'wheel_axis':'local X','front_direction_blender':'+Y','source':str(OUT/'Source/TownBicycle.blend'),'export':str(OUT/'Exports'/Path(paths[0]).name),'unity_export':paths[0],'model_only':True}
(OUT/'Checks/model-check.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
