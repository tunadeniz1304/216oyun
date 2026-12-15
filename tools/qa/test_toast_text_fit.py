#!/usr/bin/env python3
"""R15 / BUG-R15-02: toast metinlerinin gerçek TTF (Barlow SemiBold) ölçümü.

Kanıtlanan: PlacementFeedback metinleri ve toast'a giden uzun mesajlar
330 px'lik kartta (272 px metin alanı, 18 px yazı) en fazla 2 satıra sığar;
2 satıra sığmayan aşırı uzun mesajlar (ör. QA sürücüsünün 64 karakterlik
diag mesajı) 18→12 px aralığında küçülerek 2 satırda ve 46 px'lik 2 satırlık
kart içinde tamamen okunur. Hiçbir yerde ellipsis/kesme yoktur.

Koşum: python -I tools/qa/test_toast_text_fit.py
"""
import re
import sys
import unittest
from pathlib import Path

from PIL import ImageFont

ROOT = Path(__file__).resolve().parents[2]
FONT_PATH = ROOT / "Assets" / "_Project" / "Art" / "Fonts" / "Barlow-SemiBold.ttf"
FEEDBACK_CS = ROOT / "Assets" / "_Project" / "Scripts" / "UI" / "Build" / "ItemPlacementView.cs"
HUD_CS = ROOT / "Assets" / "_Project" / "Scripts" / "UI" / "HudLayout.cs"

FONT_CACHE = {}


def font(size):
    if size not in FONT_CACHE:
        FONT_CACHE[size] = ImageFont.truetype(str(FONT_PATH), size)
    return FONT_CACHE[size]


def wrap(text, size, max_width):
    f = font(size)
    words = text.split(" ")
    lines = []
    cur = ""
    for w in words:
        cand = w if not cur else cur + " " + w
        if f.getlength(cand) <= max_width:
            cur = cand
        else:
            if cur:
                lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)
    return lines


def fit(text, max_width=272.0, max_lines=2, max_height=46.0, max_size=18, min_size=12):
    """En büyük punto: satır ≤ 2, satır genişliği ≤ max_width, blok yüksekliği ≤ max_height."""
    for size in range(max_size, min_size - 1, -1):
        lines = wrap(text, size, max_width)
        if len(lines) <= max_lines and all(font(size).getlength(l) <= max_width for l in lines):
            # TMP satır adımı: SDF LineHeight 108 / PointSize 90 = 1.2
            if len(lines) * 1.2 * size <= max_height:
                return size, lines
    return None, wrap(text, min_size, max_width)


def read_feedback_source():
    src = FEEDBACK_CS.read_text(encoding="utf-8")
    consts = dict(re.findall(r'public const string (\w+) = "([^"]+)";', src))
    return consts


def read_hud_const(name):
    src = HUD_CS.read_text(encoding="utf-8")
    m = re.search(r"public const (?:float|int) " + name + r" = ([0-9.]+)f?;", src)
    if not m:
        raise AssertionError("HudLayout sabiti bulunamadı: " + name)
    return float(m.group(1))


ITEM_NAMES = [
    "Hi-Lo Table", "Street Craps Table", "Slot Machine", "Wheel of Fortune",
    "Blackjack Table", "Video Poker Machine", "VIP Lounge Table", "Chandelier",
]

# Toast'a giden temsili uzun mesajlar (kuyruk + tek mesaj + QA diag).
LONG_TOAST_MESSAGES = [
    "Cannot place here (overlap). Press R to rotate or Esc to cancel.",  # QA sürücüsü diag (09c)
    "Warning: 2 table(s) have no dealer and will stay closed tonight.",
    "Cannot open the night: no tables placed.",
    "Blocked: overlap — rotate (R) or cancel (Esc)",
    "Blocked by trash — clean it up first",
    "Outside the room — pick a spot inside",
    "Can't move Video Poker Machine — try another spot",
    "Not enough cash for Video Poker Machine",
    "Placed Video Poker Machine (Standard).",
    "Sold Video Poker Machine for $1,234 (50%).",
    "Milestone complete: First $500",
    "Renovation complete.",
    "Placed Hi-Lo Table (Standard).",
    "Hired.",
    "Trash cleared.",
]


class TestToastTextFit(unittest.TestCase):
    def setUp(self):
        self.assertTrue(FONT_PATH.exists(), "Barlow-SemiBold.ttf yok: " + str(FONT_PATH))

    def test_layout_constants_match_r15_contract(self):
        self.assertEqual(18.0, read_hud_const("ToastRowFontSize"))
        self.assertEqual(22.0, read_hud_const("ToastRowLineHeight"))
        self.assertEqual(44.0, read_hud_const("ToastRowOneLineHeight"))
        self.assertEqual(50.0, read_hud_const("ToastRowTwoLineHeight"))
        self.assertEqual(2.0, read_hud_const("ToastMaxLines"))
        self.assertEqual(48.0, read_hud_const("ToastTextLeft"))
        self.assertEqual(6.0, read_hud_const("ToastTextRightInset"))
        self.assertEqual(2.0, read_hud_const("ToastRowInset"))
        self.assertEqual(6.0, read_hud_const("ToastPaddingY"))
        self.assertEqual(330.0, read_hud_const("ToastLeftColumnWidth"))
        self.assertEqual(172.0, read_hud_const("ToastLeftColumnHeight"))
        width = 330.0 - 2 * 2.0 - 48.0 - 6.0
        self.assertEqual(272.0, width, "metin alanı 272 px olmalı")
        worst = 6.0 * 2 + 3 * 50.0 + 2 * 4.0
        self.assertEqual(170.0, worst, "3×2 satır en kötü panel yüksekliği")
        self.assertLessEqual(worst, 172.0, "güvenli sol sütun dikdörtgenine sığar")
        self.assertGreaterEqual(50.0 - 4.0, 2 * 22.0, "2 satırlık kart iki satır adımına yeter (46 ≥ 44)")

    def test_placement_feedback_constants_exist_and_are_short(self):
        consts = read_feedback_source()
        for key in ("BlockedByTrash", "Occupied", "OutOfBounds", "TierLocked", "PowerLimit",
                    "NotEnoughCash", "PlacementGeneric", "MoveGeneric"):
            self.assertIn(key, consts, "PlacementFeedback." + key + " eksik")
        self.assertEqual("Blocked by trash — clean it up first", consts["BlockedByTrash"])
        self.assertEqual("Blocked: overlap — rotate (R) or cancel (Esc)", consts["Occupied"])
        self.assertEqual("Outside the room — pick a spot inside", consts["OutOfBounds"])
        for key, text in consts.items():
            self.assertNotIn("…", text, key + " ellipsis içermemeli")
            self.assertNotIn("_", text, key + " ham anahtar içermemeli")
            size, lines = fit(text)
            self.assertIsNotNone(size, key + " 2 satıra sığmalı: " + text)
            self.assertEqual(18, size, key + " 18 px'te 2 satıra sığmalı: " + text)
            self.assertLessEqual(len(lines), 2)

    def test_placement_feedback_and_item_messages_fit_two_lines_at_18px(self):
        consts = read_feedback_source()
        messages = list(consts.values())
        expanded = []
        for name in ITEM_NAMES:
            for code_text in (
                "Not enough cash for " + name,
                "Can't move " + name + " — try another spot",
                "Can't place " + name + " here",
                "Placed " + name + " (Standard).",
                "Placed " + name + " (Luxury).",
                "Moved " + name + ".",
                "Rotated " + name + ".",
                "Sold " + name + " for $1,234 (50%).",
            ):
                expanded.append(code_text)
        for text in messages + expanded:
            lines = wrap(text, 18, 272.0)
            self.assertLessEqual(len(lines), 2, "18 px'te en fazla 2 satır: " + text + " -> " + str(lines))
            for line in lines:
                self.assertLessEqual(font(18).getlength(line), 272.0 + 0.01, "satır taşmıyor: " + line)
                self.assertNotIn("…", line)
            # Tamamı okunur: kelimeler kaybolmaz.
            self.assertEqual(text.split(" "), " ".join(lines).split(" "), "metin kesilmedi: " + text)

    def test_long_messages_shrink_to_fit_two_lines_without_truncation(self):
        for text in LONG_TOAST_MESSAGES:
            size, lines = fit(text)
            self.assertIsNotNone(size, "2 satıra sığmalı: " + text)
            self.assertGreaterEqual(size, 12, "yazı 12 px altına küçülmemeli: " + text)
            self.assertLessEqual(len(lines), 2, "en fazla 2 satır: " + text)
            self.assertGreaterEqual(size, 18 if len(text) <= 48 else 12)
            if len(text) <= 48:
                self.assertEqual(18, size, "kısa/orta mesaj 18 px'ten küçülmemeli: " + text)
            for line in lines:
                self.assertLessEqual(font(size).getlength(line), 272.0 + 0.01, "satır taşmıyor: " + line)
            self.assertEqual(text.split(" "), " ".join(lines).split(" "), "metin kesilmedi: " + text)
            self.assertNotIn("…", " ".join(lines))

    def test_qa_diag_message_is_the_worst_case(self):
        # 09c karesindeki kesilen mesaj: 64 karakter; 18 px'te 3 satır, küçültülünce
        # 2 satır ve 46 px kart içinde tamamen okunur.
        text = "Cannot place here (overlap). Press R to rotate or Esc to cancel."
        lines18 = wrap(text, 18, 272.0)
        self.assertEqual(3, len(lines18), "18 px'te 3 satıra taşar (eski hatanın nedeni)")
        size, lines = fit(text)
        self.assertIsNotNone(size)
        self.assertEqual(2, len(lines))
        self.assertGreaterEqual(size, 14, "64 karakter 14 px üstünde 2 satıra sığar")
        self.assertLessEqual(len(lines) * 1.2 * size, 46.0 + 0.01)
        self.assertEqual(text.split(" "), " ".join(lines).split(" "))

    def test_modal_column_narrow_width_also_fits_with_shrink(self):
        # Modal şeridi 251 px → metin alanı 193 px; yine de 2 satır + küçültme ile okunur.
        for text in LONG_TOAST_MESSAGES:
            size, lines = fit(text, max_width=193.0)
            self.assertIsNotNone(size, "modal şeritte 2 satıra sığmalı: " + text)
            self.assertGreaterEqual(size, 12)
            self.assertLessEqual(len(lines), 2)
            self.assertEqual(text.split(" "), " ".join(lines).split(" "))


if __name__ == "__main__":
    unittest.main(verbosity=2)
