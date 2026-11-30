import bpy, bmesh, math, json
from pathlib import Path
from mathutils import Vector

OUT=Path('C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse')
SOURCE=OUT/'Source/PlayerHouse.blend'
assert bpy.app.background and not SOURCE.exists()
for obj in list(bpy.data.objects):bpy.data.objects.remove(obj,do_unlink=True)
if not hasattr(bpy.types.Scene,'codex_unity_auto_export'):
    bpy.types.Scene.codex_unity_auto_export=bpy.props.BoolProperty(default=False)
exterior=bpy.data.scenes.new('01_Exterior');bpy.context.window.scene=exterior
for scene in list(bpy.data.scenes):
    if scene!=exterior:bpy.data.scenes.remove(scene)
exterior.codex_unity_auto_export=False;exterior.unit_settings.system='METRIC';exterior.render.fps=24
bpy.context.preferences.filepaths.save_version=0
palette=[]
def mat(name,color,alpha=1):
    material=bpy.data.materials.new('PH_'+name);material.use_nodes=True;material.diffuse_color=(*color,alpha)
    shader=next(n for n in material.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value=(*color,1);shader.inputs['Roughness'].default_value=.72;shader.inputs['Alpha'].default_value=alpha
    palette.append(material);return len(palette)-1
cream=mat('WarmPlaster',(.76,.62,.39));wood=mat('DarkTimber',(.23,.105,.038));lightwood=mat('HoneyWood',(.48,.27,.10));floorwood=mat('Floorboards',(.39,.22,.095));roofred=mat('TerracottaRoof',(.47,.065,.033));roofdark=mat('RoofEdge',(.26,.034,.025));stone=mat('Foundation',(.36,.34,.28));blue=mat('BedBlue',(.065,.29,.42));white=mat('Linen',(.89,.86,.72));rugmat=mat('RugTeal',(.035,.26,.25));metal=mat('Brass',(.55,.36,.11));glass=mat('WindowGlass',(.28,.57,.67),.35);studio_mat=mat('PreviewGround',(.31,.34,.25))
house=bpy.data.collections.new('PlayerHouse');exterior.collection.children.link(house)
root=bpy.data.objects.new('PlayerHouse_Root',None);house.objects.link(root)
root['entry_clear_width_m']=1.6;root['entry_clear_height_m']=2.4;root['floor_height_m']=.18
def collection(name,parent=house):
    col=bpy.data.collections.new(name);parent.children.link(col);return col
floor_col=collection('01_Floor');front_col=collection('02_FrontWall');left_col=collection('03_LeftWall');walls_col=collection('04_BackAndRightWalls');roof_col=collection('05_Roof');door_col=collection('06_AnimatedDoor');furniture=collection('07_Furniture')

class Mesh:
    def __init__(self):self.v=[];self.f=[];self.m=[]
    def add(self,vertices,faces,material):
        start=len(self.v);self.v.extend(tuple(v) for v in vertices);self.f.extend(tuple(start+i for i in face) for face in faces);self.m.extend([material]*len(faces))
    def box(self,c,s,material):
        x,y,z=(a/2 for a in s);c=Vector(c)
        self.add([c+Vector(v) for v in [(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],material)
    def blob(self,c,s,material,segments=8,rings=4):
        c=Vector(c);vertices=[c+Vector((0,0,s[2]))]
        for j in range(1,rings):
            p=math.pi*j/rings
            for i in range(segments):
                a=math.tau*i/segments;vertices.append(c+Vector((s[0]*math.sin(p)*math.cos(a),s[1]*math.sin(p)*math.sin(a),s[2]*math.cos(p))))
        vertices.append(c-Vector((0,0,s[2])));faces=[]
        for i in range(segments):faces.append((0,1+i,1+(i+1)%segments))
        for j in range(rings-2):
            for i in range(segments):
                a=1+j*segments+i;b=1+j*segments+(i+1)%segments;faces.append((a,a+segments,b+segments,b))
        for i in range(segments):faces.append((len(vertices)-1,1+(rings-2)*segments+(i+1)%segments,1+(rings-2)*segments+i))
        self.add(vertices,faces,material)
    def beam(self,a,b,width,material):
        a,b=Vector(a),Vector(b);direction=(b-a).normalized();x=direction.cross(Vector((0,1,0)))
        if x.length<.01:x=direction.cross(Vector((1,0,0)))
        x.normalize();y=direction.cross(x);vertices=[p+width/2*(sx*x+sy*y) for p in [a,b] for sx,sy in [(-1,-1),(1,-1),(1,1),(-1,1)]]
        self.add(vertices,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],material)
    def emit(self,name,col,parent=root):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update()
        used=sorted(set(self.m));mapping={old:i for i,old in enumerate(used)}
        for index in used:mesh.materials.append(palette[index])
        for face,index in zip(mesh.polygons,self.m):face.material_index=mapping[index]
        bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();assert not mesh.validate(clean_customdata=False)
        obj=bpy.data.objects.new(name,mesh);col.objects.link(obj);obj.parent=parent;return obj

floor=Mesh();floor.box((0,0,.08),(8.4,6.8,.16),stone)
for i in range(8):floor.box((-3.58+i*1.023,0,.17),(1.0,6.42,.02),floorwood if i%3 else lightwood)
floor.box((0,-3.85,.09),(2.1,.90,.18),floorwood);floor.emit('Floor_and_EntryStep',floor_col)

def wall_grid(mesh,axis,position,edges,holes):
    heights=[.18,1.35,2.35,2.58,3.18]
    for a,b in zip(edges,edges[1:]):
        for low,high in zip(heights,heights[1:]):
            center=(a+b)/2;z=(low+high)/2
            if any(left<center<right and bottom<z<top for left,right,bottom,top in holes):continue
            if axis=='X':mesh.box((center,position,z),(b-a,.18,high-low),cream)
            else:mesh.box((position,center,z),(.18,b-a,high-low),cream)

front=Mesh();wall_grid(front,'X',-3.31,[-4.2,-3.2,-2.1,-.8,.8,2.1,3.2,4.2],[(-.8,.8,.18,2.58),(-3.2,-2.1,1.35,2.35),(2.1,3.2,1.35,2.35)]);front.emit('FrontWall_with_Real_Openings',front_col)
left=Mesh();wall_grid(left,'Y',-4.11,[-3.22,-.7,.7,3.22],[(-.7,.7,1.35,2.35)]);left.emit('LeftWall_with_WindowOpening',left_col)
remaining=Mesh();remaining.box((0,3.31,1.68),(8.4,.18,3),cream);remaining.box((4.11,0,1.68),(.18,6.44,3),cream);remaining.emit('Back_and_Right_Walls',walls_col)

def frame_window(axis,constant,center,width,col):
    frame,pane=Mesh(),Mesh();mid=1.85
    if axis=='X':
        for x in [center-width/2,center+width/2]:frame.box((x,constant,mid),(.10,.15,1.12),wood)
        for z in [1.35,2.35]:frame.box((center,constant,z),(width+.12,.15,.10),wood)
        frame.box((center,constant,mid),(.055,.15,1),lightwood);pane.box((center,constant,mid),(width,.025,1),glass)
    else:
        for y in [center-width/2,center+width/2]:frame.box((constant,y,mid),(.15,.10,1.12),wood)
        for z in [1.35,2.35]:frame.box((constant,center,z),(.15,width+.12,.10),wood)
        frame.box((constant,center,mid),(.15,.055,1),lightwood);pane.box((constant,center,mid),(.025,width,1),glass)
    frame.emit('Window_Frame',col);pane.emit('Window_Glass',col)
frame_window('X',-3.32,-2.65,1.1,front_col);frame_window('X',-3.32,2.65,1.1,front_col);frame_window('Y',-4.12,0,1.4,left_col)
trim=Mesh()
for x in [-4.16,4.16]:trim.box((x,-3.36,1.68),(.16,.16,3),wood)
for x in [-2.5,2.5]:trim.box((x,-3.43,.34),(3.4,.10,.16),wood)
for x in [-.86,.86]:trim.box((x,-3.39,1.405),(.12,.22,2.45),wood)
trim.box((0,-3.39,2.63),(1.84,.22,.12),wood);trim.box((0,-3.39,3.12),(8.5,.22,.15),wood);trim.emit('Front_Timber_and_DoorFrame',front_col)
trim=Mesh()
for x in [-4.16,4.16]:trim.box((x,3.32,1.68),(.16,.16,3),wood)
trim.box((0,3.37,.34),(8.4,.10,.16),wood);trim.box((4.18,0,.34),(.1,6.8,.16),wood);trim.box((4.18,0,3.12),(.16,6.8,.15),wood);trim.emit('Back_Right_Timber',walls_col)
trim=Mesh();trim.box((-4.18,0,.34),(.1,6.8,.16),wood);trim.box((-4.18,0,3.12),(.16,6.8,.15),wood);trim.emit('Left_Timber',left_col)

roof=Mesh()
for side in [-1,1]:
    top=[(0,-3.72,5.02),(side*4.50,-3.72,3.20),(side*4.50,3.72,3.20),(0,3.72,5.02)];v=top+[(x,y,z-.16) for x,y,z in top]
    roof.add(v,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],roofred)
for y in [-3.76,3.76]:
    roof.beam((-4.53,y,3.17),(0,y,5.06),.15,roofdark);roof.beam((0,y,5.06),(4.53,y,3.17),.15,roofdark)
roof.beam((0,-3.79,5.04),(0,3.79,5.04),.15,roofdark);roof.emit('Separate_Gabled_Roof',roof_col)
gables=Mesh()
for y in [-3.31,3.31]:
    v=[(-4.11,y-.08,3.15),(4.11,y-.08,3.15),(0,y-.08,4.80),(-4.11,y+.08,3.15),(4.11,y+.08,3.15),(0,y+.08,4.80)]
    gables.add(v,[(0,2,1),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)],cream)
gables.emit('Roof_Gables',roof_col)

door=bpy.data.objects.new('EntryDoor_Hinge',None);door_col.objects.link(door);door.parent=root;door.location=(-.73,-3.33,.20)
door['hinge_axis']='local Z';door['closed_angle_degrees']=0;door['open_angle_degrees']=90
leaf=Mesh();leaf.box((.73,0,1.16),(1.46,.08,2.32),wood)
for x in [.245,.73,1.215]:leaf.box((x,-.047,1.16),(.46,.025,2.20),lightwood)
for y in [-.105,.105]:leaf.blob((1.28,y,1.08),(.065,.06,.065),metal)
leaf_obj=leaf.emit('Door_Leaf_and_Handles',door_col,door)
for frame,angle in [(1,0),(30,90),(60,90),(90,0)]:
    door.rotation_euler[2]=math.radians(angle);door.keyframe_insert(data_path='rotation_euler',index=2,frame=frame)
door.animation_data.action.name='EntryDoor_Open_Close'
exterior.frame_start=1;exterior.frame_end=90

bed_col=collection('Bed',furniture);bed=Mesh();soft=Mesh()
bed.box((-2.55,1.5,.43),(2.08,2.32,.24),wood);bed.box((-2.55,2.70,.73),(2.15,.13,1.10),lightwood)
for x in [-3.4,-1.7]:
    for y in [.48,2.5]:bed.box((x,y,.29),(.15,.15,.22),wood)
soft.box((-2.55,1.5,.66),(1.96,2.13,.22),white);soft.box((-2.55,1.10,.80),(1.98,1.38,.065),blue);soft.box((-2.55,1.78,.84),(1.98,.16,.035),white)
for x in [-2.99,-2.11]:soft.blob((x,2.24,.83),(.42,.25,.105),white)
bed.emit('Bed_WoodFrame',bed_col);soft.emit('Bed_Mattress_Blanket_Pillows',bed_col)

storage_col=collection('Storage',furniture);storage=Mesh()
storage.box((2.68,2.1,1.18),(1.65,.85,2.0),wood)
for x in [2.27,3.09]:storage.box((x,1.65,1.18),(.77,.055,1.88),lightwood)
for x in [2.58,2.78]:storage.blob((x,1.59,1.22),(.035,.045,.035),metal)
storage.emit('Wardrobe',storage_col)
chest=Mesh();chest.box((-2.75,-1.60,.62),(1.5,.68,.88),wood)
for z in [.42,.83]:
    chest.box((-2.75,-1.96,z),(1.38,.05,.36),lightwood);chest.blob((-2.75,-2.015,z),(.045,.04,.04),metal)
chest.box((-2.75,-1.60,1.09),(1.58,.75,.08),lightwood);chest.emit('Low_Drawer_Cabinet',storage_col)

table_col=collection('Table_and_Chair',furniture);table=Mesh();table.box((2.4,-1.05,.99),(1.65,1.1,.12),lightwood)
for x in [1.77,3.03]:
    for y in [-1.43,-.67]:table.box((x,y,.55),(.12,.12,.74),wood)
table.emit('Table',table_col)
chair=Mesh();chair.box((2.4,.16,.61),(.68,.65,.12),lightwood)
for x in [2.15,2.65]:
    for y in [-.08,.40]:chair.box((x,y,.37),(.10,.10,.38),wood)
chair.box((2.4,.47,.92),(.68,.09,.62),wood);chair.emit('Chair',table_col)
other_col=collection('Rug_and_Nightstand',furniture);rug=Mesh();rug.box((0,.25,.197),(2.8,2.5,.025),rugmat);rug.emit('Rug',other_col)
nightstand=Mesh();nightstand.box((-1.06,2.12,.49),(.66,.65,.62),lightwood);nightstand.box((-1.06,2.12,.83),(.72,.71,.06),wood);nightstand.emit('Bedside_Table',other_col)

studio=bpy.data.collections.new('Preview_Studio');exterior.collection.children.link(studio)
ground=Mesh();ground.box((0,0,-.065),(200,200,.10),studio_mat);ground.emit('Preview_Ground',studio,None)
world=bpy.data.worlds.new('House Soft Daylight');world.use_nodes=True;next(n for n in world.node_tree.nodes if n.type=='BACKGROUND').inputs['Strength'].default_value=.5;exterior.world=world
for name,position,power,size in [('Key',(-5,-7,12),1800,8),('Fill',(6,3,9),1200,7)]:
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.size=size;obj=bpy.data.objects.new(name,data);obj.location=position;obj.rotation_euler=(Vector((0,0,1.3))-obj.location).to_track_quat('-Z','Y').to_euler();studio.objects.link(obj)
data=bpy.data.lights.new('Interior preview fill','POINT');data.energy=85;data.color=(1,.78,.53);data.shadow_soft_size=1.0;obj=bpy.data.objects.new(data.name,data);obj.location=(0,-.6,2.6);studio.objects.link(obj)
def camera(name,position,target,scale):
    data=bpy.data.cameras.new(name);data.type='ORTHO';data.ortho_scale=scale;obj=bpy.data.objects.new(name,data);obj.location=position;obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler();studio.objects.link(obj);return obj
exterior.camera=camera('Exterior Camera',(-11,-13,9),(0,-.2,1.7),13.7)
interior=bpy.data.scenes.new('02_Interior_Cutaway');interior.collection.children.link(house);interior.collection.children.link(studio);interior.world=world;interior.codex_unity_auto_export=False;interior.unit_settings.system='METRIC';interior.render.fps=24;interior.frame_start=1;interior.frame_end=90
interior.camera=camera('Interior Camera',(-9,-11,12),(0,.1,1.6),14.4)
bpy.context.window.scene=interior;bpy.context.view_layer.update()
def find_layer(layer,name):
    if layer.name==name:return layer
    for child in layer.children:
        result=find_layer(child,name)
        if result:return result
for col in [front_col,left_col,roof_col]:find_layer(interior.view_layers[0].layer_collection,col.name).exclude=True

checks=[]
bpy.context.window.scene=exterior
for frame,expected in [(1,0),(30,90),(60,90),(90,0)]:
    exterior.frame_set(frame);bpy.context.view_layer.update();assert abs(math.degrees(door.rotation_euler[2])-expected)<.01;checks.append('Door frame %d = %d degrees'%(frame,expected))
exterior.frame_set(40);bpy.context.view_layer.update()
door_right=max((leaf_obj.matrix_world@Vector(c)).x for c in leaf_obj.bound_box);clear_width=.8-door_right
assert clear_width>1.2 and root['entry_clear_height_m']>=2.3
for obj in furniture.all_objects:
    if obj.type!='MESH' or obj.name=='Rug':continue
    bounds=[obj.matrix_world@Vector(c) for c in obj.bound_box]
    assert max(v.x for v in bounds)<-.55 or min(v.x for v in bounds)>.55,'Furniture blocks center route: '+obj.name
checks.append('Open door leaves %.2fm clear width; 2.4m entrance height'%clear_width);checks.append('Central entry/walking route is clear of furniture')
for obj in house.all_objects:
    if obj.type=='MESH':assert all(math.isfinite(c) for v in obj.data.vertices for c in v.co)
interior.frame_set(40);exterior.frame_set(40)
for scene,name in [(exterior,'PlayerHouse_Exterior'),(interior,'PlayerHouse_Interior')]:
    scene.render.resolution_x=1500;scene.render.resolution_y=1050;scene.render.resolution_percentage=100;scene.render.filepath=str(OUT/'Previews'/(name+'.png'))
bpy.context.window.scene=exterior
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.shading.color_type='MATERIAL';space.overlay.show_overlays=False;space.region_3d.view_rotation=exterior.camera.rotation_euler.to_quaternion();space.region_3d.view_location=(0,0,1.6);space.region_3d.view_distance=13
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE))
for scene in [exterior,interior]:
    bpy.context.window.scene=scene;scene.frame_set(40);bpy.ops.render.render(write_still=True)
(OUT/'verification.json').write_text(json.dumps({'checks':checks,'mesh_objects':sum(o.type=='MESH' for o in house.all_objects),'door_action':'EntryDoor_Open_Close','source':str(SOURCE)},indent=2),encoding='utf-8')
(OUT/'README.md').write_text('# 플레이어 집\n\n단순한 1층 집 모델입니다. 실제로 뚫린 현관과 내부 공간이 있으며 침대, 침대 옆 탁자, 탁자, 의자, 옷장, 서랍장, 러그를 배치했습니다.\n\n- 원본: Source/PlayerHouse.blend\n- 외관: Previews/PlayerHouse_Exterior.png\n- 내부: Previews/PlayerHouse_Interior.png\n- 01_Exterior: 집 전체 / 02_Interior_Cutaway: 앞벽·왼쪽 벽·지붕을 미리보기에서만 숨긴 내부 보기\n- 문: 06_AnimatedDoor의 EntryDoor_Hinge. 로컬 Z축 기준 0~90도.\n- 애니메이션: 1프레임 닫힘, 30~60프레임 열림, 90프레임 닫힘. 24fps. 저장 시 40프레임으로 문을 열어뒀습니다.\n- 입구: 폭 1.6m, 높이 2.4m. 바닥·입구 단차 0.18m. 지붕과 가구는 파트별 컬렉션으로 분리했습니다.\n- Blender 모델과 문 애니메이션만 저장했습니다. Unity 배치·충돌체·문 상호작용은 연결하지 않았습니다.\n',encoding='utf-8')
print(json.dumps({'saved':str(SOURCE),'checks':checks,'meshes':sum(o.type=='MESH' for o in house.all_objects)}))
