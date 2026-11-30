import bpy, math, json
from pathlib import Path
from mathutils import Vector

# Reuse the existing mesh/studio helpers, keeping the earlier character untouched.
source=Path('C:/Users/pkt10/Documents/Codex3D/create_round_player.py').read_text(encoding='utf-8')
exec(source[source.index('def material('):source.index("scene=new_scene('01_")])
folder=Path('C:/Users/pkt10/Documents/Codex3D/Models/WhiteBigWalkPlayer')
folder.mkdir(parents=True,exist_ok=True)
target=folder/'WhiteBigWalkPlayer.blend'
if target.exists() or bpy.data.collections.get('WhiteBigWalk_Character'):
    raise RuntimeError('Preserve existing white character; inspect before revising.')
for existing in bpy.data.scenes:
    if hasattr(existing,'codex_unity_auto_export'):existing.codex_unity_auto_export=False
import codex_unity_bridge as bridge
bridge._dirty=False
white=material('WhiteBigWalk',(.91,.91,.88),.82)
eye_white=material('WhiteBigWalkEyes',(.99,.99,.97),.7)
ink=material('WhiteBigWalkPupils',(.008,.009,.012),.72)
floor=material('WhiteBigWalkBackdrop',(.09,.15,.18),.9)

def curved_limb(name,points,radius,c,parent):
    data=bpy.data.curves.new(name+'_Curve','CURVE');data.dimensions='3D';data.resolution_u=24
    data.bevel_depth=radius;data.bevel_resolution=5;data.use_fill_caps=True
    spline=data.splines.new('BEZIER');spline.bezier_points.add(len(points)-1)
    for knot,position in zip(spline.bezier_points,points):
        knot.co=position;knot.handle_left_type='AUTO';knot.handle_right_type='AUTO'
    obj=bpy.data.objects.new(name,data);c.objects.link(obj);obj.parent=parent;data.materials.append(white)
    return obj

scene=new_scene('03_WhiteBigWalk_FullBody')
scene.render.resolution_x=1200;scene.render.resolution_y=1200
model=collection(scene,'WhiteBigWalk_Character');stage=collection(scene,'WhiteBigWalk_Studio')
root=empty('WhiteBigWalk_Player',model)
root['reference']='Central raised-arm character from user Big Walk reference image.'
root['body_color']='White; black pupils only'
root['front']='Blender -Y'
sphere('WBW_LargeRoundBody',(0,0,.75),(.42,.35,.44),white,model,root)
sphere('WBW_SmallChest',(0,-.015,1.24),(.205,.185,.21),white,model,root)
sphere('WBW_RoundHead',(0,-.035,1.73),(.325,.31,.325),white,model,root)
# Side-mounted oval eyes and a short projecting bill keep the reference's bird-like face.
for side,label in [(-1,'Left'),(1,'Right')]:
    normal=Vector((side*.82,-.572,0));center=Vector((side*.255,-.204,1.755))
    eye=sphere('WBW_'+label+'_Eye',center,(.108,.028,.144),eye_white,model,root)
    eye.rotation_euler.z=side*math.radians(55)
    pupil=sphere('WBW_'+label+'_Pupil',center+normal*.027,(.058,.016,.096),ink,model,root)
    pupil.rotation_euler.z=side*math.radians(55)
    shoulder=(side*.145,.02,1.31)
    wrist=(side*.445,-.015,2.17 if side<0 else 2.055)
    curved_limb('WBW_'+label+'_LongArm',[shoulder,(side*.35,.015,1.48),(side*.49,.005,1.79),wrist],.034,model,root)
    sphere('WBW_'+label+'_SphereHand',wrist,(.103,.103,.103),white,model,root)
    curved_limb('WBW_'+label+'_StickLeg',[(side*.16,.015,.40),(side*.18,.015,.23),(side*.18,-.025,.075)],.031,model,root)
    sphere('WBW_'+label+'_SimpleFoot',(side*.18,-.055,.045),(.047,.085,.045),white,model,root)
tube('WBW_ShortBill',(0,-.285,1.705),(0,-.445,1.705),.078,white,model,root)
sphere('WBW_RoundedBillTip',(0,-.445,1.705),(.078,.052,.078),white,model,root)
eye=empty('WBW_FirstPersonEyePoint',model,root);eye.location=(0,-.25,1.76)
studio(scene,stage)
camera('WhiteBigWalk_FullBodyCamera',(3.6,-6.8,2.75),(0,0,1.17),stage,scene,66)
scene.render.filepath=str(folder/'WhiteBigWalk_FullBody.png')

fp=new_scene('04_WhiteBigWalk_FirstPerson')
fp.render.resolution_x=1280;fp.render.resolution_y=720
view=collection(fp,'WhiteBigWalk_FirstPersonArms');fpstage=collection(fp,'WhiteBigWalk_FirstPersonStudio')
fp_root=empty('WhiteBigWalk_FP_Arms',view)
for side,label in [(-1,'Left'),(1,'Right')]:
    wrist=(side*.17,-.62,1.52)
    curved_limb('WBW_FP_'+label+'_Arm',[(side*.34,.10,1.28),(side*.27,-.24,1.33),wrist],.03,view,fp_root)
    sphere('WBW_FP_'+label+'_SphereHand',wrist,(.085,.085,.085),white,view,fp_root)
studio(fp,fpstage)
cam=camera('WhiteBigWalk_FirstPersonCamera',(0,0,1.76),(0,-1,1.76),fpstage,fp)
cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=24;cam.data.lens=24/(2*math.tan(math.radians(70)/2))
fp.render.filepath=str(folder/'WhiteBigWalk_FirstPerson.png')

for name in ['WBW_Left_SphereHand','WBW_Right_SphereHand','WBW_FP_Left_SphereHand','WBW_FP_Right_SphereHand']:
    obj=bpy.data.objects[name]
    bounds=[max(v.co[i] for v in obj.data.vertices)-min(v.co[i] for v in obj.data.vertices) for i in range(3)]
    assert max(bounds)-min(bounds)<.0001
assert all(not s.codex_unity_auto_export for s in bpy.data.scenes)
assert len([o for o in model.objects if 'Pupil' in o.name])==2
assert not any('Smile' in o.name or 'Boot' in o.name for o in model.objects)
bpy.context.window.scene=scene
for obj in bpy.context.selected_objects:obj.select_set(False)
root.select_set(True);bpy.context.view_layer.objects.active=root
bpy.ops.wm.save_as_mainfile(filepath=str(target),copy=True)
for s in [scene,fp]:
    bpy.ops.render.render(write_still=True,scene=s.name)
bpy.context.window.scene=scene
report={'file':str(target),'reference_character':'central raised-arm Big Walk character','color':'white with black pupils','scenes':[scene.name,fp.name],'unity_export':False,'rigged':False}
(folder/'model-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
