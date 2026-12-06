# 작물 7종 디테일 강화 (2026-12-06)
# 기존 Crops_7Types.blend 안의 메쉬 데이터(Plant_Body/Plant_Crop.00N)를 제자리에서 교체한다.
# 메쉬 이름·재질 슬롯 12개·Unity 서브메쉬 순서(재질 첫 등장 순서)를 유지해야 프리팹 연결이 유지된다.
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

Z = Vector((0, 0, 1))

def polar(a, r, z):
    return Vector((r * math.cos(a), r * math.sin(a), z))

def bez(a, c, b, n):
    a, c, b = Vector(a), Vector(c), Vector(b)
    return [(1 - t) ** 2 * a + 2 * (1 - t) * t * c + t * t * b for t in (i / (n - 1) for i in range(n))]

def frame(d):
    d = d.normalized()
    ref = Z if abs(d.z) < 0.95 else Vector((1, 0, 0))
    x = d.cross(ref).normalized()
    y = d.cross(x).normalized()
    return x, y

def align(axis):
    return Vector(axis).normalized().to_track_quat('Z', 'Y').to_matrix()


class B:
    def __init__(s):
        s.v = []
        s.f = []  # (vertex index tuple, material name)

    def add(s, verts, faces, mat):
        n = len(s.v)
        s.v.extend(Vector(p) for p in verts)
        for fc in faces:
            fc = tuple(n + i for i in fc)
            if len(fc) == 4:
                s.f.append(((fc[0], fc[1], fc[2]), mat))
                s.f.append(((fc[0], fc[2], fc[3]), mat))
            else:
                s.f.append((fc, mat))

    def tube(s, pts, radii, seg, mat, cap0=False, cap1=True):
        pts = [Vector(p) for p in pts]
        n = len(pts)
        tans = [(pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized() for i in range(n)]
        x, y = frame(tans[0])
        prev = tans[0]
        verts = []
        for i, p in enumerate(pts):
            q = prev.rotation_difference(tans[i])
            x, y = q @ x, q @ y
            prev = tans[i]
            r = radii[i] if isinstance(radii, (list, tuple)) else radii
            for k in range(seg):
                a = math.tau * k / seg
                verts.append(p + r * (math.cos(a) * x + math.sin(a) * y))
        faces = []
        for i in range(n - 1):
            for k in range(seg):
                a = i * seg + k
                b = i * seg + (k + 1) % seg
                faces.append((a, b, b + seg, a + seg))
        if cap0:
            c = len(verts)
            verts.append(pts[0] - tans[0] * 0.0005)
            faces += [(c, (k + 1) % seg, k) for k in range(seg)]
        if cap1:
            c = len(verts)
            verts.append(pts[-1] + tans[-1] * 0.0005)
            o = (n - 1) * seg
            faces += [(c, o + k, o + (k + 1) % seg) for k in range(seg)]
        s.add(verts, faces, mat)

    def cone(s, a, b, r, seg, mat):
        a, b = Vector(a), Vector(b)
        d = b - a
        x, y = frame(d)
        verts = [a + r * (math.cos(math.tau * k / seg) * x + math.sin(math.tau * k / seg) * y) for k in range(seg)] + [b]
        s.add(verts, [(k, (k + 1) % seg, seg) for k in range(seg)], mat)

    def blob(s, c, r, mat, seg=10, rings=7, deform=None, rot=None):
        rot = rot or Matrix.Identity(3)
        unit = [(Vector((0, 0, 1)), 0, 0)]
        for j in range(1, rings):
            ph = math.pi * j / rings
            for i in range(seg):
                th = math.tau * i / seg
                unit.append((Vector((math.sin(ph) * math.cos(th), math.sin(ph) * math.sin(th), math.cos(ph))), j, th))
        unit.append((Vector((0, 0, -1)), rings, 0))
        verts = []
        for p, j, th in unit:
            q = Vector((p.x * r[0], p.y * r[1], p.z * r[2]))
            if deform:
                q = deform(p, q, j, th)
            verts.append(Vector(c) + rot @ q)
        f = [(0, 1 + i, 1 + (i + 1) % seg) for i in range(seg)]
        for j in range(rings - 2):
            for i in range(seg):
                a = 1 + j * seg + i
                b = 1 + j * seg + (i + 1) % seg
                f.append((a, a + seg, b + seg, b))
        last = len(verts) - 1
        o = 1 + (rings - 2) * seg
        f += [(last, o + (i + 1) % seg, o + i) for i in range(seg)]
        s.add(verts, f, mat)

    def gem(s, c, axis, long, side, mat, n=4, spin=0.0):
        c = Vector(c)
        ax = Vector(axis).normalized()
        x, y = frame(ax)
        ring = [c + side * (math.cos(spin + math.tau * k / n) * x + math.sin(spin + math.tau * k / n) * y) for k in range(n)]
        verts = ring + [c + ax * long, c - ax * long]
        f = [(k, (k + 1) % n, n) for k in range(n)] + [((k + 1) % n, k, n + 1) for k in range(n)]
        s.add(verts, f, mat)

    def leaf(s, base, d, L, W, mat, segs=4, cols=1, droop=0.3, cup=0.15, wave=0.0, waves=2,
             serr=0.0, twist=0.0, shape=None, thick=0.0025, hint=None, base_w=0.12, tip_t=1.0):
        d = Vector(d).normalized()
        hint = Vector(hint) if hint is not None else Z
        # 같은 점에서 나온 잎끼리 같은 평면에 겹쳐 깜빡이지 않도록 시작점을 1~4mm씩 어긋나게 한다
        s.leaf_count = getattr(s, 'leaf_count', 0) + 1
        base = Vector(base) + hint.normalized() * (0.0007 * (s.leaf_count % 3))
        side = d.cross(hint)
        if side.length < 1e-4:
            side = d.cross(Vector((1, 0, 0)))
        side.normalize()
        nup = side.cross(d).normalized()
        shape = shape or (lambda t: math.sin(math.pi * min(1.0, t ** 0.8)))
        rows = []
        for k in range(segs):
            t = k / segs
            w = W * max(shape(t), base_w if k == 0 else 0.05)
            if serr and k % 2 == 1:
                w *= 1 + serr
            P = base + d * (L * t) - nup * (droop * L * t * t)
            tw = twist * t
            sd = side * math.cos(tw) + nup * math.sin(tw)
            nu = nup * math.cos(tw) - side * math.sin(tw)
            row = []
            for c in range(-cols, cols + 1):
                u = c / cols
                off = sd * (u * w / 2) + nu * (cup * w * u * u) + nu * (wave * W * math.sin(waves * math.tau * t + 3 * u) * abs(u))
                row.append(P + off)
            rows.append((row, nu))
        tip = base + d * (L * tip_t) - nup * (droop * L * tip_t * tip_t)
        m = 2 * cols + 1
        for sign in (1, -1):
            verts = []
            for row, nu in rows:
                verts += [p - nu * thick * (0 if sign == 1 else 1) for p in row]
            verts.append(tip - nup * thick * (0 if sign == 1 else 1))
            T = len(verts) - 1
            faces = []
            for k in range(segs - 1):
                for c in range(m - 1):
                    a, b = k * m + c, k * m + c + 1
                    faces.append((b, b + m, a + m, a))
            o = (segs - 1) * m
            for c in range(m - 1):
                faces.append((o + c + 1, T, o + c))
            if sign == -1:
                faces = [tuple(reversed(f)) for f in faces]
            s.add(verts, faces, mat)


def commit(obj, b, order):
    mesh = obj.data
    slot = {m.name[5:]: i for i, m in enumerate(mesh.materials)}
    used = []
    for _, mat in b.f:
        if mat not in used:
            used.append(mat)
    assert set(used) == set(order), (obj.name, used, order)
    faces = sorted(b.f, key=lambda f: order.index(f[1]))
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in b.v]
    for idx, mat in faces:
        f = bm.faces.new([vs[i] for i in idx])
        f.material_index = slot[mat]
        f.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    mesh.set_sharp_from_angle(angle=math.radians(62))
    mesh.update()
    return len(mesh.polygons)


# ---------------------------------------------------------------- 작물별 형태
def wheat():
    body, crop = B(), B()
    R = random.Random(11)
    strap = lambda t: (1 - t) ** 0.6
    n = 8
    for i in range(n):
        x = -0.2 + 0.4 * i / (n - 1) + R.uniform(-0.02, 0.02)
        y = R.uniform(-0.055, 0.055)
        h = R.uniform(0.80, 0.98)
        base = Vector((x * 0.45, y * 0.5, 0))
        lean = Vector((x * 0.35 + R.uniform(-0.03, 0.03), y * 0.6, 0))
        top = base + Vector((0, 0, h)) + lean
        pts = bez(base, base + Vector((0, 0, h * 0.6)), top, 5)
        body.tube(pts, [0.0075, 0.007, 0.0062, 0.0055, 0.005], 5, 'WheatGold', cap1=False)
        tang = (pts[-1] - pts[-2]).normalized()
        out = Vector((lean.x, lean.y, 0))
        out = out.normalized() if out.length > 1e-3 else Vector((1, 0, 0))
        axis = (tang + out * 0.35).normalized()
        body.leaf(pts[1], out * 0.9 + Z * 0.9 + Vector((0, R.uniform(-0.4, 0.4), 0)), R.uniform(0.24, 0.32), 0.028,
                  'FreshGreen', segs=4, droop=0.55, cup=0.12, shape=strap, twist=R.uniform(-0.6, 0.6))
        core_c = top + axis * 0.06
        crop.blob(core_c, (0.011, 0.011, 0.068), 'WheatGold', seg=6, rings=4, rot=align(axis))
        px, py = frame(axis)
        for lvl in range(6):
            off = -0.045 + lvl * 0.019
            perp = px if lvl % 2 == 0 else py
            for sgn in (1, -1):
                g = core_c + axis * off + perp * (0.0125 * sgn)
                crop.gem(g, (axis + perp * 0.5 * sgn).normalized(), 0.017, 0.0085,
                         'CornYellow' if (lvl + (sgn > 0)) % 2 else 'WheatGold')
        for k in range(4):
            a = math.tau * k / 4
            s0 = core_c + axis * 0.05 + (px * math.cos(a) + py * math.sin(a)) * 0.008
            crop.cone(s0, s0 + (axis + (px * math.cos(a) + py * math.sin(a)) * 0.35).normalized() * 0.075, 0.0016, 3, 'WheatGold')
    for k in range(4):
        a = R.uniform(0, math.tau)
        body.leaf(polar(a, 0.03, 0.01), polar(a, 1, 0) * 0.8 + Z * 0.7, R.uniform(0.2, 0.26), 0.03, 'FreshGreen',
                  segs=4, droop=0.7, cup=0.12, shape=strap)
    return body, crop


def corn():
    body, crop = B(), B()
    R = random.Random(22)
    stalk = [Vector((0.012 * math.sin(z * 4), 0.01 * math.cos(z * 3), z)) for z in (0, 0.18, 0.38, 0.58, 0.78, 0.98, 1.14)]
    body.tube(stalk, [0.028, 0.025, 0.022, 0.02, 0.017, 0.014, 0.011], 7, 'LeafGreen', cap1=True)
    strap = lambda t: (1 - t) ** 0.7 * (0.65 + 0.35 * math.sin(math.pi * t))
    for i in range(8):
        z = 0.16 + i * 0.12
        a = i * 2.4 + R.uniform(-0.2, 0.2)
        L = 0.5 - 0.025 * i
        body.leaf(polar(a, 0.018, z), polar(a, 1, 0) + Z * (0.75 + 0.06 * i), L, 0.072,
                  'LeafGreen' if i % 2 else 'FreshGreen', segs=6, droop=0.85, cup=0.22,
                  shape=strap, twist=R.uniform(-0.5, 0.5), wave=0.03, waves=2)
    top = stalk[-1]
    body.cone(top, top + Vector((0, 0, 0.13)), 0.007, 4, 'WheatGold')
    for k in range(5):
        a = math.tau * k / 5 + 0.3
        p = bez(top + Vector((0, 0, 0.02)), top + polar(a, 0.05, 0.11), top + polar(a, 0.13, 0.02), 3)
        body.tube(p, [0.004, 0.003, 0.0015], 3, 'WheatGold', cap1=True)
    for (z, a, sc) in ((0.52, 0.9, 1.0), (0.76, 0.9 + math.pi, 0.82)):
        out = polar(a, 1, 0)
        axis = (out * 0.45 + Z).normalized()
        root = polar(a, 0.02, z)
        crop.tube([root, root + axis * 0.04 * sc], 0.012 * sc, 5, 'FreshGreen', cap1=False)
        c = root + axis * (0.04 + 0.095) * sc

        def kern(p, q, j, th, sc=sc):
            if 2 <= j <= 9:
                q = q * (1 + 0.07 * ((j + round(th / (math.tau / 12))) % 2))
            return q
        crop.blob(c, (0.04 * sc, 0.04 * sc, 0.1 * sc), 'CornYellow', seg=12, rings=11, deform=kern, rot=align(axis))
        px, py = frame(axis)
        for k in range(3):
            ang = math.tau * k / 3 + 0.4
            perp = px * math.cos(ang) + py * math.sin(ang)
            crop.leaf(root + axis * 0.04 * sc + perp * 0.03 * sc, (axis + perp * 0.32).normalized(), 0.2 * sc, 0.075 * sc,
                      'FreshGreen', segs=4, droop=0.22, cup=-0.3, hint=perp, shape=lambda t: math.sin(math.pi * min(1, 0.15 + t ** 0.9)) ** 0.6)
        tip = c + axis * 0.1 * sc
        for k in range(4):
            ang = math.tau * k / 4
            perp = px * math.cos(ang) + py * math.sin(ang)
            crop.cone(tip - axis * 0.01, tip + (axis + perp * 0.6).normalized() * 0.06 * sc, 0.003, 3, 'WheatGold')
    return body, crop


def potato():
    body, crop = B(), B()
    R = random.Random(33)
    oval = lambda t: math.sin(math.pi * min(1, t ** 0.85)) ** 0.8
    tips = []
    for i in range(5):
        a = i * math.tau / 5 + R.uniform(-0.25, 0.25)
        tip = polar(a, R.uniform(0.13, 0.19), R.uniform(0.3, 0.42))
        pts = bez(polar(a, 0.009, 0.0), polar(a, 0.03, 0.24), tip, 4)
        body.tube(pts, [0.011, 0.009, 0.007, 0.005], 4, 'StemGreen', cap1=True)
        tips.append((pts, a))
        for t_i, side_dirs in ((1, (1, -1)), (2, (1, -1)), (3, (0,))):
            p = pts[t_i]
            tang = (pts[min(t_i + 1, 3)] - pts[t_i - 1]).normalized()
            sidev = tang.cross(Z).normalized()
            for sd in side_dirs:
                d = (tang * (1.0 if sd == 0 else 0.45) + sidev * sd + Z * 0.25).normalized()
                L = 0.11 if sd == 0 else R.uniform(0.085, 0.1)
                body.leaf(p, d, L, 0.068, 'LeafGreen' if (i + t_i + sd) % 2 else 'FreshGreen',
                          segs=4, droop=0.3, cup=0.2, shape=oval, twist=R.uniform(-0.3, 0.3))
    for pts, a in tips[:3]:
        c = pts[-1] + Vector((0, 0, 0.05))
        body.tube([pts[-1], c], 0.003, 3, 'StemGreen', cap1=False)
        for k in range(5):
            pa = math.tau * k / 5
            body.leaf(c, polar(pa, 1, 0.3 + 0.08 * (k % 3)), 0.03, 0.026, 'PetalWhite', segs=2, droop=0.15, cup=0.25, base_w=0.3)
        body.gem(c + Vector((0, 0, 0.006)), Z, 0.01, 0.006, 'CornYellow')
    for i, (x, y) in enumerate(((-0.13, -0.06), (0.12, -0.1), (0.03, 0.12), (-0.05, -0.15))):
        r = (R.uniform(0.07, 0.085), R.uniform(0.05, 0.06), R.uniform(0.045, 0.052))
        s1, s2, s3 = R.uniform(0, 6), R.uniform(0, 6), R.uniform(0, 6)

        def lump(p, q, j, th, s1=s1, s2=s2, s3=s3):
            return q * (1 + 0.08 * math.sin(p.x * 5 + s1) * math.sin(p.y * 4 + s2) + 0.05 * math.sin(p.z * 6 + s3))
        rot = Matrix.Rotation(R.uniform(0, math.tau), 3, 'Z')
        c = Vector((x, y, r[2] * 0.7))
        crop.blob(c, r, 'PotatoBrown', seg=10, rings=7, deform=lump, rot=rot)
        for k in range(4):
            th = R.uniform(0, math.tau)
            ph = R.uniform(0.5, 1.3)
            u = Vector((math.sin(ph) * math.cos(th), math.sin(ph) * math.sin(th), math.cos(ph)))
            pos = c + rot @ Vector((u.x * r[0], u.y * r[1], u.z * r[2])) * 0.985
            crop.gem(pos, rot @ u, 0.004, 0.008, 'PotatoEyes')
    return body, crop


def carrot():
    body, crop = B(), B()
    R = random.Random(44)
    zs = [0.122, 0.116, 0.098, 0.05, 0.0, -0.05, -0.095, -0.135]
    rs = [0.02, 0.038, 0.046, 0.043, 0.034, 0.022, 0.011, 0.003]
    feather = lambda t: math.sin(math.pi * min(1, t ** 0.9)) ** 0.7
    for ci, (x, y) in enumerate(((-0.12, -0.05), (0.11, -0.03), (0.0, 0.11))):
        tilt = Matrix.Rotation(R.uniform(-0.12, 0.12), 3, 'X') @ Matrix.Rotation(R.uniform(-0.12, 0.12), 3, 'Y')
        sc = R.uniform(0.9, 1.08)
        c = Vector((x, y, 0))
        pts = [c + tilt @ Vector((0, 0, z * sc)) for z in zs]
        radii = [r * sc * (1 + (0.06 if k % 2 else -0.03)) for k, r in enumerate(rs)]
        crop.tube(pts, radii, 9, 'CarrotOrange', cap0=True, cap1=True)
        crown = pts[0]
        for k in range(4):
            a = math.tau * k / 4 + R.uniform(-0.4, 0.4) + ci
            tip = crown + polar(a, R.uniform(0.08, 0.13), R.uniform(0.26, 0.34))
            sp = bez(crown + polar(a, 0.006, 0), crown + polar(a, 0.02, 0.16), tip, 3)
            body.tube(sp, [0.0045, 0.0032, 0.002], 3, 'FreshGreen', cap1=False)
            for t, sds in ((0.45, (1, -1)), (0.72, (1, -1)), (1.0, (0,))):
                p = bez(crown, crown + polar(a, 0.02, 0.16), tip, 11)[int(t * 10)]
                tang = (tip - crown).normalized()
                sv = tang.cross(Z).normalized()
                for sd in sds:
                    d = (tang * (1.0 if sd == 0 else 0.5) + sv * sd * 0.9 + Z * 0.15).normalized()
                    body.leaf(p, d, 0.055, 0.032, 'LeafGreen' if (k + sd) % 2 else 'FreshGreen',
                              segs=3, droop=0.3, cup=0.2, shape=feather, serr=0.35, base_w=0.2)
    return body, crop


def cabbage():
    body, crop = B(), B()
    R = random.Random(55)
    # 둥근 잎: 끝까지 넓다가 마지막에 둥글게 닫히는 타원 윤곽
    broad = lambda t: max(0.0, 1 - ((t - 0.38) / 0.52) ** 2) ** 0.5
    for i in range(8):
        a = i * math.tau / 8 + R.uniform(-0.15, 0.15)
        body.leaf(polar(a, 0.07, 0.03), polar(a, 1, 0) + Z * 0.38, R.uniform(0.28, 0.32), 0.27,
                  'FreshGreen' if i % 2 == 0 else 'LeafGreen', segs=7, cols=2, droop=0.4, cup=0.3,
                  wave=0.05, waves=2, shape=broad, tip_t=0.91)

    def head(p, q, j, th):
        q = q * (1 + 0.022 * math.sin(5 * th + 3 * math.acos(max(-1, min(1, p.z)))))
        if p.z > 0.7:
            q.z -= 0.012 * (p.z - 0.7) / 0.3
        return q
    crop.blob((0, 0, 0.17), (0.165, 0.165, 0.15), 'CabbageGreen', seg=14, rings=9, deform=head)
    for i in range(5):
        a = i * math.tau / 5 + 0.3
        out = polar(a, 1, 0)
        crop.leaf(polar(a, 0.1, 0.025), out + Z * 0.9, 0.22, 0.25,
                  'CabbageGreen' if i % 2 == 0 else 'FreshGreen', segs=6, cols=2, droop=0.35, cup=-0.22,
                  wave=0.03, hint=out, shape=broad, tip_t=0.92)
    return body, crop


def tomato():
    body, crop = B(), B()
    R = random.Random(66)
    main = [Vector((0.015 * math.sin(z * 9), 0.012 * math.cos(z * 7), z)) for z in (0, 0.15, 0.3, 0.45, 0.6, 0.72, 0.84)]
    body.tube(main, [0.016, 0.015, 0.013, 0.012, 0.01, 0.009, 0.008], 6, 'StemGreen', cap1=True)
    leafy = lambda t: math.sin(math.pi * min(1, t ** 0.85)) ** 0.75
    for i in range(5):
        z = 0.17 + i * 0.13
        a = i * 2.4 + 0.5
        root = Vector((0.015 * math.sin(z * 9), 0.012 * math.cos(z * 7), z))
        tip = root + polar(a, R.uniform(0.18, 0.23), 0.02)
        bp = bez(root, root + polar(a, 0.08, 0.1), tip, 4)
        body.tube(bp, [0.006, 0.005, 0.004, 0.003], 4, 'StemGreen', cap1=False)
        for t_i, sds in ((1, (1, -1)), (2, (1, -1)), (3, (0,))):
            p = bp[t_i]
            tang = (bp[min(t_i + 1, 3)] - bp[t_i - 1]).normalized()
            sv = tang.cross(Z).normalized()
            for sd in sds:
                d = (tang * (1.0 if sd == 0 else 0.4) + sv * sd + Z * 0.1).normalized()
                body.leaf(p, d, 0.085, 0.055, 'LeafGreen' if (i + t_i + sd) % 2 else 'FreshGreen',
                          segs=4, droop=0.4, cup=0.15, serr=0.25, shape=leafy, twist=R.uniform(-0.3, 0.3))
    fruits = [((0.42, 1.0), [(0.15, -0.45, -0.06, 'TomatoRed'), (0.17, 0.45, -0.1, 'TomatoRed'), (0.11, 0.0, -0.2, 'FreshGreen')]),
              ((0.66, 4.0), [(0.15, -0.4, -0.07, 'TomatoRed'), (0.14, 0.45, -0.12, 'FreshGreen')])]
    for (z, a), items in fruits:
        root = Vector((0.015 * math.sin(z * 9), 0.012 * math.cos(z * 7), z))
        hub = root + polar(a, 0.09, 0.02)
        crop.tube([root, root + polar(a, 0.05, 0.03), hub], [0.005, 0.004, 0.0035], 4, 'FreshGreen', cap1=True)
        for (rad, da, dz, mat) in items:
            sc = 1.0 if mat == 'TomatoRed' else 0.78
            fc = root + polar(a + da, rad, dz)
            crop.tube([hub, fc + Vector((0, 0, 0.03 * sc))], 0.0028, 4, 'FreshGreen', cap1=False)

            def lobes(p, q, j, th):
                q = q * (1 + 0.045 * math.cos(5 * th) * math.sin(math.acos(max(-1, min(1, p.z)))))
                if p.z > 0.8:
                    q.z -= 0.012
                return q
            crop.blob(fc, (0.06 * sc, 0.06 * sc, 0.05 * sc), mat, seg=9, rings=6, deform=lobes)
            top = fc + Vector((0, 0, 0.05 * sc - 0.013))
            for k in range(5):
                ka = math.tau * k / 5 + a
                crop.leaf(top, polar(ka, 1, -0.15), 0.038 * sc, 0.016, 'LeafGreen', segs=2, droop=0.2, cup=0.1, base_w=0.4)
    return body, crop


def strawberry():
    body, crop = B(), B()
    R = random.Random(77)
    roundl = lambda t: math.sin(math.pi * min(1, 0.1 + t ** 0.8 * 0.9)) ** 0.6
    for i in range(4):
        a = i * math.tau / 4 + R.uniform(-0.3, 0.3)
        tip = polar(a, R.uniform(0.09, 0.13), R.uniform(0.2, 0.26))
        pp = bez(polar(a, 0.006, 0.01), polar(a, 0.02, 0.18), tip, 4)
        body.tube(pp, [0.0055, 0.0048, 0.004, 0.0032], 4, 'StemGreen', cap1=False)
        h = polar(a, 1, 0)
        for k, rot in enumerate((-0.95, 0.0, 0.95)):
            d = (Matrix.Rotation(rot, 3, 'Z') @ h + Z * (0.24 + 0.07 * k)).normalized()
            body.leaf(tip, d, 0.1 if rot == 0 else 0.088, 0.085, 'LeafGreen' if (i + k) % 2 else 'FreshGreen',
                      segs=4, cols=2, droop=0.3, cup=0.22, serr=0.18, shape=roundl, base_w=0.15)
    berries = [(0.4, 0.17, 1.0, 'StrawberryRed'), (2.5, 0.18, 0.95, 'StrawberryRed'), (4.4, 0.16, 1.05, 'StrawberryRed'), (5.6, 0.12, 0.7, 'FreshGreen')]
    for (a, rr, sc, mat) in berries:
        c = polar(a, rr, 0.06 * sc)
        tilt = Matrix.Rotation(R.uniform(-0.35, 0.35), 3, 'X') @ Matrix.Rotation(R.uniform(-0.35, 0.35), 3, 'Y')

        def cone_shape(p, q, j, th):
            k = 1 + p.z * 0.5 if p.z < 0 else 1 - 0.12 * p.z
            return Vector((q.x * k, q.y * k, q.z))
        crop.blob(c, (0.042 * sc, 0.042 * sc, 0.05 * sc), mat, seg=10, rings=7, deform=cone_shape, rot=tilt)
        top = c + tilt @ Vector((0, 0, 0.046 * sc))
        crop.tube(bez(top, top + Vector((0, 0, 0.06)), polar(a, 0.03, 0.13), 3), 0.0025, 3, 'FreshGreen', cap1=False)
        for k in range(5):
            ka = math.tau * k / 5 + a
            crop.leaf(top, tilt @ polar(ka, 1, 0.05 + 0.07 * (k % 3)), 0.032 * sc, 0.015, 'LeafGreen' if k % 2 else 'FreshGreen',
                      segs=2, droop=0.25, cup=0.1, base_w=0.4)
        if mat == 'StrawberryRed':
            for k in range(9):
                ph = 1.35 + 0.45 * (k % 3)
                th = k * 2.2 + a
                u = Vector((math.sin(ph) * math.cos(th), math.sin(ph) * math.sin(th), math.cos(ph)))
                kk = 1 + u.z * 0.5 if u.z < 0 else 1 - 0.12 * u.z
                pos = c + tilt @ Vector((u.x * 0.042 * sc * kk, u.y * 0.042 * sc * kk, u.z * 0.05 * sc)) * 1.0
                crop.gem(pos, tilt @ Vector((u.x, u.y, u.z * 0.3)), 0.004, 0.0028, 'CornYellow', n=3)
    return body, crop


ORDERS = {
    'Wheat': (['WheatGold', 'FreshGreen'], ['CornYellow', 'WheatGold']),
    'Corn': (['LeafGreen', 'FreshGreen', 'WheatGold'], ['CornYellow', 'WheatGold', 'FreshGreen']),
    'Potato': (['StemGreen', 'FreshGreen', 'LeafGreen', 'PetalWhite', 'CornYellow'], ['PotatoBrown', 'PotatoEyes']),
    'Carrot': (['LeafGreen', 'FreshGreen'], ['CarrotOrange']),
    'Cabbage': (['FreshGreen', 'LeafGreen'], ['CabbageGreen', 'FreshGreen']),
    'Tomato': (['StemGreen', 'LeafGreen', 'FreshGreen'], ['TomatoRed', 'FreshGreen', 'LeafGreen']),
    'Strawberry': (['StemGreen', 'FreshGreen', 'LeafGreen'], ['StrawberryRed', 'CornYellow', 'FreshGreen', 'LeafGreen']),
}
BUILDERS = {'Wheat': wheat, 'Corn': corn, 'Potato': potato, 'Carrot': carrot, 'Cabbage': cabbage, 'Tomato': tomato, 'Strawberry': strawberry}


def run(kinds=None):
    report = {}
    for kind in kinds or list(BUILDERS):
        col = bpy.data.collections['Crop_' + kind]
        objs = {o.name.split('.')[0]: o for o in col.objects}
        body, crop = BUILDERS[kind]()
        ob, oc = ORDERS[kind]
        tb = commit(objs['Plant_Body'], body, ob)
        tc = commit(objs['Plant_Crop'], crop, oc)
        dims = [tuple(round(x, 2) for x in objs[k].dimensions) for k in ('Plant_Body', 'Plant_Crop')]
        report[kind] = dict(body_tris=tb, crop_tris=tc, total=tb + tc, dims=dims)
    return report
