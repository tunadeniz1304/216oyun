#!/usr/bin/env python3
"""Synthetic tests for tools/art/normalize_sprite.py (M12).

Run: python -I tools/art/test_normalize_sprite.py      (or: python -m pytest tools/art)
Needs Pillow + numpy; writes only to temp dirs. Input images are generated
in-memory (flat background + coloured box/diamond object), no repo assets.
"""
from __future__ import annotations

import contextlib
import importlib.util
import io
import json
import re
import tempfile
import unittest
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

_HERE = Path(__file__).resolve().parent
_spec = importlib.util.spec_from_file_location("normalize_sprite", _HERE / "normalize_sprite.py")
ns = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(ns)

OUTLINE = (41, 32, 43)
E6 = (230, 230, 230)
GREEN = (0, 177, 64)
RULES = dict(ns.DEFAULT_RULES)


def cli(argv):
    """ns.main with stdout/stderr captured (keeps test output readable)."""
    with contextlib.redirect_stdout(io.StringIO()), contextlib.redirect_stderr(io.StringIO()):
        return ns.main(argv)


def draw_object(size=(768, 768), bg=E6, box=(234, 184, 534, 584), fill=(190, 70, 50),
                halo=0, halo_color=(190, 190, 190), extra=None, alpha_bg=False, ss=3):
    """Dark-outlined coloured rectangle 'object' on a flat background (anti-aliased)."""
    w, h = size
    mode_bg = bg + (0,) if alpha_bg else bg + (255,)
    im = Image.new("RGBA", (w * ss, h * ss), mode_bg)
    d = ImageDraw.Draw(im)
    boxes = [box] + ([extra] if extra else [])
    for b in boxes:
        x0, y0, x1, y1 = [v * ss for v in b]
        if halo:
            hh = halo * ss
            d.rectangle([x0 - hh, y0 - hh, x1 + hh, y1 + hh], fill=halo_color + (255,))
        d.rectangle([x0, y0, x1, y1], fill=OUTLINE + (255,))
        d.rectangle([x0 + 5 * ss, y0 + 5 * ss, x1 - 5 * ss, y1 - 5 * ss], fill=fill + (255,))
    im = im.resize((w, h), Image.LANCZOS)
    return im if alpha_bg else im.convert("RGB")


def cfg(fp=(1, 1), **kw):
    c = {"footprint": list(fp), "category": "floor_object", "height_class": "auto"}
    c.update(kw)
    return c


def run_one(im, c=None, bg="auto", code_scale="none", rules=None):
    return ns.process_image(im, c or cfg(), dict(RULES, **(rules or {})), bg, code_scale)


def codes(reasons, sev=None):
    return {r["code"] for r in reasons if sev is None or r["severity"] == sev}


def alpha_bbox(im):
    a = np.array(im)[..., 3] >= 128
    ys, xs = np.where(a)
    return xs.min(), ys.min(), xs.max(), ys.max()


class KeyingTests(unittest.TestCase):
    def test_e6e6e6_keying_corner_alpha_and_bbox(self):
        out, info, rs = run_one(draw_object())
        self.assertIsNotNone(out, rs)
        self.assertEqual(info["bg_mode"], "e6e6e6")
        a = np.array(out)[..., 3]
        for y, x in ((0, 0), (0, -1), (-1, 0), (-1, -1)):
            self.assertEqual(a[y, x], 0)
        sb = info["source_bbox"]  # drawn object 234..534 x 184..584 (outer edge inclusive)
        self.assertLessEqual(abs(sb[0] - 234), 2)
        self.assertLessEqual(abs(sb[1] - 184), 2)
        self.assertLessEqual(abs(sb[2] - 533), 2)
        self.assertLessEqual(abs(sb[3] - 583), 2)

    def test_green_keying_and_despill(self):
        # red/brown object -> any remaining green dominance is spill from the green screen
        out, info, rs = run_one(draw_object(bg=GREEN))
        self.assertIsNotNone(out, rs)
        self.assertEqual(info["bg_mode"], "green")
        arr = np.array(out).astype(int)
        vis = arr[..., 3] > 0
        spill = arr[..., 1][vis] - np.maximum(arr[..., 0], arr[..., 2])[vis]
        self.assertLessEqual(int(spill.max()), 8)
        self.assertEqual(np.array(out)[0, 0, 3], 0)

    def test_transparent_input_skips_keying(self):
        out, info, rs = run_one(draw_object(alpha_bg=True))
        self.assertIsNotNone(out, rs)
        self.assertEqual(info["bg_mode"], "transparent")

    def test_gradient_background_rejected_as_not_flat(self):
        g = np.zeros((768, 768, 3), np.uint8)
        g[...] = np.linspace(40, 250, 768, dtype=np.uint8)[None, :, None]
        out, _, rs = run_one(Image.fromarray(g, "RGB"))
        self.assertIsNone(out)
        self.assertIn("bg_not_flat", codes(rs, "FAIL"))


class ScaleAndPivotTests(unittest.TestCase):
    def test_1x1_tall_fits_caps_and_keeps_aspect(self):
        out, info, rs = run_one(draw_object(box=(284, 184, 484, 584)), cfg((1, 1)))  # 200x400 -> tall
        self.assertIsNotNone(out, rs)
        self.assertEqual(info["height_class"], "tall")
        w_cap, h_cap = info["caps_px"]
        self.assertAlmostEqual(w_cap, 2 * 64 * 0.8, places=3)
        self.assertAlmostEqual(h_cap, 1.2 * 128, places=3)
        ow, oh = info["out_bbox_size"]
        self.assertLessEqual(ow, w_cap + 1.5)
        self.assertLessEqual(oh, h_cap + 1.5)
        self.assertAlmostEqual(ow / oh, 200 / 400, delta=0.03)

    def test_2x2_low_fits_caps(self):
        out, info, rs = run_one(draw_object(box=(134, 284, 634, 484)), cfg((2, 2)))  # 500x200 -> low
        self.assertIsNotNone(out, rs)
        self.assertEqual(info["height_class"], "low")
        w_cap, h_cap = info["caps_px"]
        self.assertAlmostEqual(w_cap, 4 * 64 * 0.8, places=3)
        self.assertAlmostEqual(h_cap, 0.35 * 4 * 128, places=3)
        ow, oh = info["out_bbox_size"]
        self.assertLessEqual(ow, w_cap + 1.5)
        self.assertLessEqual(oh, h_cap + 1.5)

    def test_pivot_is_ground_anchor_depth_above_base_row(self):
        for fp in ((1, 1), (2, 1), (2, 2)):
            out, info, rs = run_one(draw_object(box=(184, 234, 584, 534)), cfg(fp))
            self.assertIsNotNone(out, rs)
            x0, y0, x1, y1 = alpha_bbox(out)
            depth = 0.75 * (fp[0] + fp[1]) * 16
            canvas = out.size[1]
            ay_px = (canvas - info["pivot_normalized"][1] * canvas)       # anchor row, px from top
            self.assertAlmostEqual((y1 + 1) - ay_px, depth, delta=0.05)    # base row is `depth` below anchor
            self.assertAlmostEqual(info["pivot_normalized"][0] * canvas, (x0 + x1 + 1) / 2, delta=0.05)
            self.assertEqual(out.size, (512, 512))

    def test_pivot_depth_override_in_manifest(self):
        out, info, rs = run_one(draw_object(), cfg((1, 1), pivot_depth=0.5))
        self.assertEqual(info["pivot_depth"], 0.5)
        self.assertAlmostEqual(info["pivot_depth_px"], 16.0)

    def test_legacy_code_scale_divides_caps(self):
        _, info1, _ = run_one(draw_object(box=(134, 284, 634, 484)), cfg((2, 2)), code_scale="none")
        _, info2, _ = run_one(draw_object(box=(134, 284, 634, 484)), cfg((2, 2)), code_scale="legacy")
        self.assertAlmostEqual(info1["caps_px"][0] / 1.38, info2["caps_px"][0], places=2)
        self.assertEqual(info2["code_scale"], 1.38)

    def test_wall_object_pivot_is_bbox_centre(self):
        c = cfg((1, 1), category="wall_object")
        out, info, rs = run_one(draw_object(box=(234, 284, 534, 484)), c)
        self.assertIsNotNone(out, rs)
        self.assertAlmostEqual(info["pivot_normalized"][0], 0.5, delta=0.003)
        self.assertAlmostEqual(info["pivot_normalized"][1], 0.5, delta=0.003)
        self.assertLessEqual(info["out_bbox_size"][0], 64 * 0.9 + 1.5)

    def test_idempotent(self):
        out1, info1, rs = run_one(draw_object(box=(234, 184, 534, 584)), cfg((1, 1)))
        out2, info2, rs2 = run_one(out1, cfg((1, 1)))
        self.assertIsNotNone(out2, rs2)
        for a, b in zip(info1["output_bbox"], info2["output_bbox"]):
            self.assertLessEqual(abs(a - b), 1)
        for a, b in zip(info1["pivot_normalized"], info2["pivot_normalized"]):
            self.assertAlmostEqual(a, b, delta=0.004)


class RejectionTests(unittest.TestCase):
    def test_object_touching_edge_rejected(self):
        out, _, rs = run_one(draw_object(box=(0, 184, 300, 584)))
        self.assertIsNone(out)
        self.assertIn("cut_off", codes(rs, "FAIL"))

    def test_halo_rejected(self):
        out, info, rs = run_one(draw_object(halo=8, halo_color=(190, 190, 190)))
        self.assertIsNone(out)
        self.assertIn("halo", codes(rs, "FAIL"))

    def test_clean_edge_has_no_halo_warning(self):
        out, _, rs = run_one(draw_object())
        self.assertNotIn("halo", codes(rs))

    def test_multiple_objects_rejected_unless_allowed(self):
        im = draw_object(box=(80, 200, 330, 560), extra=(430, 200, 680, 560))
        out, _, rs = run_one(im)
        self.assertIsNone(out)
        self.assertIn("multiple_objects", codes(rs, "FAIL"))
        out2, _, rs2 = run_one(im, cfg((1, 1), allow_multi=True))
        self.assertIsNotNone(out2, rs2)

    def test_small_source_rejected(self):
        out, _, rs = run_one(draw_object(size=(384, 384), box=(100, 80, 280, 320)))
        self.assertIsNone(out)
        self.assertIn("source_too_small", codes(rs, "FAIL"))

    def test_excessive_upscale_rejected(self):
        out, info, rs = run_one(draw_object(size=(1024, 1024), box=(480, 480, 520, 520)))
        self.assertIsNone(out)
        self.assertIn("extreme_scale", codes(rs, "FAIL"))
        self.assertGreater(info["scale"], 2.0)

    def test_background_not_cleared_rejected(self):
        # object colour fills the frame: nothing but "object"
        full = Image.new("RGB", (768, 768), (190, 70, 50))
        out, _, rs = run_one(full)
        self.assertIsNone(out)
        self.assertTrue(codes(rs, "FAIL") & {"bg_not_cleared", "bg_not_flat", "empty"})

    def test_translucent_object_rejected_unless_allowed(self):
        im = draw_object(alpha_bg=True)
        arr = np.array(im)
        arr[..., 3] = np.where(arr[..., 3] > 0, 170, 0)          # whole object half transparent
        glass = Image.fromarray(arr, "RGBA")
        out, _, rs = run_one(glass)
        self.assertIsNone(out)
        self.assertIn("translucent", codes(rs, "FAIL"))
        out2, _, rs2 = run_one(glass, cfg((1, 1), allow_translucent=True))
        self.assertIsNotNone(out2, rs2)


class ManifestSchemaTests(unittest.TestCase):
    def base(self):
        return {"schema": 1, "objects": {"a": {"footprint": [1, 1]}}}

    def test_valid_manifest_defaults_filled(self):
        m = ns.load_manifest(self.base())
        self.assertEqual(m["objects"]["a"]["category"], "floor_object")
        self.assertEqual(m["objects"]["a"]["height_class"], "auto")
        self.assertEqual(m["approval_status"], ns.PENDING_STATUS)

    def test_invalid_manifests_raise(self):
        bad = []
        m = self.base(); m["schema"] = 2; bad.append(m)
        m = self.base(); m["objects"]["a"]["footprint"] = [1]; bad.append(m)
        m = self.base(); m["objects"]["a"]["footprint"] = [0, 1]; bad.append(m)
        m = self.base(); m["objects"]["a"]["footprint"] = [1.5, 1]; bad.append(m)
        m = self.base(); m["objects"]["a"]["category"] = "ceiling"; bad.append(m)
        m = self.base(); m["objects"]["a"]["pivot_depth"] = 1.5; bad.append(m)
        m = self.base(); m["objects"]["a"]["bogus"] = 1; bad.append(m)
        m = self.base(); m["objects"] = {}; bad.append(m)
        m = self.base(); m["defaults"] = {"name_pattern": "("}; bad.append(m)
        for m in bad:
            with self.assertRaises(ns.ManifestError, msg=str(m)):
                ns.load_manifest(m)

    def test_example_manifest_file_is_valid(self):
        m = ns.load_manifest(_HERE / "normalize_manifest.example.json")
        self.assertGreaterEqual(len(m["objects"]), 5)


class BatchTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)
        raw = self.root / "raw"
        raw.mkdir()
        draw_object(box=(284, 184, 484, 584)).save(raw / "itm_a_a.png")                   # 1x1 tall, e6
        draw_object(bg=GREEN, box=(134, 284, 634, 484)).save(raw / "itm_b_a.png")        # 2x2, green
        draw_object(box=(0, 184, 300, 584)).save(raw / "itm_cut_a.png")                   # cut off
        draw_object().save(raw / "itm_unknown_a.png")                                     # not in manifest
        self.manifest = {"schema": 1, "defaults": {"name_pattern": r"^itm_[a-z0-9_]+_a\.png$"},
                         "objects": {"itm_a_a": {"footprint": [1, 1]},
                                     "itm_b_a": {"footprint": [2, 2]},
                                     "itm_cut_a": {"footprint": [1, 1]},
                                     "itm_missing_a": {"footprint": [1, 1]}}}
        self.mpath = self.root / "m.json"
        self.mpath.write_text(json.dumps(self.manifest), encoding="utf-8")

    def tearDown(self):
        self.tmp.cleanup()

    def test_batch_outputs_rejects_and_exit_code(self):
        out = self.root / "out"
        code = cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out", str(out)])
        self.assertEqual(code, 1)
        self.assertTrue((out / "itm_a_a.png").is_file())
        self.assertTrue((out / "itm_b_a.png").is_file())
        self.assertFalse((out / "itm_cut_a.png").exists())
        self.assertFalse((out / "itm_unknown_a.png").exists())
        self.assertTrue((out / "rejected" / "itm_cut_a.png").is_file())
        self.assertIn("cut_off", (out / "rejected" / "itm_cut_a.reasons.txt").read_text(encoding="utf-8"))
        self.assertIn("not_in_manifest",
                      (out / "rejected" / "itm_unknown_a.reasons.txt").read_text(encoding="utf-8"))
        self.assertTrue((out / "contact_sheet.png").is_file())
        rep = json.loads((out / "report.json").read_text(encoding="utf-8"))
        self.assertEqual(rep["counts"], {"total": 4, "pass": 2, "warn": 0, "fail": 2})
        self.assertEqual(rep["manifest_ids_without_file"], ["itm_missing_a"])
        self.assertEqual(rep["approval"]["status"], ns.PENDING_STATUS)

    def test_normalized_manifest_schema_and_pivots(self):
        out = self.root / "out"
        cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out", str(out)])
        nm = json.loads((out / "normalized_manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(nm["ppu"], 128)
        self.assertEqual(nm["approval"]["status"], ns.PENDING_STATUS)
        self.assertEqual(sorted(nm["objects"]), ["itm_a_a", "itm_b_a"])
        keys = {"file", "status", "footprint", "category", "height_class", "source_size", "source_bbox",
                "scale", "code_scale", "output_size", "output_bbox", "pivot_normalized",
                "pivot_px_top_left", "pivot_depth"}
        for oid, e in nm["objects"].items():
            self.assertEqual(set(e), keys)
            self.assertEqual(e["output_size"], [512, 512])
            px, py = e["pivot_px_top_left"]
            nx, ny = e["pivot_normalized"]
            self.assertAlmostEqual(nx, px / 512, places=5)
            self.assertAlmostEqual(ny, (512 - py) / 512, places=5)
            with Image.open(out / e["file"]) as im:
                self.assertEqual(im.size, (512, 512))
                self.assertEqual(im.mode, "RGBA")
        piv = json.loads((out / "pivots.json").read_text(encoding="utf-8"))
        self.assertEqual(sorted(piv), ["itm_a_a", "itm_b_a"])

    def test_deterministic_byte_identical(self):
        outs = []
        for n in ("o1", "o2"):
            out = self.root / n
            cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out", str(out)])
            outs.append(out)
        files1 = sorted(p.relative_to(outs[0]) for p in outs[0].rglob("*") if p.is_file())
        files2 = sorted(p.relative_to(outs[1]) for p in outs[1].rglob("*") if p.is_file())
        self.assertEqual(files1, files2)
        self.assertTrue(files1)
        for rel in files1:
            self.assertEqual((outs[0] / rel).read_bytes(), (outs[1] / rel).read_bytes(), str(rel))

    def test_merge_pivots_keeps_existing_records(self):
        existing = self.root / "pivots_old.json"
        existing.write_text(json.dumps({"itm_old_a": [0.5, 0.4], "itm_a_a": [0.1, 0.1]}), encoding="utf-8")
        before = existing.read_bytes()
        out = self.root / "out"
        cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out", str(out),
                 "--merge-pivots", str(existing)])
        merged = json.loads((out / "pivots.json").read_text(encoding="utf-8"))
        self.assertEqual(merged["itm_old_a"], [0.5, 0.4])               # untouched
        self.assertNotEqual(merged["itm_a_a"], [0.1, 0.1])              # re-normalized id updated
        self.assertIn("itm_b_a", merged)
        self.assertEqual(existing.read_bytes(), before)                 # input file not modified

    def test_check_only_writes_nothing(self):
        out = self.root / "out"
        code = cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath),
                        "--out", str(out), "--check-only"])
        self.assertEqual(code, 1)
        self.assertFalse(out.exists())

    def report_rows(self, path):
        """Cells of the file table (the last table) of a --report-md file."""
        text = path.read_text(encoding="utf-8")
        head = "| dosya | sonuç | boyut | ayak izi | pivot | nedenler |\n"
        self.assertEqual(text.count(head), 1)
        rows = text.split(head)[1].splitlines()[1:]                       # skip the |---| line
        return [[c.strip() for c in re.split(r"(?<!\\)\|", r)[1:-1]] for r in rows]

    def test_report_md_has_one_row_per_input(self):
        (self.root / "raw" / "itm_unknown_a.png").unlink()                # 3 inputs, one FAIL (cut off)
        out, md = self.root / "out", self.root / "qa" / "art_gate_ornek.md"
        code = cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out", str(out),
                    "--rule", "floor_width_fill=0.70", "--report-md", str(md)])
        self.assertEqual(code, 1)
        rows = self.report_rows(md)
        self.assertEqual([len(r) for r in rows], [6, 6, 6])
        self.assertEqual([(r[0], r[1], r[3]) for r in rows],
                         [("`itm_a_a.png`", "PASS", "1x1"), ("`itm_b_a.png`", "PASS", "2x2"),
                          ("`itm_cut_a.png`", "FAIL", "1x1")])
        rep = json.loads((out / "report.json").read_text(encoding="utf-8"))
        self.assertEqual(rows[0][2], "{}x{}".format(*rep["results"][0]["out_bbox_size"]))
        self.assertEqual(rows[0][4], "{:.3f}, {:.3f}".format(*rep["results"][0]["pivot_normalized"]))
        self.assertEqual(rows[0][5], "-")
        self.assertEqual((rows[2][2], rows[2][4]), ("ham 768x768", "-"))
        self.assertIn("cut_off", rows[2][5])
        top = md.read_text(encoding="utf-8").split("## Dosyalar")[0]
        self.assertIn("3 dosya: PASS 2, WARN 0, FAIL 1", top)
        self.assertIn(ns.PENDING_STATUS, top)
        self.assertIn("| `floor_width_fill` | 0.7 | bekliyor |", top)

    def test_report_md_check_only_is_repeatable_and_has_no_local_path(self):
        (self.root / "raw" / "itm_broken_a.png").write_bytes(b"not a png")
        out, texts = self.root / "out", []
        for n in ("r1.md", "r2.md"):
            code = cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out", str(out),
                        "--check-only", "--report-md", str(self.root / n)])
            self.assertEqual(code, 1)
            texts.append((self.root / n).read_bytes())
        self.assertFalse(out.exists())
        self.assertEqual(texts[0], texts[1])
        self.assertNotIn(self.root.name, texts[0].decode("utf-8"))
        rows = self.report_rows(self.root / "r1.md")
        self.assertEqual(len(rows), 5)
        broken = next(r for r in rows if "broken" in r[0])
        self.assertEqual(broken[1:5], ["FAIL", "-", "-", "-"])

    def test_report_md_escapes_table_characters(self):
        self.assertEqual(ns._md_text("a|b\nc <x> `y` _z_"), "a\\|b c \\<x> \\`y\\` \\_z\\_")
        self.assertEqual(ns._md_code("a|b`c.png"), "`a\\|b'c.png`")

    def test_report_md_path_must_be_markdown_file(self):
        folder = self.root / "folder.md"
        folder.mkdir()
        for bad in (self.root / "rapor.txt", folder):
            out = self.root / "out"
            self.assertEqual(cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath),
                                  "--out", str(out), "--report-md", str(bad)]), 2)
            self.assertFalse(out.exists())

    def test_rule_option_changes_output_and_is_reported(self):
        raw = self.root / "one"
        raw.mkdir()
        draw_object(box=(134, 284, 634, 484)).save(raw / "itm_b_a.png")                  # 2x2 low, width-limited
        self.manifest["defaults"]["pivot_depth"] = 0.75
        self.mpath.write_text(json.dumps(self.manifest), encoding="utf-8")
        widths = {}
        for fill in ("0.70", "0.80", "0.90"):
            out = self.root / ("fill" + fill)
            code = cli(["--in", str(raw), "--manifest", str(self.mpath), "--out", str(out),
                        "--rule", "floor_width_fill=" + fill, "--rule", "pivot_depth=0.5"])
            self.assertEqual(code, 0)
            rep = json.loads((out / "report.json").read_text(encoding="utf-8"))
            self.assertEqual(rep["rules"]["floor_width_fill"], float(fill))
            self.assertEqual(rep["approval"]["pending_defaults"]["floor_width_fill"], float(fill))
            res = rep["results"][0]
            self.assertAlmostEqual(res["out_bbox_size"][0], 4 * 64 * float(fill), delta=1.5)
            self.assertEqual(res["pivot_depth"], 0.5)                     # rule beats manifest "defaults"
            widths[fill] = res["out_bbox_size"][0]
        self.assertLess(widths["0.70"], widths["0.80"])
        self.assertLess(widths["0.80"], widths["0.90"])
        self.assertEqual(ns.DEFAULT_RULES, RULES)                         # defaults not modified

    def test_rule_option_invalid_values_exit_code_2(self):
        for bad in ("floor_width_fill", "bogus=1", "floor_width_fill=abc", "floor_width_fill=0",
                    "floor_width_fill=nan", "canvas=512.5", "pivot_depth=1.5", "legacy_code_scale=1",
                    "bg_flat_fraction=0.5"):
            out = self.root / "bad"
            code = cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out", str(out),
                        "--rule", bad])
            self.assertEqual(code, 2, bad)
            self.assertFalse(out.exists(), bad)
        self.assertEqual(cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out",
                              str(self.root / "bad"), "--rule", "canvas=512", "--rule", "canvas=256"]), 2)

    def test_bad_manifest_exit_code_2(self):
        bad = self.root / "bad.json"
        bad.write_text('{"schema": 7}', encoding="utf-8")
        code = cli(["--in", str(self.root / "raw"), "--manifest", str(bad), "--out", str(self.root / "o")])
        self.assertEqual(code, 2)

    def test_all_pass_returns_zero(self):
        (self.root / "raw" / "itm_cut_a.png").unlink()
        (self.root / "raw" / "itm_unknown_a.png").unlink()
        out = self.root / "out"
        code = cli(["--in", str(self.root / "raw"), "--manifest", str(self.mpath), "--out", str(out)])
        self.assertEqual(code, 0)
        self.assertFalse((out / "rejected").exists())


if __name__ == "__main__":
    unittest.main(verbosity=2)
