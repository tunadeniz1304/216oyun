"""Babanin Harac Defteri (MINI-1 #1263 / MODEL-BOSS-1 #1297) FPS mini oyunu modelleri.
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


def box(name, c, size, mat, r=0.008, segments=2, at=None, smooth=45):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bm.transform(Matrix.Diagonal((*size, 1)))
    if r > 0:
        bevel(bm, r, segments)
    bm.transform(Matrix.Translation(c))
    return add(name, bm, mat, smooth=smooth, at=at)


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


def tube(name, points, r, mat, seg=10, closed=False, at=None, radii=None):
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
        rad = radii[i] if radii is not None else r
        rings.append([
            bm.verts.new(p + (side * math.cos(k * math.tau / seg) + up * math.sin(k * math.tau / seg)) * rad)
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


def disc(name, center, r, h, mat, seg=24, bevel_w=0.0005, at=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r, depth=h)
    if bevel_w > 0:
        bevel(bm, bevel_w, segments=1)
    bm.transform(Matrix.Translation(center))
    return add(name, bm, mat, smooth=50, at=at)


# ---------- 1. MASA YUZEYI ----------
def make_table():
    w, d = 1.48, 1.04
    rim_h = 0.056
    # Ana alt tabla
    box("alt_tabla", (0, 0, -0.044), (w, d, 0.06), "WoodDark", r=0.012, segments=3)
    # Cuha oyun alani (z = 0 ust yuzey)
    box("cuha", (0, 0, -0.008), (w - 0.14, d - 0.14, 0.016), "FeltGreen", r=0.004, segments=2)
    # Ic cuha cizgi cercevesi (ince altin/pirinc serit)
    bw, bd = (w - 0.15) * 0.5, (d - 0.15) * 0.5
    tube("pirinc_bordur", [(-bw, -bd, 0.0008), (bw, -bd, 0.0008), (bw, bd, 0.0008), (-bw, bd, 0.0008)], 0.0038, "GoldDark", seg=8, closed=True)
    # 4 adet kalin ahsap + deri kol dayama cercevesi
    rail_w = 0.075
    box("kenar_on", (0, -d * 0.5 + rail_w * 0.5, -0.005), (w, rail_w, rim_h), "GrainDark", r=0.014, segments=3)
    box("kenar_arka", (0, d * 0.5 - rail_w * 0.5, -0.005), (w, rail_w, rim_h), "GrainDark", r=0.014, segments=3)
    box("kenar_sol", (-w * 0.5 + rail_w * 0.5, 0, -0.005), (rail_w, d - rail_w * 1.6, rim_h), "GrainDark", r=0.014, segments=3)
    box("kenar_sag", (w * 0.5 - rail_w * 0.5, 0, -0.005), (rail_w, d - rail_w * 1.6, rim_h), "GrainDark", r=0.014, segments=3)
    # Deri ust kol dayama seridi
    box("deri_on", (0, -d * 0.5 + rail_w * 0.5, 0.021), (w - 0.14, rail_w * 0.62, 0.010), "LeatherDark", r=0.004, segments=2)
    box("deri_arka", (0, d * 0.5 - rail_w * 0.5, 0.021), (w - 0.14, rail_w * 0.62, 0.010), "LeatherDark", r=0.004, segments=2)
    # Kose pirinc plakalar + percinler
    for sx in (-1, 1):
        for sy in (-1, 1):
            cx, cy = sx * (w * 0.5 - 0.032), sy * (d * 0.5 - 0.032)
            box(f"kose_{sx}_{sy}", (cx, cy, 0.022), (0.068, 0.068, 0.008), "GoldDark", r=0.003, segments=2)
            ellipsoid(f"percin_{sx}_{sy}", (cx - sx * 0.016, cy - sy * 0.016, 0.0265), (0.004, 0.004, 0.0025), "Gold", u_seg=10, v_seg=6)
    # Masa ayaklari (karanliga inen oymali ayaklar)
    for sx in (-1, 1):
        for sy in (-1, 1):
            lathe(
                f"ayak_{sx}_{sy}",
                [(0, -0.75), (0.032, -0.75), (0.042, -0.58), (0.028, -0.40), (0.048, -0.22), (0.044, -0.07), (0, -0.07)],
                (sx * (w * 0.5 - 0.11), sy * (d * 0.5 - 0.11), 0), "WoodDark", seg=16
            )
    # Masanin solunda pirinc kulluk ve puro
    ax, ay = -0.46, 0.18
    lathe("kulluk_dis", [(0, 0), (0.054, 0), (0.058, 0.012), (0.052, 0.024), (0.038, 0.024), (0.035, 0.008), (0, 0.008)], (ax, ay, 0), "GoldDark", seg=20)
    capsule("puro_govde", (ax - 0.015, ay - 0.015, 0.026), (ax + 0.058, ay + 0.035, 0.014), 0.0072, "Leather", r2=0.0068, u_seg=12, v_seg=8)
    capsule("puro_kul", (ax - 0.015, ay - 0.015, 0.026), (ax - 0.026, ay - 0.022, 0.028), 0.0070, "BeigeDark", r2=0.0058, u_seg=10, v_seg=6)
    ellipsoid("puro_kor", (ax - 0.026, ay - 0.022, 0.028), (0.0052, 0.0052, 0.0045), "GlowRed", u_seg=10, v_seg=6)
    # Masanin saginda deri altlik + viski bardagi
    gx, gy = 0.44, 0.17
    disc("altlik", (gx, gy, 0.002), 0.048, 0.004, "LeatherDark", seg=20, bevel_w=0.0006)
    lathe("bardak_viski", [(0, 0.008), (0.030, 0.008), (0.032, 0.034), (0, 0.034)], (gx, gy, 0), "BottleAmber", seg=20)
    lathe("bardak_cam", [(0.034, 0.004), (0.036, 0.072), (0.033, 0.072), (0.031, 0.010), (0, 0.010), (0, 0.004)], (gx, gy, 0), "GlassClear", seg=22)


# ---------- 2. TEPE LAMBASI ----------
def make_lamp():
    # Kablo + tavan rozeti
    tube("kablo", [(0, 0, 0.20), (0, 0, 1.40)], 0.006, "Black", seg=8)
    # Pirinc duy, boyun ve dekoratif halka
    lathe("duy", [(0, 0.06), (0.026, 0.06), (0.032, 0.09), (0.030, 0.16), (0.022, 0.19), (0.016, 0.22), (0, 0.22)], (0, 0, 0), "GoldDark", seg=22)
    # Yesil emaye abajur dis kabuk
    lathe("abajur_dis", [(0.235, 0.0), (0.228, 0.018), (0.175, 0.072), (0.095, 0.118), (0.035, 0.136), (0.033, 0.148)], (0, 0, 0), "GreenDark", seg=32)
    # Ic yansitici krem astar
    lathe("abajur_ic", [(0.226, 0.002), (0.168, 0.067), (0.088, 0.110), (0.03, 0.126)], (0, 0, 0), "Cream", seg=32)
    # Alt pirinc cember
    tube("abajur_halka", [(0.232 * math.cos(a), 0.232 * math.sin(a), 0.002) for a in (math.tau * k / 32 for k in range(32))], 0.0055, "Gold", seg=8, closed=True)
    # Cekme zinciri ve pirinc topuz
    tube("zincir", [(0.026, -0.02, 0.10), (0.032, -0.025, 0.01), (0.034, -0.026, -0.05)], 0.0018, "GoldDark", seg=6)
    ellipsoid("zincir_topuz", (0.034, -0.026, -0.058), (0.006, 0.006, 0.009), "Gold", u_seg=10, v_seg=8)
    # Parlayan sicak ampul
    ellipsoid("ampul", (0, 0, 0.042), (0.034, 0.034, 0.046), "GlowWarm", u_seg=16, v_seg=12)


# ---------- 3. HARAC DEFTERI ----------
def make_ledger():
    lw, ld, lh = 0.24, 0.32, 0.036
    # Alt kapak
    box("kapak_alt", (0, 0, 0.003), (lw, ld, 0.006), "LeatherDark", r=0.002, segments=2)
    # Sayfa blogu
    box("sayfalar", (0.005, 0, 0.018), (lw - 0.018, ld - 0.014, 0.024), "Cream", r=0.002, segments=2)
    # Ust kapak
    box("kapak_ust", (0, 0, 0.033), (lw, ld, 0.006), "LeatherDark", r=0.002, segments=2)
    # Sirt kismi (sol kenar, kaburgali)
    box("sirt", (-lw * 0.5 + 0.004, 0, 0.018), (0.014, ld, lh), "Leather", r=0.005, segments=2)
    for k in range(-2, 3):
        box(f"kaburga_{k}", (-lw * 0.5 + 0.001, k * 0.055, 0.018), (0.016, 0.012, lh + 0.002), "GoldDark", r=0.002, segments=2)
    # Sag ust ve alt pirinc kosebent + kilit tokasi
    for sy in (-1, 1):
        box(f"kose_{sy}", (lw * 0.5 - 0.016, sy * (ld * 0.5 - 0.016), 0.034), (0.034, 0.034, 0.007), "GoldDark", r=0.002, segments=2)
    box("kilit_toka", (lw * 0.5 + 0.002, 0, 0.020), (0.010, 0.032, 0.026), "Gold", r=0.002, segments=2)
    # Kapak ustu pirinc plaka
    box("etiket", (0.01, 0.04, 0.0366), (0.098, 0.048, 0.002), "Gold", r=0.0008, segments=1)
    # Kirmizi muhur mumu + kurdele ayrac
    disc("muhur_mum", (0.025, -0.055, 0.0375), 0.018, 0.003, "RedDark", seg=16, bevel_w=0.0008)
    tube("kurdele", [(0.02, -ld * 0.5 + 0.01, 0.016), (0.025, -ld * 0.5 - 0.025, 0.004), (0.035, -ld * 0.5 - 0.06, 0.0015)], 0.004, "RedDark", seg=6)
    # Defterin yaninda dolma kalem
    capsule("kalem_govde", (0.145, -0.08, 0.006), (0.155, 0.07, 0.006), 0.0055, "Black")
    box("kalem_halka", (0.152, 0.03, 0.006), (0.012, 0.006, 0.012), "Gold", r=0.001, segments=1)
    capsule("kalem_uc", (0.155, 0.07, 0.006), (0.158, 0.095, 0.006), 0.0045, "Gold", r2=0.001)


# ---------- 4. OYUN KARTI ----------
def make_card():
    # Ince yuvarlatilmis oyun karti: ust yuzu krem + desen, alt yuzu bordo + altin arka desen
    w, d, h = 0.068, 0.096, 0.0018
    box("kart_govde", (0, 0, h * 0.5), (w, d, h), "Cream", r=0.0006, segments=1)
    # Arka yuz (baba kartlari kapaliyken gorunur)
    box("kart_arka", (0, 0, -0.0002), (w - 0.005, d - 0.005, 0.0005), "WallVelvet", r=0.0002, segments=1)
    box("kart_arka_altin", (0, 0, -0.0005), (w - 0.014, d - 0.014, 0.0003), "GoldDark", r=0.0001, segments=1)
    box("kart_arka_orta", (0, 0, -0.0007), (0.018, 0.018, 0.0003), "Gold", r=0.0001, segments=1, at=Matrix.Rotation(math.radians(45), 4, "Z"))
    # On yuz cerceve ve orta simge
    box("kart_on_cerceve", (0, 0, h + 0.0002), (w - 0.010, d - 0.010, 0.0003), "RedDark", r=0.0001, segments=1)
    box("kart_on_ic", (0, 0, h + 0.0004), (w - 0.014, d - 0.014, 0.0002), "Cream", r=0.0001, segments=1)
    box("kart_on_simge", (0, 0, h + 0.0006), (0.016, 0.016, 0.0003), "RedDark", r=0.0001, segments=1, at=Matrix.Rotation(math.radians(45), 4, "Z"))


# ---------- 5. KUMAR FISLERI ----------
def add_chip(name, center, base_mat, stripe_mat, tilt_x=0.0, tilt_y=0.0):
    r, h = 0.021, 0.0038
    rot = Matrix.Rotation(math.radians(tilt_x), 4, "X") @ Matrix.Rotation(math.radians(tilt_y), 4, "Y")
    at = Matrix.Translation(center) @ rot
    disc(name + "_govde", (0, 0, h * 0.5), r, h, base_mat, seg=20, bevel_w=0.0004, at=at)
    # Kenar cizgileri (4 adet karsilikli serit)
    for k in range(4):
        ang = k * math.pi * 0.5
        box(
            f"{name}_serit_{k}", (0, 0, h * 0.5), (0.006, r * 2.02, h * 0.72), stripe_mat,
            r=0.0002, segments=1, at=at @ Matrix.Rotation(ang, 4, "Z")
        )
    # Ic halka
    disc(name + "_ic", (0, 0, h + 0.0001), r * 0.56, 0.0003, stripe_mat, seg=16, bevel_w=0, at=at)


def make_chips():
    # Uc farkli yukseklikte fis yigini + 2 yan yatmis fis
    stacks = [
        ((-0.032, 0.012), 6, "RedDark", "Cream"),
        ((0.018, 0.022), 4, "Charcoal", "Gold"),
        ((0.004, -0.026), 5, "GoldDark", "Black"),
    ]
    for idx, ((sx, sy), count, bmat, smat) in enumerate(stacks):
        for i in range(count):
            jx = math.sin(i * 1.9 + idx) * 0.0012
            jy = math.cos(i * 2.3 + idx) * 0.0012
            add_chip(f"fis_{idx}_{i}", (sx + jx, sy + jy, i * 0.0039), bmat, smat)
    # Yiginin yaninda iki serbest fis
    add_chip("fis_serbest_0", (-0.056, -0.024, 0.000), "RedDark", "Cream")
    add_chip("fis_serbest_1", (-0.044, -0.038, 0.007), "Charcoal", "Gold", tilt_x=18, tilt_y=-12)


# ---------- 6. BABANIN FIGURU (KARANLIKTA TAKIM ELBISE + SAAT + SAPKA) ----------
def make_figure():
    # Merkez (0, 0, 0) oturan gobek/gogus hizasi, y = -on taraf
    # Govde / ceket + yelek
    ellipsoid("ceket_govde", (0, 0.02, 0.05), (0.215, 0.14, 0.27), "Charcoal", u_seg=22, v_seg=14)
    ellipsoid("yelek", (0, -0.075, 0.09), (0.115, 0.06, 0.17), "WallCharcoal", u_seg=16, v_seg=12)
    # Genis omuzlar
    ellipsoid("omuz_sol", (-0.195, 0.02, 0.23), (0.092, 0.095, 0.085), "Charcoal")
    ellipsoid("omuz_sag", (0.195, 0.02, 0.23), (0.092, 0.095, 0.085), "Charcoal")
    # Ceket yakasi (sivri yaka gorunumu)
    box("yaka_sol", (-0.068, -0.10, 0.185), (0.058, 0.026, 0.20), "Black", r=0.006, at=Matrix.Rotation(math.radians(-18), 4, "Y"))
    box("yaka_sag", (0.068, -0.10, 0.185), (0.058, 0.026, 0.20), "Black", r=0.006, at=Matrix.Rotation(math.radians(18), 4, "Y"))
    # Mendil cebi ve ipek mendil
    box("cep_mendil", (0.11, -0.118, 0.17), (0.036, 0.012, 0.018), "Cream", r=0.002, at=Matrix.Rotation(math.radians(8), 4, "Z"))
    # Gomlek, kravat dugumu ve kravat ignesi
    box("gomlek", (0, -0.105, 0.205), (0.078, 0.022, 0.18), "White", r=0.005)
    ellipsoid("kravat_dugum", (0, -0.122, 0.262), (0.018, 0.012, 0.018), "RedDark")
    box("kravat", (0, -0.120, 0.168), (0.034, 0.012, 0.17), "RedDark", r=0.004)
    box("kravat_igne", (0.004, -0.127, 0.175), (0.028, 0.004, 0.005), "Gold", r=0.001)
    # Ceket dugmeleri
    for bz in (0.07, 0.00):
        ellipsoid(f"dugme_{bz}", (0, -0.124, bz), (0.009, 0.005, 0.009), "GoldDark", u_seg=10, v_seg=8)
    # Boyun ve sekillendirilmis kafa (golgede ciddiyet)
    capsule("boyun", (0, 0.01, 0.28), (0, -0.01, 0.36), 0.058, "Skin3")
    ellipsoid("kafa", (0, -0.015, 0.43), (0.092, 0.105, 0.118), "Skin3", u_seg=22, v_seg=16)
    ellipsoid("cene", (0, -0.052, 0.365), (0.058, 0.058, 0.045), "Skin3", u_seg=16, v_seg=12)
    ellipsoid("kas_kemeri", (0, -0.108, 0.455), (0.064, 0.018, 0.014), "Skin3", u_seg=14, v_seg=8)
    ellipsoid("burun", (0, -0.120, 0.422), (0.014, 0.024, 0.022), "Skin3")
    ellipsoid("biyik", (0, -0.114, 0.392), (0.034, 0.012, 0.008), "Hair6")
    for sx in (-1, 1):
        ellipsoid(f"kulak_{sx}", (sx * 0.092, -0.010, 0.425), (0.014, 0.022, 0.030), "Skin3", u_seg=10, v_seg=8)
    # Fotr sapka (one egik, gozleri golgede birakir)
    hat_rot = Matrix.Translation((0, -0.015, 0.495)) @ Matrix.Rotation(math.radians(8), 4, "X") @ Matrix.Translation((0, 0.015, -0.495))
    lathe("sapka_siper", [(0.085, 0.495), (0.168, 0.486), (0.172, 0.491), (0.085, 0.502)], (0, -0.015, 0), "Black", seg=28, turn=hat_rot)
    lathe("sapka_tepe", [(0.095, 0.495), (0.092, 0.555), (0.072, 0.595), (0.0, 0.596)], (0, -0.015, 0), "Charcoal", seg=24, turn=hat_rot)
    lathe("sapka_serit", [(0.096, 0.498), (0.094, 0.522)], (0, -0.015, 0), "GoldDark", seg=24, turn=hat_rot)
    # Sol kol: dirsek kivrimi, manset, altin kol saati ve masaya dayali sol el
    capsule("sol_kol_ust", (-0.21, 0.02, 0.20), (-0.24, -0.11, 0.07), 0.052, "Charcoal", r2=0.044)
    capsule("sol_kol_alt", (-0.24, -0.11, 0.07), (-0.19, -0.26, 0.02), 0.044, "Charcoal", r2=0.039)
    capsule("sol_manset", (-0.19, -0.26, 0.02), (-0.178, -0.295, 0.015), 0.035, "White", r2=0.034)
    # Sol bilekte altin saat
    capsule("sol_saat_kayis", (-0.184, -0.280, 0.018), (-0.178, -0.298, 0.015), 0.0365, "LeatherDark", r2=0.0365)
    ellipsoid("sol_saat_kasa", (-0.165, -0.292, 0.046), (0.016, 0.018, 0.008), "Gold", u_seg=14, v_seg=10)
    ellipsoid("sol_saat_kadran", (-0.165, -0.292, 0.051), (0.012, 0.014, 0.003), "Cream", u_seg=12, v_seg=8)
    # Sol el
    ellipsoid("sol_avuc", (-0.170, -0.328, 0.012), (0.036, 0.038, 0.016), "Skin3")
    for k in range(4):
        fx = -0.195 + k * 0.017
        capsule(f"sol_parmak_{k}", (fx, -0.355, 0.011), (fx + 0.005, -0.395, 0.004), 0.008, "Skin3", r2=0.0065)
    # Sag ust kol (BossHand'e baglanan omuz-dirsek kismi)
    capsule("sag_kol_ust", (0.21, 0.02, 0.20), (0.23, -0.14, 0.08), 0.052, "Charcoal", r2=0.045)


# ---------- 7. BABANIN ELI VE KOLU (EKLEMLI PARMAKLAR, MANSET, KOL DUGMESI) ----------
def make_hand():
    # Merkez (0, 0, 0) bilek; el -y (oyuncuya) dogru uzanir, avuc asagi (-z) bakar.
    # Ceket kolu (dirsekten bilege dogal kivrim)
    capsule("kol_dirsek", (0.025, 0.26, 0.068), (0.008, 0.14, 0.032), 0.049, "Charcoal", r2=0.045)
    capsule("kol_bilek", (0.008, 0.14, 0.032), (0, 0.025, 0.018), 0.045, "Charcoal", r2=0.041)
    # Gomlek manseti ve altin kol dugmesi
    capsule("manset", (0, 0.036, 0.018), (0, 0.004, 0.016), 0.036, "White", r2=0.035)
    ellipsoid("kol_dugmesi", (0.035, 0.018, 0.016), (0.0065, 0.0085, 0.0085), "Gold")
    # Bilek gecisi ve anatomik avuc + kas yastigi
    ellipsoid("bilek_ten", (0, -0.006, 0.016), (0.031, 0.016, 0.015), "Skin3")
    ellipsoid("avuc", (0, -0.038, 0.017), (0.041, 0.042, 0.018), "Skin3")
    ellipsoid("avuc_tenar", (-0.025, -0.028, 0.012), (0.018, 0.024, 0.015), "Skin3")
    ellipsoid("avuc_hipotenar", (0.027, -0.036, 0.013), (0.015, 0.026, 0.014), "Skin3")
    ellipsoid("bogum_yastigi", (0, -0.068, 0.016), (0.039, 0.015, 0.014), "Skin3")

    # 4 parmak (isaret, orta, yuzuk, serce): 3 bogum + eklem sisleri + tirnaklar
    # NOT: Yuzuk parmagi (i=2) yuzugun tam oturup donebilmesi icin x=0.011 dogrultusunda duz tutulur.
    xs = [-0.030, -0.010, 0.011, 0.030]
    lens = [0.050, 0.056, 0.051, 0.040]
    rads = [0.0088, 0.0092, 0.0086, 0.0078]
    fan = [-0.06, -0.015, 0.0, 0.07]
    for i in range(4):
        bx = xs[i]
        L = lens[i]
        r = rads[i]
        f = fan[i]
        p0 = Vector((bx, -0.068, 0.015))
        p1 = Vector((bx + f * L * 0.45, -0.068 - L * 0.48, 0.0135))
        p2 = Vector((bx + f * L * 0.80, -0.068 - L * 0.78, 0.0095))
        p3 = Vector((bx + f * L * 1.00, -0.068 - L * 1.02, 0.0038))
        # Eklemler
        ellipsoid(f"eklem_mcp_{i}", p0, (r * 1.06, r * 1.05, r * 1.02), "Skin3", u_seg=10, v_seg=8)
        capsule(f"parmak_{i}_a", p0, p1, r, "Skin3", r2=r * 0.92, u_seg=12, v_seg=8)
        ellipsoid(f"eklem_pip_{i}", p1, (r * 0.96, r * 0.96, r * 0.94), "Skin3", u_seg=10, v_seg=8)
        capsule(f"parmak_{i}_b", p1, p2, r * 0.88, "Skin3", r2=r * 0.80, u_seg=12, v_seg=8)
        ellipsoid(f"eklem_dip_{i}", p2, (r * 0.84, r * 0.84, r * 0.82), "Skin3", u_seg=10, v_seg=8)
        capsule(f"parmak_{i}_c", p2, p3, r * 0.78, "Skin3", r2=r * 0.66, u_seg=12, v_seg=8)
        # Tirnak
        ellipsoid(f"tirnak_{i}", (p3.x, p3.y + 0.003, p3.z + r * 0.50), (r * 0.52, 0.0052, 0.0018), "Cream", u_seg=10, v_seg=6)

    # Basparmak ic tarafa (-x) acik, 2 bogum + tirnak
    t0 = Vector((-0.033, -0.024, 0.014))
    t1 = Vector((-0.052, -0.050, 0.010))
    t2 = Vector((-0.062, -0.077, 0.005))
    ellipsoid("basparmak_eklem", t1, (0.0102, 0.0102, 0.0095), "Skin3", u_seg=10, v_seg=8)
    capsule("basparmak_a", t0, t1, 0.0105, "Skin3", r2=0.0096)
    capsule("basparmak_b", t1, t2, 0.0092, "Skin3", r2=0.0076)
    ellipsoid("basparmak_tirnak", (t2.x - 0.001, t2.y + 0.002, t2.z + 0.0052), (0.0052, 0.0058, 0.0018), "Cream", u_seg=10, v_seg=6)


# ---------- 8. ALTIN MUHUR YUZUGU (AYRI PARCA: BLOFTE PARMAKTA DONER) ----------
def make_ring():
    # Parmagin cevresinde donen detayli altin muhur yuzugu (merkez 0,0,0; parmak ekseni Y)
    r = 0.0098
    pts = [(r * math.cos(a), 0, r * math.sin(a)) for a in (math.tau * k / 28 for k in range(28))]
    # Ustte kalinlasan halka
    rads = [0.0024 + 0.0014 * max(0.0, math.sin(math.tau * k / 28)) for k in range(28)]
    tube("yuzuk_halka", pts, 0.0028, "Gold", seg=10, closed=True, radii=rads)
    # Yan omuz kabartmalari
    for sx in (-1, 1):
        box(f"omuz_{sx}", (sx * (r * 0.85), 0, r * 0.62), (0.0045, 0.0095, 0.0055), "GoldDark", r=0.001, segments=1, at=Matrix.Rotation(math.radians(sx * -28), 4, "Y"))
    # Sekizgen/pahli muhur yuvasi + yakut tas
    box("muhur_tabla", (0, 0, r + 0.0022), (0.0125, 0.0135, 0.0042), "Gold", r=0.0018, segments=2)
    box("muhur_cerceve", (0, 0, r + 0.0040), (0.0102, 0.0112, 0.0018), "GoldDark", r=0.0008, segments=1)
    box("muhur_tas_alt", (0, 0, r + 0.0048), (0.0080, 0.0090, 0.0022), "RedDark", r=0.0007, segments=1)
    box("muhur_tas_ust", (0, 0, r + 0.0060), (0.0056, 0.0064, 0.0012), "Red", r=0.0004, segments=1)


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
    assert len(verts) <= 65535, f"{name}: vertex count {len(verts)} exceeds uint16 limit"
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
    ("boss_chips", make_chips),
    ("boss_figure", make_figure),
    ("boss_hand", make_hand),
    ("boss_ring", make_ring),
)

for name, builder in MODELS:
    reset_scene()
    builder()
    bpy.context.view_layer.update()
    save(name)
