import bpy, json
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parent
MODELS=json.loads((ROOT/'manifest.json').read_text(encoding='utf8'))['models']
P=lambda value:Vector((value[0],-value[2],value[1]))
for item in MODELS:
    with bpy.data.libraries.load(str(ROOT/(item['name']+'.blend')),link=False) as (available,loaded):
        assert item['name'] in available.collections,item['name']
        loaded.collections=[item['name']]
script=(ROOT/'finalize_pack.py').read_text(encoding='utf8')
script=script[script.index('# A separate gallery scene'):script.index('# Restore original selection')]
script=script.replace('gallery.codex_unity_auto_export=False','')
script=script.replace('camdata.ortho_scale=37','camdata.ortho_scale=49')
script=script.replace("bpy.data.libraries.write(str(ROOT/'ForestEssentials50_Gallery.blend'),{gallery},fake_user=True)","bpy.context.window.scene=gallery\nbpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'ForestEssentials50_Gallery.blend'))")
exec(compile(script,'gallery','exec'))
print('PACK_GALLERY_COMPLETE',len(MODELS))
