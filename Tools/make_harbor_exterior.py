"""Limanın balıkçı teknesi, sandalı, vinci, deniz feneri ve şamandırası (#692). Blender'da kurulur, oyunun okuduğu küçük dosyaya yazılır.

Çalıştırmak için (Blender 5.2 LTS ile yazıldı):
    blender --background --factory-startup --python Tools/make_harbor_exterior.py

Çıktı: Assets/Resources/Models/trawler, skiff, crane, lighthouse, buoy (.bytes). Oyunda ModelFile.cs okur, MeshKit.Model çizer.
Malzemenin adı renktir: Palette.cs içindeki bir Pal adı ya da teknenin seçtiği renkler: A = gövde, B = şerit.
Ölçüler metre. x sağ, y ileri (teknenin burnu), z yukarı; Unity'de y ile z yer değiştirir. Teknelerde z = 0 suyun yüzüdür.
Parça ve yazma işlevleri Tools/make_stage_props.py ile aynıdır.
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
def add(name, bm, mat, smooth=40, at=None, turned=False):
    """Biten parçayı sahneye koyar. smooth: bu açıdan (derece) yumuşak kenarlar yuvarlak gölgelenir."""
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


def skin(name, grid, mat, face, smooth=50):
    """Nokta satırlarından açık yüzey: grid[i][j]. face: yüzün baktığı yön. Üst üste binen noktalar birleşir."""
    bm = bmesh.new()
    rows = [[bm.verts.new(p) for p in row] for row in grid]
    for a, b in zip(rows, rows[1:]):
        for j in range(len(a) - 1):
            bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-4)
    bm.normal_update()
    if sum(f.normal.dot(Vector(face)) * f.calc_area() for f in bm.faces) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return add(name, bm, mat, smooth, turned=True)


def ring(name, c, r, thick, mat, axis="x", seg=14, tube_seg=6):
    """Simit: lastik usturmaça, can simidi."""
    pts = []
    for i in range(seg):
        u, v = r * math.cos(i * math.tau / seg), r * math.sin(i * math.tau / seg)
        pts.append({"x": (c[0], c[1] + u, c[2] + v), "y": (c[0] + u, c[1], c[2] + v), "z": (c[0] + u, c[1] + v, c[2])}[axis])
    return tube(name, pts, thick, mat, tube_seg, closed=True)


# ---------- gövde ----------
def smooth01(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


class Hull:
    """Teknenin gövdesi: t 0 kıç, 1 burun; u 0 omurga, 1 küpeşte."""
    def __init__(self, length, beam, side, draft, lift, transom=.76):
        self.l, self.b, self.side, self.draft, self.lift, self.transom = length, beam, side, draft, lift, transom

    def half(self, t):
        aft = self.transom + (1 - self.transom) * math.sin(min(t / .42, 1) * math.pi / 2)
        fore = 1 - max(0, (t - .42) / .58) ** 2.3
        return self.b / 2 * aft * max(fore, 0)

    def top(self, t):
        return self.side + self.lift * max(0, (t - .3) / .7) ** 2 + self.lift * .16 * max(0, (.3 - t) / .3) ** 2

    def keel(self, t):
        return -self.draft + (self.draft + self.top(t) * .35) * max(0, (t - .72) / .28) ** 2.4

    def at(self, t, u, e=1, inset=0.0):
        """Gövdenin bir noktası. inset: içeri doğru kaç metre."""
        k, h = self.keel(t), self.top(t)
        full = .42 + .4 * smooth01((t - .45) / .55)  # kıç dolgun, burun keskin
        x = max(self.half(t) * u ** full - inset, 0)
        z = k + (h - k) * u ** 1.25
        rake = self.l * .055 * smooth01((t - .6) / .4) * u  # burun suyun üstünde öne yatar
        return (e * x, -self.l / 2 + self.l * .945 * t + rake, z)

    def level(self, t, z):
        """Gövdenin z yüksekliğindeki u'su."""
        k, h = self.keel(t), self.top(t)
        return max(0, min(1, (z - k) / (h - k))) ** (1 / 1.25)

    def shell(self, waterline, stripe):
        """Su altı koyu, gövde A, küpeştenin altında B şeridi, kıçta ayna."""
        n = 20
        def rows(lo, hi, m, e):
            out = []
            for i in range(n + 1):
                t = i / n
                a, b = lo(t), hi(t)
                out.append([self.at(t, a + (b - a) * j / m, e) for j in range(m + 1)])
            return out
        water, belt = (lambda t: self.level(t, waterline)), (lambda t: self.level(t, self.top(t) - stripe))
        for e in (-1, 1):
            skin(f"karina {e}", rows(lambda t: 0, water, 5, e), "RedDark", (e, 0, -.3))
            skin(f"borda {e}", rows(water, belt, 5, e), "A", (e, 0, 0))
            skin(f"serit {e}", rows(belt, lambda t: 1, 2, e), "B", (e, 0, 0))
        for lo, hi, mat in ((0, water(0), "RedDark"), (water(0), belt(0), "A"), (belt(0), 1, "B")):
            us = [lo + (hi - lo) * j / 4 for j in range(5)]
            skin("ayna " + mat, [[self.at(0, u, e) for u in us] for e in (-1, 1)], mat, (0, -1, 0))

    def rail(self, r, mat):
        """Küpeşte: gövdenin üst kenarını dolanan ahşap."""
        n = 18
        left = [self.at(i / n, 1, -1, .01) for i in range(n)]
        right = [self.at(i / n, 1, 1, .01) for i in range(n)]
        tip = self.at(1, 1, 1)
        tube("kupeste", [Vector(p) + Vector((0, 0, r * .4)) for p in left + [tip] + right[::-1]], r, mat, 8, closed=True)

    def deck(self, drop, mat, t0=0.0, t1=.97, inset=.05, seam="WoodDark"):
        """Güverte: küpeşteden drop kadar aşağıda; tahtaları boyuna. İç yüzler de kapanır."""
        n = 16
        ts = [t0 + (t1 - t0) * i / n for i in range(n + 1)]
        row = []
        for t in ts:
            z = self.top(t) - drop
            x, y, _ = self.at(t, self.level(t, z), 1, inset)
            row.append((x, y, z))
        skin("guverte", [[(x * f, y, z) for f in (-1, -.5, 0, .5, 1)] for x, y, z in row], mat, (0, 0, 1), 20)
        for f in (-.6, -.3, 0, .3, .6):
            pts = [(x * f, y, z + .004) for x, y, z in row if x > .12]
            if len(pts) > 1:
                skin(f"derz {f}", [[(px - .006, py, pz), (px + .006, py, pz)] for px, py, pz in pts], seam, (0, 0, 1))
        for e in (-1, 1):
            skin(f"ic yuz {e}", [[(e * x, y, z), tuple(Vector(self.at(t, 1, e, inset * .7)))] for t, (x, y, z) in zip(ts, row)], "WoodMid", (-e, 0, .3))
        skin("ic ayna", [[(e * row[0][0], row[0][1] + inset, row[0][2]), (e * self.at(t0, 1, 1, inset)[0], row[0][1] + inset, self.top(t0))] for e in (-1, 1)], "WoodMid", (0, 1, 0))


# ---------- balıkçı teknesi ----------
def trawler():
    h = Hull(4.4, 1.62, .5, .3, .46)
    h.shell(.05, .1)
    h.rail(.034, "WoodDark")
    h.deck(.17, "WoodLight")
    for t in (.12, .3, .48):  # bordada lastik usturmaçalar
        for e in (-1, 1):
            x, y, z = h.at(t, h.level(t, .24), e, -.05)
            ring(f"lastik {t} {e}", (x, y, z), .1, .038, "Black", "x", 12, 6)
            tube(f"ip {t} {e}", [(x, y, z + .1), h.at(t, 1, e, -.01)], .008, "BeigeDark", 4)

    # kaptan köşkü: eğik ön cam, saçaklı çatı
    z0 = h.top(.45) - .17
    cab = [(-.62, z0), (.26, z0), (.18, z0 + .98), (-.62, z0 + .98)]
    extrude("kosk", cab, "x", -.4, .4, "White", .03, 2)
    extrude("kosk etegi", [(-.635, z0), (.275, z0), (.262, z0 + .2), (-.635, z0 + .2)], "x", -.412, .412, "A", .012, 1)
    for e in (-1, 1):
        for y, w in ((-.4, .3), (-.03, .3)):
            box(f"cam cerceve {y} {e}", (e * .4, y, z0 + .68), (.025, w + .05, .35), "WoodDark", .008, 1)
            box(f"cam {y} {e}", (e * .407, y, z0 + .68), (.024, w, .3), "GlowWarm", .006, 1)
    lean = Matrix.Translation((0, .212, z0 + .69)) @ Matrix.Rotation(math.radians(4.7), 4, "X")
    for x in (-.24, 0, .24):
        box(f"on cerceve {x}", (x, 0, 0), (.25, .025, .35), "WoodDark", .008, 1, at=lean)
        box(f"on cam {x}", (x, .01, 0), (.2, .024, .3), "FeltBlue", .006, 1, at=lean)
    box("kapi", (0, -.625, z0 + .43), (.36, .03, .8), "WoodMid", .01, 1)
    ball("kapi kolu", (.12, -.65, z0 + .42), .02, "Gold", 8, 6)
    extrude("cati", [(-.76, z0 + .97), (.36, z0 + 1.02), (.36, z0 + 1.07), (-.2, z0 + 1.1), (-.76, z0 + 1.03)], "x", -.5, .5, "B", .02, 2)
    ring("can simidi", (.425, -.215, z0 + .32), .115, .034, "Orange", "x", 16, 7)
    for i in range(4):
        a = i * math.tau / 4 + .4
        ball(f"simit bandi {i}", (.427, -.215 + .115 * math.cos(a), z0 + .32 + .115 * math.sin(a)), (.037, .03, .03), "White", 8, 6)

    # çatının üstü: radar, egzoz, seyir feneri
    lathe("egzoz", [(0, 0), (.05, 0), (.05, .3), (.062, .31), (.062, .36), (0, .36)], (-.3, -.52, z0 + 1.02), "Charcoal", 10)
    lathe("radar ayagi", [(0, 0), (.03, 0), (.025, .16), (0, .16)], (.2, -.1, z0 + 1.06), "LightGray", 8)
    box("radar", (.2, -.1, z0 + 1.25), (.46, .07, .06), "White", .025, 2, at=None)
    lathe("fener", [(0, 0), (.035, 0), (.035, .07), (0, .09)], (-.02, .3, z0 + 1.06), "GlowWarm", 8)

    # direk, bumba ve gerdirmeler
    mast = -.92
    top = z0 + 2.05
    lathe("direk", [(0, 0), (.045, 0), (.03, top - z0), (0, top - z0 + .02)], (0, mast, z0), "WoodDark", 10)
    boom = (0, -2.02, z0 + 1.35)
    tube("bumba", [(0, mast, z0 + .75), boom], .026, "WoodDark", 8)
    ball("direk topuzu", (0, mast, top + .02), .045, "Gold", 8, 6)
    for i, (p, q) in enumerate((((0, mast, top - .04), boom), ((0, mast, top - .04), h.at(.98, 1, 1)), ((0, mast, top - .1), h.at(.18, 1, -1)), ((0, mast, top - .1), h.at(.18, 1, 1)))):
        tube(f"gergi {i}", [p, q], .008, "Charcoal", 4)
    tube("vinc teli", [boom, (0, -2.02, z0 + .62)], .007, "Charcoal", 4)
    box("makara", (0, -2.02, z0 + .58), (.07, .07, .1), "Iron", .015, 1)
    for i in range(5):  # bayraklar: burna inen telde
        a, b = Vector((0, mast, top - .04)), Vector(h.at(.98, 1, 1))
        p, q = a.lerp(b, .5 + i * .08), a.lerp(b, .56 + i * .08)
        mat = ("Red", "Yellow", "Teal", "White", "Orange")[i]
        for s in (-.003, .003):
            skin(f"bayrak {i} {s}", [[(s, p.y, p.z), (s, q.y, q.z)], [(s, (p.y + q.y) / 2, (p.z + q.z) / 2 - .13)] * 2], mat, (s, 0, 0))

    # kıçta ağ tamburu, balık kasaları, kangal
    for e in (-1, 1):
        extrude(f"tambur ayagi {e}", [(-1.62, z0), (-1.34, z0), (-1.43, z0 + .34), (-1.53, z0 + .34)], "x", e * .44 - .025, e * .44 + .025, "Iron", .01, 1)
        lathe(f"tambur yani {e}", [(0, -.015), (.21, -.015), (.21, .015), (0, .015)], (e * .37, -1.48, z0 + .32), "SteelDark", 14, turn=Matrix.Rotation(math.pi / 2, 4, "Y"))
    lathe("sarili ag", [(0, -.35), (.13, -.35), (.165, -.22), (.15, -.08), (.172, .06), (.15, .2), (.13, .35), (0, .35)], (0, -1.48, z0 + .32), "GreenDark", 14, turn=Matrix.Rotation(math.pi / 2, 4, "Y"))
    for i in range(6):
        ball(f"ag mantari {i}", (-.28 + i * .11, -1.36 + (i % 2) * .03, z0 + .46), .034, "Orange", 8, 6)
    for i, (x, y, r) in enumerate(((.5, -1.02, 6), (.52, -.72, -5))):
        turn = Matrix.Translation((x, y, z0 + .08)) @ Matrix.Rotation(math.radians(r), 4, "Z")
        box(f"kasa {i}", (0, 0, 0), (.2, .27, .15), "Blue" if i == 0 else "WoodLight", .012, 1, at=turn)
        box(f"buz {i}", (0, 0, .07), (.16, .23, .03), "White", .008, 1, at=turn)
        for k in range(4):
            ball_at = turn @ Vector((-.045 + k % 2 * .08, -.08 + k * .05, .095))
            ball(f"balik {i} {k}", tuple(ball_at), (.018, .062, .016), "Steel", 8, 6)
    coil = [(.13 * math.cos(k * .5) - .42, .13 * math.sin(k * .5) - .98, z0 + .02 + k * .0035) for k in range(38)]
    tube("halat", coil, .018, "BeigeDark", 6)

    # burunda ırgat, çapa ve babalar
    zb = h.top(.8) - .17
    lathe("irgat", [(0, 0), (.09, 0), (.06, .05), (.055, .16), (.085, .19), (.085, .22), (0, .23)], (0, 1.1, zb), "Iron", 12)
    x, y, z = h.at(.9, 1, 1, -.03)
    tube("capa sapi", [(x, y, z + .02), (x + .02, y + .06, z - .3)], .016, "Iron", 6)
    tube("capa kollari", [(x + .1, y - .06, z - .2), (x + .07, y + .02, z - .3), (x + .02, y + .07, z - .33), (x - .02, y + .14, z - .29), (x - .02, y + .2, z - .18)], .015, "Iron", 6)
    for e in (-1, 1):
        p = h.at(.74, 1, e, .06)
        lathe(f"baba {e}", [(0, 0), (.025, 0), (.025, .09), (.04, .1), (.04, .12), (0, .125)], p, "Iron", 8)


# ---------- sandal ----------
def skiff():
    h = Hull(2.6, 1.02, .34, .16, .2, .8)
    h.shell(.02, .06)
    h.rail(.024, "WoodDark")
    h.deck(.27, "WoodMid", t1=.9, inset=.035)
    for t in (.16, .44, .7):  # oturaklar
        z = h.top(t) - .1
        x, y, _ = h.at(t, h.level(t, z), 1, .02)
        box(f"oturak {t}", (0, y, z), (x * 2, .19, .03), "WoodLight", .008, 1)
    for i in range(1, 8):  # ıskarmozlar: içeride kaburgalar
        t = i / 9
        for e in (-1, 1):
            tube(f"kaburga {i} {e}", [h.at(t, h.level(t, h.top(t) - d), e, .03) for d in (.26, .14, .02)], .012, "WoodDark", 5)
    for e in (-1, 1):  # kürekler oturakların üstünde yatar
        a, b = Vector((e * .16, -.98, .33)), Vector((e * .27, .82, .36))
        tube(f"kurek {e}", [a, b], .016, "WoodLight", 6)
        d = (b - a).normalized()
        box(f"kurek palasi {e}", (0, 0, 0), (.1, .36, .016), "WoodLight", .006, 1, at=Matrix.Translation(a - d * .12) @ Matrix.Rotation(math.radians(-3.5 * e), 4, "Z"))
        p = h.at(.5, 1, e, .01)
        tube(f"iskarmoz {e}", [(p[0], p[1] - .025, p[2] + .07), (p[0], p[1] - .025, p[2]), (p[0], p[1] + .025, p[2]), (p[0], p[1] + .025, p[2] + .07)], .007, "Iron", 5)
    tube("halat", [(.09 * math.cos(k * .5), .92 + .09 * math.sin(k * .5), h.top(.8) - .24 + k * .003) for k in range(30)], .014, "BeigeDark", 6)
    lathe("kova", [(0, 0), (.06, 0), (.08, .13), (.086, .13), (.086, .14), (.07, .14), (.055, .02), (0, .02)], (-.14, -.62, h.top(.25) - .27), "Zinc", 12)


# ---------- vinç ----------
def lattice(name, a, b, w0, w1, bays, mat, r=.035):
    """Kafes kol: dört boru ve aralarında çapraz bağlar."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    side = d.cross(Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((0, 1, 0))).normalized()
    up = side.cross(d)
    def corner(t, i):
        w = (w0 + (w1 - w0) * t) / 2
        return a.lerp(b, t) + side * w * (1 if i in (0, 3) else -1) + up * w * (1 if i < 2 else -1)
    for i in range(4):
        tube(f"{name} boru {i}", [corner(0, i), corner(1, i)], r, mat, 6)
    for k in range(bays):
        t0, t1 = k / bays, (k + 1) / bays
        for i in range(4):
            j = (i + 1) % 4
            tube(f"{name} capraz {k} {i}", [corner(t0, i), corner(t1, j)] if k % 2 else [corner(t0, j), corner(t1, i)], r * .55, mat, 4)
            tube(f"{name} kusak {k} {i}", [corner(t1, i), corner(t1, j)], r * .55, mat, 4)


def crane():
    """Rıhtım vinci: dört ayaklı kaide, dönen makine dairesi, kafes kol. Kol +y'ye uzanır; uç 4,2 metrede, 8 metre yüksekte."""
    for x in (-.9, .9):
        for y in (-.9, .9):
            box(f"pabuc {x} {y}", (x, y, .08), (.36, .46, .16), "Iron", .03, 1)
            for dy in (-.12, .12):
                lathe(f"teker {x} {y} {dy}", [(0, -.05), (.1, -.05), (.1, .05), (0, .05)], (x, y + dy, .08), "SteelDark", 12, turn=Matrix.Rotation(math.pi / 2, 4, "Y"))
            tube(f"ayak {x} {y}", [(x, y, .14), (x * .56, y * .56, 4.1)], .085, "Yellow", 8)
    for z in (1.5, 2.9):
        w = .9 * (1 - z / 4 * .44)
        for p, q in (((-w, -w), (w, -w)), ((w, -w), (w, w)), ((w, w), (-w, w)), ((-w, w), (-w, -w))):
            tube(f"kusak {z} {p}", [(*p, z), (*q, z)], .045, "Yellow", 6)
        lo = .9 * (1 - (z - 1.4) / 4 * .44)
        for e in (-1, 1):
            tube(f"capraz {z} {e}", [(-lo, e * lo, z - 1.4 + .1), (w, e * w, z)], .03, "Yellow", 5)
    for i in range(12):  # merdiven
        box(f"basamak {i}", (-.79 + i * .025, 0, .45 + i * .3), (.03, .34, .03), "Iron", 0)
    for e in (-1, 1):
        tube(f"merdiven {e}", [(-.86, e * .17, .15), (-.52, e * .17, 4.2)], .02, "Iron", 5)

    lathe("dondurme halkasi", [(0, 4.05), (.78, 4.05), (.78, 4.17), (.66, 4.2), (.66, 4.34), (0, 4.34)], (0, 0, 0), "SteelDark", 22)
    box("platform", (0, -.2, 4.38), (1.7, 2.1, .1), "Iron", .02, 1)
    box("makine dairesi", (0, -.55, 4.94), (1.36, 1.2, 1.04), "Orange", .06, 2)
    box("makine catisi", (0, -.55, 5.5), (1.46, 1.3, .08), "Charcoal", .02, 1)
    for i in range(5):
        for e in (-1, 1):
            box(f"panjur {i} {e}", (e * .69, -.6, 4.72 + i * .1), (.03, .7, .035), "Charcoal", 0)
    box("denge agirligi", (0, -1.3, 4.8), (1.2, .34, .62), "DarkGray", .04, 1)
    box("kabin", (.46, .42, 4.86), (.6, .72, .86), "Yellow", .05, 2)
    box("kabin cami", (.46, .785, 4.95), (.48, .03, .5), "GlowWarm", .01, 1)
    for e in (.155, .765):
        box(f"kabin yan cami {e}", (e, .44, 4.98), (.03, .46, .4), "FeltBlue", .01, 1)
    tip = (0, 4.2, 8)
    lattice("kol", (-.2, .45, 4.75), tip, .5, .2, 9, "Yellow")
    lattice("kule", (0, -.5, 5.5), (0, -.7, 6.9), .5, .22, 3, "Yellow", .03)
    for e in (-.08, .08):
        tube(f"aski {e}", [(e, -.7, 6.95), (e, 4.15, 8.06)], .016, "Charcoal", 4)
        tube(f"geri aski {e}", [(e, -.7, 6.95), (e, -1.3, 5.1)], .016, "Charcoal", 4)
        tube(f"tel {e}", [(e, 4.2, 7.95), (e, 4.2, 4.05)], .012, "Charcoal", 4)
    for x in (-.05, .05):
        lathe(f"makara {x}", [(0, -.02), (.15, -.02), (.12, 0), (.15, .02), (0, .02)], (x, 4.2, 8.02), "Iron", 14, turn=Matrix.Rotation(math.pi / 2, 4, "Y"))
    box("kanca blogu", (0, 4.2, 3.95), (.26, .16, .26), "Yellow", .03, 1)
    tube("kanca", [(0, 4.2, 3.84), (0, 4.2, 3.72), (.07, 4.2, 3.64), (.02, 4.2, 3.55), (-.07, 4.2, 3.6)], .026, "Iron", 7)
    for e in (-1, 1):
        for g in (-1, 1):
            tube(f"sapan {e} {g}", [(0, 4.2, 3.58), (e * .42, 4.2 + g * .3, 3.2)], .013, "BeigeDark", 4)
    box("yuk", (0, 4.2, 2.94), (.94, .7, .5), "WoodMid", .015, 1)
    for e in (-.36, 0, .36):
        box(f"yuk citasi {e}", (e, 4.2, 2.94), (.09, .74, .54), "WoodLight", .01, 1)
    lathe("uyari lambasi", [(0, 0), (.06, 0), (.06, .09), (0, .13)], (0, 4.2, 8.17), "GlowRed", 10)


# ---------- deniz feneri ----------
def lighthouse():
    """Taş kaide, kırmızı beyaz gövde, korkuluklu balkon, camlı fener odası. Yüksekliği 7,6 metre; kapısı -y'de."""
    seg = 28
    r = lambda z: .98 - .42 * (z / 5.9) ** .8  # aşağıda geniş, yukarıda dik
    lathe("kaide", [(0, 0), (1.24, 0), (1.24, .16), (1.14, .2), (1.14, .36), (1.02, .42), (0, .42)], (0, 0, 0), "Curb", seg, 30)
    bands = 7
    for i in range(bands):
        a, b = .4 + i * 5.5 / bands, .4 + (i + 1) * 5.5 / bands
        lathe(f"govde {i}", [(r(a + (b - a) * j / 3), a + (b - a) * j / 3) for j in range(4)], (0, 0, 0), "Red" if i % 2 == 0 else "White", seg, 60)
    for i, z in enumerate((2.1, 3.7, 5.1)):  # pencereler: alttakiler yanar
        for turn in (0, math.pi * .5 + i * .9, math.pi + i * .5):
            at = Matrix.Rotation(turn, 4, "Z") @ Matrix.Translation((0, -r(z) - .005, z))
            box(f"pencere cercevesi {z} {turn}", (0, 0, 0), (.3, .09, .44), "Cream", .02, 1, at=at)
            box(f"pencere {z} {turn}", (0, -.03, 0), (.2, .06, .33), "GlowWarm", .01, 1, at=at)
            box(f"denizlik {z} {turn}", (0, -.05, -.25), (.36, .12, .05), "Cream", .01, 1, at=at)
    box("kapi kasasi", (0, -.96, .98), (.68, .2, 1.24), "Cream", .03, 1)
    box("kapi", (0, -1.04, .93), (.5, .1, 1.08), "GreenDark", .02, 1)
    ball("kapi kolu", (.17, -1.11, .92), .032, "Gold", 8, 6)
    for i in range(2):
        box(f"basamak {i}", (0, -1.32 - i * .2, .26 - i * .13), (.8, .26, .13), "Curb", .015, 1)
    # balkon
    lathe("balkon konsolu", [(r(5.6), 5.6), (.72, 5.78), (.95, 5.9), (.98, 5.92), (.98, 6.02), (0, 6.02)], (0, 0, 0), "White", seg, 40)
    for i in range(16):
        a = i * math.tau / 16
        x, y = .9 * math.cos(a), .9 * math.sin(a)
        tube(f"korkuluk {i}", [(x, y, 6), (x, y, 6.42)], .016, "Iron", 5)
    for z in (6.22, 6.42):
        ring(f"tirabzan {z}", (0, 0, z), .9, .018, "Iron", "z", 32, 5)
    # fener odası
    lathe("oda etegi", [(.56, 6.02), (.56, 6.24), (.6, 6.24), (.6, 6.28), (0, 6.28)], (0, 0, 0), "Red", 20, 40)
    lathe("isik", [(0, 6.28), (.3, 6.28), (.42, 6.5), (.42, 6.72), (.3, 6.92), (0, 6.92)], (0, 0, 0), "GlowWarm", 18, 60)
    for i in range(10):
        a = i * math.tau / 10
        x, y = .54 * math.cos(a), .54 * math.sin(a)
        tube(f"cam dikmesi {i}", [(x, y, 6.26), (x, y, 6.96)], .02, "Iron", 5)
    ring("cam kusagi", (0, 0, 6.61), .54, .014, "Iron", "z", 24, 4)
    lathe("kubbe", [(0, 6.92), (.7, 6.92), (.7, 6.98), (.6, 7.04), (.46, 7.22), (.24, 7.36), (.1, 7.4), (.1, 7.48), (0, 7.5)], (0, 0, 0), "Red", 22, 35)
    ball("topuz", (0, 0, 7.55), .08, "Gold", 10, 8)
    tube("yildirimlik", [(0, 0, 7.6), (0, 0, 7.95)], .012, "Iron", 5)


# ---------- şamandıra ----------
def buoy():
    lathe("govde", [(0, -.3), (.3, -.26), (.46, -.1), (.48, .06), (.44, .16), (.2, .22), (0, .22)], (0, 0, 0), "Red", 20, 40)
    ring("kusak", (0, 0, .05), .485, .03, "White", "z", 22, 6)
    for i in range(4):
        a = i * math.tau / 4 + math.pi / 4
        tube(f"ayak {i}", [(.27 * math.cos(a), .27 * math.sin(a), .2), (.08 * math.cos(a), .08 * math.sin(a), 1.06)], .018, "Iron", 5)
    ring("cember", (0, 0, .6), .18, .013, "Iron", "z", 16, 5)
    lathe("tepsi", [(0, 1.04), (.13, 1.04), (.13, 1.08), (0, 1.08)], (0, 0, 0), "Iron", 12)
    lathe("lamba", [(0, 1.08), (.07, 1.08), (.075, 1.2), (.04, 1.27), (0, 1.28)], (0, 0, 0), "GlowRed", 12)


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


for prop, make in (("trawler", trawler), ("skiff", skiff), ("crane", crane), ("lighthouse", lighthouse), ("buoy", buoy)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()
    make()
    bpy.context.view_layer.update()
    save(prop)
