#!/usr/bin/env python3
"""screenshot_lint sentetik testleri (unittest). Koş: python -I tools/qa/test_screenshot_lint.py"""
import sys
import tempfile
import unittest
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import screenshot_lint as sl  # noqa: E402

W, H = 1920, 1080


def noise(seed=1):
    rng = np.random.default_rng(seed)
    return rng.integers(0, 256, size=(H, W, 3), dtype=np.uint8)


def save(dirpath, name, arr):
    p = Path(dirpath) / name
    Image.fromarray(arr).save(p)
    return p


def codes(result, frame=None):
    out = []
    for f in result["frames"]:
        if frame and f.name != frame:
            continue
        out.extend(x.code for x in f.findings)
    return out


class TestScreenshotLint(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.dir = Path(self.tmp.name)

    def tearDown(self):
        self.tmp.cleanup()

    def test_connected_components(self):
        mask = np.zeros((10, 10), bool)
        mask[1:4, 1:4] = True       # 9 px
        mask[6:9, 6:10] = True      # 12 px
        mask[4, 4] = True           # tek basina (capraz baglanmaz)
        comps = sl._connected_components(mask)
        self.assertEqual(sorted(c[0] for c in comps), [1, 9, 12])
        self.assertEqual(comps[0][:1], (12,))
        self.assertEqual(comps[0][1:], (6, 6, 9, 8))

    def test_clean_frame_no_findings(self):
        save(self.dir, "01_mainmenu.png", noise(1))
        result = sl.lint_directory(self.dir, expected=["01_mainmenu"])
        self.assertEqual(result["missing"], [])
        self.assertEqual(result["frames"][0].findings, [])

    def test_missing_frame(self):
        save(self.dir, "01_mainmenu.png", noise(2))
        result = sl.lint_directory(self.dir, expected=["01_mainmenu", "19_decision_card"])
        self.assertEqual(result["missing"], ["19_decision_card"])

    def test_empty_and_wrong_size_and_corrupt(self):
        (self.dir / "01_mainmenu.png").write_bytes(b"")
        small = np.random.default_rng(3).integers(0, 256, size=(600, 800, 3), dtype=np.uint8)
        save(self.dir, "02_character.png", small)
        (self.dir / "03_tutorial.png").write_bytes(b"bu png degil")
        result = sl.lint_directory(self.dir, expected=["01_mainmenu", "02_character", "03_tutorial"])
        self.assertIn("empty-file", codes(result, "01_mainmenu.png"))
        self.assertIn("wrong-size", codes(result, "02_character.png"))
        self.assertIn("unreadable", codes(result, "03_tutorial.png"))

    def test_byte_identical_duplicate(self):
        a = noise(4)
        save(self.dir, "01_mainmenu.png", a)
        save(self.dir, "09_continue.png", a.copy())
        result = sl.lint_directory(self.dir, expected=["01_mainmenu", "09_continue"])
        self.assertEqual(len(result["duplicates"]), 1)
        self.assertIn("duplicate", codes(result, "01_mainmenu.png"))
        self.assertIn("duplicate", codes(result, "09_continue.png"))

    def test_near_duplicate(self):
        a = noise(5)
        b = a.copy()
        b[0:10, 0:10] = 0  # kucuk degisiklik: MAD cok dusuk kalir
        save(self.dir, "04_street_scene.png", a)
        save(self.dir, "07_hud_goal.png", b)
        result = sl.lint_directory(self.dir, expected=["04_street_scene", "07_hud_goal"])
        self.assertEqual(len(result["duplicates"]), 1)
        self.assertIn("neredeyse", result["duplicates"][0][2])

    def test_e6_placeholder_block(self):
        a = noise(6)
        a[200:400, 300:500] = (230, 230, 230)  # 200x200 = 40000 px #E6E6E6
        save(self.dir, "03_tutorial.png", a)
        result = sl.lint_directory(self.dir, expected=["03_tutorial"])
        self.assertIn("placeholder-e6", codes(result, "03_tutorial.png"))
        f = result["frames"][0]
        self.assertTrue(any(x.location == "x300-499, y200-399" for x in f.findings if x.code == "placeholder-e6"))

    def test_white_square_lost_texture(self):
        a = noise(7)
        a[100:200, 100:200] = (255, 255, 255)  # 100x100 saf beyaz
        save(self.dir, "16_wardrobe.png", a)
        result = sl.lint_directory(self.dir, expected=["16_wardrobe"])
        self.assertIn("white-block", codes(result, "16_wardrobe.png"))

    def test_flat_screen(self):
        a = np.full((H, W, 3), (20, 20, 28), dtype=np.uint8)
        save(self.dir, "01_mainmenu.png", a)
        result = sl.lint_directory(self.dir, expected=["01_mainmenu"])
        self.assertIn("flat-frame", codes(result, "01_mainmenu.png"))
        self.assertIn("dominant-color", codes(result, "01_mainmenu.png"))

    def test_overexposed_warn(self):
        a = np.full((H, W, 3), 245, dtype=np.uint8)  # L=245 > 238, beyaz degil (<250)
        save(self.dir, "25_tier2_night.png", a)
        result = sl.lint_directory(self.dir, expected=["25_tier2_night"])
        self.assertIn("overexposed", codes(result, "25_tier2_night.png"))
        f = result["frames"][0]
        self.assertGreater(f.metrics["blown_ratio"], 0.20)

    def test_black_frame(self):
        a = np.zeros((H, W, 3), dtype=np.uint8)
        save(self.dir, "22_cutscene.png", a)
        result = sl.lint_directory(self.dir, expected=["22_cutscene"])
        self.assertIn("black-frame", codes(result, "22_cutscene.png"))

    def test_main_exit_code_and_report(self):
        save(self.dir, "01_mainmenu.png", noise(8))
        out = self.dir / "report.md"
        rc = sl.main([str(self.dir), "--expected-screens", str(self._expected_file()), "--out", str(out)])
        self.assertEqual(rc, 1)  # 19_decision_card eksik -> ERROR
        self.assertTrue(out.exists())
        md = out.read_text(encoding="utf-8")
        self.assertIn("19_decision_card", md)
        self.assertIn("# Ekran Görüntüsü Lint Raporu", md)

    def _expected_file(self):
        p = self.dir / "expected.txt"
        p.write_text("01_mainmenu\n19_decision_card\n", encoding="utf-8")
        return p

    def test_prefix_matching(self):
        # "02b" kisa adi, tam govde dosyasini karsilamali
        save(self.dir, "02b_character_randomize.png", noise(9))
        result = sl.lint_directory(self.dir, expected=["02b"])
        self.assertEqual(result["missing"], [])

    def test_allowlisted_near_duplicate_is_warn_with_reason(self):
        a = noise(10)
        b = a.copy()
        b[0:8, 0:8] = 0
        save(self.dir, "06b_instant_event.png", a)
        save(self.dir, "10_venue_night_crowd.png", b)
        allowlist = [{
            "frames": ["06b_instant_event.png", "10_venue_night_crowd.png"],
            "reason": "iki farkli oyun durumu",
        }]
        result = sl.lint_directory(
            self.dir,
            expected=["06b_instant_event", "10_venue_night_crowd"],
            cfg={"duplicate_allowlist": allowlist},
        )
        self.assertEqual(result["duplicates"], [])
        self.assertEqual(len(result["allowlisted_duplicates"]), 1)
        self.assertIn("duplicate-allowlisted", codes(result, "06b_instant_event.png"))
        self.assertIn("duplicate-allowlisted", codes(result, "10_venue_night_crowd.png"))
        self.assertNotIn("duplicate", codes(result, "06b_instant_event.png"))
        md = sl.render_markdown(result, self.dir)
        self.assertIn("iki farkli oyun durumu", md)
        self.assertIn("duplicate-allowlisted", md)

    def test_allowlist_never_suppresses_byte_identical_duplicate(self):
        a = noise(11)
        save(self.dir, "06b_instant_event.png", a)
        save(self.dir, "10_venue_night_crowd.png", a.copy())
        allowlist = [{
            "frames": ["06b_instant_event.png", "10_venue_night_crowd.png"],
            "reason": "semantik gerekce",
        }]
        result = sl.lint_directory(
            self.dir,
            expected=["06b_instant_event", "10_venue_night_crowd"],
            cfg={"duplicate_allowlist": allowlist},
        )
        self.assertEqual(len(result["duplicates"]), 1)
        self.assertEqual(result["allowlisted_duplicates"], [])
        self.assertIn("duplicate", codes(result, "06b_instant_event.png"))
        self.assertNotIn("duplicate-allowlisted", codes(result, "06b_instant_event.png"))

    def test_default_allowlist_is_narrow_and_has_reason(self):
        self.assertIn("21_phone", sl.QA8_REQUIRED)
        self.assertGreaterEqual(len(sl.DEFAULT_DUPLICATE_ALLOWLIST), 1)
        for entry in sl.DEFAULT_DUPLICATE_ALLOWLIST:
            self.assertEqual(2, len(entry["frames"]))
            self.assertTrue(entry["reason"].strip())


if __name__ == "__main__":
    unittest.main(verbosity=2)
