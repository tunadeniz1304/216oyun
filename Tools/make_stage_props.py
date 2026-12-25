"""Sahnenin piyanosu ve mikrofonu (#690). Blender'da kurulur, oyunun okuduğu küçük dosyaya yazılır.

Çalıştırmak için (Blender 5.2 LTS ile yazıldı):
    blender --background --factory-startup --python Tools/make_stage_props.py

Çıktı: Assets/Resources/Models/piano.bytes ve mic.bytes. Oyunda ModelFile.cs okur, MeshKit.Model çizer.
Malzemenin adı renktir: Palette.cs içindeki bir Pal adı ya da oyuncunun seçtiği renkler:
    A = birinci renk (kumaş), B = ikinci renk (ahşap), B2 = B'nin bir ton farklısı.
Ölçüler metre. x sağ, y arka, z yukarı; Unity'de y ile z yer değiştirir. Oyunda ön yüz -y tarafıdır.
"""
import math
import os
import struct

import bmesh
import bpy
from mathutils import Matrix, Vector

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Models")
parts = []


# ---------- parçalar ----------
def add(name, bm, mat, smooth=40, at=None):
    """Biten parçayı sahneye koyar. smooth: bu açıdan (derece) yumuşak kenarlar yuvarlak gölgelenir."""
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
    bmesh.ops.bevel(bm, geom=list(edges or bm.edges), offset=width, segments=segments, profile=.5, affect="EDGES", clamp_overlap=True)


def box(name, c, size, mat, r=.01, segments=2, at=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bm.transform(Matrix.Diagonal((*size, 1)))
    if r > 0:
        bevel(bm, r, segments)
    bm.transform(Matrix.Translation(c))
    return add(name, bm, mat, at=at)


def extrude(name, outline, axis, a, b, mat, r=.006, segments=2, smooth=40, at=None):
    """Kapalı bir dış hattı axis boyunca a'dan b'ye uzatır. axis 'x': noktalar (y, z), 'y': noktalar (x, z)."""
    bm = bmesh.new()
    def put(u, v, w):
        return bm.verts.new((w, u, v) if axis == "x" else (u, w, v))
    lo, hi = [put(u, v, a) for u, v in outline], [put(u, v, b) for u, v in outline]
    caps = [bm.faces.new(lo), bm.faces.new(hi)]
    n = len(outline)
    for i in range(n):
        bm.faces.new((lo[i], lo[(i + 1) % n], hi[(i + 1) % n], hi[i]))
    if r > 0:
        bevel(bm, r, segments, {e for f in caps for e in f.edges})
    return add(name, bm, mat, smooth, at)


def lathe(name, profile, at, mat, seg=16, smooth=45, turn=None):
    """Torna: profile (yarıçap, yükseklik) aşağıdan yukarı."""
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        rings.append([bm.verts.new((0, 0, z))] if r < 1e-5 else [bm.verts.new((r * math.cos(i * math.tau / seg), r * math.sin(i * math.tau / seg), z)) for i in range(seg)])
    for lo, hi in zip(rings, rings[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            face = [lo[i % len(lo)], lo[j % len(lo)], hi[j % len(hi)], hi[i % len(hi)]]
            face = [v for k, v in enumerate(face) if v not in face[:k]]
            if len(face) > 2:
                bm.faces.new(face)
    return add(name, bm, mat, smooth, Matrix.Translation(at) @ (turn or Matrix()))


def tube(name, points, r, mat, seg=8, closed=False, at=None):
    """Noktalardan geçen boru. Çerçeve bir noktadan ötekine taşınır, burulmaz."""
    bm = bmesh.new()
    pts = [Vector(p) for p in points]
    n = len(pts)
    rings, side = [], None
    for i, p in enumerate(pts):
        before, after = (pts[i - 1], pts[(i + 1) % n]) if closed else (pts[max(i - 1, 0)], pts[min(i + 1, n - 1)])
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


def cushion(name, c, size, mat, puff=.35):
    """Dolgun minder: köşeleri yuvarlak kutu, yüzeyi Subdivision ile şişer."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=3, use_grid_fill=True)
    for v in bm.verts:
        x, y, z = v.co * 2
        round_ = 1 - .06 * (x * x * y * y)
        v.co = Vector((x * round_ / 2, y * round_ / 2, z / 2 * (1 + puff * (1 - x * x) * (1 - y * y) * .5)))
    bm.transform(Matrix.Translation(c) @ Matrix.Diagonal((*size, 1)))
    obj = add(name, bm, mat, 180)
    obj.modifiers.new("puf", "SUBSURF").levels = 1
    return obj


def round_rect(w, h, r, seg=4):
    pts = []
    for q, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for i in range(seg + 1):
            a = (q * 90 + 90 * i / seg) * math.pi / 180
            pts.append((sx * (w / 2 - r) + math.cos(a) * r, sy * (h / 2 - r) + math.sin(a) * r))
    return pts


# ---------- piyano ----------
def piano():
    # gövde: iki yanı ve önü yumuşak köşeli, altında koyu kaide
    box("kaide", (0, .22, .035), (1.22, .35, .07), "Black", .012)
    box("govde", (0, .22, .52), (1.2, .33, .92), "B", .028, 3)
    box("yaldiz kusak", (0, .212, .972), (1.206, .35, .012), "Gold", .004, 1)
    # kapak: önden bakınca hafif kemer
    n = 14
    top = [(-.64 + 1.28 * i / n, 1.0 + .05 * (1 - (2 * i / n - 1) ** 2)) for i in range(n + 1)]
    extrude("kapak", [(.64, .98), *reversed(top), (-.64, .98)], "y", 0, .412, "B", .011, 2, 30)

    # üst ve alt ön pano, içinde yaldız çerçeve
    for name, z, h in (("ust", .795, .27), ("alt", .265, .29)):
        box(name + " pano", (0, .048, z), (1.05, .022, h), "B2", .008)
        tube(name + " cerceve", [(x, .035, z + y) for x, y in round_rect(.97, h - .07, .035)], .0045, "Gold", 6, closed=True)

    # klavye yatağı, yan kollar, tuş kapağı
    box("yatak", (0, -.075, .487), (1.2, .3, .075), "B", .016, 2)
    box("esik", (0, -.222, .525), (1.07, .022, .05), "B", .007)
    arm = [(.06, .47), (.06, .7), (.03, .69), (0, .655), (-.04, .622), (-.1, .605), (-.165, .6), (-.205, .585), (-.23, .555), (-.232, .52), (-.215, .49), (-.18, .47)]
    for e in (-1, 1):
        extrude(f"kol {e}", arm, "x", e * .575 - .036, e * .575 + .036, "B", .011, 2, 35)
    lid = [(.05, .55), (.052, .7), (.034, .702), (.02, .68), (.002, .64), (-.022, .605), (-.03, .575), (-.028, .556)]
    extrude("tus kapagi", lid, "x", -.54, .54, "B", .004, 1, 50)
    box("marka", (0, -.012, .638), (.2, .004, .02), "Gold", .001, 1, at=Matrix.Translation((0, -.012, .638)) @ Matrix.Rotation(math.radians(-33), 4, "X") @ Matrix.Translation((0, .012, -.638)))
    box("kece", (0, -.034, .555), (1.074, .008, .01), "Red", .002, 1)

    # beş oktav: her tuş ayrı
    white, pitch = 35, 1.066 / 35
    for i in range(white):
        x = -.533 + pitch * (i + .5)
        box(f"beyaz {i}", (x, -.125, .5385), (pitch - .0022, .17, .023), "White", .003, 1)
        if i % 7 in (0, 1, 3, 4, 5) and i < white - 1:
            box(f"siyah {i}", (x + pitch / 2, -.09, .557), (.0165, .102, .02), "Black", .004, 1)

    # nota sehpası ve açık defter
    tilt = Matrix.Translation((0, -.03, .706)) @ Matrix.Rotation(math.radians(-9), 4, "X")  # arkadaki panoya değmez
    desk = [(-.29, 0), (.29, 0), (.3, .02), (.29, .16)] + [(.29 * math.cos(a), .185 + .05 * math.sin(a)) for a in [math.pi * k / 10 for k in range(11)]] + [(-.29, .16), (-.3, .02)]
    extrude("sehpa", desk, "y", 0, .014, "B2", .004, 1, 50, tilt)
    box("sehpa dudagi", (0, -.016, .008), (.58, .034, .014), "Gold", .004, 1, at=tilt)
    for e in (-1, 1):
        page(e, tilt)

    # ayaklar: tornalı, yaldız pabuçlu; pedallar
    turned = [(0, .05), (.024, .05), (.03, .062), (.019, .085), (.024, .15), (.036, .26), (.038, .33), (.026, .39), (.02, .405), (.034, .42), (.036, .452), (0, .452)]
    for e in (-1, 1):
        lathe(f"ayak {e}", turned, (e * .56, -.17, 0), "B", 14)
        lathe(f"pabuc {e}", [(0, 0), (.02, 0), (.03, .01), (.031, .028), (.024, .052), (0, .052)], (e * .56, -.17, 0), "Gold", 14)
        box(f"kizak {e}", (e * .56, -.05, .035), (.05, .24, .035), "B", .01)
    box("pedal levhasi", (0, .038, .1), (.27, .018, .075), "GoldDark", .006)
    for i in (-1, 0, 1):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bm.transform(Matrix.Diagonal((.026, .13, .01, 1)))
        for v in bm.verts:
            if v.co.y < 0:
                v.co.x *= 1.45
        bevel(bm, .0045, 2)
        add(f"pedal {i}", bm, "Gold", 40, Matrix.Translation((i * .075, -.022, .078)) @ Matrix.Rotation(math.radians(9), 4, "X"))

    # kapağın üstünde pirinç okuma lambası
    lathe("lamba tabani", [(0, 0), (.05, 0), (.052, .008), (.02, .018), (.009, .026), (0, .026)], (0, .23, 1.046), "Gold", 16)
    tube("lamba kolu", [(0, .23, 1.06), (0, .23, 1.11)] + [(0, .165 + .065 * math.cos(a), 1.11 + .066 * math.sin(a)) for a in [math.pi * k / 16 for k in range(1, 9)]] + [(0, .11, 1.174)], .0065, "Gold", 7)
    shade = [(.034 * math.cos(a), .034 * math.sin(a)) for a in [math.pi * k / 10 for k in range(11)]] + [(-.029, -.004), (.029, -.004)]
    extrude("abajur", shade, "x", -.13, .13, "GreenDark", .004, 1, 50, Matrix.Translation((0, .1, 1.148)))
    box("ampul", (0, .1, 1.1425), (.23, .044, .004), "GlowWarm", .001, 1)

    bench()


def page(e, tilt):
    """Defterin bir yaprağı: ortadan kenara kıvrılır; üstünde dizekler ve notalar."""
    w, h, seg = .185, .205, 6
    def at(u, v, lift=0.0):
        return Vector((e * (.004 + u * w), -.006 - .02 * math.sin(math.pi * min(1, u * 1.05)) * (1 - .35 * u) - lift, .018 + v * h))
    def sheet(name, u0, u1, v0, v1, mat, lift, steps):
        bm = bmesh.new()
        rows = [[bm.verts.new(at(u0 + (u1 - u0) * i / steps, v, lift)) for i in range(steps + 1)] for v in (v0, v1)]
        for i in range(steps):
            bm.faces.new((rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]))
        bm.normal_update()
        if bm.faces[:][0].normal.y > 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
        mesh = bpy.data.meshes.new(name)
        bm.transform(tilt)
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        mesh.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat))
        for p in mesh.polygons:
            p.use_smooth = True
        parts.append(obj)
    sheet(f"yaprak {e}", 0, 1, 0, 1, "White", 0, seg)
    for s in range(4):
        base = .8 - s * .215
        for line in range(3):
            sheet(f"dizek {e} {s} {line}", .08, .93, base + line * .032, base + line * .032 + .009, "Gray", .0008, 4)
        for k in range(4):
            u, v = .17 + k * .2 + (s * 3 + k) % 3 * .02, base + ((s * 5 + k * 3) % 4) * .022 - .01
            sheet(f"nota {e} {s} {k}", u, u + .055, v, v + .034, "Black", .0014, 1)
            sheet(f"sap {e} {s} {k}", u + .043, u + .055, v, v + .115, "Black", .0014, 1)


def bench():
    c = -.5
    cushion("minder", (0, c, .372), (.6, .29, .058), "A")
    tube("fitil", [(x, c + y, .35) for x, y in round_rect(.592, .282, .03)], .006, "Gold", 6, closed=True)
    box("bank", (0, c, .326), (.57, .26, .045), "B", .01)
    for x in (-.18, -.06, .06, .18):
        for y in (-.055, .055):
            ball(f"dugme {x} {y}", (x, c + y, .4085), (.01, .01, .005), "Gold", 8, 5)
    for x in (-1, 1):
        for y in (-1, 1):
            lathe(f"bank ayagi {x} {y}", [(0, .02), (.012, .02), (.014, .05), (.011, .09), (.021, .2), (.023, .27), (.018, .305), (0, .305)], (x * .245, c + y * .095, 0), "B", 10)
            lathe(f"bank pabucu {x} {y}", [(0, 0), (.014, 0), (.018, .008), (.013, .024), (0, .024)], (x * .245, c + y * .095, 0), "Gold", 10)
        tube(f"bank kayidi {x}", [(x * .245, c - .09, .11), (x * .245, c + .09, .11)], .009, "B", 7)
    tube("bank orta kayidi", [(-.245, c, .11), (.245, c, .11)], .009, "B", 7)


# ---------- mikrofon ----------
def mic():
    # ağır taban: altında lastik, üstünde kubbe ve yaldız halka
    lathe("lastik", [(0, 0), (.138, 0), (.142, .006), (.14, .013), (0, .013)], (0, 0, 0), "Black", 28)
    lathe("taban", [(.137, .012), (.134, .02), (.105, .031), (.05, .038), (.026, .05), (.02, .068), (0, .068)], (0, 0, 0), "Charcoal", 28, 60)
    tube("taban halkasi", [(.085 * math.cos(a), .085 * math.sin(a), .0345) for a in [math.tau * k / 28 for k in range(28)]], .0035, "Gold", 5, closed=True)

    # iki kademeli çubuk, arada sıkma bileziği
    lathe("alt cubuk", [(0, .05), (.0125, .05), (.0125, .6), (0, .6)], (0, 0, 0), "LightGray", 12)
    lathe("bilezik", [(0, .585), (.017, .585), (.021, .592), (.021, .65), (.017, .658), (.011, .672), (0, .672)], (0, 0, 0), "Gold", 10, 30)
    lathe("ust cubuk", [(0, .66), (.009, .66), (.009, .945), (0, .945)], (0, 0, 0), "Steel", 10)
    lathe("mafsal", [(0, .93), (.013, .93), (.017, .94), (.017, .962), (.01, .972), (0, .972)], (0, 0, 0), "Charcoal", 12)

    # eski sahne mikrofonu: koyu göbek, çevresinde parlak kaburgalar. Şarkıcıya (+y) yatık
    lean = Matrix.Translation((0, .012, .972)) @ Matrix.Rotation(math.radians(-16), 4, "X") @ Matrix.Translation((0, 0, .078))
    hx, hy, hz = .041, .036, .068
    def shell(t, k=1.0, p=2.6):
        c, s = math.cos(t), math.sin(t)
        return math.copysign(abs(c) ** (2 / p), c) * k, math.copysign(abs(s) ** (2 / p), s) * k
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=12, radius=1)
    for v in bm.verts:
        x, y, z = v.co
        m = (abs(x) ** 2.6 + abs(y) ** 2.6 + abs(z) ** 2.6) ** (1 / 2.6)
        v.co = Vector((x / m * hx * .9, y / m * hy * .9, z / m * hz * .94))
    add("gobek", bm, "DarkGray", 180, lean)
    for i in range(-3, 4):
        x = i / 3.35 * hx
        k = (1 - abs(x / hx) ** 2.6) ** (1 / 2.6)
        tube(f"kaburga {i}", [(x, y * hy, z * hz) for y, z in (shell(math.tau * j / 20, k) for j in range(20))], .0036, "LightGray", 5, closed=True, at=lean)
    for z, r in ((0, .0062), (.031, .0036), (-.031, .0036)):
        k = (1 - abs(z / hz) ** 2.6) ** (1 / 2.6)
        tube(f"kusak {z}", [(x * hx * 1.02, y * hy * 1.02, z) for x, y in (shell(math.tau * j / 24, k) for j in range(24))], r, "Gold" if z == 0 else "LightGray", 5, closed=True, at=lean)
    lathe("boyun", [(0, -.09), (.011, -.09), (.016, -.07), (.02, -.058), (0, -.058)], (0, 0, 0), "Charcoal", 12, turn=lean)

    # kablo: boyundan sarkar, çubuğa dolanır, tabanın çevresinde bir kangal yapar
    path = [(0, -.012, .985), (.004, -.03, .97), (.01, -.034, .93), (.012, -.02, .89)]
    for k in range(31):
        a = -1.2 + k / 30 * math.tau * 2.5
        path.append((.0185 * math.cos(a), .0185 * math.sin(a), .87 - k / 30 * .24 if k < 12 else .774 - (k - 12) / 18 * .1))
    for k in range(1, 13):
        a, t = -1.2 + math.tau * 2.5 + k * .25, k / 12
        path.append(((.0225 + .004 * t) * math.cos(a), (.0225 + .004 * t) * math.sin(a), .674 - t * .59))
    a0 = -1.2 + math.tau * 2.5 + 3
    for k in range(1, 9):
        t = k / 8
        a, r = a0 + t * 1.1, .0265 + (.158 - .0265) * t
        path.append((r * math.cos(a), r * math.sin(a), max(.006, .084 * (1 - t) ** 1.1 + .006 + .012 * math.sin(math.pi * t))))
    for k in range(1, 40):
        a = a0 + 1.1 + k / 39 * math.tau * 1.35
        path.append(((.158 + .009 * math.sin(k * .4)) * math.cos(a), (.158 + .009 * math.sin(k * .4)) * math.sin(a), .006 + (.009 if k > 30 else 0)))
    tube("kablo", path, .0052, "Black", 6)


# ---------- yazma ----------
def save(name):
    """Bütün parçaları tek listede toplar. Biçim: ModelFile.cs."""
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
            tris.append((ids[0], ids[2], ids[1], slots.index(slot)))  # y ile z yer değiştirince dönüş yönü ters olur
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
    print(f"MODEL {name}: {len(parts)} parça, {len(verts)} nokta, {len(tris)} üçgen, {slots}, {[round(x, 3) for x in lo]} .. {[round(x, 3) for x in hi]}")


for prop, make in (("piano", piano), ("mic", mic)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()
    make()
    bpy.context.view_layer.update()
    save(prop)
