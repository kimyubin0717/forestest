import bpy, math, json
from pathlib import Path
from mathutils import Vector
import codex_unity_bridge as bridge

def point(v): return Vector((v[0], -v[2], v[1]))
def material(name, color):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    node = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    node.inputs['Base Color'].default_value = (*color, 1)
    node.inputs['Roughness'].default_value = .8
    mat.diffuse_color = (*color, 1)
    return mat
cotton = material('FPG_WarmCotton', (.83,.76,.57))
cuff = material('FPG_Cuff', (.53,.48,.33))
cloth = material('FPG_BlueCloth', (.13,.17,.31))
collections = []
def start(name):
    global collection
    collection = bridge.ensure_collection(name)
    if collection.objects: raise RuntimeError('Preserve existing model: '+name)
    collections.append(collection)
def finish(obj, name, mat):
    obj.name = name
    for c in list(obj.users_collection): c.objects.unlink(obj)
    collection.objects.link(obj)
    obj.data.materials.append(mat)
    for face in obj.data.polygons: face.use_smooth = True
    return obj
def ball(name, center, size, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1, location=point(center))
    obj=bpy.context.object
    obj.scale=(size[0],size[2],size[1])
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(obj,name,mat)
def rod(name,a,b,radius,mat):
    a,b=point(a),point(b)
    bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=radius,depth=(b-a).length,location=(a+b)/2)
    obj=bpy.context.object
    obj.rotation_mode='QUATERNION';obj.rotation_quaternion=(b-a).to_track_quat('Z','Y')
    return finish(obj,name,mat)
for side,label in [(1,'Right'),(-1,'Left')]:
    start('FPG_'+label+'Mitten')
    ball(label+' rounded palm',(side*.071,-.004,-.009),(.047,.056,.063),cotton)
    # One closed padded finger mass wraps half of the shaft; the other hand owns the opposite half.
    vertices=[];faces=[];around=24;cross=12
    for i in range(around+1):
        angle=math.radians(-76+152*i/around)
        for j in range(cross):
            t=math.tau*j/cross
            r=.039+.019*math.cos(t)
            vertices.append(point((side*math.cos(angle)*r,math.sin(angle)*r,math.sin(t)*.045)))
    for i in range(around):
        for j in range(cross):
            a=i*cross+j;b=i*cross+(j+1)%cross;c=(i+1)*cross+(j+1)%cross;d=(i+1)*cross+j
            faces.append((a,b,c,d) if side>0 else (d,c,b,a))
    faces.extend([tuple(reversed(range(cross))),tuple(around*cross+j for j in range(cross))])
    mesh=bpy.data.meshes.new(label+' closed mitten');mesh.from_pydata(vertices,[],faces);mesh.update()
    obj=bpy.data.objects.new(label+' curled mitten fingers',mesh);collection.objects.link(obj)
    finish(obj,obj.name,cotton)
    ball(label+' thumb',(side*.043,.041,.051),(.028,.028,.042),cotton)
    rod(label+' closed wrist',(side*.093,-.017,-.025),(side*.141,-.017,-.025),.038,cotton)
    rod(label+' cuff',(side*.124,-.017,-.025),(side*.148,-.017,-.025),.041,cuff)
start('FPG_SimpleSleeve')
rod('Soft tubular sleeve',(0,-.83,0),(0,.83,0),.48,cloth)
ball('Rounded elbow',(0,-.81,0),(.48,.19,.48),cloth)
ball('Rounded wrist',(0,.81,0),(.48,.19,.48),cloth)
root=Path('C:/Users/pkt10/Documents/Codex3D/ForwardGrip20261102')
report={}
cursor=bpy.context.scene.cursor.location.copy();bpy.context.scene.cursor.location=(0,0,0)
for c in collections:
    objects=list(c.objects); vertices=[]; faces=[]; indices=[]; mats=[]
    bpy.context.view_layer.update()
    for part in objects:
        offset=len(vertices)
        vertices.extend(part.matrix_world @ v.co for v in part.data.vertices)
        for face in part.data.polygons:
            faces.append(tuple(offset+i for i in face.vertices))
            mat=part.data.materials[face.material_index]
            if mat not in mats: mats.append(mat)
            indices.append(mats.index(mat))
    mesh=bpy.data.meshes.new(c.name);mesh.from_pydata(vertices,[],faces);mesh.update()
    for mat in mats:mesh.materials.append(mat)
    for face,index in zip(mesh.polygons,indices):face.material_index=index;face.use_smooth=True
    obj=bpy.data.objects.new(c.name+'_Mesh',mesh);c.objects.link(obj)
    for part in objects:bpy.data.objects.remove(part,do_unlink=True)
    # Recalculate outward normals after mirroring the left glove's authored coordinates.
    import bmesh
    bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(obj.data);bm.free()
    assert len(obj.data.polygons)>100 and all(math.isfinite(x) for v in obj.data.vertices for x in v.co)
    bpy.data.libraries.write(str(root/(c.name+'.blend')),{c},fake_user=True)
    report[c.name]={'vertices':len(obj.data.vertices),'faces':len(obj.data.polygons)}
bpy.context.scene.cursor.location=cursor
paths=bridge.export_all()
(root/'model-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps({'models':report,'exports':paths}))
