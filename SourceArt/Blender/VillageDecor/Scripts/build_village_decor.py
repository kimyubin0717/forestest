import bpy, bmesh, math, json
from pathlib import Path
from mathutils import Vector

OUT=Path('C:/Users/pkt10/Documents/Codex3D/Models/VillageDecor')
MASTER=OUT/'Source/VillageDecor.blend'
assert bpy.app.background and not MASTER.exists()
for obj in list(bpy.data.objects):bpy.data.objects.remove(obj,do_unlink=True)
if not hasattr(bpy.types.Scene,'codex_unity_auto_export'):
    bpy.types.Scene.codex_unity_auto_export=bpy.props.BoolProperty(default=False)
catalog=bpy.data.scenes.new('00_VillageDecor_Overview');bpy.context.window.scene=catalog
for scene in list(bpy.data.scenes):
    if scene!=catalog:bpy.data.scenes.remove(scene)
catalog.codex_unity_auto_export=False
bpy.context.preferences.filepaths.save_version=0
palette=[]

def material(name,color,emission=0):
    mat=bpy.data.materials.new(name);mat.diffuse_color=(*color,1);mat.use_nodes=True
    shader=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value=(*color,1);shader.inputs['Roughness'].default_value=.75
    if emission:
        assert 'Emission Color' in shader.inputs and 'Emission Strength' in shader.inputs
        shader.inputs['Emission Color'].default_value=(*color,1);shader.inputs['Emission Strength'].default_value=emission
    palette.append(mat);return len(palette)-1

wood=material('Decor_WarmWood',(.31,.135,.047));woodlight=material('Decor_WoodEdges',(.47,.25,.09))
soil=material('Decor_Soil',(.12,.065,.028));grass=material('Decor_Grass',(.16,.37,.055))
green=material('Decor_Leaves',(.075,.26,.025));fresh=material('Decor_FreshLeaves',(.25,.49,.065))
stone=material('Decor_WarmStone',(.37,.34,.27));stone_light=material('Decor_LightStone',(.49,.46,.37))
metal=material('Decor_DarkMetal',(.035,.045,.043));steel=material('Decor_Handle',(.42,.45,.41))
red=material('Decor_MailRed',(.66,.025,.018));red_dark=material('Decor_DoorRed',(.39,.016,.012))
yellow=material('Decor_FlowerYellow',(.96,.59,.045));pink=material('Decor_FlowerPink',(.76,.09,.28))
purple=material('Decor_FlowerPurple',(.35,.11,.59));cream=material('Decor_FlowerCream',(.92,.85,.63))
glow=material('Decor_LanternGlow',(1,.52,.12),1.25)
label_color=material('Preview_Label',(.045,.033,.02));floor_color=material('Preview_Floor',(.32,.29,.23))

class Mesh:
    def __init__(self):self.v=[];self.f=[];self.m=[]
    def add(self,vertices,faces,mat):
        start=len(self.v);self.v.extend(tuple(v) for v in vertices);self.f.extend(tuple(start+i for i in face) for face in faces);self.m.extend([mat]*len(faces))
    def box(self,c,s,mat):
        c=Vector(c);x,y,z=(v/2 for v in s)
        self.add([c+Vector(v) for v in [(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat)
    def blob(self,c,s,mat,seg=8,rings=4):
        c=Vector(c);v=[c+Vector((0,0,s[2]))]
        for j in range(1,rings):
            p=math.pi*j/rings
            for i in range(seg):
                a=math.tau*i/seg;v.append(c+Vector((s[0]*math.sin(p)*math.cos(a),s[1]*math.sin(p)*math.sin(a),s[2]*math.cos(p))))
        v.append(c-Vector((0,0,s[2])));f=[]
        for i in range(seg):f.append((0,1+i,1+(i+1)%seg))
        for j in range(rings-2):
            for i in range(seg):
                a=1+j*seg+i;b=1+j*seg+(i+1)%seg;f.append((a,a+seg,b+seg,b))
        for i in range(seg):f.append((len(v)-1,1+(rings-2)*seg+(i+1)%seg,1+(rings-2)*seg+i))
        self.add(v,f,mat)
    def rod(self,a,b,r,mat):
        a,b=Vector(a),Vector(b);z=(b-a).normalized();x=z.cross(Vector((0,1,0)))
        if x.length<.01:x=z.cross(Vector((1,0,0)))
        x.normalize();y=z.cross(x);v=[p+r*(math.cos(i*math.tau/6)*x+math.sin(i*math.tau/6)*y) for p in [a,b] for i in range(6)]
        self.add(v,[tuple(range(5,-1,-1)),tuple(range(6,12))]+[(i,(i+1)%6,(i+1)%6+6,i+6) for i in range(6)],mat)
    def leaf(self,a,b,width,mat):
        a,b=Vector(a),Vector(b);d=b-a;side=Vector((-d.y,d.x,0)).normalized()*width/2;mid=a+d*.5
        self.add([a,mid-side,b,mid+side,mid+Vector((0,0,width*.17))],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],mat)
    def pyramid(self,c,w,d,h,mat):
        x,y,z=c;self.add([(x-w/2,y-d/2,z),(x+w/2,y-d/2,z),(x+w/2,y+d/2,z),(x-w/2,y+d/2,z),(x,y,z+h)],[(0,3,2,1),(0,1,4),(1,2,4),(2,3,4),(3,0,4)],mat)
    def arch(self,x,y,z,w,depth,wall,mat):
        points=[(-w/2,0),(w/2,0)]+[(w/2*math.cos(i*math.pi/8),wall+w/2*math.sin(i*math.pi/8)) for i in range(9)]
        v=[(x+px,y+dy,z+pz) for dy in [-depth/2,depth/2] for px,pz in points];n=len(points)
        self.add(v,[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],mat)
    def emit(self,name,col,parent):
        assert self.v and self.f,name
        data=bpy.data.meshes.new(name);data.from_pydata(self.v,[],self.f);data.update()
        for mat in palette:data.materials.append(mat)
        for face,index in zip(data.polygons,self.m):face.material_index=index
        bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(data);bm.free()
        assert not data.validate(clean_customdata=False),name
        obj=bpy.data.objects.new(name,data);col.objects.link(obj);obj.parent=parent;return obj

assets=[]
def asset(key,korean):
    col=bpy.data.collections.new(key);root=bpy.data.objects.new(key+'_Root',None);col.objects.link(root)
    root['purpose']='Village decoration model';root['name_ko']=korean
    scene=bpy.data.scenes.new(key);scene.collection.children.link(col);scene.codex_unity_auto_export=False;scene.unit_settings.system='METRIC'
    assets.append((key,korean,col,scene,root));return col,root

def flower(mesh,x,y,z,h,color,scale=1):
    top=Vector((x+.018*scale,y,h+z));mesh.rod((x,y,z),top,.009*scale,green)
    for side in [-1,1]:mesh.leaf((x,y,z+h*.38),(x+side*.12*scale,y+.025*scale,z+h*.62),.075*scale,fresh)
    for i in range(5):
        a=i*math.tau/5;mesh.blob(top+Vector((.067*scale*math.cos(a),.067*scale*math.sin(a),0)),(.065*scale,.052*scale,.028*scale),color,6,3)
    mesh.blob(top+Vector((0,0,.018*scale)),(.037*scale,.037*scale,.025*scale),yellow,6,3)

col,root=asset('SmallFlowerbed','작은 꽃밭');ground,plants=Mesh(),Mesh()
ground.blob((0,0,.065),(.91,.60,.065),soil,16,4)
for i in range(16):
    a=i*math.tau/16;ground.blob((.94*math.cos(a),.64*math.sin(a),.09),(.17,.13,.10),stone if i%3 else stone_light)
for i,(x,y) in enumerate([(-.57,-.17),(-.30,-.30),(0,-.30),(.30,-.26),(.59,-.15),(-.55,.16),(-.26,.17),(.04,.12),(.33,.17),(.58,.14)]):
    flower(plants,x,y,.12,.24+.05*(i%3),[pink,purple,cream,yellow][i%4])
ground.emit('Flowerbed_StoneAndSoil',col,root);plants.emit('Flowerbed_Flowers',col,root)

col,root=asset('StreetLamp','가로등');frame,lantern=Mesh(),Mesh()
frame.box((0,0,.075),(.32,.32,.15),stone);frame.box((0,0,1.38),(.15,.15,2.61),wood)
frame.box((0,0,.25),(.20,.20,.30),metal);frame.pyramid((0,0,2.685),.22,.22,.11,woodlight)
frame.box((.28,0,2.53),(.67,.115,.115),woodlight);frame.rod((0,0,2.12),(.42,0,2.48),.032,metal)
frame.rod((.56,0,2.50),(.56,0,2.38),.024,metal)
lantern.box((.56,0,1.90),(.39,.34,.075),metal);lantern.box((.56,0,2.315),(.37,.32,.055),metal)
lantern.box((.56,0,2.11),(.29,.245,.37),glow)
for x in [.395,.725]:
    for y in [-.14,.14]:lantern.rod((x,y,1.94),(x,y,2.30),.018,metal)
lantern.pyramid((.56,0,2.34),.48,.43,.17,metal)
frame.emit('Lamp_WoodPost',col,root);lantern.emit('Lamp_Lantern',col,root)

col,root=asset('Mailbox','우편함');post,box,details=Mesh(),Mesh(),Mesh()
post.box((0,0,.055),(.32,.30,.11),stone);post.box((0,0,.59),(.13,.13,1.12),wood);post.box((0,0,1.12),(.59,.68,.07),woodlight)
box.arch(0,0,1.155,.50,.62,.14,red);box.arch(0,-.319,1.16,.468,.021,.13,red_dark)
details.box((0,-.338,1.27),(.25,.012,.027),metal);details.box((0,-.355,1.205),(.105,.035,.025),steel)
details.rod((.278,.08,1.31),(.278,.08,1.72),.012,steel);details.box((.28,.145,1.67),(.027,.16,.11),red)
post.emit('Mailbox_Post',col,root);box.emit('Mailbox_BoxAndDoor',col,root);details.emit('Mailbox_SlotHandleFlag',col,root)

col,root=asset('SmallGarden','작은 정원');ground,shrubs,flowers=Mesh(),Mesh(),Mesh()
ground.blob((0,0,.045),(1.62,1.20,.045),soil,20,4);ground.blob((0,0,.085),(1.57,1.16,.055),grass,20,4)
for x,y,s in [(-.05,-.86,.28),(.12,-.46,.27),(-.03,-.05,.25),(.14,.36,.25)]:ground.blob((x,y,.15),(s,.20,.055),stone_light,7,3)
for i in range(8):
    a=i*math.tau/8
    if math.sin(a)>-.6:ground.blob((1.47*math.cos(a),1.08*math.sin(a),.15),(.20,.15,.095),stone,7,3)
for x,y,s in [(-.75,.60,.34),(-.26,.81,.33),(.28,.79,.34),(.78,.58,.32)]:
    shrubs.blob((x,y,.30),(s,.27,.27),green,8,5);shrubs.blob((x+.055,y-.07,.43),(s*.73,.23,.20),fresh,7,4)
for i,(x,y) in enumerate([(-1.04,-.47),(-.82,-.70),(-.66,-.41),(.77,-.61),(1.0,-.37),(.91,-.07)]):flower(flowers,x,y,.14,.23+.04*(i%2),[cream,pink,purple][i%3],.85)
ground.emit('Garden_GrassAndSteppingStones',col,root);shrubs.emit('Garden_Shrubs',col,root);flowers.emit('Garden_Flowers',col,root)

def fence_post(mesh,x,y):
    mesh.box((x,y,.55),(.14,.14,1.10),wood);mesh.pyramid((x,y,1.10),.18,.18,.10,woodlight)

def fence_span(mesh,a,b):
    a,b=Vector(a),Vector(b);along=(b-a).normalized();across=Vector((-along.y,along.x,0))
    for z in [.32,.70]:
        if abs(along.x)>.5:mesh.box((.95,0,z),(1.90,.07,.09),wood)
        else:mesh.box((0,.95,z),(.07,1.90,.09),wood)
    for i in range(7):
        p=a.lerp(b,(i+.5)/7)+across*.065
        if abs(along.x)>.5:w,d=.13,.045
        else:w,d=.045,.13
        mesh.box((p.x,p.y,.52),(w,d,.78),woodlight if i%3==0 else wood)
        mesh.pyramid((p.x,p.y,.91),w,d,.095,woodlight if i%3==0 else wood)

col,root=asset('WoodFenceStraight','나무 울타리 · 직선');mesh=Mesh()
fence_post(mesh,0,0);fence_post(mesh,1.9,0);fence_span(mesh,(0,0,0),(1.9,0,0));mesh.emit('Fence_Straight',col,root)
root['post_spacing_m']=1.9
col,root=asset('WoodFenceCorner','나무 울타리 · 모서리');mesh=Mesh()
for x,y in [(0,0),(1.9,0),(0,1.9)]:fence_post(mesh,x,y)
fence_span(mesh,(0,0,0),(1.9,0,0));fence_span(mesh,(0,0,0),(0,1.9,0));mesh.emit('Fence_Corner',col,root)
root['post_spacing_m']=1.9

assert len(assets)==6
summary=[]
for key,korean,col,scene,root in assets:
    meshes=[o for o in col.objects if o.type=='MESH']
    assert meshes and all(len(o.data.polygons)>0 and all(math.isfinite(v) for vertex in o.data.vertices for v in vertex.co) for o in meshes)
    summary.append({'name':key,'name_ko':korean,'mesh_objects':len(meshes),'triangles':sum(len(o.data.polygons) for o in meshes)})

studio=bpy.data.collections.new('Preview_Studio');catalog.collection.children.link(studio)
floor=Mesh();floor.box((0,0,-.075),(200,200,.10),floor_color);floor.emit('Preview_Floor',studio,None)
world=bpy.data.worlds.new('Decor Soft Daylight');world.use_nodes=True
next(n for n in world.node_tree.nodes if n.type=='BACKGROUND').inputs['Strength'].default_value=.45
catalog.world=world
assert 'AREA' in [i.identifier for i in bpy.types.Light.bl_rna.properties['type'].enum_items]
for name,position,power,size in [('Key',(-3,-6,10),1700,8),('Fill',(6,4,8),1000,7)]:
    light=bpy.data.lights.new(name,'AREA');light.energy=power;light.size=size;obj=bpy.data.objects.new(name,light);obj.location=position;obj.rotation_euler=(Vector((0,0,.5))-obj.location).to_track_quat('-Z','Y').to_euler();studio.objects.link(obj)
font=bpy.data.fonts.load('C:/work/forest/Assets/Game/Resources/Fonts/NanumGothic-Regular.ttf');font.pack()
placements=[(-3.6,2.0,0),(0,2.0,0),(3.6,2.0,0),(-3.6,-1.7,0),(-.95,-1.7,0),(2.65,-2.65,0)]
labels=[(-3.6,1.0),(0,1.0),(3.6,1.0),(-3.6,-3.2),(0,-2.55),(3.6,-3.2)]
assert 'CENTER' in [i.identifier for i in bpy.types.TextCurve.bl_rna.properties['align_x'].enum_items]
for (key,korean,col,scene,root),pos,(tx,ty) in zip(assets,placements,labels):
    obj=bpy.data.objects.new(key+'_Preview',None);obj.instance_type='COLLECTION';obj.instance_collection=col;obj.location=pos;catalog.collection.objects.link(obj)
    text=bpy.data.curves.new('Label_'+key,'FONT');text.body=korean;text.font=font;text.size=.27;text.align_x='CENTER';text.materials.append(palette[label_color])
    obj=bpy.data.objects.new('Label_'+key,text);obj.location=(tx,ty,-.019);catalog.collection.objects.link(obj);scene.world=world
data=bpy.data.cameras.new('Overview_Camera');data.type='ORTHO';data.ortho_scale=12.5
camera=bpy.data.objects.new('Overview_Camera',data);camera.location=(0,-12,13);camera.rotation_euler=(Vector((0,0,.65))-camera.location).to_track_quat('-Z','Y').to_euler();studio.objects.link(camera);catalog.camera=camera
catalog.render.resolution_x=1800;catalog.render.resolution_y=1250;catalog.render.resolution_percentage=100;catalog.render.filepath=str(OUT/'Previews/VillageDecor_Overview.png')
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.shading.color_type='MATERIAL';space.overlay.show_overlays=False;space.region_3d.view_rotation=camera.rotation_euler.to_quaternion();space.region_3d.view_location=(0,0,.65);space.region_3d.view_distance=13
bpy.ops.wm.save_as_mainfile(filepath=str(MASTER))
bpy.ops.render.render(write_still=True)
for info in summary:
    key=info['name'];folder=OUT/key;folder.mkdir(exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=str(MASTER),load_ui=False)
    scene=bpy.data.scenes[key];col=bpy.data.collections[key];bpy.context.window.scene=scene
    vertices=[v.co for obj in col.objects if obj.type=='MESH' for v in obj.data.vertices]
    lo=Vector(tuple(min(v[i] for v in vertices) for i in range(3)));hi=Vector(tuple(max(v[i] for v in vertices) for i in range(3)))
    for obj in list(bpy.data.objects):
        if obj.name not in col.objects:bpy.data.objects.remove(obj,do_unlink=True)
    for other in list(bpy.data.scenes):
        if other!=scene:bpy.data.scenes.remove(other)
    for other in list(bpy.data.collections):
        if other!=col:bpy.data.collections.remove(other)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                space=area.spaces.active;space.region_3d.view_location=(lo+hi)/2;space.region_3d.view_distance=max(hi-lo)*2.05
    assert len([o for o in scene.objects if o.type=='MESH'])==info['mesh_objects']
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/(key+'.blend')),copy=True)
(OUT/'model_summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8')
(OUT/'README.md').write_text('# 마을 장식 모델\n\n작은 꽃밭, 랜턴 가로등, 빨간 우편함, 잔디와 디딤돌이 있는 작은 정원, 나무 울타리 직선형과 모서리형입니다.\n\n- 전체 원본: Source/VillageDecor.blend\n- 개별 원본: 각 소품 이름 폴더의 .blend\n- 미리보기: Previews/VillageDecor_Overview.png\n- 단위: 미터. 각 Root가 지면 기준 원점입니다.\n- 울타리 기둥 중심 간격: 1.9m. 직선형은 로컬 +X, 모서리형은 +X와 +Y 방향입니다.\n- 가로등의 발광 재질은 모양 표현입니다. 게임의 실제 조명은 적용할 때 연결합니다.\n- Blender 모델만 저장했습니다. Unity 적용과 마을 배치는 나중에 일괄 진행합니다.\n',encoding='utf-8')
print(json.dumps(summary,ensure_ascii=True))
print('Saved six village decoration models, separate files, and preview. No Unity changes.')
