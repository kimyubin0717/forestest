import bpy, math, json, hashlib
from pathlib import Path
from mathutils import Vector

folder=Path('C:/Users/pkt10/Documents/Codex3D/Models/WhiteBigWalkPlayer')
output=Path('C:/work/forest/Assets/Generated/Blender')
source_body=bpy.data.collections['WhiteBigWalk_Character']
source_fp=bpy.data.collections['WhiteBigWalk_FirstPersonArms']
if bpy.data.objects.get('WBW_BodyRig'): raise RuntimeError('Rig already exists; inspect before modifying.')
for scene in bpy.data.scenes:
    if hasattr(scene,'codex_unity_auto_export'):scene.codex_unity_auto_export=False
import codex_unity_bridge as bridge
bridge._dirty=False

def signature(collection):
    result={}
    for obj in collection.objects:
        if obj.type not in {'MESH','CURVE'}:continue
        shape=[[float(x) for x in v.co] for v in obj.data.vertices] if obj.type=='MESH' else [[list(p.co) for p in s.bezier_points] for s in obj.data.splines]
        info={'type':obj.type,'location':list(obj.location),'rotation':list(obj.rotation_euler),'scale':list(obj.scale),'shape':shape,'materials':[m.name for m in obj.data.materials]}
        result[obj.name]=hashlib.sha256(json.dumps(info,sort_keys=True).encode()).hexdigest()
    return result
before={'body':signature(source_body),'firstperson':signature(source_fp)}
baseline=folder/'MODEL_LOCK_HASHES.json'
if baseline.exists():assert json.loads(baseline.read_text())==before,'Approved source geometry changed'
else:baseline.write_text(json.dumps(before,indent=2),encoding='utf-8')

scene=bpy.data.scenes.new('05_WhiteBigWalk_Rigged')
bpy.context.window.scene=scene
scene.render.fps=24
coll=bpy.data.collections.new('WhiteBigWalk_Rigged');scene.collection.children.link(coll)
scene.unit_settings.system='METRIC';scene.codex_unity_auto_export=False

def make_rig(name,spec):
    data=bpy.data.armatures.new(name+'_Skeleton');rig=bpy.data.objects.new(name,data);coll.objects.link(rig)
    for obj in bpy.context.selected_objects:obj.select_set(False)
    rig.select_set(True);bpy.context.view_layer.objects.active=rig
    bpy.ops.object.mode_set(mode='EDIT')
    for name,head,tail,parent in spec:
        bone=data.edit_bones.new(name);bone.head=head;bone.tail=tail
        if parent:bone.parent=data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT');rig.show_in_front=True
    for bone in rig.pose.bones:bone.rotation_mode='XYZ'
    return rig

body_spec=[('Root',(0,0,0),(0,0,.25),None),('Pelvis',(0,0,.75),(0,0,1.2),'Root'),('Chest',(0,-.015,1.24),(0,-.015,1.48),'Pelvis'),('Head',(0,-.035,1.73),(0,-.035,2.02),'Chest')]
for side,label in [(-1,'L'),(1,'R')]:
    wrist=(side*.445,-.015,2.17 if side<0 else 2.055)
    body_spec.extend([(label+'_UpperArm',(side*.145,.02,1.31),(side*.49,.005,1.79),'Chest'),(label+'_Forearm',(side*.49,.005,1.79),wrist,label+'_UpperArm'),(label+'_Hand',wrist,tuple(Vector(wrist)+Vector((0,0,.12))),label+'_Forearm'),(label+'_UpperLeg',(side*.16,.015,.4),(side*.18,.015,.23),'Pelvis'),(label+'_LowerLeg',(side*.18,.015,.23),(side*.18,-.025,.075),label+'_UpperLeg'),(label+'_Foot',(side*.18,-.025,.075),(side*.18,-.12,.075),label+'_LowerLeg')])
body=make_rig('WBW_BodyRig',body_spec)
eye=Vector((0,0,1.76))
fp_spec=[('Root',(0,0,0),(0,0,.1),None)]
for side,label in [(-1,'L'),(1,'R')]:
    shoulder=Vector((side*.34,.10,1.28))-eye;elbow=Vector((side*.27,-.24,1.33))-eye;wrist=Vector((side*.17,-.62,1.52))-eye
    fp_spec.extend([(label+'_UpperArm',shoulder,elbow,'Root'),(label+'_Forearm',elbow,wrist,label+'_UpperArm'),(label+'_Hand',wrist,wrist+Vector((0,-.1,0)),label+'_Forearm')])
fp=make_rig('WBW_FirstPersonRig',fp_spec)

def copy_skin(source,rig,offset):
    for original in source.objects:
        if original.type not in {'MESH','CURVE'}:continue
        depsgraph=bpy.context.evaluated_depsgraph_get()
        # Evaluate in the source scene so curve tessellation and original shape are retained.
        owner=next(s for s in bpy.data.scenes if original.name in s.objects)
        bpy.context.window.scene=owner;depsgraph=bpy.context.evaluated_depsgraph_get()
        mesh=bpy.data.meshes.new_from_object(original.evaluated_get(depsgraph),preserve_all_data_layers=True,depsgraph=depsgraph)
        for vertex in mesh.vertices:vertex.co=original.matrix_world@vertex.co-offset
        bpy.context.window.scene=scene
        obj=bpy.data.objects.new('Rigged_'+original.name,mesh);coll.objects.link(obj);obj.parent=rig
        label='L' if 'Left' in original.name else 'R'
        if 'Arm' in original.name and 'SphereHand' not in original.name:
            names=[label+'_UpperArm',label+'_Forearm']
        elif 'StickLeg' in original.name:names=[label+'_UpperLeg',label+'_LowerLeg']
        elif 'SphereHand' in original.name:names=[label+'_Hand']
        elif 'Foot' in original.name:names=[label+'_Foot']
        elif 'LargeRoundBody' in original.name:names=['Pelvis']
        elif 'SmallChest' in original.name:names=['Chest']
        else:names=['Head']
        groups=[obj.vertex_groups.new(name=name) for name in names]
        if len(groups)==1:
            groups[0].add(list(range(len(mesh.vertices))),1,'REPLACE')
        else:
            joint=rig.data.bones[names[1]].head_local
            direction=(rig.data.bones[names[1]].tail_local-rig.data.bones[names[0]].head_local).normalized()
            for vertex in mesh.vertices:
                weight=max(0,min(1,.5+(vertex.co-joint).dot(direction)/.12))
                if weight<1:groups[0].add([vertex.index],1-weight,'REPLACE')
                if weight>0:groups[1].add([vertex.index],weight,'REPLACE')
        modifier=obj.modifiers.new('WhitePlayerSkin','ARMATURE');modifier.object=rig
        obj['approved_source']=original.name
        assert len(mesh.vertices)>0

copy_skin(source_body,body,Vector((0,0,0)))
copy_skin(source_fp,fp,eye)

def animate(rig,name,frames,kind):
    rig.animation_data_create();action=bpy.data.actions.new(name);action.use_fake_user=True;rig.animation_data.action=action
    for frame in range(1,frames+1):
        phase=(frame-1)/(frames-1);a=phase*math.tau
        for bone in rig.pose.bones:bone.location=(0,0,0);bone.rotation_euler=(0,0,0)
        root=rig.pose.bones['Root']
        if rig==body:
            pelvis=rig.pose.bones['Pelvis'];chest=rig.pose.bones['Chest']
            if kind=='Idle':
                chest.rotation_euler.y=math.sin(a)*.014
                rig.pose.bones['Head'].rotation_euler.z=math.sin(a)*.018
            elif kind in {'Walk','Run'}:
                force=.32 if kind=='Walk' else .52
                pelvis.location.y=(1-math.cos(2*a))*(.009 if kind=='Walk' else .017)
                for side,label in [(-1,'L'),(1,'R')]:
                    rig.pose.bones[label+'_UpperLeg'].rotation_euler.x=side*math.sin(a)*force
                    rig.pose.bones[label+'_LowerLeg'].rotation_euler.x=max(0,-side*math.sin(a))*.24
                    rig.pose.bones[label+'_UpperArm'].rotation_euler.x=-side*math.sin(a)*force*.42
                chest.rotation_euler.z=math.sin(a)*.045
            elif kind=='Jump':
                up=math.sin(math.pi*phase)
                pelvis.location.y=up*.05
                for label in ['L','R']:
                    rig.pose.bones[label+'_UpperLeg'].rotation_euler.x=-up*.22
                    rig.pose.bones[label+'_LowerLeg'].rotation_euler.x=up*.35
                    rig.pose.bones[label+'_Forearm'].rotation_euler.x=up*.12
            elif kind=='Wave':
                rig.pose.bones['L_Forearm'].rotation_euler.x=math.sin(a*2)*.22
                rig.pose.bones['L_UpperArm'].rotation_euler.z=math.sin(a)*.08
        else:
            amount={'Idle':.006,'Walk':.025,'Run':.045,'Hold':0}.get(kind,0)
            for side,label in [(-1,'L'),(1,'R')]:
                rig.pose.bones[label+'_UpperArm'].rotation_euler.x=math.sin(a)*amount*side
                rig.pose.bones[label+'_Forearm'].rotation_euler.z=math.sin(a)*amount*.4
            root.location.z=(1-math.cos(2*a))*amount*.15
        for bone in rig.pose.bones:
            bone.keyframe_insert(data_path='rotation_euler',frame=frame,group=bone.name)
            bone.keyframe_insert(data_path='location',frame=frame,group=bone.name)
    action.use_frame_range=True;action.frame_start=1;action.frame_end=frames
    return action

body_actions=[animate(body,'WBW_'+kind,n,kind) for kind,n in [('Idle',49),('Walk',33),('Run',25),('Jump',25),('Wave',49)]]
fp_actions=[animate(fp,'WBW_FP_'+kind,n,kind) for kind,n in [('Idle',49),('Walk',33),('Run',25),('Hold',25)]]

for rig,actions,name in [(body,body_actions,'WhiteBigWalkBody'),(fp,fp_actions,'WhiteBigWalkFirstPerson')]:
    rig.animation_data.action=None
    for bone in rig.pose.bones:bone.location=(0,0,0);bone.rotation_euler=(0,0,0)
    for action in actions:
        track=rig.animation_data.nla_tracks.new();track.name=action.name
        strip=track.strips.new(action.name,1,action)
        if hasattr(strip,'action_slot'):strip.action_slot=action.slots[0]
    objects=[rig]+list(rig.children)
    for obj in bpy.context.selected_objects:obj.select_set(False)
    for obj in objects:obj.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(output/(name+'.fbx')),use_selection=True,object_types={'MESH','ARMATURE'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',use_mesh_modifiers=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=True,bake_anim_force_startend_keying=True,bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='AUTO')
    for track in rig.animation_data.nla_tracks:track.mute=True
    rig.animation_data.action=actions[0]
    rig.animation_data.action_slot=actions[0].slots[0]

scene.frame_set(1)
assert {'body':signature(source_body),'firstperson':signature(source_fp)}==before,'Source model must remain unchanged'
for rig in [body,fp]:
    for obj in rig.children:
        assert all(abs(sum(g.weight for g in v.groups)-1)<.0001 for v in obj.data.vertices),'Unweighted vertex: '+obj.name
        assert all(math.isfinite(x) for v in obj.data.vertices for x in v.co)
body.select_set(True);fp.select_set(False);bpy.context.view_layer.objects.active=body
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'WhiteBigWalkPlayer_Rigged.blend'),copy=True)
report={'source_geometry_unchanged':True,'body_bones':len(body.data.bones),'firstperson_bones':len(fp.data.bones),'body_clips':[a.name for a in body_actions],'firstperson_clips':[a.name for a in fp_actions],'exports':['WhiteBigWalkBody.fbx','WhiteBigWalkFirstPerson.fbx']}
(folder/'rig-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
