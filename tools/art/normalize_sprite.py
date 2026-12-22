#!/usr/bin/env python3
"""Normalize raw single-object sprites onto the House Edge isometric grid (M12).

Usage:
    python -I tools/art/normalize_sprite.py --in <folder|zip> --manifest objects.json --out <dir>

Each raw PNG (flat #E6E6E6, flat green or transparent background, ONE object)
is keyed out, cropped to its alpha bbox, scaled so its base sits on the
footprint diamond of its W x D cells, placed on a fixed canvas with the pivot
on the ground anchor of the footprint (PPU 128) and written together with
`normalized_manifest.json`, `pivots.json`, `report.json` and
`contact_sheet.png`. Files that break a quality rule are NOT written to the
output; a copy plus the reasons go to `<out>/rejected/` and the exit code is 1.
`--report-md <path.md>` also writes a Markdown gate report, one row per file.

GEOMETRY (see NORMALIZE_README.md for the derivation)
    cell diamond = 128 x 64 px (PPU 128); footprint W x D diamond
    = (W+D)*64 px wide, (W+D)*32 px tall, anchor = its centre.
    floor_object: object base bottom row sits `pivot_depth` * (W+D)*16 px
    BELOW the anchor; width <= 0.80 * diamond width; height capped by class.
    wall_object: width <= 0.90 * W*64 px; pivot = bbox centre.

!! The footprint boxes (width fill, height caps) and the pivot depth (0.75)
!! are DEFAULTS PENDING ART DIRECTOR APPROVAL. They are listed in the console
!! output, report.json and normalized_manifest.json ("approval").

Requires Python 3.11+, Pillow, numpy. Reuses key_out_bg / flood_from_edges /
alpha_bbox / safe_extract / load_font from process_delivery.py (imported,
that file is not modified).
"""
from __future__ import annotations

import argparse
import importlib.util
import json
import math
import re
import shutil
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

_HERE = Path(__file__).resolve().parent


def _load_pd():
    spec = importlib.util.spec_from_file_location(
        "process_delivery_for_normalize", _HERE / "process_delivery.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


pd = _load_pd()

PPU = 128
CELL_W_PX = 128            # one cell diamond width (px)
CELL_H_PX = 64             # one cell diamond height (px)
PENDING_STATUS = "PENDING_ART_DIRECTOR_APPROVAL"
CATEGORIES = ("floor_object", "wall_object")
HEIGHT_CLASSES = ("auto", "low", "tall")

# Every value here is a default awaiting Art Director approval (README s.4).
DEFAULT_RULES = {
    "canvas": 512,                  # square output canvas (matches existing itm_* 512x512)
    "bottom_margin_px": 64,         # floor objects: gap between base row and canvas bottom
    "pivot_depth": 0.75,            # base row depth below anchor, fraction of (W+D)*16 px
    "floor_width_fill": 0.80,       # max bbox width / footprint diamond width
    "floor_low_height_wu_per_cell": 0.35,   # low cap = 0.35 * (W+D) wu
    "floor_tall_height_wu_base": 1.20,      # tall cap = 1.20 + 0.20*(W+D-2) wu
    "floor_tall_height_wu_step": 0.20,
    "tall_aspect": 1.30,            # auto class: bbox h/w >= this -> tall
    "wall_width_fill": 0.90,        # max bbox width / (W*64 px)
    "wall_height_wu": 0.70,         # wall object height cap
    "min_source_side": 512,         # reject smaller source images
    "max_upscale": 2.0,             # reject if the object must be enlarged more than this
    "min_coverage": 0.001,          # object / image area below this -> nothing found
    "max_coverage": 0.95,           # bbox / image area above this -> bg not cleared
    "multi_ratio": 0.08,            # 2nd component >= this * largest -> multiple objects
    "speck_ratio": 0.002,           # components below this * largest are deleted as dust
    "bg_flat_fraction": 0.70,       # share of edge strip pixels within tol of the median
    "halo_tol": 60,                 # ring colour this close to bg counts as halo
    "halo_fail": 0.50,
    "halo_warn": 0.30,
    "translucent_fail": 0.15,       # interior semi-transparent share
    "legacy_code_scale": {"1x1": 1.0, "2x2": 1.38, "wide": 1.70},
}

OBJECT_KEYS = {"footprint", "category", "pivot_depth", "height_class",
               "max_width_wu", "max_height_wu", "allow_multi", "allow_translucent"}
DEFAULTS_KEYS = {"category", "pivot_depth", "height_class", "name_pattern"}
TOP_KEYS = {"schema", "approval_status", "defaults", "objects"}


class ManifestError(ValueError):
    pass


class RuleError(ValueError):
    pass


def parse_rules(items) -> dict:
    """['KEY=VALUE', ...] -> {key: number}; only the numeric keys of DEFAULT_RULES are accepted.

    bg_flat_fraction is refused: detect_background reads it from DEFAULT_RULES, an override would do nothing."""
    allowed = sorted(k for k, v in DEFAULT_RULES.items()
                     if isinstance(v, (int, float)) and k != "bg_flat_fraction")
    out = {}
    for item in items or []:
        key, sep, text = item.partition("=")
        key = key.strip()
        if not sep or key not in allowed:
            raise RuleError(f"gecersiz kural '{item}' (bicim KEY=VALUE; izinli: {', '.join(allowed)})")
        if key in out:
            raise RuleError(f"'{key}' birden fazla verildi")
        kind = type(DEFAULT_RULES[key])
        try:
            value = kind(text)
        except ValueError:
            raise RuleError(f"{key}: {'tamsayi' if kind is int else 'sayi'} bekleniyor, gelen '{text}'")
        zero_ok = key in ("pivot_depth", "bottom_margin_px")
        if not math.isfinite(value) or value < 0 or (value == 0 and not zero_ok):
            raise RuleError(f"{key}: {'0 ya da pozitif' if zero_ok else 'pozitif'} sonlu sayi olmali, gelen '{text}'")
        if key == "pivot_depth" and value > 1:
            raise RuleError(f"pivot_depth 0..1 arasinda olmali, gelen '{text}'")
        out[key] = value
    return out


# ----------------------------------------------------------------- manifest

def load_manifest(path_or_dict, ignore_defaults=()) -> dict:
    """Validate the manifest and return {'defaults': {...}, 'objects': {id: cfg}}.

    Schema (README):
      {"schema": 1, "approval_status": "...", "defaults": {...},
       "objects": {"<id>": {"footprint": [W, D], "category": "floor_object"|"wall_object",
                            "pivot_depth": 0..1, "height_class": "auto|low|tall",
                            "max_width_wu": x, "max_height_wu": x,
                            "allow_multi": bool, "allow_translucent": bool}}}
    `ignore_defaults`: keys of "defaults" overridden by an explicit rule (per-object values still win).
    """
    if isinstance(path_or_dict, dict):
        raw = path_or_dict
    else:
        try:
            raw = json.loads(Path(path_or_dict).read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError) as e:
            raise ManifestError(f"manifest okunamadi: {e}")
    if not isinstance(raw, dict):
        raise ManifestError("manifest bir JSON nesnesi olmali")
    extra = set(raw) - TOP_KEYS
    if extra:
        raise ManifestError(f"bilinmeyen ust duzey anahtar: {sorted(extra)}")
    if raw.get("schema") != 1:
        raise ManifestError("schema = 1 olmali")
    defaults = raw.get("defaults", {})
    if not isinstance(defaults, dict) or set(defaults) - DEFAULTS_KEYS:
        raise ManifestError(f"defaults gecersiz (izinli: {sorted(DEFAULTS_KEYS)})")
    objects = raw.get("objects")
    if not isinstance(objects, dict) or not objects:
        raise ManifestError("objects bos olmayan bir sozluk olmali")
    out = {}
    for oid, cfg in objects.items():
        if not isinstance(cfg, dict):
            raise ManifestError(f"{oid}: nesne girdisi sozluk olmali")
        extra = set(cfg) - OBJECT_KEYS
        if extra:
            raise ManifestError(f"{oid}: bilinmeyen anahtar {sorted(extra)}")
        merged = {k: v for k, v in defaults.items() if k != "name_pattern" and k not in ignore_defaults}
        merged.update(cfg)
        fp = merged.get("footprint")
        if (not isinstance(fp, list) or len(fp) != 2
                or not all(isinstance(v, int) and not isinstance(v, bool) and 1 <= v <= 8 for v in fp)):
            raise ManifestError(f"{oid}: footprint [W, D] 1..8 tamsayi cifti olmali")
        merged.setdefault("category", "floor_object")
        if merged["category"] not in CATEGORIES:
            raise ManifestError(f"{oid}: category {CATEGORIES} icinden olmali")
        merged.setdefault("height_class", "auto")
        if merged["height_class"] not in HEIGHT_CLASSES:
            raise ManifestError(f"{oid}: height_class {HEIGHT_CLASSES} icinden olmali")
        pdp = merged.get("pivot_depth")
        if pdp is not None and not (isinstance(pdp, (int, float)) and not isinstance(pdp, bool)
                                    and 0.0 <= pdp <= 1.0):
            raise ManifestError(f"{oid}: pivot_depth 0..1 arasinda sayi olmali")
        for k in ("max_width_wu", "max_height_wu"):
            v = merged.get(k)
            if v is not None and not (isinstance(v, (int, float)) and not isinstance(v, bool) and v > 0):
                raise ManifestError(f"{oid}: {k} pozitif sayi olmali")
        for k in ("allow_multi", "allow_translucent"):
            if not isinstance(merged.get(k, False), bool):
                raise ManifestError(f"{oid}: {k} bool olmali")
        out[oid] = merged
    pattern = defaults.get("name_pattern")
    if pattern is not None:
        try:
            re.compile(pattern)
        except (re.error, TypeError):
            raise ManifestError("defaults.name_pattern gecerli bir regex olmali")
    return {"defaults": defaults, "objects": out,
            "approval_status": raw.get("approval_status", PENDING_STATUS)}


# ------------------------------------------------------------ small helpers

def _shift_or(m: np.ndarray) -> np.ndarray:
    d = m.copy()
    d[1:, :] |= m[:-1, :]
    d[:-1, :] |= m[1:, :]
    d[:, 1:] |= m[:, :-1]
    d[:, :-1] |= m[:, 1:]
    return d


def dilate(m: np.ndarray, r: int) -> np.ndarray:
    for _ in range(r):
        m = _shift_or(m)
    return m


def _label(mask: np.ndarray):
    """4-connected labels (1..n) of a small boolean mask, areas list."""
    h, w = mask.shape
    labels = np.zeros((h, w), np.int32)
    areas = []
    n = 0
    ys, xs = np.where(mask)
    for sy, sx in zip(ys.tolist(), xs.tolist()):
        if labels[sy, sx]:
            continue
        n += 1
        stack = [(sy, sx)]
        labels[sy, sx] = n
        cnt = 0
        while stack:
            y, x = stack.pop()
            cnt += 1
            for ny, nx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
                if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not labels[ny, nx]:
                    labels[ny, nx] = n
                    stack.append((ny, nx))
        areas.append(cnt)
    return labels, areas


def components(solid: np.ndarray):
    """Component analysis on a pooled+dilated copy of `solid`.

    Returns (areas_sorted_desc_in_pooled_px, keep_mask_full_res).
    Dust (< speck_ratio of the largest) is dropped from keep_mask.
    """
    h, w = solid.shape
    f = max(1, max(h, w) // 256)
    ph, pw = -(-h // f), -(-w // f)
    pad = np.zeros((ph * f, pw * f), bool)
    pad[:h, :w] = solid
    small = pad.reshape(ph, f, pw, f).any(axis=(1, 3))
    merged = dilate(small, 2)
    labels, areas = _label(merged)
    return labels, areas, f


def bbox_of(mask: np.ndarray):
    ys, xs = np.where(mask)
    if len(xs) == 0:
        return None
    return int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())


def reason(code, severity, message):
    return {"code": code, "severity": severity, "message": message}


# ------------------------------------------------------------- bg handling

def detect_background(arr: np.ndarray, forced: str):
    """Return (mode, bg_rgb|None, reasons). mode: transparent|e6e6e6|green|flat."""
    h, w, _ = arr.shape
    b = max(2, int(min(h, w) * 0.01))
    alpha = arr[..., 3]
    a_strips = np.concatenate([alpha[:b].ravel(), alpha[-b:].ravel(),
                               alpha[:, :b].ravel(), alpha[:, -b:].ravel()])
    transparent_frac = float((a_strips < 10).mean())
    if forced == "transparent" or (forced == "auto" and transparent_frac >= 0.9):
        if transparent_frac < 0.5:
            return "transparent", None, [reason(
                "bg_mismatch", "FAIL",
                "--bg transparent verildi ama goruntu kenarlari seffaf degil")]
        return "transparent", None, []
    rgb = arr[..., :3].astype(np.int16)
    strips = np.concatenate([rgb[:b].reshape(-1, 3), rgb[-b:].reshape(-1, 3),
                             rgb[:, :b].reshape(-1, 3), rgb[:, -b:].reshape(-1, 3)])
    med = np.median(strips, axis=0)
    flat_frac = float((np.abs(strips - med).max(axis=1) <= 28).mean())
    if flat_frac < DEFAULT_RULES["bg_flat_fraction"]:
        return "flat", med, [reason(
            "bg_not_flat", "FAIL",
            f"arka plan duz renk degil: kenar seridinin yalniz %{flat_frac * 100:.0f}'i medyana yakin "
            f"(gradyan/doku ya da cok fazla nesne kenarda); temizleme guvenilmez")]
    r, g, bl = (float(v) for v in med)
    is_e6 = max(abs(r - 230), abs(g - 230), abs(bl - 230)) <= 20
    is_green = g > r + 60 and g > bl + 60
    mode = "e6e6e6" if is_e6 else "green" if is_green else "flat"
    if forced not in ("auto", mode) and forced != "transparent":
        return mode, med, [reason(
            "bg_mismatch", "FAIL",
            f"--bg {forced} verildi ama kenar medyani RGB({int(r)},{int(g)},{int(bl)}) "
            f"= '{mode}' arka plan")]
    return mode, med, []


def ring_masks(solid: np.ndarray):
    outer = ~solid
    near1 = dilate(outer, 2)
    ring = solid & near1                      # solid pixels within 2px of the outside
    near_deep = dilate(outer, 8)
    near_mid = dilate(outer, 3)
    inner = solid & near_deep & ~near_mid     # depth 4..8 px
    return ring, inner


# -------------------------------------------------------------- core logic

def code_scale_for(footprint, mode: str, rules) -> float:
    if mode != "legacy":
        return 1.0
    w, d = footprint
    t = rules["legacy_code_scale"]
    if (w, d) == (1, 1):
        return t["1x1"]
    if (w, d) == (2, 2):
        return t["2x2"]
    if sorted((w, d)) == [1, 2]:
        return t["wide"]
    return 1.0


def diamond_geometry(footprint):
    w, d = footprint
    return {"width_px": (w + d) * CELL_W_PX // 2, "height_px": (w + d) * CELL_H_PX // 2,
            "half_to_bottom_px": (w + d) * 16}


def compute_caps(cfg, rules, bbox_wh, code_scale):
    """Return (w_cap_px, h_cap_px, height_class, formula text)."""
    w, d = cfg["footprint"]
    bw, bh = bbox_wh
    if cfg["category"] == "wall_object":
        w_cap = w * 64 * rules["wall_width_fill"]
        h_cap = rules["wall_height_wu"] * PPU
        cls = "wall"
        formula = (f"wall: w_cap = W*64*{rules['wall_width_fill']} ; "
                   f"h_cap = {rules['wall_height_wu']} wu * {PPU}")
    else:
        dia = diamond_geometry(cfg["footprint"])
        cls = cfg.get("height_class", "auto")
        if cls == "auto":
            cls = "tall" if bh / max(1, bw) >= rules["tall_aspect"] else "low"
        w_cap = dia["width_px"] * rules["floor_width_fill"]
        if cls == "tall":
            h_wu = rules["floor_tall_height_wu_base"] + rules["floor_tall_height_wu_step"] * (w + d - 2)
        else:
            h_wu = rules["floor_low_height_wu_per_cell"] * (w + d)
        h_cap = h_wu * PPU
        formula = (f"floor: w_cap = (W+D)*64*{rules['floor_width_fill']} ; "
                   f"h_cap({cls}) = {h_wu:.2f} wu * {PPU}")
    if cfg.get("max_width_wu"):
        w_cap = cfg["max_width_wu"] * PPU
    if cfg.get("max_height_wu"):
        h_cap = cfg["max_height_wu"] * PPU
    return w_cap / code_scale, h_cap / code_scale, cls, formula


def process_image(im: Image.Image, cfg, rules, bg_forced="auto", code_scale_mode="none",
                  stem=""):
    """Return (normalized RGBA image | None, info dict, reasons list)."""
    reasons = []
    info = {"source_size": list(im.size)}
    rgba = np.array(im.convert("RGBA"))
    h, w = rgba.shape[:2]

    if min(w, h) < rules["min_source_side"]:
        reasons.append(reason(
            "source_too_small", "FAIL",
            f"kaynak cozunurluk cok dusuk: {w}x{h}, en az {rules['min_source_side']} px kisa kenar gerekli"))

    mode, bg, bg_reasons = detect_background(rgba, bg_forced)
    reasons += bg_reasons
    info["bg_mode"] = mode
    if any(r["severity"] == "FAIL" and r["code"] in ("bg_not_flat", "bg_mismatch") for r in reasons):
        return None, info, reasons

    if mode == "transparent":
        keyed = rgba.copy()
    else:
        keyed = np.array(pd.key_out_bg(Image.fromarray(rgba[..., :3], "RGB")))
    alpha = keyed[..., 3]
    solid = alpha >= 128

    # --- border contact / bg not cleared / empty
    m = max(2, int(min(h, w) * 0.005))
    border = np.zeros((h, w), bool)
    border[:m, :] = border[-m:, :] = border[:, :m] = border[:, -m:] = True
    touch = int((solid & border).sum())
    touch_frac = touch / max(1, int(border.sum()))
    bb = bbox_of(solid)
    if bb is None or solid.mean() < rules["min_coverage"]:
        reasons.append(reason("empty", "FAIL", "nesne bulunamadi (anahtarlama sonrasi neredeyse hic opak piksel yok)"))
        return None, info, reasons
    cover = (bb[2] - bb[0] + 1) * (bb[3] - bb[1] + 1) / float(h * w)
    if touch_frac > 0.5 or cover > rules["max_coverage"]:
        reasons.append(reason(
            "bg_not_cleared", "FAIL",
            f"arka plan temizlenemedi: kenar seridinin %{touch_frac * 100:.0f}'i opak, "
            f"bbox kapsama %{cover * 100:.0f}"))
        return None, info, reasons
    if touch >= 3:
        reasons.append(reason(
            "cut_off", "FAIL",
            f"nesne kesik / goruntu kenarina degiyor ({touch} opak kenar pikseli); "
            f"nesne tamamen karede olmali"))

    # --- components (multi-object / dust)
    labels, areas, f = components(solid)
    order = sorted(range(len(areas)), key=lambda i: -areas[i])
    big = areas[order[0]]
    keep = {order[0] + 1}
    small_parts = 0
    multi = 0
    for i in order[1:]:
        ratio = areas[i] / big
        if ratio >= rules["multi_ratio"]:
            multi += 1
            keep.add(i + 1)
        elif ratio >= rules["speck_ratio"]:
            small_parts += 1
            keep.add(i + 1)
    if multi and not cfg.get("allow_multi", False):
        reasons.append(reason(
            "multiple_objects", "FAIL",
            f"birden fazla ayrik nesne var (ana nesne + {multi} buyuk parca); "
            f"tek nesne beklenir (bilincli ise manifestte allow_multi: true)"))
    if small_parts:
        reasons.append(reason("small_parts", "WARN",
                              f"{small_parts} kucuk ayrik parca var (bbox'a dahil edildi)"))
    keep_small = np.isin(labels, list(keep))
    keep_full = np.repeat(np.repeat(keep_small, f, axis=0), f, axis=1)[:h, :w]
    # kept components were dilated on the pooled grid; limit to real pixels near solid
    solid = solid & keep_full
    bb = bbox_of(solid)
    bx0, by0, bx1, by1 = bb
    bw, bh = bx1 - bx0 + 1, by1 - by0 + 1
    info["source_bbox"] = [bx0, by0, bx1, by1]

    # --- edge quality: halo
    ring, inner = ring_masks(solid)
    rgb = keyed[..., :3].astype(np.int16)
    if bg is not None and ring.any() and inner.any():
        dist = np.abs(rgb - bg.astype(np.int16)).max(axis=2)
        rb = float((dist[ring] <= rules["halo_tol"]).mean())
        ib = float((dist[inner] <= rules["halo_tol"]).mean())
        info["halo"] = {"ring_bgclose": round(rb, 3), "inner_bgclose": round(ib, 3)}
        diff = rb - ib
        if rb >= rules["halo_fail"] and diff >= 0.35:
            reasons.append(reason(
                "halo", "FAIL",
                f"alfa kenari kirli (halo): kenar halkasinin %{rb * 100:.0f}'i arka plan rengine yakin "
                f"(nesne ici %{ib * 100:.0f}); acik/arka plan renkli bir cerceve var"))
        elif rb >= rules["halo_warn"] and diff >= 0.20:
            reasons.append(reason(
                "halo", "WARN",
                f"hafif halo suphesi: kenar halkasinin %{rb * 100:.0f}'i arka plan rengine yakin"))

    # --- translucency (interior semi-transparent pixels)
    partial = (alpha >= 32) & (alpha < 224) & keep_full
    interior_partial = partial & ~dilate(alpha < 32, 5)
    denom = max(1, int((alpha >= 32).sum()))
    tr = float(interior_partial.sum()) / denom
    info["translucent_ratio"] = round(tr, 4)
    allow_tr = bool(cfg.get("allow_translucent", False))
    if tr > rules["translucent_fail"] and not allow_tr:
        reasons.append(reason(
            "translucent", "FAIL",
            f"ic bolgede yari saydam piksel orani %{tr * 100:.0f}: pisirilmis golge ya da cam olabilir "
            f"(bilincli ise manifestte allow_translucent: true)"))

    # --- baked ground shadow suspicion (WARN)
    rows = max(2, int(bh * 0.20))
    zone = solid[by1 - rows + 1:by1 + 1, bx0:bx1 + 1]
    zrgb = rgb[by1 - rows + 1:by1 + 1, bx0:bx1 + 1]
    if zone.any():
        px = zrgb[zone]
        spread = px.max(axis=1) - px.min(axis=1)
        luma = px.mean(axis=1)
        soft_grey = (spread < 12) & (luma > 90) & (luma < 215)
        if float(soft_grey.mean()) > 0.5:
            reasons.append(reason(
                "shadow_suspect", "WARN",
                "taban satirlarinda yumusak gri bolge baskin: pisirilmis yer golgesi olabilir"))

    # --- despill (green) and alpha clean-up
    out_rgb = rgb.copy()
    despilled = 0
    if mode == "green":
        near = dilate(~solid, 3) & (keyed[..., 3] > 0) | (solid & dilate(~solid, 3))
        mx = np.maximum(out_rgb[..., 0], out_rgb[..., 2])
        spill = near & (out_rgb[..., 1] > mx)
        despilled = int(spill.sum())
        out_rgb[..., 1] = np.where(spill, mx, out_rgb[..., 1])
    info["despilled_px"] = despilled
    if allow_tr:
        out_alpha = np.where(dilate(solid, 1) & keep_full, alpha, 0).astype(np.uint8)
    else:
        out_alpha = np.where(solid, 255, 0).astype(np.uint8)
    cleaned = np.dstack([np.clip(out_rgb, 0, 255).astype(np.uint8), out_alpha])
    crop = Image.fromarray(cleaned[by0:by1 + 1, bx0:bx1 + 1], "RGBA")

    # --- scaling
    fp = tuple(cfg["footprint"])
    cs = code_scale_for(fp, code_scale_mode, rules)
    w_cap, h_cap, hclass, formula = compute_caps(cfg, rules, (bw, bh), cs)
    scale = min(w_cap / bw, h_cap / bh)
    out_w, out_h = max(1, round(bw * scale)), max(1, round(bh * scale))
    info.update({"scale": round(scale, 6), "code_scale": cs, "height_class": hclass,
                 "caps_px": [round(w_cap, 2), round(h_cap, 2)], "cap_formula": formula,
                 "footprint": list(fp), "category": cfg["category"]})
    if scale > rules["max_upscale"]:
        reasons.append(reason(
            "extreme_scale", "FAIL",
            f"ayak izine gore asiri olcek: nesne {bw}x{bh} px, hedef {out_w}x{out_h} px "
            f"(x{scale:.2f} buyutme > x{rules['max_upscale']}); kaynak ayak izi icin cok kucuk"))
    other = min(bw * scale / w_cap, bh * scale / h_cap)
    if other < 0.20:
        reasons.append(reason(
            "aspect_mismatch", "WARN",
            f"nesne ayak izi kutusuna gore cok ince/basik (diger eksen kutunun %{other * 100:.0f}'i)"))

    canvas = int(rules["canvas"])
    if out_w > canvas or out_h > canvas - (rules["bottom_margin_px"] if cfg["category"] == "floor_object" else 0):
        reasons.append(reason("canvas_overflow", "FAIL",
                              f"olcekli nesne {out_w}x{out_h} px {canvas} px tuvale sigmiyor"))
    if any(r["severity"] == "FAIL" for r in reasons):
        return None, info, reasons

    sprite = crop.resize((out_w, out_h), Image.LANCZOS)
    x0 = (canvas - out_w) // 2
    if cfg["category"] == "floor_object":
        y0 = canvas - int(rules["bottom_margin_px"]) - out_h
    else:
        y0 = (canvas - out_h) // 2
    out = Image.new("RGBA", (canvas, canvas), (0, 0, 0, 0))
    out.alpha_composite(sprite, (x0, y0))

    ob = pd.alpha_bbox(out, 127)           # alpha >= 128
    ox0, oy0, ox1, oy1 = ob
    info["output_bbox"] = [ox0, oy0, ox1, oy1]
    info["output_size"] = [canvas, canvas]
    if cfg["category"] == "floor_object":
        depth_frac = cfg.get("pivot_depth")
        depth_frac = rules["pivot_depth"] if depth_frac is None else float(depth_frac)
        dia = diamond_geometry(fp)
        depth_px = depth_frac * dia["half_to_bottom_px"] / cs
        base_edge = oy1 + 1                       # lower edge of the last opaque row (px from top)
        anchor_x = (ox0 + ox1 + 1) / 2.0
        anchor_y = base_edge - depth_px
        info["pivot_depth"] = depth_frac
        info["pivot_depth_px"] = round(depth_px, 4)
    else:
        anchor_x = (ox0 + ox1 + 1) / 2.0
        anchor_y = (oy0 + oy1 + 1) / 2.0
    info["pivot_px_top_left"] = [round(anchor_x, 4), round(anchor_y, 4)]
    info["pivot_normalized"] = [round(anchor_x / canvas, 6), round((canvas - anchor_y) / canvas, 6)]
    info["out_bbox_size"] = [ox1 - ox0 + 1, oy1 - oy0 + 1]
    return out, info, reasons


# ----------------------------------------------------------------- IO / run

def save_png(im: Image.Image, path: Path):
    """Deterministic PNG (no metadata, fixed compression)."""
    path.parent.mkdir(parents=True, exist_ok=True)
    im.save(path, format="PNG", compress_level=6, optimize=False)


def write_json(path: Path, obj):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(obj, indent=2, sort_keys=True, ensure_ascii=False) + "\n",
                    encoding="utf-8", newline="\n")


def merge_pivots(existing_path: Path | None, new: dict) -> dict:
    """Non-destructive merge: existing ids untouched unless re-normalized."""
    merged = {}
    if existing_path is not None and Path(existing_path).is_file():
        merged = json.loads(Path(existing_path).read_text(encoding="utf-8"))
    merged.update(new)
    return merged


def collect_inputs(in_path: Path, tmp: Path):
    if in_path.is_file() and in_path.suffix.lower() == ".zip":
        pd.safe_extract(in_path, tmp)
        in_path = tmp
    if not in_path.is_dir():
        raise FileNotFoundError(f"girdi klasoru/zip bulunamadi: {in_path}")
    files = sorted((p for p in in_path.iterdir()
                    if p.is_file() and p.suffix.lower() in pd.IMAGE_EXTS), key=lambda p: p.name)
    return files


def approval_block(rules):
    keys = ["floor_width_fill", "floor_low_height_wu_per_cell", "floor_tall_height_wu_base",
            "floor_tall_height_wu_step", "wall_width_fill", "wall_height_wu", "pivot_depth",
            "bottom_margin_px", "canvas"]
    return {"status": PENDING_STATUS,
            "note": "Ayak izi kutulari ve pivot derinligi (%75) Art Director onayi bekleyen varsayilanlardir.",
            "pending_defaults": {k: rules[k] for k in keys}}


def _md_text(text) -> str:
    """Escape free text (reasons) so it stays inside one table cell."""
    return re.sub(r"([\\`*_|<\[\]])", r"\\\1", " ".join(str(text).split()))


def _md_code(name) -> str:
    """File name or id as inline code; safe inside a table cell."""
    return "`" + str(name).replace("`", "'").replace("|", "\\|") + "`"


def report_markdown(report, objects, source_name) -> str:
    """Quality gate report for docs/qa: counts and rules first, then one row per input file.

    Holds no timestamp and no absolute path: the same input gives the same bytes.
    """
    c = report["counts"]
    approval = report["approval"]
    lines = [
        "# Sanat kalite kapısı raporu",
        "",
        "`tools/art/normalize_sprite.py --report-md` üretir; elle düzenleme.",
        "",
        f"- **Girdi:** {_md_code(source_name)}",
        f"- **Sonuç:** {'FAIL' if c['fail'] else 'PASS'} ({c['total']} dosya: "
        f"PASS {c['pass']}, WARN {c['warn']}, FAIL {c['fail']})",
        f"- **Kural onayı:** `{approval['status']}`",
    ]
    if report["manifest_ids_without_file"]:
        lines.append("- **Dosyası olmayan manifest kimlikleri:** "
                     + ", ".join(_md_code(i) for i in report["manifest_ids_without_file"]))
    lines += ["", "## Kural parametreleri", "", "| kural | değer | onay |", "| --- | --- | --- |"]
    for key, value in report["rules"].items():
        if isinstance(value, dict):
            value = ", ".join(f"{k}: {v}" for k, v in value.items())
        pending = "bekliyor" if key in approval["pending_defaults"] else "-"
        lines.append(f"| `{key}` | {value} | {pending} |")
    lines += ["", "## Dosyalar", "",
              "Boyut: geçen dosyada normalize nesnenin, kalan dosyada ham görselin pikseli. "
              "Pivot: 0-1, sol alt köşeden.", "",
              "| dosya | sonuç | boyut | ayak izi | pivot | nedenler |",
              "| --- | --- | --- | --- | --- | --- |"]
    for r in report["results"]:
        failed = r["status"] == "FAIL"
        if not failed:
            size = "{}x{}".format(*r["out_bbox_size"])
        elif "source_size" in r:
            size = "ham {}x{}".format(*r["source_size"])
        else:
            size = "-"
        cfg = objects.get(r["id"])
        footprint = "{}x{}".format(*cfg["footprint"]) if cfg else "-"
        pivot = "-" if failed else "{:.3f}, {:.3f}".format(*r["pivot_normalized"])
        # The "unreadable" message carries the full local path; keep it out of the repo.
        reasons = "<br>".join(
            f"{x['severity']} `{x['code']}`: "
            + _md_text("dosya acilamadi" if x["code"] == "unreadable" else x["message"])
            for x in r["reasons"]) or "-"
        lines.append(f"| {_md_code(r['file'])} | {r['status']} | {size} | {footprint} | {pivot} | {reasons} |")
    return "\n".join(lines) + "\n"


def run(in_path, manifest_path, out_dir, bg="auto", code_scale="none", strict=False,
        check_only=False, merge_pivots_path=None, make_sheet=True, rules=None,
        report_md=None):
    """Run the batch; returns (exit_code, report dict)."""
    overrides = rules or {}
    rules = dict(DEFAULT_RULES, **overrides)
    manifest = load_manifest(manifest_path, ignore_defaults=tuple(overrides))
    objects = manifest["objects"]
    pattern = manifest["defaults"].get("name_pattern")
    out_dir = Path(out_dir)
    rej_dir = out_dir / "rejected"
    entries, results = [], []
    with tempfile.TemporaryDirectory() as td:
        files = collect_inputs(Path(in_path), Path(td))
        if not check_only:
            out_dir.mkdir(parents=True, exist_ok=True)
            if rej_dir.exists():
                shutil.rmtree(rej_dir)
        seen = set()
        for p in files:
            stem = p.stem
            seen.add(stem)
            rs = []
            info = {}
            out_im = None
            before = None
            try:
                with Image.open(p) as src:
                    before = src.convert("RGBA")
            except Exception as e:  # corrupt / unsupported
                rs.append(reason("unreadable", "FAIL", f"dosya acilamadi: {e}"))
            if before is not None:
                if pattern and not re.match(pattern, p.name):
                    rs.append(reason("bad_name", "FAIL",
                                     f"dosya adi sozlesmeye uymuyor: {pattern}"))
                cfg = objects.get(stem)
                if cfg is None:
                    rs.append(reason("not_in_manifest", "FAIL",
                                     f"'{stem}' manifestte yok: ayak izi bilinmiyor"))
                elif not any(r["severity"] == "FAIL" for r in rs):
                    out_im, info, more = process_image(before, cfg, rules, bg, code_scale, stem)
                    rs += more
            if strict:
                for r in rs:
                    if r["severity"] == "WARN":
                        r["severity"] = "FAIL"
                        r["message"] += " (--strict: uyari hata sayildi)"
                if any(r["severity"] == "FAIL" for r in rs):
                    out_im = None
            failed = any(r["severity"] == "FAIL" for r in rs)
            status = "FAIL" if failed else ("WARN" if rs else "PASS")
            res = {"id": stem, "file": p.name, "status": status,
                   "reasons": rs, **info}
            results.append(res)
            entries.append({"stem": stem, "status": status, "before": before,
                            "after": out_im if not failed else None, "info": info,
                            "reasons": rs, "cfg": objects.get(stem)})
            if check_only:
                continue
            if failed:
                rej_dir.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(p, rej_dir / p.name)
                (rej_dir / f"{stem}.reasons.txt").write_text(
                    "\n".join(f"[{r['severity']}] {r['code']}: {r['message']}" for r in rs) + "\n",
                    encoding="utf-8", newline="\n")
            else:
                save_png(out_im, out_dir / f"{stem}.png")

    missing = sorted(set(objects) - seen)
    ok = [r for r in results if r["status"] != "FAIL"]
    pivots = {r["id"]: r["pivot_normalized"] for r in ok}
    normalized = {
        "schema": 1,
        "ppu": PPU,
        "canvas": rules["canvas"],
        "code_scale_mode": code_scale,
        "approval": approval_block(rules),
        "objects": {r["id"]: {
            "file": f"{r['id']}.png",
            "status": r["status"],
            "footprint": r["footprint"],
            "category": r["category"],
            "height_class": r["height_class"],
            "source_size": r["source_size"],
            "source_bbox": r["source_bbox"],
            "scale": r["scale"],
            "code_scale": r["code_scale"],
            "output_size": r["output_size"],
            "output_bbox": r["output_bbox"],
            "pivot_normalized": r["pivot_normalized"],
            "pivot_px_top_left": r["pivot_px_top_left"],
            "pivot_depth": r.get("pivot_depth"),
        } for r in ok},
    }
    report = {
        "schema": 1,
        "approval": approval_block(rules),
        "rules": {k: v for k, v in rules.items()},
        "scale_formula": ("scale = min(w_cap/bbox_w, h_cap/bbox_h); "
                          "floor w_cap=(W+D)*64*floor_width_fill/code_scale; "
                          "pivot: base row sits pivot_depth*(W+D)*16/code_scale px below anchor"),
        "counts": {"total": len(results),
                   "pass": sum(r["status"] == "PASS" for r in results),
                   "warn": sum(r["status"] == "WARN" for r in results),
                   "fail": sum(r["status"] == "FAIL" for r in results)},
        "manifest_ids_without_file": missing,
        "results": results,
    }
    if not check_only:
        write_json(out_dir / "normalized_manifest.json", normalized)
        write_json(out_dir / "pivots.json",
                   merge_pivots(Path(merge_pivots_path) if merge_pivots_path else None, pivots))
        write_json(out_dir / "report.json", report)
        if make_sheet and entries:
            make_before_after_sheet(entries, out_dir / "contact_sheet.png", rules)
    if report_md is not None:
        report_md = Path(report_md)
        report_md.parent.mkdir(parents=True, exist_ok=True)
        report_md.write_text(report_markdown(report, objects, Path(in_path).resolve().name),
                             encoding="utf-8", newline="\n")
    code = 1 if report["counts"]["fail"] else 0
    return code, report


# -------------------------------------------------------------- contact sheet

def _diamond_points(footprint, anchor):
    w, d = footprint
    ax, ay = anchor
    p0 = (ax - (w - d) * 32, ay - (w + d) * 16)
    a = (64 * w, 32 * w)
    b = (-64 * d, 32 * d)
    return [p0, (p0[0] + a[0], p0[1] + a[1]),
            (p0[0] + a[0] + b[0], p0[1] + a[1] + b[1]), (p0[0] + b[0], p0[1] + b[1])]


def make_before_after_sheet(entries, out_path: Path, rules):
    """Left: raw source. Right: normalized sprite 1:1 over its footprint diamond."""
    font = pd.load_font(14)
    big = pd.load_font(18)
    src_w, aft_w, tile_h, label_h = 230, 330, 330, 52
    cols = 2
    tile_w = src_w + aft_w + 8
    rows = max(1, -(-len(entries) // cols))
    sheet = Image.new("RGB", (cols * tile_w, rows * (tile_h + label_h)), (245, 245, 245))
    dr = ImageDraw.Draw(sheet)
    for i, e in enumerate(entries):
        ox, oy = (i % cols) * tile_w, (i // cols) * (tile_h + label_h)
        dr.rectangle([ox + 2, oy + 2, ox + tile_w - 3, oy + tile_h + label_h - 3], outline=(170, 170, 170))
        if e["before"] is not None:
            flat = Image.new("RGBA", e["before"].size, (230, 230, 230, 255))
            flat.alpha_composite(e["before"])        # transparent sources shown on #E6E6E6
            th = flat.convert("RGB")
        else:
            th = Image.new("RGB", (8, 8), (90, 90, 90))
        th.thumbnail((src_w - 12, tile_h - 12))
        sheet.paste(th, (ox + 6 + (src_w - 12 - th.width) // 2, oy + 6))
        ax0 = ox + src_w + 4
        dr.rectangle([ax0, oy + 6, ax0 + aft_w - 6, oy + tile_h - 6], fill=(205, 208, 214))
        info, cfg = e["info"], e["cfg"]
        if e["after"] is not None and cfg is not None:
            px, py = info["pivot_px_top_left"]
            # crop window anchored at the pivot, 1:1 pixels
            win_w, win_h = aft_w - 12, tile_h - 12
            cx0, cy0 = int(round(px - win_w / 2)), int(round(py - win_h * 0.70))
            tile = Image.new("RGBA", (win_w, win_h), (205, 208, 214, 255))
            ox_ = ImageDraw.Draw(tile)
            lx, ly = px - cx0, py - cy0
            if cfg["category"] == "floor_object":
                pts = _diamond_points(cfg["footprint"], (lx, ly))
                ox_.polygon(pts, fill=(176, 196, 178, 255), outline=(40, 90, 200, 255))
            else:
                ox_.rectangle([lx - cfg["footprint"][0] * 32, ly - 40, lx + cfg["footprint"][0] * 32, ly + 40],
                              outline=(40, 90, 200, 255))
            tile.alpha_composite(_window(e["after"], cx0, cy0, win_w, win_h))
            ox_ = ImageDraw.Draw(tile)
            ox_.line([lx - 7, ly, lx + 7, ly], fill=(220, 30, 30, 255), width=2)
            ox_.line([lx, ly - 7, lx, ly + 7], fill=(220, 30, 30, 255), width=2)
            sheet.paste(tile.convert("RGB"), (ax0 + 0, oy + 6))
            sub = (f"{cfg['category']} {cfg['footprint'][0]}x{cfg['footprint'][1]} "
                   f"x{info['scale']:.3f} pivot {info['pivot_normalized'][0]:.3f},{info['pivot_normalized'][1]:.3f}")
        else:
            lines = [r["message"] for r in e["reasons"] if r["severity"] == "FAIL"][:4]
            dr.text((ax0 + 10, oy + 14), "RED / REJECTED", font=big, fill=(190, 20, 20))
            yy = oy + 44
            for ln in lines:
                for chunk in [ln[j:j + 40] for j in range(0, min(len(ln), 160), 40)]:
                    dr.text((ax0 + 10, yy), chunk, font=font, fill=(150, 20, 20))
                    yy += 18
            sub = "kaynak: " + (f"{e['before'].size[0]}x{e['before'].size[1]}" if e["before"] is not None else "?")
        col = {"PASS": (20, 120, 40), "WARN": (190, 120, 0), "FAIL": (190, 20, 20)}[e["status"]]
        dr.text((ox + 8, oy + tile_h), f"{e['status']}  {e['stem']}"[:62], font=font, fill=col)
        dr.text((ox + 8, oy + tile_h + 20), sub[:70], font=font, fill=(60, 60, 60))
        warns = [r["code"] for r in e["reasons"] if r["severity"] == "WARN"]
        if warns:
            dr.text((ox + 8, oy + tile_h + 36), ("uyari: " + ",".join(warns))[:70], font=font, fill=(190, 120, 0))
    out_path.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out_path, format="PNG", compress_level=6, optimize=False)
    return out_path


def _window(im: Image.Image, x0, y0, w, h):
    """Crop (x0, y0, w, h) from im; areas outside the image stay transparent."""
    tile = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    tile.paste(im, (-x0, -y0))
    return tile


# ---------------------------------------------------------------------- CLI

def main(argv=None) -> int:
    ap = argparse.ArgumentParser(
        description="Normalize raw object sprites onto the isometric grid (footprint scale + pivot)")
    ap.add_argument("--in", dest="inp", required=True, help="raw PNG folder or ZIP (untrusted)")
    ap.add_argument("--manifest", required=True, help="object manifest JSON (see NORMALIZE_README.md)")
    ap.add_argument("--out", required=True, help="output folder")
    ap.add_argument("--bg", default="auto", choices=["auto", "e6e6e6", "green", "transparent"])
    ap.add_argument("--code-scale", default="none", choices=["none", "legacy"],
                    help="none: game applies no extra footprint scale (M13 target); "
                         "legacy: divide by ItemPlacementView 1.0/1.38/1.70")
    ap.add_argument("--merge-pivots", default=None,
                    help="existing pivots.json to merge into the written pivots.json (read only)")
    ap.add_argument("--rule", action="append", default=[], metavar="KEY=VALUE",
                    help="override one DEFAULT_RULES number for this run, repeatable "
                         "(e.g. --rule floor_width_fill=0.70 --rule pivot_depth=0.5)")
    ap.add_argument("--strict", action="store_true", help="treat WARN as FAIL")
    ap.add_argument("--check-only", action="store_true",
                    help="evaluate rules, write nothing (except --report-md)")
    ap.add_argument("--report-md", default=None, metavar="PATH.md",
                    help="also write a Markdown gate report, one row per input file "
                         "(e.g. docs/qa/art_gate_<name>.md); an existing file is overwritten")
    ap.add_argument("--no-sheet", action="store_true")
    args = ap.parse_args(argv)
    if args.report_md is not None and (Path(args.report_md).suffix.lower() != ".md"
                                       or Path(args.report_md).is_dir()):
        print(f"HATA: --report-md bir .md dosya yolu olmali: {args.report_md}", file=sys.stderr)
        return 2
    try:
        code, rep = run(args.inp, args.manifest, args.out, bg=args.bg, code_scale=args.code_scale,
                        strict=args.strict, check_only=args.check_only,
                        merge_pivots_path=args.merge_pivots, make_sheet=not args.no_sheet,
                        rules=parse_rules(args.rule), report_md=args.report_md)
    except RuleError as e:
        print(f"KURAL HATASI: {e}", file=sys.stderr)
        return 2
    except ManifestError as e:
        print(f"MANIFEST HATASI: {e}", file=sys.stderr)
        return 2
    except FileNotFoundError as e:
        print(f"HATA: {e}", file=sys.stderr)
        return 2
    for r in rep["results"]:
        print(f"{r['status']:4} {r['id']}")
        for rs in r["reasons"]:
            print(f"       [{rs['severity']}] {rs['code']}: {rs['message']}")
    c = rep["counts"]
    print(f"\nOzet: {c['total']} dosya, PASS {c['pass']}, WARN {c['warn']}, FAIL {c['fail']}")
    if rep["manifest_ids_without_file"]:
        print(f"Dosyasi olmayan manifest kimlikleri: {', '.join(rep['manifest_ids_without_file'])}")
    print("\nONAY BEKLEYEN VARSAYILANLAR (Art Director): " +
          ", ".join(f"{k}={v}" for k, v in rep["approval"]["pending_defaults"].items()))
    if args.report_md is not None:
        print(f"Markdown rapor: {args.report_md}")
    if c["fail"]:
        print(f"RED dosyalari: {Path(args.out) / 'rejected'} (hata kodu 1)")
    return code


if __name__ == "__main__":
    sys.exit(main())
