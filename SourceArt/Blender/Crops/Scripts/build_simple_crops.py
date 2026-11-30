import bpy, math, json, bmesh
from pathlib import Path
from mathutils import Vector, Matrix

OUT=Path('C:/Users/pkt10/Documents/Codex3D/Models/Crops')
assert bpy.app.background,'Run in a separate factory-startup Blender process.'
assert not (OUT/'Source/Crops_7Types.blend').exists()
for obj in list(bpy.data.objects):bpy.data.objects.remove(obj,do_unlink=True)
if not hasattr(bpy.types.Scene,'codex_unity_auto_export'):
    bpy.types.Scene.codex_unity_auto_export=bpy.props.BoolProperty(default=False)
names=[('Wheat','밀'),('Corn','옥수수'),('Potato','감자'),('Carrot','당근'),('Cabbage','양배추'),('Tomato','토마토'),('Strawberry','딸기')]
catalog=bpy.data.scenes.new('00_Crops_Overview');bpy.context.window.scene=catalog;catalog.codex_unity_auto_export=False
for old in list(bpy.data.scenes):
    if old!=catalog:bpy.data.scenes.remove(old)
palette=[]
def mat(name,color):
    m=bpy.data.materials.new('CROP_'+name);m.use_nodes=True;m.diffuse_color=(*color,1)
    p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=.65
    palette.append(m);return len(palette)-1
green=mat('LeafGreen',(.10,.34,.035));light=mat('FreshGreen',(.28,.56,.065));dark=mat('StemGreen',(.055,.20,.018));gold=mat('WheatGold',(.86,.49,.065));yellow=mat('CornYellow',(1,.66,.045));brown=mat('PotatoBrown',(.52,.29,.105));eyes=mat('PotatoEyes',(.24,.12,.045));orange=mat('CarrotOrange',(.95,.24,.025));pale=mat('CabbageGreen',(.48,.73,.19));red=mat('TomatoRed',(.76,.022,.015));berry=mat('StrawberryRed',(.64,.012,.027));white=mat('PetalWhite',(.95,.94,.82))

class Mesh:
    def __init__(self):self.v=[];self.f=[];self.m=[]
    def add(self,v,f,m):
        n=len(self.v);self.v.extend([tuple(p) for p in v]);self.f.extend([tuple(n+i for i in face) for face in f]);self.m.extend([m]*len(f))
    def blob(self,c,s,m,seg=10,rings=6):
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
        self.add(v,f,m)
    def grain(self,c,s,m):
        c=Vector(c);v=[c+Vector((s[0],0,0)),c-Vector((s[0],0,0)),c+Vector((0,s[1],0)),c-Vector((0,s[1],0)),c+Vector((0,0,s[2])),c-Vector((0,0,s[2]))]
        self.add(v,[(0,2,4),(2,1,4),(1,3,4),(3,0,4),(2,0,5),(1,2,5),(3,1,5),(0,3,5)],m)
    def rod(self,a,b,r,m):
        a,b=Vector(a),Vector(b);z=(b-a).normalized();x=z.cross(Vector((0,1,0)))
        if x.length<.01:x=z.cross(Vector((1,0,0)))
        x.normalize();y=z.cross(x);v=[p+r*(math.cos(i*math.tau/6)*x+math.sin(i*math.tau/6)*y) for p in [a,b] for i in range(6)]
        self.add(v,[tuple(range(5,-1,-1)),tuple(range(6,12))]+[(i,(i+1)%6,(i+1)%6+6,i+6) for i in range(6)],m)
    def leaf(self,a,b,width,m):
        a,b=Vector(a),Vector(b);direction=b-a;side=Vector((-direction.y,direction.x,0))
        if side.length<.001:side=Vector((1,0,0))
        side.normalize();mid=a+direction*.48;ridge=mid+Vector((0,0,width*.20))
        v=[a,mid-side*width*.50,b,mid+side*width*.50,ridge]
        self.add(v,[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],m)
    def emit(self,name,col):
        assert self.v and self.f,name
        data=bpy.data.meshes.new(name);data.from_pydata(self.v,[],self.f);data.update()
        for material in palette:data.materials.append(material)
        for face,index in zip(data.polygons,self.m):face.material_index=index
        bm=bmesh.new();bm.from_mesh(data);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(data);bm.free();data.update()
        obj=bpy.data.objects.new(name,data);col.objects.link(obj);return obj

def leaves(m,center,count,length,width,zrise=.09):
    c=Vector(center)
    for i in range(count):
        a=i*math.tau/count;m.leaf(c,c+Vector((math.cos(a)*length,math.sin(a)*length,zrise)),width,green if i%2 else light)

def tomato(m,c,r=.105):
    m.blob(c,(r,r,r*.88),red);top=Vector(c)+Vector((0,0,r*.84));leaves(m,top,5,r*.70,.035,.015)

def strawberry(m,c,scale=1):
    c=Vector(c);m.blob(c+Vector((0,0,.045*scale)),(.082*scale,.075*scale,.083*scale),berry)
    m.grain(c+Vector((0,0,-.022*scale)),(.055*scale,.052*scale,.080*scale),berry)
    for j,z in enumerate([-.005,.05]):
        for i in range(6):
            a=i*math.tau/6+j*.3;m.grain(c+Vector((.077*scale*math.cos(a),.070*scale*math.sin(a),z*scale)),(.004*scale,.004*scale,.007*scale),yellow)
    leaves(m,c+Vector((0,0,.126*scale)),5,.075*scale,.028*scale,0)

def cob(m,c,scale=1):
    c=Vector(c);m.blob(c+Vector((0,0,.125*scale)),(.060*scale,.060*scale,.15*scale),yellow,10,6)
    for j in range(7):
        for i in range(8):
            a=i*math.tau/8;m.grain(c+Vector((.058*scale*math.cos(a),.058*scale*math.sin(a),(.02+j*.034)*scale)),(.018*scale,.018*scale,.020*scale),yellow if (i+j)%3 else gold)
    for side in [-1,1]:m.leaf(c+Vector((0,0,-.025*scale)),c+Vector((side*.09*scale,.025*scale,.21*scale)),.065*scale,light)

collections=[];scenes=[]
for kind,korean in names:
    body,produce=Mesh(),Mesh();col=bpy.data.collections.new('Crop_'+kind)
    if kind=='Wheat':
        for i,(x,y,h) in enumerate([(-.15,0,.74),(-.07,.07,.89),(0,-.03,1.0),(.10,.05,.85),(.18,-.04,.72)]):
            body.rod((x*.5,y*.5,0),(x,y,h),.009,gold)
            body.leaf((x*.7,y*.7,h*.45),(x+.16,y+.03,h*.70),.04,light)
            for row in range(6):
                for side in [-1,1]:produce.grain((x+side*.025,y,h-.15+row*.029),(.025,.018,.028),gold if row%2 else yellow)
            produce.rod((x,y,h),(x+.035,y,h+.07),.0025,gold)
    elif kind=='Corn':
        body.rod((0,0,0),(0,0,1.18),.022,green)
        for i in range(7):
            a=i*2.4;z=.20+i*.12;body.leaf((0,0,z),(.34*math.cos(a),.34*math.sin(a),z+.15),.115,green if i%2 else light)
        cob(produce,(.075,-.055,.55),1);cob(produce,(-.07,.04,.80),.73)
        for i in range(5):
            a=i*math.tau/5;body.rod((0,0,1.08),(.10*math.cos(a),.10*math.sin(a),1.27),.004,gold)
    elif kind=='Potato':
        for i in range(3):
            a=i*math.tau/3;tip=Vector((.12*math.cos(a),.12*math.sin(a),.43+i*.025));body.rod((0,0,.01),tip,.012,dark)
            for j in range(3):
                c=tip*(.4+j*.23)
                for side in [-1,1]:body.leaf(c,c+Vector((side*.18,side*.035,.04)),.12,green if j%2 else light)
        for i,(x,y,z) in enumerate([(-.13,-.06,.055),(.12,-.10,.055),(.02,.10,.045)]):
            produce.blob((x,y,z),(.105,.078,.075),brown)
            for dx,dy in [(-.025,-.055),(.025,-.055),(.04,.01)]:produce.grain((x+dx,y+dy,z+.045),(.008,.006,.004),eyes)
        for i in range(5):
            a=i*math.tau/5;body.blob((.025*math.cos(a),.025*math.sin(a),.49),(.022,.022,.009),white,6,3)
        body.blob((0,0,.499),(.013,.013,.008),yellow,6,3)
    elif kind=='Carrot':
        for x,y in [(-.12,-.04),(.12,-.01),(0,.13)]:
            produce.grain((x,y,-.045),(.057,.057,.175),orange);produce.blob((x,y,.07),(.057,.057,.06),orange,10,5)
            for j in range(4):
                a=j*math.tau/4;end=Vector((x+.12*math.cos(a),y+.12*math.sin(a),.39+.04*(j%2)));base=Vector((x,y,.115));body.rod(base,end,.005,green)
                for t in [.4,.65,.85]:
                    c=base.lerp(end,t)
                    for side in [-1,1]:body.leaf(c,c+Vector((side*.07,side*.03,.045)),.035,light if j%2 else green)
    elif kind=='Cabbage':
        produce.blob((0,0,.20),(.20,.20,.175),pale,12,7)
        leaves(body,(0,0,.055),8,.36,.26,.055)
        for i in range(7):
            a=i*math.tau/7;radial=Vector((math.cos(a),math.sin(a),0));tangent=Vector((-math.sin(a),math.cos(a),0));v=[]
            for j in range(5):
                t=j/4;r=.07+.14*math.sin(math.pi*t);z=.05+.29*t;w=.11*math.sin(math.pi*t)
                for side in [-1,1]:v.append(radial*r+tangent*w*side+Vector((0,0,z)))
            produce.add(v,[(j*2,j*2+1,j*2+3,j*2+2) for j in range(4)],pale if i%2 else light)
    elif kind=='Tomato':
        body.rod((0,0,0),(0,0,.84),.017,dark)
        for i,(x,y,z) in enumerate([(-.20,-.02,.29),(.20,-.035,.48),(-.10,.05,.68)]):
            body.rod((0,0,z+.1),(x,y,z+.08),.008,green);tomato(produce,(x,y,z))
        for i in range(7):
            a=i*2.35;z=.20+i*.085;end=Vector((.28*math.cos(a),.28*math.sin(a),z+.05));body.rod((0,0,z),end,.006,green);leaves(body,end,3,.11,.075,.035)
    else:
        for i in range(3):
            a=i*math.tau/3;end=Vector((.14*math.cos(a),.14*math.sin(a),.30));body.rod((0,0,.015),end,.007,dark);leaves(body,end,3,.135,.11,.045)
        for i,(x,y,z) in enumerate([(-.19,-.14,.12),(.17,-.14,.12),(0,.12,.13)]):
            body.rod((0,0,.25),(x,y,z+.11),.005,green);strawberry(produce,(x,y,z),.80)
    body.emit('Plant_Body',col);produce.emit('Plant_Crop',col);col['crop']=korean;col['purpose']='Mature farm display; crop geometry kept separate for later harvesting'
    collections.append(col)

def instance(name,col,scene,position=(0,0,0)):
    obj=bpy.data.objects.new(name,None);obj.instance_type='COLLECTION';obj.instance_collection=col;obj.location=position;scene.collection.objects.link(obj);return obj

studio=bpy.data.collections.new('Preview_Studio')
floor_mat=bpy.data.materials.new('Crops_StudioFloor');floor_mat.use_nodes=True;next(n for n in floor_mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.32,.29,.23,1)
mesh=bpy.data.meshes.new('PreviewFloor');mesh.from_pydata([(-100,-100,-.20),(100,-100,-.20),(100,100,-.20),(-100,100,-.20)],[],[(0,1,2,3)]);mesh.update();obj=bpy.data.objects.new('Preview floor',mesh);obj.data.materials.append(floor_mat);studio.objects.link(obj)
assert 'AREA' in [x.identifier for x in bpy.types.Light.bl_rna.properties['type'].enum_items]
for name,pos,power,size in [('Key',(0,-4,8),1500,7),('Fill',(-5,2,5),900,5)]:
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.size=size;obj=bpy.data.objects.new(name,data);obj.location=pos;obj.rotation_euler=(Vector((0,0,.3))-obj.location).to_track_quat('-Z','Y').to_euler();studio.objects.link(obj)
world=bpy.data.worlds.new('Crops soft daylight');world.use_nodes=True;next(n for n in world.node_tree.nodes if n.type=='BACKGROUND').inputs['Strength'].default_value=.6
catalog.world=world;catalog.collection.children.link(studio)
font=bpy.data.fonts.load('C:/work/forest/Assets/Game/Resources/Fonts/NanumGothic-Regular.ttf')
font.pack()
for i,((kind,korean),col) in enumerate(zip(names,collections)):
    x=(i-1.5)*1.55 if i<4 else (i-5)*1.55;y=1.0 if i<4 else -1.1
    instance(korean,col,catalog,(x,y,0))
    text=bpy.data.curves.new('Label_'+kind,'FONT');text.body=korean;text.font=font;text.size=.23
    obj=bpy.data.objects.new('Label_'+kind,text);obj.location=(x-.22,y-.58,-.185);catalog.collection.objects.link(obj)
    source_scene=bpy.data.scenes.new(kind);source_scene.codex_unity_auto_export=False;source_scene.world=world;source_scene.collection.children.link(col);scenes.append(source_scene)

data=bpy.data.cameras.new('Overview camera');data.type='ORTHO';data.ortho_scale=6.9
camera=bpy.data.objects.new('Overview camera',data);camera.location=(0,-7,8.5);camera.rotation_euler=(Vector((0,0,.35))-camera.location).to_track_quat('-Z','Y').to_euler();catalog.collection.objects.link(camera);catalog.camera=camera
catalog.render.resolution_x=1800;catalog.render.resolution_y=1200;catalog.render.resolution_percentage=100;catalog.render.filepath=str(OUT/'Previews/Crops_Overview.png')
assert len(collections)==7 and all(len(c.objects)==2 for c in collections)
bpy.context.view_layer.update()
for area in bpy.context.screen.areas if bpy.context.screen else []:
    if area.type=='VIEW_3D':area.spaces.active.region_3d.view_rotation=camera.rotation_euler.to_quaternion();area.spaces.active.region_3d.view_location=(0,0,.2);area.spaces.active.region_3d.view_distance=9
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Source/Crops_7Types.blend'))
bpy.ops.render.render(write_still=True)
for kind,korean in names:
    bpy.ops.wm.open_mainfile(filepath=str(OUT/'Source/Crops_7Types.blend'),load_ui=False)
    source_scene=bpy.data.scenes[kind];col=bpy.data.collections['Crop_'+kind];bpy.context.window.scene=source_scene
    for obj in list(bpy.data.objects):
        if obj.name not in col.objects:bpy.data.objects.remove(obj,do_unlink=True)
    for scene in list(bpy.data.scenes):
        if scene!=source_scene:bpy.data.scenes.remove(scene)
    for collection in list(bpy.data.collections):
        if collection!=col:bpy.data.collections.remove(collection)
    assert len(source_scene.objects)==2
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/kind/(kind+'.blend')),copy=True)
(OUT/'README.md').write_text('# 농장 표시용 작물 7종\n\n밀·옥수수·감자·당근·양배추·토마토·딸기의 성숙한 작물 모델입니다. 참고 사진의 대표 형태와 색만 단순하게 표현했습니다.\n\n- 전체 원본: Source/Crops_7Types.blend\n- 개별 원본: 각 작물 폴더의 동일 이름 .blend\n- Plant_Body: 줄기와 잎 / Plant_Crop: 수확할 부분\n- 미리보기: Previews/Crops_Overview.png\n- 나중에 일괄 전달할 Blender 모델입니다. Unity 적용·수확 코드·인벤토리 아이콘은 만들지 않았습니다.\n',encoding='utf-8')
print('Saved 7 simple farm-display crop models with separate body/crop meshes. No Unity changes or exports.')
