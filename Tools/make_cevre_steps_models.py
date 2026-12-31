"""#1281 UI-GORSEL-1 için Blender 5.2 LTS çevre basamakları modelleri:
- step_lantern.bytes: 1980'ler döküm demir sokak feneri (StepLantern)
- step_cafeset.bytes: 1980'ler bistro/kafe masa takımı ve iki sandalyesi (CafeSet, "A" = örtü rengi)
- step_arch_post.bytes: Şenlik kemeri süslü döküm direği (GarlandArch)
- step_arch_bulb.bytes: Şenlik kemeri sarkıt duy ve ampulü (GarlandArch, "A" = ampul rengi)

Çalıştırma:
    blender --background --factory-startup --python Tools/make_cevre_steps_models.py

Çıktı: Assets/Resources/Models/<ad>.bytes (HEM1 biçimi).
Ölçüler metre: x sağ, y ileri, z yukarı (z = 0 kaldırım/zemin).
"""
import math
import os
import struct

import bmesh
import bpy
from mathutils import Matrix, Vector

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Models")
parts = []


def add(name, bm, mat, smooth=40, at=None, turned=False):
    if at is not None:
        bm.transform(at)
    if not turned:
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


def bevel(bm, width, segments=1, edges=None):
    bmesh.ops.bevel(bm, geom=list(edges or bm.edges), offset=width, segments=segments, profile=.5, affect="EDGES", clamp_overlap=True)


def box(name, c, size, mat, r=.0, segments=1, at=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bm.transform(Matrix.Diagonal((*size, 1)))
    if r > .002:
        bevel(bm, r, segments)
    bm.transform(Matrix.Translation(c))
    return add(name, bm, mat, at=at)


def lathe(name, profile, at, mat, seg=10, smooth=45, turn=None):
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        if r < 1e-5:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            rings.append([bm.verts.new((r * math.cos(i * math.tau / seg), r * math.sin(i * math.tau / seg), z)) for i in range(seg)])
    for lo, hi in zip(rings, rings[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            face = [lo[i % len(lo)], lo[j % len(lo)], hi[j % len(hi)], hi[i % len(hi)]]
            face = [v for k, v in enumerate(face) if v not in face[:k]]
            if len(face) > 2:
                bm.faces.new(face)
    return add(name, bm, mat, smooth, Matrix.Translation(at) @ (turn or Matrix()))


def tube(name, points, r, mat, seg=6, closed=False, at=None):
    bm = bmesh.new()
    pts = [Vector(p) for p in points]
    n = len(pts)
    rings, side = [], None
    for i, p in enumerate(pts):
        before = pts[i - 1] if closed else pts[max(i - 1, 0)]
        after = pts[(i + 1) % n] if closed else pts[min(i + 1, n - 1)]
        d = (after - before).normalized()
        if side is None:
            side = d.cross(Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0))).normalized()
        side = (side - d * side.dot(d)).normalized()
        up = d.cross(side)
        rings.append([bm.verts.new(p + (side * math.cos(k * math.tau / seg) + up * math.sin(k * math.tau / seg)) * r) for k in range(seg)])
    for i in range(n if closed else n - 1):
        a, b = rings[i], rings[(i + 1) % n]
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    if not closed:
        bm.faces.new(rings[0])
        bm.faces.new(rings[-1])
    return add(name, bm, mat, 60, at)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()


def save(name):
    bpy.context.view_layer.update()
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
                p, n = obj.matrix_world @ mesh.vertices[v].co, normals[loop].vector
                key = (round(p.x, 5), round(p.z, 5), round(p.y, 5), round(n.x * 32767), round(n.z * 32767), round(n.y * 32767))
                if key not in index:
                    index[key] = len(verts)
                    verts.append(key)
                ids.append(index[key])
            tris.append((ids[0], ids[2], ids[1], slots.index(slot)))
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, name + ".bytes"), "wb") as f:
        f.write(b"HEM1")
        f.write(struct.pack("<B", len(slots)))
        for s in slots:
            f.write(struct.pack("<B", len(s)) + s.encode("ascii"))
        f.write(struct.pack("<ii", len(verts), len(tris)))
        for v in verts:
            f.write(struct.pack("<3f3h", *v))
        for t in tris:
            f.write(struct.pack("<3HB", *t))
    lo = [min(v[i] for v in verts) for i in range(3)]
    hi = [max(v[i] for v in verts) for i in range(3)]
    print(f"MODEL {name}: {len(parts)} parca, {len(verts)} nokta, {len(tris)} ucgen, {[round(x, 3) for x in lo]} .. {[round(x, 3) for x in hi]}")


# 1) 1980'ler döküm demir sokak feneri (z = 0..2.52m)
def step_lantern():
    # Basamaklı döküm kaide ve boğumlu direk
    lathe("kaide_direk", [
        (0, 0), (.15, 0), (.15, .05), (.11, .08), (.11, .18),
        (.075, .24), (.055, .34), (.065, .38), (.042, .42),
        (.036, 1.98), (.06, 2.02), (.042, 2.06), (.09, 2.10), (.09, 2.13), (0, 2.13)
    ], (0, 0, 0), "Iron", seg=8, smooth=35)
    # Dekoratif pirinç/altın yaka halkaları
    lathe("yaka_alt", [(.045, .38), (.072, .395), (.045, .41)], (0, 0, 0), "Gold", seg=8, smooth=45)
    lathe("yaka_ust", [(.042, 1.99), (.068, 2.02), (.042, 2.05)], (0, 0, 0), "Gold", seg=8, smooth=45)
    # Fener kafesi: alt çerçeve, 4 eğimli köşe çubuğu, sıcak cam gövde
    for sx in (-1, 1):
        for sy in (-1, 1):
            tube(f"kafes_kol_{sx}_{sy}", [(sx * .075, sy * .075, 2.12), (sx * .115, sy * .115, 2.38)], .012, "Iron", seg=5)
    box("fener_cam", (0, 0, 2.25), (.16, .16, .23), "GlowWarm", .015)
    # Üst kademeli piramit şapka ve altın alem
    lathe("sapka", [
        (0, 2.37), (.165, 2.37), (.165, 2.40), (.11, 2.45), (.04, 2.49), (0, 2.50)
    ], (0, 0, 0), "Iron", seg=4, smooth=25, turn=Matrix.Rotation(math.radians(45), 4, "Z"))
    lathe("alem", [(0, 2.49), (.028, 2.52), (.014, 2.56), (0, 2.58)], (0, 0, 0), "Gold", seg=8, smooth=45)


# 2) 1980'ler bistro/kafe masa takımı ve iki sandalyesi ("A" = örtü rengi)
def step_cafeset():
    # Masa ayağı: dört kıvrımlı döküm ayak + orta gövde
    lathe("masa_govde", [
        (0, .02), (.06, .02), (.045, .12), (.03, .18), (.028, .66), (.09, .70), (0, .70)
    ], (0, 0, 0), "Iron", seg=8, smooth=40)
    for k in range(4):
        ang = k * math.pi / 2 + math.pi / 4
        ca, sa = math.cos(ang), math.sin(ang)
        tube(f"masa_ayak_{k}", [
            (ca * .04, sa * .04, .12),
            (ca * .18, sa * .18, .08),
            (ca * .27, sa * .27, .018)
        ], .018, "Iron", seg=6)
    # Ahşap masa tablası ve kenar profili
    lathe("masa_tabla", [(0, .70), (.42, .70), (.43, .725), (.42, .745), (0, .745)], (0, 0, 0), "WoodLight", seg=14, smooth=35)
    # Katlı masa örtüsü ("A" = cloth)
    lathe("ortu", [(0, .746), (.31, .746), (.34, .71), (.35, .64), (.32, .64), (.30, .73), (0, .73)], (0, 0, 0), "A", seg=12, smooth=45)
    # Masada küçük pirinç şamdan/mumluk ve sıcak ışık
    lathe("mumluk", [(0, .747), (.048, .747), (.022, .765), (.042, .785), (0, .785)], (0, 0, 0), "Gold", seg=8, smooth=45)
    lathe("mum", [(0, .785), (.024, .785), (.024, .835), (0, .845)], (0, 0, 0), "GlowWarm", seg=8, smooth=45)

    # İki adet bistro sandalyesi (+y ve -y yönünde masaya dönük)
    for side in (-1, 1):
        cy = side * .58
        rot = Matrix.Rotation(0 if side < 0 else math.pi, 4, "Z")
        at = Matrix.Translation((0, cy, 0)) @ rot
        # 4 ince döküm ayak
        for sx in (-1, 1):
            for sy in (-1, 1):
                tube(f"sand_ayak_{side}_{sx}_{sy}", [
                    (sx * .15, sy * .15, 0),
                    (sx * .135, sy * .135, .43)
                ], .014, "Iron", seg=5, at=at)
        # Oturak ve kenar çerçeve
        lathe(f"sand_oturak_{side}", [(0, .43), (.18, .43), (.185, .45), (.175, .465), (0, .465)], (0, 0, 0), "WoodMid", seg=10, smooth=35)
        parts[-1].matrix_world = at @ parts[-1].matrix_world
        # Sırtlık dikmeleri (-y tarafında, masaya sırtı dışa)
        for sx in (-1, 1):
            tube(f"sand_sirt_dik_{side}_{sx}", [
                (sx * .135, -.14, .44),
                (sx * .145, -.17, .64),
                (sx * .135, -.185, .82)
            ], .013, "Iron", seg=5, at=at)
        # Kavisli ahşap sırtlık tahtası
        box(f"sand_sirt_tahta_{side}", (0, -.18, .77), (.30, .032, .11), "WoodMid", .008, at=at)


# 3) Şenlik kemeri direği (z = 0..2.85m)
def step_arch_post():
    lathe("kemer_direk", [
        (0, 0), (.15, 0), (.15, .06), (.11, .10), (.11, .24),
        (.075, .32), (.05, .40), (.042, 2.55), (.068, 2.60),
        (.045, 2.66), (.075, 2.74), (.035, 2.78), (0, 2.78)
    ], (0, 0, 0), "Iron", seg=8, smooth=35)
    lathe("kemer_altin_alt", [(.05, .38), (.078, .40), (.05, .42)], (0, 0, 0), "Gold", seg=8, smooth=45)
    lathe("kemer_altin_ust", [(.045, 2.58), (.078, 2.61), (.045, 2.64)], (0, 0, 0), "Gold", seg=8, smooth=45)
    lathe("kemer_alem", [(0, 2.78), (.065, 2.84), (.045, 2.90), (0, 2.92)], (0, 0, 0), "Gold", seg=8, smooth=45)


# 4) Şenlik kemeri sarkıt ampulü ("A" = ampul rengi)
def step_arch_bulb():
    lathe("duy", [(0, 0), (.016, 0), (.018, -.035), (.024, -.045), (.024, -.06), (0, -.06)], (0, 0, 0), "Gold", seg=8, smooth=45)
    lathe("ampul", [(0, -.058), (.024, -.065), (.054, -.105), (.048, -.145), (.022, -.168), (0, -.175)], (0, 0, 0), "A", seg=8, smooth=50)


for fn, name in [
    (step_lantern, "step_lantern"),
    (step_cafeset, "step_cafeset"),
    (step_arch_post, "step_arch_post"),
    (step_arch_bulb, "step_arch_bulb"),
]:
    reset()
    fn()
    save(name)
