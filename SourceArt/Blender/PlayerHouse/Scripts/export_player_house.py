import bpy,sys,math
from pathlib import Path
sys.path.insert(0,'C:/Users/pkt10/Documents/Codex3D')
import codex_unity_bridge as bridge
source=Path('C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse/Source/PlayerHouse.blend')
assert bpy.app.background
for obj in list(bpy.data.objects):bpy.data.objects.remove(obj,do_unlink=True)
with bpy.data.libraries.load(str(source),link=False) as (available,loaded):loaded.collections=['PlayerHouse']
house=loaded.collections[0];bpy.context.scene.collection.children.link(house)
if not hasattr(bpy.types.Scene,'codex_unity_auto_export'):
    bpy.types.Scene.codex_unity_auto_export=bpy.props.BoolProperty(default=False)
bpy.context.scene.codex_unity_auto_export=False
bpy.context.scene.frame_set(1);bpy.context.view_layer.update()
assert abs(bpy.data.objects['EntryDoor_Hinge'].rotation_euler.z)<.001
export=bridge.ensure_collection('PH_PlayerHouse')
for obj in house.all_objects:export.objects.link(obj)
paths=bridge.export_all();assert len(paths)==1
print('Exported only player house in closed-door rest pose. Interactive hinge will be controlled by Unity.')
