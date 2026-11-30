assert len(MODELS)==50 and sorted(m['id'] for m in MODELS)==list(range(1,51))
assert len({m['name'] for m in MODELS})==50
for item in MODELS:
    collection=bpy.data.collections[item['name']]
    assert 1<=len(collection.objects)<=2
    for obj in collection.objects:
        assert obj.type=='MESH' and len(obj.data.uv_layers)>0
        assert obj.data.polygons and all(math.isfinite(v) for vertex in obj.data.vertices for v in vertex.co)
        assert all(face.area>1e-12 for face in obj.data.polygons),item['name']+' has degenerate faces'
        assert all(m is not None for m in obj.data.materials)
    assert abs(min((o.matrix_world@v.co).z for o in collection.objects for v in o.data.vertices))<.0001
palette=[{'name':m.name,'baseColor':list(m.diffuse_color),'metal':float(m['metal']),'rough':float(m['rough']),'emission':float(m['emission'])} for m in M.values()]
manifest={'pack':'Forest Essentials 50','version':1,'units':'metres','models':MODELS,'materials':palette,'triangles':sum(m['triangles'] for m in MODELS)}
(ROOT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
exported=bridge.export_all()
assert all((Path('C:/work/forest/Assets/Generated/Blender')/(m['name']+'.fbx')).exists() for m in MODELS)

# A separate gallery scene references the finished source collections; the user's scene is retained.
gallery=bpy.data.scenes.new('Forest Essentials 50 Gallery')
gallery.codex_unity_auto_export=False
world=bpy.data.worlds.new('Forest pack studio');world.use_nodes=True
background=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND')
background.inputs[0].default_value=(.20,.26,.30,1)
background.inputs[1].default_value=.65;gallery.world=world
stage_mat=bpy.data.materials.new('ForestPack Stage');stage_mat.diffuse_color=(.11,.15,.16,1)
stage_mat.use_nodes=True
stage_shader=next(n for n in stage_mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
stage_shader.inputs['Base Color'].default_value=stage_mat.diffuse_color
stage_shader.inputs['Roughness'].default_value=.9
label_mat=bpy.data.materials.new('ForestPack labels');label_mat.diffuse_color=(.86,.90,.80,1)
label_mat.use_nodes=True
label_shader=next(n for n in label_mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
label_shader.inputs['Base Color'].default_value=label_mat.diffuse_color
label_shader.inputs['Emission Color'].default_value=label_mat.diffuse_color;label_shader.inputs['Emission Strength'].default_value=.3

camdata=bpy.data.cameras.new('Pack overview');camera=bpy.data.objects.new('Pack overview',camdata);gallery.collection.objects.link(camera)
camera.location=P((28,36,-38));target=P((0,.45,0));camera.rotation_mode='QUATERNION';camera.rotation_quaternion=(target-camera.location).to_track_quat('-Z','Y')
camdata.type='ORTHO';camdata.ortho_scale=37;camdata.lens=46;gallery.camera=camera
for item in MODELS:
    i=item['id']-1;x=(i%8-3.5)*4.5;z=(i//8-3)*4.1
    instance=bpy.data.objects.new(item['name']+'_Preview',None);instance.instance_type='COLLECTION';instance.instance_collection=bpy.data.collections[item['name']]
    instance.location=P((x,.09,z));gallery.collection.objects.link(instance)
    tilemesh=bpy.data.meshes.new('Gallery tile');tilemesh.from_pydata([P((x+dx,.02,z+dz)) for dx,dz in [(-2.17,-1.95),(2.17,-1.95),(2.17,1.95),(-2.17,1.95)]],[],[(0,1,2,3)]);tilemesh.update()
    tile=bpy.data.objects.new('Display tile %02d'%item['id'],tilemesh);gallery.collection.objects.link(tile);tilemesh.materials.append(stage_mat)
    font=bpy.data.curves.new('Label %02d'%item['id'],'FONT');font.body='%02d  %s'%(item['id'],item['name'].split('_',2)[2]);font.align_x='CENTER';font.size=.19;font.extrude=0
    label=bpy.data.objects.new('Label %02d'%item['id'],font);gallery.collection.objects.link(label);label.location=P((x,.14,z-1.72));label.rotation_mode='QUATERNION';label.rotation_quaternion=camera.rotation_quaternion.copy();font.materials.append(label_mat)

for name,location,energy,size in [('Studio key',(2,24,-8),5500,18),('Studio fill',(-18,14,10),4200,16),('Studio rim',(15,12,10),3500,14)]:
    data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.shape='DISK';data.size=size
    obj=bpy.data.objects.new(name,data);gallery.collection.objects.link(obj);obj.location=P(location);obj.rotation_mode='QUATERNION';obj.rotation_quaternion=(P((0,0,0))-obj.location).to_track_quat('-Z','Y')
gallery.render.engine='BLENDER_EEVEE';gallery.render.resolution_x=1800;gallery.render.resolution_y=1400;gallery.render.resolution_percentage=100
gallery.render.image_settings.file_format='PNG';gallery.render.filepath=str(ROOT/'blender-overview.png')
gallery.view_settings.view_transform=bpy.context.scene.view_settings.view_transform
bpy.data.libraries.write(str(ROOT/'ForestEssentials50_Gallery.blend'),{gallery},fake_user=True)
bpy.ops.render.render(write_still=True,scene=gallery.name)

# Restore original selection and source auto-export setting, then show the new review gallery.
bpy.context.scene.codex_unity_auto_export=OLD_AUTO
bpy.ops.object.select_all(action='DESELECT')
for obj in OLD_SELECTED:
    if obj.name in bpy.data.objects:obj.select_set(True)
if OLD_ACTIVE and OLD_ACTIVE.name in bpy.data.objects:bpy.context.view_layer.objects.active=OLD_ACTIVE
bpy.context.window.scene=gallery
print(json.dumps({'models':len(MODELS),'triangles':manifest['triangles'],'palette':len(palette),'exportedFiles':len(exported),'gallery':str(ROOT/'ForestEssentials50_Gallery.blend')},indent=2))
