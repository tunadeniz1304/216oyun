"""#1266 CEVRE-2 için Blender 5.2 LTS modelleri:
- taxistand.bytes: 2. ve 3. mekânlar için 1980'ler taksi durağı kulübesi ve ışıklı TAXI tabelası
- taxi_parked.bytes: Taksi durağındaki detaylı 1980'ler sarı taksi
- vip_sedan.bytes: 3. mekân VIP araç filosu için lüks sedan
- vip_limo.bytes: 3. mekân VIP araç filosu için uzun limuzin
- laundromat.bytes: 2. mekâna özel paravan çamaşırcı binası ve vitrini

Çalıştırma:
    blender --background --factory-startup --python Tools/make_cevre2_models.py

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
    if r > .018:
        bevel(bm, r, segments)
    bm.transform(Matrix.Translation(c))
    return add(name, bm, mat, at=at)


def extrude(name, outline, axis, a, b, mat, r=.0, segments=1, smooth=40, at=None):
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


def ball(name, c, r, mat, seg=10, rings=7):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1)
    bm.transform(Matrix.Translation(c) @ Matrix.Diagonal((*(r if isinstance(r, tuple) else (r, r, r)), 1)))
    return add(name, bm, mat, 180)


def shell(name, secs, mat, k=10, ang=40):
    """Boydan boya araba gövdesi: kesitler (y_pos, alt_yarim_en, ust_yarim_en, alt_z, ust_z, kose_e)."""
    bm = bmesh.new()
    v = []
    n = len(secs)
    sg = lambda a: (a > 0) - (a < 0)
    for y, w0, w1, z0, z1, e in secs:
        for i in range(k):
            a = math.tau * (i + .5) / k
            c, s = math.cos(a), math.sin(a)
            x = sg(c) * abs(c) ** (2 / e)
            q = sg(s) * abs(s) ** (2 / e)
            t = (q + 1) / 2
            v.append(bm.verts.new((x * (w0 + (w1 - w0) * t), y, z0 + (z1 - z0) * t)))
    for j in range(n - 1):
        for i in range(k):
            bm.faces.new((v[j * k + i], v[j * k + (i + 1) % k], v[(j + 1) * k + (i + 1) % k], v[(j + 1) * k + i]))
    bm.faces.new(v[:k])
    bm.faces.new(list(reversed(v[(n - 1) * k:])))
    return add(name, bm, mat, ang)


def car_wheels(ys, x_half, r, rim="SteelBright", whitewall=True, w=.13):
    turn_l = Matrix.Rotation(math.radians(90), 4, "Y")
    turn_r = Matrix.Rotation(math.radians(-90), 4, "Y")
    for idx, y in enumerate(ys):
        for sx in (-1, 1):
            turn = turn_l if sx < 0 else turn_r
            lathe(f"lastik_{idx}_{sx}", [(0, -w / 2), (r * .58, -w / 2), (r, -w * .38), (r, w * .38), (r * .58, w / 2), (0, w / 2)], (sx * x_half, y, r), "Black", seg=8, smooth=45, turn=turn)
            if whitewall:
                lathe(f"yanak_{idx}_{sx}", [(r * .58, w / 2 - .002), (r * .78, w / 2 - .002), (r * .78, w / 2 + .008), (r * .58, w / 2 + .008)], (sx * x_half, y, r), "Cream", seg=8, smooth=45, turn=turn)
            lathe(f"jant_{idx}_{sx}", [(0, w / 2 + .004), (r * .56, w / 2 + .004), (r * .52, w / 2 + .018), (0, w / 2 + .018)], (sx * x_half, y, r), rim, seg=8, smooth=45, turn=turn)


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


# 1) Taksi Durağı Kulübesi & Işıklı TAXI Tabelası (2. ve 3. mekânlar)
def taxistand():
    w, d = .95, .85
    # Kaide
    box("kaide", (0, 0, .05), (w + .1, d + .1, .1), "Curb", .015)
    # Alt gövde + sarı-siyah taksi şeridi
    box("alt_govde", (0, 0, .54), (w, d, .88), "WallCream", .015)
    box("sari_kusak", (0, 0, .86), (w + .02, d + .02, .14), "Yellow", .01)
    for i in range(6):
        cx = -w / 2 + .09 + i * .154
        box(f"dama_on_{i}", (cx, d / 2 + .012, .86), (.075, .02, .08), "Black" if i % 2 == 0 else "White", .003)
        box(f"dama_yan_{i}", (-w / 2 - .012, -d / 2 + .09 + i * .135, .86), (.02, .068, .08), "Black" if i % 2 == 0 else "White", .003)
    # Üst pencere çerçeveleri ve sıcak ışıklı kulübe içi
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(f"direk_{sx}_{sy}", (sx * (w / 2 - .06), sy * (d / 2 - .06), 1.26), (.1, .1, .6), "Iron", .01)
    box("ic_isik", (0, 0, 1.24), (w - .2, d - .2, .52), "GlowWarm", .01)
    box("pencere_kayit_on", (0, d / 2 - .02, 1.24), (w - .18, .04, .035), "Iron", .005)
    box("pencere_tezgah", (-w / 2 - .04, 0, .96), (.12, .56, .05), "WoodMid", .008)
    # Kulübe telefon kutusu (sol dış yan)
    box("telefon_kutu", (-w / 2 - .05, .24, 1.18), (.09, .18, .24), "RedDark", .01)
    box("ahize", (-w / 2 - .1, .24, 1.18), (.03, .05, .16), "Black", .006)
    # Eğimli saçaklı çatı + alınlık
    extrude("cati", [(-d / 2 - .14, 1.56), (d / 2 + .14, 1.56), (d / 2 + .14, 1.64), (-d / 2 - .14, 1.72)], "x", -w / 2 - .14, w / 2 + .14, "Charcoal", .015)
    box("cati_kenar", (0, 0, 1.59), (w + .26, d + .26, .06), "Yellow", .01)
    # Çatıda ışıklı TAXI tabelası + kompakt telsiz anteni (toplam <= 2.00m)
    box("tabela_direk_l", (-.24, 0, 1.74), (.04, .04, .12), "SteelDark", .006)
    box("tabela_direk_r", (.24, 0, 1.74), (.04, .04, .12), "SteelDark", .006)
    box("tabela_kasa", (0, 0, 1.88), (.72, .16, .22), "Yellow", .012)
    box("tabela_yuz_on", (0, .082, 1.88), (.60, .02, .15), "GlowWarm", .006)
    box("tabela_yuz_arka", (0, -.082, 1.88), (.60, .02, .15), "GlowWarm", .006)
    box("tabela_yan_1", (-.362, 0, 1.88), (.02, .1, .15), "Black", .004)
    box("tabela_yan_2", (.362, 0, 1.88), (.02, .1, .15), "Black", .004)
    tube("anten", [(.34, -.28, 1.66), (.34, -.28, 1.98)], .012, "SteelBright", 5)
    ball("anten_ucu", (.34, -.28, 1.99), .02, "GlowWarm", 4, 3)


# 2) Taksi Durağındaki Detaylı 1980'ler Sarı Taksi (önü -y)
def taxi_parked():
    # Gövde: uzunluk ~2.60m (-1.30 .. +1.30), en ~1.08m
    shell("govde", [
        (-1.28, .44, .40, .24, .46, 3.6),
        (-1.18, .53, .49, .18, .56, 4.4),
        (-.70, .54, .50, .17, .60, 5.0),
        (.68, .54, .50, .17, .60, 5.0),
        (1.18, .53, .49, .19, .57, 4.4),
        (1.28, .44, .40, .25, .48, 3.6),
    ], "Yellow")
    shell("kabin", [
        (-.58, .47, .43, .56, .62, 4.2),
        (-.26, .47, .40, .56, .92, 4.0),
        (.52, .47, .40, .56, .93, 4.0),
        (.84, .47, .43, .56, .63, 4.2),
    ], "Black")
    shell("tavan", [
        (-.26, .40, .35, .90, .96, 3.4),
        (.52, .40, .35, .91, .97, 3.4),
    ], "Yellow")
    # Sütunlar ve yan aynalar
    for sx in (-1, 1):
        tube(f"direk_on_{sx}", [(sx * .44, -.54, .60), (sx * .39, -.24, .92)], .022, "Yellow", 6)
        tube(f"direk_orta_{sx}", [(sx * .45, .14, .60), (sx * .40, .14, .93)], .022, "Yellow", 6)
        tube(f"direk_arka_{sx}", [(sx * .44, .80, .61), (sx * .39, .50, .93)], .026, "Yellow", 6)
        box(f"ayna_{sx}", (sx * .53, -.32, .64), (.08, .05, .05), "SteelBright", .008)
        # Yan damalı taksi şeridi
        for i in range(2):
            box(f"dama_{sx}_{i}", (sx * .535, -.25 + i * .35, .44), (.02, .16, .07), "Black" if i % 2 == 0 else "White", .002)
    # Tamponlar, ızgara, farlar, stoplar
    for y in (-1.30, 1.30):
        box(f"tampon_{y}", (0, y, .23), (1.06, .08, .09), "SteelBright", .025)
    box("izgara", (0, -1.28, .38), (.52, .03, .13), "Steel", .006)
    for sx in (-1, 1):
        box(f"far_{sx}", (sx * .38, -1.27, .39), (.14, .04, .09), "GlowWarm", .01)
        box(f"stop_{sx}", (sx * .38, 1.28, .41), (.16, .04, .08), "GlowRed", .01)
    # Tavan TAXI tabelası
    box("tavan_tabela_alt", (0, .06, .98), (.36, .16, .04), "Black", .008)
    box("tavan_tabela", (0, .06, 1.04), (.32, .13, .10), "GlowWarm", .015)
    car_wheels((-.82, .82), .48, .19, rim="Steel", whitewall=False, w=.12)


# 3) 3. Mekân VIP Lüks Sedan (önü -y)
def vip_sedan():
    # Uzunluk ~2.96m (-1.48 .. +1.48), en ~1.12m
    shell("govde", [
        (-1.46, .46, .42, .24, .49, 4.0),
        (-1.38, .55, .51, .18, .58, 5.0),
        (-.80, .56, .52, .16, .62, 5.6),
        (.80, .56, .52, .16, .62, 5.6),
        (1.38, .55, .51, .19, .59, 5.0),
        (1.46, .46, .42, .25, .50, 4.0),
    ], "Navy")
    shell("kabin", [
        (-.48, .49, .45, .58, .64, 4.4),
        (-.16, .49, .41, .58, .94, 4.2),
        (.66, .49, .41, .58, .95, 4.2),
        (.98, .49, .45, .58, .65, 4.4),
    ], "Black")
    shell("tavan", [
        (-.16, .41, .36, .92, .98, 3.6),
        (.66, .41, .36, .93, .99, 3.6),
    ], "Cream")
    for sx in (-1, 1):
        tube(f"direk_on_{sx}", [(sx * .46, -.44, .62), (sx * .41, -.14, .94)], .022, "Cream", 6)
        tube(f"direk_orta_{sx}", [(sx * .47, .24, .62), (sx * .41, .24, .95)], .022, "Cream", 6)
        tube(f"direk_arka_{sx}", [(sx * .46, .94, .63), (sx * .41, .64, .95)], .028, "Cream", 6)
        box(f"krom_serit_{sx}", (sx * .56, 0, .46), (.02, 2.6, .035), "SteelBright", .004)
        box(f"ayna_{sx}", (sx * .55, -.24, .66), (.08, .05, .05), "SteelBright", .008)
    for y in (-1.48, 1.48):
        box(f"tampon_{y}", (0, y, .23), (1.12, .09, .10), "SteelBright", .03)
    box("izgara", (0, -1.46, .39), (.54, .04, .16), "Gold", .008)
    box("kaput_armasi", (0, -1.36, .60), (.04, .04, .05), "Gold", .008)
    for sx in (-1, 1):
        box(f"far_{sx}", (sx * .40, -1.45, .40), (.16, .04, .09), "GlowWarm", .01)
        box(f"stop_{sx}", (sx * .40, 1.46, .42), (.18, .04, .08), "GlowRed", .01)
    car_wheels((-.96, .96), .50, .20, rim="Gold", whitewall=True, w=.13)


# 4) 3. Mekân VIP Uzun Limuzin (önü -y)
def vip_limo():
    # Uzunluk ~3.76m (-1.88 .. +1.88), en ~1.14m
    shell("govde", [
        (-1.86, .47, .43, .23, .48, 4.0),
        (-1.76, .56, .52, .17, .58, 5.2),
        (-1.10, .57, .53, .16, .61, 5.6),
        (1.10, .57, .53, .16, .61, 5.6),
        (1.76, .56, .52, .18, .59, 5.2),
        (1.86, .47, .43, .24, .50, 4.0),
    ], "Black")
    shell("kabin", [
        (-.86, .50, .46, .58, .63, 4.4),
        (-.56, .50, .42, .58, .93, 4.2),
        (1.12, .50, .42, .58, .94, 4.2),
        (1.42, .50, .46, .58, .64, 4.4),
    ], "Charcoal")
    shell("tavan", [
        (-.56, .42, .37, .91, .97, 3.6),
        (1.12, .42, .37, .92, .98, 3.6),
    ], "Black")
    for sx in (-1, 1):
        for py in (-.82, -.30, .26, .82, 1.36):
            box(f"direk_{sx}_{py}", (sx * .46, py, .77), (.04, .05, .32), "Black", .006)
        box(f"krom_serit_{sx}", (sx * .57, 0, .45), (.02, 3.35, .038), "SteelBright", .004)
        box(f"ayna_{sx}", (sx * .56, -.64, .65), (.08, .05, .05), "SteelBright", .008)
    for y in (-1.88, 1.88):
        box(f"tampon_{y}", (0, y, .22), (1.14, .09, .10), "SteelBright", .03)
    box("izgara", (0, -1.86, .39), (.56, .04, .16), "SteelBright", .008)
    box("armasi", (0, -1.76, .60), (.04, .04, .05), "Gold", .008)
    # 80'ler limuzin tavan bumerang TV anteni
    box("bumerang_ayak", (0, .86, .99), (.06, .06, .08), "SteelBright", .006)
    for sx in (-1, 1):
        tube(f"bumerang_{sx}", [(0, .86, 1.03), (sx * .22, .98, 1.04)], .014, "SteelBright", 6)
    for sx in (-1, 1):
        box(f"far_{sx}", (sx * .41, -1.85, .39), (.16, .04, .09), "GlowWarm", .01)
        box(f"stop_{sx}", (sx * .41, 1.86, .41), (.18, .04, .08), "GlowRed", .01)
    car_wheels((-1.32, 1.32), .51, .20, rim="Gold", whitewall=True, w=.13)


# 5) 2. Mekân Paravan Çamaşırcı Binası & Vitrini (önü +y)
def laundromat():
    w, d = 3.2, 2.0
    # Kaide ve giriş basamağı
    box("kaide", (0, 0, .06), (w + .16, d + .16, .12), "Curb", .02)
    box("basamak", (.92, d / 2 + .2, .04), (.92, .3, .08), "PlasterDark", .012)
    # Ana duvarlar: sıcak krem + turkuaz fayans bel bandı
    box("govde_arka", (0, -.25, 1.32), (w, d - .5, 2.4), "WallCream", .02)
    for sx in (-1, 1):
        box(f"yan_{sx}", (sx * (w / 2 - .12), .22, 1.32), (.24, d - .2, 2.4), "WallTeal", .015)
        box(f"kose_{sx}", (sx * (w / 2 + .01), d / 2 - .02, 1.32), (.16, .16, 2.44), "Cream", .015)
    box("alt_duvar_vitrin", (-.46, d / 2 - .04, .42), (1.96, .14, .6), "WallTeal", .012)
    box("bordur_vitrin", (-.46, d / 2 + .02, .74), (1.98, .08, .06), "Cream", .008)

    # Sol tarafta büyük cam vitrin ve içerideki 3 çamaşır makinesi
    box("vitrin_cerceve", (-.46, d / 2 - .01, 1.44), (1.96, .1, 1.34), "SteelDark", .012)
    box("vitrin_ic_isik", (-.46, d / 2 - .28, 1.42), (1.82, .16, 1.18), "GlowWarm", .01)
    box("vitrin_cam_yansima", (-.46, d / 2 + .03, 1.44), (1.82, .02, 1.2), "GlassClear", .004)
    # 3 adet ön yüklemeli çamaşır makinesi vitrinin hemen arkasında
    for i in range(3):
        mx = -1.04 + i * .58
        box(f"makine_{i}", (mx, d / 2 - .16, 1.14), (.46, .34, .68), "White", .015)
        lathe(f"tambur_halka_{i}", [(.12, 0), (.16, 0), (.16, .03), (.12, .03)], (mx, d / 2 - .0, 1.16), "SteelBright", 8, 40, Matrix.Rotation(math.radians(-90), 4, "X"))
        lathe(f"tambur_ic_{i}", [(0, 0), (.115, 0), (.115, .02), (0, .02)], (mx, d / 2 - .0, 1.16), "FeltBlue" if i != 1 else "GlowBlue", 8, 40, Matrix.Rotation(math.radians(-90), 4, "X"))

    # Sağ tarafta camlı giriş kapısı
    box("kapi_kasa", (.92, d / 2 - .01, 1.12), (.86, .1, 2.02), "WoodDark", .012)
    box("kapi_kanat", (.92, d / 2 - .03, 1.10), (.74, .06, 1.92), "WoodMid", .01)
    box("kapi_cam", (.92, d / 2 + .01, 1.38), (.5, .03, .95), "GlowWarm", .006)
    box("kapi_kolu", (.66, d / 2 + .04, 1.05), (.04, .04, .18), "Gold", .006)

    # Çizgili 80'ler tentesi (Teal & Cream)
    ay0, az0, ay1, az1 = d / 2 + .02, 2.34, d / 2 + .78, 2.06
    ribs = 5
    rw = (w - .2) / ribs
    for i in range(ribs):
        rx = -w / 2 + .1 + (i + .5) * rw
        mat = "Teal" if i % 2 == 0 else "Cream"
        extrude(f"tente_{i}", [(ay0, az0), (ay1, az1), (ay1, az1 - .06), (ay0, az0 - .06)], "x", rx - rw / 2 + .004, rx + rw / 2 - .004, mat, .006)
        box(f"sacak_{i}", (rx, ay1 - .02, az1 - .09), (rw - .01, .04, .10), mat, .01)

    # Üstte ışıklı LAUNDRY tabelası
    box("tabela_kasa", (0, d / 2 + .08, 2.66), (w - .3, .16, .46), "Navy", .016)
    box("tabela_yuz", (0, d / 2 + .16, 2.66), (w - .46, .03, .34), "GlowWarm", .008)
    for sx in (-1, 1):
        box(f"neon_sus_{sx}", (sx * (w / 2 - .34), d / 2 + .18, 2.66), (.14, .03, .26), "GlowBlue", .005)

    # Çatı ve çamaşırhane buhar/havalandırma bacası
    box("cati", (0, 0, 2.56), (w + .22, d + .22, .16), "PlasterDark", .015)
    box("cati_parapet", (0, d / 2 + .08, 2.66), (w + .24, .08, .12), "Cream", .01)
    lathe("baca", [(.12, 2.62), (.12, 3.22), (.18, 3.24), (.18, 3.30), (0, 3.34)], (-.85, -.35, 0), "Steel", 8, 40)
    # Kaldırımda çamaşır sepeti
    lathe("sepet", [(0, 0), (.18, 0), (.24, .34), (.22, .34), (0, .04)], (1.36, d / 2 + .35, .01), "WoodLight", 8, 40)
    ball("camasir_yigini", (1.36, d / 2 + .35, .36), (.18, .18, .11), "White", 6, 4)


for fn, name in [
    (taxistand, "taxistand"),
    (taxi_parked, "taxi_parked"),
    (vip_sedan, "vip_sedan"),
    (vip_limo, "vip_limo"),
    (laundromat, "laundromat"),
]:
    reset()
    fn()
    save(name)
