#!/usr/bin/env python
"""grid_kit ciktisini Unity projesine yazar (M13-B): PNG kopyasi, elle yazilan .meta dosyalari ve SurfaceStyleSet asset'leri.

Unity calistirilamayan ortamda (ajan) kit parcalarini oyuna sokmak icin vardir. Cikti deterministiktir:
GUID'ler sabit anahtarlarin MD5'inden uretilir (ayni girdi -> bayt-ozdes dosya), bu yuzden tekrar kosmak diff uretmez.
Unity'de ilk acilista .meta dosyalarini yeniden yazabilir (sprite internalID alanlari eklenir); asset'ler yine gecerlidir.

Kullanim (repo kokunden):
    python -I tools/art/grid_kit/build_grid_kit.py --out <kit_cikti>
    python -I tools/art/grid_kit/write_unity_assets.py --kit <kit_cikti> --project .
    python -I tools/art/grid_kit/write_unity_assets.py --kit <kit_cikti> --project . --png-only   # yalniz PNG + pivots.json (mevcut .meta korunur)

Yazilanlar:
    Assets/_Project/Art/GridKit/<stil>/<parca>.png (+ .meta)       PPU 128, ozel pivot (pivots.json), Bilinear, sikistirmasiz
    Assets/_Project/Art/GridKit/pivots.json (+ .meta)              kit sozlesmesi (GridKitSpriteImportPostprocessor okur)
    Assets/_Project/ScriptableObjects/SurfaceStyles/<stil>.asset   SurfaceStyleSet (+ .meta)
"""
import argparse
import hashlib
import json
import os
import shutil
import sys

PARTS = ["floor_tile", "wall_left_seg", "wall_right_seg", "wall_left_end", "wall_right_end", "corner_inner"]
# Kapi boslugu parcalari: PNG + pivots.json yazilir. SurfaceStyleSet alani #201'de eklenince FIELD_FOR_PART'a girer.
DOOR_PARTS = ["wall_left_door", "wall_right_door"]
# SurfaceStyleSet alan adi (C#) <- dosya koku
FIELD_FOR_PART = {
    "floor_tile": "FloorTile",
    "wall_left_seg": "WallLeftSeg",
    "wall_right_seg": "WallRightSeg",
    "wall_left_end": "WallLeftEnd",
    "wall_right_end": "WallRightEnd",
    "corner_inner": "CornerInner",
    "wall_left_door": "WallLeftDoor",
    "wall_right_door": "WallRightDoor",
}
DISPLAY_NAMES = {"warm_wood": "Warm Wood", "dark_slate": "Dark Slate", "mint_teal": "Mint Teal"}
STYLES = ["warm_wood", "dark_slate", "mint_teal"]

ART_ROOT = "Assets/_Project/Art/GridKit"
SO_ROOT = "Assets/_Project/ScriptableObjects/SurfaceStyles"
SCRIPT_GUID_KEY = "houseedge.m13b.script.SurfaceStyleSet"


def guid_for(key):
    return hashlib.md5(("houseedge.m13b|" + key).encode("utf-8")).hexdigest()


def png_guid(style, part):
    return guid_for("png|%s|%s" % (style, part))


def num(v):
    """Unity'nin float yazimina yakin (9 anlamli hane); tam sayilar 0/1 olarak."""
    s = ("%.9g" % v)
    return s


FOLDER_META = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""

TEXT_META = """fileFormatVersion: 2
guid: {guid}
TextScriptImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""

NATIVE_META = """fileFormatVersion: 2
guid: {guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 11400000
  userData:
  assetBundleName:
  assetBundleVariant:
"""

PNG_META = """fileFormatVersion: 2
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
  spriteMeshType: 0
  alignment: 9
  spritePivot: {{x: {px}, y: {py}}}
  spritePixelsToUnits: 128
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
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
  - serializedVersion: 4
    buildTarget: Standalone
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

ASSET_YAML = """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}
  m_Name: {style}
  m_EditorClassIdentifier: HouseEdge.Runtime::HouseEdge.Data.SurfaceStyleSet
  Id: {style}
  DisplayNameEn: {display}
{sprites}"""


def write(path, text, newline_at_end=True):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument("--kit", required=True, help="build_grid_kit.py --out klasoru")
    ap.add_argument("--project", default=".", help="Unity proje koku (Assets'in ustu)")
    ap.add_argument("--png-only", action="store_true",
                    help="yalniz PNG'leri ve pivots.json'i guncelle (.meta/.asset'e dokunma): Unity'nin .meta'ya ekledigi "
                         "sprite tablosunu korur; GUID/pivot degismeyen yeniden uretimler icin. Yeni kapi parcalarinin "
                         ".meta'sini Unity uretir")
    args = ap.parse_args(argv)

    with open(os.path.join(args.kit, "pivots.json"), encoding="utf-8") as f:
        contract = json.load(f)
    pieces = contract["pieces"]
    for p in PARTS + DOOR_PARTS:
        if p not in pieces:
            print("pivots.json'da parca yok: " + p, file=sys.stderr)
            return 1

    root = args.project
    if args.png_only:
        n = 0
        for style in STYLES:
            for part in PARTS + DOOR_PARTS:
                dst = os.path.join(root, ART_ROOT, style, part + ".png")
                if part in PARTS and not os.path.exists(dst + ".meta"):
                    print("--png-only: .meta yok, once tam yazim yapin: " + dst, file=sys.stderr)
                    return 1
                shutil.copyfile(os.path.join(args.kit, style, part + ".png"), dst)
                n += 1
        shutil.copyfile(os.path.join(args.kit, "pivots.json"), os.path.join(root, ART_ROOT, "pivots.json"))
        print("tamam (png-only): %d PNG + pivots.json" % n)
        return 0
    art = os.path.join(root, ART_ROOT)
    so = os.path.join(root, SO_ROOT)

    # Klasor .meta'lari (Assets/_Project/Art/GridKit, <stil>, ScriptableObjects/SurfaceStyles)
    write(art + ".meta", FOLDER_META.format(guid=guid_for("folder|Art/GridKit")))
    write(so + ".meta", FOLDER_META.format(guid=guid_for("folder|ScriptableObjects/SurfaceStyles")))

    os.makedirs(art, exist_ok=True)
    os.makedirs(so, exist_ok=True)
    shutil.copyfile(os.path.join(args.kit, "pivots.json"), os.path.join(art, "pivots.json"))
    write(os.path.join(art, "pivots.json.meta"), TEXT_META.format(guid=guid_for("text|pivots.json")))

    for style in STYLES:
        sdir = os.path.join(art, style)
        os.makedirs(sdir, exist_ok=True)
        write(sdir + ".meta", FOLDER_META.format(guid=guid_for("folder|Art/GridKit/" + style)))
        sprite_lines = []
        for part in PARTS + DOOR_PARTS:
            src = os.path.join(args.kit, style, part + ".png")
            dst = os.path.join(sdir, part + ".png")
            shutil.copyfile(src, dst)
            # Tam pivot: pivots.json'daki 6 haneli yuvarlama yerine piksel degerinden (sol-ust, y asagi) hesaplanir.
            w, h = pieces[part]["size_px"]
            pxp, pyp = pieces[part]["pivot_px_from_top_left"]
            px, py = pxp / float(w), (h - pyp) / float(h)
            write(dst + ".meta", PNG_META.format(guid=png_guid(style, part), px=num(px), py=num(py)))
            if part in FIELD_FOR_PART:
                sprite_lines.append("  %s: {fileID: 21300000, guid: %s, type: 3}\n" % (FIELD_FOR_PART[part], png_guid(style, part)))
        asset = ASSET_YAML.format(
            script_guid=guid_for(SCRIPT_GUID_KEY),
            style=style,
            display=DISPLAY_NAMES[style],
            sprites="".join(sprite_lines),
        )
        write(os.path.join(so, style + ".asset"), asset)
        write(os.path.join(so, style + ".asset.meta"), NATIVE_META.format(guid=guid_for("asset|" + style)))

    print("tamam: %d stil, %d parca" % (len(STYLES), len(PARTS + DOOR_PARTS)))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
