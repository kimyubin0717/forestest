start(33,'FirewoodStack','쪼갠 장작 더미','Nature')
for row,count in [(0,4),(1,3),(2,2)]:
    for i in range(count):
        x=(i-(count-1)/2)*.19;y=.02+row*.13;length=.55;radius=.11
        profile=[(radius*math.cos(j*math.pi/6),radius*math.sin(j*math.pi/6)) for j in range(7)]
        verts=[(x+xx,y+yy,z) for z in [-length/2,length/2] for xx,yy in profile]
        faces=[tuple(range(6,-1,-1)),tuple(range(7,14))]+[(j,j+1,j+8,j+7) for j in range(6)]+[(6,0,7,13)]
        o=mesh_obj('Split firewood',verts,faces,'bark');o.data.materials.append(M['light'])
        for j in [0,1,len(faces)-1]:o.data.polygons[j].material_index=1
tube('Firewood binding',[(-.37,.03,-.06),(-.37,.37,-.06),(.37,.37,-.06),(.37,.03,-.06)],.012,'rope')
done()

start(34,'LogPile','통나무 더미','Nature')
for row,count in [(0,3),(1,2),(2,1)]:
    for i in range(count):
        x=(i-(count-1)/2)*.28;y=.14+row*.235
        log('Stored log',(x,y,-.80),(x,y,.80),.135)
done()

start(35,'TreeStump','잘린 나무 그루터기','Nature')
rod('Stump trunk',(0,.04,0),(0,.47,0),.34,.27,'bark',14)
rod('Fresh cross section',(0,.465,0),(0,.48,0),.255,.255,'light',14)
for r in [.07,.14,.21]:ring('Growth ring',(0,.482,0),r,.0035,'wood',segments=20)
for i in range(6):
    a=i*math.tau/6;rod('Flared root',(.49*math.cos(a),.045,.49*math.sin(a)),(.18*math.cos(a),.23,.18*math.sin(a)),.08,.105,'bark',7)
done()

start(36,'FallenLog','이끼 낀 쓰러진 나무','Nature')
log('Fallen trunk',(0,.24,-1.02),(.06,.27,1.02),.22)
log('Snapped branch',(.02,.28,.16),(.42,.46,.33),.07)
for x,z in [(-.05,-.36),(.08,.23),(-.04,.64)]:ball('Soft moss',(x,.44,z),(.13,.045,.26),'leafdark',True)
done()

start(37,'RockCluster','숲 바위 무리','Nature')
rock('Large boulder',(-.18,.40,.06),(.57,.48,.46),'stone',71)
rock('Pale boulder',(.43,.23,.17),(.33,.28,.35),'stonelight',72)
rock('Low stone',(-.12,.12,-.42),(.32,.17,.25),'stone',73)
done()

def ore_rock(material,seed):
    core=rock('Veined ore core',(0,.36,0),(.55,.44,.48),'stone',seed);core.data.materials.append(M[material])
    for p in core.data.polygons:
        c=p.center
        if math.sin(c.x*13+c.z*7)+math.cos(c.y*11-c.z*5)>.55:p.material_index=1
    for i,(x,z) in enumerate([(-.39,-.28),(.38,.21),(.19,-.39)]):rock('Ore fragment',(x,.10,z),(.18,.16,.16),material,seed+i+1)

start(38,'CopperOre','구리 광맥 바위','Nature')
ore_rock('copper',82)
done()

start(39,'IronOre','철 광맥 바위','Nature')
ore_rock('iron',91)
done()

M['crystallight']=mat('CrystalLight',(.33,.67,.61),.25,.2)
start(40,'CrystalCluster','청록 수정 군집','Nature')
rock('Crystal matrix',(0,.09,0),(.38,.13,.32),'stone',101)
for i,(x,z,h,r) in enumerate([(-.16,.04,.52,.09),(.06,.06,.78,.11),(.20,-.10,.40,.075),(-.05,-.18,.34,.07),(.08,.22,.44,.08)]):
    a=(x,.10,z);b=(x+.05,h*.80,z+.025);tip=(x+.065,h,z+.03)
    body=rod('Hex crystal',a,b,r,r*.88,'crystal',6);spike=rod('Crystal point',b,tip,r*.88,0,'crystal',6)
    for o in [body,spike]:
        o.data.materials.append(M['crystallight'])
        for f in o.data.polygons:f.use_smooth=False;f.material_index=1 if f.index%3==0 else 0
done()

def beam(name,a,b,width=.07,height=.09,material='wood'):
    d=P(b)-P(a);center=(Vector(a)+Vector(b))/2
    o=box(name,center,(d.length,height,width),material,.007)
    o.rotation_mode='QUATERNION';o.rotation_quaternion=d.to_track_quat('X','Z');return o
def fence_post(x,z):
    box('Fence post',(x,.53,z),(.12,1.06,.12),'dark',.015)
    rod('Post cap',(x,1.06,z),(x,1.15,z),.10,.045,'wood',4)
def fence_rails(a,b):
    for y in [.40,.81]:beam('Fence rail',(a[0],y,a[1]),(b[0],y,b[1]),.065,.11,'wood')

start(41,'FenceStraight','직선 목책','Routes','mesh')
for x in [-1,1]:fence_post(x,0)
fence_rails((-1,0),(1,0))
done()

start(42,'FenceCorner','모서리 목책','Routes','mesh')
for x,z in [(-1,0),(0,0),(0,1)]:fence_post(x,z)
fence_rails((-1,0),(0,0));fence_rails((0,0),(0,1))
done()

start(43,'FenceGate','힌지 분리형 목책 문','Routes','mesh')
CURRENT['hingePart']='GateLeaf';CURRENT['hingeAxis']='Y'
for x in [-.85,.85]:fence_post(x,0)
for y in [.28,.79]:rod('Hinge pin',(-.80,y-.06,0),(-.80,y+.06,0),.022,.022,'iron')
group('GateLeaf')
for i in range(8):box('Gate picket',(-.66+i*.19,.55,0),(.15,.88,.055),'wood',.012)
for y in [.29,.77]:box('Gate crossbar',(0,y,-.055),(1.50,.095,.055),'dark')
beam('Gate diagonal',(-.69,.29,-.089),(.68,.79,-.089),.035,.075,'dark')
ring('Gate pull',(.57,.58,-.10),.045,.008,'iron',axis=(0,0,1),segments=16)
done(hinge=(-.77,0,0))

start(44,'DirectionSign','두 방향 나무 표지판','Routes','mesh')
box('Sign post',(0,.86,0),(.11,1.72,.11),'dark')
for y,sign in [(1.47,1),(1.15,-1)]:
    profile=[(-.51,-.105),(.30,-.105),(.52,0),(.30,.105),(-.51,.105)]
    verts=[(sign*x,y+yy,z) for z in [-.045,.035] for x,yy in profile]
    mesh_obj('Arrow board',verts,[(0,4,3,2,1),(5,6,7,8,9)]+[(j,(j+1)%5,(j+1)%5+5,j+5) for j in range(5)],'wood')
    mesh_obj('Painted arrow',[(sign*x,y+yy,-.047) for x,yy in [(-.22,-.025),(.12,-.025),(.12,-.06),(.24,0),(.12,.06),(.12,.025),(-.22,.025)]],[tuple(range(7))],'cream')
    for x in [-.30,.17]:ball('Sign nail',(sign*x,y,-.052),(.009,.009,.004),'iron',True)
done()

start(45,'FernPatch','고사리 군락','Nature','none')
for i in range(8):
    a=i*math.tau/8;length=.38+(i%3)*.05
    def frond(t):return Vector((math.cos(a)*length*t,.29*math.sin(t*math.pi*.85),math.sin(a)*length*t))
    tube('Fern stem',[frond(j/7) for j in range(8)],.004,'leafdark',6)
    for j in range(2,7):
        t=j/7;origin=frond(t);spread=.14*(1-t*.82)
        for side in [-1,1]:
            end=origin+Vector((math.cos(a+side*1.1)*spread,.015,math.sin(a+side*1.1)*spread))
            leaf('Fern leaflet',origin,end,spread*.24,'leaflight' if i%2 else 'leaf')
done()

start(46,'Bush','둥근 숲 관목','Nature')
for i in range(6):
    a=i*math.tau/6;rod('Bush branch',(0,0,0),(.24*math.cos(a),.38,.24*math.sin(a)),.016,.008,'bark',6)
    ball('Bush leaf mass',(.22*math.cos(a),.31+(i%2)*.13,.22*math.sin(a)),(.27,.25,.26),'leafdark' if i%3==0 else 'leaf',True)
ball('Bush crown',(0,.53,0),(.28,.26,.27),'leaflight',True)
for i in range(4):ball('Wild berry',(.12*math.cos(i*1.8),.57,.23*math.sin(i*1.8)),(.027,.027,.027),'red',True)
done()

start(47,'MushroomPatch','버섯 군락','Nature','none')
for i,(x,z,h,r) in enumerate([(-.19,.08,.23,.14),(.13,.10,.30,.17),(.02,-.19,.16,.10),(.34,-.12,.13,.08),(-.35,-.10,.11,.075)]):
    rod('Mushroom stem',(x,0,z),(x,h,z),r*.20,r*.15,'cream',10)
    verts=[(x,h+r*.6,z)]
    for j in range(1,5):
        a=j*math.pi/8
        for k in range(12):
            b=k*math.tau/12;verts.append((x+r*math.sin(a)*math.cos(b),h+r*.6*math.cos(a),z+r*math.sin(a)*math.sin(b)))
    faces=[(0,1+k,1+(k+1)%12) for k in range(12)]
    for j in range(3):
        for k in range(12):
            a=1+j*12+k;b=1+j*12+(k+1)%12;faces.append((a,b,b+12,a+12))
    faces.append(tuple(range(48,36,-1)))
    cap=mesh_obj('Mushroom cap',verts,faces,'red' if i%2==0 else 'orange');cap.data.materials.append(M['cream']);cap.data.polygons[-1].material_index=1
    for j in range(4):
        a=j*math.tau/4;rr=r*.40
        ball('Cap speckle',(x+rr*math.cos(a),h+r*.6*math.sqrt(1-.4**2)+.004,z+rr*math.sin(a)),(r*.11,.006,r*.11),'cream',True)
done()

start(48,'Sapling','어린 활엽수','Nature')
rod('Young trunk',(0,0,0),(.035,1.17,.02),.035,.011,'bark',10)
for i,(x,y,z) in enumerate([(-.20,.62,.06),(.22,.78,-.06),(-.12,.96,-.15),(.15,1.02,.15)]):
    rod('Sapling branch',(.02,y-.20,0),(x,y,z),.014,.006,'bark',7)
    ball('Sapling leaves',(x,y,z),(.22,.21,.20),'leaflight' if i%2 else 'leaf',True)
ball('Sapling crown',(.035,1.24,.02),(.24,.29,.23),'leaflight',True)
done()

start(49,'StonePathModule','징검돌 길 모듈','Routes','mesh')
for i,(x,z) in enumerate([(-.29,-.62),(.29,-.55),(0,0),(-.29,.61),(.29,.68)]):rock('Path flagstone',(x,.055,z),(.30,.065,.28),'stonelight' if i%2 else 'stone',121+i)
done()

start(50,'Footbridge','목제 보행 다리','Routes','mesh')
for x in [-.76,.76]:beam('Long bridge bearer',(x,.08,-1.57),(x,.08,1.57),.13,.14,'dark')
for i in range(14):
    z=-1.50+i*3/13;y=.10+.16*(1-(z/1.5)**2);slope=-.32*z/(1.5**2)
    box('Bridge deck plank',(0,y,z),(1.76,.075,.212),'light' if i%4==0 else 'wood',.013,rot=(-math.degrees(math.atan(slope)),0,0))
for x in [-.87,.87]:
    for z in [-1.35,0,1.35]:
        box('Bridge post',(x,.56,z),(.085,1.05,.085),'dark')
        ball('Post bolt',(x,.81,z-.048),(.014,.014,.007),'iron',True)
    for za,zb in [(-1.35,0),(0,1.35)]:
        beam('Bridge handrail',(x,1.07,za),(x,1.07,zb),.075,.085,'wood')
        beam('Bridge lower rail',(x,.64,za),(x,.64,zb),.045,.06,'wood')
for z in [-.85,0,.85]:box('Bridge sleeper',(0,.105,z),(1.65,.14,.12),'dark')
done()
