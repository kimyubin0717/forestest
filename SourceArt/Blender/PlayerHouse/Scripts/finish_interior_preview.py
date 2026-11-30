import bpy
from pathlib import Path
from mathutils import Vector
root=Path('C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse')
source=root/'Source/PlayerHouse.blend'
bpy.ops.wm.open_mainfile(filepath=str(source))
inside=bpy.data.scenes['02_Interior_Cutaway'];inside.camera.data.ortho_scale=14.4
inside.camera.rotation_euler=(Vector((0,.1,1.6))-inside.camera.location).to_track_quat('-Z','Y').to_euler()
bpy.context.preferences.filepaths.save_version=0
bpy.context.window.scene=bpy.data.scenes['01_Exterior']
bpy.ops.wm.save_as_mainfile(filepath=str(source))
bpy.context.window.scene=inside;inside.frame_set(40);bpy.ops.render.render(write_still=True)
print('Saved house source and complete interior preview.')
