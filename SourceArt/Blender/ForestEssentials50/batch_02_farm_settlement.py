def sprout(p,height=.22):
    x,y,z=p;rod('Sprout stem',(x,y,z),(x,y+height,z),.007,.004,'leaf',6)
    for s in [-1,1]:leaf('Seedling leaf',(x,y+height*.4,z),(x+s*height*.65,y+height*.85,z+.025),height*.26,'leaflight')

start(17,'WateringCan','물뿌리개','Farm')
rod('Can body',(0,.02,0),(0,.42,0),.22,.21,'teal',20)
for y in [.025,.415]:ring('Rolled rim',(0,y,0),.22,.014,'iron')
rod('Pouring spout',(.16,.16,0),(.51,.39,0),.037,.047,'teal')
rod('Sprinkler rose',(.50,.38,0),(.59,.44,0),.075,.08,'iron',16)
for i in range(7):
    a=i*math.tau/7;ball('Rose hole',(.602,.443+.047*math.cos(a),.047*math.sin(a)),(.003,.006,.006),'dark')
tube('Rear handle',[(-.19,.34,0),(-.38,.38,0),(-.40,.12,0),(-.20,.08,0)],.024,'iron')
tube('Top handle',[(-.08,.42,-.09),(-.08,.61,-.09),(.08,.61,-.09),(.08,.42,-.09)],.018,'iron')
rod('Filling opening',(-.07,.42,.06),(-.07,.428,.06),.065,.065,'dark',16)
done()

start(18,'Scarecrow','허수아비','Farm')
rod('Main pole',(0,0,0),(0,1.88,0),.04,.03,'dark')
rod('Cross pole',(-.66,1.37,0),(.66,1.37,0),.028,.028,'wood')
box('Canvas shirt',(0,1.18,0),(.37,.49,.17),'teal',.04)
for s in [-1,1]:
    rod('Shirt sleeve',(s*.12,1.40,0),(s*.54,1.34,0),.09,.065,'teal')
    for j in range(5):rod('Straw hand',(s*.52,1.34,0),(s*(.64+j*.012),1.31+(j-2)*.018,(j-2)*.013),.006,.002,'yellow',6)
    mesh_obj('Ragged hem',[(s*.18,.99,-.09),(s*.04,.99,-.09),(s*.16,.87,-.10)],[(0,1,2)],'teal')
ball('Stuffed head',(0,1.64,0),(.15,.17,.13),'cloth')
rod('Straw hat brim',(0,1.78,0),(0,1.81,0),.25,.25,'rope',20)
rod('Straw hat crown',(0,1.80,0),(0,1.96,0),.15,.11,'rope',16)
ring('Hat ribbon',(0,1.83,0),.149,.015,'red')
for x in [-.052,.052]:ball('Button eye',(x,1.67,-.123),(.013,.015,.006),'iron')
tube('Stitched smile',[(-.05,1.57,-.12),(0,1.55,-.132),(.05,1.57,-.12)],.004,'dark',6)
rod('Neck scarf',(0,1.45,0),(0,1.49,0),.10,.10,'red')
leaf('Scarf tail',(.04,1.47,-.11),(.21,1.29,-.12),.045,'red')
done()

start(19,'CompostBin','퇴비 상자','Farm','mesh')
crate(size=(1.10,.69,1.00),open_top=True)
for i in range(6):ball('Compost mound',((i%3-1)*.24,.54+(i//3)*.06,(i//3-.5)*.32),(.24,.14,.25),'soil',True)
for i in range(5):leaf('Compost leaf',(-.30+i*.14,.64,-.1),(-.2+i*.13,.65,.16),.045,'leafdark')
rod('Fork shaft',(.46,.34,.37),(.62,1.25,.42),.018,.018,'light')
box('Fork shoulder',(.43,.25,.36),(.20,.035,.035),'iron')
for x in [.35,.43,.51]:rod('Fork tine',(x,.25,.36),(x,.08,.36),.009,.007,'iron',6)
done()

start(20,'RaisedBed','모종 텃밭','Farm','mesh')
box('Planting soil',(0,.15,0),(1.12,.20,1.72),'soil',.025)
for x in [-.62,.62]:box('Bed side',(x,.14,0),(.10,.28,1.90),'wood')
for z in [-.90,.90]:box('Bed end',(0,.14,z),(1.34,.28,.10),'wood')
for x in [-.62,.62]:
    for z in [-.90,.90]:box('Bed corner stake',(x,.18,z),(.13,.36,.13),'dark')
for x in [-.28,.28]:
    for z in [-.57,0,.57]:sprout((x,.25,z),.21)
done()

start(21,'PlanterPots','정원 화분 세트','Farm','mesh')
for i,(x,z,r,h) in enumerate([(-.28,.04,.18,.30),(.18,.15,.14,.24),(.17,-.22,.12,.19)]):
    rod('Clay pot',(x,0,z),(x,h,z),r*.72,r,'orange',16)
    ring('Pot lip',(x,h,z),r,.018,'orange')
    rod('Pot soil',(x,h-.01,z),(x,h-.002,z),r*.87,r*.87,'soil',16)
    for j in range(3):
        a=j*math.tau/3;leaf('Pot foliage',(x,h,z),(x+math.cos(a)*r*1.2,h+r*.9,z+math.sin(a)*r*1.2),r*.35,'leaflight' if i%2 else 'leaf')
done()

start(22,'ProduceStall','농산물 판매대','Farm','mesh')
for x in [-.68,.68]:
    for z in [-.28,.28]:box('Market leg',(x,.35,z),(.09,.70,.09),'dark')
box('Stall worktop',(0,.73,0),(1.72,.09,.78),'light')
for x in [-.74,-.49,-.24,.01,.26,.51,.76]:box('Front stall plank',(x,.42,-.31),(.23,.54,.045),'wood')
for i,x in enumerate([-.53,0,.53]):
    crate((x,.79,0),(.45,.22,.54),True)
    for j in range(6):
        p=(x+(j%2-.5)*.16,1.01+(j//4)*.06,(j//2-1)*.15)
        if i==0:
            ball('Tomato harvest',p,(.073,.068,.073),'red');leaf('Tomato leaf',(p[0],p[1]+.065,p[2]),(p[0]+.07,p[1]+.08,p[2]+.015),.024,'leaf')
        elif i==1:
            ball('Pumpkin harvest',p,(.078,.065,.078),'orange');rod('Pumpkin stalk',(p[0],p[1]+.06,p[2]),(p[0],p[1]+.10,p[2]),.009,.006,'dark',6)
        else:
            ball('Corn harvest',p,(.042,.105,.043),'yellow');leaf('Corn husk',(p[0],p[1]-.08,p[2]),(p[0]+.06,p[1]+.06,p[2]+.025),.025,'leaflight')
box('Price placard',(0,.49,-.35),(.39,.23,.025),'teal')
for x in [-.10,0,.10]:box('Chalk price strokes',(x,.49,-.367),(.018,.09,.003),'cream',0)
done()

start(23,'SeedlingTray','육묘 트레이','Farm','mesh')
box('Tray bottom',(0,.025,0),(.70,.05,.47),'dark')
for x in [-.35,.35]:box('Tray side',(x,.09,0),(.025,.16,.49),'wood',.004)
for z in [-.24,.24]:box('Tray end',(0,.09,z),(.72,.16,.025),'wood',.004)
for x in [-.23,0,.23]:
    for z in [-.12,.12]:
        rod('Seed pot',(x,.04,z),(x,.17,z),.065,.085,'rope',10)
        rod('Seed soil',(x,.16,z),(x,.169,z),.073,.073,'soil',10)
        sprout((x,.17,z),.13)
done()

start(24,'HayBale','건초 더미','Farm')
box('Hay block',(0,.31,0),(1.12,.62,.70),'yellow',.09)
for x in [-.40,-.20,0,.20,.40]:
    tube('Hay strands',[(x,.13,-.355),(x+.015,.32,-.363),(x-.012,.50,-.35)],.005,'rope',6)
for x in [-.35,.35]:tube('Bale ties',[(x,.02,-.36),(x,.63,-.36),(x,.63,.36),(x,.02,.36),(x,.02,-.36)],.014,'dark')
done()

start(25,'Well','지붕 달린 우물','Settlement','mesh')
for level in range(3):
    for k in range(12):
        a=(k+level*.5)*math.tau/12
        box('Masonry block',(.61*math.sin(a),.10+level*.19,.61*math.cos(a)),(.31,.18,.21),'stonelight' if (k+level)%3 else 'stone',.025,rot=(0,math.degrees(a),0))
rod('Dark well water',(0,.14,0),(0,.15,0),.49,.49,'teal',24)
for x in [-.76,.76]:box('Well roof post',(x,1.10,0),(.12,2.20,.12),'dark')
rod('Windlass',(-.87,1.47,0),(.87,1.47,0),.055,.055,'wood',16)
for x in [-.075,-.025,.025,.075]:ring('Rope spool',(x,1.47,0),.063,.013,'rope',axis=(1,0,0))
rod('Well rope',(0,1.43,-.02),(0,.32,-.02),.012,.012,'rope',8)
rod('Well bucket',(0,.24,-.02),(0,.44,-.02),.12,.15,'wood',12)
ring('Bucket band',(0,.40,-.02),.145,.01,'iron')
rod('Crank arm',(.91,1.47,0),(.91,1.28,0),.02,.02,'iron')
rod('Crank handle',(.91,1.28,0),(1.10,1.28,0),.025,.025,'dark')
for sign in [-1,1]:
    for i in range(8):box('Roof plank',(-.84+i*.24,2.12,sign*.32),(.232,.065,.78),'wood' if i%3 else 'light',.012,rot=(sign*25,0,0))
box('Roof ridge',(0,2.29,0),(2.02,.10,.10),'dark')
done()

start(26,'Lantern','작업용 랜턴','Settlement')
box('Lantern base',(0,.045,0),(.24,.065,.24),'iron',.018)
box('Warm lantern core',(0,.22,0),(.145,.25,.145),'glow',.025)
for x in [-.092,.092]:
    for z in [-.092,.092]:rod('Lantern frame',(x,.06,z),(x,.38,z),.012,.012,'iron',8)
rod('Pitched lantern cap',(0,.37,0),(0,.45,0),.19,.075,'iron',4)
ring('Carry ring',(0,.53,0),.075,.012,'iron',axis=(0,0,1),segments=18)
done()

start(27,'Campfire','돌 화덕과 장작불','Settlement','mesh')
for i in range(9):
    a=i*math.tau/9;rock('Fire ring stone',(.44*math.cos(a),.09,.44*math.sin(a)),(.15,.10,.13),'stone',i+30)
log('Crossed log A',(-.30,.10,-.08),(.30,.10,.08),.08)
log('Crossed log B',(-.08,.16,.30),(.08,.16,-.30),.075)
for x,z,h in [(-.08,0,.37),(.09,.06,.43),(0,-.10,.30)]:
    rod('Fire tongue',(x,.16,z),(x+.035,h,z+.02),.10,0,'orange',7)
    rod('Yellow flame',(x,.17,z-.02),(x+.02,h*.83,z),.065,0,'glow',7)
done()

start(28,'Bench','나무 벤치','Settlement','mesh')
for x in [-.61,.61]:
    for z in [-.17,.17]:box('Bench foot',(x,.23,z),(.10,.46,.10),'dark')
for z in [-.15,0,.15]:box('Seat slat',(0,.49,z),(1.56,.07,.14),'light')
for x in [-.60,.60]:box('Back upright',(x,.74,.22),(.085,.56,.085),'dark',.012,rot=(-8,0,0))
for y in [.76,.96]:box('Back slat',(0,y,.25),(1.56,.15,.055),'wood',.012)
box('Bench lower stretcher',(0,.20,0),(1.32,.07,.08),'wood')
done()

start(29,'Stool','작업용 의자','Settlement','mesh')
rod('Round seat',(0,.43,0),(0,.50,0),.25,.25,'light',16)
for i in range(3):
    a=i*math.tau/3;rod('Stool leg',(.21*math.cos(a),.03,.21*math.sin(a)),(.15*math.cos(a),.44,.15*math.sin(a)),.035,.035,'dark')
ring('Footrest',(0,.17,0),.19,.018,'wood',segments=18)
done()

start(30,'PicnicTable','야외 식탁','Settlement','mesh')
for z in [-.35,-.21,-.07,.07,.21,.35]:box('Table top board',(0,.79,z),(1.88,.065,.13),'light')
for x in [-.64,.64]:
    for sign in [-1,1]:rod('A-frame leg',(x,.04,sign*.46),(x,.76,sign*.18),.055,.055,'dark',8)
    box('Seat support',(x,.32,0),(.10,.10,1.64),'dark')
for z in [-.68,.68]:
    for offset in [-.075,.075]:box('Bench board',(0,.45,z+offset),(1.99,.07,.14),'wood')
box('Table centre brace',(0,.58,0),(1.42,.09,.09),'wood')
done()

start(31,'NoticeBoard','마을 게시판','Settlement','mesh')
for x in [-.68,.68]:box('Notice post',(x,.93,0),(.11,1.86,.11),'dark')
box('Notice frame',(0,1.23,0),(1.56,.90,.09),'wood',.022)
box('Notice backing',(0,1.23,-.06),(1.37,.72,.025),'teal',.012)
for i,(x,y,w,h,a) in enumerate([(-.38,1.30,.31,.40,-7),(0,1.19,.30,.28,5),(.39,1.33,.28,.39,-3)]):
    box('Pinned notice',(x,y,-.082),(w,h,.008),'cream',.003,rot=(0,0,a))
    ball('Brass pin',(x,y+h*.38,-.094),(.014,.014,.005),'copper')
    for j in range(3):box('Ink line',(x,y+.06-j*.06,-.089),(w*.65,.012,.002),'dark',0)
box('Board rain cap',(0,1.75,0),(1.76,.10,.23),'dark')
done()

start(32,'MarketCanopy','천막 가판 지붕','Settlement','mesh')
for x in [-1.18,1.18]:
    for z in [-.86,.86]:
        box('Canopy post',(x,1.14,z),(.085,2.28,.085),'dark')
        tube('Guy rope',[(x,2.15,z),(x*1.30,.04,z*1.43)],.010,'rope',6)
        rod('Tent peg',(x*1.30,0,z*1.43),(x*1.30,.16,z*1.43),.016,.013,'iron',8)
for z in [-.88,.88]:rod('Top cross beam',(-1.24,2.29,z),(1.24,2.29,z),.035,.035,'wood')
xs=[-1.4+i*.35 for i in range(9)];zs=[-1.06,-.53,0,.53,1.06]
for i in range(8):
    for j in range(4):
        def roofpt(x,z):return (x,2.70-.30*(abs(z)/1.06)**1.3+.02*math.cos(x*3),z)
        mesh_obj('Striped canopy',[roofpt(xs[i],zs[j]),roofpt(xs[i+1],zs[j]),roofpt(xs[i+1],zs[j+1]),roofpt(xs[i],zs[j+1])],[(0,1,2,3)],'cream' if i%2 else 'teal')
    for sign in [-1,1]:
        z=sign*1.06;y=2.40
        mesh_obj('Scalloped valance',[(xs[i],y,z),(xs[i+1],y,z),(xs[i+1],y-.12,z),((xs[i]+xs[i+1])/2,y-.19,z),(xs[i],y-.12,z)],[(0,1,2,3,4)],'cream' if i%2 else 'teal')
done()
