# 시범 집 PS_Chalet09(손그림 스타일)를 기준으로 마을의 나머지 집 12채를 원래 자리·크기·색에 맞춰 만든다 (2026-12-06).
# 원래 집 정보는 SpringVillageWorld.blend의 COL_Chalet_XX 메쉬 분석값(벽 사각형·처마·용마루·문 위치)이다.
# 좌표는 Blender 월드 좌표(Unity X=-Blender X, Unity Z=-Blender Y)이며, 메쉬는 원점 기준으로 월드 위치에 굽는다.
import bpy, bmesh, math
from mathutils import Vector

SRC = dict(x0=-21.0, x1=-11.0, y0=67.5, y1=78.5, eave=7.45, ridge=11.4, front='-y', door=(-17.7, 67.45))
BASE_Z = 1.4

# name: 벽 사각형, 처마, 용마루, 정면 방향, 문 중심, 벽색, 지붕색, 덧창색
HOUSES = {
    'PS_Chalet00': dict(x0=32.5, x1=43.5, y0=39.5, y1=48.5, eave=6.35, ridge=9.94, front='-x', door=(32.4, 45.53), wall='White', roof='Red', shutter='Blue'),
    'PS_Chalet01': dict(x0=34.0, x1=46.0, y0=10.0, y1=20.0, eave=7.15, ridge=11.1, front='-x', door=(33.9, 16.7), wall='Peach', roof='Slate', shutter='Green'),
    'PS_Chalet02': dict(x0=32.5, x1=43.5, y0=-20.5, y1=-9.5, eave=7.95, ridge=12.26, front='-x', door=(32.4, -13.13), wall='Cream', roof='Coral', shutter='Blue'),
    'PS_Chalet03': dict(x0=34.0, x1=46.0, y0=-48.5, y1=-39.5, eave=6.35, ridge=9.94, front='-x', door=(33.9, -42.47), wall='Butter', roof='Blue', shutter='Green'),
    'PS_Chalet04': dict(x0=-43.5, x1=-32.5, y0=39.5, y1=48.5, eave=6.35, ridge=9.94, front='+x', door=(-32.4, 42.47), wall='Sage', roof='Red', shutter='Blue'),
    'PS_Chalet05': dict(x0=-46.0, x1=-34.0, y0=10.0, y1=20.0, eave=7.15, ridge=11.1, front='+x', door=(-33.9, 13.3), wall='Blue', roof='Slate', shutter='Green'),
    'PS_Chalet06': dict(x0=-43.5, x1=-32.5, y0=-20.5, y1=-9.5, eave=7.95, ridge=12.26, front='+x', door=(-32.4, -16.87), wall='Rose', roof='Coral', shutter='Blue'),
    'PS_Chalet07': dict(x0=-46.0, x1=-34.0, y0=-48.5, y1=-39.5, eave=6.35, ridge=9.94, front='+x', door=(-33.9, -45.53), wall='White', roof='Blue', shutter='Green'),
    'PS_Chalet08': dict(x0=10.0, x1=20.0, y0=67.5, y1=78.5, eave=7.45, ridge=11.4, front='-y', door=(13.3, 67.4), wall='White', roof='Red', shutter='Blue'),
    'PS_Chalet10': dict(x0=13.0, x1=23.0, y0=-81.5, y1=-70.5, eave=7.45, ridge=11.4, front='+y', door=(19.7, -70.4), wall='Cream', roof='Coral', shutter='Blue'),
    'PS_Chalet11': dict(x0=-24.0, x1=-14.0, y0=-81.5, y1=-70.5, eave=7.45, ridge=11.4, front='+y', door=(-17.3, -70.4), wall='Butter', roof='Blue', shutter='Green'),
    'PS_Chalet12': dict(x0=-49.0, x1=-35.0, y0=-83.0, y1=-69.0, eave=8.45, ridge=13.84, front='+y', door=(-39.62, -68.9), wall='White', roof='Red', shutter='Blue'),
}
# 원래 색(SV_*)에 맞춘 Unity 재질 이름. Peach 벽/Slate 지붕/Green 덧창은 시범 집의 원래 재질을 그대로 쓴다.
WALL_MAT = {'Peach': 'PS_Plaster'}
ROOF_MAT = {'Slate': 'PS_RoofSlate'}
SHUTTER_MAT = {'Green': 'PS_Shutter'}

DIRS = {'-x': Vector((-1, 0, 0)), '+x': Vector((1, 0, 0)), '-y': Vector((0, -1, 0)), '+y': Vector((0, 1, 0))}
Z = Vector((0, 0, 1))


def frame(h):
    f = DIRS[h['front']]
    r = f.cross(Z)          # 정면을 바라볼 때 기준이 되는 가로 방향
    b = -f                  # 앞에서 뒤로
    cx, cy = (h['x0'] + h['x1']) / 2, (h['y0'] + h['y1']) / 2
    if h['front'] == '-x':
        fc = Vector((h['x0'], cy, 0)); width, depth = h['y1'] - h['y0'], h['x1'] - h['x0']
    elif h['front'] == '+x':
        fc = Vector((h['x1'], cy, 0)); width, depth = h['y1'] - h['y0'], h['x1'] - h['x0']
    elif h['front'] == '-y':
        fc = Vector((cx, h['y0'], 0)); width, depth = h['x1'] - h['x0'], h['y1'] - h['y0']
    else:
        fc = Vector((cx, h['y1'], 0)); width, depth = h['x1'] - h['x0'], h['y1'] - h['y0']
    return fc, r, b, width, depth


def zmap(z, s, t):
    """기단은 그대로, 벽(기단~처마)·지붕(처마~용마루)은 구간별 선형, 용마루 위(굴뚝 끝)는 평행 이동."""
    if z <= BASE_Z:
        return z, 1.0
    if z <= s['eave']:
        k = (t['eave'] - BASE_Z) / (s['eave'] - BASE_Z)
        return BASE_Z + (z - BASE_Z) * k, k
    if z <= s['ridge']:
        k = (t['ridge'] - t['eave']) / (s['ridge'] - s['eave'])
        return t['eave'] + (z - s['eave']) * k, k
    return z + (t['ridge'] - s['ridge']), 1.0


def tinted(base_name, new_name):
    if new_name in bpy.data.materials:
        return bpy.data.materials[new_name]
    m = bpy.data.materials[base_name].copy()
    m.name = new_name
    return m


def build(name, t, src_obj):
    s = SRC
    fs, rs, bs, ws, ds = frame(s)
    ft, rt, bt, wt, dt = frame(t)
    door_us = (Vector((*s['door'], 0)) - fs).dot(rs)
    door_ut = (Vector((*t['door'], 0)) - ft).dot(rt)
    mirror = (door_us > 0) != (door_ut > 0)
    if mirror:
        rt = -rt
    kw, kd = wt / ws, dt / ds

    me = src_obj.data.copy()
    me.name = name
    # 코너별 원래 노멀 저장 (면 뒤집기 후에도 (면, 정점)으로 다시 찾는다)
    src_normals = {}
    for p in src_obj.data.polygons:
        for li in p.loop_indices:
            lp = src_obj.data.loops[li]
            src_normals[(p.index, lp.vertex_index)] = Vector(src_obj.data.corner_normals[li].vector)
    zk = {}
    for v in me.vertices:
        p = v.co.copy()
        u = (p - fs).dot(rs)
        d = (p - fs).dot(bs)
        nz, k = zmap(p.z, s, t)
        zk[v.index] = k
        v.co = ft + rt * (u * kw) + bt * (d * kd) + Vector((0, 0, nz))
    if mirror:
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.reverse_faces(bm, faces=list(bm.faces), flip_multires=False)
        bm.to_mesh(me); bm.free()
    normals = []
    for p in me.polygons:
        for li in p.loop_indices:
            vi = me.loops[li].vertex_index
            n = src_normals[(p.index, vi)]
            nu, nd, nzz = n.dot(rs) / kw, n.dot(bs) / kd, n.z / zk[vi]
            nt = rt * nu + bt * nd + Vector((0, 0, nzz))
            normals.append(nt.normalized())
    me.normals_split_custom_set(normals)
    me.update()
    # 색 재질 교체
    for i, m in enumerate(me.materials):
        if m.name == 'PS_Plaster':
            me.materials[i] = tinted('PS_Plaster', WALL_MAT.get(t['wall'], 'PS_Plaster_' + t['wall']))
        elif m.name == 'PS_RoofSlate':
            me.materials[i] = tinted('PS_RoofSlate', ROOF_MAT.get(t['roof'], 'PS_Roof_' + t['roof']))
        elif m.name == 'PS_Shutter':
            me.materials[i] = tinted('PS_Shutter', SHUTTER_MAT.get(t['shutter'], 'PS_Shutter_' + t['shutter']))
    ob = bpy.data.objects.get(name)
    if ob is None:
        ob = bpy.data.objects.new(name, me)
    else:
        old = ob.data; ob.data = me
        if old.users == 0:
            bpy.data.meshes.remove(old)
    me.name = name   # 재생성해도 FBX Geometry 이름(.001 없이) 유지 → Unity 메쉬 연결 보존
    col = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if col.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(col)
    if ob.name not in col.objects:
        col.objects.link(ob)
    return dict(mirror=mirror, kw=round(kw, 3), kd=round(kd, 3), tris=sum(len(p.vertices) - 2 for p in me.polygons),
                dims=[round(x, 2) for x in ob.dimensions])


def run(names=None):
    src = bpy.data.objects['PS_Chalet09']
    return {n: build(n, HOUSES[n], src) for n in (names or HOUSES)}
