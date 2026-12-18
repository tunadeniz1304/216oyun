#!/usr/bin/env python3
"""QA ekran görüntüsü hijyen/kalite lint aracı (House Edge, TOOL-1).

Her QA turunda `qaN/screens/*.png` (1920x1080) karelerini otomatik denetler:
zorunlu kare eksik/boyut hatası, byte-özdeş veya neredeyse aynı (duplicate)
kareler, siyah/düz/boş kare, opak #E6E6E6 placeholder bölgeler, kayıp doku
beyaz kareleri, tek-renk baskın ekranlar ve aşırı pozlama.

Bagimliliklar: yalnizca stdlib + Pillow + numpy (Python 3.11).
`python -I tools/qa/screenshot_lint.py <screens_dir> [--out report.md] [--profile qa]`

Çıkış kodu: en az bir ERROR bulgu varsa 1, yoksa 0.
"""
from __future__ import annotations

import argparse
import re
import hashlib
import json
import sys
from dataclasses import dataclass, field
from pathlib import Path

import numpy as np
from PIL import Image

# qa8 turunun zorunlu kare listesi (kısık ad yerine tam gövde adları).
QA8_REQUIRED = [
    "01_mainmenu",
    "02_character",
    "02b_character_randomize",
    "02c_character_attributes",
    "03_tutorial",
    "04_street_scene",
    "05_street_minitable_hilo",
    "05b_cheat_bar",
    "05c_craps",
    "05d_shell",
    "06_street_report",
    "06_venue_night",
    "07_hud_goal",
    "08_citymap",
    "08b_citymap_relocate",
    "08c_minigame_slot",
    "08c_minigame_slot_win",
    "08_minigame",
    "09_continue",
    "09_venue_plan",
    "10_venue_night_crowd",
    "12_report",
    "13_minigame_roulette",
    "14_minigame_blackjack",
    "15_placement_ghost",
    "16_wardrobe",
    "17_staff_panel",
    "18_ranking",
    "19_decision_card",
    "20_newspaper",
    "21_phone",
    "22_cutscene",
    "23_save_slots",
    "24_relocate_confirm_t2",
    "25_tier2_night",
    "26_tier3_night",
    "27_settings",
    # r10/r11/r12/r13/r14/r15/r16 ek zorunlu kareler (qa profili guncel)
    "06b_instant_event",
    "13b_roulette_multi",
    "14b_blackjack_ten",
    "16b_wardrobe_scrolled",
    "25b_tier2_plan",
    "26b_tier3_plan",
    "10b_night_decision_queue",
    "12b_report_loss",
    "12c_after_decision",
    "14c_blackjack_faces",
    "17b_staff_scrolled",
    "26c_tier3_decor_selected",
    "18b_ranking_after_week",
    "06c_event_pin_clicked",
    "12d_report_wages",
    "01b_mainmenu_hover",
    "02d_character_attributes",
    "09b_toast_rows",
    "23b_save_slots_empty",
    "27b_settings_toggle",
    "16d_wardrobe_row_locked",
    "17c_staff_assignment_card",
    "23c_save_slots_slot1",
    "16c_wardrobe_filter",
    "09c_toast_dedup",
    "16e_wardrobe_buy_1000",
    "12e_report_milestones",
    "27c_settings_reopen",
    "09d_toast_overlap_full",
    "05e_shell_pick",
    "05f_shell_result",
    "05g_hilo_new",
    "05h_craps_new",
    "09e_plan_v3",
    "09f_plan_v3_decor",
    "26d_tier3_plan_v3",
]
QA8_OPTIONAL = ["03_street_hand"]

PROFILES = {
    "qa": QA8_REQUIRED,
}

# QA18 retest4 / R6-03: 06b_instant_event ~ 10_venue_night_crowd sinirda ayni-sahne
# benzerligi verir; oysa iki farkli ekran/state'tir (guncel retest10 durumu):
#  06b = instant event pini ani (Fight Starting pini/olayi, cash $1,200,
#        farkli karakter/konum dizilimi)
# 10  = gece sonu crowd/cozulmus olay durumu (EVENT LOG "Fight Starting ·
#        RESOLVED", cash $1,115, farkli karakterler; olaylar RNG ile secilir)
# Bu dar allowlist yalnizca bu iki kare adi icin, gerekce zorunlu olarak
# ERROR'u WARN'a indirir. Byte-ozdes (md5 ayni) ciftler her zaman ERROR kalir.
DEFAULT_DUPLICATE_ALLOWLIST = [
    {
        "frames": ["06b_instant_event.png", "10_venue_night_crowd.png"],
        "reason": "Ayni Tier 1 gece sahnesi/kamerasi ama iki farkli durum: 06b instant event pini anidir (Fight Starting pini, cash $1,200), 10 gece sonu crowd/cozulmus olay durumudur (EVENT LOG 'Fight Starting · RESOLVED', cash $1,115; olaylar RNG ile secilir).",
    },
]


def _normalize_frame_name(name):
    base = Path(str(name or "")).name
    return base[:-4] if base.lower().endswith(".png") else base


def _duplicate_allowlist_reason(name_a, name_b, allowlist):
    a = _normalize_frame_name(name_a)
    b = _normalize_frame_name(name_b)
    for entry in allowlist or []:
        if not isinstance(entry, dict):
            continue
        reason = str(entry.get("reason", "")).strip()
        frames = [_normalize_frame_name(x) for x in (entry.get("frames") or [])]
        if not reason or len(frames) != 2:
            continue
        if {a, b} == set(frames):
            return reason
    return ""

DEFAULT_CONFIG = {
    "expected_size": [1920, 1080],
    "e6_color": [230, 230, 230],          # #E6E6E6
    "e6_tolerance": 4,
    "e6_min_area": 4000,                  # baglantili bolge piksel esigi
    "white_min_channel": 250,             # >=250,>=250,>=250 saf beyaza yakin
    "white_block_size": 90,               # 100x100+-10 hedefinin alt siniri
    "dominant_warn_ratio": 0.65,          # tek duz renk orani (kuantalanmis)
    "blown_luminance": 238,               # L>238
    "blown_warn_ratio": 0.20,
    "black_mean_luminance": 5.0,
    "min_unique_warn": 256,               # kuantalanmis farkli renk sayisi
    "min_unique_error": 64,
    "min_edge_warn": 0.008,               # kenar yogunlugu
    "min_edge_error": 0.002,
    "duplicate_mad": 2.55,                # 64x36 gri ort. mutlak fark (0-255, %1)
    "duplicate_hamming_ratio": 0.01,      # aHash bit fark orani
    "quantize_shift": 4,                  # 4 bit kaydirma = 16 seviye/kanal
}


@dataclass
class Finding:
    severity: str  # ERROR | WARN
    code: str
    frame: str
    message: str
    location: str = ""


@dataclass
class FrameInfo:
    name: str
    path: Path
    size: tuple[int, int] | None = None
    md5: str = ""
    findings: list[Finding] = field(default_factory=list)
    metrics: dict = field(default_factory=dict)
    thumb: np.ndarray | None = None     # 64x36 gri, duplicate karşılaştırması için
    ahash: np.ndarray | None = None     # 32x32 bool


def _matches_expected(stem: str, expected: str) -> bool:
    """Dosya govdesi beklenen adi ya da '<beklenen>_' on ekiyle eslesir."""
    return stem == expected or stem.startswith(expected + "_")


def _load_expected_file(path: Path):
    text = path.read_text(encoding="utf-8")
    stripped = text.strip()
    if stripped.startswith("[") or stripped.startswith("{"):
        data = json.loads(stripped)
        if isinstance(data, list):
            return [str(x) for x in data], []
        if isinstance(data, dict):
            exp = [str(x) for x in data.get("expected", data.get("required", []))]
            opt = [str(x) for x in data.get("optional", [])]
            return exp, opt
        return [], []
    lines = []
    for line in text.splitlines():
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        lines.append(line[:-4] if line.lower().endswith(".png") else line)
    return lines, []


def _connected_components(mask: np.ndarray):
    """Run-length union-find ile bağlantılı bileşenler.

    Dönüş: [(alan, x0, y0, x1_dahil, y1_dahil), ...] alan büyüklüğüne göre azalan.
    """
    h, w = mask.shape
    parent: list[int] = []

    def find(a: int) -> int:
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    def union(a: int, b: int) -> None:
        ra, rb = find(a), find(b)
        if ra != rb:
            parent[rb] = ra

    stats: dict[int, list[int]] = {}  # kok -> [alan, x0, y0, x1, y1]
    prev_runs: list[tuple[int, int, int]] = []  # (x0, x1_dahil, label)
    for y in range(h):
        row = mask[y]
        runs: list[tuple[int, int, int]] = []
        if row.any():
            padded = np.empty(w + 2, dtype=bool)
            padded[0] = False
            padded[1:-1] = row
            padded[-1] = False
            diff = np.diff(padded.astype(np.int8))
            starts = np.flatnonzero(diff == 1)
            ends = np.flatnonzero(diff == -1) - 1  # dahil
            for x0, x1 in zip(starts.tolist(), ends.tolist()):
                label = len(parent)
                parent.append(label)
                stats[label] = [x1 - x0 + 1, x0, y, x1, y]
                for px0, px1, plabel in prev_runs:
                    if px0 <= x1 and x0 <= px1:
                        union(label, plabel)
                runs.append((x0, x1, label))
        # önceki satıra ait etiketleri kökleri altında birleştir, istatistiği güncelle
        merged: dict[int, list[int]] = {}
        for label, st in stats.items():
            root = find(label)
            if root in merged:
                m = merged[root]
                m[0] += st[0]
                m[1] = min(m[1], st[1])
                m[2] = min(m[2], st[2])
                m[3] = max(m[3], st[3])
                m[4] = max(m[4], st[4])
            else:
                merged[root] = list(st)
        stats = merged
        prev_runs = runs
    result = [(v[0], v[1], v[2], v[3], v[4]) for v in stats.values()]
    result.sort(reverse=True)
    return result


def _find_white_block(mask: np.ndarray, block: int):
    """En az block x block tamamen beyaz (mask True) kare: ilk konum (veya None)."""
    h, w = mask.shape
    if h < block or w < block:
        return None
    integral = np.zeros((h + 1, w + 1), dtype=np.int64)
    integral[1:, 1:] = np.cumsum(np.cumsum(mask.astype(np.int64), axis=0), axis=1)
    sums = (integral[block:, block:] - integral[:-block, block:]
            - integral[block:, :-block] + integral[:-block, :-block])
    hits = np.argwhere(sums == block * block)
    if len(hits) == 0:
        return None
    y, x = int(hits[0][0]), int(hits[0][1])
    return x, y, int(len(hits))


def analyze_array(name: str, arr: np.ndarray, cfg: dict) -> tuple[list[Finding], dict]:
    """RGB uint8 dizi uzerinde kare-içi kontroller. (bulgular, metrikler) döner."""
    findings: list[Finding] = []
    h, w = arr.shape[:2]
    total = h * w
    shift = int(cfg["quantize_shift"])

    # Baskın düz renk (kuantalanmış) + farklı renk sayısı
    q = (arr.astype(np.int32) >> shift)
    packed = (q[:, :, 0] << 12) | (q[:, :, 1] << 6) | q[:, :, 2]
    uniq, counts = np.unique(packed, return_counts=True)
    dom_idx = int(np.argmax(counts))
    dom_count = int(counts[dom_idx])
    dom_ratio = dom_count / total
    dom_val = int(uniq[dom_idx])
    dom_rgb = ((dom_val >> 12 & 63) << shift, (dom_val >> 6 & 63) << shift, (dom_val & 63) << shift)
    unique_colors = int(len(uniq))

    # Parlaklık + kenar yoğunluğu
    lum = (0.299 * arr[:, :, 0].astype(np.float64)
           + 0.587 * arr[:, :, 1].astype(np.float64)
           + 0.114 * arr[:, :, 2].astype(np.float64))
    mean_lum = float(lum.mean()) if total else 0.0
    blown_ratio = float((lum > cfg["blown_luminance"]).mean()) if total else 0.0
    gray = arr.astype(np.int16)
    edge_h = (np.abs(gray[:, 1:] - gray[:, :-1]).max(axis=2) > 18) if w > 1 else np.zeros((h, 0), bool)
    edge_v = (np.abs(gray[1:] - gray[:-1]).max(axis=2) > 18) if h > 1 else np.zeros((0, w), bool)
    n_edge = int(edge_h.sum() + edge_v.sum())
    n_pairs = int(edge_h.size + edge_v.size)
    edge_density = n_edge / n_pairs if n_pairs else 0.0

    metrics = {
        "unique_colors": unique_colors,
        "dominant_ratio": round(dom_ratio, 4),
        "dominant_rgb": "#%02X%02X%02X" % dom_rgb,
        "mean_luminance": round(mean_lum, 2),
        "blown_ratio": round(blown_ratio, 4),
        "edge_density": round(edge_density, 5),
    }

    if unique_colors < cfg["min_unique_error"] or edge_density < cfg["min_edge_error"]:
        findings.append(Finding(
            "ERROR", "flat-frame", name,
            f"düz/boş kare: {unique_colors} kuantalanmış renk, kenar yoğunluğu {edge_density:.4f}",
        ))
    elif unique_colors < cfg["min_unique_warn"] or edge_density < cfg["min_edge_warn"]:
        findings.append(Finding(
            "WARN", "low-detail", name,
            f"düşük detay: {unique_colors} renk, kenar yoğunluğu {edge_density:.4f}",
        ))

    if mean_lum < cfg["black_mean_luminance"]:
        findings.append(Finding(
            "ERROR", "black-frame", name,
            f"neredeyse siyah/boş kare: ort. parlaklık {mean_lum:.2f}",
        ))

    if dom_ratio > cfg["dominant_warn_ratio"]:
        sev = "ERROR" if unique_colors < cfg["min_unique_error"] else "WARN"
        findings.append(Finding(
            sev, "dominant-color", name,
            f"tek düz renk baskın: {metrics['dominant_rgb']} oranı %{dom_ratio * 100:.1f} "
            f"(eşik %{cfg['dominant_warn_ratio'] * 100:.0f})",
        ))

    if blown_ratio > cfg["blown_warn_ratio"]:
        findings.append(Finding(
            "WARN", "overexposed", name,
            f"aşırı pozlama: L>{cfg['blown_luminance']} piksel oranı %{blown_ratio * 100:.1f} "
            f"(eşik %{cfg['blown_warn_ratio'] * 100:.0f})",
        ))

    # Opak #E6E6E6 placeholder bölgeler (bağlantılı bileşen)
    e6 = np.array(cfg["e6_color"], dtype=np.int16)
    tol = int(cfg["e6_tolerance"])
    diff = np.abs(arr.astype(np.int16) - e6).max(axis=2)
    e6_mask = diff <= tol
    e6_big = []
    if e6_mask.any():
        for area, x0, y0, x1, y1 in _connected_components(e6_mask):
            if area > cfg["e6_min_area"]:
                e6_big.append((area, x0, y0, x1, y1))
    metrics["e6_components"] = len(e6_big)
    metrics["e6_largest_area"] = e6_big[0][0] if e6_big else 0
    for area, x0, y0, x1, y1 in e6_big:
        findings.append(Finding(
            "ERROR", "placeholder-e6", name,
            f"opak #E6E6E6 placeholder bölge {area} px > {cfg['e6_min_area']} px eşiği (yerleştirilmemiş kart/plaka riski)",
            location=f"x{x0}-{x1}, y{y0}-{y1}",
        ))

    # Saf beyaz kare (kayıp doku)
    block = int(cfg["white_block_size"])
    white_mask = (arr[:, :, 0] >= cfg["white_min_channel"]) & \
                 (arr[:, :, 1] >= cfg["white_min_channel"]) & \
                 (arr[:, :, 2] >= cfg["white_min_channel"])
    hit = _find_white_block(white_mask, block) if white_mask.any() else None
    metrics["white_block"] = hit
    if hit is not None:
        x, y, count = hit
        findings.append(Finding(
            "ERROR", "white-block", name,
            f"en az {block}x{block} saf beyaz (>= {cfg['white_min_channel']}) blok: kayıp doku (100x100±10 hedefi)",
            location=f"x{x}-{x + block - 1}, y{y}-{y + block - 1} ({count} konum)",
        ))

    return findings, metrics


def _thumb_and_hash(arr: np.ndarray):
    img = Image.fromarray(arr)
    small = img.resize((64, 36), Image.BILINEAR).convert("L")
    thumb = np.asarray(small, dtype=np.float64)
    tiny = np.asarray(img.resize((32, 32), Image.BILINEAR).convert("L"), dtype=np.float64)
    ahash = tiny > tiny.mean()
    return thumb, ahash


def lint_directory(screens_dir, expected=None, optional=None, cfg=None) -> dict:
    """Klasörü denetle; report dict {frames, duplicates, missing, ...} döner."""
    cfg = {**DEFAULT_CONFIG, **(cfg or {})}
    exp_size = tuple(cfg["expected_size"])
    root = Path(screens_dir)
    files = sorted(root.glob("*.png")) if root.is_dir() else []

    frames: list[FrameInfo] = []
    matched: set[str] = set()
    expected = list(expected or [])
    optional = list(optional or [])
    allowlist = cfg.get("duplicate_allowlist")
    if allowlist is None:
        allowlist = DEFAULT_DUPLICATE_ALLOWLIST

    for path in files:
        stem = path.stem
        info = FrameInfo(name=path.name, path=path)
        is_expected = False
        for exp in expected:
            if _matches_expected(stem, exp):
                matched.add(exp)
                is_expected = True
        for opt in optional:
            if _matches_expected(stem, opt):
                matched.add(opt)
                is_expected = True
        matched.add(stem)

        data = path.read_bytes()
        info.md5 = hashlib.md5(data).hexdigest()
        if len(data) == 0:
            info.findings.append(Finding("ERROR", "empty-file", path.name, "0 bayt boş dosya"))
            frames.append(info)
            continue
        try:
            with Image.open(path) as im:
                im.load()
                info.size = im.size
                arr = np.asarray(im.convert("RGB"))
        except Exception as exc:  # bozuk PNG vb.
            info.findings.append(Finding("ERROR", "unreadable", path.name, f"açılamıyor: {exc}"))
            frames.append(info)
            continue

        if info.size != exp_size:
            info.findings.append(Finding(
                "ERROR", "wrong-size", path.name,
                f"boyut {info.size[0]}x{info.size[1]}, beklenen {exp_size[0]}x{exp_size[1]}",
            ))
        findings, metrics = analyze_array(path.name, arr, cfg)
        info.findings.extend(findings)
        info.metrics = metrics
        info.thumb, info.ahash = _thumb_and_hash(arr)
        frames.append(info)

    missing = [e for e in expected if e not in matched]
    present_stems = {f.path.stem for f in frames}
    # Beklenmeyen (profilde olmayan) kareler: WARN (opsiyoneller hariç)
    known = expected + optional
    unexpected = []
    for f in frames:
        stem = f.path.stem
        if known and not any(_matches_expected(stem, k) for k in known):
            unexpected.append(f.name)
            f.findings.append(Finding(
                "WARN", "unexpected-frame", f.name,
                "profildeki beklenen listede olmayan kare (ek kural gerekiyorsa listeye ekleyin)",
            ))

    # Duplicate: byte-özdeş ve yakın çiftler
    duplicates = []
    allowlisted_duplicates = []
    readable = [f for f in frames if f.thumb is not None]
    for i in range(len(readable)):
        for j in range(i + 1, len(readable)):
            a, b = readable[i], readable[j]
            if a.md5 and a.md5 == b.md5:
                duplicates.append((a.name, b.name, "byte-özdeş (md5 aynı)", 0.0, 0.0))
                continue
            mad = float(np.abs(a.thumb - b.thumb).mean())
            ham = float((a.ahash != b.ahash).mean())
            if mad < cfg["duplicate_mad"] or ham < cfg["duplicate_hamming_ratio"]:
                allow_reason = _duplicate_allowlist_reason(a.name, b.name, allowlist)
                if allow_reason:
                    msg = (f"duplicate-allowlisted: {a.name} ~= {b.name} "
                           f"(MAD={mad:.3f}, aHash fark %{ham * 100:.2f}; {allow_reason})")
                    a.findings.append(Finding("WARN", "duplicate-allowlisted", a.name, msg))
                    b.findings.append(Finding("WARN", "duplicate-allowlisted", b.name, msg))
                    allowlisted_duplicates.append((a.name, b.name, mad, ham, allow_reason))
                    continue
                # r16: aynı sayısal önek ailesindeki durum kareleri (örn. 16/16b/16c/16d,
                # 14/14b/14c) WARN'a düşürülür; gerçek kopyalar (byte-özdeş md5) ve
                # farklı aileler arası yakın çiftler ERROR kalır.
                ma = re.match(r"^(\d+)", a.path.stem)
                mb = re.match(r"^(\d+)", b.path.stem)
                if ma and mb and ma.group(1) == mb.group(1):
                    msg = (f"duplicate-state: {a.name} ~= {b.name} "
                           f"(neredeyse aynı kare, MAD={mad:.3f}, aHash farkı %{ham * 100:.2f}; "
                           f"aynı sahne durum çifti — WARN)")
                    a.findings.append(Finding("WARN", "duplicate-state", a.name, msg))
                    b.findings.append(Finding("WARN", "duplicate-state", b.name, msg))
                else:
                    duplicates.append((a.name, b.name, "neredeyse aynı kare", mad, ham))
    for na, nb, kind, mad, ham in duplicates:
        msg = f"duplicate: {na} ~= {nb} ({kind}, MAD={mad:.3f}, aHash farkı %{ham * 100:.2f})"
        for f in frames:
            if f.name in (na, nb):
                f.findings.append(Finding("ERROR", "duplicate", f.name, msg))

    return {
        "config": cfg,
        "frames": frames,
        "duplicates": duplicates,
        "allowlisted_duplicates": allowlisted_duplicates,
        "missing": missing,
        "unexpected": unexpected,
        "expected": expected,
        "optional": optional,
    }


def render_markdown(result: dict, screens_dir) -> str:
    frames: list[FrameInfo] = result["frames"]
    missing: list[str] = result["missing"]
    duplicates = result["duplicates"]
    cfg = result["config"]

    def count(sev):
        return sum(1 for f in frames for x in f.findings if x.severity == sev) + \
            (len(missing) if sev == "ERROR" else 0)

    n_err, n_warn = count("ERROR"), count("WARN")
    lines = []
    lines.append("# Ekran Görüntüsü Lint Raporu")
    lines.append("")
    lines.append(f"- Klasör: `{screens_dir}`")
    lines.append(f"- Beklenen boyut: {cfg['expected_size'][0]}x{cfg['expected_size'][1]}")
    lines.append(f"- İncelenen kare: {len(frames)} | Zorunlu kare: {len(result['expected'])} | "
                 f"Opsiyonel: {len(result['optional'])}")
    lines.append(f"- **ERROR: {n_err} | WARN: {n_warn}** | Eksik zorunlu kare: {len(missing)} | "
                 f"Duplicate çift: {len(duplicates)}")
    lines.append("")
    lines.append("## Özet")
    lines.append("")
    lines.append("| Kare | Boyut | Renk | Baskın renk % | Ort. parlaklık | Kenar yoğunluğu | "
                 "L>238 % | #E6E6E6 bölge | Bulgular |")
    lines.append("|---|---|---:|---:|---:|---:|---:|---:|---|")
    for f in frames:
        m = f.metrics
        size = f"{f.size[0]}x{f.size[1]}" if f.size else "-"
        if m:
            row = (f"| {f.name} | {size} | {m.get('unique_colors', '-')} | "
                   f"{m.get('dominant_ratio', 0) * 100:.1f} | {m.get('mean_luminance', '-')} | "
                   f"{m.get('edge_density', '-')} | {m.get('blown_ratio', 0) * 100:.1f} | "
                   f"{m.get('e6_components', 0)} büyük (en büyük {m.get('e6_largest_area', 0)} px) | "
                   f"{len(f.findings)} |")
        else:
            row = f"| {f.name} | {size} | - | - | - | - | - | - | {len(f.findings)} |"
        lines.append(row)
    lines.append("")
    lines.append("## Eksik zorunlu kareler")
    lines.append("")
    if missing:
        for name in missing:
            lines.append(f"- ERROR [missing-frame] `{name}`: zorunlu kare eksik")
    else:
        lines.append("- (yok)")
    lines.append("")
    lines.append("## Duplicate çiftler")
    lines.append("")
    if duplicates:
        for na, nb, kind, mad, ham in duplicates:
            lines.append(f"- ERROR [duplicate] `{na}` ~= `{nb}` ({kind}, MAD={mad:.3f}, "
                         f"aHash farkı %{ham * 100:.2f})")
    else:
        lines.append("- (yok)")
    lines.append("")
    lines.append("## Allowlist'li duplicate \u00e7iftler (WARN)")
    lines.append("")
    allowlisted = result.get("allowlisted_duplicates") or []
    if allowlisted:
        for na, nb, mad, ham, reason in allowlisted:
            lines.append(f"- WARN [duplicate-allowlisted] `{na}` ~= `{nb}` (MAD={mad:.3f}, "
                         f"aHash fark %{ham * 100:.2f}): {reason}")
    else:
        lines.append("- (yok)")
    lines.append("")
    lines.append("## Kare başına bulgular")
    lines.append("")
    any_findings = False
    for f in frames:
        if not f.findings:
            continue
        any_findings = True
        lines.append(f"### {f.name}")
        lines.append("")
        for x in f.findings:
            loc = f" [konum: {x.location}]" if x.location else ""
            lines.append(f"- {x.severity} [{x.code}] {x.message}{loc}")
        lines.append("")
    if not any_findings:
        lines.append("- (bulgu yok)")
        lines.append("")
    return "\n".join(lines) + "\n"


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description="QA ekran görüntüsü lint aracı")
    parser.add_argument("screens_dir", help="qaN/screens klasoru")
    parser.add_argument("--out", default=None, help="Markdown rapor yolu (verilmezse yalnız konsol)")
    parser.add_argument("--profile", default="qa", choices=list(PROFILES) + ["none"],
                        help="beklenen kare profili (varsayılan: qa)")
    parser.add_argument("--expected-screens", default=None,
                        help="beklenen kare listesi dosyası (metin satırları ya da JSON)")
    parser.add_argument("--config", default=None, help="eşik ayarları JSON dosyası")
    parser.add_argument("--fail-on-warn", action="store_true", help="WARN varsa da çıkış kodu 1")
    args = parser.parse_args(argv)

    cfg = dict(DEFAULT_CONFIG)
    if args.config:
        cfg.update(json.loads(Path(args.config).read_text(encoding="utf-8")))

    expected, optional = [], []
    if args.profile == "qa":
        expected = list(QA8_REQUIRED)
        optional = list(QA8_OPTIONAL)
    if args.expected_screens:
        expected, optional = _load_expected_file(Path(args.expected_screens))

    screens_dir = Path(args.screens_dir)
    if not screens_dir.is_dir():
        print(f"HATA: klasör bulunamadı: {screens_dir}", file=sys.stderr)
        return 1

    result = lint_directory(screens_dir, expected=expected, optional=optional, cfg=cfg)
    report = render_markdown(result, screens_dir)
    if args.out:
        Path(args.out).parent.mkdir(parents=True, exist_ok=True)
        Path(args.out).write_text(report, encoding="utf-8")

    n_err = sum(1 for f in result["frames"] for x in f.findings if x.severity == "ERROR") + len(result["missing"])
    n_warn = sum(1 for f in result["frames"] for x in f.findings if x.severity == "WARN")
    print(f"lint: {len(result['frames'])} kare | ERROR={n_err} WARN={n_warn} | "
          f"eksik={len(result['missing'])} duplicate={len(result['duplicates'])}")
    for f in result["frames"]:
        for x in f.findings:
            loc = f" [{x.location}]" if x.location else ""
            print(f"  {x.severity} [{x.code}] {f.name}: {x.message}{loc}")
    for name in result["missing"]:
        print(f"  ERROR [missing-frame] {name}: zorunlu kare eksik")
    if args.out:
        print(f"rapor: {args.out}")

    if n_err > 0 or (args.fail_on_warn and n_warn > 0):
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
