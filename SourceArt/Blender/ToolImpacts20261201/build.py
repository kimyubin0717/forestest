import bpy,bmesh,sys,json,random
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,r'C:/Users/pkt10/Documents/Codex3D')
import codex_unity_bridge as bridge
assert bpy.context.mode=='OBJECT'
assert bpy.data.scenes.get('Forest Tool Impact Sources') is None
scene=bpy.data.scenes.new('Forest Tool Impact Sources')
scene.codex_unity_auto_export=False
bpy.context.window.scene=scene
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
names=[]
def finish(name,collection,bm,color):
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    mesh=bpy.data.meshes.new('MESH_'+name);bm.to_mesh(mesh);bm.free()
    mesh.update();uv=mesh.uv_layers.new(name='UVMap')
    for i,poly in enumerate(mesh.polygons):
        x,y=i%6,i//6
        for loop,xy in zip(poly.loop_indices,((.08,.08),(.92,.08),(.5,.92))):uv.data[loop].uv=((x+xy[0])/6,(y+xy[1])/4)
    ob=bpy.data.objects.new('SM_'+name,mesh);collection.objects.link(ob)
    mat=bpy.data.materials.new('M_'+name);mat.diffuse_color=(*color,1)
    if mat.node_tree is None:mat.use_nodes=True
    shader=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value=(*color,1);shader.inputs['Roughness'].default_value=.85
    mesh.materials.append(mat)
    ob['purpose']='Centered particle source; pivot at particle center, no collision'
    names.append(ob.name);return ob

wood=bridge.ensure_collection('ImpactWoodShard')
bm=bmesh.new()
points=[(-.50,-.12,-.045),(.46,-.075,-.03),(.34,.10,-.03),(-.44,.14,-.045),(-.50,-.12,.045),(.50,-.06,.015),(.30,.085,.035),(-.44,.14,.045)]
v=[bm.verts.new(p) for p in points]
for f in [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:bm.faces.new([v[i] for i in f])
finish('ImpactWoodShard',wood,bm,(.62,.35,.15))
stone=bridge.ensure_collection('ImpactStoneChip')
bm=bmesh.new();bmesh.ops.create_icosphere(bm,subdivisions=1,radius=.5)
rng=random.Random(1201)
for v in bm.verts:
    v.co*=rng.uniform(.84,1.12);v.co.y*=.82;v.co.z*=.72
finish('ImpactStoneChip',stone,bm,(.44,.48,.51))
bpy.context.view_layer.update()
out=Path(r'C:/Users/pkt10/Documents/Codex3D/Models/ToolImpacts20261201');out.mkdir(parents=True,exist_ok=True)
bpy.data.libraries.write(str(out/'ToolImpacts.blend'),{scene},fake_user=True)
(out/'build.py').write_text(Path(r'C:/Users/pkt10/impact_meshes_20261201.py').read_text(encoding='utf-8'),encoding='utf-8')
print(json.dumps({'scene':scene.name,'objects':[{'name':n,'vertices':len(bpy.data.objects[n].data.vertices),'tris':len(bpy.data.objects[n].data.polygons),'dimensions':list(bpy.data.objects[n].dimensions)} for n in names],'source':str(out/'ToolImpacts.blend'),'auto_export':scene.codex_unity_auto_export}))
