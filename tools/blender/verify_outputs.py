"""External (system Python + Pillow) verification of render_iso.py outputs.

Usage:
  python verify_outputs.py <output-dir-or-json>   # dir is scanned recursively

For every *_iso.json found it checks, per listed PNG:
  * file exists, is RGBA and matches the canvas size in the JSON
  * alpha bounding box matches the JSON (tolerance 2 px)
  * pivot is identical across all files of the item and inside the canvas
  * footprint diamond width from the JSON corners == tile_px * (W + D) / 2
    and its height is half the width (the 2:1 rule)
It also prints the dominant opaque colours and the distinct-colour count
(a textured model shows many colours; a flat-coloured one shows ~2 toon tones).

Exit code: 0 = all checks passed, 1 = at least one failure / nothing found.
"""
import argparse
import glob
import json
import os
import sys
from collections import Counter

from PIL import Image

TOL = 2


def find_jsons(target):
    if os.path.isfile(target):
        return [target]
    return sorted(glob.glob(os.path.join(target, "**", "*_iso.json"), recursive=True))


def check_item(json_path):
    failures = []
    d = os.path.dirname(os.path.abspath(json_path))
    with open(json_path, encoding="utf-8") as f:
        meta = json.load(f)
    size = meta.get("size_px") or [512, 512]
    fw, fd = meta.get("footprint_tiles_blender_xy") or [0, 0]
    tile_px = meta.get("tile_px_diamond_width") or 0
    files = meta.get("files") or []
    stem = meta.get("stem") or os.path.basename(json_path)
    print(f"== {os.path.basename(json_path)} (footprint {fw}x{fd}, "
          f"tile_px={tile_px}, canvas {size[0]}x{size[1]}, files={len(files)}) "
          f"texture={meta.get('options', {}).get('has_texture')}")

    if not files:
        failures.append("no files listed in JSON")

    pivots = set()
    for rec in files:
        rec_file = rec.get("file", "")
        # Generated JSONs list bare file names; refuse anything that would
        # resolve outside this item's own folder (defends against a crafted
        # *_iso.json pointing the verifier at unrelated local files).
        if not rec_file or os.path.basename(rec_file) != rec_file:
            failures.append(f"{rec_file}: unsafe or empty file path in JSON")
            continue
        path = os.path.join(d, rec_file)
        piv = rec.get("pivot_px_from_top_left")
        if piv:
            pivots.add(tuple(piv))
            if not (0 <= piv[0] <= size[0] and 0 <= piv[1] <= size[1]):
                failures.append(f"{rec.get('file')}: pivot {piv} outside canvas")
        if not os.path.exists(path):
            failures.append(f"{rec.get('file')}: MISSING")
            continue
        im = Image.open(path).convert("RGBA")
        if list(im.size) != list(size):
            failures.append(f"{rec['file']}: size {im.size} != JSON {size}")
        bbox = im.getchannel("A").getbbox()  # (l, t, r, b), r/b exclusive
        if bbox is None:
            failures.append(f"{rec['file']}: fully transparent")
            print(f"   {rec['file']}: EMPTY")
            continue
        bw, bh = bbox[2] - bbox[0], bbox[3] - bbox[1]
        jb = rec.get("alpha_bbox_px_from_top_left") or {}
        if jb:
            if abs(jb.get("width", bw) - bw) > TOL or abs(jb.get("height", bh) - bh) > TOL:
                failures.append(
                    f"{rec['file']}: alpha bbox {bw}x{bh} != JSON "
                    f"{jb.get('width')}x{jb.get('height')}")
        cnt = Counter(px for px in im.getdata() if px[3] > 250)
        top = ", ".join(f"{c}x{n}" for c, n in cnt.most_common(3))
        print(f"   {rec['file']}: alpha_bbox=({bbox[0]},{bbox[1]}) {bw}x{bh} "
              f"pivot_tl={piv} distinct_opaque={len(cnt)} top=[{top}]")

    if len(pivots) > 1:
        failures.append(f"pivot not constant across files: {sorted(pivots)}")

    # footprint diamond geometry from the first file's corners
    if files:
        corners = files[0].get("footprint_corners_px_from_top_left") or {}
        east, west = corners.get("east(-X+Y)"), corners.get("west(+X-Y)")
        south, north = corners.get("south(+X+Y)"), corners.get("north(-X-Y)")
        expected_w = tile_px * (fw + fd) / 2.0
        if east and west:
            w = east[0] - west[0]
            if abs(w - expected_w) > TOL:
                failures.append(f"footprint width {w:.1f}px != expected {expected_w:.1f}px "
                                f"(tile_px*(W+D)/2)")
            if south and north:
                h = south[1] - north[1]
                if abs(h - w / 2.0) > TOL:
                    failures.append(f"footprint height {h:.1f}px != width/2 {w / 2:.1f}px (2:1 rule)")
            print(f"   footprint diamond {w:.1f}px wide (expected {expected_w:.1f}px)")
    print(f"   -> {'FAIL: ' + '; '.join(failures) if failures else 'OK'} (stem={stem})")
    return failures


def main():
    p = argparse.ArgumentParser()
    p.add_argument("target", nargs="?", default=".",
                   help="output directory (scanned recursively) or a *_iso.json file")
    args = p.parse_args()
    jsons = find_jsons(args.target)
    if not jsons:
        print(f"FAIL: no *_iso.json found under {args.target}")
        return 1
    all_failures = []
    for j in jsons:
        all_failures.extend(f"{os.path.basename(j)}: {f}" for f in check_item(j))
    print(f"OVERALL: {'FAIL (' + str(len(all_failures)) + ' problems)' if all_failures else 'PASS'} "
          f"({len(jsons)} item JSON(s))")
    return 1 if all_failures else 0


if __name__ == "__main__":
    sys.exit(main())
