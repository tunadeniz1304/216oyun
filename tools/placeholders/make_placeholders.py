#!/usr/bin/env python3
"""Generate placeholder PNGs for every AI request in docs/ART_REQUESTS.md.

Filenames and target sizes are parsed from ART_REQUESTS.md (section
"Yapay zeka ile uretilecekler" / entries with a Dosya + Oran line);
no hardcoded file list is kept here.  Classification is by request-ID
prefix and filename keywords only.

Usage:
    python make_placeholders.py [--input path/to/ART_REQUESTS.md]
                                [--out-dir path/to/placeholders]

Outputs one PNG per parsed entry, named exactly as in the document.
Character / layer placeholders share one canonical chibi geometry so
base / hair / face / outfit layers stack in register.  Every image
carries a small readable ID label in a corner.
"""
from __future__ import annotations

import argparse
import math
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

OUTLINE = (41, 32, 43, 255)        # #29202B
OUTLINE_RGB = (41, 32, 43)
GREY_BG = (230, 230, 230)          # #E6E6E6
BASE_GREY = (178, 182, 190, 255)
SKIN_TONES = [(242, 201, 160), (207, 154, 95), (141, 90, 51), (232, 180, 140)]
HAIR_COLORS = [(41, 32, 43), (90, 58, 34), (138, 106, 59),
               (181, 68, 44), (201, 201, 201), (46, 74, 98)]
OUTFIT_COLORS = [(74, 90, 106), (122, 63, 74), (46, 74, 98), (90, 58, 34),
                 (60, 105, 70), (160, 110, 30), (110, 60, 130), (150, 60, 50)]
CLOTHING_POOL = OUTFIT_COLORS + [(41, 32, 43), (196, 188, 160), (70, 70, 78)]

FONT_CANDIDATES_BOLD = [
    r"C:\Windows\Fonts\arialbd.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
    "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
]
FONT_CANDIDATES = [
    r"C:\Windows\Fonts\arial.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
    "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
]


def load_font(size: int, bold: bool = False):
    for path in (FONT_CANDIDATES_BOLD if bold else FONT_CANDIDATES):
        try:
            return ImageFont.truetype(path, size)
        except Exception:
            continue
    try:
        return ImageFont.load_default(size=size)  # Pillow >= 10
    except Exception:
        return ImageFont.load_default()


def stable_index(text: str, mod: int) -> int:
    return sum(ord(c) for c in text) % mod


def suffix_number(entry_id: str, filename: str) -> int:
    m = re.search(r"_(\d+)(?:\.[^.]+)?$", filename)
    if m:
        return int(m.group(1))
    m = re.search(r"-(\d+)$", entry_id)
    return int(m.group(1)) if m else 1


# ---------------------------------------------------------------- parsing

def find_art_requests(explicit: str | None) -> Path:
    candidates: list[Path] = []
    if explicit:
        candidates.append(Path(explicit))
    script_dir = Path(__file__).resolve().parent
    candidates += [
        Path.cwd() / "docs" / "ART_REQUESTS.md",
        script_dir.parent.parent / "docs" / "ART_REQUESTS.md",   # tools/placeholders/ -> repo root
        script_dir.parent / "docs" / "ART_REQUESTS.md",
        script_dir.parent / "ART_REQUESTS.md",
        script_dir / "ART_REQUESTS.md",
    ]
    for c in candidates:
        if c.is_file():
            return c
    raise FileNotFoundError("ART_REQUESTS.md not found; pass --input explicitly. Tried: "
                            + ", ".join(str(c) for c in candidates))


def parse_entries(text: str):
    """Return (entries, problems). Each entry: id, file, size (w,h)."""
    lines = text.splitlines()
    start = end = None
    for i, line in enumerate(lines):
        if line.startswith("## ") and "Yapay" in line:
            start = i
        elif start is not None and line.startswith("## "):
            end = i
            break
    if start is None:
        raise ValueError("AI section heading ('## ... Yapay ...') not found")
    section = lines[start+1:(end if end is not None else len(lines))]

    entries, problems = [], []
    cur = None
    for line in section:
        m = re.match(r"#####\s+([A-Z]+-\d+)\b", line)
        if m:
            cur = {"id": m.group(1), "file": None, "ratio_line": None}
            entries.append(cur)
            continue
        if cur is None:
            continue
        if "Dosya" in line and cur["file"] is None:
            fm = re.search(r"`([^`]+)`", line)
            if fm:
                cur["file"] = fm.group(1).strip()
        if "Oran" in line and cur["ratio_line"] is None:
            cur["ratio_line"] = line.strip()

    for e in entries:
        e["size"] = parse_size(e.get("ratio_line") or "")
        if not e["file"]:
            problems.append(f"{e['id']}: no Dosya filename parsed")
        elif e["size"] is None:
            problems.append(f"{e['id']} ({e['file']}): no size/ratio parsed from {e.get('ratio_line')!r}")
    seen = {}
    for e in entries:
        if e["file"]:
            if e["file"] in seen:
                problems.append(f"duplicate filename {e['file']} ({seen[e['file']]} and {e['id']})")
            seen[e["file"]] = e["id"]
    return entries, problems


def parse_size(ratio_line: str):
    m = re.search(r"(\d{3,4})\s*[×xX]\s*(\d{3,4})", ratio_line)
    if m:
        return int(m.group(1)), int(m.group(2))
    m = re.search(r"(\d+)\s*:\s*(\d+)", ratio_line)
    if m:
        rw, rh = int(m.group(1)), int(m.group(2))
        g = math.gcd(rw, rh)
        rw, rh = rw // g, rh // g
        base = {(3, 4): (768, 1024), (16, 9): (1920, 1080), (1, 1): (1024, 1024), (4, 3): (1024, 768)}
        if (rw, rh) in base:
            return base[(rw, rh)]
        if rw >= rh:   # landscape: width 1920
            return 1920, round(1920 * rh / rw)
        return round(1024 * rw / rh), 1024
    return None


# ------------------------------------------------------------------ classify

def classify(entry) -> str:
    eid, fname = entry["id"], (entry["file"] or "").lower()
    prefix = eid.split("-")[0]
    if prefix == "LOG":
        return "logo"
    if prefix == "STY":
        return "style_sheet"
    if prefix == "POR" or "portrait" in fname:
        return "portrait"
    if prefix == "PLY":
        if "hair" in fname:
            return "hair_layer"
        if "face" in fname:
            return "face_layer"
        if "outfit" in fname:
            return "outfit_layer"
        if "body_base" in fname:
            return "base_layer"
        return "full_chibi"
    if prefix == "WRD":
        if "hat" in fname or "cap" in fname:
            return "hat_layer"
        if "glass" in fname:
            return "glasses_layer"
        if "ring" in fname:
            return "ring_layer"
        if "watch" in fname:
            return "watch_layer"
        return "outfit_layer"          # suit / leather jacket: torso only
    if prefix in ("STF", "CST"):
        return "full_chibi"
    if prefix == "MAP":
        return "map"
    if prefix == "NWS":
        return "newspaper"
    if prefix == "PHN":
        return "phone"
    if prefix == "DEC":
        return "theme_wall"
    if prefix == "CUT":
        return "cutscene"
    if prefix in ("BGD", "SCR"):
        if "street" in fname:
            return "street"
        return "room" if prefix == "BGD" else "menu"
    return "generic_panel"


def expression_of(entry) -> str:
    stem = Path(entry["file"] or "").stem
    parts = stem.split("_")
    return parts[-1].lower() if parts else ""


# -------------------------------------------------------------- chibi shapes

def geometry(w: int, h: int) -> dict:
    cx = w // 2
    fig_top, fig_bottom = int(h * 0.08), int(h * 0.92)
    fig_h = fig_bottom - fig_top
    head_d = int(fig_h * 0.45)
    head_r = head_d // 2
    head_cx, head_cy = cx, fig_top + head_r
    body_top = head_cy + head_r - int(head_d * 0.22)
    body_w = int(head_d * 0.78)
    return dict(cx=cx, head_d=head_d, head_r=head_r, head_cx=head_cx, head_cy=head_cy,
                head_bbox=(head_cx - head_r, head_cy - head_r, head_cx + head_r, head_cy + head_r),
                body_top=body_top, body_bottom=fig_bottom, body_w=body_w,
                body_x0=cx - body_w // 2, body_x1=cx + body_w // 2,
                fig_top=fig_top, fig_bottom=fig_bottom)


def hand_points(g) -> tuple:
    bw, bt = g["body_w"], g["body_top"]
    hy = bt + int((g["body_bottom"] - bt) * 0.52)
    return ((g["body_x0"] - int(bw * 0.20), hy), (g["body_x1"] + int(bw * 0.20), hy))


def draw_body(draw, g, fill, lw, hand_fill=None, shoe_fill=OUTLINE):
    bw, bt, bb = g["body_w"], g["body_top"], g["body_bottom"]
    x0, x1, cx = g["body_x0"], g["body_x1"], g["cx"]
    torso_bottom = bt + int((bb - bt) * 0.58)
    # legs
    leg_w = int(bw * 0.34)
    for lx0 in (x0 + int(bw * 0.07), x1 - int(bw * 0.07) - leg_w):
        draw.rounded_rectangle([lx0, torso_bottom - int(bw * 0.10), lx0 + leg_w,
                                bb - int(bw * 0.16)], radius=int(leg_w * 0.35),
                               fill=fill, outline=OUTLINE_RGB, width=lw)
        # shoe
        draw.ellipse([lx0 - int(leg_w * 0.12), bb - int(bw * 0.20),
                      lx0 + leg_w + int(leg_w * 0.12), bb], fill=shoe_fill, outline=OUTLINE_RGB, width=lw)
    # arms first (outline pass wider, then fill pass); torso drawn over
    # the shoulder ends so only the outer arm edge stays visible.
    (hx0, hy0), (hx1, hy1) = hand_points(g)
    for hx, hy, sx in ((hx0, hy0, x0 + int(bw * 0.10)), (hx1, hy1, x1 - int(bw * 0.10))):
        sy = bt + int(bw * 0.14)
        draw.line([(sx, sy), (hx, hy)], fill=OUTLINE_RGB, width=max(3, int(bw * 0.30)), joint="curve")
        draw.line([(sx, sy), (hx, hy)], fill=fill, width=max(2, int(bw * 0.22)), joint="curve")
    # torso
    draw.rounded_rectangle([x0, bt, x1, torso_bottom + int(bw * 0.08)],
                           radius=int(bw * 0.28), fill=fill, outline=OUTLINE_RGB, width=lw)
    if hand_fill is not None:
        for hx, hy in ((hx0, hy0), (hx1, hy1)):
            r = int(bw * 0.14)
            draw.ellipse([hx - r, hy - r, hx + r, hy + r], fill=hand_fill, outline=OUTLINE_RGB, width=lw)


def draw_head(draw, g, fill, lw):
    draw.ellipse(g["head_bbox"], fill=fill, outline=OUTLINE_RGB, width=lw)


def draw_hair(draw, g, color, variant: int, filename: str = ""):
    hd, hr = g["head_d"], g["head_r"]
    cx, cy = g["head_cx"], g["head_cy"]
    x0, y0, x1, y1 = g["head_bbox"]
    # shallow cap: flattened bbox so the hairline sits above the eyes
    cap_bbox = [x0, y0, x1, y0 + int(hd * 0.66)]
    if variant == 3 and ("f_hair" in filename or "perm" in filename):
        # curly: cluster of circles along the top arc of the cap
        cap_cy = y0 + int(hd * 0.33)
        for ang_deg in range(180, 361, 22):
            a = math.radians(ang_deg)
            px = cx + int(math.cos(a) * hr * 0.82)
            py = cap_cy + int(math.sin(a) * hd * 0.28)
            r = int(hr * 0.30)
            draw.ellipse([px - r, py - r, px + r, py + r], fill=color, outline=OUTLINE_RGB, width=2)
        return
    draw.pieslice(cap_bbox, start=180, end=360, fill=color, outline=OUTLINE_RGB, width=2)
    if variant == 2 and "f_hair" in filename:      # ponytail blob upper-right, kept in-canvas
        r = int(hr * 0.35)
        pcx, pcy = cx + int(hr * 0.95), cy - int(hr * 0.78)
        draw.ellipse([pcx - r, pcy - r, pcx + r, pcy + r], fill=color, outline=OUTLINE_RGB, width=2)
    if variant == 4:                                # long hair / mullet: side locks
        lock_w = int(hr * 0.38)
        for lx in (x0 - int(lock_w * 0.25), x1 - lock_w + int(lock_w * 0.25)):
            draw.rounded_rectangle([lx, cy - int(hr * 0.25), lx + lock_w, cy + int(hr * 1.15)],
                                   radius=lock_w // 2, fill=color, outline=OUTLINE_RGB, width=2)


def draw_face(draw, g, expr: str = ""):
    hd, cx, cy = g["head_d"], g["head_cx"], g["head_cy"]
    lw = max(2, hd // 90)
    eye_r = max(4, int(hd * 0.045))
    eye_y = cy + int(hd * 0.04)
    for dx in (-int(hd * 0.19), int(hd * 0.19)):
        draw.ellipse([cx + dx - eye_r, eye_y - eye_r, cx + dx + eye_r, eye_y + eye_r], fill=OUTLINE_RGB)
    if expr in ("angry", "furious", "irritated", "downcast"):
        # frown (top arc) + angled brows
        mw, mh = int(hd * 0.13), int(hd * 0.10)
        my = cy + int(hd * 0.20)
        draw.arc([cx - mw, my - mh, cx + mw, my + mh], start=200, end=340, fill=OUTLINE_RGB, width=lw + 1)
        brow_y = eye_y - int(hd * 0.13)
        draw.line([(cx - int(hd * 0.30), brow_y + int(hd * 0.04)), (cx - int(hd * 0.10), brow_y)],
                  fill=OUTLINE_RGB, width=lw)
        draw.line([(cx + int(hd * 0.30), brow_y + int(hd * 0.04)), (cx + int(hd * 0.10), brow_y)],
                  fill=OUTLINE_RGB, width=lw)
    elif expr in ("neutral", "serious", "cold", "suspicious"):
        mw = int(hd * 0.10)
        my = cy + int(hd * 0.22)
        draw.line([(cx - mw, my), (cx + mw, my)], fill=OUTLINE_RGB, width=lw + 1)
        if expr in ("serious", "angry", "suspicious"):
            brow_y = eye_y - int(hd * 0.12)
            draw.line([(cx - int(hd * 0.29), brow_y), (cx - int(hd * 0.11), brow_y)], fill=OUTLINE_RGB, width=lw)
            draw.line([(cx + int(hd * 0.29), brow_y), (cx + int(hd * 0.11), brow_y)], fill=OUTLINE_RGB, width=lw)
    else:   # smile variants: teasing/friendly/gentle/hearty/confident/smug/...
        mw, mh = int(hd * 0.13), int(hd * 0.11)
        my = cy + int(hd * 0.16)
        draw.arc([cx - mw, my - mh, cx + mw, my + mh], start=20, end=160, fill=OUTLINE_RGB, width=lw + 1)


def shade(rgb, factor: float):
    return tuple(max(0, min(255, int(c * factor))) for c in rgb[:3])


# ------------------------------------------------------------ image builders

def layered_image(w, h, kind, entry):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    g = geometry(w, h)
    lw = max(3, w // 170)
    idx = stable_index(entry["id"] + entry["file"], 1000)
    num = suffix_number(entry["id"], entry["file"])
    skin = SKIN_TONES[idx % len(SKIN_TONES)] + (255,)
    hair = HAIR_COLORS[(num - 1) % len(HAIR_COLORS)] + (255,)
    outfit = OUTFIT_COLORS[(num - 1) % len(OUTFIT_COLORS)] + (255,)

    if kind == "base_layer":
        draw_body(d, g, BASE_GREY, lw, hand_fill=BASE_GREY, shoe_fill=(120, 124, 132, 255))
        draw_head(d, g, BASE_GREY, lw)
    elif kind == "hair_layer":
        draw_hair(d, g, hair, num, entry["file"].lower())
    elif kind == "face_layer":
        draw_face(d, g, expr=("smile", "serious", "smile")[(num - 1) % 3])
    elif kind == "outfit_layer":
        draw_body(d, g, outfit, lw, hand_fill=None)
    elif kind == "hat_layer":
        cx, cy, hr = g["head_cx"], g["head_cy"], g["head_r"]
        brim_y = cy - int(hr * 0.42)
        if "fedora" in entry["file"] or num == 1:
            bw2 = int(hr * 1.55)
            d.ellipse([cx - bw2, brim_y - int(hr * 0.16), cx + bw2, brim_y + int(hr * 0.16)],
                      fill=hair, outline=OUTLINE_RGB, width=lw)
            d.rounded_rectangle([cx - int(hr * 0.62), brim_y - int(hr * 0.85),
                                 cx + int(hr * 0.62), brim_y + int(hr * 0.08)],
                                radius=int(hr * 0.25), fill=hair, outline=OUTLINE_RGB, width=lw)
        else:  # flat cap
            d.pieslice([cx - int(hr * 0.95), cy - int(hr * 1.05), cx + int(hr * 0.95), cy + int(hr * 0.05)],
                       start=180, end=360, fill=hair, outline=OUTLINE_RGB, width=lw)
            d.ellipse([cx - int(hr * 0.30), brim_y - int(hr * 0.10), cx + int(hr * 1.25), brim_y + int(hr * 0.14)],
                      fill=hair, outline=OUTLINE_RGB, width=lw)
    elif kind == "glasses_layer":
        cx, cy, hd = g["head_cx"], g["head_cy"], g["head_d"]
        eye_y = cy + int(hd * 0.04)
        if num == 1:   # sunglasses band
            gw = int(hd * 0.30)
            for dx in (-int(hd * 0.19), int(hd * 0.19)):
                d.rounded_rectangle([cx + dx - gw // 2, eye_y - int(hd * 0.09),
                                     cx + dx + gw // 2, eye_y + int(hd * 0.09)],
                                    radius=int(hd * 0.05), fill=OUTLINE_RGB)
            d.line([(cx - int(hd * 0.05), eye_y), (cx + int(hd * 0.05), eye_y)], fill=OUTLINE_RGB, width=lw)
        else:          # round frames
            r = int(hd * 0.13)
            for dx in (-int(hd * 0.19), int(hd * 0.19)):
                d.ellipse([cx + dx - r, eye_y - r, cx + dx + r, eye_y + r],
                          fill=None, outline=OUTLINE_RGB, width=max(3, lw))
            d.line([(cx - int(hd * 0.06), eye_y), (cx + int(hd * 0.06), eye_y)], fill=OUTLINE_RGB, width=lw)
    elif kind == "ring_layer":
        hx, hy = hand_points(g)[1]
        gold = num == 1
        ring_col = (212, 160, 40, 255) if gold else (180, 186, 196, 255)
        r = int(g["body_w"] * 0.16)
        d.ellipse([hx - r, hy - r, hx + r, hy + r], fill=None, outline=ring_col, width=max(4, lw + 2))
        gem = (90, 170, 220, 255) if gold else (190, 90, 180, 255)
        gr = max(6, int(r * 0.45))
        d.polygon([(hx, hy - r - gr), (hx + gr, hy - r), (hx, hy - r + gr), (hx - gr, hy - r)],
                  fill=gem, outline=OUTLINE_RGB)
    elif kind == "watch_layer":
        hx, hy = hand_points(g)[0]
        r = int(g["body_w"] * 0.20)
        strap = (212, 160, 40, 255) if num == 1 else (41, 32, 43, 255)
        d.rounded_rectangle([hx - int(r * 0.55), hy - int(r * 1.5), hx + int(r * 0.55), hy + int(r * 1.5)],
                            radius=int(r * 0.4), fill=strap, outline=OUTLINE_RGB, width=lw)
        d.ellipse([hx - r, hy - r, hx + r, hy + r], fill=(245, 245, 240, 255), outline=strap, width=max(4, lw + 2))
        d.ellipse([hx - r, hy - r, hx + r, hy + r], outline=OUTLINE_RGB, width=max(2, lw // 2))
        d.line([(hx, hy), (hx, hy - int(r * 0.6))], fill=OUTLINE_RGB, width=max(2, lw // 2))
        d.line([(hx, hy), (hx + int(r * 0.45), hy + int(r * 0.2))], fill=OUTLINE_RGB, width=max(2, lw // 2))
    else:  # full_chibi
        draw_body(d, g, outfit, lw, hand_fill=skin)
        draw_head(d, g, skin, lw)
        draw_hair(d, g, hair, (idx % 4) + 1, entry["file"].lower())
        draw_face(d, g)
    return img


def portrait_image(w, h, entry):
    img = Image.new("RGB", (w, h), GREY_BG)
    d = ImageDraw.Draw(img)
    idx = stable_index(entry["id"] + entry["file"], 1000)
    num = suffix_number(entry["id"], entry["file"])
    skin = SKIN_TONES[idx % len(SKIN_TONES)]
    hair = HAIR_COLORS[(num - 1) % len(HAIR_COLORS)]
    cloth = CLOTHING_POOL[idx % len(CLOTHING_POOL)]
    lw = max(3, w // 150)
    cx = w // 2
    head_d = int(w * 0.72)
    head_r = head_d // 2
    head_cy = int(h * 0.42)
    # shoulders / torso
    sh_y = head_cy + int(head_r * 0.62)
    d.rounded_rectangle([int(w * 0.06), sh_y, int(w * 0.94), h + int(h * 0.05)],
                        radius=int(w * 0.14), fill=cloth, outline=OUTLINE_RGB, width=lw)
    # neck
    d.rectangle([cx - int(head_r * 0.28), head_cy + int(head_r * 0.62),
                 cx + int(head_r * 0.28), sh_y + int(head_r * 0.35)], fill=skin, outline=OUTLINE_RGB, width=lw)
    # ears + head
    er = int(head_r * 0.20)
    for ex in (cx - head_r, cx + head_r):
        d.ellipse([ex - er, head_cy - er, ex + er, head_cy + er], fill=skin, outline=OUTLINE_RGB, width=lw)
    g = geometry(w, h)
    g2 = dict(g, head_d=head_d, head_r=head_r, head_cx=cx, head_cy=head_cy,
              head_bbox=(cx - head_r, head_cy - head_r, cx + head_r, head_cy + head_r))
    draw_head(d, g2, skin + (255,) if len(skin) == 3 else skin, lw)
    draw_hair(d, g2, hair + (255,), (idx % 4) + 1, entry["file"].lower())
    draw_face(d, g2, expr=expression_of(entry))
    return img.convert("RGBA")


def room_image(w, h, wall_l, wall_r, floor_c, accent=None, extra=None):
    img = Image.new("RGBA", (w, h), wall_l + (255,))
    d = ImageDraw.Draw(img)
    lw = max(3, w // 220)
    cx = w // 2
    # isometric cutaway: back-top corner is the highest point; the
    # centre vertical edge runs from it down to the floor's back corner.
    back = (cx, int(h * 0.10))
    left_top, right_top = (int(w * 0.06), int(h * 0.28)), (int(w * 0.94), int(h * 0.28))
    left_mid, right_mid = (int(w * 0.06), int(h * 0.68)), (int(w * 0.94), int(h * 0.68))
    joint = (cx, int(h * 0.50))
    front = (cx, int(h * 0.90))
    d.polygon([left_top, back, joint, left_mid], fill=shade(wall_l, 0.82), outline=OUTLINE_RGB)
    d.polygon([back, right_top, right_mid, joint], fill=wall_r, outline=OUTLINE_RGB)
    d.polygon([left_mid, joint, right_mid, front], fill=floor_c, outline=OUTLINE_RGB)
    d.line([back, joint], fill=OUTLINE_RGB, width=lw)
    d.line([joint, front], fill=OUTLINE_RGB, width=max(2, lw // 2))
    if accent:
        d.rectangle([int(w * 0.08), int(h * 0.34), int(w * 0.18), int(h * 0.38)], fill=accent, outline=OUTLINE_RGB, width=lw)
        d.rectangle([int(w * 0.82), int(h * 0.34), int(w * 0.92), int(h * 0.38)], fill=accent, outline=OUTLINE_RGB, width=lw)
    # hanging bulbs
    for bx, by in ((0.25, 0.32), (0.50, 0.24), (0.75, 0.32)):
        x, y = int(w * bx), int(h * by)
        d.line([(x, y - int(h * 0.08)), (x, y)], fill=OUTLINE_RGB, width=max(2, lw // 2))
        r = max(6, w // 90)
        d.ellipse([x - r, y, x + r, y + 2 * r], fill=(242, 194, 48, 255), outline=OUTLINE_RGB, width=lw)
    if extra == "alarm":
        d.rectangle([0, 0, w, int(h * 0.07)], fill=(179, 58, 43, 255))
    elif extra == "papers":
        for i, (px, py) in enumerate(((0.30, 0.62), (0.44, 0.68), (0.58, 0.63))):
            pw, ph = int(w * 0.16), int(h * 0.12)
            d.rectangle([int(w * px), int(h * py), int(w * px) + pw, int(h * py) + ph],
                        fill=(245, 245, 240, 255), outline=OUTLINE_RGB, width=lw)
    elif extra == "confetti":
        cols = [(242, 194, 48, 255), (123, 75, 158, 255), (199, 62, 46, 255), (74, 140, 180, 255)]
        for i in range(46):
            x = int(w * ((i * 37) % 100) / 100)
            y = int(h * (((i * 53) % 70) + 8) / 100)
            r = max(4, w // 160)
            d.ellipse([x - r, y - r, x + r, y + r], fill=cols[i % 4])
    return img


def tier_colors(entry):
    fname = entry["file"].lower()
    if "tier1" in fname or entry["id"] in ("BGD-001", "BGD-002", "CUT-001"):
        ruined = "ruined" in fname or entry["id"] == "BGD-001"
        f = 0.82 if ruined else 1.0
        return ((round(232 * f), round(199 * f), round(102 * f)), (217, 178, 90),
                (150, 110, 70), (242, 194, 48, 255))
    if "tier2" in fname or entry["id"] in ("BGD-004", "BGD-005", "CUT-002"):
        worn = "worn" in fname or entry["id"] == "BGD-004"
        return ((150, 120, 180) if worn else (139, 92, 176), (123, 75, 158),
                (96, 70, 120), (190, 110, 230, 255))
    if "tier3" in fname or entry["id"] in ("BGD-006", "CUT-003", "CUT-006"):
        return ((181, 74, 58), (166, 58, 46), (110, 44, 40), (217, 164, 65, 255))
    return ((126, 151, 168), (107, 127, 143), (95, 114, 130), (220, 220, 220, 255))


def street_image(w, h):
    img = Image.new("RGBA", (w, h), (126, 151, 168, 255))
    d = ImageDraw.Draw(img)
    lw = max(3, w // 220)
    horizon = int(h * 0.58)
    # buildings
    heights = [0.30, 0.42, 0.26, 0.38, 0.32, 0.45, 0.28]
    x = int(w * 0.02)
    bw = int(w * 0.135)
    for i, fh in enumerate(heights):
        top = int(h * (0.58 - fh))
        col = (74, 90, 106) if i % 2 else (90, 108, 124)
        d.rectangle([x, top, x + bw, horizon], fill=col, outline=OUTLINE_RGB, width=lw)
        for wy in range(top + int(h * 0.04), horizon - int(h * 0.04), int(h * 0.07)):
            for wx in range(x + int(bw * 0.18), x + bw - int(bw * 0.18), int(bw * 0.38)):
                d.rectangle([wx, wy, wx + int(bw * 0.18), wy + int(h * 0.035)], fill=(242, 214, 120, 255))
        x += bw + int(w * 0.008)
    # ground / road
    d.polygon([(0, horizon), (w, horizon), (w, h), (0, h)], fill=(95, 114, 130, 255), outline=OUTLINE_RGB)
    d.line([(0, int(h * 0.80)), (w, int(h * 0.80))], fill=(230, 230, 230, 255), width=max(4, h // 140))
    # moon
    r = int(h * 0.055)
    d.ellipse([int(w * 0.82), int(h * 0.08), int(w * 0.82) + 2 * r, int(h * 0.08) + 2 * r],
              fill=(240, 238, 210, 255), outline=OUTLINE_RGB, width=lw)
    return img


def theme_wall_image(w, h, entry):
    fname = entry["file"].lower()
    if "coffeehouse" in fname:
        wall, trim, floor_c = (217, 178, 90), (150, 110, 70), (120, 84, 52)
    elif "neon" in fname:
        wall, trim, floor_c = (123, 75, 158), (190, 110, 230), (52, 36, 72)
    elif "vegas" in fname:
        wall, trim, floor_c = (166, 58, 46), (217, 164, 65), (90, 40, 44)
    else:  # palace
        wall, trim, floor_c = (150, 52, 44), (217, 164, 65), (100, 34, 36)
    img = Image.new("RGBA", (w, h), wall + (255,))
    d = ImageDraw.Draw(img)
    lw = max(3, w // 200)
    fy = int(h * 0.72)
    d.rectangle([0, fy, w, h], fill=floor_c + (255,), outline=OUTLINE_RGB, width=lw)
    d.line([(0, fy), (w, fy)], fill=trim + (255,), width=max(4, h // 60))
    d.line([(0, int(h * 0.10)), (w, int(h * 0.10))], fill=trim + (255,), width=max(4, h // 60))
    for fx in (0.14, 0.40, 0.66):
        d.rectangle([int(w * fx), int(h * 0.24), int(w * (fx + 0.20)), int(h * 0.56)],
                    fill=None, outline=OUTLINE_RGB, width=lw + 2)
        d.rectangle([int(w * fx) + 8, int(h * 0.24) + 8, int(w * (fx + 0.20)) - 8, int(h * 0.56) - 8],
                    outline=trim + (255,), width=lw)
    return img


def map_image(w, h):
    img = Image.new("RGBA", (w, h), (126, 151, 168, 255))
    d = ImageDraw.Draw(img)
    lw = max(3, w // 200)
    districts = [((0.24, 0.36), (242, 194, 48, 255)), ((0.55, 0.58), (139, 92, 176, 255)),
                 ((0.80, 0.32), (199, 62, 46, 255))]
    centres = []
    for (fx, fy), col in districts:
        cx, cy = int(w * fx), int(h * fy)
        rx, ry = int(w * 0.17), int(h * 0.24)
        pts = []
        for i in range(10):
            a = 2 * math.pi * i / 10
            jitter = 0.82 + ((i * 29) % 36) / 100.0
            pts.append((cx + int(math.cos(a) * rx * jitter), cy + int(math.sin(a) * ry * jitter)))
        d.polygon(pts, fill=col, outline=OUTLINE_RGB)
        centres.append((cx, cy))
    for a, b in ((centres[0], centres[1]), (centres[1], centres[2]), (centres[0], centres[2])):
        d.line([a, b], fill=(245, 245, 240, 255), width=max(4, h // 90))
    for cx, cy in centres:
        r = max(8, w // 70)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(245, 245, 240, 255), outline=OUTLINE_RGB, width=lw)
    return img


def newspaper_image(w, h):
    img = Image.new("RGBA", (w, h), GREY_BG + (255,))
    d = ImageDraw.Draw(img)
    lw = max(3, w // 180)
    x0, y0, x1, y1 = int(w * 0.09), int(h * 0.05), int(w * 0.91), int(h * 0.95)
    d.rectangle([x0, y0, x1, y1], fill=(248, 248, 244, 255), outline=OUTLINE_RGB, width=lw)
    d.rectangle([int(w * 0.20), int(h * 0.10), int(w * 0.80), int(h * 0.17)], fill=OUTLINE_RGB)
    d.rectangle([int(w * 0.15), int(h * 0.21), int(w * 0.85), int(h * 0.27)], fill=(70, 70, 78, 255))
    for col in (0.15, 0.40, 0.65):
        for i in range(9):
            y = int(h * (0.33 + i * 0.065))
            d.line([(int(w * col), y), (int(w * (col + 0.20))), y], fill=(150, 150, 156, 255), width=max(3, h // 220))
    return img


def phone_image(w, h):
    img = Image.new("RGBA", (w, h), GREY_BG + (255,))
    d = ImageDraw.Draw(img)
    lw = max(4, w // 140)
    x0, y0, x1, y1 = int(w * 0.27), int(h * 0.05), int(w * 0.73), int(h * 0.95)
    d.rounded_rectangle([x0, y0, x1, y1], radius=int(w * 0.07), fill=OUTLINE_RGB)
    sx0, sy0, sx1, sy1 = x0 + int(w * 0.035), y0 + int(h * 0.035), x1 - int(w * 0.035), y1 - int(h * 0.035)
    d.rounded_rectangle([sx0, sy0, sx1, sy1], radius=int(w * 0.04), fill=(240, 242, 244, 255))
    for i, fy in enumerate((0.16, 0.30, 0.44)):
        bw = int(w * 0.24) if i % 2 == 0 else int(w * 0.18)
        bx = sx0 + int(w * 0.05) if i % 2 == 0 else sx1 - bw - int(w * 0.05)
        y = int(h * fy)
        d.rounded_rectangle([bx, y, bx + bw, y + int(h * 0.07)], radius=int(h * 0.03),
                            fill=(123, 75, 158, 255) if i % 2 == 0 else (200, 204, 210, 255))
    d.rectangle([int(w * 0.38), int(h * 0.86), int(w * 0.62), int(h * 0.89)], fill=(150, 150, 156, 255))
    return img


def logo_image(w, h):
    img = Image.new("RGBA", (w, h), (32, 24, 38, 255))
    d = ImageDraw.Draw(img)
    text = "HOUSE EDGE"
    size = int(h * 0.30)
    while size > 10:
        font = load_font(size, bold=True)
        if d.textlength(text, font=font) <= w * 0.84:
            break
        size -= 4
    font = load_font(size, bold=True)
    tw = d.textlength(text, font=font)
    asc, desc = font.getmetrics()
    tx, ty = (w - tw) / 2, (h - (asc + desc)) / 2 - int(h * 0.05)
    d.text((tx, ty), text, font=font, fill=(232, 184, 75, 255))
    uy = int(ty + asc + int(h * 0.03))
    d.rectangle([int(w * 0.28), uy, int(w * 0.72), uy + max(4, h // 90)], fill=(199, 62, 46, 255))
    return img


def style_sheet_image(w, h, entry):
    img = Image.new("RGBA", (w, h), GREY_BG + (255,))
    gap = int(w * 0.035)
    pw, ph = (w - 3 * gap) // 2, (h - 3 * gap) // 2
    dummy = {"id": "STY-001", "file": "style_sheet_v01.png"}
    tiles = [
        layered_image(pw, ph, "full_chibi", dummy),
        portrait_image(pw, ph, {"id": "POR-001", "file": "chr_kara_necmi_portrait_neutral.png"}),
        room_image(pw, ph, (232, 199, 102), (217, 178, 90), (150, 110, 70), accent=(242, 194, 48, 255)),
        None,
    ]
    swatches = Image.new("RGBA", (pw, ph), (237, 237, 237, 255))
    sd = ImageDraw.Draw(swatches)
    cols = [(107, 127, 143, 255), (242, 194, 48, 255), (123, 75, 158, 255), (179, 58, 43, 255)]
    sw = (pw - 5 * gap) // 4
    for i, col in enumerate(cols):
        x = gap + i * (sw + gap)
        sd.rectangle([x, ph // 2 - int(ph * 0.16), x + sw, ph // 2 + int(ph * 0.16)],
                     fill=col, outline=OUTLINE_RGB, width=max(3, pw // 200))
    tiles[3] = swatches
    for i, tile in enumerate(tiles):
        x = gap + (i % 2) * (pw + gap)
        y = gap + (i // 2) * (ph + gap)
        img.paste(tile, (x, y), tile)
    return img


def background_image(w, h, kind, entry):
    fname = entry["file"].lower()
    if kind == "street":
        return street_image(w, h)
    if kind == "map":
        return map_image(w, h)
    if kind == "theme_wall":
        return theme_wall_image(w, h, entry)
    if kind == "cutscene":
        if entry["id"] == "CUT-004":
            return room_image(w, h, (107, 127, 143), (90, 108, 124), (95, 114, 130), extra="alarm")
        if entry["id"] == "CUT-005":
            return room_image(w, h, (150, 150, 156), (130, 130, 138), (110, 100, 90), extra="papers")
        if entry["id"] == "CUT-006":
            wl, wr, fl, ac = tier_colors(entry)
            return room_image(w, h, wl, wr, fl, accent=ac, extra="confetti")
        wl, wr, fl, ac = tier_colors(entry)
        return room_image(w, h, wl, wr, fl, accent=ac)
    if kind == "menu":
        wl, wr, fl, ac = tier_colors(entry)
        if entry["id"] == "SCR-002":
            return room_image(w, h, (166, 58, 46), (181, 74, 58), (110, 44, 40), accent=ac, extra="confetti")
        return room_image(w, h, (90, 64, 120), (123, 75, 158), (70, 50, 95), accent=(242, 194, 48, 255))
    # room (BGD)
    wl, wr, fl, ac = tier_colors(entry)
    return room_image(w, h, wl, wr, fl, accent=ac)


def generic_panel(w, h, entry):
    col = CLOTHING_POOL[stable_index(entry["id"], 100)] + (255,)
    img = Image.new("RGBA", (w, h), col)
    d = ImageDraw.Draw(img)
    r = int(min(w, h) * 0.22)
    cx, cy = w // 2, h // 2
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=GREY_BG + (255,), outline=OUTLINE_RGB, width=max(3, w // 200))
    return img


# --------------------------------------------------------------------- label

def draw_id_label(img, entry, kind):
    w, h = img.size
    if kind == "portrait":
        text = f"{entry['id']} {expression_of(entry).upper()}"
    else:
        text = entry["id"]
    size = max(18, min(64, min(w, h) // 16))
    font = load_font(size, bold=True)
    d = ImageDraw.Draw(img)
    bbox = d.textbbox((0, 0), text, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    pad_x, pad_y = max(8, size // 3), max(6, size // 4)
    x0, y0 = 10, h - th - 2 * pad_y - 10
    x1, y1 = x0 + tw + 2 * pad_x, y0 + th + 2 * pad_y
    d.rounded_rectangle([x0, y0, x1, y1], radius=max(4, pad_y), fill=OUTLINE)
    d.text((x0 + pad_x - bbox[0], y0 + pad_y - bbox[1]), text, font=font, fill=(255, 255, 255, 255))
    return img


# ----------------------------------------------------------------------- main

def build(entry):
    kind = classify(entry)
    w, h = entry["size"]
    if kind in ("base_layer", "hair_layer", "face_layer", "outfit_layer",
                "hat_layer", "glasses_layer", "ring_layer", "watch_layer", "full_chibi"):
        img = layered_image(w, h, kind, entry)
    elif kind == "portrait":
        img = portrait_image(w, h, entry)
    elif kind == "logo":
        img = logo_image(w, h)
    elif kind == "style_sheet":
        img = style_sheet_image(w, h, entry)
    elif kind == "newspaper":
        img = newspaper_image(w, h)
    elif kind == "phone":
        img = phone_image(w, h)
    elif kind in ("room", "street", "map", "theme_wall", "menu", "cutscene"):
        img = background_image(w, h, kind, entry)
    else:
        img = generic_panel(w, h, entry)
    return draw_id_label(img.convert("RGBA"), entry, kind), kind


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description="Generate ART_REQUESTS placeholder PNGs")
    ap.add_argument("--input", default=None, help="path to ART_REQUESTS.md")
    ap.add_argument("--out-dir", default=None, help="output directory for PNGs")
    ap.add_argument("--list-only", action="store_true", help="parse and print entries without writing")
    args = ap.parse_args(argv)

    src = find_art_requests(args.input)
    # default: sibling "placeholders" folder next to this script's folder
    # (scratchpad layout: placeholders_tool/ + placeholders/; pass --out-dir
    # explicitly for a different target, e.g. a repo art_inbox folder)
    out_dir = Path(args.out_dir) if args.out_dir else Path(__file__).resolve().parent.parent / "placeholders"
    text = src.read_text(encoding="utf-8")
    entries, problems = parse_entries(text)
    print(f"source: {src}")
    print(f"parsed entries: {len(entries)}")

    written = []
    for e in entries:
        if not e["file"] or not e["size"]:
            continue
        if args.list_only:
            print(f"{e['id']}  {e['file']}  {e['size'][0]}x{e['size'][1]}  kind={classify(e)}")
            written.append(e["file"])
            continue
        img, kind = build(e)
        out_dir.mkdir(parents=True, exist_ok=True)
        path = out_dir / e["file"]
        img.save(path, format="PNG")
        written.append(e["file"])
        print(f"wrote {path.name} {img.size[0]}x{img.size[1]} kind={kind}")

    print(f"generated: {len(written)}")
    if problems:
        print("problems:", file=sys.stderr)
        for p in problems:
            print(f"  - {p}", file=sys.stderr)
    else:
        print("problems: none")
    if len(written) != len(entries):
        print(f"WARNING: generated {len(written)} != parsed {len(entries)}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
