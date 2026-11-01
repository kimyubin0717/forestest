import bpy, math, random, json, bmesh
from pathlib import Path
from mathutils import Vector, Quaternion
import codex_unity_bridge as bridge

ROOT=Path('C:/Users/pkt10/Documents/Codex3D/Models/ForestEssentials50')
OLD_AUTO=getattr(bpy.context.scene,'codex_unity_auto_export',True)
bpy.context.scene.codex_unity_auto_export=False
OLD_ACTIVE=bpy.context.view_layer.objects.active
OLD_SELECTED=list(bpy.context.selected_objects)
RNG=random.Random(73101)
MODELS=[]; C=None; CURRENT=None; GROUP='Body'
def P(v): return Vector((v[0],-v[2],v[1]))
def mat(name,color,rough=.8,metal=0,emission=0):
    m=bpy.data.materials.new('FEP_'+name);m.diffuse_color=(*color,1);m.use_nodes=True
    p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    if emission:p.inputs['Emission Color'].default_value=(*color,1);p.inputs['Emission Strength'].default_value=emission
    m['metal']=metal;m['rough']=rough;m['emission']=emission
    return m
M={
 'wood':mat('HoneyOak',(.38,.21,.085)), 'light':mat('CutWood',(.64,.40,.18)),
 'dark':mat('OldTimber',(.19,.105,.05)), 'bark':mat('Bark',(.23,.14,.075)),
 'iron':mat('Iron',(.105,.15,.16),.46,.65), 'steel':mat('Steel',(.35,.43,.43),.4,.65),
 'copper':mat('Copper',(.64,.29,.11),.45,.55), 'rope':mat('Rope',(.57,.43,.24)),
 'cloth':mat('Canvas',(.66,.58,.41)), 'cream':mat('Linen',(.84,.79,.64)),
 'teal':mat('BlueCanvas',(.12,.34,.36)), 'leaf':mat('Leaf',(.17,.34,.12)),
 'leaflight':mat('YoungLeaf',(.35,.49,.17)), 'leafdark':mat('Pine',(.10,.24,.13)),
 'stone':mat('Stone',(.32,.36,.35)), 'stonelight':mat('PaleStone',(.49,.51,.45)),
 'red':mat('BerryRed',(.61,.16,.10)), 'orange':mat('HarvestOrange',(.78,.35,.075)),
 'yellow':mat('HarvestGold',(.82,.61,.16)), 'soil':mat('Soil',(.16,.105,.055)),
 'glow':mat('LanternGlow',(1,.53,.14),.5,0,2), 'crystal':mat('JadeCrystal',(.12,.48,.48),.24,.25),
}
def start(number,name,label,category,collision='box'):
    global C,CURRENT,GROUP
    slug='FEP_%02d_%s'%(number,name)
    if bpy.data.collections.get(slug):raise RuntimeError('Already exists: '+slug)
    C=bridge.ensure_collection(slug);GROUP='Body'
    CURRENT={'id':number,'name':slug,'label':label,'category':category,'collision':collision,'parts':[]}
def group(name):
    global GROUP
    GROUP=name
def finish_obj(o,name,material):
    o.name=name;o['part']=GROUP
    for c in list(o.users_collection):c.objects.unlink(o)
    C.objects.link(o);o.data.materials.append(M[material] if isinstance(material,str) else material)
    return o
def rotate(o,angles):
    q=Quaternion()
    for axis,angle in zip([(1,0,0),(0,1,0),(0,0,1)],angles):q=Quaternion(P(axis),math.radians(angle))@q
    o.rotation_mode='QUATERNION';o.rotation_quaternion=q
def box(name,p,s,material='wood',bevel=.012,rot=None):
    bpy.ops.mesh.primitive_cube_add(size=1,location=P(p));o=bpy.context.object;o.scale=(s[0],s[2],s[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    finish_obj(o,name,material)
    if bevel:
        mod=o.modifiers.new('Worn edges','BEVEL');mod.width=min(bevel,min(s)*.22);mod.segments=2
        bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
    if rot:rotate(o,rot)
    return o
def ball(name,p,s,material='leaf',ico=False):
    if ico:bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=P(p))
    else:bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,radius=1,location=P(p))
    o=bpy.context.object;o.scale=(s[0],s[2],s[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish_obj(o,name,material)
    for f in o.data.polygons:f.use_smooth=not ico
    return o
def rod(name,a,b,r1,r2=None,material='wood',n=12):
    a=P(a);b=P(b);d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r1,radius2=r1 if r2 is None else r2,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_mode='QUATERNION';o.rotation_quaternion=d.to_track_quat('Z','Y');finish_obj(o,name,material)
    for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
    return o
def tube(name,points,r=.012,material='rope',n=8):
    for i in range(len(points)-1):rod(name+str(i),points[i],points[i+1],r,r,material,n)
def ring(name,center,radius,tube_radius,material='iron',axis=(0,1,0),segments=20):
    axis=Vector(axis).normalized();u=axis.cross(Vector((0,0,1)) if abs(axis.z)<.9 else Vector((0,1,0))).normalized();v=axis.cross(u)
    points=[Vector(center)+radius*(math.cos(i*math.tau/segments)*u+math.sin(i*math.tau/segments)*v) for i in range(segments+1)]
    tube(name,points,tube_radius,material,6)
def mesh_obj(name,verts,faces,material='wood'):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata([P(v) for v in verts],[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh);C.objects.link(o);o['part']=GROUP;mesh.materials.append(M[material])
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();return o
def leaf(name,a,b,width,material='leaf'):
    a=Vector(a);b=Vector(b);d=b-a;side=d.cross(Vector((0,1,0)))
    if side.length<.001:side=Vector((1,0,0))
    side.normalize();mid=a.lerp(b,.48);ridge=mid+Vector((0,width*.25,0))
    return mesh_obj(name,[a,mid+side*width,b,mid-side*width,ridge],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],material)
def log(name,a,b,r=.12):
    rod(name+' bark',a,b,r,r*.94,'bark',14);d=(Vector(b)-Vector(a)).normalized()
    for p,sgn in [(Vector(a),-1),(Vector(b),1)]:
        rod(name+' end',p-d*.003*sgn,p+d*.004*sgn,r*.91,r*.91,'light',14)
        rod(name+' heart',p+d*.004*sgn,p+d*.006*sgn,r*.30,r*.30,'wood',12)
def wheel(center,r=.32,wooden=True):
    x,y,z=center;ring('Wheel rim',center,r,.035,'dark' if wooden else 'iron',axis=(1,0,0),segments=20)
    rod('Axle',(x-.07,y,z),(x+.07,y,z),.07,.07,'iron')
    for i in range(8):
        a=i*math.tau/8;rod('Wheel spoke',center,(x,y+math.sin(a)*r,z+math.cos(a)*r),.02,.018,'wood' if wooden else 'steel',8)
def crate(p=(0,0,0),size=(.8,.65,.65),open_top=False):
    x,y,z=p;w,h,d=size
    box('Crate bottom',(x,y+.035,z),(w,.07,d),'dark')
    for j in range(3):
        yy=y+.13+j*(h-.18)/2
        for zz in [-d/2,d/2]:box('Front board',(x,yy,z+zz),(w,.16,.04),'wood' if j%2 else 'light',.007)
        for xx in [-w/2,w/2]:box('Side board',(x+xx,yy,z),(.04,.16,d),'wood',.007)
    for xx in [-w/2,w/2]:
        for zz in [-d/2,d/2]:
            box('Corner upright',(x+xx,y+h/2,z+zz),(.065,h,.065),'dark',.006)
            for yy in [.1,h-.1]:ball('Iron nail',(x+xx,y+yy,z+zz-.036),(.009,.009,.005),'iron')
    if not open_top:
        for k in range(4):box('Lid plank',(x-w*.375+k*w*.25,y+h,z),(w*.24,.055,d),'wood',.006)
        box('Lid brace',(x,y+h+.035,z),(.10,.035,d*.90),'dark',.005)
def rock(name,p,s,material='stone',seed=1):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=P(p));o=bpy.context.object;r=random.Random(seed)
    for v in o.data.vertices:v.co*=r.uniform(.84,1.13)
    o.scale=(s[0],s[2],s[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish_obj(o,name,material);return o
def barrel(height=.9,radius=.32):
    rings=[(0,radius*.84),(.1*height,radius*.92),(.5*height,radius),(height*.9,radius*.92),(height,radius*.84)]
    for k in range(16):
        a=k*math.tau/16+.015;b=(k+1)*math.tau/16-.015;verts=[]
        for y,r in rings:verts.extend([(r*math.cos(a),y,r*math.sin(a)),(r*math.cos(b),y,r*math.sin(b))])
        mesh_obj('Oak stave',verts,[(j*2,j*2+1,j*2+3,j*2+2) for j in range(4)],'wood' if k%3 else 'light')
    for yy,rr in [(.09*height,.93*radius),(.5*height,radius*1.015),(.91*height,.93*radius)]:ring('Iron hoop',(0,yy,0),rr,.024,'iron',segments=24)
    rod('Barrel base',(0,.005,0),(0,.035,0),radius*.84,radius*.84,'dark',16)
    rod('Barrel lid',(0,height-.025,0),(0,height,0),radius*.84,radius*.84,'light',16)
    for z in [-.12,0,.12]:box('Lid grain',(0,height+.002,z),(.43,.004,.008),'wood',0)
def done(hinge=None):
    global C,CURRENT,GROUP
    groups={}
    for o in list(C.objects):groups.setdefault(o.get('part','Body'),[]).append(o)
    assert groups
    for part,objs in groups.items():
        with bpy.context.temp_override(selected_objects=objs,selected_editable_objects=objs,active_object=objs[0],object=objs[0]):bpy.ops.object.join()
        o=objs[0];o.name=C.name+'__'+part
        with bpy.context.temp_override(selected_objects=[o],selected_editable_objects=[o],active_object=o,object=o):bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        mats=[];mapping={}
        for i,m in enumerate(o.data.materials):
            if m not in mats:mats.append(m)
            mapping[i]=mats.index(m)
        ids=[mapping[f.material_index] for f in o.data.polygons];o.data.materials.clear()
        for m in mats:o.data.materials.append(m)
        for f,i in zip(o.data.polygons,ids):f.material_index=i
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.018)
        bpy.ops.object.mode_set(mode='OBJECT')
        CURRENT['parts'].append(part)
    points=[o.matrix_world@v.co for o in C.objects for v in o.data.vertices]
    shift=-min(p.z for p in points)
    for o in C.objects:
        for v in o.data.vertices:v.co.z+=shift
        o.data.update()
    points=[o.matrix_world@v.co for o in C.objects for v in o.data.vertices]
    dims=[max(p[i] for p in points)-min(p[i] for p in points) for i in range(3)]
    CURRENT['size']=[round(dims[0],4),round(dims[2],4),round(dims[1],4)]
    CURRENT['triangles']=sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in C.objects)
    CURRENT['materialSlots']=sum(len(o.data.materials) for o in C.objects)
    if hinge:CURRENT['hinge']=[hinge[0],hinge[1]+shift,hinge[2]]
    assert CURRENT['triangles']>0 and all(d>0 for d in dims)
    assert all(len(o.data.uv_layers)>0 for o in C.objects)
    bpy.data.libraries.write(str(ROOT/(C.name+'.blend')),{C},fake_user=True)
    MODELS.append(CURRENT);print('%02d %-34s %5d tris'%(CURRENT['id'],CURRENT['name'],CURRENT['triangles']))
    (ROOT/'manifest.json').write_text(json.dumps({'models':MODELS},ensure_ascii=False,indent=2),encoding='utf8')
    C=None;CURRENT=None;GROUP='Body'
