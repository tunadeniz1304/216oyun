"""build_grid_kit testleri (unittest, yalniz stdlib).

Calistir:  python -I -m unittest discover -s tools/art/grid_kit -p "test_*.py" -v
Istege bagli: GRID_KIT_POC_OUT=<klasor> -> poc_room*.png testten de oraya yazilir.
"""
import json
import os
import shutil
import sys
import tempfile
import unittest
from fractions import Fraction

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_grid_kit as gk  # noqa: E402

CFG = gk.DEFAULT_CONFIG
SKIN_NAMES = sorted(gk.SKINS)


def opaque(img, x, y):
    return img.alpha(x, y) != 0


def column_rows(img, x):
    return [y for y in range(img.h) if opaque(img, x, y)]


class KitTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.mkdtemp(prefix="grid_kit_test_")
        cls.out = os.path.join(cls.tmp, "out")
        gk.build_all(CFG, SKIN_NAMES, cls.out)
        cls.pieces = {s: {n: gk.read_png(os.path.join(cls.out, s, n + ".png")) for n in gk.PIECE_NAMES}
                      for s in SKIN_NAMES}

    @classmethod
    def tearDownClass(cls):
        shutil.rmtree(cls.tmp, ignore_errors=True)

    def P(self, name, skin="warm_wood"):
        return self.pieces[skin][name]

    # ---------------------------------------------------------------- zemin
    def test_floor_tile_size_binary_alpha_and_slope(self):
        t = self.P("floor_tile")
        self.assertEqual((t.w, t.h), (128, 64))
        for y in range(t.h):
            for x in range(t.w):
                self.assertIn(t.alpha(x, y), (0, 255))
        # kenar egimi 2:1: ust yarida her satir her yana 2 px genisler
        for y in range(32):
            xs = [x for x in range(t.w) if opaque(t, x, y)]
            self.assertEqual((xs[0], xs[-1]), (63 - 2 * y, 64 + 2 * y), "satir %d" % y)
            self.assertEqual(len(xs), xs[-1] - xs[0] + 1)
        for y in range(32, 64):
            xs = [x for x in range(t.w) if opaque(t, x, y)]
            self.assertEqual((xs[0], xs[-1]), (2 * y - 63, 190 - 2 * y), "satir %d" % y)

    def test_floor_6x6_no_gap_no_overlap(self):
        n = 6
        t = self.P("floor_tile")
        cover = {}
        for j in range(n):
            for i in range(n):
                cx, cy = 64 * (i - j) + 64, 32 * (i + j) + 32      # hucre merkezi (sahne)
                for y in range(t.h):
                    for x in range(t.w):
                        if opaque(t, x, y):
                            p = (cx - 64 + x, cy - 32 + y)
                            cover[p] = cover.get(p, 0) + 1
        self.assertEqual(max(cover.values()), 1, "ust uste binme var")
        self.assertEqual(len(cover), n * n * sum(1 for y in range(64) for x in range(128) if opaque(t, x, y)))
        # bagimsiz beklenen bolge: 0<=x<6, 0<=y<6 (yari-acik), piksel merkezi
        expected = set()
        for gy in range(-2, 32 * 2 * n + 2):
            for gx in range(-64 * n - 2, 64 * n + 66):
                X, Y = Fraction(2 * gx + 1, 2), Fraction(2 * gy + 1, 2)
                x = X / 128 + Y / 64
                y = Y / 64 - X / 128
                if 0 <= x < n and 0 <= y < n:
                    expected.add((gx + 64, gy))   # +64: kutu merkezi kaydirmasi (cx-64 ofseti ile ayni)
        self.assertEqual(set(cover), expected, "bosluk var ya da bolge disina tasma")

    # ---------------------------------------------------------------- duvar
    def _face_cols(self, img):
        return range(14, 78)

    def test_wall_segments_base_slope_and_height(self):
        for name, sign in (("wall_left_seg", -1), ("wall_right_seg", 1)):
            img = self.P(name)
            self.assertEqual(img.w, 2 * (32 + CFG.thickness_px))
            pts = [(x, max(column_rows(img, x))) for x in self._face_cols(img)]
            n = len(pts)
            mx = sum(p[0] for p in pts) / n
            my = sum(p[1] for p in pts) / n
            slope = sum((p[0] - mx) * (p[1] - my) for p in pts) / sum((p[0] - mx) ** 2 for p in pts)
            self.assertAlmostEqual(abs(slope), 0.5, delta=0.01, msg=name)
            self.assertEqual(slope < 0, sign < 0, name)
            mid = column_rows(img, img.w // 2)
            total = mid[-1] - mid[0] + 1
            self.assertAlmostEqual(total, CFG.wall_total_height_px, delta=2, msg=name)
            self.assertEqual(len(mid), total, "orta sutunda delik var")

    def test_wall_layer_shares(self):
        img = self.P("wall_left_seg")
        sk = gk.get_skin("warm_wood")
        col = img.w // 2
        counts = {"cap": 0, "face": 0, "lam": 0}
        for y in column_rows(img, col):
            c = img.get(col, y)[:3]
            if c == sk.color("cap", None, 0, 0):
                counts["cap"] += 1
            elif c == sk.color("face", "l", 0, 0):
                counts["face"] += 1
            elif c in (sk.color("lambri", "l", 0, 0), sk.color("rail", "l", 0, 0), sk.color("skirting", "l", 0, 0)):
                counts["lam"] += 1
            else:
                self.fail("bilinmeyen renk %r" % (c,))
        total = sum(counts.values())
        self.assertAlmostEqual(counts["cap"] / total, 0.10, delta=0.02)
        self.assertAlmostEqual(counts["face"] / total, 0.58, delta=0.025)
        self.assertAlmostEqual(counts["lam"] / total, 0.31, delta=0.02)

    def test_left_and_right_drawn_separately(self):
        l, r = self.P("wall_left_seg"), self.P("wall_right_seg")
        self.assertEqual((l.w, l.h), (r.w, r.h))
        # cekirdek alfa maskeleri (birlesim tasmasi haric) aynalidir ama renkler (yuz golgesi) farkli: flipX degil, ayri cizim
        sp = gk.piece_specs(CFG)
        lc = gk.extract_piece(CFG, gk.get_skin("warm_wood"), sp["wall_left_seg"], seam_overlap=False)
        rc = gk.extract_piece(CFG, gk.get_skin("warm_wood"), sp["wall_right_seg"], seam_overlap=False)
        for y in range(lc.h):
            for x in range(lc.w):
                self.assertEqual(opaque(lc, x, y), opaque(rc, rc.w - 1 - x, y))
        c_l = l.get(l.w // 2, l.h // 2)
        c_r = r.get(r.w // 2, r.h // 2)
        self.assertNotEqual(c_l, c_r)
        self.assertLess(sum(c_l[:3]), sum(c_r[:3]))   # sol yuz koyu

    def test_end_and_corner_shapes(self):
        tp, hz = CFG.thickness_px, CFG.face_z_px
        c = self.P("corner_inner")
        self.assertEqual((c.w, c.h), (2 * tp, tp + hz))
        rows = [y for y in range(c.h) if any(opaque(c, x, y) for x in range(c.w))]
        self.assertEqual(rows, list(range(tp)))     # yalniz ust kapak eskenar dortgeni (kare kose ust yuzu)
        for name in ("wall_left_end", "wall_right_end"):
            e = self.P(name)
            self.assertEqual(e.w, tp)
            self.assertEqual(e.h, hz + tp // 2)

    # ---------------------------------------------------------------- kapi boslugu
    DOORS = (("wall_left_door", "wall_left_seg"), ("wall_right_door", "wall_right_seg"))

    def test_door_canvas_and_pivot_equal_segment(self):
        with open(os.path.join(self.out, "pivots.json"), encoding="utf-8") as f:
            pieces = json.load(f)["pieces"]
        for skin in SKIN_NAMES:
            for door, seg in self.DOORS:
                d, s = self.P(door, skin), self.P(seg, skin)
                self.assertEqual((d.w, d.h), (s.w, s.h), (skin, door))
        for door, seg in self.DOORS:
            for key in ("size_px", "pivot_px_from_top_left", "pivot_normalized_unity",
                        "pivot_offset_from_reference_cell_center_wu"):
                self.assertEqual(pieces[door][key], pieces[seg][key], (door, key))

    def test_door_join_columns_identical_to_segment(self):
        # Yuzun iki ucundaki sove sutunlari ve birlesim tasmasi duz segmentle ayni: komsuyla dikis farki 0.
        tp, jamb = CFG.thickness_px, CFG.door_jamb_px
        for skin in SKIN_NAMES:
            for door, seg in self.DOORS:
                d, s = self.P(door, skin), self.P(seg, skin)
                cols = list(range(tp + jamb)) + list(range(d.w - tp - jamb, d.w))
                diff = [(x, y) for x in cols for y in range(d.h) if d.get(x, y) != s.get(x, y)
                        and (opaque(d, x, y) or opaque(s, x, y))]
                self.assertEqual(diff, [], (skin, door))

    def test_door_opening_height_and_lintel(self):
        # Duvarin arkasinin gorundugu (saydam) sutunlarda: lento altindan taban cizgisine 0,92 wu, ustunde 0,23 wu.
        for skin in SKIN_NAMES:
            for door, seg in self.DOORS:
                d, s = self.P(door, skin), self.P(seg, skin)
                checked = 0
                for x in range(d.w):
                    wall = column_rows(s, x)
                    holes = [y for y in wall if not opaque(d, x, y)]
                    if not holes:
                        continue
                    self.assertEqual(holes, list(range(holes[0], holes[-1] + 1)), (door, x))
                    self.assertAlmostEqual(wall[-1] + 1 - holes[0], 0.92 * gk.PPU, delta=1, msg=(door, x))
                    self.assertAlmostEqual(holes[0] - wall[0], 0.23 * gk.PPU, delta=1.5, msg=(door, x))
                    checked += 1
                self.assertGreater(checked, 25, door)

    def test_door_room_matches_direct_render(self):
        doors = {("left_seg", 2), ("right_seg", 1)}
        for skin in SKIN_NAMES:
            sk = gk.get_skin(skin)
            pix = self._compose(skin, doors=doors)[0]
            direct = gk.render_direct(CFG, sk, 4, 4, doors=doors)
            diff = {p for p in set(pix) | set(direct) if pix.get(p) != direct.get(p)}
            self.assertLessEqual(len(diff), 2, (skin, sorted(diff)[:5]))    # serbest sag uc toleransi (asagidaki test)
            solid = self._compose(skin)[0]
            changed = {p for p in solid if pix.get(p) != solid[p]}
            self.assertTrue(changed)
            jamb = CFG.door_jamb_px
            for (x, _y) in changed:                                         # degisen yalniz iki kapinin acikligi
                self.assertTrue(-192 + jamb <= x < -128 - jamb or 64 + jamb <= x < 128 - jamb, x)

    # ---------------------------------------------------------------- kompozit
    def _compose(self, skin, nx=4, ny=4, **kw):
        return gk.compose_room(self.pieces[skin], nx, ny, CFG, **kw)

    def test_composite_equals_direct_render_overlap_is_same_color(self):
        # Birlesim tasmasi (SEAM_OVERLAP_PX) yalniz AYNI renkli piksellerle ust uste biner: renk cakismasi yok.
        # Tek tolerans: serbest sag uc yakininda en fazla 2 px (komsu segmentin tasmasi uc parcasinin disina cikar).
        for skin in SKIN_NAMES:
            direct = gk.render_direct(CFG, gk.get_skin(skin), 4, 4)
            pix, overlaps, conflicts = self._compose(skin)
            self.assertGreater(overlaps, 0)
            diff = {p for p in set(pix) | set(direct) if pix.get(p) != direct.get(p)}
            self.assertLessEqual(len(diff), 2, (skin, sorted(diff)[:5]))
            for (x, _y) in diff:
                self.assertGreaterEqual(x, 64 * 4 - 1, "fark serbest sag uc disinda")
            # kose/sol uc: hic fark yok (kose cizgisi kare kalir)
            self.assertFalse([p for p in diff if p[0] <= 0])

    def test_floor_only_composite_has_no_overlap(self):
        for skin in SKIN_NAMES:
            pix, overlaps, conflicts = self._compose(skin, walls=False)
            self.assertEqual((overlaps, conflicts), (0, 0), skin)
            direct = {p: c for p, c in gk.render_direct(CFG, gk.get_skin(skin), 4, 4).items()
                      if gk.get_scene(CFG, 4, 4).labels()[p][0] == "floor"}
            self.assertEqual(pix, direct, skin)

    def test_walls_have_no_seams(self):
        pix, overlaps, _conflicts = self._compose("warm_wood", floor=False)
        self.assertGreater(overlaps, 0)       # birlesim tasmasi var
        cols = {}
        for (x, y) in pix:
            cols.setdefault(x, []).append(y)
        for x, ys in cols.items():
            ys.sort()
            self.assertEqual(ys[-1] - ys[0] + 1, len(ys), "sutun %d: delik/dikis" % x)

    def test_seam_overlap_only_on_wall_segments_and_matches_neighbor_color(self):
        sk = gk.get_skin("warm_wood")
        sp = gk.piece_specs(CFG)
        for name in gk.PIECE_NAMES:
            with_ov = gk.extract_piece(CFG, sk, sp[name])
            without = gk.extract_piece(CFG, sk, sp[name], seam_overlap=False)
            extra = [(x, y) for y in range(with_ov.h) for x in range(with_ov.w)
                     if opaque(with_ov, x, y) and not opaque(without, x, y)]
            if name in gk.SEAM_NEIGHBOR_DELTA:
                self.assertGreater(len(extra), 100, name)
                self.assertLess(len(extra), 400, name)
            else:
                self.assertEqual(extra, [], name)
            self.assertEqual((with_ov.w, with_ov.h), (without.w, without.h))   # kutu/pivot sozlesmesi ayni

    def _bilinear_composite(self, pieces, skin_name, shift=0.5):
        """Walls-only oda; her parca Unity benzeri DUZ-ALFA bilinear (x'te `shift` px kaymis) ornekleyip
        yesil zemin uzerine alfa-over birlestirilir. Dondurur: (piksel -> RGB, dogrudan cizim)."""
        nx = ny = 4
        labels = gk.get_scene(CFG, nx, ny).labels()
        direct = {p: c for p, c in gk.render_direct(CFG, gk.get_skin(skin_name), nx, ny).items()
                  if labels[p][0] != "floor"}
        out = {}
        for name, i, j in gk.draw_sequence(nx, ny, floor=False):
            img = pieces[name]
            ox, oy = gk.piece_origin(name, nx, ny, CFG, i, j)
            for yy in range(img.h):
                for xx in range(-1, img.w + 1):
                    def tex(c):
                        return img.get(c, yy) if 0 <= c < img.w else (0, 0, 0, 0)
                    a_, b_ = tex(xx), tex(xx + 1)
                    v = tuple(a_[k] * (1 - shift) + b_[k] * shift for k in range(4))
                    al = v[3] / 255.0
                    if al <= 0:
                        continue
                    p = (ox + xx, oy + yy)
                    bg = out.get(p, (0.0, 255.0, 0.0))
                    out[p] = tuple(v[k] * al + bg[k] * (1 - al) for k in range(3))
        return out, direct

    def _seam_error_pixels(self, pieces):
        out, direct = self._bilinear_composite(pieces, "warm_wood")
        bad = 0
        for (x, y), rgba in direct.items():
            nbrs = [direct.get((x + dx, y + dy)) for dx in (-2, -1, 0, 1, 2) for dy in (-2, -1, 0, 1, 2)]
            if any(n != rgba for n in nbrs):
                continue                                       # yalniz duz renkli ic bolgeler (katman/kenar sinirlari disinda)
            if abs(x) <= 3 or abs(abs(x) - 256) <= 16:
                continue                                       # ic kose dikey cizgisi ve serbest uclar (tasarim geregi farkli renk)
            got = out.get((x, y), (0, 255, 0))
            if max(abs(got[k] - rgba[k]) for k in range(3)) > 8:
                bad += 1
        return bad

    def test_bilinear_seam_invisible_vs_old_geometry(self):
        sk = gk.get_skin("warm_wood")
        sp = gk.piece_specs(CFG)
        old = {n: gk.extract_piece(CFG, sk, sp[n], seam_overlap=False, bleed=False) for n in gk.PIECE_NAMES}
        e_old = self._seam_error_pixels(old)
        e_new = self._seam_error_pixels(self.pieces["warm_wood"])
        self.assertGreater(e_old, 300, "eski uretim dikis gostermeliydi: %d px" % e_old)
        # yeni: duvar yuzu/lambri dikisi yok; kalan <=8 px ic kose kapagi capraz kenarindadir (kapak, 1 px basamak)
        self.assertLessEqual(e_new, 8, "yeni uretimde dikis kaldi: %d px" % e_new)

    def test_bleed_fills_rgb_of_transparent_edge_pixels_only(self):
        for name in gk.BLEED_PIECES:
            img = self.P(name)
            border = 0
            for y in range(img.h):
                for x in range(img.w):
                    c = img.get(x, y)
                    if c[3] == 0:
                        if c[:3] != (0, 0, 0):
                            border += 1
                    else:
                        self.assertEqual(c[3], 255)
            self.assertGreater(border, 20, name)       # kenarda bleed var
        t = self.P("floor_tile")                        # zemin dokunulmaz: hucre cizgisi gorunur kalsin
        for y in range(t.h):
            for x in range(t.w):
                c = t.get(x, y)
                if c[3] == 0:
                    self.assertEqual(c, (0, 0, 0, 0))

    def test_inner_corner_is_straight_vertical_no_chamfer(self):
        sk = gk.get_skin("warm_wood")
        pix = self._compose("warm_wood")[0]
        left = {sk.color(m, "l", 0, 0) for m in ("face", "rail", "lambri", "skirting")}
        right = {sk.color(m, "r", 0, 0) for m in ("face", "rail", "lambri", "skirting")}
        self.assertFalse(left & right)
        hz = CFG.face_z_px
        checked = 0
        for y in range(-hz + 2, -2):          # kapak altindan tabana: duvar yuzu satirlari
            a, b = pix.get((-1, y)), pix.get((0, y))
            self.assertIsNotNone(a, y)
            self.assertIsNotNone(b, y)
            self.assertIn(a[:3], left, "satir %d sol" % y)
            self.assertIn(b[:3], right, "satir %d sag" % y)
            checked += 1
        self.assertGreater(checked, 100)
        # kose kapagi: ust yuzu kare (eskenar dortgen) ve iki duvar ust yuzu ile ayni renk/duzlem
        cap = sk.color("cap", None, 0, 0)
        self.assertEqual(pix[(0, -hz - 1)][:3], cap)
        self.assertEqual(pix[(0, -hz - CFG.thickness_px)][:3], cap)

    def test_poc_room_saved(self):
        out = os.environ.get("GRID_KIT_POC_OUT")
        for skin in SKIN_NAMES:
            pix = self._compose(skin)[0]
            img = gk.pixels_to_image(pix)
            gpix = self._compose(skin, debug_grid=True)[0]
            gimg = gk.pixels_to_image(gpix)
            self.assertGreater(img.w, 500)
            if out:
                gk.write_png(os.path.join(out, skin, "poc_room.png"), img)
                gk.write_png(os.path.join(out, skin, "poc_room_grid.png"), gimg)
                if skin == gk.DEFAULT_SKIN:
                    gk.write_png(os.path.join(out, "poc_room.png"), img)

    # ---------------------------------------------------------------- skin
    def test_geometry_identical_across_skins(self):
        ref = SKIN_NAMES[0]
        for s in SKIN_NAMES[1:]:
            for n in gk.PIECE_NAMES:
                a, b = self.pieces[ref][n], self.pieces[s][n]
                self.assertEqual((a.w, a.h), (b.w, b.h))
                for y in range(a.h):
                    for x in range(a.w):
                        self.assertEqual(a.alpha(x, y), b.alpha(x, y), "%s/%s" % (s, n))

    def test_skins_visibly_different(self):
        means = []
        for s in SKIN_NAMES:
            m = []
            for n in ("floor_tile", "wall_left_seg"):
                img = self.pieces[s][n]
                px = [img.get(x, y)[:3] for y in range(img.h) for x in range(img.w) if opaque(img, x, y)]
                m.append(tuple(sum(c[i] for c in px) / len(px) for i in range(3)))
            means.append(m)
        for i in range(len(means)):
            for j in range(i + 1, len(means)):
                for k in range(2):
                    d = sum(abs(means[i][k][c] - means[j][k][c]) for c in range(3))
                    self.assertGreater(d, 60, (SKIN_NAMES[i], SKIN_NAMES[j]))

    def test_outline_option_keeps_alpha_and_floor(self):
        sk = gk.get_skin("warm_wood")
        plain = self.pieces["warm_wood"]
        lined = gk.build_pieces(CFG, sk, outline=True)
        ink = sk.outline_color() + (255,)
        for n in gk.PIECE_NAMES:
            a, b = plain[n], lined[n]
            for y in range(a.h):
                for x in range(a.w):
                    self.assertEqual(a.alpha(x, y), b.alpha(x, y))
        self.assertEqual(plain["floor_tile"].data, lined["floor_tile"].data)   # zemin konturlanmaz
        for n in ("wall_left_seg", "wall_right_seg", "wall_left_end", "wall_right_end", "corner_inner"):
            img = lined[n]
            n_ink = sum(1 for y in range(img.h) for x in range(img.w) if img.get(x, y) == ink)
            self.assertGreater(n_ink, 0, n)
        # segment ici dikis yok: orta sutun, yuz bolgesinde (kapak/zemin sinirlari disinda) kontur 1-2 px
        seg = lined["wall_left_seg"]
        col = seg.w // 2
        inked = [y for y in column_rows(seg, col) if seg.get(col, y) == ink]
        self.assertLessEqual(len(inked), 4)

    # ---------------------------------------------------------------- sozlesme
    def test_pivots_json_single_file_and_contract(self):
        path = os.path.join(self.out, "pivots.json")
        with open(path, encoding="utf-8") as f:
            data = json.load(f)
        for s in SKIN_NAMES:
            self.assertFalse(os.path.exists(os.path.join(self.out, s, "pivots.json")))
        self.assertEqual(data["ppu"], 128)
        self.assertEqual(set(data["pieces"]), set(gk.PIECE_NAMES))
        ft = data["pieces"]["floor_tile"]
        self.assertEqual(ft["pivot_normalized_unity"], [0.5, 0.5])
        ls = data["pieces"]["wall_left_seg"]
        self.assertEqual(ls["pivot_normalized_unity"][0], 0.5)
        self.assertEqual(ls["pivot_offset_from_reference_cell_center_wu"], [-0.25, 0.125])
        self.assertEqual(data["pieces"]["wall_right_seg"]["pivot_offset_from_reference_cell_center_wu"], [0.25, 0.125])
        for n, p in data["pieces"].items():
            img = self.P(n)
            self.assertEqual(p["size_px"], [img.w, img.h])
            px, py = p["pivot_px_from_top_left"]
            self.assertEqual(p["pivot_normalized_unity"], [round(px / img.w, 6), round(1 - py / img.h, 6)])

    def test_deterministic_byte_for_byte(self):
        other = os.path.join(self.tmp, "out2")
        gk.build_all(CFG, SKIN_NAMES, other)
        for root, _dirs, files in os.walk(self.out):
            for f in files:
                a = os.path.join(root, f)
                b = os.path.join(other, os.path.relpath(a, self.out))
                with open(a, "rb") as fa, open(b, "rb") as fb:
                    self.assertEqual(fa.read(), fb.read(), a)

    def test_height_setting_is_respected(self):
        cfg = gk.Config(wall_total_height_px=160)
        pieces = gk.build_pieces(cfg, gk.get_skin("warm_wood"))
        img = pieces["wall_left_seg"]
        mid = column_rows(img, img.w // 2)
        self.assertAlmostEqual(mid[-1] - mid[0] + 1, 160, delta=2)


if __name__ == "__main__":
    unittest.main()
