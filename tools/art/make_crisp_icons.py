#!/usr/bin/env python3
"""UI-1: HUD/panel ikonlarini hedef boyutta konturlu ve keskin uretir.

Yaptigi is:
  1. Islenen her ikonun orijinalini (ilk calismada) references/out/icon_originals/
     altina yedekler; sonraki calismalarda daima yedekten uretir (idempotent).
  2. Kucultmeden once koyu konturu (koyu piksel maskesini morfolojik genisletme
     ile) hedef olcekte ~2 px kalacak sekilde kalinlastirir.
  3. Hedef boyut oncelikle sanat entegrasyon testlerindeki spesifikasyon
     tablosundan (SPEC_TARGET_PX) alinir; orada olmayan ikonlarda goruntulendigi
     en buyuk boyutun 2 kati, en az 64 en fazla 128 px (en uzun kenar) kurali
     uygulanir. Yuksek kaliteli (premultiplied alpha + LANCZOS) kucultur ve
     UnsharpMask ile hafif keskinlestirir.
  4. Ayni dosya adina yazar; ikon .meta dosyalarinda yalnizca enableMipMap 0,
     filterMode 1, maxTextureSize 128, textureCompression 0 alanlarini duzenler.

Ayrica krem hap/buton/kart zeminlerini (ui_pill_bg_a, ui_button_cream_a,
ui_card_cream_a) orijinal yedeklerinden duz krem dolgu + 2 px koyu kontur +
3 px altta duz golge seridi olarak, ayni boyut ve ayni koshe yaricapiyla
yeniden uretir. (Koshe yaricapi orijinal alfa maskesinin alan/bbox oranindan
hesaplanir; .meta dosyalarina dokunulmaz.)

Kullanim:
  python tools/art/make_crisp_icons.py
  python tools/art/make_crisp_icons.py --icons-only
  python tools/art/make_crisp_icons.py --pills-only
  python tools/art/make_crisp_icons.py --check

--check yalnizca rapor uretir, dosyalara yazmaz.
"""

from __future__ import annotations

import argparse
import math
import re
import shutil
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
GENERATED = ROOT / "Assets" / "_Project" / "Art" / "Generated"
ICON_BACKUP_DIR = ROOT / "references" / "out" / "icon_originals"
UI_BACKUP_DIR = ROOT / "references" / "out" / "ui_originals"

# Koyu kontur / murekkep rengi (mevcut AI ikon konturlarinin medyani).
INK = (43, 34, 44)
# Duz krem dolgu (UiTheme.Cream100 = #F4F1E8).
CREAM = (244, 241, 232)
# 3 px duz alt golge seridi (sicak taupe; orijinal golge ailesiyle uyumlu).
FLAT_SHADOW = (184, 176, 160)

MIN_TARGET = 64
MAX_TARGET = 128
TARGET_CONTOUR_PX = 2.0  # hedef olcekte istenen koyu kontur kalinligi (px)

SSAA = 8  # krem zeminler icin supersampling carpani (kenar yumusatma)
PILL_OUTLINE_PX = 2.0
PILL_SHADOW_PX = 3.0

# ---------------------------------------------------------------------------
# Ikon listesi: dosya koku -> kodda goruntulendigi en buyuk boyut (px).
# Ayrintili kullanim yerleri docs/qa/UI1_ICON_SIZES.md dosyasindadir.
# ---------------------------------------------------------------------------
ICON_DISPLAY_PX = {
    # --- HUD / panel AI ikonlari ---
    "icon_ai_card_a": 200,          # DecisionEventCard IllustrationIcon yedegi
    "icon_ai_cash_a": 200,          # DecisionEventCard yedegi; HUD 34, Wardrobe 20
    "icon_ai_event_alarm_a": 200,   # DecisionEventCard yedegi; InstantEventCard 72, Bar 40
    "icon_ai_event_badge_a": 200,   # HUD LICENSED 50, Decision 200, Bar 40
    "icon_ai_event_bottle_a": 200,
    "icon_ai_event_eye_a": 200,
    "icon_ai_event_glove_a": 200,
    "icon_ai_event_pipe_a": 200,
    "icon_ai_event_power_a": 200,
    "icon_ai_event_queue_a": 200,
    "icon_ai_event_roulette_a": 200,  # HUD toolbar 34, Decision 200
    "icon_ai_event_trash_a": 200,
    "icon_ai_event_trophy_a": 200,  # HUD CityRank 42, Ranking empty 56, Decision 200
    "icon_ai_event_vipstar_a": 200,
    "icon_ai_event_wrench_a": 200,
    "icon_ai_flame_a": 200,         # HUD HeatIcon 34, Decision 200
    "icon_ai_handshake_a": 200,     # HudCommissioner anahtari, Decision ArtSpriteKeys
    "icon_ai_heart_a": 34,          # HudSatisfactionIconKey (HUD hucre ikonu)
    "icon_ai_shield_check_a": 34,   # HudTrustHighIconKey; Wardrobe 20, tik ~10
    "icon_ai_shield_empty_a": 34,   # HudTrustLowIconKey
    "icon_ai_shield_half_a": 34,    # HUD TrustIcon 34
    "icon_ai_star_a": 34,           # HUD ReputationIcon 34, yildizlar 17, CityMap 28
    "icon_ai_tool_build_a": 34,     # HUD toolbar 34
    "icon_ai_tool_finance_a": 64,   # HUD toolbar 34, NightReport NetProfitIcon 64
    "icon_ai_tool_hire_a": 34,      # HUD toolbar 34, Staff refresh 18
    "icon_ai_tool_stats_a": 34,     # HUD toolbar 34
    "icon_ai_tool_team_a": 34,      # Staff modal baslik ikonu 34
    # --- Beyaz (tint'lenen) vektor glifler ---
    "ui_g_icon_attributes": 18,     # CharacterCreation adim rozeti
    "ui_g_icon_audio": 22,          # Settings bolum basligi
    "ui_g_icon_check": 16,          # adim tik rozeti / settings onay rozeti
    "ui_g_icon_chevron_left": 20,   # CharacterCreation satir oklari
    "ui_g_icon_chevron_right": 20,
    "ui_g_icon_clock": 22,          # MainMenu buton ikonu
    "ui_g_icon_confirm": 18,        # CharacterCreation adim rozeti
    "ui_g_icon_display": 22,        # Settings bolum basligi
    "ui_g_icon_exit": 22,           # MainMenu buton ikonu
    "ui_g_icon_folder": 22,         # MainMenu buton ikonu
    "ui_g_icon_gameplay": 22,       # Settings bolum basligi
    "ui_g_icon_gear": 26,           # Settings/credits madalyon basligi; MainMenu 22
    "ui_g_icon_identity": 18,       # CharacterCreation adim rozeti
    "ui_g_icon_look": 18,           # CharacterCreation adim rozeti
    "ui_g_icon_person": 18,         # CharacterCreation adim rozeti
    "ui_g_icon_play": 22,           # MainMenu buton ikonu; PlanPanel 18
    "ui_g_icon_ratio_169": 72,      # Settings cozunurluk glifi 72x40.5
    "ui_g_icon_star": 26,           # Credits madalyon basligi; MainMenu 22
    # --- Koken mini ikonlari ---
    "ui_icon_origin_dock_rat_a": 34,
    "ui_icon_origin_ex_bookkeeper_a": 34,
    "ui_icon_origin_street_hustler_a": 34,
    # --- Karar karti etki ikonlari ---
    "ui_decision_effect_cash_a": 16,
    "ui_decision_effect_commissioner_a": 16,
    "ui_decision_effect_heat_a": 16,
    "ui_decision_effect_reputation_a": 16,
    "ui_decision_effect_risk_a": 16,
    "ui_decision_effect_trust_a": 16,
    # --- Gece raporu ikonlari / madalyalari ---
    "ui_rep_icon_electric_a": 24,
    "ui_rep_icon_expense_a": 24,
    "ui_rep_icon_heat_a": 24,
    "ui_rep_icon_income_a": 24,
    "ui_rep_icon_rent_a": 24,
    "ui_rep_icon_reputation_a": 24,
    "ui_rep_icon_trust_a": 24,
    "ui_rep_icon_wages_a": 24,
    "ui_ms_medal_bronze_a": 16,
    "ui_ms_medal_gold_a": 16,
    "ui_ms_medal_silver_a": 16,
    "ui_ms_medal_star_a": 16,
    # --- Personel paneli ikonlari ---
    "ui_staff_role_accountant_a": 24,
    "ui_staff_role_artist_a": 24,
    "ui_staff_role_bartender_a": 24,
    "ui_staff_role_cleaner_a": 24,
    "ui_staff_role_dealer_a": 24,
    "ui_staff_role_doorman_a": 24,
    "ui_staff_role_manager_a": 24,
    "ui_staff_role_security_a": 24,
    "ui_staff_role_technician_a": 24,
    "ui_staff_role_waiter_a": 24,
    "ui_staff_trait_bruiser_a": 16,
    "ui_staff_trait_eager_a": 16,
    "ui_staff_trait_honest_a": 16,
    "ui_staff_trait_informant_a": 16,
    "ui_staff_trait_lazy_a": 16,
    "ui_staff_trait_lightfingers_a": 16,
    "ui_staff_stat_fatigue_a": 16,
    "ui_staff_stat_loyalty_a": 16,
    "ui_staff_stat_morale_a": 16,
    "ui_staff_stat_skill_a": 16,
    # --- Sokak mini masa buton ikonlari ---
    "ui_tbl_icon_keyboard": 24,
    "ui_tbl_icon_play": 24,
}

# Sanat entegrasyon testlerinde boyutu birebir denetlenen ikonlar icin
# spesifikasyon hedefleri (px, kare kenari). Bu tablo ICON_DISPLAY_PX'ten
# onceliklidir; testte beklenen boyut = uretilen PNG boyutu olmalidir.
#   - P12MenuArtIntegrationTests.P12OriginIcons_Are64SquareTransparentSprites -> 64
#   - IntModalsArtIntegrationTests.P10_P11B_ReportArt_AreAtTargetSizeWithMeta -> 128 (satir ikonlari + madalyalar)
#   - IntModalsArtIntegrationTests.P12_StaffArt_SheetsAreSlicedIntoIndividualSprites -> 64
#   - IntModalsArtIntegrationTests.P12_DecisionArt_PaperIs9Slice64_EffectIconsSliced -> 64
SPEC_TARGET_PX = {
    # P12MenuArtIntegrationTests: koken mini ikonlari
    "ui_icon_origin_dock_rat_a": 64,
    "ui_icon_origin_ex_bookkeeper_a": 64,
    "ui_icon_origin_street_hustler_a": 64,
    # IntModalsArtIntegrationTests: P10/P11B gece raporu satir ikonlari
    "ui_rep_icon_electric_a": 128,
    "ui_rep_icon_expense_a": 128,
    "ui_rep_icon_heat_a": 128,
    "ui_rep_icon_income_a": 128,
    "ui_rep_icon_rent_a": 128,
    "ui_rep_icon_reputation_a": 128,
    "ui_rep_icon_trust_a": 128,
    "ui_rep_icon_wages_a": 128,
    # IntModalsArtIntegrationTests: P10/P11B gece raporu madalyalari
    "ui_ms_medal_bronze_a": 128,
    "ui_ms_medal_gold_a": 128,
    "ui_ms_medal_silver_a": 128,
    "ui_ms_medal_star_a": 128,
    # IntModalsArtIntegrationTests: P12 personel ikonlari
    "ui_staff_role_accountant_a": 64,
    "ui_staff_role_artist_a": 64,
    "ui_staff_role_bartender_a": 64,
    "ui_staff_role_cleaner_a": 64,
    "ui_staff_role_dealer_a": 64,
    "ui_staff_role_doorman_a": 64,
    "ui_staff_role_manager_a": 64,
    "ui_staff_role_security_a": 64,
    "ui_staff_role_technician_a": 64,
    "ui_staff_role_waiter_a": 64,
    "ui_staff_trait_bruiser_a": 64,
    "ui_staff_trait_eager_a": 64,
    "ui_staff_trait_honest_a": 64,
    "ui_staff_trait_informant_a": 64,
    "ui_staff_trait_lazy_a": 64,
    "ui_staff_trait_lightfingers_a": 64,
    "ui_staff_stat_fatigue_a": 64,
    "ui_staff_stat_loyalty_a": 64,
    "ui_staff_stat_morale_a": 64,
    "ui_staff_stat_skill_a": 64,
    # IntModalsArtIntegrationTests: P12 karar karti etki ikonlari
    "ui_decision_effect_cash_a": 64,
    "ui_decision_effect_commissioner_a": 64,
    "ui_decision_effect_heat_a": 64,
    "ui_decision_effect_reputation_a": 64,
    "ui_decision_effect_risk_a": 64,
    "ui_decision_effect_trust_a": 64,
}

# Kare olmayan ikonlar icin (genislik, yukseklik) goruntuleme olcusu.
NON_SQUARE_DISPLAY = {
    "ui_g_icon_ratio_169": (72.0, 40.5),
}

# Ayni stilistik krem zeminler (duz krem + 2 px koyu kontur + 3 px alt golge).
CREAM_SURFACES = (
    "ui_pill_bg_a",
    "ui_button_cream_a",
    "ui_card_cream_a",
)


def clamp(v: float, lo: float, hi: float) -> float:
    return max(lo, min(hi, v))


def target_size_for(name: str, src_w: int, src_h: int) -> tuple[int, int]:
    """Hedef PNG boyutu: once test spesifikasyonu, yoksa goruntuleme x2 (64..128 px)."""
    if name in SPEC_TARGET_PX:
        target = int(SPEC_TARGET_PX[name])
        if src_w == src_h:
            return target, target
        if src_w > src_h:
            return target, max(1, int(round(src_h * target / src_w)))
        return max(1, int(round(src_w * target / src_h))), target

    if name in NON_SQUARE_DISPLAY:
        dw, dh = NON_SQUARE_DISPLAY[name]
        display_long = max(dw, dh)
        target_long = int(round(clamp(display_long * 2.0, MIN_TARGET, MAX_TARGET)))
        # En uzun kenari hedefe getir, en-boy oranini kaynaktan koru.
        if src_w >= src_h:
            tw = target_long
            th = max(1, int(round(src_h * target_long / src_w)))
        else:
            th = target_long
            tw = max(1, int(round(src_w * target_long / src_h)))
        return tw, th

    display_px = ICON_DISPLAY_PX[name]
    target = int(round(clamp(display_px * 2.0, MIN_TARGET, MAX_TARGET)))
    if src_w == src_h:
        return target, target
    if src_w > src_h:
        return target, max(1, int(round(src_h * target / src_w)))
    return max(1, int(round(src_w * target / src_h))), target


def backup_once(path: Path, backup_dir: Path) -> Path:
    """Orijinali ilk calismada yedekler; sonraki calismalarda yedegi dondurur."""
    backup_dir.mkdir(parents=True, exist_ok=True)
    backup = backup_dir / path.name
    if not backup.exists():
        shutil.copy2(path, backup)
    return backup


def histogram_nonzero_count(mask: Image.Image) -> int:
    """0-disi piksel sayisi."""
    hist = mask.histogram()
    return sum(hist[1:])


def is_colored(img: Image.Image, alpha_mask: Image.Image) -> bool:
    """Saydam olmayan bolgede renk doygunlugu var mi? (beyaz glif = False)"""
    r, g, b, _ = img.split()
    mx = ImageChops.lighter(ImageChops.lighter(r, g), b)
    mn = ImageChops.darker(ImageChops.darker(r, g), b)
    sat = ImageChops.subtract(mx, mn)
    sat = ImageChops.multiply(sat, alpha_mask)
    # 20'den buyuk doygunluk farki olan piksel var mi?
    return histogram_nonzero_count(sat.point(lambda v: 255 if v > 20 else 0)) > 0


def dark_ink_mask(img: Image.Image, alpha: Image.Image) -> Image.Image:
    """Koyu kontur/cekirdek maskesi: alfa icinde max(R,G,B) <= 60."""
    r, g, b, _ = img.split()
    mx = ImageChops.lighter(ImageChops.lighter(r, g), b)
    dark = mx.point(lambda v: 255 if v <= 60 else 0)
    opaque = alpha.point(lambda v: 255 if v > 16 else 0)
    return ImageChops.multiply(dark, opaque)


def erode_binary(mask: Image.Image, steps: int) -> Image.Image:
    """Ikili maskeyi 3x3 MinFilter ile adim adim asindirir (her adim 1 px)."""
    out = mask
    for _ in range(max(0, steps)):
        out = out.filter(ImageFilter.MinFilter(3))
    return out


def paint_ink(img: Image.Image, mask: Image.Image) -> Image.Image:
    """Maskeli piksellerin RGB'sini INK rengine cevirir; alfa korunur."""
    rgb = img.convert("RGB")
    ink = Image.new("RGB", img.size, INK)
    painted = Image.composite(ink, rgb, mask)
    _, _, _, a = img.split()
    return Image.merge("RGBA", (*painted.split(), a))


def sharpen_rgba(img: Image.Image, is_glyph: bool) -> Image.Image:
    """Hafif UnsharpMask; beyaz gliflerde agirlikli olarak alfa kanalina."""
    r, g, b, a = img.split()
    rgb = Image.merge("RGB", (r, g, b))
    if is_glyph:
        # Beyaz glifte sekil alfada; RGB zaten duz beyaz.
        sharp_a = a.filter(ImageFilter.UnsharpMask(radius=0.8, percent=110, threshold=2))
        return Image.merge("RGBA", (r, g, b, sharp_a))
    sharp_rgb = rgb.filter(ImageFilter.UnsharpMask(radius=0.8, percent=90, threshold=2))
    sharp_a = a.filter(ImageFilter.UnsharpMask(radius=0.8, percent=55, threshold=3))
    return Image.merge("RGBA", (*sharp_rgb.split(), sharp_a))


def process_icon(name: str, backup: Path, check_only: bool) -> tuple[int, int, int, int]:
    """Bir ikonu yedekten uretir. (src_w, src_h, target_w, target_h) dondurur."""
    src = Image.open(backup).convert("RGBA")
    src_w, src_h = src.size
    tw, th = target_size_for(name, src_w, src_h)

    work = src.copy()
    _, _, _, alpha = work.split()
    opaque_mask = alpha.point(lambda v: 255 if v > 128 else 0)
    dark = dark_ink_mask(work, alpha)
    dark_pixels = histogram_nonzero_count(dark)
    colored = is_colored(work, opaque_mask)
    is_glyph = (not colored) and dark_pixels == 0

    if not is_glyph:
        scale = tw / float(src_w)  # en/boy korundugu icin yukseklikte de ayni
        desired_src_thickness = TARGET_CONTOUR_PX / max(scale, 1e-6)

        if dark_pixels == 0:
            # Renkli ama konturu olmayan ikon (or. icon_ai_event_queue_a):
            # siluetten hedef ~2 px kalinliginda koyu kontur halkasi uret.
            steps = max(1, int(round(desired_src_thickness)))
            inner = erode_binary(opaque_mask, steps)
            ring = ImageChops.subtract(opaque_mask, inner)
            work = paint_ink(work, ring)
        else:
            # Mevcut kontur kaynak olcekte ~%1.7 kalinliginda kabul edilir;
            # hedef olcekte 2 px'e ulasmak icin iceri dogru genislet.
            estimated_existing = max(2.0, 0.017 * max(src_w, src_h))
            radius = int(round(desired_src_thickness - estimated_existing))
            shrinking = (tw < src_w) or (th < src_h)
            if shrinking and radius < 1:
                radius = 1
            radius = int(clamp(radius, 0, 12))
            if radius > 0:
                dilated = dark.filter(ImageFilter.MaxFilter(2 * radius + 1))
                # Var olan koyu piksellerin rengini koru; yalnizca yeni
                # genisleyen halkayi murekkep rengiyle boya.
                grown = ImageChops.multiply(dilated, alpha.point(lambda v: 255 if v > 16 else 0))
                new_dark = ImageChops.subtract(grown, dark)
                work = paint_ink(work, new_dark)

    if (src_w, src_h) != (tw, th):
        # Premultiplied alpha ile LANCZOS: saydam kenarda koyu hale olmaz.
        work = work.convert("RGBa").resize((tw, th), Image.Resampling.LANCZOS).convert("RGBA")

    work = sharpen_rgba(work, is_glyph)
    work = work.convert("RGBA")

    if not check_only:
        work.save(GENERATED / f"{name}.png", format="PNG", optimize=True)
    return src_w, src_h, tw, th


def update_icon_meta(name: str, check_only: bool) -> bool:
    """Ikon .meta'sinda yalniz 4 alani ister: mipmap 0, bilinear 1, max 128, sikistirma 0."""
    meta_path = GENERATED / f"{name}.png.meta"
    if not meta_path.exists():
        raise FileNotFoundError(meta_path)
    original = meta_path.read_text(encoding="utf-8")

    updated = re.sub(r"(?m)^(\s*enableMipMap:) \d+", r"\1 0", original)
    updated = re.sub(r"(?m)^(\s*filterMode:) \d+", r"\1 1", updated)
    updated = re.sub(r"(?m)^(\s*maxTextureSize:) \d+", r"\1 128", updated)
    updated = re.sub(r"(?m)^(\s*textureCompression:) \d+", r"\1 0", updated)

    if updated != original and not check_only:
        meta_path.write_text(updated, encoding="utf-8", newline="")
    return updated != original


def rounded_rect_mask(size: tuple[int, int], box: tuple[float, float, float, float],
                      radius: float, scale: int = 1) -> Image.Image:
    """Supersample kutusunda (scale carpaniyla) yuvarlatilmis dikdortgen maskesi."""
    w, h = size
    mask = Image.new("L", (w * scale, h * scale), 0)
    draw = ImageDraw.Draw(mask)
    x0, y0, x1, y1 = [v * scale for v in box]
    r = max(0.0, radius * scale)
    # PIL rounded_rectangle dahil koordinatlari kullanir; keskin kose icin
    # [x0, y0, x1-1, y1-1] gibi davranmamasi icin 1 px iceri alinir.
    x1 -= 1
    y1 -= 1
    draw.rounded_rectangle((x0, y0, x1, y1), radius=r, fill=255)
    return mask


def estimate_corner_radius(alpha: Image.Image) -> tuple[int, int, int, int, float]:
    """Orijinal alfa maskesinden bbox ve dortgen alan farkindan koshe yaricapi."""
    hist = alpha.histogram()
    area = sum(hist[1:])
    bbox = alpha.getbbox()
    if bbox is None or area <= 0:
        raise ValueError("Bos alfa maskesi")
    x0, y0, x1, y1 = bbox
    w = x1 - x0
    h = y1 - y0
    r = math.sqrt(max(0.0, (w * h - area) / (4.0 - math.pi)))
    r = clamp(r, 2.0, min(w, h) / 2.0)
    return x0, y0, x1, y1, r


def process_cream_surface(name: str, backup: Path, check_only: bool) -> tuple[int, int]:
    """Krem zemin: duz krem dolgu + 2 px koyu kontur + 3 px duz alt golge."""
    src = Image.open(backup).convert("RGBA")
    w, h = src.size
    alpha = src.getchannel("A")
    x0, y0, x1, y1, radius = estimate_corner_radius(alpha)

    # Tasi tam kaplamayan orijinal kenar bosluklarini koru (ayni bbox).
    # Supersample tuvali: tum goruntu olceginde.
    W, H = w * SSAA, h * SSAA
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    outer = (float(x0), float(y0), float(x1), float(y1))
    body_h = (y1 - y0) - PILL_SHADOW_PX
    body = (float(x0), float(y0), float(x1), float(y0) + body_h)

    # 1) Alt golge: tam dis siluet (aynı koshe yaricapi), duz renk.
    shadow_mask = rounded_rect_mask((w, h), outer, radius, SSAA)
    shadow_layer = Image.new("RGBA", (W, H), (*FLAT_SHADOW, 255))
    canvas.paste(shadow_layer, (0, 0), shadow_mask)

    # 2) Govde: once 2 px koyu kontur, sonra 2 px iceri gomulu duz krem dolgu.
    body_mask = rounded_rect_mask((w, h), body, radius, SSAA)
    ink_layer = Image.new("RGBA", (W, H), (*INK, 255))
    canvas.paste(ink_layer, (0, 0), body_mask)

    inner = (
        body[0] + PILL_OUTLINE_PX,
        body[1] + PILL_OUTLINE_PX,
        body[2] - PILL_OUTLINE_PX,
        body[3] - PILL_OUTLINE_PX,
    )
    inner_radius = max(0.5, radius - PILL_OUTLINE_PX)
    inner_mask = rounded_rect_mask((w, h), inner, inner_radius, SSAA)
    cream_layer = Image.new("RGBA", (W, H), (*CREAM, 255))
    canvas.paste(cream_layer, (0, 0), inner_mask)

    # BOX (alan ortalamasi) ile indir: LANCZOS'un aydinlik halkasi/ringing'i
    # olmaz; ic bolge tam duz krem kalir, siluet orijinal bbox disina tasmaz.
    out = canvas.resize((w, h), Image.Resampling.BOX).convert("RGBA")

    if not check_only:
        out.save(GENERATED / f"{name}.png", format="PNG", optimize=True)
    return w, h


def main() -> int:
    parser = argparse.ArgumentParser(description="UI-1 keskin ikon ve krem zemin uretici")
    parser.add_argument("--icons-only", action="store_true")
    parser.add_argument("--pills-only", action="store_true")
    parser.add_argument("--check", action="store_true", help="Yazmadan raporla")
    args = parser.parse_args()

    if not GENERATED.exists():
        print(f"HATA: klasor yok: {GENERATED}", file=sys.stderr)
        return 1

    missing = [n for n in list(ICON_DISPLAY_PX) + list(CREAM_SURFACES)
               if not (GENERATED / f"{n}.png").exists()]
    if missing:
        print("HATA: PNG bulunamadi: " + ", ".join(missing), file=sys.stderr)
        return 1

    if not args.pills_only:
        print("== Ikonlar ==")
        for name in sorted(ICON_DISPLAY_PX):
            current = GENERATED / f"{name}.png"
            backup = backup_once(current, ICON_BACKUP_DIR)
            sw, sh, tw, th = process_icon(name, backup, args.check)
            meta_changed = update_icon_meta(name, args.check)
            print(f"{name:36s} {sw:3d}x{sh:<3d} -> {tw:3d}x{th:<3d}"
                  f"  goruntulenme={ICON_DISPLAY_PX[name]}px"
                  f"{'  meta-guncellendi' if meta_changed else ''}")

    if not args.icons_only:
        print("== Krem zeminler ==")
        for name in CREAM_SURFACES:
            current = GENERATED / f"{name}.png"
            backup = backup_once(current, UI_BACKUP_DIR)
            w, h = process_cream_surface(name, backup, args.check)
            print(f"{name:36s} {w}x{h} yeniden uretildi (duz krem + 2 px kontur + 3 px golge)")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
