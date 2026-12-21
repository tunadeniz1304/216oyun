# -*- coding: utf-8 -*-
"""make_angle_templates.py testleri (HE-67). Calistirma:
    python -I tools/art/test_make_angle_templates.py
Moduller importlib ile dosya yolundan yuklenir (python -I betik klasorunu sys.path'e eklemez).
"""
import hashlib
import importlib.util
import os
import sys
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))


def _load(name, filename):
    spec = importlib.util.spec_from_file_location(name, os.path.join(HERE, filename))
    mod = importlib.util.module_from_spec(spec)
    sys.modules[name] = mod
    spec.loader.exec_module(mod)
    return mod


mat = _load("make_angle_templates", "make_angle_templates.py")
try:
    ns = _load("normalize_sprite", "normalize_sprite.py")
except Exception:  # Pillow/numpy yoksa capraz kontrol atlanir
    ns = None

EXPECTED = ["angle_1x1_low.png", "angle_1x1_tall.png", "angle_2x1_low.png", "angle_2x1_tall.png",
            "angle_2x2_low.png", "angle_2x2_tall.png", "angle_wall_left.png", "angle_wall_right.png"]


class DiamondTests(unittest.TestCase):
    def test_diamond_width_is_w_plus_d_times_64_scaled(self):
        for w, d, cls in mat.FLOOR_SET:
            g = mat.floor_geometry(w, d, cls)
            self.assertEqual(g["diamond_width_px"], (w + d) * 64 * mat.K, (w, d))
            dia = g["diamond"]
            self.assertEqual(dia["right"][0] - dia["left"][0], (w + d) * 64 * mat.K)

    def test_diamond_slope_is_half(self):
        for w, d, cls in mat.FLOOR_SET:
            dia = mat.floor_geometry(w, d, cls)["diamond"]
            run = dia["right"][0] - dia["top"][0]
            rise = dia["right"][1] - dia["top"][1]
            self.assertAlmostEqual(rise / run, 0.5, places=9)
            run_l = dia["top"][0] - dia["left"][0]
            rise_l = dia["left"][1] - dia["top"][1]
            self.assertAlmostEqual(rise_l / run_l, 0.5, places=9)
            self.assertEqual(dia["bottom"][1] - dia["top"][1], (w + d) * 32 * mat.K)

    def test_anchor_is_diamond_centre(self):
        g = mat.floor_geometry(2, 1, "tall")
        dia = g["diamond"]
        self.assertEqual((dia["left"][0] + dia["right"][0]) / 2, g["anchor"][0])
        self.assertEqual((dia["top"][1] + dia["bottom"][1]) / 2, g["anchor"][1])


class HeightBoxTests(unittest.TestCase):
    def test_height_box_matches_normalize_rule(self):
        for w, d, cls in mat.FLOOR_SET:
            g = mat.floor_geometry(w, d, cls)
            wu = (1.20 + 0.20 * (w + d - 2)) if cls == "tall" else 0.35 * (w + d)
            self.assertAlmostEqual(g["box_h_px"], wu * 128 * mat.K, places=6, msg=(w, d, cls))
            self.assertAlmostEqual(g["box_w_px"], (w + d) * 64 * 0.80 * mat.K, places=6)

    def test_height_box_matches_normalize_sprite_caps(self):
        if ns is None:
            self.skipTest("normalize_sprite yuklenemedi")
        for w, d, cls in mat.FLOOR_SET:
            cfg = {"footprint": [w, d], "category": "floor_object", "height_class": cls}
            w_cap, h_cap, _cls, _f = ns.compute_caps(cfg, ns.DEFAULT_RULES, (1, 1), 1.0)
            g = mat.floor_geometry(w, d, cls)
            self.assertAlmostEqual(g["box_w_px"], w_cap * mat.K, places=6, msg=(w, d, cls))
            self.assertAlmostEqual(g["box_h_px"], h_cap * mat.K, places=6, msg=(w, d, cls))

    def test_box_base_is_below_anchor_by_pivot_depth(self):
        for w, d, cls in mat.FLOOR_SET:
            g = mat.floor_geometry(w, d, cls)
            self.assertAlmostEqual(g["box"]["bottom"] - g["anchor"][1], 0.75 * (w + d) * 16 * mat.K, places=6)

    def test_templates_fit_in_canvas(self):
        for w, d, cls in mat.FLOOR_SET:
            g = mat.floor_geometry(w, d, cls)
            self.assertGreaterEqual(g["box"]["top"], 0)
            self.assertLessEqual(g["diamond"]["bottom"][1], mat.SIZE)
            self.assertGreaterEqual(g["diamond"]["left"][0], 0)
            self.assertLessEqual(g["diamond"]["right"][0], mat.SIZE)


class WallTests(unittest.TestCase):
    def test_wall_slopes_are_mirrored_half(self):
        for side, slope in (("left", -0.5), ("right", 0.5)):
            g = mat.wall_geometry(side)
            (x0, y0), (x1, y1) = g["base"]
            self.assertAlmostEqual((y1 - y0) / (x1 - x0), slope, places=9)
            self.assertEqual(g["span_px"], mat.WALL_CELLS * 64 * mat.K)

    def test_wall_object_box_matches_normalize_rule(self):
        g = mat.wall_geometry("left")
        self.assertAlmostEqual(g["object_w_px"], mat.WALL_CELLS * 64 * 0.90 * mat.K, places=6)
        self.assertAlmostEqual(g["object_h_px"], 0.70 * 128 * mat.K, places=6)
        if ns is not None:
            cfg = {"footprint": [mat.WALL_CELLS, 1], "category": "wall_object"}
            w_cap, h_cap, _c, _f = ns.compute_caps(cfg, ns.DEFAULT_RULES, (1, 1), 1.0)
            self.assertAlmostEqual(g["object_w_px"], w_cap * mat.K, places=6)
            self.assertAlmostEqual(g["object_h_px"], h_cap * mat.K, places=6)

    def test_mid_slot_centre_height(self):
        g = mat.wall_geometry("right")
        self.assertAlmostEqual(mat.WALL_BASE_Y - g["slot_center"][1], 0.60 * 128 * mat.K, places=6)


class OutputTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        cls.out = cls.tmp.name
        assert mat.main(["--out", cls.out]) == 0

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def test_eight_expected_files(self):
        self.assertEqual(mat.template_files(), EXPECTED)
        self.assertEqual(sorted(os.listdir(self.out)), sorted(EXPECTED))

    def test_png_properties(self):
        from PIL import Image
        for name in EXPECTED:
            path = os.path.join(self.out, name)
            self.assertLessEqual(os.path.getsize(path), 200 * 1024, name)
            with Image.open(path) as im:
                self.assertEqual(im.size, (1024, 1024), name)
                rgb = im.convert("RGB")
                self.assertEqual(rgb.getpixel((0, 0)), (230, 230, 230), name)
                self.assertEqual(rgb.getpixel((1023, 1023)), (230, 230, 230), name)

    def test_diamond_vertices_are_drawn(self):
        from PIL import Image
        for w, d, cls in mat.FLOOR_SET:
            g = mat.floor_geometry(w, d, cls)
            with Image.open(os.path.join(self.out, "angle_%dx%d_%s.png" % (w, d, cls))) as im:
                rgb = im.convert("RGB")
                for key in ("left", "right", "top", "bottom"):
                    x, y = g["diamond"][key]
                    found = any(rgb.getpixel((int(round(x)) + dx, int(round(y)) + dy)) != (230, 230, 230)
                                for dx in range(-3, 4) for dy in range(-3, 4)
                                if 0 <= int(round(x)) + dx < 1024 and 0 <= int(round(y)) + dy < 1024)
                    self.assertTrue(found, (w, d, cls, key))

    def test_deterministic_bytes(self):
        with tempfile.TemporaryDirectory() as other:
            self.assertEqual(mat.main(["--out", other]), 0)
            for name in EXPECTED:
                a = hashlib.sha256(open(os.path.join(self.out, name), "rb").read()).hexdigest()
                b = hashlib.sha256(open(os.path.join(other, name), "rb").read()).hexdigest()
                self.assertEqual(a, b, name)

    def test_committed_templates_match_script(self):
        committed = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "art", "templates"))
        if not os.path.isdir(committed):
            self.skipTest("docs/art/templates yok")
        for name in EXPECTED:
            a = hashlib.sha256(open(os.path.join(self.out, name), "rb").read()).hexdigest()
            b = hashlib.sha256(open(os.path.join(committed, name), "rb").read()).hexdigest()
            self.assertEqual(a, b, name + ": betikle yeniden uretilmeli")


if __name__ == "__main__":
    unittest.main(verbosity=2)
