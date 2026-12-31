"""Babanin Harac Defteri (MINI-1 #1263) FPS mini oyunu modelleri.
Blender 5.2 LTS ile calistirilir:
    blender --background --factory-startup --python Tools/make_boss_tribute_models.py

Cikti: Assets/Resources/Models/boss_*.bytes (HEM1 bicimi).
Olculer metre. Blender'da x sag, y ileri (masanin karsisi), z yukari.
Masa ust yuzeyi z = 0 olacak sekilde hizalanir.
"""
import math
import os
import struct

import bmesh
import bpy
from mathutils import Matrix, Vector

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Models")
parts = []


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()


def add(name, bm, mat, smooth=45, at=None):
    if at is not None:
        bm.transform(at)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat))
    for p in mesh.polygons:
        p.use_smooth = True
    mesh.set_sharp_from_angle(angle=math.radians(smooth))
    parts.append(obj)
    return obj


def bevel(bm, width, segments=2, edges=None):
    bmesh.ops.bevel(
        bm, geom=list(edges or bm.edges), offset=width, segments=segments,
        profile=0.5, affect="EDGES", clamp_overlap=True
    )


def box(name, c, size, mat, r=0.008, segments=2, at=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bm.transform(Matrix.Diagonal((*size, 1)))
    if r > 0:
        bevel(bm, r, segments)
    bm.transform(Matrix.Translation(c))
    return add(name, bm, mat, at=at)


def lathe(name, profile, at, mat, seg=24, smooth=50, turn=None):
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        if r < 1e-5:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            rings.append([
                bm.verts.new((r * math.cos(i * math.tau / seg), r * math.sin(i * math.tau / seg), z))
                for i in range(seg)
            ])
    for lo, hi in zip(rings, rings[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            face = [lo[i % len(lo)], lo[j % len(lo)], hi[j % len(hi)], hi[i % len(hi)]]
            face = [v for k, v in enumerate(face) if v not in face[:k]]
            if len(face) > 2:
                bm.faces.new(face)
    return add(name, bm, mat, smooth, Matrix.Translation(at) @ (turn or Matrix()))


def ellipsoid(name, center, radii, mat, rot=None, u_seg=18, v_seg=12):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u_seg, v_segments=v_seg, radius=1.0)
    m = Matrix.Translation(center) @ (rot.to_4x4() if rot is not None else Matrix()) @ Matrix.Diagonal((*radii, 1))
    bm.transform(m)
    return add(name, bm, mat, smooth=70)


def capsule(name, a, b, r, mat, r2=None, u_seg=14, v_seg=10):
    a = Vector(a)
    b = Vector(b)
    d = b - a
    length = d.length
    if length < 1e-6:
        return ellipsoid(name, a, (r, r, r), mat, u_seg=u_seg, v_seg=v_seg)
    q = d.to_track_quat("Z", "Y")
    rr = r if r2 is None else r2
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u_seg, v_segments=v_seg, radius=1.0)
    for v in bm.verts:
        t = (v.co.z + 1.0) * 0.5
        rad = r * (1.0 - t) + rr * t
        v.co.x *= rad
        v.co.y *= rad
        v.co.z *= (length * 0.5 + max(r, rr) * 0.55)
    m = Matrix.Translation((a + b) * 0.5) @ q.to_matrix().to_4x4()
    bm.transform(m)
    return add(name, bm, mat, smooth=75)


def tube(name, points, r, mat, seg=10, closed=False, at=None):
    bm = bmesh.new()
    pts = [Vector(p) for p in points]
    n = len(pts)
    rings = []
    side = None
    for i, p in enumerate(pts):
        before = pts[i - 1] if closed else pts[max(i - 1, 0)]
        after = pts[(i + 1) % n] if closed else pts[min(i + 1, n - 1)]
        d = (after - before).normalized()
        if side is None:
            side = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))).normalized()
        side = (side - d * side.dot(d)).normalized()
        up = d.cross(side)
        rings.append([
            bm.verts.new(p + (side * math.cos(k * math.tau / seg) + up * math.sin(k * math.tau / seg)) * r)
            for k in range(seg)
        ])
    for i in range(n if closed else n - 1):
        a, b_ring = rings[i], rings[(i + 1) % n]
        for k in range(seg):
            k2 = (k + 1) % seg
            bm.faces.new((a[k], a[k2], b_ring[k2], b_ring[k]))
    if not closed:
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[-1])
    return add(name, bm, mat, smooth=60, at=at)


# ---------- 1. MASA YUZEYI ----------
def make_table():
    w, d = 1.48, 1.04
    rim_h = 0.055
    # Ana alt tabla
    box("alt_tabla", (0, 0, -0.042), (w, d, 0.06), "WoodDark", r=0.012, segments=3)
    # Cuha oyun alani (z = 0 ust yuzey)
    box("cuha", (0, 0, -0.008), (w - 0.14, d - 0.14, 0.016), "FeltGreen", r=0.004, segments=2)
    # Ince pirinc bordur cercevesi
    bw, bd = (w - 0.13) * 0.5, (d - 0.13) * 0.5
    tube("pirinc_bordur", [(-bw, -bd, 0.001), (bw, -bd, 0.001), (bw, bd, 0.001), (-bw, bd, 0.001)], 0.004, "GoldDark", seg=8, closed=True)
    # 4 adet kalin ahsap cerceve kenari (yuksek kenarlik)
    rail_w = 0.075
    box("kenar_on", (0, -d * 0.5 + rail_w * 0.5, -0.005), (w, rail_w, rim_h), "GrainDark", r=0.014, segments=3)
    box("kenar_arka", (0, d * 0.5 - rail_w * 0.5, -0.005), (w, rail_w, rim_h), "GrainDark", r=0.014, segments=3)
    box("kenar_sol", (-w * 0.5 + rail_w * 0.5, 0, -0.005), (rail_w, d - rail_w * 1.6, rim_h), "GrainDark", r=0.014, segments=3)
    box("kenar_sag", (w * 0.5 - rail_w * 0.5, 0, -0.005), (rail_w, d - rail_w * 1.6, rim_h), "GrainDark", r=0.014, segments=3)
    # Kose pirinc plakalar
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(f"kose_{sx}_{sy}", (sx * (w * 0.5 - 0.032), sy * (d * 0.5 - 0.032), 0.021), (0.068, 0.068, 0.008), "GoldDark", r=0.003, segments=2)
    # Masa ayaklari (karanliga inen oymali ayaklar)
    for sx in (-1, 1):
        for sy in (-1, 1):
            lathe(
                f"ayak_{sx}_{sy}",
                [(0, -0.75), (0.032, -0.75), (0.042, -0.58), (0.028, -0.40), (0.048, -0.22), (0.044, -0.07), (0, -0.07)],
                (sx * (w * 0.5 - 0.11), sy * (d * 0.5 - 0.11), 0), "WoodDark", seg=16
            )
    # Masanin kosesinde pirinc kulluk
    ax, ay = -0.46, 0.18
    lathe("kulluk_dis", [(0, 0), (0.055, 0), (0.058, 0.012), (0.052, 0.024), (0.038, 0.024), (0.035, 0.008), (0, 0.008)], (ax, ay, 0), "GoldDark", seg=20)


# ---------- 2. TEPE LAMBASI ----------
def make_lamp():
    # Merkez (0, 0, 0) abajurun alt agzi olacak sekilde, yukari dogru kurulur
    # Kablo
    tube("kablo", [(0, 0, 0.20), (0, 0, 1.40)], 0.006, "Black", seg=8)
    # Pirinc duy ve boyun
    lathe("duy", [(0, 0.06), (0.026, 0.06), (0.030, 0.10), (0.028, 0.16), (0.018, 0.21), (0, 0.21)], (0, 0, 0), "GoldDark", seg=20)
    # Yesil emaye abajur dis kabuk
    lathe("abajur_dis", [(0.23, 0.0), (0.225, 0.015), (0.17, 0.07), (0.09, 0.115), (0.034, 0.135), (0.032, 0.145)], (0, 0, 0), "GreenDark", seg=28)
    # Ic yansitici krem astar
    lathe("abajur_ic", [(0.222, 0.002), (0.165, 0.066), (0.085, 0.108), (0.03, 0.125)], (0, 0, 0), "Cream", seg=28)
    # Alt pirinc cember
    tube("abajur_halka", [(0.228 * math.cos(a), 0.228 * math.sin(a), 0.002) for a in (math.tau * k / 32 for k in range(32))], 0.005, "Gold", seg=8, closed=True)
    # Parlayan sicak ampul
    ellipsoid("ampul", (0, 0, 0.042), (0.034, 0.034, 0.046), "GlowWarm", u_seg=16, v_seg=12)


# ---------- 3. HARAC DEFTERI ----------
def make_ledger():
    # Kapali/yari aralik kalin harac defteri (z = 0 ustunde)
    lw, ld, lh = 0.24, 0.32, 0.036
    # Alt kapak
    box("kapak_alt", (0, 0, 0.003), (lw, ld, 0.006), "LeatherDark", r=0.002, segments=2)
    # Sayfa blogu
    box("sayfalar", (0.005, 0, 0.018), (lw - 0.018, ld - 0.014, 0.024), "Cream", r=0.002, segments=2)
    # Ust kapak (cok hafif egimli)
    box("kapak_ust", (0, 0, 0.033), (lw, ld, 0.006), "LeatherDark", r=0.002, segments=2)
    # Sirt kismi (sol kenar, kaburgalı)
    box("sirt", (-lw * 0.5 + 0.004, 0, 0.018), (0.014, ld, lh), "Leather", r=0.005, segments=2)
    for k in range(-2, 3):
        box(f"kaburga_{k}", (-lw * 0.5 + 0.001, k * 0.055, 0.018), (0.016, 0.012, lh + 0.002), "GoldDark", r=0.002, segments=2)
    # Sag ust ve alt pirinc kosebent
    for sy in (-1, 1):
        box(f"kose_{sy}", (lw * 0.5 - 0.016, sy * (ld * 0.5 - 0.016), 0.034), (0.034, 0.034, 0.007), "GoldDark", r=0.002, segments=2)
    # Kapak ustu pirinc plaka
    box("etiket", (0.01, 0.04, 0.0365), (0.095, 0.048, 0.002), "Gold", r=0.001, segments=1)
    # Kirmizi kurdele ayrac
    tube("kurdele", [(0.02, -ld * 0.5 + 0.01, 0.016), (0.025, -ld * 0.5 - 0.025, 0.004), (0.035, -ld * 0.5 - 0.06, 0.0015)], 0.004, "RedDark", seg=6)
    # Defterin yaninda dolma kalem
    capsule("kalem_govde", (0.145, -0.08, 0.006), (0.155, 0.07, 0.006), 0.0055, "Black")
    capsule("kalem_uc", (0.155, 0.07, 0.006), (0.158, 0.095, 0.006), 0.0045, "Gold", r2=0.001)


# ---------- 4. OYUN KARTI ----------
def make_card():
    # Ince yuvarlatilmis oyun karti: ust yuzu krem, alt yuzu koyu bordo/altin
    w, d, h = 0.068, 0.096, 0.0016
    box("kart_govde", (0, 0, h * 0.5), (w, d, h), "Cream", r=0.0005, segments=1)
    box("kart_arka", (0, 0, -0.0001), (w - 0.006, d - 0.006, 0.0006), "WallVelvet", r=0.0002, segments=1)
    box("kart_cerceve", (0, 0, h + 0.0001), (w - 0.01, d - 0.01, 0.0003), "RedDark", r=0.0001, segments=1)


# ---------- 5. BABANIN FIGURU (KARANLIKTA SILUET) ----------
def make_figure():
    # Merkez (0, 0, 0) oturan gobek/gogus hizasi, y = 0 on taraf
    # Govde / ceket
    ellipsoid("ceket_govde", (0, 0.02, 0.05), (0.21, 0.14, 0.27), "Charcoal", u_seg=20, v_seg=14)
    # Genis omuzlar
    ellipsoid("omuz_sol", (-0.19, 0.02, 0.23), (0.09, 0.095, 0.085), "Charcoal")
    ellipsoid("omuz_sag", (0.19, 0.02, 0.23), (0.09, 0.095, 0.085), "Charcoal")
    # Ceket yakasi (iki yan)
    box("yaka_sol", (-0.065, -0.10, 0.19), (0.055, 0.025, 0.19), "Black", r=0.006, at=Matrix.Rotation(math.radians(-18), 4, "Y"))
    box("yaka_sag", (0.065, -0.10, 0.19), (0.055, 0.025, 0.19), "Black", r=0.006, at=Matrix.Rotation(math.radians(18), 4, "Y"))
    # Gomlek ve kravat
    box("gomlek", (0, -0.105, 0.20), (0.075, 0.02, 0.18), "White", r=0.005)
    box("kravat", (0, -0.118, 0.17), (0.032, 0.012, 0.17), "RedDark", r=0.004)
    # Boyun ve kafa
    capsule("boyun", (0, 0.01, 0.28), (0, -0.01, 0.36), 0.058, "Skin3")
    ellipsoid("kafa", (0, -0.015, 0.43), (0.092, 0.105, 0.118), "Skin3", u_seg=22, v_seg=16)
    # Burun ve cene hatti
    ellipsoid("burun", (0, -0.118, 0.425), (0.014, 0.022, 0.022), "Skin3")
    ellipsoid("biyik", (0, -0.112, 0.395), (0.032, 0.012, 0.008), "Hair6")
    # Fotr sapka (1980'ler mafya babasi silueti)
    lathe("sapka_siper", [(0.085, 0.495), (0.165, 0.488), (0.168, 0.493), (0.085, 0.502)], (0, -0.015, 0), "Black", seg=28)
    lathe("sapka_tepe", [(0.095, 0.495), (0.092, 0.555), (0.072, 0.595), (0.0, 0.598)], (0, -0.015, 0), "Charcoal", seg=24)
    lathe("sapka_serit", [(0.096, 0.498), (0.094, 0.522)], (0, -0.015, 0), "GoldDark", seg=24)
    # Sol kol masaya uzanir
    capsule("sol_kol", (-0.21, 0.02, 0.20), (-0.18, -0.22, 0.04), 0.052, "Charcoal", r2=0.042)


# ---------- 6. BABANIN ELI ----------
def make_hand():
    # Merkez (0, 0, 0) bilek, el -y (oyuncuya) dogru uzanir, avuc asagi (-z) bakar
    # Ceket kolu ve gomlek manseti
    capsule("kol", (0, 0.14, 0.022), (0, 0.025, 0.018), 0.044, "Charcoal", r2=0.040)
    capsule("manset", (0, 0.035, 0.018), (0, 0.005, 0.016), 0.035, "White", r2=0.034)
    ellipsoid("kol_dugmesi", (0.034, 0.018, 0.016), (0.006, 0.008, 0.008), "Gold")
    # Avuc
    ellipsoid("avuc", (0, -0.036, 0.016), (0.040, 0.042, 0.018), "Skin3")
    ellipsoid("bogum_yastigi", (0, -0.068, 0.015), (0.038, 0.016, 0.014), "Skin3")
    # 4 parmak (isaret, orta, yuzuk, serce) hafif kivrik masaya dogru
    xs = [-0.030, -0.010, 0.011, 0.030]
    lens = [0.046, 0.052, 0.047, 0.036]
    rads = [0.0088, 0.0092, 0.0086, 0.0078]
    for i in range(4):
        bx = xs[i]
        p0 = (bx, -0.068, 0.015)
        p1 = (bx * 1.05, -0.068 - lens[i] * 0.52, 0.013)
        p2 = (bx * 1.08, -0.068 - lens[i] * 0.98, 0.004)
        capsule(f"parmak_{i}_a", p0, p1, rads[i], "Skin3")
        capsule(f"parmak_{i}_b", p1, p2, rads[i] * 0.86, "Skin3", r2=rads[i] * 0.72)
    # Basparmak ic tarafa (-x) acik
    capsule("basparmak_a", (-0.034, -0.024, 0.014), (-0.052, -0.052, 0.010), 0.0105, "Skin3")
    capsule("basparmak_b", (-0.052, -0.052, 0.010), (-0.060, -0.078, 0.006), 0.0092, "Skin3", r2=0.0078)


# ---------- 7. ALTIN MUHUR YUZUGU (AYRI PARCA: BLOFTE DONER) ----------
def make_ring():
    # Parmagin cevresinde donen kalin altin muhur yuzugu (merkez 0,0,0)
    r = 0.0115
    tube("yuzuk_halka", [(r * math.cos(a), 0, r * math.sin(a)) for a in (math.tau * k / 24 for k in range(24))], 0.0032, "Gold", seg=10, closed=True)
    # Ust muhur yuzeyi + yakut tas
    box("muhur_tabla", (0, 0, r + 0.002), (0.012, 0.012, 0.0045), "GoldDark", r=0.0015, segments=2)
    box("muhur_tas", (0, 0, r + 0.0042), (0.0075, 0.0075, 0.0022), "RedDark", r=0.0006, segments=1)


# ---------- EXPORT (HEM1) ----------
def save(name):
    deps = bpy.context.evaluated_depsgraph_get()
    slots, verts, tris, index = [], [], [], {}
    for obj in parts:
        mesh = obj.evaluated_get(deps).to_mesh()
        slot = obj.data.materials[0].name
        if slot not in slots:
            slots.append(slot)
        mesh.calc_loop_triangles()
        normals = mesh.corner_normals
        for t in mesh.loop_triangles:
            if t.area < 1e-10:
                continue
            ids = []
            for loop, v in zip(t.loops, t.vertices):
                p = obj.matrix_world @ mesh.vertices[v].co
                n = normals[loop].vector
                key = (round(p.x, 5), round(p.z, 5), round(p.y, 5), round(n.x * 32767), round(n.z * 32767), round(n.y * 32767))
                if key not in index:
                    index[key] = len(verts)
                    verts.append(key)
                ids.append(index[key])
            tris.append((ids[0], ids[2], ids[1], slots.index(slot)))
    os.makedirs(OUT, exist_ok=True)
    out_path = os.path.join(OUT, name + ".bytes")
    with open(out_path, "wb") as f:
        f.write(b"HEM1")
        f.write(struct.pack("<B", len(slots)))
        for s in slots:
            f.write(struct.pack("<B", len(s)) + s.encode("ascii"))
        f.write(struct.pack("<ii", len(verts), len(tris)))
        for v in verts:
            f.write(struct.pack("<3f3h", *v))
        for t in tris:
            f.write(struct.pack("<3HB", *t))
    print(f"MODEL {name}: {len(parts)} parca, {len(verts)} nokta, {len(tris)} ucgen, {slots}")


MODELS = (
    ("boss_table", make_table),
    ("boss_lamp", make_lamp),
    ("boss_ledger", make_ledger),
    ("boss_card", make_card),
    ("boss_figure", make_figure),
    ("boss_hand", make_hand),
    ("boss_ring", make_ring),
)

for name, builder in MODELS:
    reset_scene()
    builder()
    bpy.context.view_layer.update()
    save(name)
