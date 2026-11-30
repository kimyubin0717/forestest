import bpy, math, json
from pathlib import Path
from mathutils import Vector

folder = Path('C:/Users/pkt10/Documents/Codex3D/Models/RoundPlayer')
folder.mkdir(parents=True, exist_ok=True)
target = folder / 'RoundPlayer.blend'
if target.exists():
    raise RuntimeError('Preserve existing saved character: '+str(target))
if bpy.data.collections.get('RoundPlayer_Character'):
    raise RuntimeError('Character already exists; inspect before rebuilding.')

# Preserve the current session before adding the new, independent character scenes.
snapshot = folder / 'PreviousWork_Snapshot.blend'
if not snapshot.exists(): bpy.ops.wm.save_as_mainfile(filepath=str(snapshot), copy=True)
for scene in bpy.data.scenes:
    if hasattr(scene, 'codex_unity_auto_export'): scene.codex_unity_auto_export = False
import codex_unity_bridge as bridge
bridge._dirty = False

def material(name, color, roughness=.64):
    mat = bpy.data.materials.new('RP_'+name)
    mat.diffuse_color=(*color,1)
    mat.use_nodes=True
    shader=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value=(*color,1)
    shader.inputs['Roughness'].default_value=roughness
    return mat
orange=material('Tangerine',(.95,.225,.055))
gold=material('ButterYellow',(.95,.68,.22))
purple=material('PlumArms',(.19,.12,.35))
hands=material('LilacSphereHands',(.40,.30,.66))
white=material('EyeWhite',(.97,.96,.86),.32)
black=material('Ink',(.022,.025,.045),.35)
teal=material('TealBoots',(.08,.28,.27))
floor=material('StudioFloor',(.16,.24,.26))

def new_scene(name):
    scene=bpy.data.scenes.new(name)
    if hasattr(scene,'codex_unity_auto_export'):scene.codex_unity_auto_export=False
    scene.render.engine='BLENDER_EEVEE'
    scene.render.resolution_x=1400;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.world=bpy.data.worlds.new(name+'_World');scene.world.use_nodes=True
    bg=next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND')
    bg.inputs['Color'].default_value=(.19,.25,.32,1);bg.inputs['Strength'].default_value=.45
    scene.unit_settings.system='METRIC'
    bpy.context.window.scene=scene
    return scene
def collection(scene,name):
    c=bpy.data.collections.new(name);scene.collection.children.link(c);return c
def empty(name,c,parent=None):
    obj=bpy.data.objects.new(name,None);c.objects.link(obj)
    if parent:obj.parent=parent
    return obj
def mesh_object(name,verts,faces,mat,c,parent=None):
    mesh=bpy.data.meshes.new(name+'_Mesh');mesh.from_pydata(verts,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);c.objects.link(obj);obj.data.materials.append(mat)
    for poly in mesh.polygons:poly.use_smooth=True
    if parent:obj.parent=parent
    return obj
def sphere(name,center,radii,mat,c,parent=None):
    verts=[];faces=[];segments=32;rings=20
    # Data API avoids context-sensitive join/transform operators in the live session.
    verts.append((0,0,radii[2]))
    for j in range(1,rings):
        a=math.pi*j/rings
        for i in range(segments):
            b=math.tau*i/segments
            verts.append((radii[0]*math.sin(a)*math.cos(b),radii[1]*math.sin(a)*math.sin(b),radii[2]*math.cos(a)))
    bottom=len(verts);verts.append((0,0,-radii[2]))
    for i in range(segments):faces.append((0,1+i,1+(i+1)%segments))
    for j in range(rings-2):
        for i in range(segments):
            a=1+j*segments+i;b=1+j*segments+(i+1)%segments
            faces.append((a,a+segments,b+segments,b))
    for i in range(segments):faces.append((bottom,bottom-segments+(i+1)%segments,bottom-segments+i))
    obj=mesh_object(name,verts,faces,mat,c,parent);obj.location=center
    import bmesh
    bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(obj.data);bm.free()
    return obj
def tube(name,a,b,radius,mat,c,parent=None):
    a,b=Vector(a),Vector(b);verts=[];faces=[];n=20
    for z in [-.5,.5]:
        for i in range(n):verts.append((radius*math.cos(math.tau*i/n),radius*math.sin(math.tau*i/n),z*(b-a).length))
    for i in range(n):faces.append((i,(i+1)%n,(i+1)%n+n,i+n))
    faces.extend([tuple(reversed(range(n))),tuple(range(n,2*n))])
    obj=mesh_object(name,verts,faces,mat,c,parent);obj.location=(a+b)/2
    obj.rotation_mode='QUATERNION';obj.rotation_quaternion=(b-a).to_track_quat('Z','Y')
    return obj
def smile(c,parent):
    curve=bpy.data.curves.new('SmileCurve','CURVE');curve.dimensions='3D';curve.bevel_depth=.008;curve.bevel_resolution=3
    spline=curve.splines.new('POLY');spline.points.add(16)
    for i,p in enumerate(spline.points):
        x=-.07+.14*i/16;z=1.495+.022*(x/.07)**2
        p.co=(x,-.272,z,1)
    obj=bpy.data.objects.new('SmallSmile',curve);c.objects.link(obj);obj.parent=parent;curve.materials.append(black)
def camera(name,position,look_at,c,scene,lens=50):
    data=bpy.data.cameras.new(name);obj=bpy.data.objects.new(name,data);c.objects.link(obj)
    obj.location=position;obj.rotation_euler=(Vector(look_at)-obj.location).to_track_quat('-Z','Y').to_euler();data.lens=lens
    data.clip_start=.03;scene.camera=obj;return obj
def area(name,pos,power,size,c,look_at=(0,0,1)):
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size
    obj=bpy.data.objects.new(name,data);c.objects.link(obj);obj.location=pos
    obj.rotation_euler=(Vector(look_at)-obj.location).to_track_quat('-Z','Y').to_euler()
def studio(scene,c):
    ground=mesh_object('StudioGround',[(-200,-200,-.02),(200,-200,-.02),(200,200,-.02),(-200,200,-.02)],[(0,1,2,3)],floor,c)
    for p in ground.data.polygons:p.use_smooth=False
    area('KeySoftbox',(-3,-4,6),650,4,c)
    area('FillSoftbox',(4,-2,3.5),420,4,c)
    area('RimSoftbox',(0,3,5),700,3,c)

scene=new_scene('01_RoundPlayer_FullBody')
character=collection(scene,'RoundPlayer_Character');stage=collection(scene,'RoundPlayer_Studio')
root=empty('RoundPlayer',character);root['description']='Simple cute first-person player with fingerless spherical hands. Front is Blender -Y.'
root['height_m']=1.94
sphere('Body',(0,0,.96),(.34,.255,.40),gold,character,root)
sphere('Chest',(0,-.105,1.23),(.18,.16,.17),purple,character,root)
sphere('Head',(0,-.015,1.63),(.29,.27,.29),orange,character,root)
for side,label in [(-1,'Left'),(1,'Right')]:
    sphere(label+'_EyeWhite',(side*.112,-.256,1.675),(.083,.036,.103),white,character,root)
    sphere(label+'_Pupil',(side*.112,-.289,1.675),(.038,.017,.060),black,character,root)
    sphere(label+'_EyeSpark',(side*.112-.01,-.305,1.699),(.012,.007,.018),white,character,root)
    shoulder=(side*.19,.005,1.24);elbow=(side*.40,.04,1.10);wrist=(side*.49,-.115,.91)
    tube(label+'_UpperArm',shoulder,elbow,.043,purple,character,root)
    sphere(label+'_Elbow',elbow,(.044,.044,.044),purple,character,root)
    tube(label+'_Forearm',elbow,wrist,.041,purple,character,root)
    sphere(label+'_SphereHand',wrist,(.095,.095,.095),hands,character,root)
    hip=(side*.14,.015,.64);ankle=(side*.18,-.015,.15)
    tube(label+'_Leg',hip,ankle,.046,purple,character,root)
    sphere(label+'_Boot',(side*.18,-.065,.095),(.095,.15,.095),teal,character,root)
sphere('RoundNose',(0,-.297,1.59),(.057,.055,.045),orange,character,root)
smile(character,root)
eye=empty('FirstPerson_EyePoint',character,root);eye.location=(0,-.24,1.68)
studio(scene,stage)
cam=camera('CharacterPreviewCamera',(3.1,-6,2.75),(0,0,1.01),stage,scene,62)
scene.render.filepath=str(folder/'RoundPlayer_FullBody.png')
scene['model_collection']='RoundPlayer_Character'
scene['reference']='User-provided Big Walk promotional image; rounded-shape inspiration.'

fp=new_scene('02_RoundPlayer_FirstPerson')
fp.render.resolution_x=1280;fp.render.resolution_y=720
view=collection(fp,'RoundPlayer_FirstPersonArms');fpstage=collection(fp,'FirstPerson_Studio')
fp_root=empty('FirstPerson_ArmsRoot',view)
fp_root['description']='Camera-space preview: spherical hands, no fingers, no tool, independent arm pieces for later integration.'
for side,label in [(-1,'Left'),(1,'Right')]:
    shoulder=(side*.34,.10,1.12);wrist=(side*.17,-.62,1.36)
    tube('FP_'+label+'_Arm',shoulder,wrist,.038,purple,view,fp_root)
    sphere('FP_'+label+'_SphereHand',wrist,(.085,.085,.085),hands,view,fp_root)
studio(fp,fpstage)
fp_cam=camera('FirstPersonPreviewCamera',(0,0,1.60),(0,-1,1.60),fpstage,fp)
fp_cam.data.sensor_fit='VERTICAL';fp_cam.data.sensor_height=24;fp_cam.data.lens=24/(2*math.tan(math.radians(70)/2))
fp.render.filepath=str(folder/'RoundPlayer_FirstPerson.png')

# Verify sphere geometry, separated hands, finite coordinates, and disabled Unity export.
for s in [scene,fp]:
    assert not s.codex_unity_auto_export
    for obj in s.objects:
        if obj.type=='MESH':assert all(math.isfinite(x) for v in obj.data.vertices for x in v.co)
for name in ['Left_SphereHand','Right_SphereHand','FP_Left_SphereHand','FP_Right_SphereHand']:
    obj=bpy.data.objects[name];dimensions=[max(v.co[i] for v in obj.data.vertices)-min(v.co[i] for v in obj.data.vertices) for i in range(3)]
    assert max(dimensions)-min(dimensions)<.0001,name+' must be spherical'
assert not any(c.name=='CodexExport' for c in [character,view])

bpy.context.window.scene=scene
for obj in bpy.context.selected_objects:obj.select_set(False)
root.select_set(True);bpy.context.view_layer.objects.active=root
for screen in bpy.data.screens:
    for area_ in screen.areas:
        if area_.type=='VIEW_3D':area_.spaces.active.region_3d.view_perspective='CAMERA'
bpy.ops.wm.save_as_mainfile(filepath=str(target),copy=True)
report={'file':str(target),'fullbody_scene':scene.name,'firstperson_scene':fp.name,'fullbody_meshes':sum(o.type=='MESH' for o in character.objects),'firstperson_meshes':sum(o.type=='MESH' for o in view.objects),'unity_export':False,'rigged':False}
(folder/'model-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
