#!/usr/bin/env python3
"""UI-2: Kenney UI Pack (CC0) parcalarini HUD paletine (krem-altin-lacivert) uyarlar.

Yaptigi is:
  1. Secilen orijinal Kenney parcalarini (Double = 2x cozunurluk) oldugu gibi
     Assets/_Project/Art/KenneyUI/Original/<Renk>/Double/ altina kopyalar.
  2. License.txt (CC0) dosyasini Assets/_Project/Art/KenneyUI/ altina kopyalar.
  3. Secilen parcalari parlaklik eslemeli palet donusumuyle yeniden renklendirip
     Assets/_Project/Art/KenneyUI/ altina kenney_hud_*.png olarak yazar.
  4. Her PNG icin 9-slice spriteBorder (Double 384x128 -> 24 px), PPU 200,
     mipmap kapali, filtre bilinear, sikistirmasiz TextureImporter .meta dosyasi
     uretir; klasor ve License.txt .meta dosyalarini da tamamlar.

Kullanim:
  python tools/art/kenney_hud_palette.py
  python tools/art/kenney_hud_palette.py --source "C:/.../kenney_ui_pack/x" --root .
  python tools/art/kenney_hud_palette.py --check   (dosyaya yazmaz, rapor verir)
"""

from __future__ import annotations

import argparse
import hashlib
import shutil
import sys
from pathlib import Path

from PIL import Image

DEFAULT_SOURCE = r"C:/Users/tuna9/AppData/Local/Temp/opencode/downloads/kenney_ui_pack/x"
DEST_REL = "Assets/_Project/Art/KenneyUI"
PPU = 200
SLICE_BORDER = 24  # Double 384x128 duzgende kose + cerceve dilimi

# (kaynak hex, hedef hex) eslesmeleri; kaynak palet renkleri arasindaki
# anti-alias karisimlari RGB dogru parcasina izdusurulerek eslenir.
RECIPES = [
    {
        "out": "kenney_hud_panel.png",
        "src": "Grey/Double/button_rectangle_depth_border.png",
        "border": 24,
        "anchors": [
            ("#666880", "#8A5E14"),  # alt golge dudagi -> koyu altin kontur (InkGold)
            ("#989AAF", "#F4F1E8"),  # dolgu -> Cream100
            ("#DADCE7", "#C9A45C"),  # dis cerceve -> GoldBorder
            ("#FFFFFF", "#FFFDF6"),  # ic isik -> sicak beyaz
        ],
    },
    {
        "out": "kenney_hud_button.png",
        "src": "Grey/Double/button_rectangle_border.png",
        "border": 24,
        "anchors": [
            ("#989AAF", "#F4F1E8"),  # dolgu -> Cream100
            ("#DADCE7", "#C9A45C"),  # dis cerceve -> GoldBorder
            ("#FFFFFF", "#FFFDF6"),  # ic isik -> sicak beyaz
        ],
    },
    {
        "out": "kenney_hud_gold.png",
        "src": "Yellow/Double/button_rectangle_depth_flat.png",
        "border": 24,
        "anchors": [
            ("#B48000", "#8A5E14"),
            ("#DEA312", "#E7A24A"),
            ("#FFCC00", "#F6C34E"),
            ("#FFEA9C", "#FDE7A8"),
        ],
    },
    {
        "out": "kenney_hud_danger.png",
        "src": "Red/Double/button_rectangle_depth_flat.png",
        "border": 24,
        "anchors": [
            ("#871023", "#5E1B18"),
            ("#CD0B2A", "#8E2A26"),
            ("#EE2747", "#B8413A"),
            ("#FF627B", "#E07A6E"),
        ],
    },
    {
        "out": "kenney_hud_chip.png",
        "src": "Grey/Double/button_round_flat.png",
        "border": 0,
        "anchors": [
            ("#989AAF", "#C9A45C"),
            ("#DADCE7", "#F4F1E8"),
            ("#FFFFFF", "#FFFDF6"),
        ],
    },
    {
        "out": "kenney_hud_flat.png",
        "src": "Grey/Double/button_rectangle_flat.png",
        "border": 24,
        "anchors": [
            ("#989AAF", "#D2D2D2"),
            ("#DADCE7", "#FFFFFF"),
            ("#FFFFFF", "#FFFFFF"),
        ],
    },
    {
        "out": "kenney_hud_star.png",
        "src": "Yellow/Double/star.png",
        "border": 0,
        "anchors": [
            ("#B48000", "#8A5E14"),
            ("#FFD327", "#F6C34E"),
        ],
    },
]


def hex_to_rgb(value: str) -> tuple[int, int, int]:
    value = value.lstrip("#")
    return int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16)


def lum(rgb: tuple[int, int, int]) -> float:
    return 0.299 * rgb[0] + 0.587 * rgb[1] + 0.114 * rgb[2]


def build_ramp(anchors):
    stops = []
    for src_hex, dst_hex in anchors:
        s = hex_to_rgb(src_hex)
        d = hex_to_rgb(dst_hex)
        stops.append((s, d))
    return stops


def map_rgb(rgb: tuple[int, int, int], stops) -> tuple[int, int, int]:
    """Her pikseli kaynak palet renklerinin olusturdugu renk dogrusu parcalarina
    izduser; boylece iki komsu palet rengi arasindaki anti-alias karisimlari
    hedef renkler arasinda ayni oranla eslenir (luminans sirasi ters olsa da)."""
    best_err = None
    best_rgb = stops[0][1]
    px, py, pz = rgb
    for i in range(len(stops)):
        a, ta = stops[i]
        # Tek renge yakinlik (saf palet rengi)
        err = (px - a[0]) ** 2 + (py - a[1]) ** 2 + (pz - a[2]) ** 2
        if best_err is None or err < best_err:
            best_err = err
            best_rgb = ta
        for j in range(i + 1, len(stops)):
            b, tb = stops[j]
            vx, vy, vz = b[0] - a[0], b[1] - a[1], b[2] - a[2]
            denom = vx * vx + vy * vy + vz * vz
            if denom == 0:
                continue
            t = ((px - a[0]) * vx + (py - a[1]) * vy + (pz - a[2]) * vz) / denom
            if t < 0.0:
                t = 0.0
            elif t > 1.0:
                t = 1.0
            cx = a[0] + vx * t
            cy = a[1] + vy * t
            cz = a[2] + vz * t
            err = (px - cx) ** 2 + (py - cy) ** 2 + (pz - cz) ** 2
            if err < best_err:
                best_err = err
                best_rgb = (
                    round(ta[0] + (tb[0] - ta[0]) * t),
                    round(ta[1] + (tb[1] - ta[1]) * t),
                    round(ta[2] + (tb[2] - ta[2]) * t),
                )
    return best_rgb


def recolor(src: Path, dst: Path, anchors) -> None:
    stops = build_ramp(anchors)
    image = Image.open(src).convert("RGBA")
    pixels = image.load()
    w, h = image.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = pixels[x, y]
            if a == 0:
                pixels[x, y] = (0, 0, 0, 0)
                continue
            nr, ng, nb = map_rgb((r, g, b), stops)
            pixels[x, y] = (nr, ng, nb, a)
    dst.parent.mkdir(parents=True, exist_ok=True)
    image.save(dst, format="PNG", optimize=True)


def deterministic_guid(rel_path: str) -> str:
    return hashlib.md5(("HouseEdge.KenneyUI:" + rel_path.replace("\\", "/")).encode("utf-8")).hexdigest()


def deterministic_int(rel_path: str, salt: str) -> int:
    digest = hashlib.md5(("HouseEdge.KenneyUI:" + salt + ":" + rel_path).encode("utf-8")).hexdigest()
    value = int(digest[:16], 16) % (2 ** 62)
    return value if value < 2 ** 62 else value - 2 ** 63


def folder_meta(rel_path: str) -> str:
    return (
        "fileFormatVersion: 2\n"
        f"guid: {deterministic_guid(rel_path)}\n"
        "folderAsset: yes\n"
        "DefaultImporter:\n"
        "  externalObjects: {}\n"
        "  userData: \n"
        "  assetBundleName: \n"
        "  assetBundleVariant: \n"
    )


def text_meta(rel_path: str) -> str:
    return (
        "fileFormatVersion: 2\n"
        f"guid: {deterministic_guid(rel_path)}\n"
        "TextScriptImporter:\n"
        "  externalObjects: {}\n"
        "  userData: \n"
        "  assetBundleName: \n"
        "  assetBundleVariant: \n"
    )


def texture_meta(rel_path: str, name: str, width: int, height: int, border: int, ppu: int) -> str:
    guid = deterministic_guid(rel_path)
    internal_id = deterministic_int(rel_path, "internal")
    sprite_id = hashlib.md5(("HouseEdge.KenneyUI:sprite:" + rel_path).encode("utf-8")).hexdigest()
    b = f"{{x: {border}, y: {border}, z: {border}, w: {border}}}"
    zero = "{x: 0, y: 0, z: 0, w: 0}"
    platform = (
        "  - serializedVersion: 4\n"
        "    buildTarget: {target}\n"
        "    maxTextureSize: 2048\n"
        "    resizeAlgorithm: 0\n"
        "    textureFormat: -1\n"
        "    textureCompression: 0\n"
        "    compressionQuality: 50\n"
        "    crunchedCompression: 0\n"
        "    allowsAlphaSplitting: 0\n"
        "    overridden: 0\n"
        "    ignorePlatformSupport: 0\n"
        "    androidETC2FallbackOverride: 0\n"
        "    forceMaximumCompressionQuality_BC6H_BC7: 0\n"
    )
    return (
        "fileFormatVersion: 2\n"
        f"guid: {guid}\n"
        "TextureImporter:\n"
        "  internalIDToNameTable:\n"
        "  - first:\n"
        "      213: " + str(internal_id) + "\n"
        f"    second: {name}_0\n"
        "  externalObjects: {}\n"
        "  serializedVersion: 13\n"
        "  mipmaps:\n"
        "    mipMapMode: 0\n"
        "    enableMipMap: 0\n"
        "    sRGBTexture: 1\n"
        "    linearTexture: 0\n"
        "    fadeOut: 0\n"
        "    borderMipMap: 0\n"
        "    mipMapsPreserveCoverage: 0\n"
        "    alphaTestReferenceValue: 0.5\n"
        "    mipMapFadeDistanceStart: 1\n"
        "    mipMapFadeDistanceEnd: 3\n"
        "  bumpmap:\n"
        "    convertToNormalMap: 0\n"
        "    externalNormalMap: 0\n"
        "    heightScale: 0.25\n"
        "    normalMapFilter: 0\n"
        "    flipGreenChannel: 0\n"
        "  isReadable: 0\n"
        "  streamingMipmaps: 0\n"
        "  streamingMipmapsPriority: 0\n"
        "  vTOnly: 0\n"
        "  ignoreMipmapLimit: 0\n"
        "  grayScaleToAlpha: 0\n"
        "  generateCubemap: 6\n"
        "  cubemapConvolution: 0\n"
        "  seamlessCubemap: 0\n"
        "  textureFormat: 1\n"
        "  maxTextureSize: 2048\n"
        "  textureSettings:\n"
        "    serializedVersion: 2\n"
        "    filterMode: 1\n"
        "    aniso: 1\n"
        "    mipBias: 0\n"
        "    wrapU: 1\n"
        "    wrapV: 1\n"
        "    wrapW: 1\n"
        "  nPOTScale: 0\n"
        "  lightmap: 0\n"
        "  compressionQuality: 50\n"
        "  spriteMode: 1\n"
        "  spriteExtrude: 1\n"
        "  spriteMeshType: 1\n"
        "  alignment: 0\n"
        "  spritePivot: {x: 0.5, y: 0.5}\n"
        f"  spritePixelsToUnits: {ppu}\n"
        f"  spriteBorder: {b if border > 0 else zero}\n"
        "  spriteGenerateFallbackPhysicsShape: 1\n"
        "  alphaUsage: 1\n"
        "  alphaIsTransparency: 1\n"
        "  spriteTessellationMethod: 0\n"
        "  spriteTessellationDetail: -1\n"
        "  spriteGeometrySubdivision: -1\n"
        "  textureType: 8\n"
        "  textureShape: 1\n"
        "  singleChannelComponent: 0\n"
        "  flipbookRows: 1\n"
        "  flipbookColumns: 1\n"
        "  maxTextureSizeSet: 0\n"
        "  compressionQualitySet: 0\n"
        "  textureFormatSet: 0\n"
        "  ignorePngGamma: 0\n"
        "  applyGammaDecoding: 0\n"
        "  swizzle: 50462976\n"
        "  cookieLightType: 0\n"
        "  platformSettings:\n"
        + platform.format(target="DefaultTexturePlatform")
        + platform.format(target="Standalone")
        + "  spriteSheet:\n"
        "    serializedVersion: 2\n"
        "    sprites:\n"
        "    - serializedVersion: 2\n"
        f"      name: {name}_0\n"
        "      rect:\n"
        "        serializedVersion: 2\n"
        "        x: 0\n"
        "        y: 0\n"
        f"        width: {width}\n"
        f"        height: {height}\n"
        "      alignment: 0\n"
        "      pivot: {x: 0, y: 0}\n"
        f"      border: {b if border > 0 else zero}\n"
        "      customData: \n"
        "      outline: []\n"
        "      physicsShape: []\n"
        "      tessellationDetail: -1\n"
        "      bones: []\n"
        f"      spriteID: {sprite_id}\n"
        f"      internalID: {internal_id}\n"
        "      vertices: []\n"
        "      indices: \n"
        "      edges: []\n"
        "      weights: []\n"
        "    outline: []\n"
        "    customData: \n"
        "    physicsShape: []\n"
        "    bones: []\n"
        "    spriteID: 5e97eb03825dee720800000000000000\n"
        "    internalID: 0\n"
        "    vertices: []\n"
        "    indices: \n"
        "    edges: []\n"
        "    weights: []\n"
        "    secondaryTextures: []\n"
        "    spriteCustomMetadata:\n"
        "      entries: []\n"
        "    nameFileIdTable: {}\n"
        "  mipmapLimitGroupName: \n"
        "  pSDRemoveMatte: 0\n"
        "  userData: \n"
        "  assetBundleName: \n"
        "  assetBundleVariant: \n"
        "  script: {fileID: 21037, guid: 0000000000000000e000000000000000, type: 0}\n"
    )


def write_text(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8", newline="\n")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", default=DEFAULT_SOURCE, help="Kenney UI Pack kok klasoru (x/)")
    parser.add_argument("--root", default=".", help="Proje koku")
    parser.add_argument("--check", action="store_true", help="Yalnizca dogrula, yazma")
    args = parser.parse_args()

    source = Path(args.source)
    root = Path(args.root).resolve()
    dest = root / DEST_REL
    png_root = source / "PNG"
    license_src = source / "License.txt"
    if not png_root.is_dir() or not license_src.is_file():
        print("Kenney kaynak klasoru gecersiz: " + str(source), file=sys.stderr)
        return 1

    if args.check:
        ok = True
        for recipe in RECIPES:
            out = dest / recipe["out"]
            meta = dest / (recipe["out"] + ".meta")
            if not out.is_file():
                print("EKSIK sprite:", out)
                ok = False
            if not meta.is_file() or "textureCompression: 0" not in meta.read_text(encoding="utf-8"):
                print("EKSIK/yanlis meta:", meta)
                ok = False
            elif recipe["border"] > 0 and f"spriteBorder: {{x: {recipe['border']}, y: {recipe['border']}, z: {recipe['border']}, w: {recipe['border']}}}" not in meta.read_text(encoding="utf-8"):
                print("EKSIK spriteBorder:", meta)
                ok = False
        if not (dest / "License.txt").is_file():
            print("EKSIK License.txt")
            ok = False
        print("Kenney HUD kiti " + ("TAMAM" if ok else "EKSIK"))
        return 0 if ok else 1

    # Klasorler
    dest.mkdir(parents=True, exist_ok=True)
    folder_paths = [DEST_REL, DEST_REL + "/Original"]
    original_rel = []
    for recipe in RECIPES:
        rel_src = recipe["src"]
        color, sub, filename = rel_src.split("/")
        for folder in ("Original", f"Original/{color}", f"Original/{color}/{sub}"):
            if folder not in folder_paths:
                folder_paths.append(f"{DEST_REL}/{folder}")
        original_rel.append(f"Original/{color}/{sub}/{filename}")
    for folder in folder_paths:
        meta_path = root / (folder + ".meta")
        if not meta_path.exists():
            write_text(meta_path, folder_meta(folder))

    # License.txt + meta
    shutil.copyfile(license_src, dest / "License.txt")
    write_text(dest / "License.txt.meta", text_meta(DEST_REL + "/License.txt"))

    # Orijinaller (degistirilmez)
    for recipe, original in zip(RECIPES, original_rel):
        src = png_root / recipe["src"]
        dst = dest / original
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(src, dst)
        with Image.open(dst) as im:
            w, h = im.size
        border = SLICE_BORDER if "rectangle" in recipe["src"].lower() else 0
        meta_rel = DEST_REL + "/" + original
        write_text(root / (meta_rel + ".meta"),
                   texture_meta(meta_rel, dst.stem, w, h, border, PPU))

    # Palete uyarlanmis sprite'lar + meta
    for recipe in RECIPES:
        src = png_root / recipe["src"]
        dst = dest / recipe["out"]
        recolor(src, dst, recipe["anchors"])
        with Image.open(dst) as im:
            w, h = im.size
        meta_rel = DEST_REL + "/" + recipe["out"]
        write_text(root / (meta_rel + ".meta"),
                   texture_meta(meta_rel, dst.stem, w, h, recipe["border"], PPU))
        print(f"{recipe['out']}: {w}x{h} <- {recipe['src']} border={recipe['border']}")

    print("Kenney HUD kiti yazildi: " + str(dest))
    return 0


if __name__ == "__main__":
    sys.exit(main())
