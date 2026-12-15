#!/usr/bin/env python3
"""Synthetic tests for tools/art/process_delivery.py (P9 manifest + P7/P8 regression).

Run: python -I tools/art/test_process_delivery.py
Uses only Pillow + numpy + the standard library; writes only to temp dirs.
"""
from __future__ import annotations

import importlib.util
import tempfile
import unittest
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

_HERE = Path(__file__).resolve().parent


def _load_processor():
    spec = importlib.util.spec_from_file_location("process_delivery", _HERE / "process_delivery.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


pd = _load_processor()


def _row(filename):
    meta = pd.DELIVERY_MANIFEST[filename]
    return {
        "id": meta["id"], "file": filename, "ratio": None, "min_size": None,
        "nine_slice": meta.get("nine_slice"),
    }, pd.classify({"id": meta["id"], "file": filename})


def _decision_scene(size=(768, 1024), mode="RGBA", transparent=False, busy_bottom=False):
    w, h = size
    im = Image.new("RGBA", (w, h), (23, 32, 52, 0 if transparent else 255))
    d = ImageDraw.Draw(im)
    # Simple flat scene: warm gold stage + two chibi-like round heads in the safe band.
    d.rectangle([int(w * 0.12), int(h * 0.18), int(w * 0.88), int(h * 0.80)],
                fill=(46, 52, 66, 255))
    d.ellipse([int(w * 0.28), int(h * 0.24), int(w * 0.48), int(h * 0.42)],
              fill=(244, 239, 227, 255), outline=(41, 32, 43, 255), width=8)
    d.ellipse([int(w * 0.54), int(h * 0.26), int(w * 0.74), int(h * 0.44)],
              fill=(232, 178, 125, 255), outline=(41, 32, 43, 255), width=8)
    d.rectangle([int(w * 0.30), int(h * 0.52), int(w * 0.70), int(h * 0.72)],
                fill=(246, 195, 78, 255), outline=(41, 32, 43, 255), width=8)
    if busy_bottom:
        d.rectangle([0, int(h * 0.85), w, h], fill=(250, 240, 200, 255))
        for x in range(0, w, 24):
            d.line([(x, int(h * 0.85)), (x + 12, h)], fill=(41, 32, 43, 255), width=6)
    else:
        d.rectangle([0, int(h * 0.85), w, h], fill=(18, 26, 42, 255))
    if mode == "RGB":
        return im.convert("RGB")
    return im


class P9DecisionArtTests(unittest.TestCase):
    def test_manifest_contract(self):
        self.assertEqual(len(pd.P9_MANIFEST), 8)
        ids = sorted(v["id"] for v in pd.P9_MANIFEST.values())
        self.assertEqual(ids, [f"ART-P9-{i:02d}" for i in range(1, 9)])
        for fname, meta in pd.P9_MANIFEST.items():
            self.assertTrue(fname.startswith("dec_") and fname.endswith("_a.png"), fname)
            self.assertEqual(meta["kind"], "decision_art")
            self.assertEqual(meta["size"], (768, 1024))
            self.assertIs(pd.DELIVERY_MANIFEST[fname], meta)
            row, kind = _row(fname)
            self.assertEqual(kind, "decision_art")
            self.assertEqual(pd.target_canvas(row, {}), (768, 1024))

    def test_clean_decision_scene_has_no_warnings_and_keeps_full_frame(self):
        with tempfile.TemporaryDirectory() as td:
            td = Path(td)
            raw = td / "dec_bouncer_confrontation_a.png"
            _decision_scene().save(raw)
            row, kind = _row(raw.name)
            qc = pd.qc_image(raw, row, kind)
            self.assertEqual(qc["warnings"], [])
            self.assertEqual(qc["size"], [768, 1024])
            self.assertTrue(qc["has_alpha_channel"])
            self.assertEqual(qc["panel_crop_box"], [0, 0, 768, 1024])
            self.assertEqual(qc["panel_crop_kept"], 1.0)
            self.assertEqual(qc["safe_band_y"], [154, 870])
            self.assertIn("plate_band_luma", qc)
            self.assertNotIn("fill_max", qc)  # full-bleed scenes skip fill heuristics
            generated = td / "Generated"
            img, dest = pd.process_image(raw, row, kind, {}, generated)
            self.assertEqual(dest, generated / raw.name)
            self.assertEqual(img.size, (768, 1024))
            self.assertEqual(img.mode, "RGBA")
            arr = np.array(img)
            self.assertEqual(int(arr[:, :, 3].min()), 255)
            # No keying: the dark navy corner background is preserved.
            self.assertEqual(tuple(int(v) for v in arr[0, 0, :3]), (23, 32, 52))

    def test_bad_decision_deliveries_are_flagged(self):
        with tempfile.TemporaryDirectory() as td:
            td = Path(td)
            row = {"id": "ART-P9-01", "file": "dec_bouncer_confrontation_a.png",
                   "ratio": None, "min_size": None}

            square = td / "square.png"
            _decision_scene(size=(1024, 1024), busy_bottom=True).save(square)
            qc = pd.qc_image(square, row, "decision_art")
            self.assertIn("decision_size_not_768x1024", qc["warnings"])
            self.assertIn("decision_cover_crop_cuts", qc["warnings"])
            self.assertIn("decision_plate_band_busy", qc["warnings"])
            self.assertLess(qc["panel_crop_kept"], 0.8)

            transparent = td / "transparent.png"
            _decision_scene(transparent=True).save(transparent)
            qc = pd.qc_image(transparent, row, "decision_art")
            self.assertIn("decision_transparent_bg", qc["warnings"])

            rgb = td / "rgb.png"
            _decision_scene(mode="RGB").save(rgb)
            qc = pd.qc_image(rgb, row, "decision_art")
            self.assertIn("decision_not_rgba", qc["warnings"])

            # Any aspect still resizes to the exact 768×1024 RGBA target.
            img, _ = pd.process_image(square, row, "decision_art", {}, td / "Generated")
            self.assertEqual((img.size, img.mode), ((768, 1024), "RGBA"))

    def test_all_eight_delivery_files_process_to_768x1024_rgba(self):
        with tempfile.TemporaryDirectory() as td:
            td = Path(td)
            generated = td / "Generated"
            for i, fname in enumerate(sorted(pd.P9_MANIFEST), 1):
                raw = td / fname
                _decision_scene().save(raw)
                row, kind = _row(fname)
                from PIL import ImageDraw as _D
                im = Image.open(raw)
                _D.Draw(im).text((40, 40), str(i), fill=(255, 255, 255, 255))
                img, dest = pd.process_image(raw, row, kind, {}, generated)
                self.assertEqual(dest.name, fname)
                self.assertEqual((img.size, img.mode), ((768, 1024), "RGBA"))
                self.assertTrue(dest.parent.name == "Generated")


class LegacyManifestRegressionTests(unittest.TestCase):
    def test_p8_item_reframe_still_keys_and_fits_80_percent(self):
        with tempfile.TemporaryDirectory() as td:
            td = Path(td)
            fname = "itm_street_hilo_case_a.png"
            row, kind = _row(fname)
            self.assertEqual(kind, "item")
            self.assertTrue(pd.P8_MANIFEST[fname].get("reframe"))
            raw = td / fname
            im = Image.new("RGB", (512, 512), (230, 230, 230))
            ImageDraw.Draw(im).rounded_rectangle([206, 156, 306, 356], radius=18,
                                                 fill=(201, 138, 82), outline=(41, 32, 43), width=6)
            im.save(raw)
            qc = pd.qc_image(raw, row, kind)
            self.assertEqual(qc["size"], [512, 512])
            img, dest = pd.process_image(raw, row, kind, {}, td / "Generated")
            self.assertEqual((img.size, img.mode), ((512, 512), "RGBA"))
            arr = np.array(img)
            self.assertEqual(int(arr[0, 0, 3]), 0)  # background keyed out
            a = arr[:, :, 3] > 10
            ys, xs = np.where(a)
            fill = max((xs.max() - xs.min() + 1) / 512.0, (ys.max() - ys.min() + 1) / 512.0)
            self.assertGreater(fill, 0.60)
            self.assertLessEqual(fill, 0.82)
            cx = (xs.min() + xs.max()) / 2.0
            self.assertAlmostEqual(cx, 255.5, delta=4.0)  # centred
            self.assertEqual(dest.name, fname)

    def test_p8_portrait_and_guest_layer_contracts_unchanged(self):
        with tempfile.TemporaryDirectory() as td:
            td = Path(td)
            # P8 portrait
            fname = "chr_commissioner_haydar_portrait_neutral.png"
            row, kind = _row(fname)
            self.assertEqual(kind, "portrait")
            raw = td / fname
            im = Image.new("RGB", (768, 1024), (230, 230, 230))
            ImageDraw.Draw(im).ellipse([284, 300, 484, 560], fill=(232, 178, 125),
                                       outline=(41, 32, 43), width=8)
            im.save(raw)
            img, _ = pd.process_image(raw, row, kind, {}, td / "Generated")
            self.assertEqual((img.size, img.mode), ((768, 1024), "RGBA"))
            self.assertEqual(int(np.array(img)[0, 0, 3]), 0)
            # P8 seated guest layer: x=384 / y=933 QC still active
            gname = "chr_customer_gambler_sit_01.png"
            grow, gkind = _row(gname)
            self.assertEqual(gkind, "layer")
            self.assertTrue(pd.P8_MANIFEST[gname].get("guest_layer"))
            graw = td / gname
            gim = Image.new("RGBA", (768, 1024), (0, 0, 0, 0))
            ImageDraw.Draw(gim).rectangle([300, 400, 468, 933], fill=(46, 52, 66, 255))
            gim.save(graw)
            gqc = pd.qc_image(graw, grow, gkind)
            self.assertNotIn("guest_off_center", gqc["warnings"])
            self.assertNotIn("guest_feet_off_baseline", gqc["warnings"])
            gimg, _ = pd.process_image(graw, grow, gkind, {}, td / "Generated")
            self.assertEqual((gimg.size, gimg.mode), ((768, 1024), "RGBA"))

    def test_p7_ui_skin_keeps_canvas_and_nine_slice(self):
        with tempfile.TemporaryDirectory() as td:
            td = Path(td)
            fname = "ui_pill_bg_a.png"
            row, kind = _row(fname)
            self.assertEqual(kind, "ui")
            self.assertEqual(pd.P7_MANIFEST[fname]["nine_slice"], [32, 32, 32, 32])
            raw = td / fname
            im = Image.new("RGBA", (512, 160), (0, 0, 0, 0))
            ImageDraw.Draw(im).rounded_rectangle([8, 8, 503, 151], radius=40,
                                                 fill=(244, 241, 232, 255))
            im.save(raw)
            qc = pd.qc_image(raw, row, kind)
            self.assertEqual(qc["nine_slice"], [32, 32, 32, 32])
            self.assertNotIn("fill_low", qc["warnings"])
            img, _ = pd.process_image(raw, row, kind, {}, td / "Generated")
            self.assertEqual((img.size, img.mode), ((512, 160), "RGBA"))

    def test_p7_full_scene_stays_opaque_rgb(self):
        with tempfile.TemporaryDirectory() as td:
            td = Path(td)
            fname = "bgd_street_plaza_a.png"
            row, kind = _row(fname)
            self.assertEqual(kind, "full_scene")
            raw = td / fname
            Image.new("RGBA", (1920, 1080), (42, 57, 73, 255)).save(raw)
            img, _ = pd.process_image(raw, row, kind, {}, td / "Generated")
            self.assertEqual((img.size, img.mode), ((1920, 1080), "RGB"))

    def test_manifest_sets_are_disjoint(self):
        p7, p8, p9 = set(pd.P7_MANIFEST), set(pd.P8_MANIFEST), set(pd.P9_MANIFEST)
        self.assertFalse(p7 & p8)
        self.assertFalse(p7 & p9)
        self.assertFalse(p8 & p9)
        self.assertEqual(len(pd.DELIVERY_MANIFEST), len(p7) + len(p8) + len(p9))
        self.assertEqual(len(pd.P8_MANIFEST), 47)
        self.assertEqual(len(pd.P9_MANIFEST), 8)


if __name__ == "__main__":
    unittest.main(verbosity=2)
