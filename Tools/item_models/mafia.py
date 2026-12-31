"""Mafya misillemesi ve güvenlik modelleri (#1262): saldırı arabası, dış fedai kulübesi, gizli çelik kepenk ve kurşun delikli cam.
Ölçüler metre, z yukarı, ön yüz -y. Tools/make_item_models.py ile Assets/Resources/Models/*.bytes olarak çıkarılır.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from car import shell, wheels, lights

IT.clear()


@item(3)
def mafiacar():
    """1980'ler koyu mafya sedanı: köşeli lüks gövde, krom ızgara, çift far, koyu camlar. Ön burun -x."""
    p = 'gloss:#1c1d24'
    trim = 'chrome'
    glass = 'gloss:#202836'
    dark = 'plastic:#2d313c'
    # Ana gövde (uzunluk ~2.84m, en ~1.18m)
    shell([
        (-1.42, .48, .45, .22, .48, 5),
        (-1.36, .56, .53, .17, .58, 6),
        (-1.00, .59, .56, .15, .62, 6),
        (-.45, .60, .57, .14, .63, 6),
        (.48, .60, .57, .14, .63, 6),
        (1.05, .59, .55, .16, .62, 6),
        (1.36, .56, .52, .19, .59, 5),
        (1.42, .48, .44, .23, .52, 5),
    ], p)
    # Koyu camlı kabin
    shell([
        (-.52, .52, .48, .60, .64, 5),
        (-.24, .51, .44, .60, .94, 5),
        (-.10, .51, .43, .60, .98, 5),
        (.46, .51, .43, .60, .98, 5),
        (.68, .51, .45, .60, .93, 5),
        (.96, .51, .48, .60, .65, 5),
    ], glass)
    # Tavan
    shell([
        (-.22, .42, .37, .94, .97, 4),
        (-.10, .45, .40, .94, 1.02, 4),
        (.46, .45, .40, .94, 1.02, 4),
        (.66, .43, .38, .92, .97, 4),
    ], p)
    for s in (-1, 1):
        # A, B, C sütunları
        TU([(-.50, s * .50, .64), (-.20, s * .44, .95)], .024, p)
        TU([(.20, s * .51, .64), (.20, s * .44, .98)], .022, p)
        TU([(.93, s * .49, .64), (.64, s * .44, .94)], .034, p)
        # Yan krom çıta, kapı kolları ve aynalar
        TU([(-1.35, s * .58, .44), (0, s * .605, .44), (1.35, s * .58, .46)], .015, trim)
        B(-.04, s * .60, .54, .13, .025, .02, trim, .004)
        B(.42, s * .60, .54, .13, .025, .02, trim, .004)
        TU([(-.42, s * .51, .65), (-.42, s * .63, .73)], .011, trim)
        B(-.42, s * .64, .75, .05, .08, .05, p, .01)
        # Çift ön far ve arka stop
        for dy in (.34, .45):
            C(-1.40, s * dy, .46, .055, .035, trim, 'x', seg=14, bev=.004)
            S(-1.41, s * dy, .46, .045, 'glow:#ffdf9c', (.4, 1, 1), seg=12)
        B(1.40, s * .38, .47, .03, .20, .08, 'glow:#ff4a3a', .006)
    # Tekerlekler (koyu jant + krom göbek)
    wheels((-.90, .92), .555, .225, rim=trim, white=False)
    # Krom ön ve arka tampon
    for x in (-1.45, 1.45):
        B(x, 0, .21, .08, 1.12, .08, trim, .03)
    # Ön krom dikey ızgara
    B(-1.425, 0, .37, .03, .52, .16, dark, .008)
    for i in range(9):
        B(-1.44, -.20 + i * .05, .37, .014, .012, .14, trim, 0)
    # Arka plaka ve anten
    B(1.44, 0, .34, .02, .24, .08, 'plastic:cream', .004)
    TU([(.82, .48, .64), (.86, .48, 1.12)], .006, trim)


@item(3)
def guardbooth():
    """Dış fedai kulübesi: taş kaide, koyu ahşap/antrasit alt gövde, üç yandan pencereli kabin, eğimli saçak ve sıcak tavan lambası. Ön yüz -y."""
    W, D = 1.18, 1.18
    stone = 'plastic:#858b91'
    wall = 'wood:walnut'
    trim = 'plastic:#22252b'
    brass = 'brass'
    glass = 'glass'
    roof = 'steel'
    # Beton/taş kaide ve basamak
    B(0, 0, 0, W + .14, D + .14, .09, stone, .015)
    B(0, 0, .09, W, D, .03, trim, .006)
    # Dört köşe dikmesi
    for sx in (-1, 1):
        for sy in (-1, 1):
            B(sx * (W / 2 - .05), sy * (D / 2 - .05), .12, .09, .09, 2.02, trim, .01)
    # Alt lambri duvarlar (ön, arka, sol; sağ tarafta kapı)
    B(0, -D / 2 + .04, .12, W - .12, .07, .96, wall, .008)
    B(0, D / 2 - .04, .12, W - .12, .07, .96, wall, .008)
    B(-W / 2 + .04, 0, .12, .07, D - .12, .96, wall, .008)
    # Ön ve yan alt pano çıtaları
    B(0, -D / 2 + .01, .20, W - .24, .02, .78, trim, .005)
    B(0, -D / 2 + .005, 1.07, W + .04, .12, .06, brass, .01)
    # Sağ yan kapı (menteşeli panel + cam + pirinç kol)
    B(W / 2 - .04, 0, .12, .06, D - .20, 1.88, wall, .008)
    B(W / 2 - .03, 0, 1.15, .02, .56, .66, glass, .002)
    B(W / 2 + .01, -.26, .98, .04, .03, .16, brass, .008)
    # Üst pencere çerçeveleri ve camlar (ön, arka, sol)
    B(0, -D / 2 + .04, 1.10, W - .14, .03, .92, glass, 0)
    B(0, D / 2 - .04, 1.10, W - .14, .03, .92, glass, 0)
    B(-W / 2 + .04, 0, 1.10, .03, D - .14, .92, glass, 0)
    # Pencere ara kayıtları
    for x in (-.24, .24):
        B(x, -D / 2 + .035, 1.10, .035, .04, .92, trim, .004)
        B(x, D / 2 - .035, 1.10, .035, .04, .92, trim, .004)
    B(-W / 2 + .035, 0, 1.10, .04, .035, .92, trim, .004)
    # İç tezgâh, telefon ve not defteri
    B(0, -D / 2 + .22, 1.02, W - .20, .30, .04, 'wood:oak', .006)
    B(-.22, -D / 2 + .20, 1.06, .16, .14, .07, 'plastic:cream', .01)
    B(.20, -D / 2 + .22, 1.06, .20, .24, .02, 'plastic:white', .002)
    # Üst saçak / çatı (1980'ler mimarisi: katmanlı korniş + pirinç şerit + eğimli şapka + sıcak lamba)
    B(0, 0, 2.08, W + .22, D + .22, .12, trim, .018)
    B(0, 0, 2.14, W + .26, D + .26, .04, brass, .008)
    with at(0, 0, 2.18):
        EXT(rrect(W + .10, D + .10, .06, 4), .14, roof, .015)
        B(0, 0, .14, W * .55, D * .55, .07, trim, .012)
    # Kapı üstü sıcak dış lamba
    B(0, -D / 2 - .06, 2.04, .22, .12, .05, trim, .008)
    S(0, -D / 2 - .06, 2.01, .055, 'glow:#ffdf9c', (1.2, .8, .5), seg=12)


@item(3)
def steelshutter():
    """Binanın mimarisine doğal oturan gizli çelik kepenk kasası ve yan raylar. Vitrin/kapı üstüne oturur, ön yüz -y."""
    W, H = 2.40, 1.48
    iron = 'steel'
    dark = 'plastic:#22252b'
    brass = 'brass'
    # Üst kompakt kasa (cephe pervazıyla uyumlu ince profil)
    B(0, 0, H, W + .10, .16, .18, dark, .018)
    B(0, -.08, H + .02, W + .12, .02, .14, iron, .006)
    B(0, -.085, H + .08, W + .14, .03, .03, brass, .006)
    # Yan ray kanalları (dikme gibi görünür)
    for sx in (-1, 1):
        B(sx * (W / 2 + .02), -.01, 0, .055, .09, H, dark, .008)
        B(sx * (W / 2 + .02), -.05, 0, .025, .02, H, iron, .004)
    # Sağ tarafta küçük anahtar kutusu
    B(W / 2 + .09, -.03, .92, .07, .06, .11, iron, .008)
    C(W / 2 + .09, -.062, .93, .014, .01, brass, 'y', seg=12)


@item(3)
def shuttercurtain():
    """İnen çelik kepenk perdesi: yatay oluklu lameller, alt ağırlık profili ve kilit. Üstten aşağı ölçeklenir."""
    W, H = 2.34, 1.46
    iron = 'steel'
    dark = 'plastic:#22252b'
    brass = 'brass'
    # Ana plaka
    B(0, 0, 0, W, .035, H, iron, .004)
    # Yatay oluklu lameller
    slats = 11
    for i in range(slats):
        z = .09 + i * (H - .14) / slats
        B(0, -.02, z, W - .02, .014, .045, dark if i % 2 == 0 else iron, .003)
    # Alt güçlendirilmiş profil ve kilit
    B(0, -.01, 0, W + .02, .06, .08, dark, .008)
    B(0, -.042, .02, .12, .02, .05, brass, .004)


@item(3)
def bulletglass():
    """Kurşun delikli vitrin camı: çerçeve, kurşun delikleri ve ışınsal cam çatlakları. Ön yüz -y."""
    W, H = 2.04, 1.02
    glass = 'glass'
    crack = 'plastic:#ece9e1'
    hole = 'plastic:#0b0b0e'
    frame = 'brass'
    # İnce çerçeve
    for sx in (-1, 1):
        B(sx * W / 2, 0, 0, .035, .04, H, frame, .004)
    B(0, 0, 0, W, .04, .035, frame, .004)
    B(0, 0, H - .035, W, .04, .035, frame, .004)
    # Cam yüzeyi
    B(0, 0, .035, W - .05, .012, H - .07, glass, 0)
    # 4 kurşun deliği ve etrafındaki örümcek ağı çatlakları
    holes = [(-.58, .58), (-.12, .42), (.34, .64), (.68, .48)]
    for hx, hz in holes:
        C(hx, -.012, hz, .028, .018, hole, 'y', seg=12)
        T(hx, -.014, hz, .038, .007, crack, 'y', seg=14)
        for a in range(6):
            ang = a * tau / 6 + hx * 2.1
            r1, r2 = .04, .11 + (a % 2) * .06
            TU([
                (hx + cos(ang) * r1, -.012, hz + sin(ang) * r1),
                (hx + cos(ang) * r2, -.012, hz + sin(ang) * r2),
            ], .0045, crack)
