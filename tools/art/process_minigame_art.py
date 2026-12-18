#!/usr/bin/env python3
"""P10 + P11A mini-game sanatini hedef boyut/orana normalize eder.

Girdiler salt okunur harici klasorlerden gelir (P10 JPEG/PNG batch + P11A
teslim klasoru). Cikti dogrudan Assets/_Project/Art/Generated altina yazilir;
yeni PNG'ler icin mevcut proje .meta semasiyla single/multiple sprite .meta
uretilir. Mevcut .meta dosyalarina dokunulmaz.

Kullanim:
    python tools/art/process_minigame_art.py ^
        --p10-dir <P10_agy_batch1/images> ^
        --p11a-dir <P11A_minigames> ^
        --out-dir Assets/_Project/Art/Generated
"""
from __future__ import annotations

import argparse
import hashlib
import math
import os
import sys
from collections import deque

import numpy as np
from PIL import Image, ImageFilter


# ------------------------------------------------------------------ ortak yardimcilar

def load_rgba(path):
    return Image.open(path).convert("RGBA")


def load_rgb(path):
    return Image.open(path).convert("RGB")


def clean_alpha(im, dust=8):
    """Dusuk alfa tozunu temizler; tamamen seffaf piksellerin RGB'sini sifirlar."""
    arr = np.array(im.convert("RGBA"))
    a = arr[:, :, 3]
    zero = a <= dust
    arr[zero] = 0
    arr[a == 255, 3] = 255
    return Image.fromarray(arr, "RGBA")


def alpha_bbox(im, thresh=16):
    a = np.array(im.convert("RGBA"))[:, :, 3]
    ys, xs = np.where(a >= thresh)
    if len(xs) == 0:
        return None
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1


def fit_content(im, canvas_w, canvas_h, max_w, max_h, dust=8):
    """Alpha içerigini kirpip orantili olarak max_w x max_h kutusuna sigdirir, tuvale ortalar."""
    im = clean_alpha(im, dust)
    bbox = alpha_bbox(im)
    if bbox is None:
        return Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
    content = im.crop(bbox)
    cw, ch = content.size
    scale = min(max_w / float(cw), max_h / float(ch))
    nw, nh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
    content = content.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
    canvas.alpha_composite(content, ((canvas_w - nw) // 2, (canvas_h - nh) // 2))
    return clean_alpha(canvas, dust)


def center_on_canvas(content, canvas_w, canvas_h, cx, cy):
    canvas = Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
    x = int(round(cx - content.size[0] * 0.5))
    y = int(round(cy - content.size[1] * 0.5))
    canvas.alpha_composite(content, (x, y))
    return canvas


def save_png(im, path, opaque=False):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if opaque:
        im.convert("RGB").save(path, "PNG", optimize=True)
    else:
        im.convert("RGBA").save(path, "PNG", optimize=True)


# ------------------------------------------------------------------ Unity .meta uretimi

SINGLE_META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: {bl}, y: {bb}, z: {br}, w: {bt}}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

SHEET_HEADER = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable:
{idtable}
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 2
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites:
{sprites}
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable:
{nametable}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def deterministic_guid(asset_name):
    return hashlib.md5(("HouseEdge|" + asset_name).encode("utf-8")).hexdigest()


def write_single_meta(png_path, border=(0, 0, 0, 0)):
    asset_name = os.path.basename(png_path)[:-4]
    guid = deterministic_guid(asset_name)
    text = SINGLE_META.format(guid=guid, bl=border[0], bb=border[1], br=border[2], bt=border[3])
    with open(png_path + ".meta", "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def write_sheet_meta(png_path, slices):
    """slices: [(name, x, y, w, h)] Unity koordinati (sol-alt orijin)."""
    asset_name = os.path.basename(png_path)[:-4]
    guid = deterministic_guid(asset_name)
    base_internal = -6000000000000000000
    ids = []
    for i, sl in enumerate(slices):
        ids.append(base_internal + i * 101)
    idtable_lines = []
    for sl, iid in zip(slices, ids):
        idtable_lines.append("  - first:\n      213: %d\n    second: %s" % (iid, sl[0]))
    sprite_blocks = []
    nametable_lines = []
    for sl, iid in zip(slices, ids):
        name, x, y, w, h = sl
        sid = hashlib.md5((asset_name + "|" + name).encode("utf-8")).hexdigest()
        nametable_lines.append("      %s: %d" % (name, iid))
        sprite_blocks.append(
            """    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {x}
        y: {y}
        width: {w}
        height: {h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData: 
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sid}
      internalID: {iid}
      vertices: []
      indices: 
      edges: []
      weights: []
      secondaryTextures: []
      spriteCustomMetadata:
        entries: []""".format(name=name, x=x, y=y, w=w, h=h, sid=sid, iid=iid))
    text = SHEET_HEADER.format(
        guid=guid,
        idtable="\n".join(idtable_lines),
        sprites="\n".join(sprite_blocks),
        nametable="\n".join(nametable_lines),
    )
    with open(png_path + ".meta", "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


# ------------------------------------------------------------------ P10 islemleri

def process_p10(p10_dir, out_dir):
    # Ortak kabuk arka plani: 1920x1080 opak.
    shell = load_rgb(os.path.join(p10_dir, "casino_shell_bg.jpg"))
    shell = shell.resize((1920, 1080), Image.Resampling.LANCZOS)
    save_png(shell, os.path.join(out_dir, "casino_shell_bg.png"), opaque=True)
    write_single_meta(os.path.join(out_dir, "casino_shell_bg.png"))

    # Marquee panel cercevesi: 1344x756 opak (kaynak hedef boyutta).
    frame = load_rgb(os.path.join(p10_dir, "mg_marquee_panel_frame.jpg"))
    if frame.size != (1344, 756):
        frame = frame.resize((1344, 756), Image.Resampling.LANCZOS)
    save_png(frame, os.path.join(out_dir, "mg_marquee_panel_frame.png"), opaque=True)
    write_single_meta(os.path.join(out_dir, "mg_marquee_panel_frame.png"))

    # Amblemler: 512x512 seffaf, icerik en fazla 480 px (dikey/yatay orantili).
    for name in ("mg_emblem_hilo", "mg_emblem_roulette", "mg_emblem_lucky_slots", "mg_emblem_blackjack"):
        im = load_rgba(os.path.join(p10_dir, name + ".png"))
        out = fit_content(im, 512, 512, 480, 480)
        save_png(out, os.path.join(out_dir, name + ".png"))
        write_single_meta(os.path.join(out_dir, name + ".png"))


# ------------------------------------------------------------------ P11A rulet

def process_wheel(src, dst):
    im = clean_alpha(load_rgba(src))
    # Yesil 0 cebi 12:00'dan +4.86 derece sagi gösteriyor; merkezi 12:00'a al.
    rotated = im.rotate(4.85, resample=Image.Resampling.BICUBIC, expand=True)
    rotated = clean_alpha(rotated)
    bbox = alpha_bbox(rotated)
    content = rotated.crop(bbox)
    # Icerik dairesini 1024 tuvalin %92'sine (942 px) sigdir, ortala.
    content = content.resize((942, 942), Image.Resampling.LANCZOS)
    canvas = center_on_canvas(content, 1024, 1024, 512, 512)
    canvas = clean_alpha(canvas)
    save_png(canvas, dst)
    write_single_meta(dst)
    return canvas


def process_linear_sprite(src, dst, canvas, size, content_box):
    im = clean_alpha(load_rgba(src))
    out = fit_content(im, canvas, canvas, content_box[0], content_box[1])
    save_png(out, dst)
    write_single_meta(dst)


def process_roulette_felt(src, dst):
    im = load_rgba(src)
    # P11A grid konumlarini kodun 1240x660 hucre yerlesimine esleyen afin donusum.
    sx = 0.46352
    tx = -8.85
    sy = 0.44115
    ty = -13.23
    data = (1.0 / sx, 0.0, -tx / sx, 0.0, 1.0 / sy, -ty / sy)
    out = im.transform((1240, 660), Image.Transform.AFFINE, data, resample=Image.Resampling.BICUBIC)
    arr = np.array(out)
    a = arr[:, :, 3]
    arr[a <= 8] = 0
    arr[a >= 250, 3] = 255
    out = Image.fromarray(arr, "RGBA")
    save_png(out, dst)
    write_single_meta(dst)
    return out


# ------------------------------------------------------------------ P11A kartlar

def process_card_court_sheet(src, dst):
    im = clean_alpha(load_rgba(src))
    # Raw 3x2 kart hucreleri (alpha satir/sutun araliklariyla olculdu).
    col_runs = [(81, 663), (733, 1315), (1385, 1967)]
    row_runs = [(117, 986), (1062, 1931)]
    sheet = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    for r, (y0, y1) in enumerate(row_runs):
        for c, (x0, x1) in enumerate(col_runs):
            card = im.crop((x0, y0, x1, y1)).resize((256, 360), Image.Resampling.LANCZOS)
            sheet.alpha_composite(card, (104 + c * 280, 140 + r * 384))
    sheet = clean_alpha(sheet)
    save_png(sheet, dst)
    write_single_meta(dst)
    return sheet


def process_card_back(src, dst):
    im = clean_alpha(load_rgba(src))
    out = fit_content(im, 512, 720, 508, 716)
    save_png(out, dst)
    write_single_meta(dst)


# ------------------------------------------------------------------ P11A slot

def process_slot_cabinet(src, dst):
    im = clean_alpha(load_rgba(src))
    out = im.resize((1200, 1300), Image.Resampling.LANCZOS)
    out = clean_alpha(out)
    save_png(out, dst)
    write_single_meta(dst)


SLOT_SLICE_NAMES = [
    "mg_slot_cherry", "mg_slot_lemon", "mg_slot_bell", "mg_slot_bar", "mg_slot_seven", "mg_slot_diamond",
]
SLOT_SLICE_ALT_NAMES = [
    "mg_slot_cherry_alt", "mg_slot_lemon_alt", "mg_slot_bell_alt",
    "mg_slot_bar_alt", "mg_slot_seven_alt", "mg_slot_diamond_alt",
]


def process_slot_symbols(src, dst):
    im = clean_alpha(load_rgba(src))
    W, H = im.size
    sheet = Image.new("RGBA", (1344, 756), (0, 0, 0, 0))
    cell_w, cell_h = 224, 378
    slice_size = 200
    content_box = 164
    slices = []
    xs = [int(round(c * W / 6.0)) for c in range(7)]
    ys = [int(round(r * H / 2.0)) for r in range(3)]
    for r in range(2):
        for c in range(6):
            cell = im.crop((xs[c], ys[r], xs[c + 1], ys[r + 1]))
            bbox = alpha_bbox(cell, 32)
            content = cell.crop(bbox)
            cw, ch = content.size
            scale = min(content_box / float(cw), content_box / float(ch))
            nw, nh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
            content = content.resize((nw, nh), Image.Resampling.LANCZOS)
            cx = c * cell_w + cell_w // 2
            cy = r * cell_h + cell_h // 2
            sheet.alpha_composite(content, (cx - nw // 2, cy - nh // 2))
            # Meta dilimi: 200x200 kare (icerik ortada, 18 px guvenli bosluk).
            sx = cx - slice_size // 2
            sy_top = cy - slice_size // 2
            y_bottom = 756 - (sy_top + slice_size)
            name = SLOT_SLICE_NAMES[c] if r == 0 else SLOT_SLICE_ALT_NAMES[c]
            slices.append((name, sx, y_bottom, slice_size, slice_size))
    sheet = clean_alpha(sheet, 4)
    save_png(sheet, dst)
    write_sheet_meta(dst, slices)
    return sheet


# ------------------------------------------------------------------ P11A barbut

DICE_SLICE_NAMES = ["mg_die_1", "mg_die_2", "mg_die_3", "mg_die_4", "mg_die_5", "mg_die_6"]


def process_dice_sheet(src, dst):
    im = clean_alpha(load_rgba(src))
    W, H = im.size
    sheet = Image.new("RGBA", (1536, 1024), (0, 0, 0, 0))
    cell = 512
    xs = [int(round(c * W / 3.0)) for c in range(4)]
    ys = [int(round(r * H / 2.0)) for r in range(3)]
    slices = []
    for r in range(2):
        for c in range(3):
            part = im.crop((xs[c], ys[r], xs[c + 1], ys[r + 1]))
            bbox = alpha_bbox(part, 16)
            die = part.crop(bbox)
            dw, dh = die.size
            scale = min(448.0 / dw, 448.0 / dh)
            nw, nh = max(1, int(round(dw * scale))), max(1, int(round(dh * scale)))
            die = die.resize((nw, nh), Image.Resampling.LANCZOS)
            sheet.alpha_composite(die, (c * cell + (cell - nw) // 2, r * cell + (cell - nh) // 2))
            idx = r * 3 + c
            y_bottom = 1024 - (r * cell + cell)
            slices.append((DICE_SLICE_NAMES[idx], c * cell, y_bottom, cell, cell))
    sheet = clean_alpha(sheet, 4)
    save_png(sheet, dst)
    write_sheet_meta(dst, slices)
    return sheet


def _resize_rgba_premultiplied(im, size):
    """RGBA'yi alfa ile carpip LANCZOS ile kucultur; saydam kenarda koyu hale olmaz."""
    arr = np.array(im.convert("RGBA")).astype(np.float32)
    alpha = arr[:, :, 3:4] / 255.0
    prem = np.concatenate([arr[:, :, :3] * alpha, arr[:, :, 3:4]], axis=2)
    chans = []
    for c in range(4):
        ch = Image.fromarray(np.clip(prem[:, :, c], 0, 255).astype(np.uint8), "L")
        chans.append(np.array(ch.resize(size, Image.Resampling.LANCZOS)).astype(np.float32))
    out_a = chans[3]
    out_rgb = np.stack(chans[0:3], axis=2) / np.maximum((out_a / 255.0)[:, :, None], 1e-3)
    out = np.concatenate([np.clip(out_rgb, 0, 255), out_a[:, :, None]], axis=2).astype(np.uint8)
    out[out[:, :, 3] < 4] = 0
    return Image.fromarray(out, "RGBA")


def derive_barbut_dice_tray(table_im, canvas_w=440, canvas_h=150, margin=2):
    """Barbut masa gorselinden seffaf zeminli tepsi sprite'i turetir.

    Kaynak tablada cuha + kesikli sari kilavuz cerceve pişmiş durumdadir; eski
    dilim bunlarla birlikte kesiliyordu (opak yesil dikdortgen yama). Burada
    yalniz tepsi (ahsa cerceve), zar kabi ve iki fis/yuvarlak (buyuk bagli
    bilesenler) secilir; cuha, kesikli cizgi ve masa cercevesi seffaf kalir.
    Tepsinin ici de seffaftir; oyunun kendi cuhasi arkadan gorunur.
    """
    rgb_full = np.array(table_im.convert("RGB"))
    arr = rgb_full.astype(np.int16)
    H, W = arr.shape[:2]
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    # Cuha (yesil baskin; uzerindeki koyu golsler dahil) arka plan sayilir.
    felt = (g > r + 8) & (g >= b + 2) & (g > 35)
    fg = ~felt
    # Arama bolgesi: masa ahsa cercevesinin icinde kalan cuha alani.
    x0, x1 = int(round(W * 0.08)), int(round(W * 0.94))
    y0, y1 = int(round(H * 0.21)), int(round(H * 0.86))
    reg = fg[y0:y1, x0:x1]
    rh, rw = reg.shape
    lab = np.zeros((rh, rw), np.int32)
    keep = np.zeros((H, W), bool)
    cur = 0
    for yy in range(rh):
        for xx in range(rw):
            if not reg[yy, xx] or lab[yy, xx]:
                continue
            cur += 1
            q = deque([(yy, xx)])
            lab[yy, xx] = cur
            pts = []
            touches_border = False
            while q:
                cy, cx = q.popleft()
                pts.append((cy, cx))
                if cx == 0 or cy == 0 or cx == rw - 1 or cy == rh - 1:
                    touches_border = True
                for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    ny, nx = cy + dy, cx + dx
                    if 0 <= ny < rh and 0 <= nx < rw and reg[ny, nx] and not lab[ny, nx]:
                        lab[ny, nx] = cur
                        q.append((ny, nx))
            if len(pts) < 1200 or touches_border:
                continue  # kesikli cizgi parcalari / masa cercevesi
            min_x = min(p[1] for p in pts) + x0
            min_y = min(p[0] for p in pts) + y0
            max_y = max(p[0] for p in pts) + y0
            if len(pts) < 4000 and min_x > W * 0.72 and min_y > H * 0.68 and max_y > H * 0.78:
                continue  # kucuk tebesir cubugu: kadraj oranini bozmasin
            for py, px in pts:
                keep[py + y0, px + x0] = True
    if not keep.any():
        return Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
    ys, xs = np.where(keep)
    bx0, bx1, by0, by1 = int(xs.min()), int(xs.max()) + 1, int(ys.min()), int(ys.max()) + 1
    pad = 12
    cx0, cx1 = max(0, bx0 - pad), min(W, bx1 + pad)
    cy0, cy1 = max(0, by0 - pad), min(H, by1 + pad)
    obj = keep[cy0:cy1, cx0:cx1]
    rgb = rgb_full[cy0:cy1, cx0:cx1]
    h, w = obj.shape
    # Yumusak temas golgesi: nesne silueti (+4,+6 px kaydirilmis) blur x 0.42.
    m_img = Image.fromarray((obj * 255).astype(np.uint8), "L")
    sh_arr = np.array(m_img.filter(ImageFilter.GaussianBlur(7))).astype(np.float32) / 255.0
    sh_arr = np.roll(sh_arr, 6, axis=0)
    sh_arr = np.roll(sh_arr, 4, axis=1)
    rgba = np.zeros((h, w, 4), np.uint8)
    rgba[:, :, 3] = np.clip(sh_arr * 255.0 * 0.42, 0, 255).astype(np.uint8)
    rgba[obj, 0:3] = rgb[obj]
    rgba[obj, 3] = 255
    src = Image.fromarray(rgba, "RGBA")
    alpha = rgba[:, :, 3]
    ys, xs = np.where(alpha > 0)
    src = src.crop((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
    sw, sh = src.size
    scale = min((canvas_w - 2 * margin) / float(sw), (canvas_h - 2 * margin) / float(sh))
    nw = max(1, int(round(sw * scale)))
    nh = max(1, int(round(sh * scale)))
    small = _resize_rgba_premultiplied(src, (nw, nh))
    canvas = Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
    canvas.alpha_composite(small, ((canvas_w - nw) // 2, (canvas_h - nh) // 2))
    return canvas


def process_barbut_table_tray(src, dst):
    im = load_rgba(src)
    im = im.resize((1344, 756), Image.Resampling.LANCZOS)
    arr = np.array(im)
    arr[:, :, 3] = 255
    out = Image.fromarray(arr, "RGBA")
    save_png(out, dst)
    write_single_meta(dst)

    # Street barbut zar tepsisi (440x150 rect): cuha/kilavuz cizgisi seffaf,
    # yalniz tepsi + zar kabi + fisler; 2.93:1 oran korunur.
    tray = derive_barbut_dice_tray(out)
    out2 = os.path.join(os.path.dirname(dst), "mg_barbut_dice_tray_a.png")
    save_png(tray, out2)
    # Border 0: Image.Type.Sliced esit/non-uniform esneme yapmaz; oran birebir.
    write_single_meta(out2)
    return out


# ------------------------------------------------------------------ P11A VFX

def remove_bottom_touching_components(cell):
    """Hucrenin alt kenarina dayanan (kadrajda kesilmis) parcalari siler."""
    arr = np.array(cell)
    alpha = arr[:, :, 3]
    mask = alpha > 32
    h, w = mask.shape
    seen = np.zeros_like(mask, bool)
    for yy in range(h):
        for xx in range(w):
            if not mask[yy, xx] or seen[yy, xx]:
                continue
            q = deque([(yy, xx)])
            seen[yy, xx] = True
            pts = []
            touches_bottom = False
            while q:
                cy, cx = q.popleft()
                pts.append((cy, cx))
                if cy >= h - 1:
                    touches_bottom = True
                for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    ny, nx = cy + dy, cx + dx
                    if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        q.append((ny, nx))
            if touches_bottom:
                for cy, cx in pts:
                    arr[cy, cx] = 0
    return Image.fromarray(arr, "RGBA")


def recolor_green_chips(cell):
    arr = np.array(cell).astype(np.float32)
    rgb = arr[:, :, :3]
    al = arr[:, :, 3]
    r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
    mask = (al > 0) & (g > r * 1.06) & (g > b * 1.06) & (g > 38)
    r2 = np.clip(g * 1.55, 0, 255)
    g2 = np.clip(g * 0.98 + r * 0.15, 0, 255)
    b2 = np.clip(g * 0.38, 0, 255)
    rgb[:, :, 0] = np.where(mask, r2, r)
    rgb[:, :, 1] = np.where(mask, g2, g)
    rgb[:, :, 2] = np.where(mask, b2, b)
    arr[:, :, :3] = rgb
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def process_vfx_sheet(src, dst, names, fix_coin_bottom=False, recolor_green=False):
    im = load_rgba(src)
    W, H = im.size
    sheet = Image.new("RGBA", (1344, 756), (0, 0, 0, 0))
    cell_w, cell_h = 336, 378
    safe_w, safe_h = cell_w - 32, cell_h - 32
    xs = [int(round(c * W / 4.0)) for c in range(5)]
    ys = [int(round(r * H / 2.0)) for r in range(3)]
    slices = []
    for r in range(2):
        for c in range(4):
            cell = im.crop((xs[c], ys[r], xs[c + 1], ys[r + 1]))
            if fix_coin_bottom:
                cell = remove_bottom_touching_components(cell)
            if recolor_green:
                cell = recolor_green_chips(cell)
            # Temizle, icerigi kirp, 2x kaynaktan yarim olcege (hedef 1x) indir.
            cell = clean_alpha(cell)
            bbox = alpha_bbox(cell, 16)
            if bbox is None:
                content = Image.new("RGBA", (1, 1), (0, 0, 0, 0))
            else:
                content = cell.crop(bbox)
            cw, ch = content.size
            scale = 0.5
            if cw * scale > safe_w:
                scale = safe_w / float(cw)
            if ch * scale > safe_h:
                scale = min(scale, safe_h / float(ch))
            nw, nh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
            content = content.resize((nw, nh), Image.Resampling.LANCZOS)
            cx = c * cell_w + cell_w // 2
            cy = r * cell_h + cell_h // 2
            sheet.alpha_composite(content, (cx - nw // 2, cy - nh // 2))
            idx = r * 4 + c
            y_bottom = 756 - (r * cell_h + cell_h)
            slices.append((names[idx], c * cell_w, y_bottom, cell_w, cell_h))
    sheet = clean_alpha(sheet, 4)
    save_png(sheet, dst)
    write_sheet_meta(dst, slices)
    return sheet


VFX_FRAME_NAMES = {
    "mg_vfx_confetti_gold_sheet_a.png": ["mg_vfx_confetti_gold_%d" % i for i in range(1, 9)],
    "mg_vfx_coin_burst_sheet_a.png": ["mg_vfx_coin_burst_%d" % i for i in range(1, 9)],
    "mg_vfx_star_sparkle_sheet_a.png": ["mg_vfx_star_sparkle_%d" % i for i in range(1, 9)],
    "mg_vfx_chip_scatter_sheet_a.png": ["mg_vfx_chip_scatter_%d" % i for i in range(1, 9)],
}


def process_flash(src, dst, content_size):
    im = clean_alpha(load_rgba(src))
    out = fit_content(im, 1024, 1024, content_size, content_size)
    save_png(out, dst)
    write_single_meta(dst)


# ------------------------------------------------------------------ P11A arka planlar

def darken_center(im, strength=0.76, color=(20, 28, 43)):
    arr = np.array(im.convert("RGB")).astype(np.float32)
    h, w = arr.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    nx = (xx / (w - 1) - 0.5) / 0.33
    ny = (yy / (h - 1) - 0.5) / 0.31
    # Yumusak koseli dikdortgen mesafesi (superellipse benzeri).
    d = np.sqrt(nx * nx + ny * ny)
    t = np.clip((d - 0.55) / 0.75, 0.0, 1.0)
    feather = t * t * (3.0 - 2.0 * t)
    alpha = strength * (1.0 - feather)
    col = np.array(color, dtype=np.float32).reshape(1, 1, 3)
    out = arr * (1.0 - alpha[:, :, None]) + col * alpha[:, :, None]
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGB")


def process_backgrounds(p11a_dir, out_dir):
    specs = [
        ("mg_bg_hilo_table_a.png", None),
        ("mg_bg_roulette_scene_a.png", None),
        ("mg_bg_blackjack_table_a.png", None),
        ("mg_bg_barbut_corner_a.png", 0.86),
    ]
    for name, dark in specs:
        im = load_rgb(os.path.join(p11a_dir, name))
        im = im.resize((1920, 1080), Image.Resampling.LANCZOS)
        if dark is not None:
            im = darken_center(im, dark)
        dst = os.path.join(out_dir, name)
        save_png(im, dst, opaque=True)
        write_single_meta(dst)


# ------------------------------------------------------------------ ana

def main(argv=None):
    parser = argparse.ArgumentParser()
    parser.add_argument("--p10-dir", required=True)
    parser.add_argument("--p11a-dir", required=True)
    parser.add_argument("--out-dir", required=True)
    args = parser.parse_args(argv)
    out = args.out_dir
    os.makedirs(out, exist_ok=True)

    process_p10(args.p10_dir, out)

    p11a = args.p11a_dir
    wheel = process_wheel(os.path.join(p11a, "mg_roulette_wheel_base_a.png"),
                          os.path.join(out, "mg_roulette_wheel_base_a.png"))
    process_linear_sprite(os.path.join(p11a, "mg_roulette_ball_a.png"),
                          os.path.join(out, "mg_roulette_ball_a.png"), 256, 256, (187, 187))
    process_linear_sprite(os.path.join(p11a, "mg_roulette_pointer_a.png"),
                          os.path.join(out, "mg_roulette_pointer_a.png"), 256, 256, (154, 154))
    process_linear_sprite(os.path.join(p11a, "mg_roulette_hub_a.png"),
                          os.path.join(out, "mg_roulette_hub_a.png"), 512, 512, (460, 460))
    process_roulette_felt(os.path.join(p11a, "mg_roulette_felt_table_a.png"),
                          os.path.join(out, "mg_roulette_felt_table_a.png"))

    process_card_court_sheet(os.path.join(p11a, "mg_card_court_sheet_a.png"),
                             os.path.join(out, "mg_card_court_sheet_a.png"))
    process_card_back(os.path.join(p11a, "mg_card_back_a.png"),
                      os.path.join(out, "mg_card_back_a.png"))

    process_slot_cabinet(os.path.join(p11a, "mg_slot_cabinet_body_a.png"),
                         os.path.join(out, "mg_slot_cabinet_body_a.png"))
    process_slot_symbols(os.path.join(p11a, "mg_slot_symbols_sheet_a.png"),
                         os.path.join(out, "mg_slot_symbols_sheet_a.png"))

    process_dice_sheet(os.path.join(p11a, "mg_barbut_dice_sheet_a.png"),
                       os.path.join(out, "mg_barbut_dice_sheet_a.png"))
    process_barbut_table_tray(os.path.join(p11a, "mg_barbut_table_tray_a.png"),
                              os.path.join(out, "mg_barbut_table_tray_a.png"))

    for fname in ("mg_vfx_confetti_gold_sheet_a.png", "mg_vfx_star_sparkle_sheet_a.png"):
        process_vfx_sheet(os.path.join(p11a, fname), os.path.join(out, fname), VFX_FRAME_NAMES[fname])
    process_vfx_sheet(os.path.join(p11a, "mg_vfx_coin_burst_sheet_a.png"),
                      os.path.join(out, "mg_vfx_coin_burst_sheet_a.png"),
                      VFX_FRAME_NAMES["mg_vfx_coin_burst_sheet_a.png"], fix_coin_bottom=True)
    process_vfx_sheet(os.path.join(p11a, "mg_vfx_chip_scatter_sheet_a.png"),
                      os.path.join(out, "mg_vfx_chip_scatter_sheet_a.png"),
                      VFX_FRAME_NAMES["mg_vfx_chip_scatter_sheet_a.png"], recolor_green=True)

    process_flash(os.path.join(p11a, "mg_vfx_win_flash_a.png"),
                  os.path.join(out, "mg_vfx_win_flash_a.png"), 922)
    process_flash(os.path.join(p11a, "mg_vfx_loss_flash_a.png"),
                  os.path.join(out, "mg_vfx_loss_flash_a.png"), 922)

    process_backgrounds(p11a, out)

    # Oz-denetim: yesil 0 cebi 12:00 merkezli mi?
    arr = np.array(wheel)
    cx = cy = 511.5
    r = 0.60 * 512
    angs = []
    for deg in np.arange(0, 360, 0.05):
        rad = math.radians(deg)
        x = int(round(cx + math.sin(rad) * r))
        y = int(round(cy - math.cos(rad) * r))
        if not (0 <= x < 1024 and 0 <= y < 1024):
            continue
        px = arr[y, x]
        if px[1] > 105 and px[0] < 95 and px[3] > 200 and px[1] > px[0] * 1.4:
            angs.append(deg if deg <= 180 else deg - 360)
    if angs:
        center = (min(angs) + max(angs)) * 0.5
        print("wheel green center angle: %.2f deg" % center)
    print("Normalize tamam:", out)
    return 0


if __name__ == "__main__":
    sys.exit(main())
