# House Edge 3D ikon setini (49 parca) Blender 5.2 ya da yenisiyle uretir.
# Calistirma:
#   blender --background --python Tools/make_icons.py
#   blender --background --python Tools/make_icons.py -- Coin Star
#   blender --background --python Tools/make_icons.py -- --sheet C:/temp/icons_sheet.png
# Cikti: Assets/Resources/Icons/<EnumAdi>.png (128x128, RGBA seffaf arka plan)

import math
import os
import sys
import bpy
import bmesh
from mathutils import Matrix, Vector, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "Icons")
RES = 128

# House Edge Palette.cs renk ve yuzey dili (hex, metallic, roughness, emission_strength)
PALETTE = {
    "Gold":        ("#E6B552", 0.65, 0.24, 0.0),
    "GoldDark":    ("#A87A32", 0.62, 0.30, 0.0),
    "GoldBright":  ("#FFE088", 0.50, 0.18, 0.15),
    "Steel":       ("#C4CFD9", 0.72, 0.22, 0.0),
    "SteelDark":   ("#6C7785", 0.65, 0.34, 0.0),
    "Iron":        ("#2D313C", 0.42, 0.40, 0.0),
    "WoodMid":     ("#8D563B", 0.00, 0.44, 0.0),
    "WoodDark":    ("#54302A", 0.00, 0.48, 0.0),
    "WoodLight":   ("#C68E5C", 0.00, 0.40, 0.0),
    "Leather":     ("#6E4135", 0.00, 0.40, 0.0),
    "Red":         ("#CC3644", 0.05, 0.28, 0.0),
    "RedDark":     ("#8B2230", 0.05, 0.34, 0.0),
    "CrimsonGlow": ("#FF4D47", 0.00, 0.20, 1.35),
    "FeltGreen":   ("#2B7E56", 0.00, 0.58, 0.0),
    "Green":       ("#4A9B60", 0.00, 0.32, 0.0),
    "BottleGreen": ("#2C724D", 0.05, 0.12, 0.0),
    "Blue":        ("#3D84C6", 0.05, 0.24, 0.0),
    "CyanDrop":    ("#4BB8EE", 0.05, 0.10, 0.05),
    "Diamond":     ("#8CE1FA", 0.15, 0.06, 0.20),
    "Navy":        ("#2A3D64", 0.00, 0.40, 0.0),
    "Teal":        ("#399AA0", 0.05, 0.32, 0.0),
    "Orange":      ("#E48434", 0.05, 0.28, 0.0),
    "Yellow":      ("#F4C84C", 0.10, 0.26, 0.05),
    "AmberGlow":   ("#FFD982", 0.00, 0.16, 1.25),
    "Pink":        ("#E27A96", 0.05, 0.22, 0.0),
    "Cream":       ("#F6EFE0", 0.00, 0.38, 0.0),
    "White":       ("#FBF8F1", 0.00, 0.30, 0.0),
    "Skin":        ("#F2C298", 0.00, 0.44, 0.0),
    "Glass":       ("#DDF0F8", 0.08, 0.08, 0.05),
    "GlassDark":   ("#516072", 0.12, 0.24, 0.0),
    "TeaAmber":    ("#B8481C", 0.00, 0.14, 0.08),
    "Cardboard":      ("#C9955C", 0.00, 0.55, 0.0),
    "CardboardLight": ("#DDB07A", 0.00, 0.55, 0.0),
    "CardboardDark":  ("#7A5230", 0.00, 0.60, 0.0),
    "Slate":       ("#637C96", 0.05, 0.32, 0.0),
}

MAT_CACHE = {}


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_rgba(h):
    h = h.lstrip("#")
    r, g, b = (int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    return (srgb_to_linear(r), srgb_to_linear(g), srgb_to_linear(b), 1.0)


def mat(name):
    """Palet adindan Principled BSDF materyali dondurur."""
    if name in MAT_CACHE and MAT_CACHE[name].name in bpy.data.materials:
        return MAT_CACHE[name]
    hx, metal, rough, emit = PALETTE[name]
    m = bpy.data.materials.new(name=f"M_{name}")
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    col = hex_rgba(hx)
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rough
    if "Coat Weight" in bsdf.inputs and rough < 0.25:
        bsdf.inputs["Coat Weight"].default_value = 0.35
        bsdf.inputs["Coat Roughness"].default_value = 0.12
    if emit > 0.0 and "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = col
        bsdf.inputs["Emission Strength"].default_value = emit
    MAT_CACHE[name] = m
    return m


# ---------- sahne ve isik ----------

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MAT_CACHE.clear()
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = RES
    sc.render.resolution_y = RES
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.image_settings.compression = 15

    # Canli ve parlak arayuz ikon renkleri icin Standard renk yonetimi
    sc.view_settings.view_transform = "Standard"
    try:
        sc.view_settings.look = "None"
    except Exception:
        pass
    sc.view_settings.exposure = 0.05
    try:
        sc.eevee.taa_render_samples = 24
    except Exception:
        pass

    # Yumusak sicak ortam isigi (golgeler siyahlasmasin)
    world = bpy.data.worlds.new("IconWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.42, 0.40, 0.38, 1.0)
        bg.inputs[1].default_value = 0.70
    sc.world = world

    # Ortografik kamera: izometrik-dostu 3/4 on aci
    cam_data = bpy.data.cameras.new("IconCam")
    cam_data.type = "ORTHO"
    cam_data.clip_start = 0.1
    cam_data.clip_end = 100.0
    cam_obj = bpy.data.objects.new("IconCam", cam_data)
    sc.collection.objects.link(cam_obj)
    sc.camera = cam_obj
    point_at(cam_obj, Vector((1.65, -4.6, 2.15)), Vector((0.0, 0.0, 0.0)))

    # 3 nokta sicak studyo isigi
    add_light("Key", "AREA", Vector((-2.6, -4.2, 4.4)), Vector((0, 0, 0)), energy=240, size=4.2, color=(1.0, 0.94, 0.84))
    add_light("Fill", "AREA", Vector((4.2, -3.0, 2.2)), Vector((0, 0, 0)), energy=115, size=5.0, color=(0.82, 0.90, 1.0))
    add_light("Rim", "AREA", Vector((2.2, 4.0, 3.8)), Vector((0, 0, 0)), energy=160, size=3.5, color=(1.0, 0.88, 0.66))
    return sc, cam_obj


def point_at(obj, loc, target):
    obj.location = loc
    direction = target - loc
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def add_light(name, kind, loc, target, energy, size, color):
    ldata = bpy.data.lights.new(name=name, type=kind)
    ldata.energy = energy
    ldata.color = color
    if kind == "AREA":
        ldata.size = size
    lobj = bpy.data.objects.new(name, ldata)
    bpy.context.scene.collection.objects.link(lobj)
    point_at(lobj, loc, target)
    return lobj


def clear_icon_objects(objs):
    for obj in objs:
        mesh = obj.data
        bpy.data.objects.remove(obj, do_unlink=True)
        if mesh and mesh.users == 0:
            bpy.data.meshes.remove(mesh)


# ---------- bmesh geometri yardimcilari ----------

def make_obj(name, bm, mat_name, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), smooth=True, bevel=0.0):
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    if smooth:
        for p in mesh.polygons:
            p.use_smooth = True
    mesh.materials.append(mat(mat_name))
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    obj.scale = scale
    bpy.context.scene.collection.objects.link(obj)
    return obj


def box(name, size, mat_name, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.04, smooth=False):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    return make_obj(name, bm, mat_name, loc=loc, rot=rot, smooth=smooth, bevel=bevel)


def cyl(name, r1, r2, h, mat_name, segs=24, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.02, smooth=True):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=h)
    return make_obj(name, bm, mat_name, loc=loc, rot=rot, smooth=smooth, bevel=bevel)


def sphere(name, r, mat_name, loc=(0, 0, 0), scale=(1, 1, 1), rot=(0, 0, 0), segs=24, rings=16):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=r)
    return make_obj(name, bm, mat_name, loc=loc, rot=rot, scale=scale, smooth=True)


def torus(name, major_r, minor_r, mat_name, segs=28, minor_segs=14, arc_deg=360.0, loc=(0, 0, 0), rot=(0, 0, 0)):
    """Tam veya yay seklinde 3D halka uretir (XY duzleminde)."""
    bm = bmesh.new()
    closed = arc_deg >= 359.5
    steps = segs if closed else segs + 1
    rings = []
    for i in range(steps):
        ang = math.radians(arc_deg * i / segs)
        ca, sa = math.cos(ang), math.sin(ang)
        ring = []
        for j in range(minor_segs):
            b = 2.0 * math.pi * j / minor_segs
            r = major_r + minor_r * math.cos(b)
            z = minor_r * math.sin(b)
            ring.append(bm.verts.new((r * ca, r * sa, z)))
        rings.append(ring)
    count = steps if closed else steps - 1
    for i in range(count):
        r0 = rings[i]
        r1 = rings[(i + 1) % steps]
        for j in range(minor_segs):
            jn = (j + 1) % minor_segs
            bm.faces.new((r0[j], r1[j], r1[jn], r0[jn]))
    if not closed:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    return make_obj(name, bm, mat_name, loc=loc, rot=rot, smooth=True)


def extrude_poly(name, pts_2d, depth, mat_name, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.03, smooth=False, plane="XZ"):
    """2B cokgeni derinlik verip 3B parca yapar (varsayilan on duzlem XZ)."""
    bm = bmesh.new()
    half = depth * 0.5
    if plane == "XZ":
        verts = [bm.verts.new((x, -half, y)) for x, y in pts_2d]
        shift = Vector((0, depth, 0))
    else:
        verts = [bm.verts.new((x, y, -half)) for x, y in pts_2d]
        shift = Vector((0, 0, depth))
    face = bm.faces.new(verts)
    res = bmesh.ops.extrude_face_region(bm, geom=[face])
    top_verts = [g for g in res["geom"] if isinstance(g, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=top_verts, vec=shift)
    return make_obj(name, bm, mat_name, loc=loc, rot=rot, smooth=smooth, bevel=bevel)


def lathe(name, profile_rz, mat_name, segs=28, loc=(0, 0, 0), rot=(0, 0, 0), cap_bottom=True, cap_top=True):
    """(yaricap, z) profilinden donel govde uretir."""
    bm = bmesh.new()
    rings = []
    for r, z in profile_rz:
        if r <= 1e-4:
            rings.append([bm.verts.new((0.0, 0.0, z))])
        else:
            ring = []
            for i in range(segs):
                a = 2.0 * math.pi * i / segs
                ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
            rings.append(ring)
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        if len(a) == 1 and len(b) > 1:
            for i in range(segs):
                bm.faces.new((a[0], b[(i + 1) % segs], b[i]))
        elif len(a) > 1 and len(b) == 1:
            for i in range(segs):
                bm.faces.new((a[i], a[(i + 1) % segs], b[0]))
        elif len(a) > 1 and len(b) > 1:
            for i in range(segs):
                inext = (i + 1) % segs
                bm.faces.new((a[i], a[inext], b[inext], b[i]))
    if cap_bottom and len(rings[0]) > 1:
        bm.faces.new(list(reversed(rings[0])))
    if cap_top and len(rings[-1]) > 1:
        bm.faces.new(rings[-1])
    return make_obj(name, bm, mat_name, loc=loc, rot=rot, smooth=True)


def pawn(prefix, jacket_mat, loc=(0, 0, 0), scale=1.0, rot_z=0.0):
    """House Edge tarzi stilize insan bustu/figuru."""
    s = scale
    x, y, z = loc
    out = []
    # govde
    prof = [(0.36 * s, 0.0), (0.38 * s, 0.14 * s), (0.33 * s, 0.44 * s), (0.20 * s, 0.56 * s), (0.14 * s, 0.60 * s)]
    out.append(lathe(f"{prefix}_body", prof, jacket_mat, loc=(x, y, z), rot=(0, 0, rot_z)))
    # gomlek yakasi
    out.append(cyl(f"{prefix}_collar", 0.18 * s, 0.14 * s, 0.10 * s, "White", loc=(x, y, z + 0.56 * s)))
    # kafa
    out.append(sphere(f"{prefix}_head", 0.24 * s, "Skin", loc=(x, y, z + 0.80 * s)))
    # sac kubbesi
    out.append(sphere(f"{prefix}_hair", 0.25 * s, "WoodDark", loc=(x, y + 0.03 * s, z + 0.86 * s), scale=(1.0, 0.96, 0.78)))
    return out


# ---------- 3D ikon modelleri ----------

def build_Coin():
    objs = []
    # Ust uste 3 altin sikke/fis yigini + en ustte egimli parlayan sikke
    specs = [(-0.08, 0.05, 0.00, 0), (0.04, -0.02, 0.20, 0), (-0.02, 0.02, 0.40, 0)]
    for i, (x, y, z, _) in enumerate(specs):
        objs.append(cyl(f"coin_{i}", 0.56, 0.56, 0.16, "Gold", segs=32, loc=(x, y, z), bevel=0.03))
        objs.append(torus(f"coin_rim_{i}", 0.44, 0.038, "GoldDark", loc=(x, y, z + 0.075)))
    # Onde dik duran parlayan sikke
    objs.append(cyl("coin_front", 0.54, 0.54, 0.14, "GoldBright", segs=32, loc=(0.30, -0.34, 0.46), rot=(82, 0, -18), bevel=0.03))
    objs.append(torus("coin_front_rim", 0.40, 0.035, "GoldDark", loc=(0.30, -0.41, 0.46), rot=(82, 0, -18)))
    objs.append(box("coin_bar", (0.10, 0.16, 0.44), "GoldDark", loc=(0.30, -0.41, 0.46), rot=(-8, 0, -18), bevel=0.02))
    return objs


def build_Star():
    pts = []
    for i in range(10):
        ang = math.radians(90 + i * 36)
        r = 0.95 if i % 2 == 0 else 0.42
        pts.append((r * math.cos(ang), r * math.sin(ang)))
    objs = [
        extrude_poly("star_main", pts, 0.30, "Gold", bevel=0.06, smooth=False),
        sphere("star_center", 0.30, "GoldBright", loc=(0, -0.10, 0), scale=(1.0, 0.55, 1.0)),
    ]
    return objs


def build_Heat():
    # Katmanli 3D alev: dis kirmizi-turuncu, on-orta parlak turuncu, ic altin alev dili
    outer = [(0.0, 0.0), (0.38, 0.08), (0.58, 0.34), (0.56, 0.70), (0.38, 1.08), (0.16, 1.46), (0.0, 1.76)]
    mid = [(0.0, 0.06), (0.28, 0.14), (0.42, 0.38), (0.36, 0.72), (0.18, 1.08), (0.0, 1.32)]
    inner = [(0.0, 0.12), (0.20, 0.20), (0.26, 0.44), (0.16, 0.74), (0.0, 0.92)]
    return [
        lathe("flame_outer", outer, "Red", loc=(0, 0.12, 0), rot=(0, -5, 0)),
        lathe("flame_tongue_l", [(0.0, 0.0), (0.24, 0.14), (0.22, 0.46), (0.0, 0.88)], "Orange", loc=(-0.34, -0.02, 0.22), rot=(0, -24, 0)),
        lathe("flame_tongue_r", [(0.0, 0.0), (0.22, 0.12), (0.20, 0.44), (0.0, 0.84)], "Red", loc=(0.34, 0.02, 0.20), rot=(0, 22, 0)),
        lathe("flame_mid", mid, "Orange", loc=(0, -0.22, 0.04)),
        lathe("flame_inner", inner, "Yellow", loc=(0, -0.44, 0.06)),
    ]


def build_Heart():
    # Parametrik 2B kalp konturu -> kalin egimli 3D kalp
    pts = []
    n = 36
    for i in range(n):
        t = 2.0 * math.pi * i / n
        x = 16.0 * (math.sin(t) ** 3)
        y = 13.0 * math.cos(t) - 5.0 * math.cos(2 * t) - 2.0 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((x * 0.055, y * 0.055))
    return [
        extrude_poly("heart_body", pts, 0.46, "Red", bevel=0.12, smooth=True),
    ]


def build_Shield():
    pts = [(0.0, -0.92), (0.58, -0.45), (0.76, 0.22), (0.74, 0.76), (0.0, 0.94), (-0.74, 0.76), (-0.76, 0.22), (-0.58, -0.45)]
    inner = [(x * 0.80, y * 0.80) for x, y in pts]
    return [
        extrude_poly("shield_rim", pts, 0.26, "Gold", bevel=0.05),
        extrude_poly("shield_face", inner, 0.32, "Navy", bevel=0.03),
        box("shield_cross_v", (0.14, 0.36, 1.05), "GoldBright", loc=(0, 0, 0.02), bevel=0.02),
        box("shield_cross_h", (0.82, 0.36, 0.14), "GoldBright", loc=(0, 0, 0.22), bevel=0.02),
    ]


def build_Moon():
    # Temiz dortgen seritli 3D hilal ay (icbukey cokgen tasmasi olmadan)
    bm = bmesh.new()
    segs = 28
    half = 0.15
    front_o, front_i, back_o, back_i = [], [], [], []
    for k in range(segs + 1):
        t = k / segs
        a = math.radians(-125 + 250 * t)
        # Dis yay (tam yaricap 0.88)
        ox, oz = 0.88 * math.cos(a), 0.88 * math.sin(a)
        # Ic yay (uclar sivri birlesir)
        w = math.sin(math.pi * t)
        ir = 0.88 - 0.46 * w
        ix, iz = ir * math.cos(a) - 0.16 * w, ir * math.sin(a)
        front_o.append(bm.verts.new((ox, -half, oz)))
        back_o.append(bm.verts.new((ox, half, oz)))
        front_i.append(bm.verts.new((ix, -half, iz)))
        back_i.append(bm.verts.new((ix, half, iz)))
    for k in range(segs):
        bm.faces.new((front_o[k], front_o[k + 1], front_i[k + 1], front_i[k]))
        bm.faces.new((back_i[k], back_i[k + 1], back_o[k + 1], back_o[k]))
        bm.faces.new((front_o[k], back_o[k], back_o[k + 1], front_o[k + 1]))
        bm.faces.new((front_i[k + 1], back_i[k + 1], back_i[k], front_i[k]))
    moon = make_obj("moon_body", bm, "Gold", rot=(0, 14, 0), bevel=0.04, smooth=True)
    # Kucuk parlak 5 koseli yildiz eslikcisi
    spts = []
    for i in range(10):
        ang = math.radians(90 + i * 36)
        r = 0.24 if i % 2 == 0 else 0.10
        spts.append((r * math.cos(ang), r * math.sin(ang)))
    star = extrude_poly("moon_star", spts, 0.12, "GoldBright", loc=(0.48, -0.05, 0.34), bevel=0.02)
    return [moon, star]


def build_Guest():
    return pawn("guest", "Navy", loc=(0, 0, 0), scale=1.15)


def build_Sad():
    objs = [
        cyl("sad_disc", 0.86, 0.86, 0.28, "Slate", segs=32, rot=(90, 0, 0), bevel=0.07),
        sphere("sad_eye_l", 0.11, "Iron", loc=(-0.27, -0.16, 0.18)),
        sphere("sad_eye_r", 0.11, "Iron", loc=(0.27, -0.16, 0.18)),
        # Yatay ve simetrik asagi kivrik uzgun agiz (yukari kavisli yay)
        torus("sad_mouth", 0.30, 0.055, "Iron", segs=20, arc_deg=120, loc=(0, -0.16, -0.44), rot=(90, 0, 0)),
        # Kucuk parlak gozyasi
        lathe("sad_tear", [(0, 0), (0.09, 0.06), (0.06, 0.18), (0, 0.28)], "CyanDrop", loc=(0.44, -0.19, -0.14)),
    ]
    # Yayin tepe noktasi +Z yonunde kalsin diye 30..150 derece araligina cevir
    objs[3].rotation_euler = (math.radians(90), math.radians(-30), 0)
    return objs


def build_Hammer():
    objs = [
        cyl("ham_handle", 0.11, 0.13, 1.55, "WoodMid", loc=(-0.20, 0, -0.15), rot=(0, 42, 0), bevel=0.02),
        box("ham_head", (0.92, 0.36, 0.38), "Steel", loc=(0.30, 0, 0.42), rot=(0, 42, 0), bevel=0.05),
        box("ham_cap", (0.14, 0.40, 0.42), "SteelDark", loc=(0.64, 0, 0.12), rot=(0, 42, 0), bevel=0.03),
        box("ham_band", (0.28, 0.40, 0.16), "Gold", loc=(0.20, 0, 0.30), rot=(0, 42, 0), bevel=0.02),
    ]
    return objs


def build_Room():
    # Acik izometrik oda kosesi: ahsap zemin + iki duvar + yesil hali
    objs = [
        box("room_floor", (1.40, 1.40, 0.16), "WoodLight", loc=(0, 0, 0), bevel=0.03),
        box("room_rug", (0.96, 0.96, 0.05), "FeltGreen", loc=(0.06, -0.06, 0.09), bevel=0.02),
        box("room_wall_back", (1.40, 0.16, 1.05), "Cream", loc=(0, 0.62, 0.54), bevel=0.03),
        box("room_wall_left", (0.16, 1.40, 1.05), "RedDark", loc=(-0.62, 0, 0.54), bevel=0.03),
        box("room_trim_b", (1.44, 0.20, 0.10), "Gold", loc=(0, 0.62, 1.08), bevel=0.02),
        box("room_trim_l", (0.20, 1.44, 0.10), "Gold", loc=(-0.62, 0, 1.08), bevel=0.02),
    ]
    return objs


def build_People():
    objs = []
    objs.extend(pawn("p1", "Teal", loc=(-0.34, -0.10, 0.0), scale=0.95))
    objs.extend(pawn("p2", "Navy", loc=(0.38, 0.16, 0.04), scale=0.86))
    return objs


def build_Door():
    objs = [
        # Altin kapi cercevesi
        box("door_frame_l", (0.14, 0.24, 1.65), "Gold", loc=(-0.56, 0, 0.82), bevel=0.03),
        box("door_frame_r", (0.14, 0.24, 1.65), "Gold", loc=(0.56, 0, 0.82), bevel=0.03),
        box("door_frame_t", (1.28, 0.26, 0.16), "Gold", loc=(0, 0, 1.64), bevel=0.03),
        # Iceriden gelen sicak davetkar isik
        box("door_glow", (0.98, 0.08, 1.50), "AmberGlow", loc=(0, 0.14, 0.80), bevel=0.01),
        # Hafif aralik ahsap kapi kanadi
        box("door_leaf", (0.94, 0.12, 1.48), "WoodMid", loc=(-0.08, -0.14, 0.80), rot=(0, 0, -24), bevel=0.03),
        box("door_panel_u", (0.62, 0.15, 0.48), "WoodDark", loc=(-0.08, -0.14, 1.12), rot=(0, 0, -24), bevel=0.02),
        box("door_panel_d", (0.62, 0.15, 0.48), "WoodDark", loc=(-0.08, -0.14, 0.48), rot=(0, 0, -24), bevel=0.02),
        sphere("door_knob", 0.09, "GoldBright", loc=(0.24, -0.34, 0.78)),
    ]
    return objs


def build_Book():
    objs = [
        box("book_cover_b", (1.22, 1.50, 0.12), "Leather", loc=(0, 0, 0), rot=(14, -8, -10), bevel=0.03),
        box("book_pages", (1.10, 1.38, 0.28), "Cream", loc=(0.04, 0, 0.18), rot=(14, -8, -10), bevel=0.02),
        box("book_cover_t", (1.22, 1.50, 0.11), "Leather", loc=(0, 0, 0.34), rot=(14, -8, -10), bevel=0.03),
        box("book_spine", (0.18, 1.52, 0.46), "WoodDark", loc=(-0.56, -0.04, 0.17), rot=(14, -8, -10), bevel=0.04),
        box("book_clasp", (0.14, 0.32, 0.38), "Gold", loc=(0.60, -0.02, 0.19), rot=(14, -8, -10), bevel=0.02),
        box("book_ribbon", (0.16, 0.42, 0.05), "Red", loc=(0.14, -0.82, 0.05), rot=(14, -8, -10), bevel=0.01),
    ]
    return objs


def build_Bulb():
    prof = [(0.0, 0.0), (0.22, 0.04), (0.28, 0.28), (0.48, 0.56), (0.58, 0.88), (0.54, 1.18), (0.34, 1.40), (0.0, 1.48)]
    objs = [
        lathe("bulb_glass", prof, "Yellow", loc=(0, 0, 0.22)),
        cyl("bulb_base", 0.25, 0.28, 0.34, "GoldDark", loc=(0, 0, 0.05), bevel=0.03),
        cyl("bulb_tip", 0.14, 0.20, 0.12, "SteelDark", loc=(0, 0, -0.14), bevel=0.02),
    ]
    # Parilti isinlari (acik zeminde de okunsun diye altin-turuncu)
    for ang in (-45, 0, 45, 135, 180, 225):
        rad = math.radians(ang)
        r = 0.88
        objs.append(box(f"ray_{ang}", (0.26, 0.09, 0.09), "Orange",
                        loc=(r * math.cos(rad), 0, 1.05 + r * math.sin(rad)), rot=(0, -ang, 0), bevel=0.02))
    return objs


def build_BulbOff():
    prof = [(0.0, 0.0), (0.22, 0.04), (0.28, 0.28), (0.48, 0.56), (0.58, 0.88), (0.54, 1.18), (0.34, 1.40), (0.0, 1.48)]
    return [
        lathe("bulboff_glass", prof, "GlassDark", loc=(0, 0, 0.22)),
        cyl("bulboff_base", 0.24, 0.27, 0.34, "SteelDark", loc=(0, 0, 0.05), bevel=0.03),
        cyl("bulboff_tip", 0.14, 0.20, 0.12, "Iron", loc=(0, 0, -0.14), bevel=0.02),
        # Kirmizi capraz cizgi
        box("bulboff_slash", (1.85, 0.16, 0.16), "Red", loc=(0, -0.45, 0.85), rot=(0, 42, 0), bevel=0.04),
    ]


def build_Lock():
    return [
        box("lock_body", (1.06, 0.44, 0.86), "Gold", loc=(0, 0, 0), bevel=0.08),
        torus("lock_shackle", 0.34, 0.10, "Steel", segs=24, arc_deg=180, loc=(0, 0, 0.46), rot=(90, 0, 0)),
        cyl("lock_leg_l", 0.10, 0.10, 0.26, "Steel", loc=(-0.34, 0, 0.40)),
        cyl("lock_leg_r", 0.10, 0.10, 0.26, "Steel", loc=(0.34, 0, 0.40)),
        sphere("lock_hole_t", 0.11, "Iron", loc=(0, -0.22, 0.08)),
        box("lock_hole_b", (0.10, 0.10, 0.24), "Iron", loc=(0, -0.22, -0.08), bevel=0.01),
    ]


def build_Note():
    objs = [
        box("note_paper", (1.16, 0.12, 1.46), "Cream", loc=(0, 0, 0), rot=(0, -8, -8), bevel=0.03),
        box("note_l1", (0.72, 0.15, 0.08), "Navy", loc=(-0.04, -0.02, 0.40), rot=(0, -8, -8), bevel=0.01),
        box("note_l2", (0.72, 0.15, 0.08), "Navy", loc=(-0.02, -0.02, 0.16), rot=(0, -8, -8), bevel=0.01),
        box("note_l3", (0.50, 0.15, 0.08), "Navy", loc=(-0.10, -0.02, -0.08), rot=(0, -8, -8), bevel=0.01),
        # Kirmizi balmumu muhur
        cyl("note_seal", 0.22, 0.22, 0.10, "Red", loc=(0.24, -0.09, -0.38), rot=(90, 0, -8), bevel=0.03),
    ]
    return objs


def build_Wrench():
    # 45 derece acili parlak celik Ingiliz anahtari (sap ve acik agiz kesintisiz birlesir)
    objs = [
        box("wr_handle", (1.36, 0.18, 0.24), "Steel", loc=(-0.12, 0, -0.12), rot=(0, -45, 0), bevel=0.04),
        # Acik agizli bas: aciklik sag-ust (+45 derece) yonune bakar
        torus("wr_head", 0.34, 0.15, "Steel", segs=24, arc_deg=260, loc=(0.44, 0, 0.44), rot=(90, 0, 0)),
        # Alt halka
        torus("wr_tail", 0.21, 0.095, "SteelDark", segs=20, arc_deg=360, loc=(-0.64, 0, -0.64), rot=(90, 0, 0)),
    ]
    # Agzi sag-ust (+45 deg) yonune dondur (yay 95..355 derece arasi)
    objs[1].rotation_euler = (math.radians(90), math.radians(-95), 0)
    return objs


def build_Drop():
    prof = [(0.0, 0.0), (0.28, 0.05), (0.52, 0.22), (0.62, 0.48), (0.54, 0.78), (0.34, 1.12), (0.14, 1.42), (0.0, 1.66)]
    return [
        lathe("drop_body", prof, "CyanDrop", loc=(0, 0, 0)),
        sphere("drop_hi", 0.14, "White", loc=(-0.22, -0.34, 0.56), scale=(0.75, 0.45, 1.25)),
    ]


def build_Litter():
    # Devrilmis kirmizi kagit bardak + burusuk krem kagit toplari
    return [
        cyl("lit_cup", 0.22, 0.34, 0.70, "Red", loc=(-0.18, 0.0, 0.30), rot=(16, 78, 18), bevel=0.02),
        cyl("lit_rim", 0.36, 0.36, 0.08, "White", loc=(0.14, -0.06, 0.38), rot=(16, 78, 18), bevel=0.02),
        sphere("lit_paper1", 0.28, "Cream", loc=(-0.44, -0.32, 0.24), scale=(1.1, 0.9, 0.85), segs=9, rings=6),
        sphere("lit_paper2", 0.24, "White", loc=(0.44, -0.26, 0.20), scale=(0.9, 1.1, 0.8), segs=8, rings=6),
        sphere("lit_paper3", 0.19, "Cream", loc=(0.12, 0.32, 0.16), scale=(1.1, 0.85, 0.9), segs=8, rings=5),
    ]


def build_Bottle():
    prof = [(0.0, 0.0), (0.36, 0.02), (0.38, 0.86), (0.32, 1.04), (0.16, 1.24), (0.15, 1.64), (0.18, 1.72), (0.0, 1.74)]
    rot = (0, 22, 0)
    return [
        lathe("bot_glass", prof, "BottleGreen", loc=(0, 0, 0), rot=rot),
        cyl("bot_foil", 0.17, 0.19, 0.36, "Gold", loc=(0.56, 0, 1.44), rot=rot, bevel=0.02),
        cyl("bot_label", 0.395, 0.395, 0.42, "Cream", loc=(0.20, 0, 0.50), rot=rot, bevel=0.01),
        cyl("bot_stripe", 0.402, 0.402, 0.12, "Red", loc=(0.20, 0, 0.50), rot=rot, bevel=0.0),
    ]


def build_Punch():
    # Kirmizi boks eldiveni + bilek bandi + altin-turuncu darbe isinlari
    objs = [
        sphere("punch_main", 0.54, "Red", loc=(0.06, 0, 0.24), scale=(1.15, 0.90, 0.90), rot=(0, -14, 0)),
        sphere("punch_thumb", 0.28, "RedDark", loc=(-0.44, -0.22, 0.06), scale=(1.1, 0.85, 0.85)),
        cyl("punch_cuff", 0.35, 0.40, 0.42, "Cream", loc=(-0.04, 0.04, -0.34), rot=(0, -10, 0), bevel=0.04),
        cyl("punch_trim", 0.40, 0.40, 0.11, "Gold", loc=(-0.01, 0.04, -0.16), rot=(0, -10, 0), bevel=0.02),
    ]
    for ang, dist in ((25, 0.84), (58, 0.86), (-6, 0.86)):
        r = math.radians(ang)
        objs.append(box(f"sp_{ang}", (0.28, 0.09, 0.09), "Orange",
                        loc=(dist * math.cos(r), -0.14, 0.26 + dist * math.sin(r)), rot=(0, -ang, 0), bevel=0.02))
    return objs


def build_Queue():
    objs = []
    # Uc kucuk musteri figuru sira halinde
    objs.extend(pawn("q1", "Blue", loc=(-0.58, 0.22, 0.0), scale=0.72))
    objs.extend(pawn("q2", "Teal", loc=(0.0, 0.22, 0.0), scale=0.72))
    objs.extend(pawn("q3", "Orange", loc=(0.58, 0.22, 0.0), scale=0.72))
    # Onde altin direkler ve iki direk arasinda sarkan kirmizi kadife ip
    objs.append(cyl("stanch_l", 0.065, 0.065, 0.68, "Gold", loc=(-0.74, -0.38, 0.34)))
    objs.append(sphere("stanch_lt", 0.11, "GoldBright", loc=(-0.74, -0.38, 0.70)))
    objs.append(cyl("stanch_r", 0.065, 0.065, 0.68, "Gold", loc=(0.74, -0.38, 0.34)))
    objs.append(sphere("stanch_rt", 0.11, "GoldBright", loc=(0.74, -0.38, 0.70)))
    # Sarkan kadife ip (parabolik boru)
    bm = bmesh.new()
    segs = 16
    r_rope = 0.068
    rings = []
    for i in range(segs + 1):
        t = -1.0 + 2.0 * i / segs
        x = 0.74 * t
        z = 0.62 - 0.22 * (1.0 - t * t)
        # Teget vek
        tx, tz = 0.74, 0.44 * t
        nlen = math.hypot(tx, tz)
        nx, nz = -tz / nlen, tx / nlen
        ring = []
        for j in range(10):
            b = 2.0 * math.pi * j / 10
            cb, sb = math.cos(b), math.sin(b)
            ring.append(bm.verts.new((x + nx * r_rope * cb, -0.38 + r_rope * sb, z + nz * r_rope * cb)))
        rings.append(ring)
    for i in range(segs):
        for j in range(10):
            jn = (j + 1) % 10
            bm.faces.new((rings[i][j], rings[i + 1][j], rings[i + 1][jn], rings[i][jn]))
    objs.append(make_obj("rope", bm, "Red", smooth=True))
    return objs


def build_Eye():
    # Badem seklinde goz cercevesi + beyaz sklera + altin-mavi iris + koyu goz bebegi
    pts = []
    for i in range(17):
        t = -1.0 + 2.0 * i / 16.0
        pts.append((t * 0.96, 0.54 * (1.0 - t * t)))
    for i in range(17):
        t = 1.0 - 2.0 * i / 16.0
        pts.append((t * 0.96, -0.54 * (1.0 - t * t)))
    return [
        extrude_poly("eye_lid", pts, 0.24, "Gold", bevel=0.05),
        extrude_poly("eye_white", [(x * 0.84, y * 0.78) for x, y in pts], 0.28, "White", bevel=0.03),
        cyl("eye_iris", 0.36, 0.36, 0.33, "Blue", segs=28, rot=(90, 0, 0), bevel=0.03),
        cyl("eye_pupil", 0.18, 0.18, 0.37, "Iron", segs=24, rot=(90, 0, 0), bevel=0.02),
        sphere("eye_glint", 0.09, "White", loc=(-0.12, -0.22, 0.12)),
    ]


def build_Alarm():
    objs = [
        cyl("al_base", 0.68, 0.60, 0.26, "Iron", loc=(0, 0, 0.13), bevel=0.04),
        cyl("al_ring", 0.58, 0.58, 0.10, "Steel", loc=(0, 0, 0.28), bevel=0.02),
        # Kirmizi parlayan siren kubbesi
        lathe("al_dome", [(0.48, 0.0), (0.48, 0.44), (0.42, 0.66), (0.24, 0.82), (0.0, 0.88)], "CrimsonGlow", loc=(0, 0, 0.30)),
    ]
    for ang in (35, 90, 145):
        r = math.radians(ang)
        objs.append(box(f"al_ray_{ang}", (0.30, 0.10, 0.10), "AmberGlow",
                        loc=(0.82 * math.cos(r), 0, 0.66 + 0.76 * math.sin(r)), rot=(0, -ang, 0), bevel=0.02))
    return objs


def build_Badge():
    pts = [(0.0, -0.92), (0.58, -0.46), (0.76, 0.20), (0.72, 0.76), (0.0, 0.94), (-0.72, 0.76), (-0.76, 0.20), (-0.58, -0.46)]
    inner = [(x * 0.82, y * 0.82) for x, y in pts]
    star = []
    for i in range(10):
        ang = math.radians(90 + i * 36)
        r = 0.46 if i % 2 == 0 else 0.20
        star.append((r * math.cos(ang), r * math.sin(ang) + 0.04))
    return [
        extrude_poly("bdg_rim", pts, 0.24, "Gold", bevel=0.05),
        extrude_poly("bdg_navy", inner, 0.28, "Navy", bevel=0.03),
        extrude_poly("bdg_star", star, 0.36, "GoldBright", bevel=0.03),
    ]


def build_Bang():
    # Belirgin parlak kirmizi-turuncu 3D unlem isareti
    return [
        cyl("bang_bar", 0.16, 0.27, 1.08, "CrimsonGlow", segs=24, loc=(0, 0, 0.34), bevel=0.06),
        sphere("bang_dot", 0.23, "CrimsonGlow", loc=(0, 0, -0.54)),
        torus("bang_ring", 0.30, 0.04, "GoldBright", loc=(0, 0, -0.54), rot=(90, 0, 0)),
    ]


def build_Fist():
    # Sikilmis koyu kirmizi 3D yumruk (parmak bogumlari belirgin, Bang'den tamamen farkli)
    objs = [
        box("fist_palm", (0.92, 0.56, 0.64), "RedDark", loc=(0, 0.04, 0.08), bevel=0.14, smooth=True),
        cyl("fist_wrist", 0.32, 0.36, 0.44, "Red", loc=(0, 0.06, -0.42), bevel=0.04),
    ]
    for i, x in enumerate((-0.34, -0.11, 0.12, 0.35)):
        h = 0.44 if i in (1, 2) else 0.38
        objs.append(sphere(f"knuckle_{i}", 0.17, "Red", loc=(x, -0.14, h), scale=(0.82, 1.05, 1.15)))
    objs.append(box("fist_thumb", (0.58, 0.26, 0.24), "Red", loc=(-0.18, -0.26, 0.04), rot=(0, -14, 0), bevel=0.09, smooth=True))
    return objs


def build_Glass():
    # Martini/kokteyl kadehi: canli pembe-kirmizi kokteyl yuzeyi + cam rim + yesil zeytin + altin kurdan
    objs = [
        cyl("gl_foot", 0.44, 0.44, 0.09, "Steel", loc=(0, 0, 0.045), bevel=0.02),
        cyl("gl_stem", 0.065, 0.065, 0.68, "Steel", loc=(0, 0, 0.40)),
        # Alt cam taban + ustte canli kokteyl konisi + cam agiz halkasi
        cyl("gl_bowl_low", 0.07, 0.32, 0.24, "Glass", loc=(0, 0, 0.84), bevel=0.01),
        cyl("gl_drink", 0.30, 0.66, 0.46, "Pink", loc=(0, 0, 1.16), bevel=0.02),
        torus("gl_rim", 0.66, 0.038, "Glass", segs=32, loc=(0, 0, 1.39)),
        sphere("gl_olive", 0.18, "Green", loc=(0.14, -0.10, 1.44)),
        cyl("gl_pick", 0.03, 0.03, 0.62, "Gold", loc=(0.28, -0.12, 1.56), rot=(0, 32, 0)),
    ]
    return objs


def build_Tea():
    # Ince belli Turk cay bardagi: kehribar cay govdesi + cam taban/agiz + beyaz porselen tabak + kasik
    tea_prof = [(0.0, 0.12), (0.31, 0.14), (0.37, 0.34), (0.27, 0.66), (0.35, 0.94), (0.0, 0.94)]
    rim_prof = [(0.35, 0.92), (0.38, 1.10), (0.34, 1.12), (0.31, 0.94)]
    saucer_prof = [(0.0, 0.0), (0.38, 0.0), (0.68, 0.11), (0.70, 0.16), (0.44, 0.07), (0.0, 0.07)]
    return [
        lathe("tea_saucer", saucer_prof, "White", loc=(0, 0, 0)),
        torus("tea_saucer_rim", 0.66, 0.03, "Gold", loc=(0, 0, 0.14)),
        cyl("tea_base", 0.29, 0.31, 0.12, "Glass", loc=(0, 0, 0.11), bevel=0.02),
        lathe("tea_liquid", tea_prof, "TeaAmber", loc=(0, 0, 0.06)),
        lathe("tea_rim", rim_prof, "Glass", loc=(0, 0, 0.06), cap_bottom=False, cap_top=False),
        torus("tea_lip", 0.36, 0.03, "Glass", segs=28, loc=(0, 0, 1.16)),
        box("tea_spoon", (0.52, 0.07, 0.045), "Steel", loc=(0.40, -0.24, 0.16), rot=(0, 12, -25), bevel=0.01),
    ]


def build_Seven():
    pts = [
        (-0.62, 0.82), (0.66, 0.82), (0.66, 0.44),
        (0.06, -0.86), (-0.36, -0.86), (0.20, 0.44), (-0.62, 0.44)
    ]
    return [
        extrude_poly("seven_gold", [(x * 1.08, y * 1.06) for x, y in pts], 0.24, "Gold", loc=(0, 0.05, 0), bevel=0.04),
        extrude_poly("seven_red", pts, 0.30, "Red", loc=(0, -0.02, 0), bevel=0.05),
    ]


def build_Ring():
    objs = [
        torus("ring_band", 0.52, 0.11, "Gold", segs=32, loc=(0, 0, -0.14), rot=(78, 0, 0)),
        # Yuzuk yuvasi + cok yuzeyli mavi elmas
        cyl("ring_prong", 0.16, 0.28, 0.22, "GoldBright", segs=6, loc=(0, 0, 0.46)),
        cyl("gem_bot", 0.02, 0.36, 0.30, "Diamond", segs=8, loc=(0, 0, 0.56), smooth=False),
        cyl("gem_top", 0.36, 0.22, 0.16, "Diamond", segs=8, loc=(0, 0, 0.79), smooth=False),
    ]
    return objs


def build_Magnet():
    # Kirmizi nal miknatis + celik uclar
    return [
        torus("mag_arc", 0.48, 0.18, "Red", segs=28, arc_deg=180, loc=(0, 0, -0.05), rot=(90, 180, 0)),
        cyl("mag_l", 0.18, 0.18, 0.56, "Red", loc=(-0.48, 0, 0.23)),
        cyl("mag_r", 0.18, 0.18, 0.56, "Red", loc=(0.48, 0, 0.23)),
        cyl("mag_tip_l", 0.185, 0.185, 0.28, "Steel", loc=(-0.48, 0, 0.62), bevel=0.03),
        cyl("mag_tip_r", 0.185, 0.185, 0.28, "Steel", loc=(0.48, 0, 0.62), bevel=0.03),
    ]


# Tam 48 adet 3D ikon (Icon.cs Set3D ile birebir eslesir)
# ---------- yeni arayuzun simgeleri (#818): sol ray ve insa gruplari ----------

def tilt(objs, deg):
    """Yatik parcalari one egip kucuk boyda okunur yapar."""
    for o in objs:
        o.matrix_basis = Matrix.Rotation(math.radians(deg), 4, "X") @ o.matrix_basis
    return objs


def build_Map():
    # Uc katli harita, ustunde kirmizi igne
    objs = []
    for i, (x, tilt, tone) in enumerate([(-0.56, 16, "Cream"), (0.0, -16, "White"), (0.56, 16, "Cream")]):
        objs.append(box(f"map_{i}", (0.60, 0.05, 1.16), tone, loc=(x, 0, 0), rot=(0, 0, tilt), bevel=0.015))
    objs.append(box("map_sea", (0.50, 0.03, 0.44), "Blue", loc=(-0.57, -0.045, -0.32), rot=(0, 0, 16), bevel=0.01))
    objs.append(box("map_park", (0.40, 0.03, 0.36), "Green", loc=(0.58, -0.045, 0.24), rot=(0, 0, 16), bevel=0.01))
    objs.append(box("map_road", (0.10, 0.03, 1.10), "Orange", loc=(0.02, -0.045, 0.0), rot=(0, 24, -16), bevel=0.01))
    objs.append(sphere("map_pin", 0.27, "Red", loc=(0.10, -0.36, 0.52)))
    objs.append(cyl("map_pin_tip", 0.02, 0.22, 0.52, "Red", loc=(0.10, -0.36, 0.20)))
    objs.append(sphere("map_pin_eye", 0.11, "White", loc=(0.13, -0.60, 0.58)))
    return objs


def build_Bank():
    # Sutunlu banka, onunde tek sikke
    objs = [
        box("bank_step", (1.70, 0.90, 0.16), "Cream", loc=(0, 0, -0.62), bevel=0.02),
        box("bank_wall", (1.30, 0.50, 0.80), "Slate", loc=(0, 0.12, -0.16), bevel=0.02),
        box("bank_beam", (1.62, 0.82, 0.16), "Cream", loc=(0, 0, 0.32), bevel=0.02),
        extrude_poly("bank_roof", [(-0.88, 0.0), (0.88, 0.0), (0.0, 0.52)], 0.80, "Cream", loc=(0, 0, 0.42), bevel=0.02),
        cyl("bank_seal", 0.15, 0.15, 0.08, "Gold", loc=(0, -0.43, 0.60), rot=(90, 0, 0), bevel=0.02),
    ]
    for i, x in enumerate((-0.60, -0.20, 0.20, 0.60)):
        objs.append(cyl(f"bank_col_{i}", 0.10, 0.09, 0.80, "White", segs=18, loc=(x, -0.28, -0.15)))
    objs.append(cyl("bank_coin", 0.34, 0.34, 0.10, "Gold", segs=32, loc=(0.62, -0.72, -0.44), rot=(80, 0, 18), bevel=0.02))
    objs.append(torus("bank_coin_rim", 0.25, 0.028, "GoldDark", loc=(0.605, -0.775, -0.43), rot=(80, 0, 18)))
    return objs


def build_Cup():
    # Birincilik kupasi
    prof = [(0.05, 0.0), (0.22, 0.05), (0.44, 0.24), (0.55, 0.56), (0.58, 0.86), (0.52, 0.86), (0.46, 0.56)]
    return [
        lathe("cup_bowl", prof, "Gold", loc=(0, 0, 0)),
        sphere("cup_dark", 0.50, "GoldDark", loc=(0, 0, 0.80), scale=(1.0, 1.0, 0.10)),
        torus("cup_ear_l", 0.24, 0.055, "Gold", loc=(-0.62, 0, 0.52), rot=(90, 0, 0)),
        torus("cup_ear_r", 0.24, 0.055, "Gold", loc=(0.62, 0, 0.52), rot=(90, 0, 0)),
        cyl("cup_stem", 0.13, 0.08, 0.30, "GoldDark", loc=(0, 0, -0.10)),
        cyl("cup_foot", 0.34, 0.26, 0.12, "Gold", loc=(0, 0, -0.28)),
        box("cup_base", (0.86, 0.70, 0.30), "WoodDark", loc=(0, 0, -0.48), bevel=0.04),
        box("cup_plate", (0.42, 0.04, 0.14), "GoldBright", loc=(0, -0.36, -0.48), bevel=0.01),
        sphere("cup_mark", 0.15, "GoldBright", loc=(0, -0.50, 0.46), scale=(1.0, 0.45, 1.0)),
    ]


def build_Cap():
    # Sapkali personel
    objs = pawn("cap", "RedDark", loc=(0, 0, -0.6), scale=1.12)
    clear_icon_objects([objs.pop()])  # sac sapkanin altinda kalir
    objs += [
        cyl("cap_band", 0.29, 0.31, 0.16, "Iron", loc=(0, 0, 0.46)),
        cyl("cap_top", 0.32, 0.44, 0.18, "RedDark", loc=(0, 0, 0.62), bevel=0.05),
        cyl("cap_peak", 0.27, 0.27, 0.05, "Iron", loc=(0, -0.20, 0.39), rot=(14, 0, 0), bevel=0.015),
        cyl("cap_star", 0.08, 0.08, 0.06, "GoldBright", loc=(0, -0.32, 0.50), rot=(90, 0, 0), bevel=0.01),
        box("cap_button_1", (0.07, 0.05, 0.07), "Gold", loc=(0, -0.41, -0.30), bevel=0.02),
        box("cap_button_2", (0.07, 0.05, 0.07), "Gold", loc=(0, -0.43, -0.46), bevel=0.02),
    ]
    return objs


def build_Venue():
    # Tenteli kapi onu: mekanin kendisi
    objs = [
        box("ven_wall", (1.50, 0.70, 1.10), "RedDark", loc=(0, 0.10, 0.0), bevel=0.03),
        box("ven_cornice", (1.66, 0.84, 0.14), "Gold", loc=(0, 0.10, 0.60), bevel=0.03),
        box("ven_sign", (0.96, 0.12, 0.30), "GoldBright", loc=(0, -0.20, 0.84), bevel=0.04),
        box("ven_door", (0.44, 0.08, 0.62), "WoodDark", loc=(0, -0.28, -0.24), bevel=0.02),
        sphere("ven_knob", 0.045, "GoldBright", loc=(0.13, -0.34, -0.26)),
        box("ven_step", (0.80, 0.50, 0.10), "Cream", loc=(0, -0.42, -0.58), bevel=0.02),
    ]
    for i, x in enumerate((-0.52, 0.52)):
        objs.append(box(f"ven_window_{i}", (0.34, 0.06, 0.40), "AmberGlow", loc=(x, -0.26, -0.14), bevel=0.02))
    for i in range(6):
        objs.append(box(f"ven_tent_{i}", (0.25, 0.46, 0.06), "Cream" if i % 2 else "Red", loc=(-0.625 + i * 0.25, -0.44, 0.30), rot=(24, 0, 0), bevel=0.01))
    return objs


def build_Tables():
    # Rulet carki
    objs = [
        cyl("rl_bowl", 0.80, 0.92, 0.24, "WoodMid", segs=40, loc=(0, 0, 0), bevel=0.05),
        torus("rl_rim", 0.86, 0.05, "Gold", segs=44, loc=(0, 0, 0.13)),
        cyl("rl_bed", 0.76, 0.76, 0.04, "WoodDark", segs=40, loc=(0, 0, 0.13)),
        cyl("rl_hub", 0.24, 0.16, 0.12, "Gold", loc=(0, 0, 0.21)),
        cyl("rl_pin", 0.05, 0.05, 0.26, "GoldBright", loc=(0, 0, 0.36)),
        sphere("rl_knob", 0.09, "GoldBright", loc=(0, 0, 0.52)),
        sphere("rl_ball", 0.08, "White", loc=(0.34, -0.52, 0.24)),
    ]
    for i in range(12):
        a, b = math.radians(i * 30 + 1.5), math.radians(i * 30 + 28.5)
        pts = [(math.cos(a) * 0.27, math.sin(a) * 0.27), (math.cos(a) * 0.68, math.sin(a) * 0.68),
               (math.cos((a + b) / 2) * 0.70, math.sin((a + b) / 2) * 0.70), (math.cos(b) * 0.68, math.sin(b) * 0.68), (math.cos(b) * 0.27, math.sin(b) * 0.27)]
        tone = "Green" if i == 0 else "Red" if i % 2 else "Iron"
        objs.append(extrude_poly(f"rl_slot_{i}", pts, 0.05, tone, loc=(0, 0, 0.165), bevel=0.004, plane="XY"))
    return tilt(objs, 28)


def build_Machines():
    # Kollu slot makinesi
    objs = [
        box("sl_body", (0.96, 0.62, 1.40), "Red", loc=(0, 0, 0), bevel=0.08),
        box("sl_top", (0.86, 0.54, 0.24), "GoldBright", loc=(0, 0, 0.78), bevel=0.08),
        box("sl_frame", (0.82, 0.06, 0.48), "Gold", loc=(0, -0.31, 0.24), bevel=0.02),
        box("sl_tray", (0.70, 0.22, 0.14), "GoldDark", loc=(0, -0.36, -0.42), bevel=0.03),
        cyl("sl_arm", 0.045, 0.045, 0.56, "Steel", loc=(0.62, -0.06, 0.24)),
        sphere("sl_arm_ball", 0.12, "Yellow", loc=(0.62, -0.06, 0.56)),
        cyl("sl_arm_hub", 0.10, 0.10, 0.18, "SteelDark", loc=(0.54, -0.06, -0.04), rot=(0, 90, 0)),
    ]
    for i, x in enumerate((-0.25, 0.0, 0.25)):
        objs.append(box(f"sl_reel_{i}", (0.21, 0.06, 0.38), "White", loc=(x, -0.335, 0.24), bevel=0.01))
        objs.append(box(f"sl_seven_{i}", (0.13, 0.05, 0.045), "RedDark", loc=(x, -0.36, 0.32), bevel=0.005))
        objs.append(box(f"sl_leg_{i}", (0.045, 0.05, 0.20), "RedDark", loc=(x + 0.02, -0.36, 0.22), rot=(0, 20, 0), bevel=0.005))
    return objs


def build_Seating():
    # Bordo koltuk
    return [
        box("st_seat", (1.00, 0.86, 0.28), "Red", loc=(0, 0, -0.14), bevel=0.09),
        box("st_back", (1.00, 0.26, 0.90), "Red", loc=(0, 0.42, 0.26), rot=(-8, 0, 0), bevel=0.10),
        box("st_arm_l", (0.24, 0.90, 0.46), "RedDark", loc=(-0.58, 0, 0.0), bevel=0.09),
        box("st_arm_r", (0.24, 0.90, 0.46), "RedDark", loc=(0.58, 0, 0.0), bevel=0.09),
        box("st_base", (1.24, 0.84, 0.16), "RedDark", loc=(0, 0, -0.34), bevel=0.04),
        cyl("st_leg_1", 0.05, 0.07, 0.20, "Gold", loc=(-0.50, -0.32, -0.50)),
        cyl("st_leg_2", 0.05, 0.07, 0.20, "Gold", loc=(0.50, -0.32, -0.50)),
        cyl("st_leg_3", 0.05, 0.07, 0.20, "Gold", loc=(0.50, 0.32, -0.50)),
        sphere("st_button_1", 0.05, "Gold", loc=(-0.22, 0.25, 0.42)),
        sphere("st_button_2", 0.05, "Gold", loc=(0.22, 0.25, 0.42)),
    ]


def build_Till():
    # Kasa ve bar: eski yazarkasa
    objs = [
        box("ti_drawer", (1.24, 0.90, 0.30), "WoodDark", loc=(0, 0, -0.44), bevel=0.04),
        box("ti_handle", (0.34, 0.06, 0.07), "GoldBright", loc=(0, -0.48, -0.42), bevel=0.02),
        extrude_poly("ti_body", [(-0.46, -0.30), (0.40, -0.30), (0.40, 0.42), (0.10, 0.42), (-0.46, -0.06)], 1.08, "Gold", loc=(0, 0, 0), rot=(0, 0, 90), bevel=0.04),
        box("ti_window", (0.90, 0.22, 0.34), "GoldDark", loc=(0, 0.24, 0.58), bevel=0.04),
        box("ti_glass", (0.72, 0.05, 0.20), "Cream", loc=(0, 0.12, 0.58), bevel=0.01),
        box("ti_price", (0.30, 0.04, 0.11), "Red", loc=(0, 0.09, 0.58), bevel=0.01),
    ]
    for r in range(2):
        for i in range(4):
            objs.append(cyl(f"ti_key_{r}_{i}", 0.075, 0.075, 0.08, "White" if (r + i) % 3 else "Red", loc=(-0.33 + i * 0.22, -0.36 + r * 0.24, 0.06 + r * 0.20), rot=(40, 0, 0), bevel=0.015))
    return objs


def build_Stage():
    # Perdeli sahne ve mikrofon
    objs = [
        box("sg_floor", (1.70, 0.90, 0.16), "WoodMid", loc=(0, 0, -0.70), bevel=0.03),
        box("sg_back", (1.40, 0.08, 1.20), "RedDark", loc=(0, 0.34, -0.02), bevel=0.02),
        box("sg_beam", (1.70, 0.30, 0.18), "Gold", loc=(0, 0.16, 0.68), bevel=0.04),
        cyl("sg_stand", 0.028, 0.028, 0.80, "Steel", loc=(0, -0.22, -0.24)),
        cyl("sg_foot", 0.17, 0.17, 0.05, "Iron", loc=(0, -0.22, -0.60)),
        sphere("sg_mic", 0.13, "Steel", loc=(0, -0.24, 0.24), scale=(1.0, 1.0, 1.25)),
        cyl("sg_neck", 0.05, 0.09, 0.20, "Iron", loc=(0, -0.23, 0.06)),
    ]
    for i in range(5):
        x = -0.72 + i * 0.36
        objs.append(cyl(f"sg_valance_{i}", 0.19, 0.19, 0.12, "Red", loc=(x, 0.02, 0.50), rot=(90, 0, 0), bevel=0.03))
    for side in (-1, 1):
        for i in range(3):
            objs.append(cyl(f"sg_drape_{side}_{i}", 0.11, 0.09, 1.16, "Red", segs=16, loc=(side * (0.74 - i * 0.15), 0.12, -0.04)))
    return objs


def build_Plant():
    # Saksida genis yaprakli bitki
    objs = [
        cyl("pl_pot", 0.30, 0.42, 0.50, "Orange", loc=(0, 0, -0.52), bevel=0.03),
        torus("pl_rim", 0.41, 0.06, "Orange", loc=(0, 0, -0.28)),
        cyl("pl_soil", 0.38, 0.38, 0.05, "WoodDark", loc=(0, 0, -0.29)),
    ]
    for i in range(7):
        a = math.radians(i * 360 / 7 + 12)
        lean = 34 if i % 2 else 52
        objs.append(sphere(f"pl_leaf_{i}", 0.42, "Green" if i % 2 else "BottleGreen",
                           loc=(math.sin(a) * 0.30, -math.cos(a) * 0.30, 0.14 + (0.10 if i % 2 else 0.0)), scale=(0.36, 0.13, 1.0), rot=(lean, 0, math.degrees(a))))
    objs.append(sphere("pl_leaf_mid", 0.44, "Green", loc=(0, 0, 0.32), scale=(0.34, 0.14, 1.0)))
    return objs


def build_Frame():
    # Duvar susu: altin cerceveli manzara
    return [
        box("fr_outer", (1.50, 0.14, 1.16), "Gold", loc=(0, 0, 0), bevel=0.05),
        box("fr_inner", (1.26, 0.10, 0.92), "GoldDark", loc=(0, -0.05, 0), bevel=0.02),
        box("fr_sky", (1.14, 0.08, 0.80), "Blue", loc=(0, -0.08, 0), bevel=0.01),
        sphere("fr_sun", 0.13, "AmberGlow", loc=(0.30, -0.12, 0.20), scale=(1, 0.3, 1)),
        extrude_poly("fr_hill_1", [(-0.56, -0.39), (0.24, -0.39), (-0.16, 0.16)], 0.05, "Green", loc=(0, -0.13, 0), bevel=0.01),
        extrude_poly("fr_hill_2", [(-0.12, -0.39), (0.56, -0.39), (0.26, 0.02)], 0.05, "FeltGreen", loc=(0, -0.15, 0), bevel=0.01),
    ]


def build_Camera():
    # Donanim: guvenlik kamerasi
    return [
        box("cm_plate", (0.16, 0.50, 0.50), "SteelDark", loc=(0.80, 0.10, 0.34), bevel=0.04),
        box("cm_arm", (0.50, 0.12, 0.12), "Steel", loc=(0.54, 0.10, 0.34), bevel=0.03),
        cyl("cm_joint", 0.12, 0.12, 0.20, "SteelDark", loc=(0.28, 0.10, 0.26)),
        box("cm_body", (1.24, 0.56, 0.50), "White", loc=(-0.10, -0.04, -0.06), rot=(0, -14, 24), bevel=0.07),
        box("cm_hood", (1.36, 0.64, 0.08), "Slate", loc=(-0.12, -0.05, 0.23), rot=(0, -14, 24), bevel=0.03),
        cyl("cm_lens", 0.21, 0.21, 0.18, "Iron", loc=(-0.70, -0.31, -0.21), rot=(0, 76, 24), bevel=0.03),
        cyl("cm_glass", 0.13, 0.13, 0.06, "CyanDrop", loc=(-0.79, -0.35, -0.23), rot=(0, 76, 24), bevel=0.02),
        sphere("cm_light", 0.065, "CrimsonGlow", loc=(-0.12, -0.35, -0.10)),
    ]


def build_Floor():
    # Doseme: dama desenli dort karo, biri henuz yerine oturuyor
    objs = [box("fl_bed", (1.52, 1.52, 0.10), "WoodDark", loc=(0, 0, -0.10), bevel=0.02)]
    for i in range(3):
        for j in range(3):
            up = 0.42 if (i, j) == (2, 0) else 0.0
            objs.append(box(f"fl_{i}_{j}", (0.46, 0.46, 0.10), "RedDark" if (i + j) % 2 else "Cream",
                            loc=((i - 1) * 0.49, (j - 1) * 0.49, up), rot=(10, 12, 0) if up else (0, 0, 0), bevel=0.02))
    return tilt(objs, 24)


def build_Paint():
    # Duvar boyasi: rulo ve biraktigi serit
    return [
        box("pa_wall", (1.40, 0.08, 1.30), "Cream", loc=(0, 0.20, 0), bevel=0.02),
        box("pa_strip", (0.66, 0.05, 0.98), "Teal", loc=(-0.22, 0.14, -0.10), bevel=0.02),
        cyl("pa_roll", 0.17, 0.17, 0.72, "Teal", loc=(-0.22, -0.06, 0.42), rot=(0, 90, 0), bevel=0.03),
        cyl("pa_axle", 0.035, 0.035, 0.30, "Steel", loc=(0.26, -0.06, 0.42), rot=(0, 90, 0)),
        box("pa_bend", (0.07, 0.07, 0.42), "Steel", loc=(0.40, -0.12, 0.24), bevel=0.02),
        box("pa_bar", (0.52, 0.07, 0.07), "Steel", loc=(0.17, -0.16, 0.05), bevel=0.02),
        cyl("pa_grip", 0.075, 0.095, 0.58, "Red", loc=(-0.06, -0.20, -0.26), bevel=0.03),
    ]


def build_Carton():
    # Karton kutu: kapaklari acik, onunde bant ve tasima deligi
    objs = [
        box("bx_body", (1.30, 1.04, 0.84), "Cardboard", loc=(0, 0, -0.16), bevel=0.03),
        box("bx_in", (1.16, 0.90, 0.04), "CardboardDark", loc=(0, 0, 0.27), bevel=0.0),
        box("bx_tape", (0.24, 0.03, 0.86), "Cream", loc=(0, -0.52, -0.16), bevel=0.01),
        box("bx_hole", (0.34, 0.04, 0.11), "CardboardDark", loc=(-0.42, -0.52, 0.04), bevel=0.02),
        box("bx_front", (1.30, 0.05, 0.46), "CardboardLight", loc=(0, -0.68, 0.38), rot=(52, 0, 0), bevel=0.02),
        box("bx_back", (1.30, 0.05, 0.46), "CardboardLight", loc=(0, 0.64, 0.42), rot=(-38, 0, 0), bevel=0.02),
        box("bx_left", (0.05, 1.04, 0.44), "CardboardLight", loc=(-0.80, 0, 0.40), rot=(0, -44, 0), bevel=0.02),
        box("bx_right", (0.05, 1.04, 0.44), "CardboardLight", loc=(0.80, 0, 0.40), rot=(0, 44, 0), bevel=0.02),
    ]
    return tilt(objs, 24)


ICONS = [
    ("Coin", build_Coin),
    ("Star", build_Star),
    ("Heat", build_Heat),
    ("Heart", build_Heart),
    ("Shield", build_Shield),
    ("Moon", build_Moon),
    ("Guest", build_Guest),
    ("Sad", build_Sad),
    ("Hammer", build_Hammer),
    ("Room", build_Room),
    ("People", build_People),
    ("Door", build_Door),
    ("Book", build_Book),
    ("Bulb", build_Bulb),
    ("BulbOff", build_BulbOff),
    ("Lock", build_Lock),
    ("Note", build_Note),
    ("Wrench", build_Wrench),
    ("Drop", build_Drop),
    ("Litter", build_Litter),
    ("Bottle", build_Bottle),
    ("Punch", build_Punch),
    ("Queue", build_Queue),
    ("Eye", build_Eye),
    ("Alarm", build_Alarm),
    ("Badge", build_Badge),
    ("Bang", build_Bang),
    ("Fist", build_Fist),
    ("Glass", build_Glass),
    ("Tea", build_Tea),
    ("Seven", build_Seven),
    ("Ring", build_Ring),
    ("Magnet", build_Magnet),
    ("Map", build_Map),
    ("Bank", build_Bank),
    ("Cup", build_Cup),
    ("Cap", build_Cap),
    ("Venue", build_Venue),
    ("Tables", build_Tables),
    ("Machines", build_Machines),
    ("Seating", build_Seating),
    ("Till", build_Till),
    ("Stage", build_Stage),
    ("Plant", build_Plant),
    ("Frame", build_Frame),
    ("Camera", build_Camera),
    ("Floor", build_Floor),
    ("Paint", build_Paint),
    ("Carton", build_Carton),
]


# ---------- otomatik kadraj ve render ----------

def frame_camera(cam_obj, objs, pad=1.20):
    """Tum mesh koselerini kamera duzlemine projekte edip tam ortalar ve olcekler."""
    bpy.context.view_layer.update()
    cam_inv = cam_obj.matrix_world.inverted()
    min_x = min_y = float("inf")
    max_x = max_y = float("-inf")
    for obj in objs:
        if obj.type != "MESH":
            continue
        mw = obj.matrix_world
        for corner in obj.bound_box:
            p = cam_inv @ (mw @ Vector(corner))
            min_x = min(min_x, p.x)
            max_x = max(max_x, p.x)
            min_y = min(min_y, p.y)
            max_y = max(max_y, p.y)
    if min_x > max_x:
        return
    cx = 0.5 * (min_x + max_x)
    cy = 0.5 * (min_y + max_y)
    span = max(max_x - min_x, max_y - min_y, 0.1) * pad
    cam_obj.data.ortho_scale = span
    # Kamera sag ve yukari eksenlerinde merkez kaydirmasi
    cam_mat = cam_obj.matrix_world.to_3x3()
    shift = cam_mat @ Vector((cx, cy, 0.0))
    cam_obj.location += shift


def make_sheet(names, out_path):
    """Tum ikonlari gorsel kontrol icin 6x6 tek bir PNG tablosunda birlestirir."""
    cols = 6
    rows = math.ceil(len(names) / cols)
    cell = RES
    pad = 12
    w = cols * (cell + pad) + pad
    h = rows * (cell + pad) + pad
    sheet = bpy.data.images.new("IconSheet", width=w, height=h, alpha=True)
    # Koyu arduvaz zemin (acik ve koyu ikonlarin ikisi de rahat secilsin)
    buf = [0.15, 0.19, 0.24, 1.0] * (w * h)
    for idx, name in enumerate(names):
        path = os.path.join(OUT_DIR, f"{name}.png")
        if not os.path.exists(path):
            continue
        img = bpy.data.images.load(path)
        px = list(img.pixels[:])
        iw, ih = img.size
        c = idx % cols
        r = rows - 1 - (idx // cols)
        ox = pad + c * (cell + pad)
        oy = pad + r * (cell + pad)
        # Hafif kart zemini
        for y in range(ih):
            for x in range(iw):
                si = (y * iw + x) * 4
                di = ((oy + y) * w + (ox + x)) * 4
                a = px[si + 3]
                bg = 0.24 if (idx % 2 == 0) else 0.90
                buf[di]     = px[si] * a + bg * (1.0 - a)
                buf[di + 1] = px[si + 1] * a + bg * (1.0 - a)
                buf[di + 2] = px[si + 2] * a + bg * (1.0 - a)
                buf[di + 3] = 1.0
        bpy.data.images.remove(img)
    sheet.pixels[:] = buf
    sheet.filepath_raw = out_path
    sheet.file_format = "PNG"
    sheet.save()
    bpy.data.images.remove(sheet)
    print(f"Onizleme tablosu yazildi: {out_path}")


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    sheet_path = None
    wanted = []
    i = 0
    while i < len(argv):
        if argv[i] == "--sheet" and i + 1 < len(argv):
            sheet_path = argv[i + 1]
            i += 2
        else:
            wanted.append(argv[i])
            i += 1

    os.makedirs(OUT_DIR, exist_ok=True)
    sc, cam_obj = reset_scene()
    base_cam_loc = cam_obj.location.copy()
    base_cam_rot = cam_obj.rotation_euler.copy()

    selected = [(n, fn) for n, fn in ICONS if not wanted or n in wanted]
    for name, builder in selected:
        cam_obj.location = base_cam_loc.copy()
        cam_obj.rotation_euler = base_cam_rot.copy()
        objs = builder()
        frame_camera(cam_obj, objs)
        sc.render.filepath = os.path.join(OUT_DIR, f"{name}.png")
        bpy.ops.render.render(write_still=True)
        clear_icon_objects(objs)
        print(f"OK {name}.png")

    if sheet_path:
        make_sheet([n for n, _ in ICONS], sheet_path)
    print(f"Toplam {len(selected)} ikon uretildi -> {OUT_DIR}")


if __name__ == "__main__":
    main()
