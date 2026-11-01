start(1,'ClosedCrate','닫힌 나무 상자','Storage')
crate();box('Diagonal shipping brace',(0,.34,-.355),(.70,.075,.035),'dark',.006,rot=(0,0,37));done()

start(2,'OpenCrate','열린 나무 상자','Storage','mesh')
crate(size=(.82,.56,.62),open_top=True);done()

start(3,'Barrel','목제 저장통','Storage')
barrel();rod('Lid bung',(.10,.90,.05),(.10,.925,.05),.035,.035,'dark');done()

start(4,'Bucket','물동이','Storage','mesh')
for i in range(14):
    a=i*math.tau/14;b=(i+1)*math.tau/14
    mesh_obj('Bucket stave',[(.18*math.cos(a),.02,.18*math.sin(a)),(.18*math.cos(b),.02,.18*math.sin(b)),(.24*math.cos(b),.45,.24*math.sin(b)),(.24*math.cos(a),.45,.24*math.sin(a))],[(0,1,2,3)],'wood' if i%3 else 'light')
rod('Bucket bottom',(0,0,0),(0,.025,0),.18,.18,'dark',14)
for y,r in [(.07,.193),(.41,.238)]:ring('Bucket band',(0,y,0),r,.015,'iron')
tube('Swing handle',[(.24*math.cos(a),.45+.32*math.sin(a),0) for a in [j*math.pi/12 for j in range(13)]],.014,'iron')
rod('Handle grip',(-.08,.77,0),(.08,.77,0),.026,.026,'dark');done()

start(5,'WickerBasket','수확 바구니','Storage','mesh')
rod('Basket bottom',(0,0,0),(0,.035,0),.21,.21,'rope',18)
for i in range(20):
    a=i*math.tau/20;tube('Basket upright',[(r*math.cos(a),y,r*math.sin(a)) for y,r in [(0,.21),(.13,.25),(.28,.29),(.39,.30)]],.012,'rope')
for y,r in [(.06,.23),(.13,.25),(.20,.27),(.28,.29),(.36,.30),(.40,.30)]:ring('Woven horizontal',(0,y,0),r,.012,'light' if y==.4 else 'rope',segments=24)
tube('Basket arch',[(.30*math.cos(j*math.pi/12),.40+.31*math.sin(j*math.pi/12),0) for j in range(13)],.025,'rope');done()

start(6,'SupplySack','묶은 자루','Storage')
ball('Canvas sack',(0,.30,0),(.29,.32,.235),'cloth',True)
rod('Gathered neck',(0,.50,0),(0,.66,0),.13,.065,'cloth',12)
for y in [.61,.64]:ring('Tied rope',(0,y,0),.077,.009,'rope')
for s in [-1,1]:tube('Bow tail',[(0,.625,-.075),(s*.12,.65,-.085),(s*.13,.57,-.07),(0,.625,-.075)],.009,'rope')
box('Shipping patch',(0,.31,-.238),(.17,.13,.012),'cream',.012);done()

start(7,'WoodenChest','뚜껑 분리형 보관함','Storage','mesh')
CURRENT['hingePart']='Lid';CURRENT['hingeAxis']='X'
crate(size=(.92,.46,.60),open_top=True)
for x in [-.33,.33]:box('Chest strap',(x,.23,-.333),(.06,.42,.02),'iron',.005)
box('Latch plate',(0,.38,-.34),(.12,.13,.025),'iron',.006)
group('Lid')
profile=[(.30*math.cos(j*math.pi/8),.46+.25*math.sin(j*math.pi/8)) for j in range(9)]
for j in range(8):
    z1,y1=profile[j];z2,y2=profile[j+1]
    mesh_obj('Curved lid plank',[(-.46,y1,z1),(.46,y1,z1),(.46,y2,z2),(-.46,y2,z2)],[(0,1,2,3)],'wood' if j%2 else 'light')
for x in [-.46,.46]:mesh_obj('Lid end',[(x,y,z) for z,y in profile], [tuple(range(9))],'wood')
for x in [-.33,.33]:tube('Lid band',[(x,y+.012,z) for z,y in profile],.018,'iron')
box('Latch tongue',(0,.48,-.323),(.05,.14,.025),'iron',.004);done(hinge=(0,.46,.30))

start(8,'SupplyBackpack','탐험 배낭','Storage')
box('Canvas main bag',(0,.37,0),(.48,.64,.28),'teal',.105)
box('Front pouch',(0,.24,-.18),(.34,.25,.13),'cloth',.045)
box('Top flap',(0,.63,-.025),(.50,.12,.33),'teal',.05)
for x in [-.14,.14]:
    box('Leather strap',(x,.43,-.18),(.045,.46,.024),'dark',.004)
    box('Buckle',(x,.43,-.203),(.070,.065,.016),'copper',.008)
    tube('Shoulder loop',[(x,.61,.12),(x,.59,.28),(x,.17,.25),(x,.12,.12)],.025,'dark')
rod('Bedroll',(-.30,.78,0),(.30,.78,0),.085,.085,'cream',16)
for x in [-.18,.18]:ring('Bedroll binding',(x,.78,0),.089,.009,'dark',axis=(1,0,0))
tube('Carry loop',[(-.07,.66,.08),(-.07,.76,.08),(.07,.76,.08),(.07,.66,.08)],.014,'dark');done()

start(9,'Workbench','목공 작업대','Workshop','mesh')
for x in [-.66,.66]:
    for z in [-.29,.29]:box('Bench leg',(x,.415,z),(.11,.83,.11),'dark')
for z in [-.31,-.105,.105,.31]:box('Heavy top plank',(0,.87,z),(1.70,.10,.20),'light',.018)
for z in [-.27,0,.27]:box('Lower shelf plank',(0,.24,z),(1.42,.055,.25),'wood')
box('Bench apron',(0,.73,-.34),(1.50,.14,.06),'wood')
box('Vice body',(-.59,.96,-.21),(.22,.16,.19),'iron')
rod('Vice screw',(-.59,.94,-.45),(-.59,.94,-.20),.025,.025,'steel')
rod('Vice handle',(-.59,.85,-.46),(-.59,1.04,-.46),.014,.014,'dark')
rod('Hammer handle',(.35,.94,-.20),(.35,.94,.17),.019,.019,'dark');box('Hammer head',(.35,.98,.18),(.20,.075,.08),'iron')
box('Work offcut',(.05,.96,.07),(.31,.06,.15),'wood',.009,rot=(0,12,0));done()

start(10,'Sawhorse','톱질 받침대','Workshop','mesh')
box('Top beam',(0,.79,0),(1.25,.13,.16),'light',.02)
for x in [-.43,.43]:
    for s in [-1,1]:box('Splayed leg',(x,.39,s*.20),(.10,.83,.10),'wood',.01,rot=(s*20,0,0))
for z in [-.27,.27]:box('Cross stretcher',(0,.25,z),(1.02,.07,.07),'dark')
for x in [-.43,.43]:ball('Bolt',(x,.72,-.09),(.018,.018,.008),'iron')
done()

start(11,'ToolRack','벽면 도구 거치대','Workshop','mesh')
for x in [-.64,.64]:
    box('Rack post',(x,.95,0),(.10,1.90,.11),'dark');box('Rack foot',(x,.045,0),(.28,.09,.60),'wood')
for y in [.45,1.12,1.72]:box('Back slat',(0,y,.03),(1.42,.12,.07),'wood')
for x in [-.40,0,.40]:
    rod('Tool handle',(x,.54,-.08),(x,1.60,-.08),.022,.022,'light')
    rod('Tool hook',(x,1.31,-.015),(x,1.31,-.14),.012,.012,'iron')
box('Rack axe blade',(-.30,1.57,-.08),(.25,.22,.055),'iron',.014)
box('Rack pick head',(0,1.59,-.08),(.33,.065,.075),'steel',.014)
mesh_obj('Rack spade',[(.29,.63,-.08),(.51,.63,-.08),(.51,.39,-.08),(.40,.30,-.08),(.29,.39,-.08)],[(0,1,2,3,4)],'iron');done()

start(12,'StorageShelf','작업장 선반','Workshop','mesh')
for x in [-.64,.64]:
    for z in [-.25,.25]:box('Shelf upright',(x,.79,z),(.075,1.58,.075),'dark')
for y in [.10,.73,1.40]:
    for z in [-.18,.18]:box('Shelf board',(0,y,z),(1.40,.065,.35),'wood')
crate(p=(-.32,.14,0),size=(.48,.36,.40),open_top=True)
rod('Canvas roll',(.14,.85,-.08),(.51,.85,-.08),.09,.09,'cream')
box('Folded cloth',(.31,1.49,0),(.42,.10,.40),'teal',.025)
box('Shelf rear brace',(0,.76,.29),(.07,1.55,.04),'wood',.008,rot=(0,0,36));done()

start(13,'HandCart','목제 손수레','Workshop','mesh')
crate(p=(0,.41,0),size=(1.02,.51,1.36),open_top=True)
rod('Cart axle',(-.79,.34,.13),(.79,.34,.13),.045,.045,'iron')
for x in [-.67,.67]:wheel((x,.34,.13),.32)
for x in [-.43,.43]:
    rod('Pulling shaft',(x,.44,-.55),(x,.63,-1.65),.035,.028,'wood')
    rod('Shaft grip',(x,.63,-1.65),(x,.65,-1.87),.038,.038,'dark')
box('Tail brace',(0,.39,.64),(1.06,.10,.10),'dark');done()

start(14,'Wheelbarrow','외바퀴 수레','Workshop','mesh')
wheel((0,.28,.68),.27)
for x in [-.34,.34]:
    rod('Barrow frame',(x,.39,.68),(x,.58,-1.22),.028,.028,'iron')
    rod('Rear stand',(x,.04,-.42),(x,.57,-.42),.028,.028,'iron')
    rod('Wooden grip',(x,.58,-1.22),(x,.60,-1.44),.04,.04,'dark')
box('Barrow bottom',(0,.56,.03),(.62,.055,.86),'teal')
for x in [-.40,.40]:box('Side panel',(x,.72,.03),(.045,.35,1.02),'teal',.018,rot=(0,0,18 if x<0 else -18))
for z in [-.49,.55]:box('End panel',(0,.72,z),(.77,.35,.045),'teal',.018,rot=(-15 if z<0 else 15,0,0))
for x in [-.43,.43]:rod('Rim rail',(x,.91,-.47),(x,.91,.52),.018,.018,'iron')
done()

start(15,'OreCart','광산 운반 수레','Workshop','mesh')
box('Cart frame',(0,.34,0),(1.12,.12,1.42),'iron')
for x in [-.58,.58]:
    for z in [-.48,.48]:wheel((x,.20,z),.18,False)
box('Cart floor',(0,.44,0),(.92,.08,1.20),'iron')
for x in [-.52,.52]:box('Mine side',(x,.73,0),(.07,.54,1.30),'teal',.018,rot=(0,0,10 if x<0 else -10))
for z in [-.64,.64]:box('Mine end',(0,.73,z),(1.08,.54,.07),'teal',.018,rot=(-8 if z<0 else 8,0,0))
for x in [-.56,.56]:
    for z in [-.55,-.18,.18,.55]:ball('Cart rivet',(x,.77,z),(.012,.018,.018),'steel')
for i in range(7):rock('Loose ore',((i%3-1)*.24,.87+(i//3)*.08,(i//3-1)*.27),(.22,.15,.22),'stone',i+10)
rod('Tow pin',(0,.34,-.73),(0,.34,-.93),.04,.04,'iron');done()

start(16,'LumberPallet','목재 팔레트','Workshop')
for x in [-.57,0,.57]:box('Pallet runner',(x,.08,0),(.14,.16,1.10),'dark')
for z in [-.46,-.23,0,.23,.46]:box('Pallet slat',(0,.185,z),(1.45,.06,.19),'wood')
for level in range(3):
    for x in [-.39,0,.39]:box('Milled timber',(x,.29+level*.16,0),(.32,.14,1.65),'light' if level%2 else 'wood',.015)
for z in [-.46,.46]:
    box('Steel top strap',(0,.69,z),(1.15,.025,.045),'iron',.003)
    for x in [-.58,.58]:box('Steel side strap',(x,.45,z),(.025,.48,.045),'iron',.003)
done()
