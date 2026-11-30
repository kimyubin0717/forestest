import bpy, sys
from pathlib import Path
sys.path.insert(0,'C:/Users/pkt10/Documents/Codex3D')
import codex_unity_bridge as bridge
root=Path('C:/Users/pkt10/Documents/Codex3D/Models/Crops')
if not hasattr(bpy.types.Scene,'codex_unity_auto_export'):
    bpy.types.Scene.codex_unity_auto_export=bpy.props.BoolProperty(default=False)
bpy.ops.wm.open_mainfile(filepath=str(root/'Source/Crops_7Types.blend'))
bpy.context.window.scene=bpy.data.scenes['00_Crops_Overview'];bpy.context.scene.codex_unity_auto_export=False
assert bpy.data.collections.get('CodexExport') is None
for key in ['Wheat','Corn','Potato','Carrot','Cabbage','Tomato','Strawberry']:
    export=bridge.ensure_collection('FC_'+key)
    for obj in bpy.data.collections['Crop_'+key].objects:export.objects.link(obj)
paths=bridge.export_all();assert len(paths)==7
print('EXPORTED SEVEN CROP PLANTS ONLY:',paths)
