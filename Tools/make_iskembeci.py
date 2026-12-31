"""1. mekân (Liman) için 1980'ler tarzı Sabahçı İşkembeci modeli (#1265).
Blender 5.2 LTS ile kurulur, oyunun okuduğu küçük dosyaya yazılır:
    blender --background --factory-startup --python Tools/make_iskembeci.py

Çıktı: Assets/Resources/Models/iskembeci.bytes. Biçimi ModelFile.cs anlatır.
Ölçüler metre: x sağ, y ileri (+y ön tezgâh), z yukarı (z = 0 kaldırım).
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


def bevel(bm, width, segments=2, edges=None):
    bmesh.ops.bevel(bm, geom=list(edges or bm.edges), offset=width, segments=segments, profile=.5, affect="EDGES", clamp_overlap=True)


def box(name, c, size, mat, r=.012, segments=2, at=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bm.transform(Matrix.Diagonal((*size, 1)))
    if r > 0:
        bevel(bm, r, segments)
    bm.transform(Matrix.Translation(c))
    return add(name, bm, mat, at=at)


def extrude(name, outline, axis, a, b, mat, r=.008, segments=2, smooth=40, at=None):
    bm = bmesh.new()
    def put(u, v, w):
        return (w, u, v) if axis == "x" else (u, w, v) if axis == "y" else (u, v, w)
    lo = [bm.verts.new(put(u, v, a)) for u, v in outline]
    hi = [bm.verts.new(put(u, v, b)) for u, v in outline]
    caps = [bm.faces.new(lo), bm.faces.new(hi)]
    n = len(outline)
    for i in range(n):
        bm.faces.new((lo[i], lo[(i + 1) % n], hi[(i + 1) % n], hi[i]))
    if r > 0:
        bevel(bm, r, segments, {e for f in caps for e in f.edges})
    return add(name, bm, mat, smooth, at)


def lathe(name, profile, at, mat, seg=18, smooth=45, turn=None):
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


def tube(name, points, r, mat, seg=8, closed=False, at=None):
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


def ball(name, c, r, mat, seg=12, rings=8):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1)
    bm.transform(Matrix.Translation(c) @ Matrix.Diagonal((*(r if isinstance(r, tuple) else (r, r, r)), 1)))
    return add(name, bm, mat, 180)


def iskembeci():
    w, d = 3.0, 1.85
    # 1. Kaide ve ön basamak
    box("kaide", (0, 0, .06), (w + .16, d + .16, .12), "Curb", .02)
    box("basamak", (0, d / 2 + .22, .04), (w - .2, .32, .08), "PlasterDark", .015)

    # 2. Ana gövde: sıvalı duvar + 80'ler fayans bel bandı + köşe sütunları
    box("duvar_arka", (0, -.25, 1.25), (w, d - .5, 2.26), "WallCream", .02)
    for sx in (-1, 1):
        box(f"yan_duvar_{sx}", (sx * (w / 2 - .12), .22, 1.25), (.24, d - .2, 2.26), "WallCream", .015)
        box(f"kose_{sx}", (sx * (w / 2 + .01), d / 2 - .02, 1.25), (.16, .16, 2.3), "BeigeDark", .015)
        box(f"kose_arka_{sx}", (sx * (w / 2 + .01), -d / 2 + .02, 1.25), (.16, .16, 2.3), "BeigeDark", .015)
    # Alt fayans kaplama (ön alt duvar + yan altlar)
    box("fayans_on", (0, d / 2 - .02, .52), (w - .18, .08, .82), "FeltTeal", .012)
    box("fayans_bordur", (0, d / 2 + .01, .94), (w - .16, .06, .07), "Cream", .01)
    for sx in (-1, 1):
        box(f"fayans_yan_{sx}", (sx * (w / 2 + .01), 0, .52), (.06, d - .12, .82), "FeltTeal", .01)
        box(f"fayans_bordur_yan_{sx}", (sx * (w / 2 + .02), 0, .94), (.05, d - .1, .07), "Cream", .01)

    # 3. Yan servis kapısı ve havalandırma penceresi
    box("kapi_kasa", (-w / 2 - .01, -.25, 1.05), (.08, .78, 1.85), "WoodDark", .01)
    box("kapi_kanat", (-w / 2 - .03, -.25, 1.03), (.05, .66, 1.76), "WoodMid", .01)
    ball("kapi_kolu", (-w / 2 - .07, .01, 1.0), .028, "Gold", 8, 6)
    # Sağ yan sıcak pencere
    box("yan_pencere_kasa", (w / 2 + .01, -.15, 1.52), (.08, .86, .74), "WoodDark", .01)
    box("yan_pencere_cam", (w / 2 + .02, -.15, 1.52), (.04, .72, .6), "GlowWarm", .006)
    box("yan_pencere_kayit", (w / 2 + .04, -.15, 1.52), (.03, .035, .6), "WoodMid", .004)

    # 4. Ön servis penceresi ve sıcak ışıklı iç mekân
    box("pencere_cerceve", (0, d / 2 - .02, 1.55), (w - .44, .12, 1.12), "WoodDark", .015)
    box("ic_isik", (0, d / 2 - .22, 1.54), (w - .64, .18, .92), "GlowWarm", .01)
    box("ic_raf", (0, d / 2 - .12, 1.62), (w - .66, .22, .05), "Cream", .008)
    for px in (-.65, .65):
        box(f"pencere_dikme_{px}", (px, d / 2 + .02, 1.55), (.05, .06, .96), "WoodMid", .008)

    # 5. Ön mermer/çinko tezgâh ve bakır işkembe kazanı
    box("tezgah_alt", (0, d / 2 + .16, .94), (w - .32, .38, .1), "WoodDark", .012)
    box("tezgah_mermer", (0, d / 2 + .2, 1.02), (w - .24, .46, .07), "White", .015)
    box("tezgah_cita", (0, d / 2 + .43, 1.02), (w - .24, .03, .045), "Zinc", .008)

    # Bakır işkembe kazanı (sol-orta) + kepçe + kapak
    kx, ky, kz = -.48, d / 2 + .18, 1.05
    lathe("kazan_govde", [(.2, 0), (.24, .06), (.25, .16), (.22, .22), (.25, .24), (.25, .26), (.2, .26), (.19, .08), (0, .08)], (kx, ky, kz), "Copper", 20, 45)
    lathe("kazan_cember", [(.252, .22), (.262, .235), (.252, .25)], (kx, ky, kz), "Gold", 20, 45)
    # Kepçe sapı
    tube("kepce_sapi", [(kx + .02, ky + .02, kz + .14), (kx + .14, ky + .1, kz + .36), (kx + .17, ky + .12, kz + .39)], .014, "SteelBright", 6)
    # Yanında yarım açık çelik kapak
    lathe("kazan_kapak", [(0, 0), (.21, 0), (.18, .03), (.04, .05), (0, .05)], (kx + .48, ky + .02, kz + .01), "Steel", 16, 40)

    # Tezgâhta porselen kâseler ve sirke/limon/biber şişeleri
    for i in range(3):
        lathe(f"kase_{i}", [(.04, 0), (.085, .04), (.09, .065), (.08, .065), (0, .02)], (.38, d / 2 + .22, 1.055 + i * .038), "Porcelain", 14, 40)
    lathe("sise_sirke", [(0, 0), (.04, 0), (.04, .12), (.016, .16), (.018, .19), (0, .19)], (.68, d / 2 + .26, 1.055), "BottleAmber", 12, 40)
    lathe("sise_limon", [(0, 0), (.038, 0), (.038, .11), (.015, .15), (.017, .18), (0, .18)], (.8, d / 2 + .24, 1.055), "BottleGreen", 12, 40)
    lathe("biberlik", [(0, 0), (.03, 0), (.03, .08), (.024, .095), (0, .095)], (.91, d / 2 + .25, 1.055), "Red", 10, 40)

    # 6. Kırmızı-krem çizgili 80'ler tentesi
    ay0, az0, ay1, az1 = d / 2 + .02, 2.28, d / 2 + .84, 1.98
    ribs = 9
    rw = (w - .24) / ribs
    for i in range(ribs):
        rx = -w / 2 + .12 + (i + .5) * rw
        mat = "Red" if i % 2 == 0 else "Cream"
        extrude(f"tente_{i}", [(ay0, az0), (ay1, az1), (ay1, az1 - .06), (ay0, az0 - .06)], "x", rx - rw / 2 + .004, rx + rw / 2 - .004, mat, .006)
        # Ön saçak dilimi
        box(f"tente_sacak_{i}", (rx, ay1 - .02, az1 - .1), (rw - .01, .04, .12), mat, .012)
    for sx in (-1, 1):
        tube(f"tente_kol_{sx}", [(sx * (w / 2 - .18), d / 2 + .02, 1.72), (sx * (w / 2 - .18), ay1 - .08, az1 - .04)], .018, "Iron", 6)

    # 7. Işıklı tabela ve iki deveboynu lamba
    box("tabela_kasa", (0, d / 2 + .1, 2.58), (w - .36, .16, .48), "WoodDark", .018)
    box("tabela_yuz", (0, d / 2 + .18, 2.58), (w - .5, .04, .36), "GlowWarm", .008)
    for sx in (-1, 1):
        box(f"tabela_sus_{sx}", (sx * (w / 2 - .4), d / 2 + .2, 2.58), (.12, .03, .28), "Red", .006)
        tube(f"lamba_kol_{sx}", [(sx * .75, d / 2 + .06, 2.8), (sx * .75, d / 2 + .32, 2.9), (sx * .75, d / 2 + .42, 2.78)], .015, "Iron", 6)
        lathe(f"lamba_sapka_{sx}", [(.09, 0), (.05, .05), (0, .06)], (sx * .75, d / 2 + .42, 2.74), "Iron", 12, 40)
        ball(f"lamba_ampul_{sx}", (sx * .75, d / 2 + .42, 2.72), .04, "GlowWarm", 8, 6)
    box("tabela_alt_cita", (0, d / 2 + .19, 2.38), (w - .44, .04, .035), "Gold", .005)

    # 8. Çatı ve baca
    extrude("cati", [(-d / 2 - .12, 2.36), (d / 2 + .14, 2.36), (d / 2 + .14, 2.48), (-d / 2 - .12, 2.66)], "x", -w / 2 - .14, w / 2 + .14, "BrickDark", .015)
    box("cati_alin", (0, d / 2 + .13, 2.41), (w + .3, .06, .12), "BeigeDark", .01)
    lathe("baca", [(.1, 2.52), (.1, 3.25), (.08, 3.28), (.08, 3.36), (.16, 3.38), (0, 3.45)], (.85, -.35, 0), "SteelDark", 14, 40)

    # 9. Ön kaldırım tabureleri (2 adet)
    for tx in (-.62, .52):
        ty = d / 2 + .68
        lathe(f"tabure_oturak_{tx}", [(0, .44), (.17, .44), (.17, .48), (0, .48)], (tx, ty, 0), "WoodMid", 14, 40)
        for k in range(4):
            a = k * math.tau / 4 + math.pi / 4
            tube(f"tabure_ayak_{tx}_{k}", [(tx + .15 * math.cos(a), ty + .15 * math.sin(a), .01), (tx + .1 * math.cos(a), ty + .1 * math.sin(a), .44)], .014, "Iron", 5)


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
    print(f"MODEL {name}: {len(parts)} parca, {len(verts)} nokta, {len(tris)} ucgen, {slots}, {[round(x, 3) for x in lo]} .. {[round(x, 3) for x in hi]}")


bpy.ops.wm.read_factory_settings(use_empty=True)
parts.clear()
iskembeci()
bpy.context.view_layer.update()
save("iskembeci")
