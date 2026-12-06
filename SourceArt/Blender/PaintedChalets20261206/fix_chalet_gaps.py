# 기준 집 PS_Chalet09의 이격(빈틈·뜬 부품)을 메운다 (2026-12-06, 사용자 지적: 지붕·문 이격).
# 1) 지붕 두 판을 경사 방향으로 늘려 용마루 중심(x=-16)에서 아래면이 만나게 하고, 용마루 덮개를 지붕 윗면에 얹는다.
# 2) 박공 삼각형의 경사를 지붕 아래면과 같게(약 5cm 위, 지붕 안쪽) 하고 바닥을 벽 윗면까지 내린다.
# 3) 문짝을 문틀 앞면보다 4cm 앞으로 빼서 문 텍스처가 보이게 한다.
# 4) 문 위 차양 아래에 받침목 2개를 둔다(뜬 판처럼 보이지 않게).
# 정점 위치만 바꾸고(받침목은 기존 목재 상자 복제), 코너 노멀은 원래 값을 다시 넣는다.
import bpy, bmesh
from mathutils import Vector

CX = -16.0
SLOPE = 0.892          # 지붕 경사 dz/dx (지붕판 면 노멀 0.665/0.747)


def islands(me):
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    seen = set(); out = []
    for f in bm.faces:
        if f.index in seen: continue
        stack = [f]; fs = []; seen.add(f.index)
        while stack:
            g = stack.pop(); fs.append(g.index)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: seen.add(h.index); stack.append(h)
        vs = sorted({v.index for i in fs for v in bm.faces[i].verts})
        co = [me.vertices[i].co for i in vs]
        bb = [min(c.x for c in co), max(c.x for c in co), min(c.y for c in co), max(c.y for c in co), min(c.z for c in co), max(c.z for c in co)]
        out.append(dict(faces=fs, verts=vs, bb=bb, mat=me.materials[me.polygons[fs[0]].material_index].name))
    bm.free()
    return out


def run(name='PS_Chalet09'):
    ob = bpy.data.objects[name]; me = ob.data
    if me.get('gap_fix_20261206'):
        return 'already fixed'
    normals = [Vector(c.vector) for c in me.corner_normals]
    isl = islands(me)
    log = []
    V = me.vertices
    for p in isl:
        x0, x1, y0, y1, z0, z1 = p['bb']
        # 1) 지붕판: 안쪽(용마루 쪽) 끝 정점을 경사 방향으로 이동
        if p['mat'] == 'PS_RoofSlate' and z1 > 12:
            left = x1 < CX
            inner = [i for i in p['verts'] if (V[i].co.x > x1 - 0.35 if left else V[i].co.x < x0 + 0.35)]
            under_x = max(V[i].co.x for i in inner) if left else min(V[i].co.x for i in inner)  # 아래면 안쪽 모서리(가장 중심 쪽)
            dx = CX - under_x if left else under_x - CX
            for i in inner:
                V[i].co.x += dx if left else -dx
                V[i].co.z += dx * SLOPE
            log.append('roof %s +%.3fm' % ('L' if left else 'R', dx))
    # 용마루 덮개: 지붕 윗면(새 안쪽 윗 모서리 높이)에 2cm 묻히게
    roof_top = max(V[i].co.z for p in isl if p['mat'] == 'PS_RoofSlate' and p['bb'][5] > 12 for i in p['verts'])
    for p in isl:
        x0, x1, y0, y1, z0, z1 = p['bb']
        if p['mat'] == 'PS_Timber' and z0 > 12 and y1 - y0 > 10:
            dz = (roof_top - 0.02) - z0
            for i in p['verts']: V[i].co.z += dz
            log.append('ridge %+.3fm' % dz)
        # 2) 박공 삼각형(면 5개짜리 프리즘)
        if p['mat'] == 'PS_Plaster' and len(p['faces']) == 5:
            wall_top = 7.80
            for i in p['verts']:
                c = V[i].co
                if c.z > 11:                          # 꼭짓점
                    c.z = wall_top + (CX - x0) * SLOPE
                else:                                 # 바닥 양 끝
                    c.z = wall_top
            log.append('gable apex %.2f' % (wall_top + (CX - x0) * SLOPE))
        # 3) 문짝
        if p['mat'] == 'PS_Door':
            frame = next(q for q in isl if q['mat'] == 'PS_Timber' and q['bb'][0] < x0 and q['bb'][1] > x1 and abs(q['bb'][2] - y0) < 0.2 and q['bb'][4] < z0 + 0.1)
            dy = (frame['bb'][2] - 0.04) - y0
            for i in p['verts']: V[i].co.y += dy
            log.append('door %+.3fm' % dy)
    me.normals_split_custom_set(normals)
    # 4) 차양 받침목: 문틀 위 목재 띠와 같은 단면의 작은 상자를 창 세로살(목재 상자)에서 복제
    canopy = next(p for p in isl if p['mat'] == 'PS_RoofSlate' and p['bb'][5] < 5)
    mull = next(p for p in isl if p['mat'] == 'PS_Timber' and p['bb'][1] - p['bb'][0] < 0.1 and p['bb'][3] - p['bb'][2] < 0.12 and p['bb'][5] - p['bb'][4] > 1.3)
    cx0, cx1, cy0, cy1, cz0, cz1 = canopy['bb']
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    mx0, mx1, my0, my1, mz0, mz1 = mull['bb']
    src_faces = [bm.faces[i] for i in mull['faces']]
    for xc in (cx0 + 0.18, cx1 - 0.18):
        geo = bmesh.ops.duplicate(bm, geom=src_faces)
        nv = [g for g in geo['geom'] if isinstance(g, bmesh.types.BMVert)]
        for v in nv:
            u = (v.co.x - mx0) / (mx1 - mx0); w = (v.co.y - my0) / (my1 - my0); h = (v.co.z - mz0) / (mz1 - mz0)
            # 폭 8cm, 깊이: 벽 앞면 ~ 차양 앞쪽 60%, 높이: 차양 아래 40cm 삼각 느낌 대신 기울어진 막대
            v.co.x = xc - 0.04 + u * 0.08
            y_front = cy0 + (cy1 - cy0) * 0.45
            v.co.y = cy1 - 0.02 - w * 0.08 - h * (cy1 - 0.02 - y_front)
            v.co.z = cz0 - 0.45 + h * 0.46
    bm.to_mesh(me); bm.free()
    me['gap_fix_20261206'] = 1
    me.update()
    log.append('brackets 2')
    return log
