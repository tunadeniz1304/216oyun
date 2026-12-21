#!/usr/bin/env python3
"""Tests for tools/art/export_normalize_manifest.py (M12, HE-14).

Run: python -I tools/art/test_export_normalize_manifest.py      (or: python -m pytest tools/art)
The exporter is pure stdlib. Synthetic C# snippets and temp dirs are used for the unit
tests; two tests read the real ItemCatalogDefaults.cs and the itm_*.png names on disk
(names only, no image is opened). One test validates the real output with
normalize_sprite.load_manifest and is skipped when Pillow/numpy are missing.
"""
from __future__ import annotations

import contextlib
import importlib.util
import io
import json
import tempfile
import unittest
from pathlib import Path

_HERE = Path(__file__).resolve().parent


def _load(name: str):
    spec = importlib.util.spec_from_file_location(name, _HERE / f"{name}.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


ex = _load("export_normalize_manifest")

CATALOG = ex.DEFAULT_CATALOG
ITEMS_DIR = ex.DEFAULT_ITEMS_DIR

SIGNATURE = """private static void Add(List<ItemCatalogEntry> list, string id, string displayNameEn, ItemCategory category,
            GameKind gameKind, int price, int upkeep, int @P1@, int @P2@, int capacity,
            int attraction, int comfort, int security, int concealment,
            bool canBreak, bool isMachine, bool requiresDealer, int minTier, int wave, ThemeKind theme,
            string spriteStem)
        { }"""


def call(stem, a, b, name="Name"):
    """One Add(...) call; a/b fill the 8th/9th arguments (the width/height positions)."""
    return (f'Add(list, "{stem}_id", "{name}", ItemCategory.Game, GameKind.None, 1, 1, {a}, {b}, '
            f'0, 0, 0, 0, 0, false, false, false, 1, 1, ThemeKind.None, "{stem}");')


def catalog_text(calls, p1="width", p2="height"):
    body = "\n            ".join(calls)
    return ("public static class ItemCatalogDefaults {\n"
            "  public static void CreateAll() {\n            " + body + "\n  }\n  "
            + SIGNATURE.replace("@P1@", p1).replace("@P2@", p2) + "\n}\n")


def run_cli(argv):
    out, err = io.StringIO(), io.StringIO()
    with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
        code = ex.main(argv)
    return code, out.getvalue(), err.getvalue()


class CatalogParsingTests(unittest.TestCase):
    def test_known_records_from_real_catalog(self):
        catalog = ex.parse_catalog(CATALOG.read_text(encoding="utf-8-sig"))
        known = {
            "slot_machine": (1, 1),
            "roulette_table": (2, 2),
            "bar_counter": (2, 1),
            "sofa_set": (2, 1),          # catalog id seat_set -> sprite family sofa_set
            "craps_table": (2, 2),       # catalog id street_craps_table
            "crash_arcade": (1, 1),      # catalog id crash_machine
            "trash_pile": (2, 2),
            "chandelier": (1, 1),
        }
        self.assertEqual(8, len(known))
        for stem, footprint in known.items():
            self.assertEqual(footprint, catalog.get(stem), stem)

    def test_comments_and_string_commas_are_handled(self):
        text = catalog_text([
            '// Add(list, "commented_id", "Nope", C.A, G.A, 1, 1, 9, 9, 0, 0, 0, 0, 0, false, false, false, 1, 1, T.N, "commented");',
            call("alpha", 2, 1, name="Name, with (comma) // not a comment"),
            '/* Add(list, "block_id", "Nope", C.A, G.A, 1, 1, 9, 9, 0, 0, 0, 0, 0, false, false, false, 1, 1, T.N, "block"); */',
            call("beta", 1, 1),
        ])
        self.assertEqual({"alpha": (2, 1), "beta": (1, 1)}, ex.parse_catalog(text))

    def test_columns_follow_the_signature_not_fixed_positions(self):
        # Signature declares height before width: the 8th argument is the height.
        text = catalog_text([call("alpha", 1, 2)], p1="height", p2="width")
        self.assertEqual({"alpha": (2, 1)}, ex.parse_catalog(text))

    def test_same_stem_same_footprint_is_fine_conflict_is_an_error(self):
        ok = catalog_text([call("alpha", 2, 1), call("alpha", 2, 1)])
        self.assertEqual({"alpha": (2, 1)}, ex.parse_catalog(ok))
        bad = catalog_text([call("alpha", 2, 1), call("alpha", 1, 1)])
        with self.assertRaises(ex.CatalogError):
            ex.parse_catalog(bad)

    def test_format_changes_are_errors_not_silent_garbage(self):
        with self.assertRaises(ex.CatalogError):                     # no signature
            ex.parse_catalog("class X { void F() { Add(list, \"a\"); } }")
        no_calls = catalog_text([])
        with self.assertRaises(ex.CatalogError):                     # no calls
            ex.parse_catalog(no_calls)
        short = catalog_text(['Add(list, "a_id", "A", C.A, G.A, 1, 1, 2, 1, "alpha");'])
        with self.assertRaises(ex.CatalogError):                     # wrong argument count
            ex.parse_catalog(short)
        not_int = catalog_text([call("alpha", "Width", 1)])
        with self.assertRaises(ex.CatalogError):                     # width not a literal
            ex.parse_catalog(not_int)


class FileMappingTests(unittest.TestCase):
    def test_stem_of_file(self):
        cases = {
            "itm_slot_machine_standard_a.png": "slot_machine",   # quality
            "itm_crash_arcade_cheap_a.png": "crash_arcade",
            "itm_sofa_set_luxury_a.png": "sofa_set",
            "itm_bar_counter_vegas_a.png": "bar_counter",        # theme
            "itm_rug_neonclub_a.png": "rug",
            "itm_trash_pile_v1_a.png": "trash_pile",             # version
            "itm_trash_pile_v2_a.png": "trash_pile",
            "itm_toolbox_a.png": "toolbox",                      # plain family
            "itm_hilo_table_a.png": "hilo_table",                # last token is not a variant
            "Assets/_Project/Art/Generated/Items/itm_rug_palace_a.png": "rug",
            "rom_wall_right_t2_solid_a.png": None,               # not an item sprite
            "itm_slot_machine_standard.png": None,               # no _a suffix
            "itm__a.png": None,                                  # empty stem
        }
        for name, stem in cases.items():
            self.assertEqual(stem, ex.stem_of_file(name), name)

    def test_build_manifest_maps_footprints_and_lists_unknown_files(self):
        catalog = {"slot_machine": (1, 1), "sofa_set": (2, 1), "chandelier": (1, 1)}
        files = ["itm_sofa_set_standard_a.png", "itm_slot_machine_cheap_a.png",
                 "itm_chandelier_vegas_a.png", "itm_mystery_thing_a.png", "rom_x_a.png"]
        manifest, unmapped = ex.build_manifest(catalog, files)
        self.assertEqual(["itm_mystery_thing_a.png", "rom_x_a.png"], sorted(unmapped))
        self.assertEqual(
            {"itm_chandelier_vegas_a": {"footprint": [1, 1], "allow_translucent": True},
             "itm_slot_machine_cheap_a": {"footprint": [1, 1]},
             "itm_sofa_set_standard_a": {"footprint": [2, 1]}},
            manifest["objects"])
        self.assertEqual(1, manifest["schema"])
        self.assertEqual("PENDING_ART_DIRECTOR_APPROVAL", manifest["approval_status"])
        self.assertEqual(ex.MANIFEST_DEFAULTS, manifest["defaults"])

    def test_output_is_deterministic_lf_json(self):
        manifest, _ = ex.build_manifest({"rug": (1, 1)}, ["itm_rug_cheap_a.png", "itm_rug_vegas_a.png"])
        text = ex.manifest_to_text(manifest)
        self.assertEqual(text, ex.manifest_to_text(manifest))
        self.assertTrue(text.endswith("}\n"))
        self.assertNotIn("\r", text)
        self.assertEqual(manifest, json.loads(text))


class RealRepoTests(unittest.TestCase):
    def setUp(self):
        self.catalog = ex.parse_catalog(CATALOG.read_text(encoding="utf-8-sig"))
        self.files = ex.list_item_files(ITEMS_DIR)

    def test_every_itm_png_on_disk_maps_to_a_catalog_family(self):
        self.assertGreaterEqual(len(self.files), 125)
        manifest, unmapped = ex.build_manifest(self.catalog, self.files)
        self.assertEqual([], unmapped)
        self.assertEqual(len(self.files), len(manifest["objects"]))
        translucent = {k for k, v in manifest["objects"].items() if v.get("allow_translucent")}
        chandeliers = {f[:-4] for f in self.files if ex.stem_of_file(f) == "chandelier"}
        self.assertTrue(chandeliers)
        self.assertEqual(chandeliers, translucent)

    def test_real_manifest_passes_normalize_sprite_validation(self):
        try:
            ns = _load("normalize_sprite")
        except ImportError as e:  # Pillow / numpy missing
            self.skipTest(f"normalize_sprite needs Pillow/numpy: {e}")
        manifest, _ = ex.build_manifest(self.catalog, self.files)
        loaded = ns.load_manifest(manifest)  # raises ManifestError on any schema problem
        self.assertEqual(len(self.files), len(loaded["objects"]))
        self.assertEqual([2, 2], loaded["objects"]["itm_roulette_table_standard_a"]["footprint"])


class CliTests(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self._tmp.cleanup)
        self.tmp = Path(self._tmp.name)
        self.catalog = self.tmp / "ItemCatalogDefaults.cs"
        self.catalog.write_text(catalog_text([call("rug", 1, 1), call("sofa_set", 2, 1)]), encoding="utf-8")
        self.items = self.tmp / "Items"
        self.items.mkdir()

    def touch(self, *names):
        for n in names:
            (self.items / n).write_bytes(b"")

    def args(self, *extra):
        return ["--catalog", str(self.catalog), "--items-dir", str(self.items), *extra]

    def test_writes_manifest_and_ignores_meta_files(self):
        self.touch("itm_rug_cheap_a.png", "itm_rug_cheap_a.png.meta", "itm_sofa_set_vegas_a.png")
        out = self.tmp / "nested" / "objects.json"
        code, _, _ = run_cli(self.args("--out", str(out)))
        self.assertEqual(0, code)
        data = json.loads(out.read_text(encoding="utf-8"))
        self.assertEqual({"itm_rug_cheap_a": {"footprint": [1, 1]},
                          "itm_sofa_set_vegas_a": {"footprint": [2, 1]}}, data["objects"])
        first = out.read_bytes()
        self.assertEqual(0, run_cli(self.args("--out", str(out)))[0])
        self.assertEqual(first, out.read_bytes())

    def test_prints_json_to_stdout_without_out(self):
        self.touch("itm_rug_cheap_a.png")
        code, out, _ = run_cli(self.args())
        self.assertEqual(0, code)
        self.assertEqual({"itm_rug_cheap_a": {"footprint": [1, 1]}}, json.loads(out)["objects"])

    def test_unknown_file_is_listed_and_exits_1_without_writing(self):
        self.touch("itm_rug_cheap_a.png", "itm_unknown_thing_a.png")
        out = self.tmp / "objects.json"
        code, _, err = run_cli(self.args("--out", str(out)))
        self.assertEqual(1, code)
        self.assertIn("itm_unknown_thing_a.png", err)
        self.assertFalse(out.exists())

    def test_bad_input_exits_2(self):
        self.touch("itm_rug_cheap_a.png")
        self.assertEqual(2, run_cli(["--catalog", str(self.tmp / "missing.cs"),
                                     "--items-dir", str(self.items)])[0])
        self.assertEqual(2, run_cli(["--catalog", str(self.catalog),
                                     "--items-dir", str(self.tmp / "no_such_dir")])[0])
        self.catalog.write_text("class X {}", encoding="utf-8")
        self.assertEqual(2, run_cli(self.args())[0])
        empty = self.tmp / "Empty"
        empty.mkdir()
        self.catalog.write_text(catalog_text([call("rug", 1, 1)]), encoding="utf-8")
        self.assertEqual(2, run_cli(["--catalog", str(self.catalog), "--items-dir", str(empty)])[0])


if __name__ == "__main__":
    unittest.main()
