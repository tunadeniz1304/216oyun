"""render_iso.py -- 3D model -> Unity 2:1 dimetric sprite.

Single model (Blender 5.2, Windows; default style is toon):
  blender.exe -b --factory-startup --disable-autoexec -P render_iso.py -- ^
    --input  model.glb ^
    --output ..\\out\\roulette ^
    --footprint 2x2 --size 512 --tile-px 128

Batch (all items in ONE Blender session, rendered sequentially; a failing
item is skipped and reported in the end-of-run summary):
  blender.exe -b --factory-startup --disable-autoexec -P render_iso.py -- ^
    --batch manifest.json --output ..\\out
  Per item the output is <out>/<id>/<id>_<000|090|180|270>.png plus
  <id>_iso.json (style suffix is only added when both styles are rendered).
  Manifest schema: see README.md in this folder.

--disable-autoexec: drivers/scripts embedded in untrusted models never run;
this script only *imports* mesh/material data.

Why elevation = 30 deg gives a 2:1 tile (Unity isometric Tilemap match):
  Camera azimuth 45 deg (camera in the +X+Y quadrant, looking at the origin),
  elevation 30 deg above the horizon, orthographic.
  A world +X step projects to screen (dx, dy) proportional to
  (cos45, -sin45*sin30) = (0.707, -0.354); a world +Y step mirrors it to
  (+0.707, -0.354).  One 1x1 ground tile therefore projects to a diamond of
  width 2*0.707 = 1.414 units and height 2*0.354 = 0.707 units: ratio 2:1.
  True isometric (elevation 35.26 deg) would give 1.73:1 and would NOT line
  up with a Unity isometric grid whose cell is 2:1 (e.g. cell size 1 x 0.5).
  Ratio check: width/height = 1/sin(elevation); sin30 = 0.5 -> 2:1. QED.

  Screen directions with this camera (verified via world_to_camera_view):
    Blender +X -> down-left, Blender +Y -> down-right, +Z -> up.
  Unity Grid-Isometric draws grid +X down-right and +Y down-left, i.e. the
  SAME diamond with the two ground axes exchanged.  JSON therefore reports
  the projected axis vectors; map Blender+Y<->Unity grid X, Blender+X<->grid Y
  (identical for square footprints, only labels swap for rectangular ones).
  Mirroring the PNG to force the labels would flip the model chirality
  (mirrored text/numbers), so we never do that.

Scale rule (invariant across every item / footprint / direction):
  1 tile = 1 Blender unit on the ground.  The model is uniformly scaled to
  fit inside the footprint rectangle, centred on x/y, base on z=0.
  Ortho scale is auto-calibrated so that one tile diamond is exactly
  --tile-px pixels wide (default 128) on --size x --size canvas.  Hence
  1x1 cube top = 128 px wide and a 2x2 top = 256 px wide, always.
  Canvas size --size stays fixed per run; tile pixels never depend on it.

  --fit footprint (default): scale = min(W/size.x, D/size.y) so the model
  fills the footprint rectangle as much as its aspect ratio allows.  This
  destroys real-world proportions between items of different footprints
  (a chair in a 1x1 tile ends up taller than a table in a 2x1 tile).
  --fit real: the model unit is treated as metres (times --real-scale) and
  is NOT normalised to the footprint; only aligned (base z=0, centred on
  the footprint).  Items then keep true relative sizes (1 tile = 1 m).
  If a real-size model overflows its footprint a warning is logged (and
  recorded in the JSON) but the size is kept.

Styles:
  flat : Workbench, SOLID shading, FLAT light (no gradients), colour from
         material diffuse / texture.   ("flat workbench" variant)
  toon : EEVEE, Diffuse(white) -> ShaderToRGB -> 1-step CONSTANT ColorRamp
         (shadow grey factor vs white) -> multiply by the material's original
         base colour/texture -> Emission.  Two flat tones, texture preserved.
         Freestyle silhouette/border/material-boundary lines = outline.
  Styles are rendered flat-first, toon-second, because toon rebuilds the
  material node trees in place (original Principled data is captured first).
"""

import argparse
import json
import math
import os
import sys
import time
import traceback
from mathutils import Matrix, Vector
from bpy_extras.object_utils import world_to_camera_view

import bpy

ELEVATION_DEG = 30.0   # sin = 0.5 -> 2:1 diamond (see docstring)
AZIMUTH_DEG = 45.0     # camera at +X+Y quadrant


# --------------------------------------------------------------------------- io
BUILTIN_DEFAULTS = {"size": 512, "tile_px": 128, "style": "toon",
                    "saturation": 1.0, "footprint": "2x2",
                    "fit": "footprint", "real_scale": 1.0}


def parse_color(value, what="color"):
    """Parse '#RRGGBB', 'r,g,b' (0..1 or 0..255) or [r,g,b] into 0..1 tuple."""
    if value is None:
        return None
    if isinstance(value, dict):
        vals = [float(value.get(k, 0)) for k in ("r", "g", "b")]
    elif isinstance(value, str):
        s = value.strip()
        if s.startswith("#") and len(s) == 7:
            vals = [int(s[i:i + 2], 16) for i in (1, 3, 5)]
        else:
            vals = [float(x) for x in s.replace(";", ",").split(",") if x.strip() != ""]
    else:
        vals = [float(v) for v in value]
    if len(vals) != 3:
        raise ValueError(f"{what}: expected 3 components, got {value!r}")
    if any(v > 1.0 for v in vals):
        vals = [v / 255.0 for v in vals]
    return tuple(min(max(v, 0.0), 1.0) for v in vals)


def parse_tint_materials(value, what="tint_material"):
    """Parse --tint-material specs into {material_name: (r,g,b)}.

    Accepted shapes: "NAME=#RRGGBB" (one CLI flag), a list of such strings,
    or a manifest dict {"NAME": "#RRGGBB", ...}.  NAME is later matched
    case-insensitively as a substring of the Blender material name.
    """
    out = {}
    if value is None:
        return out
    if isinstance(value, dict):
        for name, col in value.items():
            key = str(name).strip()
            if not key:
                raise ValueError(f"{what}: empty material name")
            out[key] = parse_color(col, f"{what}[{name}]")
        return out
    if isinstance(value, str):
        value = [value]
    for entry in value:
        s = str(entry).strip()
        if not s:
            continue
        if "=" in s:
            name, col = s.rsplit("=", 1)
        elif ":" in s:
            name, col = s.split(":", 1)
        else:
            raise ValueError(f"{what}: expected NAME=#RRGGBB, got {entry!r}")
        name = name.strip()
        if not name:
            raise ValueError(f"{what}: empty material name in {entry!r}")
        out[name] = parse_color(col.strip(), f"{what} {name}")
    return out


def match_tint_material(mat_name, tint_materials):
    """Return the replacement tint for a material, or None.

    Match rule: exact name first, then case-insensitive substring
    (key inside material name). Deterministic: exact wins over substring.
    """
    if not tint_materials or not mat_name:
        return None
    if mat_name in tint_materials:
        return tint_materials[mat_name]
    low = mat_name.lower()
    for key, col in tint_materials.items():
        if key.lower() == low:
            return col
    for key, col in tint_materials.items():
        if key and key.lower() in low:
            return col
    return None


def parse_args(argv):
    p = argparse.ArgumentParser()
    p.add_argument("--input",
                   help="model .glb/.gltf/.fbx/.obj or builtin:cube / "
                        "builtin:tile2x2 / builtin:texturedcube")
    p.add_argument("--batch", help="manifest.json for batch mode (see README.md)")
    p.add_argument("--output", help="output directory (required for single mode; "
                                    "in batch mode it is the root output folder)")
    p.add_argument("--footprint", default="2x2", help="tiles WxD e.g. 2x2, 1x1, 1x2")
    p.add_argument("--size", type=int, default=None, help="square canvas px (default 512)")
    p.add_argument("--tile-px", type=int, default=None, help="diamond width px per tile")
    p.add_argument("--style", choices=["flat", "toon", "both"], default=None,
                   help="default: toon ('flat' stays available as an option)")
    p.add_argument("--directions", default="0,90,180,270")
    # Defaults tuned on a cube (probe_tune): sun 1.5 + threshold 0.30 puts
    # the +X face in shadow and top/+Y faces lit. Threshold is in ShaderToRGB
    # luminance units, so it is coupled to --sun-energy: raise both together.
    p.add_argument("--shadow-factor", type=float, default=0.62,
                   help="toon shadow tone = base colour * this (0..1)")
    p.add_argument("--toon-threshold", type=float, default=0.30,
                   help="ramp step position, ShaderToRGB luminance units")
    p.add_argument("--sun-energy", type=float, default=1.5)
    p.add_argument("--line-thickness", type=float, default=2.0, help="freestyle px")
    p.add_argument("--outline-mode", choices=["auto", "on", "off"], default="auto",
                   help="auto: outline on toon, off on flat")
    p.add_argument("--saturation", type=float, default=None,
                   help="toon only: Hue/Saturation multiplier on base colour/texture "
                        "(default 1.0; >1 vivid, 0 = greyscale). Helps large "
                        "single-colour surfaces (furniture fronts etc.) read better.")
    p.add_argument("--scale", type=float, default=1.0,
                   help="extra uniform scale AFTER footprint fitting (default 1.0)")
    p.add_argument("--rotation-offset", type=float, default=0.0,
                   help="extra Z rotation in degrees added to every direction")
    p.add_argument("--fit", choices=["footprint", "real"], default=None,
                   help="footprint (default): normalise model to the footprint "
                        "rectangle. real: model unit = 1 metre x --real-scale, "
                        "no normalisation (true relative sizes between items).")
    p.add_argument("--real-scale", dest="real_scale", type=float, default=None,
                   help="--fit real only: multiply model units to get metres "
                        "(default 1.0; e.g. a 0.47-unit chair that should be "
                        "0.9 m tall gets --real-scale 1.915)")
    p.add_argument("--tint-material", dest="tint_material", action="append",
                   default=None, metavar="NAME=#RRGGBB",
                   help="replace ONE material's base colour with the given "
                        "colour (repeatable); NAME matches material names "
                        "case-insensitively as a substring. e.g. to paint a "
                        "tablecloth green: --tint-material carpet=#074218. "
                        "Hex is raw/linear like --tint (see README for the "
                        "linear value that displays as a given sRGB colour)")
    p.add_argument("--keep-largest-component", dest="keep_largest_component",
                   action="store_true", default=False,
                   help="after import keep only the largest spatially-connected "
                        "cluster of mesh objects (objects whose world bboxes "
                        "intersect/touch). For multi-unit models (e.g. an "
                        "air-conditioner scan containing two units).")
    p.add_argument("--tint", help="toon only: multiply base colour/texture by "
                                  "'#RRGGBB' or 'r,g,b'")
    p.add_argument("--solid-color", dest="solid_color",
                   help="toon only: replace base colour/texture with '#RRGGBB' or 'r,g,b'")
    p.add_argument("--tile-guide", action="store_true",
                   help="draw the footprint diamond on the ground under the model "
                        "(alignment check; OFF by default, guide is part of the PNG)")
    return p.parse_args(argv)


def resolve_cli_defaults(args):
    """Fill None-valued CLI options with built-in defaults (in place)."""
    for key, val in BUILTIN_DEFAULTS.items():
        if getattr(args, key) is None:
            setattr(args, key, val)
    # normalise directions to a list of ints, colours to tuples
    if isinstance(args.directions, str):
        args.directions = [int(x) for x in args.directions.split(",") if x.strip() != ""]
    args.tint = parse_color(getattr(args, "tint", None), "--tint")
    args.solid_color = parse_color(getattr(args, "solid_color", None), "--solid-color")
    args.tint_materials = parse_tint_materials(getattr(args, "tint_material", None),
                                               "--tint-material")
    if getattr(args, "fit", None):
        args.fit = str(args.fit).lower()
    if args.fit not in ("footprint", "real"):
        raise SystemExit(f"--fit must be 'footprint' or 'real', got {args.fit!r}")
    if args.real_scale is not None and not float(args.real_scale) > 0:
        raise SystemExit(f"--real-scale must be > 0, got {args.real_scale!r}")
    args.table_prop = bool(getattr(args, "table_prop", False))
    args.item_id = None
    args.output_name = None
    return args


def parse_footprint(s):
    s = s.lower().replace(",", "x")
    w, d = s.split("x")
    return int(w), int(d)


# Windows device names can never be used as a plain file/folder component.
_RESERVED_STEMS = {"CON", "PRN", "AUX", "NUL"} | \
    {f"{p}{n}" for p in ("COM", "LPT") for n in range(1, 10)}


def _sanitise_id(raw):
    """Make a manifest id / output stem safe to use as one path component.

    Path separators and Windows-illegal characters become '_', leading and
    trailing dots/spaces are dropped (so '.'/'..' can never escape the
    output root via os.path.join), and reserved device names are prefixed.
    """
    illegal = '/\\<>:"|?*'
    s = "".join("_" if (ch in illegal or ord(ch) < 32) else ch
                for ch in str(raw))
    s = s.strip(" .")
    if not s:
        return "item"
    if s.split(".")[0].upper() in _RESERVED_STEMS:
        s = "_" + s
    return s


# --------------------------------------------------------------------- materials
def principled_base(mat):
    """Return (default_rgba, link_from_socket_or_None, principled_node_or_None)."""
    if not mat or not mat.node_tree:
        return (0.8, 0.8, 0.8, 1.0), None, None
    bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf is None:
        return (0.8, 0.8, 0.8, 1.0), None, None
    bc = bsdf.inputs["Base Color"]
    if bc.links:
        return tuple(bc.default_value), bc.links[0].from_socket, bsdf
    return tuple(bc.default_value), None, bsdf


def make_principled(name, rgba):
    mat = bpy.data.materials.new(name)
    if mat.node_tree is None:
        try:
            mat.use_nodes = True
        except Exception:
            pass
    bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None) \
        if mat.node_tree else None
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
    mat.diffuse_color = rgba
    return mat


def capture_materials():
    """Snapshot original base-colour info before any style rebuilds trees."""
    infos, any_tex = [], False
    for mat in bpy.data.materials:
        default, src, _ = principled_base(mat)
        # sync viewport/workbench diffuse colour for untextured materials
        if src is None:
            try:
                mat.diffuse_color = default
            except Exception:
                pass
        if mat.node_tree and any(n.type == "TEX_IMAGE" for n in mat.node_tree.nodes):
            any_tex = True
        infos.append({"mat": mat, "default": default, "src": src})
    return infos, any_tex


def rebuild_toon_materials(infos, shadow_factor, threshold, saturation=1.0,
                           tint=None, solid_color=None, tint_materials=None):
    """Replace each material's shading with a 2-tone toon (EEVEE ShaderToRGB).

    Optional chain on the base-colour source (texture preserved):
      solid_color -> replace source | saturation -> Hue/Saturation node |
      tint        -> multiply by a constant colour.
      tint_materials {name: colour} (from --tint-material): materials whose
      name matches get their base colour REPLACED by that colour (the
      saturation/global-tint chain is skipped for those materials only),
      e.g. only the tablecloth material of a table is painted green.
    Returns the list of material names that a tint_materials entry matched.
    """
    thr = min(max(threshold, 0.05), 0.95)
    matched = []
    done = set()
    for info in infos:
        mat = info["mat"]
        if mat.name in done or mat.node_tree is None:
            continue
        done.add(mat.name)
        nt = mat.node_tree
        out = next((n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"), None)
        if out is None:
            out = nt.nodes.new("ShaderNodeOutputMaterial")
        # disconnect whatever fed the output (keep upstream texture nodes!)
        for lk in list(nt.links):
            if lk.to_node == out and lk.to_socket.name == "Surface":
                nt.links.remove(lk)
        # base-colour source: original socket (texture/mix/...) or RGB node
        mat_tint = match_tint_material(mat.name, tint_materials)
        if mat_tint is not None:
            matched.append(mat.name)
        if mat_tint is not None:
            rgb = nt.nodes.new("ShaderNodeRGB")
            rgb.outputs["Color"].default_value = tuple(mat_tint) + (1.0,)
            base_src = rgb.outputs["Color"]
        elif solid_color is not None:
            rgb = nt.nodes.new("ShaderNodeRGB")
            rgb.outputs["Color"].default_value = tuple(solid_color) + (1.0,)
            base_src = rgb.outputs["Color"]
        elif info["src"] is not None:
            base_src = info["src"]
        else:
            rgb = nt.nodes.new("ShaderNodeRGB")
            rgb.outputs["Color"].default_value = info["default"]
            base_src = rgb.outputs["Color"]
        if (mat_tint is None and saturation is not None
                and abs(float(saturation) - 1.0) > 1e-6):
            hs = nt.nodes.new("ShaderNodeHueSaturation")
            hs.inputs["Hue"].default_value = 0.5
            hs.inputs["Saturation"].default_value = float(saturation)
            hs.inputs["Value"].default_value = 1.0
            hs.inputs["Fac"].default_value = 1.0
            nt.links.new(base_src, hs.inputs["Color"])
            base_src = hs.outputs["Color"]
        if mat_tint is None and tint is not None:
            mul = nt.nodes.new("ShaderNodeMix")
            mul.data_type = "RGBA"
            mul.blend_type = "MULTIPLY"
            mul.inputs[0].default_value = 1.0
            mul.inputs[7].default_value = tuple(tint) + (1.0,)
            nt.links.new(base_src, mul.inputs[6])
            base_src = mul.outputs[2]
        diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
        diff.inputs["Color"].default_value = (1, 1, 1, 1)
        diff.inputs["Roughness"].default_value = 1.0
        s2r = nt.nodes.new("ShaderNodeShaderToRGB")
        ramp = nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.interpolation = "CONSTANT"
        ramp.color_ramp.elements[0].position = 0.0
        ramp.color_ramp.elements[0].color = (shadow_factor,) * 3 + (1.0,)
        ramp.color_ramp.elements[1].position = thr
        ramp.color_ramp.elements[1].color = (1, 1, 1, 1)
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs[0].default_value = 1.0          # Factor
        emit = nt.nodes.new("ShaderNodeEmission")
        emit.inputs["Strength"].default_value = 1.0
        nt.links.new(diff.outputs[0], s2r.inputs[0])
        nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])
        nt.links.new(ramp.outputs["Color"], mix.inputs[6])   # A (RGBA)
        try:
            nt.links.new(base_src, mix.inputs[7])            # B (RGBA)
        except Exception as e:
            print(f"[toon] WARNING base link failed for {mat.name}: {e}")
            mix.inputs[7].default_value = info["default"]
        nt.links.new(mix.outputs[2], emit.inputs["Color"])
        nt.links.new(emit.outputs[0], out.inputs["Surface"])
    return matched


# ------------------------------------------------------------------------ scene
def import_model(path):
    low = path.lower()
    if low.endswith((".glb", ".gltf")):
        bpy.ops.import_scene.gltf(filepath=path)
    elif low.endswith(".fbx"):
        bpy.ops.import_scene.fbx(filepath=path)
    elif low.endswith(".obj"):
        bpy.ops.wm.obj_import(filepath=path)
    else:
        raise SystemExit(f"unsupported input extension: {path}")


def make_textured_checker_material():
    """Procedural checker texture material (texture-path smoke test builtin).

    64x64 image, 8px cells in four vivid colours; the toon rebuild must keep
    the TEX_IMAGE source, so a correct render shows the checker, not a solid.
    """
    side, cell = 64, 8
    img = bpy.data.images.new("ISO_checker", width=side, height=side, alpha=False)
    palette = [(0.85, 0.10, 0.10), (0.95, 0.95, 0.95),
               (0.10, 0.25, 0.85), (0.95, 0.75, 0.10)]
    px = []
    for y in range(side):
        for x in range(side):
            c = palette[((x // cell) + (y // cell)) % len(palette)] \
                if ((x // cell) + (y // cell)) % 2 == 0 else palette[(x // cell) % len(palette)]
            px.extend((c[0], c[1], c[2], 1.0))
    img.pixels = px
    img.update()
    mat = bpy.data.materials.new("textured_checker")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    mat.diffuse_color = (0.8, 0.8, 0.8, 1.0)
    return mat


def make_builtin(kind):
    if kind == "texturedcube":
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0.5))
        bpy.context.active_object.data.materials.append(make_textured_checker_material())
    elif kind == "cube":
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0.5))
        ob = bpy.context.active_object
        ob.data.materials.append(make_principled("cube_orange", (0.9, 0.35, 0.08, 1)))
    elif kind in ("tile2x2", "plane2x2"):
        light = make_principled("tile_light", (0.85, 0.78, 0.62, 1))
        dark = make_principled("tile_dark", (0.55, 0.48, 0.38, 1))
        mats = {(0, 0): light, (1, 0): dark, (0, 1): dark, (1, 1): light}
        for (i, j), m in mats.items():
            bpy.ops.mesh.primitive_plane_add(size=1.0, location=(i - 0.5, j - 0.5, 0))
            bpy.context.active_object.data.materials.append(m)
    else:
        raise SystemExit(f"unknown builtin: {kind}")


def combined_bbox():
    dg = bpy.context.evaluated_depsgraph_get()
    mn = Vector((1e18, 1e18, 1e18))
    mx = Vector((-1e18, -1e18, -1e18))
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    for o in meshes:
        eo = o.evaluated_get(dg)
        for c in eo.bound_box:
            w = eo.matrix_world @ Vector(c)
            mn.x, mn.y, mn.z = min(mn.x, w.x), min(mn.y, w.y), min(mn.z, w.z)
            mx.x, mx.y, mx.z = max(mx.x, w.x), max(mx.y, w.y), max(mx.z, w.z)
    if not meshes:
        raise SystemExit("no mesh objects found after import")
    return mn, mx


def keep_largest_component_cluster():
    """Keep only the largest spatially-connected cluster of mesh objects.

    Two mesh objects belong to one cluster when their world bounding boxes
    intersect (expanded by 1% of the overall diagonal), transitively.  The
    cluster with the most vertices wins (tie: larger bbox volume, then
    first imported); every mesh object outside it is removed.  For models
    that ship several copies of one unit side by side (e.g. a PolyHaven
    air-conditioner scan with two outdoor units) this leaves a single unit.
    Returns (kept_names, removed_names).
    """
    bpy.context.view_layer.update()
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if len(meshes) <= 1:
        return [o.name for o in meshes], []
    boxes = {}
    for o in meshes:
        pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
        boxes[o.name] = (Vector((min(p.x for p in pts), min(p.y for p in pts),
                                 min(p.z for p in pts))),
                         Vector((max(p.x for p in pts), max(p.y for p in pts),
                                 max(p.z for p in pts))))
    mn, mx = combined_bbox()
    eps = max(0.005, 0.01 * (mx - mn).length)

    def overlaps(a, b):
        return all(a[0][i] - eps <= b[1][i] and b[0][i] - eps <= a[1][i]
                   for i in range(3))

    parent = {o.name: o.name for o in meshes}

    def find(x):
        while parent[x] != x:
            parent[x] = parent[parent[x]]
            x = parent[x]
        return x

    for i, a in enumerate(meshes):
        for b in meshes[i + 1:]:
            if overlaps(boxes[a.name], boxes[b.name]):
                ra, rb = find(a.name), find(b.name)
                if ra != rb:
                    parent[rb] = ra
    clusters = {}
    for o in meshes:
        clusters.setdefault(find(o.name), []).append(o)

    def score(cluster):
        verts = sum(len(o.data.vertices) for o in cluster)
        vol = 0.0
        for o in cluster:
            lo, hi = boxes[o.name]
            vol += max(hi.x - lo.x, 0) * max(hi.y - lo.y, 0) * max(hi.z - lo.z, 0)
        return (verts, vol)

    best = max(clusters.values(), key=score)
    kept = [o.name for o in best]
    removed = []
    for cluster in clusters.values():
        if cluster is best:
            continue
        for o in cluster:
            removed.append(o.name)
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.update()
    print(f"[keep-largest] kept cluster {kept} "
          f"({score(best)[0]} verts); removed {removed}")
    return kept, removed


def setup_freestyle(thickness):
    sc = bpy.context.scene
    vl = sc.view_layers[0]
    try:
        sc.render.use_freestyle = True
    except Exception:
        pass
    try:
        vl.use_freestyle = True
    except Exception:
        pass
    fs = vl.freestyle_settings
    if len(fs.linesets) == 0:
        fs.linesets.new(name="ISO")
    ls = fs.linesets[0]
    ls.show_render = True
    if ls.linestyle is None:
        ls.linestyle = bpy.data.linestyles.new("iso_outline")
    st = ls.linestyle
    # linear values: 0.005 -> ~20/255 sRGB (near-black after Standard transform);
    # 0.07 would display as medium grey.
    st.color = (0.005, 0.004, 0.004)
    st.thickness = thickness
    st.alpha = 1.0
    try:
        st.thickness_mode = "ABSOLUTE"
    except Exception:
        pass
    for attr, val in [("select_silhouette", True), ("select_border", True),
                      ("select_contour", False), ("select_crease", False),
                      ("select_material_boundary", True), ("select_edge_mark", False),
                      ("select_vertex_crease", False)]:
        if hasattr(ls, attr):
            try:
                setattr(ls, attr, val)
            except Exception:
                pass


def set_outline(on):
    sc = bpy.context.scene
    vl = sc.view_layers[0]
    try:
        sc.render.use_freestyle = bool(on)
    except Exception:
        pass
    try:
        vl.use_freestyle = bool(on)
    except Exception:
        pass


# ------------------------------------------------------------------------- main
def render_one(args):
    """Render a single item described by the (resolved) config namespace.

    May raise; batch mode catches per item. Returns the meta dict.
    """
    t0 = time.time()
    fw, fd = parse_footprint(args.footprint)
    if fw <= 0 or fd <= 0:
        raise ValueError(f"footprint must be positive tiles, got {args.footprint!r}")
    try:
        args.size = int(args.size)
        args.tile_px = int(args.tile_px)
    except (TypeError, ValueError) as e:
        raise ValueError(f"size/tile-px must be integers: {e}") from e
    if args.size <= 0 or args.tile_px <= 0:
        raise ValueError(f"size and tile-px must be positive, got "
                         f"size={args.size} tile_px={args.tile_px}")
    directions = [int(d) for d in args.directions]
    if not directions:
        raise ValueError("at least one direction is required")
    rotation_offset = float(getattr(args, "rotation_offset", 0.0) or 0.0)
    scale_extra = float(getattr(args, "scale", 1.0) or 1.0)
    os.makedirs(args.output, exist_ok=True)
    stem = os.path.splitext(os.path.basename(
        args.input.replace("builtin:", "")))[0] or "model"
    if args.input.startswith("builtin:"):
        stem = args.input.split(":", 1)[1]
    # explicit batch id / output_name wins over the file stem
    stem = getattr(args, "output_name", None) or getattr(args, "item_id", None) or stem
    # Stem becomes a file name inside args.output: keep it a single safe
    # path component (no separators, no '.'/'..' escape) in every mode.
    stem = _sanitise_id(stem)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    # Defence in depth alongside the --disable-autoexec CLI flag: scripts or
    # drivers embedded in an imported file must never auto-run in this
    # session, even if the caller forgot the flag.
    try:
        bpy.context.preferences.filepaths.use_scripts_auto_execute = False
    except Exception:
        pass
    sc = bpy.context.scene

    # --- import (data only; caller passes --disable-autoexec) -----------------
    if args.input.startswith("builtin:"):
        make_builtin(args.input.split(":", 1)[1])
    else:
        import_model(os.path.abspath(args.input))
    # drop any cameras/lights the importer brought; we make our own
    for ob in list(bpy.data.objects):
        if ob.type in ("CAMERA", "LIGHT"):
            bpy.data.objects.remove(ob, do_unlink=True)

    kept_component, removed_component = ([], [])
    if getattr(args, "keep_largest_component", False):
        kept_component, removed_component = keep_largest_component_cluster()

    fit_mode = str(getattr(args, "fit", "footprint") or "footprint").lower()
    if fit_mode not in ("footprint", "real"):
        raise ValueError(f"fit must be 'footprint' or 'real', got {fit_mode!r}")
    real_scale = float(getattr(args, "real_scale", 1.0) or 1.0)
    if not real_scale > 0:
        raise ValueError(f"real_scale must be > 0, got {real_scale!r}")

    mn, mx = combined_bbox()
    size = mx - mn
    centre = (mn + mx) / 2
    warnings = []
    if fit_mode == "real":
        scale = real_scale
    else:
        scale = min(fw / size.x if size.x > 1e-9 else 1e9,
                    fd / size.y if size.y > 1e-9 else 1e9)
    eff_scale_pre = scale * scale_extra
    height_world = size.z * eff_scale_pre
    footprint_overflow = False
    if fit_mode == "real":
        # footprint axes at the rotation_offset orientation: a 90/270 deg
        # offset swaps which model axis lies along footprint W/D.
        swapped = int(round(rotation_offset)) % 180 == 90
        dim_w = (size.y if swapped else size.x) * eff_scale_pre
        dim_d = (size.x if swapped else size.y) * eff_scale_pre
        if dim_w > fw + 1e-3 or dim_d > fd + 1e-3:
            footprint_overflow = True
            msg = (f"fit=real size {dim_w:.3f}x{dim_d:.3f} tiles (at "
                   f"rotation_offset {rotation_offset:g} deg) overflows "
                   f"footprint {fw}x{fd}; keeping real size")
            warnings.append(msg)
            print(f"[norm] WARNING {stem}: {msg}")
    print(f"[norm] fit={fit_mode} bbox size={tuple(round(v,4) for v in size)} "
          f"scale={scale:.6f} x extra {scale_extra:g} -> footprint {fw}x{fd}, "
          f"height={height_world:.4f} tiles")

    # --- placement hierarchy: OUTER(place, per-dir offset) -> INNER(rot+scale)
    outer = bpy.data.objects.new("ISO_PLACE", None)
    sc.collection.objects.link(outer)
    inner = bpy.data.objects.new("ISO_ROT", None)
    sc.collection.objects.link(inner)
    inner.parent = outer
    for ob in [o for o in bpy.data.objects if o.parent is None and o not in (outer, inner)]:
        ob.parent = inner
        ob.matrix_parent_inverse = Matrix.Identity(4)
    eff_scale = scale * scale_extra
    inner.scale = (eff_scale, eff_scale, eff_scale)

    def apply_direction(deg):
        inner.rotation_euler = (0, 0, math.radians(deg))
        rc = Matrix.Rotation(math.radians(deg), 4, "Z") @ Vector((centre.x * eff_scale, centre.y * eff_scale, 0))
        outer.location = (-rc.x, -rc.y, -mn.z * eff_scale)
        bpy.context.view_layer.update()

    # --- world + sun (world-fixed light: model rotates under it) -------------
    world = bpy.data.worlds.new("ISO_world") if sc.world is None else sc.world
    sc.world = world
    if world.node_tree is None:
        try:
            world.use_nodes = True
        except Exception:
            pass
    bg = next((n for n in world.node_tree.nodes if n.type == "BACKGROUND"), None)
    if bg:
        bg.inputs["Color"].default_value = (1, 1, 1, 1)
        bg.inputs["Strength"].default_value = 0.15

    sun_data = bpy.data.lights.new("ISO_sun", "SUN")
    sun_data.energy = args.sun_energy
    try:
        sun_data.use_shadow = False
    except Exception:
        pass
    sun = bpy.data.objects.new("ISO_sun", sun_data)
    sc.collection.objects.link(sun)
    light_from = Vector((0.25, 0.55, 0.80)).normalized() * 10
    sun.location = light_from
    sun.rotation_euler = (Vector((0, 0, 0)) - light_from).to_track_quat("-Z", "Y").to_euler()

    # --- camera: ortho, az45/el30, auto-calibrated ortho scale ---------------
    sc.render.resolution_x = args.size
    sc.render.resolution_y = args.size
    sc.render.resolution_percentage = 100
    cam_data = bpy.data.cameras.new("ISO_cam")
    cam_data.type = "ORTHO"
    cam_data.clip_start = 0.1
    cam_data.clip_end = 100
    cam = bpy.data.objects.new("ISO_cam", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam

    el, az = math.radians(ELEVATION_DEG), math.radians(AZIMUTH_DEG)
    cam_offset = Vector((math.cos(el) * math.cos(az),
                         math.cos(el) * math.sin(az), math.sin(el))) * 20.0
    target = Vector((0, 0, height_world / 2))

    def aim():
        cam.location = target + cam_offset
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        bpy.context.view_layer.update()

    def proj_px(p):
        v = world_to_camera_view(sc, cam, Vector(p))
        return Vector((v.x * args.size, v.y * args.size))  # origin bottom-left, y up

    apply_direction(rotation_offset)
    aim()
    # calibrate: tile diamond (corners of centred 1x1 at z=0) = tile_px wide
    for _ in range(3):
        east = proj_px((-0.5, 0.5, 0))
        west = proj_px((0.5, -0.5, 0))
        width_px = east.x - west.x
        cam_data.ortho_scale *= width_px / args.tile_px
        bpy.context.view_layer.update()
    print(f"[cam] ortho_scale={cam_data.ortho_scale:.4f} "
          f"tile diamond measured={width_px:.2f}px (target {args.tile_px}px)")

    # centre the footprint-box (W x D x H) vertically once, for ALL renders
    for _ in range(2):
        aim()
        pts = [proj_px((x, y, z)) for x in (-fw/2, fw/2) for y in (-fd/2, fd/2) for z in (0, height_world)]
        ys = [p.y for p in pts]; xs = [p.x for p in pts]
        z_px = proj_px((0, 0, 1)).y - proj_px((0, 0, 0)).y
        if abs(z_px) < 1e-6:
            break
        target.z += ((min(ys) + max(ys)) / 2 - args.size / 2) / z_px
    pts = [proj_px((x, y, z)) for x in (-fw/2, fw/2) for y in (-fd/2, fd/2) for z in (0, height_world)]
    bw = max(p.x for p in pts) - min(p.x for p in pts)
    bh = max(p.y for p in pts) - min(p.y for p in pts)
    if bw > args.size - 8 or bh > args.size - 8:
        print(f"[cam] WARNING footprint box {bw:.0f}x{bh:.0f}px near/over {args.size}px canvas; "
              f"increase --size (tile-px is held constant, pivot stays correct)")
    print(f"[cam] footprint box on canvas {bw:.1f}x{bh:.1f}px, target={tuple(round(v,3) for v in target)}")

    # axis vectors in px (bottom-left origin) from pivot, for Unity mapping
    o_px = proj_px((0, 0, 0))
    axis_px = {
        "blender_+X": [round(proj_px((1, 0, 0)).x - o_px.x, 3), round(proj_px((1, 0, 0)).y - o_px.y, 3)],
        "blender_+Y": [round(proj_px((0, 1, 0)).x - o_px.x, 3), round(proj_px((0, 1, 0)).y - o_px.y, 3)],
        "blender_+Z": [round(proj_px((0, 0, 1)).x - o_px.x, 3), round(proj_px((0, 0, 1)).y - o_px.y, 3)],
    }
    print(f"[cam] axes px/unit {axis_px}")

    setup_freestyle(args.line_thickness)

    # --- capture original materials BEFORE toon rebuild -----------------------
    mat_infos, any_texture = capture_materials()

    # --- optional tile guide (OFF by default): footprint plane at the base.
    # Added AFTER capture so the toon rebuild never touches it; it becomes
    # part of the PNG (alpha includes the guide diamond) -- alignment check only.
    if getattr(args, "tile_guide", False):
        bpy.ops.mesh.primitive_plane_add(size=1.0, location=(0, 0, 0.001))
        guide = bpy.context.active_object
        guide.name = "ISO_tile_guide"
        # slight overhang so the guide rim stays visible even when the model
        # exactly fills the footprint (otherwise the model hides it entirely)
        guide.scale = (fw + 0.04, fd + 0.04, 1.0)
        bpy.context.view_layer.update()
        guide.data.materials.append(
            make_principled("iso_tile_guide", (0.95, 0.15, 0.75, 1.0)))
        print(f"[guide] tile guide on: {fw}x{fd} plane at z=0.001 (magenta)")

    # --- render settings shared ----------------------------------------------
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.image_settings.color_depth = "8"
    try:
        sc.view_settings.view_transform = "Standard"
        sc.view_settings.look = "None"
    except Exception as e:
        print(f"[render] view_transform Standard unavailable ({e}); keeping default")
    # Flat sprite colours must stay exact; Blender >= 5.2 has no
    # dither_intensity property any more, so only set it where it exists.
    if hasattr(sc.view_settings, "dither_intensity"):
        try:
            sc.view_settings.dither_intensity = 0.0
        except Exception:
            pass

    styles = ["flat", "toon"] if args.style == "both" else [args.style]
    results = []

    def alpha_bbox(path):
        """(min_x, min_y_from_top, w, h) of alpha>0 region, or None."""
        try:
            import numpy as np
            img = bpy.data.images.load(path)
            a = np.array(img.pixels[:], dtype=np.float32).reshape(args.size, args.size, 4)[:, :, 3]
            bpy.data.images.remove(img)
            ys, xs = np.where(a > 0.0)
            if len(xs) == 0:
                return None
            x0, x1, yb0, yb1 = int(xs.min()), int(xs.max()), int(ys.min()), int(ys.max())
            return {"min_x": x0, "min_y_from_top": args.size - 1 - yb1,
                    "width": x1 - x0 + 1, "height": yb1 - yb0 + 1}
        except Exception as e:
            print(f"[render] alpha bbox failed {path}: {e}")
            return None

    for style in styles:  # flat first: toon rebuild destroys Principled links
        outline = (style == "toon") if args.outline_mode == "auto" else (args.outline_mode == "on")
        if style == "flat":
            sc.render.engine = "BLENDER_WORKBENCH"
            sh = sc.display.shading
            sh.type = "SOLID"
            sh.light = "FLAT"
            solid = getattr(args, "solid_color", None)
            tint_mats = getattr(args, "tint_materials", None) or {}
            if solid is not None:  # flat honours solid override via diffuse colour
                sh.color_type = "MATERIAL"
                for info in mat_infos:
                    try:
                        info["mat"].diffuse_color = tuple(solid) + (1.0,)
                    except Exception:
                        pass
            elif tint_mats:  # per-material replacement, same rule as toon
                sh.color_type = "MATERIAL"
                for info in mat_infos:
                    col = match_tint_material(info["mat"].name, tint_mats)
                    if col is not None:
                        try:
                            info["mat"].diffuse_color = tuple(col) + (1.0,)
                        except Exception:
                            pass
            else:
                # NOTE: --saturation/--tint are toon-only (Workbench ignores node trees)
                sh.color_type = "TEXTURE" if any_texture else "MATERIAL"
            sh.background_type = "THEME"
            try:
                sh.render_aa = "8"
            except Exception:
                pass
        else:
            tint_matched = rebuild_toon_materials(
                mat_infos, args.shadow_factor, args.toon_threshold,
                saturation=getattr(args, "saturation", 1.0),
                tint=getattr(args, "tint", None),
                solid_color=getattr(args, "solid_color", None),
                tint_materials=getattr(args, "tint_materials", None))
            tint_mats = getattr(args, "tint_materials", None) or {}
            if tint_mats:
                print(f"[toon] --tint-material matched materials: {tint_matched}")
                for key in tint_mats:
                    if match_tint_material(key, {m: (1, 1, 1) for m in tint_matched}) is None \
                            and not any(key.lower() in m.lower() or m.lower() == key.lower()
                                        for m in tint_matched):
                        warnings.append(f"tint-material '{key}' matched no material")
                        print(f"[toon] WARNING --tint-material '{key}' matched "
                              f"no material (have: {[i['mat'].name for i in mat_infos]})")
            sc.render.engine = "BLENDER_EEVEE"
            try:
                sc.eevee.taa_render_samples = 32
                sc.eevee.use_shadows = False
            except Exception:
                pass
        set_outline(outline)

        for deg in directions:
            apply_direction(deg + rotation_offset)
            bpy.context.view_layer.update()
            piv = world_to_camera_view(sc, cam, Vector((0, 0, 0)))
            piv_px_bl = [piv.x * args.size, piv.y * args.size]      # from bottom-left
            # single style -> <stem>_000.png ; both styles -> <stem>_toon_000deg.png
            fname = (f"{stem}_{deg:03d}.png" if len(styles) == 1
                     else f"{stem}_{style}_{deg:03d}deg.png")
            fpath = os.path.join(args.output, fname)
            sc.render.filepath = fpath
            t_r = time.time()
            bpy.ops.render.render(write_still=True)
            dt = time.time() - t_r
            corners = {}
            # +X->down-left, +Y->down-right: east=(-X+Y), south=(+X+Y), west=(+X-Y), north=(-X-Y)
            for label, pt in [("east(-X+Y)", (-fw/2, fd/2, 0)), ("south(+X+Y)", (fw/2, fd/2, 0)),
                              ("west(+X-Y)", (fw/2, -fd/2, 0)), ("north(-X-Y)", (-fw/2, -fd/2, 0))]:
                p = proj_px(pt)
                corners[label] = [round(p.x, 2), round(args.size - p.y, 2)]  # from top-left
            rec = {
                "file": fname, "style": style, "outline": bool(outline),
                "direction_deg": deg,
                "rotation_applied_deg": deg + rotation_offset,
                "pivot_px_from_bottom_left": [round(piv_px_bl[0], 2), round(piv_px_bl[1], 2)],
                "pivot_px_from_top_left": [round(piv_px_bl[0], 2), round(args.size - piv_px_bl[1], 2)],
                "pivot_norm_from_bottom_left": [round(piv.x, 6), round(piv.y, 6)],
                "footprint_centre_world": [0, 0, 0],
                "footprint_corners_px_from_top_left": corners,
                "alpha_bbox_px_from_top_left": alpha_bbox(fpath),
                "render_seconds": round(dt, 2),
            }
            results.append(rec)
            print(f"[render] {fname} {dt:.2f}s pivot_tl={rec['pivot_px_from_top_left']} "
                  f"alpha_bbox={rec['alpha_bbox_px_from_top_left']}")

    meta = {
        "input": args.input, "stem": stem,
        "item_id": getattr(args, "item_id", None),
        "options": {
            "saturation": getattr(args, "saturation", 1.0),
            "tint": list(args.tint) if getattr(args, "tint", None) else None,
            "tint_materials": {k: list(v) for k, v in
                               (getattr(args, "tint_materials", None) or {}).items()} or None,
            "solid_color": list(args.solid_color) if getattr(args, "solid_color", None) else None,
            "fit": fit_mode,
            "real_scale": real_scale if fit_mode == "real" else None,
            "keep_largest_component": bool(getattr(args, "keep_largest_component", False)),
            "table_prop": bool(getattr(args, "table_prop", False)),
            "scale_extra": scale_extra,
            "rotation_offset_deg": rotation_offset,
            "tile_guide": bool(getattr(args, "tile_guide", False)),
            "has_texture": bool(any_texture),
        },
        "footprint_tiles_blender_xy": [fw, fd],
        "tile_px_diamond_width": args.tile_px,
        "tile_diamond_px": [args.tile_px, args.tile_px // 2],
        "size_px": [args.size, args.size],
        "camera": {
            "type": "ORTHO", "elevation_deg": ELEVATION_DEG, "azimuth_deg": AZIMUTH_DEG,
            "azimuth_definition": "camera located in +X+Y quadrant looking to origin; "
                                  "rotation 0 = model as imported",
            "ortho_scale_blender_units": round(cam_data.ortho_scale, 6),
            "axis_vectors_px_per_unit_from_pivot_bottomleft_origin": axis_px,
            "note": "Blender +X -> down-left, +Y -> down-right on screen. Unity Grid "
                    "Isometric draws grid +X down-right / +Y down-left: swap axis labels "
                    "(Blender+Y = Unity grid X, Blender+X = Unity grid Y).",
        },
        "normalization": {
            "fit": fit_mode,
            "real_scale": real_scale if fit_mode == "real" else None,
            "footprint_overflow": bool(footprint_overflow),
            "warnings": warnings,
            "kept_component": kept_component,
            "removed_component": removed_component,
            "original_bbox_size": [round(v, 6) for v in size],
            "original_bbox_min": [round(v, 6) for v in mn],
            "scale": round(scale, 6),
            "effective_scale": round(scale * scale_extra, 6),
            "scale_extra": scale_extra,
            "normalized_size_tiles": [round(size.x * scale * scale_extra, 4),
                                     round(size.y * scale * scale_extra, 4),
                                     round(size.z * scale * scale_extra, 4)],
            "base_z": 0, "centred_xy": True,
        },
        "unity": {
            "suggested_ppu_if_grid_cellsize_is_1_by_0p5": args.tile_px,
            "pivot_rule": "Set Sprite pivot to pivot_norm_from_bottom_left (per file), or "
                          "place the sprite GameObject at the iso world position of the "
                          "footprint centre with pivot at that pixel. Pivot pixel = "
                          "projection of world (0,0,0) = footprint centre at ground level.",
            "sorting": "Order sprites by grid (x+y) (south/front cells have larger x+y "
                       "and must draw on top): e.g. SpriteRenderer sortingOrder = "
                       "(gridX+gridY)*10 (sign flips if your axis mapping is mirrored -- "
                       "verify visually), characters between objects use "
                       "their own cell; or enable a 2D sort axis matching the tilemap. "
                       "Tall sprites overlap neighbour cells to the north/east on screen, "
                       "so order must come from the footprint cell, NOT the sprite centre.",
        },
        "styles_rendered": styles,
        "files": results,
        "total_seconds": round(time.time() - t0, 2),
    }
    json_path = os.path.join(args.output, f"{stem}_iso.json")
    with open(json_path, "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=2, ensure_ascii=False)
    print(f"[done] wrote {json_path} in {time.time()-t0:.1f}s total")
    meta["_json_path"] = json_path
    return meta


# ------------------------------------------------------------------------- batch
def _first(d, keys, default=None):
    for k in keys:
        if isinstance(d, dict) and d.get(k) is not None:
            return d[k]
    return default


# manifest key -> config attribute (aliases accepted)
_MANIFEST_KEYS = {
    "footprint": ("footprint",),
    "size": ("size",),
    "tile_px": ("tile_px", "tilePx", "tile-px"),
    "style": ("style",),
    "saturation": ("saturation",),
    "scale": ("scale", "scale_extra", "scaleExtra"),
    "rotation_offset": ("rotation_offset_deg", "rotation_offset", "rotation_deg", "rotation"),
    "tint": ("tint", "color", "color_override", "colour"),
    "tint_materials": ("tint_materials", "tint_material", "tintMaterials"),
    "fit": ("fit", "fit_mode", "fitMode"),
    "real_scale": ("real_scale", "realScale"),
    "keep_largest_component": ("keep_largest_component", "keepLargestComponent"),
    "table_prop": ("table_prop", "tableProp", "is_table_prop"),
    "solid_color": ("solid_color", "solidColor"),
    "tile_guide": ("tile_guide", "tileGuide", "guide"),
    "output_name": ("output_name", "outputName", "output"),
    "directions": ("directions",),
    "shadow_factor": ("shadow_factor", "shadowFactor"),
    "toon_threshold": ("toon_threshold", "toonThreshold"),
    "sun_energy": ("sun_energy", "sunEnergy"),
    "line_thickness": ("line_thickness", "lineThickness"),
    "outline_mode": ("outline_mode", "outlineMode"),
}


def _apply_manifest_layer(cfg, layer):
    """Apply manifest defaults/item fields onto cfg (item wins: call in order)."""
    if not isinstance(layer, dict):
        return cfg
    for attr, keys in _MANIFEST_KEYS.items():
        val = _first(layer, keys)
        if val is None:
            continue
        if attr in ("tint", "solid_color"):
            val = parse_color(val, attr)
        elif attr == "tint_materials":
            val = parse_tint_materials(val, attr)
        elif attr == "fit":
            val = str(val).lower()
            if val not in ("footprint", "real"):
                raise ValueError(f"manifest fit must be 'footprint' or 'real', got {val!r}")
        elif attr == "real_scale":
            val = float(val)
            if not val > 0:
                raise ValueError(f"manifest real_scale must be > 0, got {val!r}")
        elif attr in ("tile_guide", "keep_largest_component", "table_prop"):
            val = bool(val)
        elif attr == "directions" and isinstance(val, str):
            val = [int(x) for x in val.split(",") if x.strip() != ""]
        setattr(cfg, attr, val)
    return cfg


def load_batch(path):
    """Return (manifest_dir, defaults_dict, items_list, manifest_output_or_None)."""
    manifest_path = os.path.abspath(path)
    with open(manifest_path, encoding="utf-8") as f:
        data = json.load(f)
    mdir = os.path.dirname(manifest_path)
    if isinstance(data, list):
        return mdir, {}, data, None
    if isinstance(data, dict):
        return (mdir, data.get("defaults") or {}, data.get("items") or [],
                data.get("output"))
    raise SystemExit(f"batch manifest must be a list or an object with 'items': {path}")


def run_batch(args):
    manifest_path = os.path.abspath(args.batch)
    mdir, defaults, items, manifest_output = load_batch(manifest_path)
    root = args.output or manifest_output
    if not root:
        raise SystemExit("--batch requires --output or an 'output' field in the manifest")
    if not os.path.isabs(root):
        root = os.path.join(mdir, root)
    root = os.path.abspath(root)
    os.makedirs(root, exist_ok=True)
    resolve_cli_defaults(args)  # CLI layer (explicit values only; None -> builtin)
    print(f"[batch] manifest={manifest_path} items={len(items)} output={root}")

    summary = {"manifest": manifest_path, "output_root": root, "items": []}
    ok = fail = 0
    for idx, item in enumerate(items):
        t_item = time.time()
        if not isinstance(item, dict):
            summary["items"].append({"index": idx, "id": None, "status": "FAILED",
                                     "error": f"item is not an object: {item!r}"})
            fail += 1
            continue
        item_id = _sanitise_id(_first(item, ("id", "name"), f"item{idx}"))
        raw_input = _first(item, ("input", "path", "file", "model"))
        cfg = argparse.Namespace(**vars(args))  # CLI layer first
        cfg.input = raw_input
        try:
            _apply_manifest_layer(cfg, defaults)
            _apply_manifest_layer(cfg, item)
            cfg.item_id = item_id
            cfg.output_name = (_sanitise_id(cfg.output_name)
                               if getattr(cfg, "output_name", None) else None)
            cfg.output = os.path.join(root, item_id)
            cfg.input = raw_input
            if not raw_input:
                raise ValueError("missing 'input' path")
            if not str(raw_input).startswith("builtin:"):
                cand = raw_input if os.path.isabs(raw_input) else os.path.join(mdir, raw_input)
                cfg.input = os.path.normpath(cand)
                if not os.path.exists(cfg.input):
                    raise FileNotFoundError(f"input not found: {cfg.input}")
            print(f"[batch] ({idx + 1}/{len(items)}) id={item_id} input={cfg.input} "
                  f"footprint={cfg.footprint} fit={getattr(cfg, 'fit', 'footprint')} "
                  f"style={cfg.style}")
            meta = render_one(cfg)
            files = [f["file"] for f in meta["files"]]
            summary["items"].append({
                "index": idx, "id": item_id, "status": "OK", "input": cfg.input,
                "footprint": cfg.footprint,
                "fit": meta.get("options", {}).get("fit"),
                "real_scale": meta.get("options", {}).get("real_scale"),
                "footprint_overflow": meta.get("normalization", {}).get("footprint_overflow"),
                "warnings": meta.get("normalization", {}).get("warnings"),
                "style": cfg.style,
                "output_dir": cfg.output, "files": files,
                "json": meta.get("_json_path"),
                "seconds": round(time.time() - t_item, 2)})
            ok += 1
            print(f"[batch] OK {item_id} ({len(files)} files, {time.time() - t_item:.1f}s)")
        except (Exception, SystemExit) as e:  # SystemExit: import/bbox helpers raise it
            err = f"{type(e).__name__}: {e}"
            traceback.print_exc()
            summary["items"].append({
                "index": idx, "id": item_id, "status": "FAILED", "input": cfg.input,
                "error": err, "seconds": round(time.time() - t_item, 2)})
            fail += 1
            print(f"[batch] FAILED {item_id}: {err} -- continuing")

    summary["ok"] = ok
    summary["failed"] = fail
    summary_path = os.path.join(root, "batch_summary.json")
    with open(summary_path, "w", encoding="utf-8") as f:
        json.dump(summary, f, indent=2, ensure_ascii=False)
    print(f"[batch] SUMMARY ok={ok} failed={fail} total={len(items)} -> {summary_path}")
    for it in summary["items"]:
        line = f"  [{it['status']}] {it.get('id')} ({it.get('seconds', 0):.1f}s)"
        if it["status"] == "OK":
            line += f" files={len(it.get('files', []))}"
        else:
            line += f" error={it.get('error')}"
        print(line)
    return summary


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    args = parse_args(argv)
    if args.batch and args.input:
        raise SystemExit("--batch and --input are mutually exclusive")
    if args.batch:
        run_batch(args)
        return
    if not args.input:
        raise SystemExit("--input is required (or use --batch manifest.json)")
    if not args.output:
        raise SystemExit("--output is required in single mode")
    resolve_cli_defaults(args)
    render_one(args)


if __name__ == "__main__":
    main()
