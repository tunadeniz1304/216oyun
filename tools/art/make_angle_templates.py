# -*- coding: utf-8 -*-
"""Nano Banana nesne istemi icin aci sablonlari (docs/art/VISUAL_TARGET.md 5.1).

Oyun izgarasina (2:1, hucre elmasi 128x64 px, PPU 128) gore her sablon
1024x1024, duz #E6E6E6 zemin, ince koyu cizgiler, yazi yok:

  angle_1x1_low / angle_1x1_tall, angle_2x1_low / angle_2x1_tall,
  angle_2x2_low / angle_2x2_tall      zemin nesnesi: ayak izi elmasi + yukseklik kutusu
  angle_wall_left / angle_wall_right  duvar yuzu (2 hucre genis), orta slot kilavuzu

Olcek: tum sablonlar ayni K = 3 sablon-px / oyun-px kullanir (nesneler birbirine gore
dogru boyda gorunur). Kurallar tools/art/normalize_sprite.py ile ayni (NORMALIZE_README.md):
  elmas      : (W+D)*64 px genis, (W+D)*32 px yuksek, egim 0,5; capa = merkezi
  kutu genisl.: (W+D)*64*0,80 px ; yukseklik: low 0,35*(W+D) wu, tall 1,20+0,20*(W+D-2) wu
  kutu tabani: capanin pivot_depth(0,75)*(W+D)*16 px altinda (normalize pivot kurali)
  duvar nesnesi: genislik W*64*0,90 px, yukseklik 0,70 wu; orta slot merkezi 0,60 wu

Calistirma (deterministik; ayni giris ayni bayt):
    python -I tools/art/make_angle_templates.py [--out docs/art/templates]
"""
import argparse
import os
import sys

from PIL import Image, ImageDraw

SIZE = 1024
BG = (230, 230, 230)          # #E6E6E6
LINE = (51, 51, 51)           # ince koyu cizgi
GUIDE = (90, 90, 90)          # yardimci cizgiler (kutu, slot)
LINE_W = 2
K = 3                         # sablon-px / oyun-px
PPU = 128
CELL_W, CELL_H = 128, 64
ANCHOR = (SIZE // 2, 640)     # zemin sablonlarinda elmas merkezi (capa)
WALL_BASE_LEFT_X = 512        # duvar sablonlarinda yuzun yatay merkezi
WALL_BASE_Y = 760             # duvar yuzu taban cizgisi merkezi

FLOOR_WIDTH_FILL = 0.80
LOW_WU_PER_CELL = 0.35
TALL_WU_BASE = 1.20
TALL_WU_STEP = 0.20
PIVOT_DEPTH = 0.75
WALL_WIDTH_FILL = 0.90
WALL_OBJECT_HEIGHT_WU = 0.70
WALL_FACE_HEIGHT_WU = 1.04    # VISUAL_TARGET 2: duvar yuzu (kapak haric) 1,04 wu
WALL_MID_SLOT_CENTER_WU = 0.60
WALL_CELLS = 2

FLOOR_SET = [(1, 1, "low"), (1, 1, "tall"), (2, 1, "low"), (2, 1, "tall"),
             (2, 2, "low"), (2, 2, "tall")]
WALL_SET = ["left", "right"]


def floor_height_wu(w, d, cls):
    if cls == "tall":
        return TALL_WU_BASE + TALL_WU_STEP * (w + d - 2)
    return LOW_WU_PER_CELL * (w + d)


def floor_geometry(w, d, cls, anchor=ANCHOR):
    """Zemin sablonu geometrisi (sablon pikseli, y asagi). Saf hesap."""
    ax, ay = anchor
    half_w = (w + d) * (CELL_W // 4) * K                  # (W+D)*32 px * K  (yari genislik)
    half_h = (w + d) * (CELL_H // 4) * K                  # (W+D)*16 px * K  (yari yukseklik)
    diamond = {"left": (ax - half_w, ay), "top": (ax, ay - half_h),
               "right": (ax + half_w, ay), "bottom": (ax, ay + half_h)}
    box_w = (w + d) * 64 * FLOOR_WIDTH_FILL * K
    box_h = floor_height_wu(w, d, cls) * PPU * K
    base_y = ay + PIVOT_DEPTH * (w + d) * 16 * K
    box = {"left": ax - box_w / 2, "right": ax + box_w / 2,
           "top": base_y - box_h, "bottom": base_y}
    return {"diamond": diamond, "box": box, "anchor": anchor,
            "diamond_width_px": 2 * half_w, "box_w_px": box_w, "box_h_px": box_h}


def wall_geometry(side, cells=WALL_CELLS):
    """Duvar yuzu sablonu geometrisi. Sol yuz saga dogru yukselir (egim -0,5, y asagi),
    sag yuz saga dogru alcalir (+0,5). Saf hesap."""
    slope = -0.5 if side == "left" else 0.5
    span = cells * 64 * K                               # yatay uzunluk
    x0 = WALL_BASE_LEFT_X - span / 2
    x1 = WALL_BASE_LEFT_X + span / 2
    y0 = WALL_BASE_Y - slope * span / 2
    y1 = WALL_BASE_Y + slope * span / 2
    face_h = WALL_FACE_HEIGHT_WU * PPU * K
    obj_w = cells * 64 * WALL_WIDTH_FILL * K
    obj_h = WALL_OBJECT_HEIGHT_WU * PPU * K
    slot_c = WALL_MID_SLOT_CENTER_WU * PPU * K

    def y_at(x):
        return WALL_BASE_Y + slope * (x - WALL_BASE_LEFT_X)

    ox0 = WALL_BASE_LEFT_X - obj_w / 2
    ox1 = WALL_BASE_LEFT_X + obj_w / 2
    return {"slope": slope, "span_px": span,
            "base": ((x0, y0), (x1, y1)), "face_h_px": face_h,
            "object_box": {"x0": ox0, "x1": ox1,
                           "bottom0": y_at(ox0) - (slot_c - obj_h / 2),
                           "bottom1": y_at(ox1) - (slot_c - obj_h / 2),
                           "height_px": obj_h},
            "slot_center": (WALL_BASE_LEFT_X, WALL_BASE_Y - slot_c),
            "object_w_px": obj_w, "object_h_px": obj_h}


def _cross(draw, cx, cy, r=14):
    draw.line([(cx - r, cy), (cx + r, cy)], fill=LINE, width=LINE_W)
    draw.line([(cx, cy - r), (cx, cy + r)], fill=LINE, width=LINE_W)


def _poly(draw, pts, color, width=LINE_W):
    draw.line(list(pts) + [pts[0]], fill=color, width=width, joint="curve")


def render_floor(w, d, cls):
    g = floor_geometry(w, d, cls)
    im = Image.new("RGB", (SIZE, SIZE), BG)
    dr = ImageDraw.Draw(im)
    dia = g["diamond"]
    _poly(dr, [dia["left"], dia["top"], dia["right"], dia["bottom"]], LINE)
    # ayak izi hucre cizgileri (W x D hucre, 2:1 izgara)
    ax, ay = g["anchor"]
    # izgara cizgileri: sol-arka kenari boyunca W, sag-arka kenari boyunca D bolme
    left_v, top_v, right_v, bottom_v = dia["left"], dia["top"], dia["right"], dia["bottom"]
    for i in range(1, w):
        t = i / w
        p0 = (top_v[0] + (right_v[0] - top_v[0]) * t, top_v[1] + (right_v[1] - top_v[1]) * t)
        p1 = (left_v[0] + (bottom_v[0] - left_v[0]) * t, left_v[1] + (bottom_v[1] - left_v[1]) * t)
        dr.line([p0, p1], fill=GUIDE, width=1)
    for j in range(1, d):
        t = j / d
        p0 = (top_v[0] + (left_v[0] - top_v[0]) * t, top_v[1] + (left_v[1] - top_v[1]) * t)
        p1 = (right_v[0] + (bottom_v[0] - right_v[0]) * t, right_v[1] + (bottom_v[1] - right_v[1]) * t)
        dr.line([p0, p1], fill=GUIDE, width=1)
    b = g["box"]
    _poly(dr, [(b["left"], b["top"]), (b["right"], b["top"]),
               (b["right"], b["bottom"]), (b["left"], b["bottom"])], GUIDE, LINE_W)
    _cross(dr, ax, ay)
    return im


def render_wall(side):
    g = wall_geometry(side)
    im = Image.new("RGB", (SIZE, SIZE), BG)
    dr = ImageDraw.Draw(im)
    (x0, y0), (x1, y1) = g["base"]
    fh = g["face_h_px"]
    _poly(dr, [(x0, y0), (x1, y1), (x1, y1 - fh), (x0, y0 - fh)], LINE)
    ob = g["object_box"]
    _poly(dr, [(ob["x0"], ob["bottom0"]), (ob["x1"], ob["bottom1"]),
               (ob["x1"], ob["bottom1"] - ob["height_px"]),
               (ob["x0"], ob["bottom0"] - ob["height_px"])], GUIDE, LINE_W)
    cx, cy = g["slot_center"]
    _cross(dr, cx, cy)
    return im


def template_files():
    names = []
    for w, d, cls in FLOOR_SET:
        names.append("angle_%dx%d_%s.png" % (w, d, cls))
    for side in WALL_SET:
        names.append("angle_wall_%s.png" % side)
    return names


def render(name):
    """Dosya adina gore goruntuyu uretir."""
    stem = name[:-4] if name.endswith(".png") else name
    if stem.startswith("angle_wall_"):
        return render_wall(stem[len("angle_wall_"):])
    dims, cls = stem[len("angle_"):].rsplit("_", 1)
    w, d = (int(v) for v in dims.split("x"))
    return render_floor(w, d, cls)


def save(im, path):
    # Pillow PNG'ye zaman damgasi yazmaz; ayni goruntu ayni bayti verir.
    im.save(path, format="PNG", optimize=True)


def main(argv=None):
    parser = argparse.ArgumentParser(description="Nano Banana aci sablonlari")
    here = os.path.dirname(os.path.abspath(__file__))
    default_out = os.path.normpath(os.path.join(here, "..", "..", "docs", "art", "templates"))
    parser.add_argument("--out", default=default_out)
    args = parser.parse_args(argv)
    os.makedirs(args.out, exist_ok=True)
    for name in template_files():
        path = os.path.join(args.out, name)
        save(render(name), path)
        print("%s  %d bayt" % (path, os.path.getsize(path)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
