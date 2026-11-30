import bpy, json, sys
from pathlib import Path
sys.path.insert(0,'C:/Users/pkt10/Documents/Codex3D')
import codex_unity_bridge as bridge

root=Path('C:/Users/pkt10/Documents/Codex3D/Models/VillageDecor')
if not hasattr(bpy.types.Scene,'codex_unity_auto_export'):
    bpy.types.Scene.codex_unity_auto_export=bpy.props.BoolProperty(default=False)
bpy.ops.wm.open_mainfile(filepath=str(root/'Source/VillageDecor.blend'))
bpy.context.window.scene=bpy.data.scenes['00_VillageDecor_Overview']
bpy.context.scene.codex_unity_auto_export=False
keys=['SmallFlowerbed','StreetLamp','Mailbox','SmallGarden','WoodFenceStraight','WoodFenceCorner']
assert bpy.data.collections.get('CodexExport') is None
for key in keys:
    export=bridge.ensure_collection('VD_'+key)
    for obj in bpy.data.collections[key].objects:export.objects.link(obj)
paths=bridge.export_all()
assert len(paths)==6
materials=[]
for mat in bpy.data.materials:
    if not mat.name.startswith('Decor_'):continue
    p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    materials.append({'name':mat.name,'color':list(p.inputs['Base Color'].default_value),'emission':list(p.inputs['Emission Color'].default_value),'strength':p.inputs['Emission Strength'].default_value})
(root/'UnityMaterials.json').write_text(json.dumps(materials,indent=2),encoding='utf-8')
print('EXPORTED VILLAGE DECOR ONLY:',paths)
