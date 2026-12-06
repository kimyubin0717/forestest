# 마을회관 종탑(원래 COL_TownHallTower: 흰 상자 + 떠 있는 유리판 + 큰 피라미드 지붕)을 손그림 집과 같은 재질로 다시 만든다 (2026-12-06).
# 자리·크기는 원래 탑과 같다: 중심 (-51,-76), 몸통 4.5m 정사각, 바닥 z1 ~ 처마 z17.2. 층 띠는 옆 12번 집의 띠 높이에 맞춘다.
# 모든 부품은 바닥까지 닫힌 상자로, 서로 겹치게(묻히게) 두어 틈이 생기지 않게 한다. UV는 집과 같은 텍스처 밀도(m당)로 상자 투영.
import bpy, bmesh, math
from mathutils import Vector, Matrix

CX, CY = -51.0, -76.0
H = 2.25                     # 몸통 반폭
DENS = {'PS_Plaster_White': 0.45, 'PS_Stone': 0.714, 'PS_Timber': 1.0, 'PS_RoofSlate': 0.588}
MATS = ['PS_Plaster_White', 'PS_Stone', 'PS_Timber', 'PS_Glass', 'PS_RoofSlate', 'PS_Shutter_Blue']


def box(bm, lo, hi, mat, bevel=0.025, uvl=None, fit=None, xform=None):
    """lo/hi: 모서리 좌표. fit=(u_per_m, v_per_m)이면 텍스처를 그 밀도로(덧창·유리용)."""
    lo, hi = Vector(lo), Vector(hi)
    before = set(bm.faces)
    res = bmesh.ops.create_cube(bm, size=1.0)
    vs = res['verts']
    for v in vs:
        v.co = Vector((lo.x if v.co.x < 0 else hi.x, lo.y if v.co.y < 0 else hi.y, lo.z if v.co.z < 0 else hi.z))
    if bevel:
        edges = list({e for v in vs for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=2, profile=0.5, affect='EDGES', clamp_overlap=True)
    isl = set(bm.faces) - before
    size = hi - lo
    mi = MATS.index(mat)
    for f in isl:
        f.material_index = mi
        f.smooth = True
    for f in isl:
        f.normal_update()
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        inplane = [i for i in range(3) if i != ax]
        # 긴 축을 u로 (목재 결 방향)
        inplane.sort(key=lambda i: -size[i])
        for l in f.loops:
            co = l.vert.co
            if fit:
                # 덧창/유리: 가로(수평축) → u, 세로(z) → v
                hor = 0 if size[0] >= size[1] else 1
                u = (co[hor] - lo[hor]) * fit[0]; v = (co.z - lo.z) * fit[1]
                l[uvl].uv = (u, v)
            else:
                d = DENS[mat]
                l[uvl].uv = (co[inplane[0]] * d, co[inplane[1]] * d)
    if xform is not None:
        for v in {v for f in isl for v in f.verts}: v.co = xform @ v.co
    return isl


def window(bm, uvl, face, z0, z1, w, kind):
    """face: '+x','-x','+y','-y'. 틀(목재 4개) + 안쪽 판(유리 또는 루버 덧창). 판은 벽보다 2cm 앞, 틀은 9cm 앞."""
    ax = 0 if face[1] == 'x' else 1
    s = 1 if face[0] == '+' else -1
    c = Vector((CX, CY, 0))
    wall = (c[ax] + s * H)
    other = 1 - ax
    def span(a0, a1, d0, d1, z_0, z_1, mat, **kw):
        lo = [0, 0, z_0]; hi = [0, 0, z_1]
        lo[other] = c[other] + a0; hi[other] = c[other] + a1
        e0, e1 = wall + s * d0, wall + s * d1
        lo[ax], hi[ax] = min(e0, e1), max(e0, e1)
        return box(bm, lo, hi, mat, uvl=uvl, **kw)
    t = 0.16
    if kind == 'glass':
        span(-w / 2, w / 2, -0.06, 0.02, z0, z1, 'PS_Glass', bevel=0.0, fit=(1 / w, 1 / (z1 - z0)))
    else:
        span(-w / 2, w / 2, -0.06, 0.03, z0, z1, 'PS_Shutter_Blue', bevel=0.01, fit=(0.694, 1.538))
    span(-w / 2 - t, -w / 2, -0.05, 0.09, z0 - t, z1 + t, 'PS_Timber')
    span(w / 2, w / 2 + t, -0.05, 0.09, z0 - t, z1 + t, 'PS_Timber')
    span(-w / 2 - t - 0.06, w / 2 + t + 0.06, -0.05, 0.13, z0 - t - 0.02, z0 + 0.0, 'PS_Timber')      # 창턱
    span(-w / 2, w / 2, -0.05, 0.08, z1, z1 + t - 0.02, 'PS_Timber')                                 # 상인방(기둥 사이, 면 겹침 없게)
    if kind == 'glass':
        span(-0.03, 0.03, -0.05, 0.05, z0, z1, 'PS_Timber', bevel=0.01)                           # 가운데 살


def roof(bm, uvl, z0, apex, a, fascia=0.25):
    """처마 띠(수직 0.25m) + 경사면 4개 + 밑면. 정점 공유로 닫힌 하나의 덩어리."""
    mi = MATS.index('PS_RoofSlate')
    c = Vector((CX, CY, 0))
    top = [bm.verts.new(c + Vector((x * a, y * a, z0))) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bot = [bm.verts.new(c + Vector((x * a, y * a, z0 - fascia))) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    ap = bm.verts.new(c + Vector((0, 0, apex)))
    faces = []
    for i in range(4):
        j = (i + 1) % 4
        faces.append((bm.faces.new((top[i], top[j], ap)), 'slope', i))
        faces.append((bm.faces.new((bot[i], bot[j], top[j], top[i])), 'fascia', i))
    faces.append((bm.faces.new(tuple(reversed(bot))), 'under', 0))
    d = DENS['PS_RoofSlate']
    for f, kind, i in faces:
        f.material_index = mi; f.smooth = False
        f.normal_update()
        if f.normal.dot(f.calc_center_median() - Vector((CX, CY, (z0 + apex) / 2))) < 0 and kind != 'under':
            f.normal_flip()
        e = (top[(i + 1) % 4].co - top[i].co).normalized()
        for l in f.loops:
            p = l.vert.co - c
            if kind == 'slope':
                up = (ap.co - (top[i].co + top[(i + 1) % 4].co) / 2).normalized()
                l[uvl].uv = (p.dot(e) * d, (l.vert.co - top[i].co).dot(up) * d)
            elif kind == 'fascia':
                l[uvl].uv = (p.dot(e) * d, p.z * d)
            else:
                l[uvl].uv = (p.x * d, p.y * d)
    # 모서리 덮개(목재) 4개 + 꼭대기 장식
    for i in range(4):
        p0 = top[i].co.copy(); p1 = ap.co.copy()
        along = (p1 - p0); L = along.length; xdir = along.normalized()
        outward = Vector((p0.x - CX, p0.y - CY, 0)).normalized()
        up = (outward - xdir * outward.dot(xdir)); up = (up + Vector((0, 0, 1)) * 0.0).normalized()
        # 모서리 위쪽 방향: 두 경사면 노멀 평균
        n1 = ((top[(i + 1) % 4].co - p0).cross(p1 - p0)).normalized()
        n0 = ((p1 - p0).cross(top[(i - 1) % 4].co - p0)).normalized()
        zdir = (n0 + n1).normalized()
        if zdir.z < 0: zdir = -zdir
        ydir = zdir.cross(xdir).normalized()
        M = Matrix.Translation(p0 - xdir * 0.12) @ Matrix((list(xdir) + [0], list(ydir) + [0], list(zdir) + [0], [0, 0, 0, 1])).transposed()
        box(bm, (0, -0.11, -0.06), (L - 0.25, 0.11, 0.1), 'PS_Timber', uvl=uvl, xform=M)
    # 꼭대기 장식(팔각 뿔)
    r = bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.2, radius2=0.0, depth=1.2,
                              matrix=Matrix.Translation(Vector((CX, CY, apex + 0.45))))
    for f in {f for v in r['verts'] for f in v.link_faces}:
        f.material_index = MATS.index('PS_Timber'); f.smooth = False
        for l in f.loops: l[uvl].uv = ((l.vert.co.x + l.vert.co.y) * 1.0, l.vert.co.z * 1.0)


def trim_house(house='PS_Chalet12', margin=0.2, grow=0.25):
    """탑에 반쯤 묻혀 잘려 보이는 집 옆벽 창(덧창·틀·유리·화분)을 창 단위로 지운다. build_painted_chalets 다음에 실행."""
    me = bpy.data.objects[house].data
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    names = [m.name for m in me.materials]
    seen = set(); isl = []
    for f in bm.faces:
        if f.index in seen: continue
        st = [f]; fs = [f]; seen.add(f.index)
        while st:
            g = st.pop()
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: seen.add(h.index); st.append(h); fs.append(h)
        cs = [v.co for g in fs for v in g.verts]
        lo = Vector([min(c[i] for c in cs) for i in range(3)]); hi = Vector([max(c[i] for c in cs) for i in range(3)])
        small = max(hi - lo) < 2.5 and names[fs[0].material_index] not in ('PS_Plaster', 'PS_Plaster_White', 'PS_Stone', 'PS_RoofSlate', 'PS_Roof_Red')
        isl.append(dict(faces=fs, lo=lo, hi=hi, small=small))
    T_lo = Vector((CX - H - margin, CY - H - margin, 0)); T_hi = Vector((CX + H + margin, CY + H + margin, 17))
    hit = lambda a, b0, b1: all(a['lo'][i] < b1[i] and a['hi'][i] > b0[i] for i in range(3))
    kill = [p for p in isl if p['small'] and hit(p, T_lo, T_hi)]
    changed = True
    while changed:
        changed = False
        for p in isl:
            if p in kill or not p['small']: continue
            if any(hit(p, k['lo'] - Vector((grow,) * 3), k['hi'] + Vector((grow,) * 3)) for k in kill):
                kill.append(p); changed = True
    bmesh.ops.delete(bm, geom=[f for p in kill for f in p['faces']], context='FACES')
    bm.to_mesh(me); bm.free(); me.update()
    return len(kill)


def run():
    name = 'PS_TownTower'
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new('UVMap')
    # 돌 기단, 회벽 몸통
    box(bm, (CX - H - 0.2, CY - H - 0.2, 0.85), (CX + H + 0.2, CY + H + 0.2, 1.95), 'PS_Stone', bevel=0.05, uvl=uvl)
    box(bm, (CX - H, CY - H, 1.9), (CX + H, CY + H, 16.95), 'PS_Plaster_White', bevel=0.02, uvl=uvl)
    # 모서리 기둥
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = CX + sx * H, CY + sy * H
            box(bm, (x - 0.16, y - 0.16, 1.9), (x + 0.16, y + 0.16, 16.9), 'PS_Timber', uvl=uvl)
    # 층 띠 (12번 집 띠 높이와 맞춤) + 종루 아래 띠
    for z0, z1 in ((4.84, 5.21), (8.56, 8.93), (12.05, 12.35)):
        box(bm, (CX - H - 0.07, CY - H - 0.07, z0), (CX + H + 0.07, CY + H + 0.07, z1), 'PS_Timber', uvl=uvl)
    # 처마 받침(두 단)
    box(bm, (CX - H - 0.12, CY - H - 0.12, 16.65), (CX + H + 0.12, CY + H + 0.12, 17.0), 'PS_Timber', uvl=uvl)
    box(bm, (CX - H - 0.3, CY - H - 0.3, 16.9), (CX + H + 0.3, CY + H + 0.3, 17.15), 'PS_Timber', uvl=uvl)
    # 종루 루버 (네 면), 창 (집과 붙은 +x면 제외)
    for f in ('+x', '-x', '+y', '-y'):
        window(bm, uvl, f, 12.75, 15.75, 1.5, 'louver')
    for f in ('-x', '+y', '-y'):
        window(bm, uvl, f, 6.0, 7.5, 0.95, 'glass')
        window(bm, uvl, f, 9.8, 11.3, 0.95, 'glass')
    roof(bm, uvl, 17.25, 26.4, H + 0.85)

    me = bpy.data.meshes.get(name) or bpy.data.meshes.new(name)
    me.materials.clear()                      # 슬롯을 먼저 채운 뒤 덮어써야 면 재질 번호가 유지된다
    for m in MATS: me.materials.append(bpy.data.materials[m])
    bm.to_mesh(me); bm.free()
    me.set_sharp_from_angle(angle=math.radians(40))
    ob = bpy.data.objects.get(name) or bpy.data.objects.new(name, me)
    ob.data = me
    col = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    if ob.name not in col.objects: col.objects.link(ob)
    return dict(tris=sum(len(p.vertices) - 2 for p in me.polygons), dims=[round(x, 2) for x in ob.dimensions])
