import bpy
from pathlib import Path
from mathutils import Vector

root=Path('C:/Users/pkt10/Documents/Codex3D/Models/Crops')
master=root/'Source/Crops_7Types.blend'
bpy.ops.wm.open_mainfile(filepath=str(master),load_ui=False)
scene=bpy.data.scenes['00_Crops_Overview'];bpy.context.window.scene=scene
names=[('Wheat','밀'),('Corn','옥수수'),('Potato','감자'),('Carrot','당근'),('Cabbage','양배추'),('Tomato','토마토'),('Strawberry','딸기')]
label_mat=bpy.data.materials.new('Crops_Label');label_mat.diffuse_color=(.045,.033,.02,1)
for i,(kind,korean) in enumerate(names):
    x=(i-1.5)*1.55 if i<4 else (i-5)*1.55;y=1.0 if i<4 else -1.1
    scene.objects[korean].location=(x,y,0)
    label=scene.objects['Label_'+kind];label.location=(x-.22,y-.58,-.185);label.data.materials.append(label_mat)
floor=bpy.data.materials['Crops_StudioFloor'];next(n for n in floor.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.32,.29,.23,1)
camera=scene.camera;camera.data.ortho_scale=6.9;camera.location=(0,-7,8.5);camera.rotation_euler=(Vector((0,0,.35))-camera.location).to_track_quat('-Z','Y').to_euler()
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.shading.color_type='MATERIAL';area.spaces.active.region_3d.view_rotation=camera.rotation_euler.to_quaternion();area.spaces.active.region_3d.view_location=(0,0,.35);area.spaces.active.region_3d.view_distance=8.5
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(master))
bpy.ops.render.render(write_still=True)
for kind,korean in names:
    path=root/kind/(kind+'.blend');bpy.ops.wm.open_mainfile(filepath=str(path),load_ui=False)
    assert len(bpy.context.scene.objects)==2 and all(o.type=='MESH' and len(o.data.vertices)>0 for o in bpy.context.scene.objects)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                area.spaces.active.shading.color_type='MATERIAL';area.spaces.active.region_3d.view_location=(0,0,.45);area.spaces.active.region_3d.view_distance=2.1
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
print('Verified and saved seven separate crop files and the overview.')
