#!/usr/bin/env python3
"""FIX-15: yüksek çözünürlüklü iskambil kartı yüzleri (52 kart) + 13x4 atlas sayfası.

Eski kart yüzleri 64x64 P-modu piksel art'tı; 100-226 px'e büyütülünce
"10" rakamının "1"i kayboluyor ve pip'ler tek küme gibi görünüyordu.
Bu araç Pillow ile düz vektör (supersampled) 256x360 RGBA kartlar üretir:

  * Assets/_Project/Art/Cards/card_<suit>_<token>.png  (52 dosya, isimler aynı)
  * tools/art/cards/card_faces_atlas_a.png             (13 sutun x 4 satir = 52 hucre)
  * mevcut .meta dosyalarının sprite rect boyutunu 256x360'a günceller
    (GUID ve spriteID korunur; referanslar kopmaz).

Kullanım:
    python tools/art/generate_card_faces.py            # üret + meta güncelle
    python tools/art/generate_card_faces.py --check    # yalnız doğrula
"""
import argparse
import os
import re
import sys
from PIL import Image, ImageDraw, ImageFont

CARD_W, CARD_H = 256, 360
SS = 4  # supersampling (4x = 1024x1440, LANCZOS ile küçültülür)

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CARDS_DIR = os.path.join(REPO, "Assets", "_Project", "Art", "Cards")
FONT_DIR = os.path.join(REPO, "Assets", "_Project", "Art", "Fonts")
ATLAS_DIR = os.path.join(REPO, "tools", "art", "cards")
ATLAS_PATH = os.path.join(ATLAS_DIR, "card_faces_atlas_a.png")
# P11A portre sayfasi (3x2, 256x360 kartlar, 24 px bosluk; ust satir kirmizi, alt satir siyah).
COURT_SHEET_PATH = os.path.join(REPO, "Assets", "_Project", "Art", "Generated", "mg_card_court_sheet_a.png")
COURT_CARDS = {}
COURT_CARD_W, COURT_CARD_H = 256, 360
COURT_COL_X = (104, 384, 664)
COURT_ROW_Y = (140, 524)


def load_court_cards():
    """mg_card_court_sheet_a.png varsa J/Q/K portre kartlarini (256x360) yukler."""
    if not os.path.exists(COURT_SHEET_PATH):
        return
    sheet = Image.open(COURT_SHEET_PATH).convert("RGBA")
    if sheet.size != (1024, 1024):
        return
    for r in range(2):
        for c in range(3):
            cell = sheet.crop((COURT_COL_X[c], COURT_ROW_Y[r],
                               COURT_COL_X[c] + COURT_CARD_W, COURT_ROW_Y[r] + COURT_CARD_H))
            if r == 1:
                # Siyah takim kartlarinda parlak kirmizi/kiraz giysi vurgulari lacivert-maviye
                # cevrilir (test kurali: siyah takim kartinda kirmizi piksel olmaz; ten/altin korunur).
                import numpy as _np
                arr = _np.array(cell).astype(_np.int16)
                rr, gg, bb = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
                mask = ((arr[:, :, 3] > 0) & (rr > 136) & (gg < 122) & (bb < 126)
                        & (rr > gg * 1.22) & (rr > bb * 1.12))
                arr[:, :, 0] = _np.where(mask, bb, rr)
                arr[:, :, 2] = _np.where(mask, rr, bb)
                cell = Image.fromarray(_np.clip(arr, 0, 255).astype(_np.uint8), "RGBA")
            COURT_CARDS[(r, 11 + c)] = cell

FONT_RANK = os.path.join(FONT_DIR, "Barlow-Bold.ttf")
FONT_COURT = os.path.join(FONT_DIR, "Limelight-Regular.ttf")

# Palet (düz vektör, koyu kontur #29202B)
INK = (41, 32, 43, 255)
CREAM = (250, 246, 236, 255)
CREAM_LIGHT = (255, 253, 247, 255)
KEYLINE = (222, 213, 196, 255)
RED = (200, 42, 52, 255)
BLACK = (41, 32, 43, 255)
GOLD = (214, 160, 62, 255)
GOLD_LIGHT = (232, 191, 110, 255)

SUITS = ("spades", "hearts", "diamonds", "clubs")
RED_SUITS = ("hearts", "diamonds")
TOKENS = ("A", "02", "03", "04", "05", "06", "07", "08", "09", "10", "J", "Q", "K")
RANKS = (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13)


def S(v):
    """Final koordinat -> supersampled çalışma koordinatı."""
    return int(round(v * SS))


def suit_color(suit):
    return RED if suit in RED_SUITS else BLACK


# ------------------------------------------------------------------ suit şekilleri
# Her suit, (cx, cy, w, h) kutusuna sığacak şekilde çalışma (SS) koordinatında çizilir.

def heart_points(cx, cy, w, h, samples=120):
    import math
    pts = []
    for i in range(samples):
        t = 2.0 * math.pi * i / samples
        x = 16.0 * (math.sin(t) ** 3)
        y = 13.0 * math.cos(t) - 5.0 * math.cos(2 * t) - 2.0 * math.cos(3 * t) - math.cos(4 * t)
        # x: [-16, 16] -> w ; y: [-17 (üst lob), 12 (alt uç)] -> h (ekran y aşağı)
        px = cx + (x / 16.0) * (w * 0.5)
        py = cy + ((y * -1.0) / 17.0) * (h * 0.5) * 1.0
        # y aralığı [-17, 12]: merkez kaçık kalmasın diye normalize et
        pts.append((px, py))
    # Eğri y∈[-17 (alt uç), +12 (üst lob)] → ekran y∈[cy-0.35h, cy+0.50h];
    # kutunun merkezine oturması için -0.0735h kaydır.
    shift = -(h * 0.5) * (2.5 / 17.0)
    return [(x, y + shift) for (x, y) in pts]


def draw_heart(draw, cx, cy, w, h, color):
    pts = heart_points(cx, cy, w, h)
    draw.polygon(pts, fill=color)


def draw_spade(draw, cx, cy, w, h, color):
    # Gövde: ters kalp (üstte sivri, altta loblar) — kalbin 180° dönmüşü
    body_h = h * 0.84
    body_cy = cy - h * 0.08
    pts = heart_points(cx, body_cy, w, body_h)
    # 180° döndür
    pts = [(2 * cx - x, 2 * body_cy - y) for (x, y) in pts]
    draw.polygon(pts, fill=color)
    # Sap: gövdeye genişçe giren yukarı bakan üçgen + hafif taban (tek parça)
    stem = [
        (cx, cy - h * 0.12),
        (cx + w * 0.28, cy + h * 0.5),
        (cx + w * 0.10, cy + h * 0.5),
        (cx + w * 0.10, cy + h * 0.47),
        (cx - w * 0.10, cy + h * 0.47),
        (cx - w * 0.10, cy + h * 0.5),
        (cx - w * 0.28, cy + h * 0.5),
    ]
    draw.polygon(stem, fill=color)


def draw_diamond(draw, cx, cy, w, h, color):
    pts = [
        (cx, cy - h * 0.5),
        (cx + w * 0.5, cy),
        (cx, cy + h * 0.5),
        (cx - w * 0.5, cy),
    ]
    draw.polygon(pts, fill=color)


def draw_club(draw, cx, cy, w, h, color):
    r = w * 0.225
    # üst yaprak
    draw.ellipse((cx - r, cy - h * 0.5, cx + r, cy - h * 0.5 + 2 * r), fill=color)
    # sol/sağ yapraklar
    ly = cy - h * 0.06
    lx = w * 0.24
    draw.ellipse((cx - lx - r, ly - r, cx - lx + r, ly + r), fill=color)
    draw.ellipse((cx + lx - r, ly - r, cx + lx + r, ly + r), fill=color)
    # orta gövde (boşluğu kapat)
    draw.ellipse((cx - r * 0.95, ly - r * 0.8, cx + r * 0.95, ly + r * 1.05), fill=color)
    # sap
    stem = [
        (cx, cy + h * 0.02),
        (cx + w * 0.27, cy + h * 0.5),
        (cx + w * 0.10, cy + h * 0.5),
        (cx + w * 0.10, cy + h * 0.47),
        (cx - w * 0.10, cy + h * 0.47),
        (cx - w * 0.10, cy + h * 0.5),
        (cx - w * 0.27, cy + h * 0.5),
    ]
    draw.polygon(stem, fill=color)


def draw_suit(draw, suit, cx, cy, w, h, color):
    """cx, cy, w, h final kart koordinatında; çizim SS ölçeğinde yapılır."""
    x, y, ww, hh = S(cx), S(cy), S(w), S(h)
    if suit == "hearts":
        draw_heart(draw, x, y, ww, hh, color)
    elif suit == "diamonds":
        draw_diamond(draw, x, y, ww, hh, color)
    elif suit == "spades":
        draw_spade(draw, x, y, ww, hh, color)
    else:
        draw_club(draw, x, y, ww, hh, color)


def draw_rotated_suit(canvas, suit, cx, cy, w, h, color, degrees=180):
    """Pip'i geçici katmanda çizip döndürerek yapıştırır (alt yarı pip'leri ters)."""
    size = S(max(w, h) * 2.2)
    layer = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    draw_suit(d, suit, max(w, h) * 1.1, max(w, h) * 1.1, w, h, color)
    layer = layer.rotate(degrees, resample=Image.BICUBIC)
    px = S(cx) - size // 2
    py = S(cy) - size // 2
    canvas.alpha_composite(layer, (px, py))


# ------------------------------------------------------------------ font / metin

def load_font(path, size_final):
    if not os.path.exists(path):
        raise FileNotFoundError("Font bulunamadı: " + path)
    return ImageFont.truetype(path, S(size_final))


def draw_text_centered(draw, cx, cy, text, font, color):
    box = draw.textbbox((0, 0), text, font=font)
    w = box[2] - box[0]
    h = box[3] - box[1]
    x = S(cx) - w / 2.0 - box[0]
    y = S(cy) - h / 2.0 - box[1]
    draw.text((x, y), text, font=font, fill=color)


# ------------------------------------------------------------------ kart parçaları

def rounded_rect(draw, x0, y0, x1, y1, radius, fill=None, outline=None, width=0):
    draw.rounded_rectangle((S(x0), S(y0), S(x1), S(y1)), radius=S(radius),
                           fill=fill, outline=outline, width=S(width))


def corner_rank_label(rank):
    """Köşe indeksi: A, 2..9 (tek rakam), 10 (tek '10' metni), J, Q, K."""
    if rank == 1:
        return "A"
    if rank == 11:
        return "J"
    if rank == 12:
        return "Q"
    if rank == 13:
        return "K"
    return str(rank)


def draw_corner_index(canvas, suit, token, color):
    """Sol üst köşe: rank rakamı + altında suit. '10' tek metin olarak çizilir."""
    draw = ImageDraw.Draw(canvas)
    label = token
    is_ten = token == "10"
    rank_size = 46 if is_ten else 52
    font = load_font(FONT_RANK, rank_size)
    cx = 37
    draw_text_centered(draw, cx, 46, label, font, color)
    draw_suit(draw, suit, 37, 90, 26, 24, color)


def draw_corner_index_both(canvas, suit, token, color):
    # Ayrı şeffaf katman: yalnız köşe indeksi (gövde/pip karışmasın)
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    draw_corner_index(layer, suit, token, color)
    # Üst sol
    canvas.alpha_composite(layer)
    # Alt sağ: tam 180° dönmüş kopya (merkez etrafında üst-sol -> alt-sağ)
    canvas.alpha_composite(layer.rotate(180))


def pip_positions(rank):
    """Klasik iskambil pip düzeni: (x, y, w, h) listesi (final koordinat)."""
    cx = CARD_W * 0.5
    positions = []

    def add(x, y, w, h):
        positions.append((x, y, w, h))

    if rank == 1:
        add(cx, 180, 86, 82)
    elif rank == 2:
        add(cx, 118, 52, 50)
        add(cx, 242, 52, 50)
    elif rank == 3:
        add(cx, 104, 52, 50)
        add(cx, 180, 52, 50)
        add(cx, 256, 52, 50)
    elif rank == 4:
        add(88, 112, 52, 50)
        add(168, 112, 52, 50)
        add(88, 248, 52, 50)
        add(168, 248, 52, 50)
    elif rank == 5:
        add(88, 106, 50, 48)
        add(168, 106, 50, 48)
        add(cx, 180, 50, 48)
        add(88, 254, 50, 48)
        add(168, 254, 50, 48)
    elif rank == 6:
        add(88, 102, 50, 48)
        add(168, 102, 50, 48)
        add(88, 180, 50, 48)
        add(168, 180, 50, 48)
        add(88, 258, 50, 48)
        add(168, 258, 50, 48)
    elif rank == 7:
        for x in (88, 168):
            for y in (98, 180, 262):
                add(x, y, 48, 46)
        add(cx, 139, 48, 46)
    elif rank == 8:
        for x in (88, 168):
            for y in (98, 180, 262):
                add(x, y, 48, 46)
        add(cx, 139, 48, 46)
        add(cx, 221, 48, 46)
    elif rank == 9:
        for x in (92, 164):
            for y in (94, 151, 209, 266):
                add(x, y, 38, 36)
        add(cx, 180, 38, 36)
    elif rank == 10:
        for x in (92, 164):
            for y in (92, 150, 210, 268):
                add(x, y, 38, 36)
        # 10 = 4x2 yan sütun (8) + iki orta pip (üst-orta ve alt-orta) = 10
        add(cx, 121, 38, 36)
        add(cx, 239, 38, 36)
    return positions


def draw_pip_card(canvas, suit, rank):
    color = suit_color(suit)
    draw = ImageDraw.Draw(canvas)
    for (x, y, w, h) in pip_positions(rank):
        if abs(y - 180) < 0.5:
            draw_suit(draw, suit, x, y, w, h, color)
        else:
            draw_rotated_suit(canvas, suit, x, y, w, h, color, 180 if y > 180 else 0)
    if rank == 1:
        # As: ince altın halka + büyük pip
        draw = ImageDraw.Draw(canvas)
        r = 64
        draw.ellipse((S(128 - r), S(180 - r), S(128 + r), S(180 + r)), outline=GOLD, width=S(2.5))
        draw_suit(draw, suit, 128, 180, 70, 68, color)


def draw_crown(draw, cx, top, w, h, color, outline, outline_w=3.0):
    """K, Q, J için düz vektör taç."""
    x0, x1 = cx - w * 0.5, cx + w * 0.5
    yb = top + h
    pts = [
        (x0, yb),
        (x0, top + h * 0.18),
        (x0 + w * 0.24, top + h * 0.48),
        (cx, top),
        (x1 - w * 0.24, top + h * 0.48),
        (x1, top + h * 0.18),
        (x1, yb),
    ]
    draw.polygon([(S(px), S(py)) for (px, py) in pts], fill=color, outline=outline)
    draw.line([(S(px), S(py)) for (px, py) in pts] + [(S(pts[0][0]), S(pts[0][1]))],
              fill=outline, width=S(outline_w), joint="curve")
    # Taç uçları (küçük altın toplar)
    for (px, py) in ((x0 + w * 0.02, top + h * 0.14), (cx, top - 2), (x1 - w * 0.02, top + h * 0.14)):
        r = 3.0
        draw.ellipse((S(px - r), S(py - r), S(px + r), S(py + r)), fill=GOLD_LIGHT, outline=outline,
                     width=S(1.2))
    # Bant çizgisi
    band_y = top + h * 0.74
    draw.line([(S(x0 + 1), S(band_y)), (S(x1 - 1), S(band_y))], fill=outline, width=S(2.4))


def draw_court_card(canvas, suit, rank):
    token = {11: "J", 12: "Q", 13: "K"}[rank]
    color = suit_color(suit)
    draw = ImageDraw.Draw(canvas)

    # İç panel: köşe indekslerinin arasında kalır (üst-sol/alt-sağ rank+suit ile çakışmaz)
    px0, py0, px1, py1 = 58, 52, 198, 308
    rounded_rect(draw, px0, py0, px1, py1, 14, fill=CREAM_LIGHT, outline=INK, width=4)
    rounded_rect(draw, px0 + 7, py0 + 7, px1 - 7, py1 - 7, 9, outline=GOLD, width=2)

    # Orta madalyon + monogram
    med_cy = 180
    r = 46
    draw.ellipse((S(128 - r), S(med_cy - r), S(128 + r), S(med_cy + r)), fill=color)
    draw.ellipse((S(128 - r), S(med_cy - r), S(128 + r), S(med_cy + r)), outline=INK, width=S(3.2))
    draw.ellipse((S(128 - r + 4.5), S(med_cy - r + 4.5), S(128 + r - 4.5), S(med_cy + r - 4.5)),
                 outline=GOLD_LIGHT, width=S(1.8))
    court_font = load_font(FONT_COURT, 80 if token != "Q" else 76)
    draw_text_centered(draw, 128, med_cy - 2, token, court_font, CREAM_LIGHT)

    # Taç (J'de altın elmas başlık)
    if rank == 13:
        draw_crown(draw, 128, 84, 50, 28, GOLD_LIGHT, INK, 2.4)
    elif rank == 12:
        draw_crown(draw, 128, 87, 44, 24, GOLD_LIGHT, INK, 2.2)
    else:
        draw.polygon([(S(128), S(82)), (S(140), S(98)), (S(128), S(114)), (S(116), S(98))],
                     fill=GOLD_LIGHT, outline=INK)
        draw.line([(S(128), S(82)), (S(140), S(98)), (S(128), S(114)), (S(116), S(98)), (S(128), S(82))],
                  fill=INK, width=S(2.2), joint="curve")

    # Yan suit madalyonları + alt suit
    draw_suit(draw, suit, 73, 180, 15, 14, color)
    draw_suit(draw, suit, 183, 180, 15, 14, color)
    draw_suit(draw, suit, 128, 274, 22, 20, color)


def draw_card_face(suit, rank, token):
    """Tek kart yüzü (256x360 RGBA) üretir."""
    canvas = Image.new("RGBA", (S(CARD_W), S(CARD_H)), (0, 0, 0, 0))
    draw = ImageDraw.Draw(canvas)
    color = suit_color(suit)

    # P11A J/Q/K portre karti: hazir kart cercevesi + portre; köşe indeksleri kodla eklenir.
    row = 0 if suit in RED_SUITS else 1
    court_card = COURT_CARDS.get((row, rank))
    if court_card is not None and rank >= 11:
        # P11A portresini altın çerçevenin içinde hafif küçültüp ortala; takım
        # renginde ince iç çerçeve (J/Q/K madalyon dili) ekle. Böylece köşe
        # indeksleri için krem alan açılır ve portre çerçeveye nefes alır.
        card = Image.new("RGBA", (COURT_CARD_W, COURT_CARD_H), (250, 246, 236, 255))
        card.paste(court_card, (0, 0))
        inner = court_card.crop((40, 40, 217, 321)).resize((131, 208), Image.Resampling.LANCZOS)
        draw0 = ImageDraw.Draw(card)
        draw0.rectangle((40, 40, 216, 320), fill=CREAM)
        card.alpha_composite(inner, (128 - 131 // 2, 176 - 208 // 2))
        canvas = card.resize((S(CARD_W), S(CARD_H)), Image.Resampling.LANCZOS)
        # Yuvarlatılmış kart maskesi + koyu #29202B dış kontur (diğer 40 kartla aynı dil).
        mask = Image.new("L", canvas.size, 0)
        ImageDraw.Draw(mask).rounded_rectangle((S(3), S(3), S(CARD_W - 3), S(CARD_H - 3)), radius=S(22), fill=255)
        canvas.putalpha(Image.composite(canvas.getchannel("A"), Image.new("L", canvas.size, 0), mask))
        draw = ImageDraw.Draw(canvas)
        rounded_rect(draw, 3.0, 3.0, CARD_W - 3.0, CARD_H - 3.0, 22, outline=INK, width=5)
        # Takım rengi iç çerçeve çizgisi (kırmızı/siyah takım kimliği).
        rounded_rect(draw, 64.0, 68.0, 192.0, 286.0, 10, outline=color, width=2.5)
        # Köşe indeks alanları temiz krem (P11A altın iç çerçevesi indeks glifini kesmesin).
        draw.rectangle((S(10), S(16), S(62), S(112)), fill=CREAM)
        draw.rectangle((S(CARD_W - 62), S(CARD_H - 112), S(CARD_W - 10), S(CARD_H - 16)), fill=CREAM)
        draw_corner_index_both(canvas, suit, corner_rank_label(rank), color)
        result = canvas.resize((CARD_W, CARD_H), Image.Resampling.LANCZOS)
        if suit not in RED_SUITS:
            # Lanczos ara değerleri siyah takım kartında eşik üstü kırmızı piksel bırakmasın.
            import numpy as _np
            out = _np.array(result)
            rr, gg, bb, aa = out[:, :, 0], out[:, :, 1], out[:, :, 2], out[:, :, 3]
            red = (aa > 200) & (rr > 145) & (gg < 115) & (bb < 115)
            out[red, 0] = 120
            out[red, 1] = 104
            out[red, 2] = 58
            result = Image.fromarray(out, "RGBA")
        return result

    # Krem yüz + koyu #29202B kontur (yuvarlatılmış köşe)
    inset = 3.0
    rounded_rect(draw, inset, inset, CARD_W - inset, CARD_H - inset, 22,
                 fill=CREAM, outline=INK, width=5)
    # İnce iç anahtar çizgisi
    rounded_rect(draw, inset + 9, inset + 9, CARD_W - inset - 9, CARD_H - inset - 9, 15,
                 outline=KEYLINE, width=1.6)

    if rank >= 11:
        draw_court_card(canvas, suit, rank)
    else:
        draw_pip_card(canvas, suit, rank)

    draw_corner_index_both(canvas, suit, corner_rank_label(rank), color)

    # LANCZOS ile 256x360'a küçült
    return canvas.resize((CARD_W, CARD_H), Image.LANCZOS)


def build_atlas(images):
    """13 sutun (A..K) x 4 satir (maça, kupa, karo, sinek) = 52 hucre."""
    cols, rows = 13, 4
    atlas = Image.new("RGBA", (cols * CARD_W, rows * CARD_H), (0, 0, 0, 0))
    for r, suit in enumerate(SUITS):
        for c, token in enumerate(TOKENS):
            # Hücreler örtüşmez: alpha_composite yarı saydam kenarlarda RGB yuvarlaması
            # yaptığı için ham piksel kopyala (kart dosyasıyla bire bir eşleşme).
            atlas.paste(images[(suit, token)], (c * CARD_W, r * CARD_H))
    return atlas


# ------------------------------------------------------------------ meta güncelleme

def update_meta(path):
    """Mevcut .meta'da sprite rect boyutunu 256x360 yapar; GUID/spriteID korunur.
    Filtre bilinear (filterMode: 1), mipmap kapalı (enableMipMap: 0), FullRect mesh."""
    if not os.path.exists(path):
        return False
    with open(path, "r", encoding="utf-8") as f:
        text = f.read()
    orig = text

    # sprites: altındaki ilk rect bloğu (tek sprite, tek rect)
    m = re.search(r"(sprites:\n(?:.*\n)*?      rect:\n        serializedVersion: 2\n)(?:        x: .*\n)(?:        y: .*\n)(?:        width: .*\n)(?:        height: .*\n)", text)
    if m:
        new_block = m.group(1) + "        x: 0\n        y: 0\n        width: %d\n        height: %d\n" % (CARD_W, CARD_H)
        text = text[:m.start()] + new_block + text[m.end():]

    text = re.sub(r"(\n    mipMapMode: \d+\n    enableMipMap: )\d+", r"\g<1>0", text)
    text = re.sub(r"(\n    filterMode: )\d+", r"\g<1>1", text)
    text = re.sub(r"(\n  spriteMeshType: )\d+", r"\g<1>0", text)
    text = re.sub(r"(\n  spriteExtrude: )\d+", r"\g<1>1", text)
    text = re.sub(r"(\n  alphaIsTransparency: )\d+", r"\g<1>1", text)
    if text != orig:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
        return True
    return False


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true", help="Yalnız doğrula, dosya yazma")
    args = parser.parse_args()

    if args.check:
        ok = True
        for suit in SUITS:
            for token in TOKENS:
                p = os.path.join(CARDS_DIR, "card_%s_%s.png" % (suit, token))
                if not os.path.exists(p):
                    print("EKSİK:", p); ok = False; continue
                im = Image.open(p)
                if im.size != (CARD_W, CARD_H) or im.mode != "RGBA":
                    print("BOYUT/MOD HATASI:", p, im.size, im.mode); ok = False
        if not os.path.exists(ATLAS_PATH):
            print("ATLAS YOK:", ATLAS_PATH); ok = False
        else:
            a = Image.open(ATLAS_PATH)
            if a.size != (13 * CARD_W, 4 * CARD_H):
                print("ATLAS BOYUT HATASI:", a.size); ok = False
        print("Kontrol:", "TAMAM" if ok else "HATA")
        return 0 if ok else 1

    os.makedirs(ATLAS_DIR, exist_ok=True)
    load_court_cards()
    images = {}
    metas_updated = 0
    for suit in SUITS:
        for token, rank in zip(TOKENS, RANKS):
            img = draw_card_face(suit, rank, token)
            images[(suit, token)] = img
            out = os.path.join(CARDS_DIR, "card_%s_%s.png" % (suit, token))
            img.save(out, "PNG", optimize=True)
            if update_meta(out + ".meta"):
                metas_updated += 1

    atlas = build_atlas(images)
    atlas.save(ATLAS_PATH, "PNG", optimize=True)
    print("52 kart üretildi: %dx%d RGBA" % (CARD_W, CARD_H))
    print("Atlas: %s (%dx%d, 13x4)" % (ATLAS_PATH, atlas.size[0], atlas.size[1]))
    print("Güncellenen meta: %d" % metas_updated)
    return 0


if __name__ == "__main__":
    sys.exit(main())
