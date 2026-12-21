#!/usr/bin/env python3
"""House Edge M13 - izgara tabanli zemin + duvar parca seti (asama 1).

Yalniz standart kutuphane (PNG yazma/okuma dahil): Pillow gerekmez.
Her parca 2:1 dimetrik kutu geometrisinden, piksel merkezi isin testiyle
(tam sayi aritmetigi, yari-acik araliklar) uretilir: antialias yok, ikili alfa,
parcalar arasi bosluk/ust uste binme yok, ayni girdi -> ayni bayt.

Koordinatlar (sahne): T = odanin arka kose noktasi = ekran (0,0), X saga, Y asagi.
Izgara: x ekseni (+x) ekranda (+64,+32) px, y ekseni (+y) (-64,+32) px / hucre.
Arka-sol duvar x=0 duzleminde (y boyunca), arka-sag duvar y=0 duzleminde (x boyunca);
kalinlik odanin DISINA (x<0 / y<0) dogru.

Kullanim: python build_grid_kit.py --out <klasor> [--skin <ad>|all] [--outline] ...
"""
import argparse
import json
import os
import struct
import sys
import zlib
from dataclasses import dataclass, replace
from functools import lru_cache

# ----------------------------------------------------------------------------
# GEOMETRI SABITLERI (tek yer) - skin'den bagimsiz
# ----------------------------------------------------------------------------
PPU = 128
CELL_W_PX = 128          # zemin elmasi genisligi
CELL_H_PX = 64           # zemin elmasi yuksekligi (2:1)
Q = 128                  # 1 hucre = 128 q (yatay yonde 64 px = 128 q / 2)
SEAM_OVERLAP_PX = 2      # duvar segmenti birlesim tasmasi (aciklama: SEAM_NEIGHBOR_DELTA)


@dataclass(frozen=True)
class Config:
    """Duvar olculeri (px). Komut satirindan degistirilebilir."""
    wall_total_height_px: int = 147   # 1,15 wu * 128 (kapak dahil, ekranda tam yukseklik)
    thickness_px: int = 14            # yatay kalinlik (~0,21 hucre = 28 q); kapak bandi de bu kadar
    lambri_share: float = 0.31        # lambri (+rail+supurgelik) payi, toplam yukseklige gore
    skirting_px: int = 7              # lambrinin alt seridi
    rail_px: int = 3                  # lambrinin ust citasi
    door_open_px: int = 118           # kapi acikligi: 0,92 wu * 128 (ustunde lento: yuz + kapak = 29 px ~ 0,23 wu)
    door_jamb_px: int = 8             # acikligin iki yaninda kalan duvar (sove), yatay px; komsu segmentle dikis burada

    def __post_init__(self):
        if self.thickness_px % 2 or self.thickness_px < 2:
            raise ValueError("thickness_px cift ve >= 2 olmali")
        if self.face_z_px <= self.lambri_px + 4:
            raise ValueError("duvar yuksekligi lambri payina gore cok dusuk")
        if self.skirting_px + self.rail_px >= self.lambri_px:
            raise ValueError("supurgelik+rail lambri yuksekligine sigmiyor")
        if not 0 < self.door_open_px < self.face_z_px:
            raise ValueError("kapi acikligi duvar yuzune sigmiyor (lento kalmali)")
        if not SEAM_OVERLAP_PX < self.door_jamb_px < 32:
            raise ValueError("door_jamb_px dikis tasmasindan buyuk, yarim hucreden kucuk olmali")

    @property
    def t_q(self):            # kalinlik (q)
        return 2 * self.thickness_px

    @property
    def face_z_px(self):      # kutunun gercek yuksekligi (kapak bandi haric)
        return self.wall_total_height_px - self.thickness_px

    @property
    def lambri_px(self):
        return int(round(self.lambri_share * self.wall_total_height_px))


DEFAULT_CONFIG = Config()

# ----------------------------------------------------------------------------
# PALET / SKIN (tek yer). Renk guzelligi sonraki asama; simdilik duz yer tutucu.
# Yeni skin eklemek: asagidaki sozluge tek satir (bkz. README).
# ----------------------------------------------------------------------------
SKINS = {
    "warm_wood": dict(floor="#C9A06B", cap="#EADFC8", face="#D8C4A0", lambri="#7B4B2F",
                      rail="#B58558", skirting="#4C2E1D", end="#B9A98B", outline="#29202B"),
    # M13-QA-04: eski palet (zemin L~0,08 / yuz L~0,04-0,05) oyundaki koyu lacivert arka planla (RGB ~28,42,59 .. 55,62,68;
    # L~0,02-0,05) 1,05-1,8:1 kontrasttaydi. Zemin ve yuzler acildi (zemin ~2,6-3,5:1, yuzler ~1,7-2,7:1, kapak 7+:1).
    "dark_slate": dict(floor="#727E8A", cap="#C9D2DE", face="#62718A", lambri="#323C54",
                       rail="#7F8EA8", skirting="#161A26", end="#8A96AA", outline="#29202B"),
    "mint_teal": dict(floor="#CDE9E0", cap="#F4FAF7", face="#86CFC0", lambri="#2F8683",
                      rail="#5FB1AB", skirting="#1E5755", end="#A5D3CB", outline="#29202B"),
}
DEFAULT_SKIN = "warm_wood"
# Yuz golgesi: sol duvar yuzu koyu, sag yuzu aydinlik (D-25: flipX yok, ayri cizim).
SIDE_SHADE = {"l": 0.88, "r": 1.0}


def _hex(c):
    c = c.lstrip("#")
    return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))


class FlatSkin:
    """Duz renkli skin. Arayuz: color(material, side, u, v) -> (r, g, b).

    material: floor | cap | face | rail | lambri | skirting | end
    side: 'l' | 'r' | None (floor, cap -> None)
    u, v: yuzey koordinati (q / px). Duvar yuzlerinde u = hucre icinde duvar
    boyunca 0..128, v = zeminden yukseklik (px). Zeminde u,v = hucre ici x,y (0..128 q).
    Doku skin'i ayni imzayla (u,v ile ornekleme) takilir.
    """

    def __init__(self, name, palette):
        self.name = name
        self.palette = {k: _hex(v) for k, v in palette.items()}

    def outline_color(self):
        return self.palette["outline"]

    def color(self, material, side, u, v):
        r, g, b = self.palette[material]
        if side is not None:
            k = SIDE_SHADE[side]
            r, g, b = int(round(r * k)), int(round(g * k)), int(round(b * k))
        return (r, g, b)


def get_skin(name):
    if name not in SKINS:
        raise KeyError("bilinmeyen skin: %s (var: %s)" % (name, ", ".join(sorted(SKINS))))
    return FlatSkin(name, SKINS[name])


# ----------------------------------------------------------------------------
# Sahne: kutu geometrisi + piksel merkezi isin testi (tam sayi)
# ----------------------------------------------------------------------------
class RoomScene:
    """nx*ny hucrelik zemin, arka-sol (y boyunca) ve arka-sag (x boyunca) duvar,
    kare kose kutusu. Etiket: (yuzey, sahip, u, v)."""

    def __init__(self, cfg, nx, ny):
        self.cfg, self.nx, self.ny = cfg, nx, ny
        self._labels = None

    def hit(self, gx, gy):
        cfg, nx, ny = self.cfg, self.nx, self.ny
        hz = cfg.face_z_px
        t2 = 2 * cfg.t_q
        X2, Y2 = 2 * gx + 1, 2 * gy + 1
        best, best_s = None, None

        def take(s2, lab):
            nonlocal best, best_s
            if best_s is None or s2 > best_s:
                best, best_s = lab, s2

        # ust duzlem z = hz
        xt = X2 + 2 * Y2 + 4 * hz
        yt = 2 * Y2 + 4 * hz - X2
        if -t2 <= xt < 0 and 0 <= yt < 256 * ny:
            take(xt + yt, ("cap", ("left_seg", yt // 256), (yt % 256) / 2.0, (xt + t2) / 2.0))
        elif -t2 <= yt < 0 and 0 <= xt < 256 * nx:
            take(xt + yt, ("cap", ("right_seg", xt // 256), (xt % 256) / 2.0, (yt + t2) / 2.0))
        elif -t2 <= xt < 0 and -t2 <= yt < 0:
            take(xt + yt, ("cap", ("corner", 0), (xt + t2) / 2.0, (yt + t2) / 2.0))
        # sol duvar yuzu (x = 0)
        yl = -2 * X2
        if 0 <= yl < 256 * ny:
            z8 = yl - 4 * Y2
            if 0 < z8 < 8 * hz:
                take(yl, ("face_l", ("left_seg", yl // 256), (yl % 256) / 2.0, z8 / 8.0))
        # sag duvar yuzu (y = 0)
        xr = 2 * X2
        if 0 <= xr < 256 * nx:
            z8 = xr - 4 * Y2
            if 0 < z8 < 8 * hz:
                take(xr, ("face_r", ("right_seg", xr // 256), (xr % 256) / 2.0, z8 / 8.0))
        # sol serbest uc (y = 128*ny, +y yuzu)
        xe = 256 * ny + 2 * X2
        if -t2 <= xe < 0:
            z8 = xe + 256 * ny - 4 * Y2
            if 0 < z8 < 8 * hz:
                take(xe + 256 * ny, ("end_l", ("left_end", ny - 1), (xe + t2) / 2.0, z8 / 8.0))
        # sag serbest uc (x = 128*nx, +x yuzu)
        ye = 256 * nx - 2 * X2
        if -t2 <= ye < 0:
            z8 = 256 * nx + ye - 4 * Y2
            if 0 < z8 < 8 * hz:
                take(256 * nx + ye, ("end_r", ("right_end", nx - 1), (ye + t2) / 2.0, z8 / 8.0))
        # zemin z = 0
        xf = X2 + 2 * Y2
        yf = 2 * Y2 - X2
        if 0 <= xf < 256 * nx and 0 <= yf < 256 * ny:
            take(xf + yf, ("floor", ("floor", (xf // 256, yf // 256)), (xf % 256) / 2.0, (yf % 256) / 2.0))
        return best

    def bbox(self):
        cfg = self.cfg
        x0 = -64 * self.ny - cfg.thickness_px - 2
        x1 = 64 * self.nx + cfg.thickness_px + 2
        y0 = -cfg.wall_total_height_px - 2
        y1 = 32 * (self.nx + self.ny) + 2
        return x0, y0, x1, y1

    def labels(self):
        if self._labels is None:
            x0, y0, x1, y1 = self.bbox()
            out = {}
            for gy in range(y0, y1):
                for gx in range(x0, x1):
                    lab = self.hit(gx, gy)
                    if lab is not None:
                        out[(gx, gy)] = lab
            self._labels = out
        return self._labels


@lru_cache(maxsize=16)
def get_scene(cfg, nx, ny):
    return RoomScene(cfg, nx, ny)


WALL_RANK = {"end_l": 1, "end_r": 1, "face_l": 2, "face_r": 2, "cap": 4}


def door_label(cfg, lab):
    """Duz duvar yuzu etiketini kapi boslugu etiketine cevirir; aciklikta duvarin arkasi gorunuyorsa None (saydam).

    Bakis isini yuzden (u, v) girip kalinlik boyunca geriye gider: derinlik s (q) -> u - s, v - s/2. Once ne gelirse:
    sove ic yuzu (u = sove siniri; serbest ucla ayni yon ve malzeme), esik (z = 0, zemin rengi) ya da arka yuzden cikis."""
    surface, owner, u, v = lab
    jamb = 2 * cfg.door_jamb_px
    if surface not in ("face_l", "face_r") or v >= cfg.door_open_px or not jamb <= u < Q - jamb:
        return lab
    s_jamb, s_floor = u - jamb, 2 * v
    if min(s_jamb, s_floor) >= cfg.t_q:
        return None
    if s_jamb <= s_floor:
        return ("end" + surface[-2:], owner, cfg.t_q - s_jamb, v - s_jamb / 2.0)
    return ("floor", owner, u - s_floor, cfg.t_q - s_floor)


def with_doors(cfg, labels, door_owners):
    """Etiket haritasinin kopyasi; door_owners'taki duvar hucrelerinde kapi boslugu acilir."""
    out = {}
    for p, lab in labels.items():
        if lab[1] in door_owners:
            lab = door_label(cfg, lab)
        if lab is not None:
            out[p] = lab
    return out


def outline_pixels(labels):
    """Duvar yuzlerinde 1 px kontur: arka plana / zemine / daha ust siradaki yuze komsu piksel.
    Zemin parcasi konturlanmaz (dikis cizgisi olur)."""
    out = set()
    for (gx, gy), lab in labels.items():
        s = lab[0]
        rank = WALL_RANK.get(s)
        if rank is None:
            continue
        for n in ((gx + 1, gy), (gx - 1, gy), (gx, gy + 1), (gx, gy - 1)):
            m = labels.get(n)
            ms = m[0] if m else None
            if ms is None or ms == "floor" or (ms != s and WALL_RANK.get(ms, 0) > rank):
                out.add((gx, gy))
                break
    return out


def material_of(cfg, surface, v):
    """(material, side) - duvar yuzunde katmani v (zeminden px) belirler."""
    if surface == "floor":
        return "floor", None
    if surface == "cap":
        return "cap", None
    side = "l" if surface.endswith("_l") else "r"
    if surface.startswith("end"):
        return "end", side
    lam = cfg.lambri_px
    if v < cfg.skirting_px:
        return "skirting", side
    if v < lam - cfg.rail_px:
        return "lambri", side
    if v < lam:
        return "rail", side
    return "face", side


def pixel_rgba(cfg, skin, lab, outlined):
    surface, _owner, u, v = lab
    if outlined:
        r, g, b = skin.outline_color()
    else:
        mat, side = material_of(cfg, surface, v)
        r, g, b = skin.color(mat, side, u, v)
    return (r, g, b, 255)


# ----------------------------------------------------------------------------
# Goruntu + PNG (stdlib)
# ----------------------------------------------------------------------------
class Image:
    def __init__(self, w, h, data=None):
        self.w, self.h = w, h
        self.data = data if data is not None else bytearray(w * h * 4)

    def set(self, x, y, rgba):
        i = (y * self.w + x) * 4
        self.data[i:i + 4] = bytes(rgba)

    def get(self, x, y):
        i = (y * self.w + x) * 4
        return tuple(self.data[i:i + 4])

    def alpha(self, x, y):
        return self.data[(y * self.w + x) * 4 + 3]


def _chunk(tag, payload):
    body = tag + payload
    return struct.pack(">I", len(payload)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)


def png_bytes(img):
    raw = bytearray()
    stride = img.w * 4
    for y in range(img.h):
        raw.append(0)
        raw += img.data[y * stride:(y + 1) * stride]
    return (b"\x89PNG\r\n\x1a\n"
            + _chunk(b"IHDR", struct.pack(">IIBBBBB", img.w, img.h, 8, 6, 0, 0, 0))
            + _chunk(b"IDAT", zlib.compress(bytes(raw), 9))
            + _chunk(b"IEND", b""))


def write_png(path, img):
    d = os.path.dirname(path)
    if d:
        os.makedirs(d, exist_ok=True)
    with open(path, "wb") as f:
        f.write(png_bytes(img))


def read_png(path):
    with open(path, "rb") as f:
        blob = f.read()
    if blob[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("PNG degil")
    pos, idat, w, h = 8, b"", 0, 0
    while pos < len(blob):
        ln = struct.unpack(">I", blob[pos:pos + 4])[0]
        tag = blob[pos + 4:pos + 8]
        payload = blob[pos + 8:pos + 8 + ln]
        pos += 12 + ln
        if tag == b"IHDR":
            w, h, depth, ctype, _c, _f, il = struct.unpack(">IIBBBBB", payload)
            if (depth, ctype, il) != (8, 6, 0):
                raise ValueError("yalniz 8 bit RGBA, interlace yok desteklenir")
        elif tag == b"IDAT":
            idat += payload
    raw = zlib.decompress(idat)
    stride = w * 4
    out = bytearray()
    prev = bytearray(stride)
    for y in range(h):
        ft = raw[y * (stride + 1)]
        line = bytearray(raw[y * (stride + 1) + 1:(y + 1) * (stride + 1)])
        if ft == 1:
            for i in range(4, stride):
                line[i] = (line[i] + line[i - 4]) & 255
        elif ft == 2:
            for i in range(stride):
                line[i] = (line[i] + prev[i]) & 255
        elif ft == 3:
            for i in range(stride):
                a = line[i - 4] if i >= 4 else 0
                line[i] = (line[i] + ((a + prev[i]) >> 1)) & 255
        elif ft == 4:
            for i in range(stride):
                a = line[i - 4] if i >= 4 else 0
                c = prev[i - 4] if i >= 4 else 0
                p = a + prev[i] - c
                pa, pb, pc = abs(p - a), abs(p - prev[i]), abs(p - c)
                pr = a if (pa <= pb and pa <= pc) else (prev[i] if pb <= pc else c)
                line[i] = (line[i] + pr) & 255
        elif ft != 0:
            raise ValueError("bilinmeyen PNG filtresi")
        out += line
        prev = line
    return Image(w, h, out)


# ----------------------------------------------------------------------------
# Parca tanimlari (tuval + pivot), pivots.json
# ----------------------------------------------------------------------------
PIECE_NAMES = ["floor_tile", "wall_left_seg", "wall_right_seg",
               "wall_left_end", "wall_right_end", "corner_inner",
               "wall_left_door", "wall_right_door"]
DOOR_PIECES = ("wall_left_door", "wall_right_door")
REF_N = 4     # parcalarin cikarildigi referans oda (4x4), ornek: 1. hucre = ortadaki segment
REF_K = 1


@dataclass(frozen=True)
class PieceSpec:
    name: str
    owner: tuple          # etiket sahibi (ad, indeks)
    rect: tuple           # sahne koordinatinda (x0, y0, w, h)
    pivot_scene: tuple    # pivotun sahne koordinati (zemine temas noktasi)
    ref_cell_center: tuple  # pivot ofseti icin referans hucre merkezi (sahne px)
    anchor_doc: str
    ref_cell_doc: str

    @property
    def pivot_px(self):
        return (self.pivot_scene[0] - self.rect[0], self.pivot_scene[1] - self.rect[1])


def piece_specs(cfg, n=REF_N, k=REF_K):
    tp = cfg.thickness_px
    hz = cfg.face_z_px
    half = 32 + tp
    top_k = 32 * k - tp // 2 - hz
    seg_h = hz + tp // 2 + 32
    specs = {}
    specs["floor_tile"] = PieceSpec(
        "floor_tile", ("floor", (k, k)), (-64, 32 * 2 * k, CELL_W_PX, CELL_H_PX),
        (0, 32 * 2 * k + 32), (0, 32 * 2 * k + 32), "hucre merkezi", "ayni hucre")
    xc = -64 * k - 32
    specs["wall_left_seg"] = PieceSpec(
        "wall_left_seg", ("left_seg", k), (xc - half, top_k, 2 * half, seg_h),
        (xc, 32 * k + 16), (-64 * k, 32 * k + 32),
        "taban cizgisi (zemin kenari) orta noktasi", "hucre (0,k)")
    xc = 64 * k + 32
    specs["wall_right_seg"] = PieceSpec(
        "wall_right_seg", ("right_seg", k), (xc - half, top_k, 2 * half, seg_h),
        (xc, 32 * k + 16), (64 * k, 32 * k + 32),
        "taban cizgisi (zemin kenari) orta noktasi", "hucre (k,0)")
    ytop_end = 32 * n - tp // 2 - hz
    specs["wall_left_end"] = PieceSpec(
        "wall_left_end", ("left_end", n - 1), (-64 * n - tp, ytop_end, tp, hz + tp // 2),
        (-64 * n, 32 * n), (-64 * (n - 1), 32 * n),
        "serbest ucun zemin kose noktasi (kalinlik yuzunun sag-alt kosesi)", "duvarin son hucresi (0,N-1)")
    specs["wall_right_end"] = PieceSpec(
        "wall_right_end", ("right_end", n - 1), (64 * n, ytop_end, tp, hz + tp // 2),
        (64 * n, 32 * n), (64 * (n - 1), 32 * n),
        "serbest ucun zemin kose noktasi (kalinlik yuzunun sol-alt kosesi)", "duvarin son hucresi (N-1,0)")
    specs["corner_inner"] = PieceSpec(
        "corner_inner", ("corner", 0), (-tp, -tp - hz, 2 * tp, tp + hz),
        (0, 0), (0, 32), "ic kose noktasi (iki duvar yuzunun zemindeki kesisimi)", "hucre (0,0)")
    # Kapi boslugu: duz segmentle ayni tuval, pivot ve sahip hucre (yerine birebir gecer).
    for name in DOOR_PIECES:
        specs[name] = replace(specs[name.replace("_door", "_seg")], name=name)
    return specs


# M13-E (M13-QA-03): oyunda (Bilinear, tam sayi olmayan olcek) duvar segmentlerinin dikey birlesim kenarinda
# yari saydam + siyaha karisan kenar texeli ince koyu "dikis" cizgisi uretiyordu. Cozum iki parca:
#  1) SEAM_OVERLAP_PX: segment, komsu segmentin birlesim tarafindaki ilk px sutununu AYNI RENKLE (duvar yuzu hucre
#     boyunca duz/periyodik) tekrar icerir -> kenar texeli altinda hep opak ayni renk vardir (kutu boyutu/pivot ayni).
#  2) bleed_transparent_rgb: alfa=0 piksellerin RGB'si en yakin opak piksel rengine kopyalanir (alfa 0 kalir);
#     bilinear ornekleme siyahla karismaz. Zemin parcasi DOKUNULMAZ (zemin hucre cizgileri istenen izgara).
SEAM_NEIGHBOR_DELTA = {"wall_left_seg": -1, "wall_right_seg": 1, "wall_left_door": -1, "wall_right_door": 1}
BLEED_PIECES = ("wall_left_seg", "wall_right_seg", "wall_left_end", "wall_right_end", "corner_inner",
                "wall_left_door", "wall_right_door")
BLEED_PASSES = 2


def bleed_transparent_rgb(img, passes=BLEED_PASSES):
    """Alfa 0 piksellerin RGB'sini komsu opak renklerle doldurur (alfa degismez). Deterministik: sol, sag, ust, alt."""
    for _ in range(passes):
        fills = []
        for y in range(img.h):
            for x in range(img.w):
                if img.alpha(x, y) != 0 or img.get(x, y)[:3] != (0, 0, 0):
                    continue
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    nx_, ny_ = x + dx, y + dy
                    if 0 <= nx_ < img.w and 0 <= ny_ < img.h:
                        c = img.get(nx_, ny_)
                        if c[3] != 0 or c[:3] != (0, 0, 0):
                            fills.append((x, y, c[:3]))
                            break
        for x, y, rgb in fills:
            img.set(x, y, rgb + (0,))
    return img


def _seam_neighbor_owner(spec):
    """(komsu sahip, u araligi testi) - yalniz duvar segmentleri icin; yoksa None."""
    d = SEAM_NEIGHBOR_DELTA.get(spec.name)
    if d is None or SEAM_OVERLAP_PX <= 0:
        return None
    base, k = spec.owner
    uspan = 2 * SEAM_OVERLAP_PX        # u: hucre boyunca 0..128 q; 1 px = 2 q
    if d < 0:
        return (base, k - 1), (lambda u: u >= 128 - uspan)
    return (base, k + 1), (lambda u: u < uspan)


def extract_piece(cfg, skin, spec, outline=False, n=REF_N, seam_overlap=True, bleed=True):
    scene = get_scene(cfg, n, n)
    labels = scene.labels()
    if spec.name in DOOR_PIECES:
        labels = with_doors(cfg, labels, {spec.owner})
    ol = outline_pixels(labels) if outline else set()
    x0, y0, w, h = spec.rect
    nb = _seam_neighbor_owner(spec) if seam_overlap else None
    img = Image(w, h)
    for yy in range(h):
        for xx in range(w):
            p = (x0 + xx, y0 + yy)
            lab = labels.get(p)
            if lab is None:
                continue
            if lab[1] == spec.owner or (nb is not None and lab[1] == nb[0] and nb[1](lab[2])):
                img.set(xx, yy, pixel_rgba(cfg, skin, lab, p in ol))
    if bleed and spec.name in BLEED_PIECES:
        bleed_transparent_rgb(img)
    return img


def build_pieces(cfg, skin, outline=False):
    specs = piece_specs(cfg)
    return {name: extract_piece(cfg, skin, specs[name], outline) for name in PIECE_NAMES}


def pivots_dict(cfg):
    specs = piece_specs(cfg)
    pieces = {}
    for name in PIECE_NAMES:
        s = specs[name]
        w, h = s.rect[2], s.rect[3]
        px, py = s.pivot_px
        dx = s.pivot_scene[0] - s.ref_cell_center[0]
        dy = s.pivot_scene[1] - s.ref_cell_center[1]
        pieces[name] = {
            "file": name + ".png",
            "size_px": [w, h],
            "pivot_px_from_top_left": [px, py],
            "pivot_normalized_unity": [round(px / w, 6), round(1.0 - py / h, 6)],
            "pivot_meaning": s.anchor_doc,
            "reference_cell": s.ref_cell_doc,
            "pivot_offset_from_reference_cell_center_wu": [dx / PPU, -dy / PPU],
        }
    return {
        "ppu": PPU,
        "cell_size_wu": [1.0, 0.5],
        "floor_tile_px": [CELL_W_PX, CELL_H_PX],
        "wall": {
            "total_height_px": cfg.wall_total_height_px,
            "total_height_wu": round(cfg.wall_total_height_px / PPU, 6),
            "thickness_px_horizontal": cfg.thickness_px,
            "thickness_cells": round(cfg.t_q / Q, 6),
            "cap_band_px": cfg.thickness_px,
            "box_height_px": cfg.face_z_px,
            "lambri_px": cfg.lambri_px,
            "rail_px": cfg.rail_px,
            "skirting_px": cfg.skirting_px,
            "door_open_px": cfg.door_open_px,
            "door_jamb_px": cfg.door_jamb_px,
        },
        "pieces": pieces,
    }


# ----------------------------------------------------------------------------
# Kompozit (poc_room)
# ----------------------------------------------------------------------------
def anchors(name, nx, ny, cfg, i=0, j=0):
    """Parcanin pivotunun sahnedeki yeri (zemine temas noktasi)."""
    if name == "floor_tile":
        return (64 * (i - j), 32 * (i + j) + 32)
    if name in ("wall_left_seg", "wall_left_door"):
        return (-64 * i - 32, 32 * i + 16)
    if name in ("wall_right_seg", "wall_right_door"):
        return (64 * i + 32, 32 * i + 16)
    if name == "wall_left_end":
        return (-64 * ny, 32 * ny)
    if name == "wall_right_end":
        return (64 * nx, 32 * nx)
    if name == "corner_inner":
        return (0, 0)
    raise KeyError(name)


def draw_sequence(nx, ny, floor=True, walls=True, end_first=False, doors=()):
    """Unity cizim sirasi (VenueGridKitSorting): once zemin; duvarda kose tarafindan uca dogru k artar, ayni k'da
    sol < sag, kose (0,0) sag'dan sonra. Serbest uc parcasi son segmentle AYNI sirada (esitlik): `end_first`
    iki olasi sirayi da dener. `doors`: kapi boslugu olan duvar hucreleri, or. {("left_seg", 2)}. [(parca, i, j), ...]"""
    seq = []
    if floor:
        seq += [("floor_tile", i, j) for j in range(ny) for i in range(nx)]
    if walls:
        for k in range(max(nx, ny)):
            if k < ny:
                if end_first and k == ny - 1:
                    seq.append(("wall_left_end", 0, 0))
                seq.append(("wall_left_door" if ("left_seg", k) in doors else "wall_left_seg", k, 0))
                if not end_first and k == ny - 1:
                    seq.append(("wall_left_end", 0, 0))
            if k < nx:
                if end_first and k == nx - 1:
                    seq.append(("wall_right_end", 0, 0))
                seq.append(("wall_right_door" if ("right_seg", k) in doors else "wall_right_seg", k, 0))
                if not end_first and k == nx - 1:
                    seq.append(("wall_right_end", 0, 0))
            if k == 0:
                seq.append(("corner_inner", 0, 0))
    return seq


def piece_origin(name, nx, ny, cfg, i, j):
    """Parca goruntusunun sol-ust kosesinin sahne koordinati."""
    ax, ay = anchors(name, nx, ny, cfg, i, j)
    px, py = piece_specs(cfg)[name].pivot_px
    return ax - px, ay - py


def compose_room(pieces, nx, ny, cfg=DEFAULT_CONFIG, floor=True, walls=True, debug_grid=False, end_first=False,
                 doors=()):
    """Parca goruntulerini pivotlarindan Unity cizim sirasiyla (bkz. draw_sequence) yerlestirir.

    Donus: (pikseller, ust-uste-binme sayisi, renk cakismasi sayisi). Ust uste binme yalniz duvar segmentlerinin
    birlesim kenarindaki SEAM_OVERLAP_PX sutununda beklenir; cakisma (farkli renk) olmamali."""
    pix = {}
    overlaps = conflicts = 0
    for name, i, j in draw_sequence(nx, ny, floor, walls, end_first, doors):
        img = pieces[name]
        ox, oy = piece_origin(name, nx, ny, cfg, i, j)
        mask = {(xx, yy) for yy in range(img.h) for xx in range(img.w) if img.alpha(xx, yy)}
        for (xx, yy) in mask:
            p = (ox + xx, oy + yy)
            rgba = img.get(xx, yy)
            if debug_grid and name == "floor_tile":
                edge = any((xx + dx, yy + dy) not in mask for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if edge:
                    rgba = (rgba[0] * 3 // 5, rgba[1] * 3 // 5, rgba[2] * 3 // 5, 255)
            if p in pix:
                overlaps += 1
                if pix[p] != rgba:
                    conflicts += 1
            pix[p] = rgba
    return pix, overlaps, conflicts


def render_direct(cfg, skin, nx, ny, outline=False, doors=()):
    """Sahneyi dogrudan boyar (parcalardan bagimsiz referans)."""
    scene = get_scene(cfg, nx, ny)
    labels = with_doors(cfg, scene.labels(), doors) if doors else scene.labels()
    ol = outline_pixels(labels) if outline else set()
    return {p: pixel_rgba(cfg, skin, lab, p in ol) for p, lab in labels.items()}


def pixels_to_image(pix, pad=4, bg=(42, 62, 78, 255)):
    xs = [p[0] for p in pix]
    ys = [p[1] for p in pix]
    x0, y0 = min(xs) - pad, min(ys) - pad
    w, h = max(xs) - x0 + 1 + pad, max(ys) - y0 + 1 + pad
    img = Image(w, h)
    for yy in range(h):
        for xx in range(w):
            img.set(xx, yy, bg)
    for (x, y), c in pix.items():
        img.set(x - x0, y - y0, c)
    return img


# ----------------------------------------------------------------------------
# Uretim
# ----------------------------------------------------------------------------
def build_skin(cfg, skin_name, out_root, outline=False):
    skin = get_skin(skin_name)
    pieces = build_pieces(cfg, skin, outline)
    d = os.path.join(out_root, skin_name)
    for name, img in pieces.items():
        write_png(os.path.join(d, name + ".png"), img)
    pix = compose_room(pieces, 4, 4, cfg)[0]
    write_png(os.path.join(d, "poc_room.png"), pixels_to_image(pix))
    pix = compose_room(pieces, 4, 4, cfg, debug_grid=True)[0]
    write_png(os.path.join(d, "poc_room_grid.png"), pixels_to_image(pix))
    return d


def build_all(cfg, skin_names, out_root, outline=False):
    os.makedirs(out_root, exist_ok=True)
    for name in skin_names:
        build_skin(cfg, name, out_root, outline)
    with open(os.path.join(out_root, "pivots.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(pivots_dict(cfg), f, indent=2, sort_keys=True)
        f.write("\n")
    default = DEFAULT_SKIN if DEFAULT_SKIN in skin_names else skin_names[0]
    with open(os.path.join(out_root, default, "poc_room.png"), "rb") as src:
        data = src.read()
    with open(os.path.join(out_root, "poc_room.png"), "wb") as dst:
        dst.write(data)


def main(argv=None):
    ap = argparse.ArgumentParser(description="House Edge izgara parca seti (zemin + duvar)")
    ap.add_argument("--out", help="cikti klasoru (out/<skin>/*.png + pivots.json)")
    ap.add_argument("--skin", default="all", help="skin adi ya da 'all' (varsayilan)")
    ap.add_argument("--list-skins", action="store_true")
    ap.add_argument("--outline", action="store_true", help="duvar yuzlerine 1 px kontur (zemin haric)")
    ap.add_argument("--wall-height-px", type=int, default=DEFAULT_CONFIG.wall_total_height_px)
    ap.add_argument("--thickness-px", type=int, default=DEFAULT_CONFIG.thickness_px)
    ap.add_argument("--lambri-share", type=float, default=DEFAULT_CONFIG.lambri_share)
    ap.add_argument("--skirting-px", type=int, default=DEFAULT_CONFIG.skirting_px)
    ap.add_argument("--rail-px", type=int, default=DEFAULT_CONFIG.rail_px)
    a = ap.parse_args(argv)
    if a.list_skins:
        print("\n".join(sorted(SKINS)))
        return 0
    if not a.out:
        ap.error("--out gerekli")
    cfg = Config(a.wall_height_px, a.thickness_px, a.lambri_share, a.skirting_px, a.rail_px)
    names = sorted(SKINS) if a.skin == "all" else [a.skin]
    for n in names:
        get_skin(n)
    build_all(cfg, names, a.out, a.outline)
    print("tamam: %s (skin: %s)" % (a.out, ", ".join(names)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
