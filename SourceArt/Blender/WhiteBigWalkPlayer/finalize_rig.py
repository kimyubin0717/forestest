import bpy,json,hashlib
from pathlib import Path
folder=Path('C:/Users/pkt10/Documents/Codex3D/Models/WhiteBigWalkPlayer')
source=(folder/'rig_player.py').read_text()
exec(source[source.index('def signature'):source.index("before={'body'")])
body_source=bpy.data.collections['WhiteBigWalk_Character'];fp_source=bpy.data.collections['WhiteBigWalk_FirstPersonArms']
current={'body':signature(body_source),'firstperson':signature(fp_source)}
keys=tuple(o.name for c in [body_source,fp_source] for o in c.objects if o.type in {'MESH','CURVE'})
with bpy.data.libraries.load(str(folder/'WhiteBigWalkPlayer.blend'),link=False) as (data,loaded):loaded.objects=list(keys)
for key,approved in zip(keys,loaded.objects):
    actual=bpy.data.objects[key]
    assert tuple(actual.location)==tuple(approved.location) and tuple(actual.scale)==tuple(approved.scale),key
    if actual.type=='MESH':
        assert len(actual.data.vertices)==len(approved.data.vertices)
        assert all((a.co-b.co).length<1e-8 for a,b in zip(actual.data.vertices,approved.data.vertices)),key
    else:
        assert all((a.co-b.co).length<1e-8 for sa,sb in zip(actual.data.splines,approved.data.splines) for a,b in zip(sa.bezier_points,sb.bezier_points)),key
    for a,b in zip(actual.data.materials,approved.data.materials):assert tuple(a.diffuse_color)==tuple(b.diffuse_color),key
    bpy.data.objects.remove(approved,do_unlink=True)
(folder/'MODEL_LOCK_HASHES.json').write_text(json.dumps(current,indent=2),encoding='utf-8')
body=bpy.data.objects['WBW_BodyRig'];fp=bpy.data.objects['WBW_FirstPersonRig']
for rig in [body,fp]:
    for obj in rig.children:
        assert all(abs(sum(g.weight for g in v.groups)-1)<.0001 for v in obj.data.vertices),'Missing weights: '+obj.name
scene=bpy.data.scenes['05_WhiteBigWalk_Rigged'];bpy.context.window.scene=scene;scene.frame_set(1)
for obj in bpy.context.selected_objects:obj.select_set(False)
body.select_set(True);bpy.context.view_layer.objects.active=body
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'WhiteBigWalkPlayer_Rigged.blend'),copy=True)
report={'source_geometry_unchanged':True,'source_file_sha256':hashlib.sha256((folder/'WhiteBigWalkPlayer.blend').read_bytes()).hexdigest(),'body_bones':len(body.data.bones),'firstperson_bones':len(fp.data.bones),'body_clips':[t.name for t in body.animation_data.nla_tracks],'firstperson_clips':[t.name for t in fp.animation_data.nla_tracks],'exports':['WhiteBigWalkBody.fbx','WhiteBigWalkFirstPerson.fbx']}
(folder/'rig-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
