"""Servis eşyaları ve kulübün küçük makineleri, yakından bakılacak ayrıntıda (#1171).

Ölçüler eski modellerle aynıdır: kayıtlı salonlarda hiçbir eşya yerinden oynamaz. Ön yüz -y.
Yazılar oyunun kendi yazı tipleriyle (Assets/Resources/UI) kurulur, her bilgisayarda aynı çıkar.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import m3
from m3 import arc_side, cab, neon

IT.clear()
GL, CR, ST_, BK, CHAR = 'gold', 'chrome', 'steel', 'plastic:black', 'plastic:char'
LIT = 'glow:#fff0d0@.9'  # tabelaların sıcak ışığı


# ---------- ortak parçalar ----------
def tint(c):
    return GL if c == 'gold' else 'plastic:' + c


def say(t, x, y, z, size, m, font='Bitter-Bold', slant=0):
    """Öne bakan düz yazı: kalınlığı yoktur, az üçgen tutar."""
    o = X(t, x, y, z, size, m, 'f', font, ex=0, bev=0)
    o.data.shear = slant
    return o


def disc(x, y, z, r, d, m, ax='z', n=10, r2=None):
    """Kenar sayısı belli ince silindir. y: öne (-y), x: sağa çıkar."""
    with at(x, y, z, 0, 90 if ax == 'y' else 0, 90 if ax == 'x' else 0):
        return LA([(r, 0), (r if r2 is None else r2, d), (.0005, d)], m, seg=n / (.5 if r > .06 else .3))


def frame(w, h, t, m, x=0, y=0, z=0, r=.012):
    """Ön yüzde yuvarlak köşeli ince çerçeve; x, z ortası."""
    return TU([(x + a, y, z + b) for a, b in rrect(w, h, r, 2)], t, m, True)


def star(r, d, m, turn=0):
    """Öne bakan beş köşeli yıldız, bulunulan yere."""
    p = [((r, r * .42)[j % 2] * cos(j * pi / 5 + pi / 2 + turn), (r, r * .42)[j % 2] * sin(j * pi / 5 + pi / 2 + turn)) for j in range(10)]
    return EXT(p, d, m, 0, 'y')


def lock(x, y, z):
    disc(x, y, z, .016, .008, CR, 'y', 10); B(x, y - .009, z - .006, .004, .002, .012, BK, 0)


def vents(x, y, z, n, w, m=BK, step=.03):
    """Yan yüzde havalandırma yarıkları."""
    for k in range(n): B(x, y, z + k * step, .008, w, .012, m, 0)


def bill(x, y, z, w=.16, d=.08, rz=0):
    B(x, y, z, w, d, .003, 'plastic:#4c8a5c', 0, rz); B(x, y, z + .003, w * .3, d * .5, .0008, 'plastic:cream', 0, rz)


def glint(w, h, x, y, z):
    """Camın yalnız iki parıltısı: tam cam içindekileri soluklaştırıyor. x, z ortası."""
    for a, b in ((-.16, .1), (.02, .04)): EXT([((a - .1) * w, -h / 2), ((a - .1 + b) * w, -h / 2), ((a + .1 + b) * w, h / 2), ((a + .1) * w, h / 2)], .001, 'glass', 0, 'y').location = (x, y, z)


def coin(x, y, z, r=.024, rx=0, rz=0, m=GL):
    with at(x, y, z, rz, rx): disc(0, 0, 0, r, .006, m, n=9)


def bulb_row(points, r=.015, on='glow:#ffcf70@2'):
    for p in points: S(*p, r, on)


# ---------- sigara makinesi ----------
PACKS = (('red', 'white'), ('white', 'red'), ('#c98a2c', 'cream'), ('#1b4c96', 'white'), ('green', 'gold'),
         ('#7a2a14', 'cream'), ('black', 'red'), ('cream', 'dred'), ('teal', 'white'), ('dred', 'yellow'))


def pack(x, y, z, a, b, rz=0, rx=0):
    """Sigara paketi: gövde, kapak çizgisi, yuvarlak arma ve yaldızlı ağız."""
    with at(x, y, z, rz, rx):
        B(0, 0, 0, .056, .024, .09, 'plastic:' + a, 0); B(0, 0, .064, .0572, .0252, .005, tint(b), 0)
        disc(0, -.012, .034, .016, .0015, tint(b), 'y', 8); B(0, .002, .09, .044, .016, .007, GL, 0)


@item(2, yaw=30, pitch=14)
def cigmachine():
    """70'lerin kollu makinesi (#1209): iki sıra dikey sütun, her sütunda paketi, fiyatı ve kendi metal kolu."""
    F, WAL, n = -.205, 'wood:walnut', 8
    B(0, 0, 0, .76, .37, .1, BK, .006); B(0, 0, .09, .80, .41, 1.365, WAL, .018)
    # fırçalanmış metal başlık ve ön çerçeve
    B(0, 0, 1.45, .82, .43, .055, ST_, .012); lock(0, F - .012, 1.478)
    for s in (-1, 1):
        TU([(s * .378, F - .006, .12), (s * .378, F - .006, 1.44)], .013, CR); vents(s * .4, .03, 1.14, 7, .24)
        with at(s * .402, 0, .62, 90 * s): frame(.3, .82, .005, GL)
    TU([(-.378, F - .006, .125), (.378, F - .006, .125)], .011, CR)
    # tabela: kırmızı zemin, el yazısı gibi yatık krem yazı, altında çizgi, iki yanında yıldız
    B(0, F, 1.265, .735, .022, .165, 'plastic:red', .005); frame(.735, .165, .008, CR, 0, F - .012, 1.3475)
    for z in (1.279, 1.411): B(0, F - .012, z, .69, .004, .006, 'glow:#ffcf70@2', 0)
    say('Cigarettes', 0, F - .0135, 1.357, .125, 'glow:#fff0d0@1.4', slant=.32); EXT([(-.2, 1.297), (.24, 1.306), (.24, 1.312), (-.2, 1.305)], .002, 'glow:#fff0d0@1.4', 0, 'y').location.y = F - .013
    for s in (-1, 1):
        with at(s * .322, F - .014, 1.35): star(.028, .003, 'glow:#ffcf70@2')
    # iki kat sütun
    for t, base in enumerate((.955, .655)):
        B(-.055, F + .004, base, .61, .018, .295, 'plastic:cream', 0); B(-.055, F - .012, base + .284, .61, .03, .012, CR, 0)
        for k in range(n + 1): B(-.355 + k * .075, F - .012, base + .062, .006, .026, .222, CR, 0)
        for k in range(n):
            x, brand = -.3175 + k * .075, PACKS[(k * 3 + t * 7) % 10]
            # paket sütunun ağzında, üstünde sıradakilerin durduğu karanlık oluk
            EXT([(-.024, 0), (.024, 0), (.006, .078), (-.006, .078)], .004, BK, 0, 'y').location = (x, F - .007, base + .2)
            pack(x, F - .02, base + .102, *brand)
            B(x, F - .012, base + .063, .064, .008, .034, 'plastic:white', 0); B(x, F - .0165, base + .089, .064, .002, .008, tint(brand[0]), 0); say('75', x, F - .0175, base + .0755, .022, 'plastic:dred', 'Inter-SemiBold')
        # kolların çıktığı metal kuşak; ikinci kolu biri çekmiş
        B(-.055, F - .012, base, .61, .036, .06, ST_, .008); B(-.055, F - .0305, base + .004, .6, .002, .004, CHAR, 0)
        for k in range(n):
            x, out = -.3175 + k * .075, .125 if (t, k) == (1, 5) else .09
            disc(x, F - .03, base + .034, .022, .006, CHAR, 'y', 12); TU([(x, F - .034, base + .034), (x, F - out + .012, base + .034)], .0068, CR); LA([(.009, 0), (.0195, .006), (.0225, .016), (.0165, .027), (.001, .03)], GL, seg=40).matrix_world = Matrix.Translation((x, F - out + .018, base + .034)) @ Matrix.Rotation(pi / 2, 4, 'X')
    # "PULL" kolların hemen altında: yukarıdan bakınca kolların arkasında kalmasın diye aşağıda ve iri
    B(-.055, F - .004, .545, .61, .012, .11, 'plastic:dred', 0); say('PULL', -.055, F - .0115, .58, .064, 'plastic:yellow', 'Inter-SemiBold')
    for x in (-.3, -.225, .115, .19): EXT([(x - .021, .563), (x + .021, .563), (x, .598)], .002, 'plastic:yellow', 0, 'y').location.y = F - .011
    # sağda dar para plakası: yuva, fiyat, iade düğmesi ve iade gözü
    B(.312, F - .004, .61, .105, .022, .64, CR, .008); B(.312, F - .017, 1.13, .07, .008, .08, BK, .003); B(.312, F - .0215, 1.145, .008, .003, .05, GL, 0)
    B(.312, F - .016, 1.02, .085, .004, .07, 'plastic:yellow', 0); say('75c', .312, F - .0185, 1.055, .046, 'plastic:dred', 'Inter-SemiBold')
    disc(.312, F - .015, .955, .022, .016, 'plastic:red', 'y', 14); lock(.312, F - .015, .875)
    B(.312, F - .013, .66, .08, .012, .1, BK, .003); B(.312, F - .03, .645, .092, .034, .016, CR, .005); coin(.303, F - .032, .661, .017); coin(.325, F - .028, .661, .017)
    # paketin düştüğü dar metal tepsi
    B(-.055, F - .004, .437, .43, .02, .1, CR, .008); B(-.055, F - .012, .464, .38, .012, .058, BK, 0)
    EXT([(-.0, 0), (-.062, .008), (-.068, .03), (-.06, .032), (-.054, .016), (0, .012)], .43, CR, 0, 'x').location = (-.055, F - .004, .437)
    for s in (-1, 1): B(-.055 + s * .211, F - .036, .439, .008, .058, .03, CR, 0)
    pack(-.13, F - .012, .463, 'red', 'white', 10, 90)
    # alt kapak: krem yüz, dönemin üç renk şeridi ve kilit
    B(0, F - .002, .15, .68, .01, .26, 'plastic:cream', .004); frame(.68, .26, .007, CR, 0, F - .008, .28)
    for k, c in enumerate(('dred', 'orange', 'yellow')): B(0, F - .008, .205 + k * .034, .664, .003, .026, 'plastic:' + c, 0)
    lock(.29, F - .008, .365)
    # üstte unutulmuş kül tablası, paket ve kibrit
    LA([(.001, 1.505), (.052, 1.505), (.058, 1.528), (.05, 1.53), (.042, 1.512), (.001, 1.512)], CR, .2, .0, seg=50)
    TU([(.19, .01, 1.517), (.25, -.02, 1.532)], .005, 'plastic:white'); S(.187, .011, 1.516, .006, 'glow:red@2'); pack(-.14, .06, 1.518, 'white', 'red', 28, 90); B(-.02, -.06, 1.505, .05, .036, .008, 'plastic:dred', 0, -25)


# ---------- para çekme makinesi ----------
@item(2)
def atm():
    CREAM, F = 'plastic:#e2dccb', -.27
    B(0, 0, 0, .60, .53, .11, CHAR, .01); EXT([(F, .1), (.27, .1), (.27, 1.55), (-.12, 1.55), (-.19, 1.38), (-.19, 1.05), (F, .95)], .62, CREAM, .018, 'x')
    for k, c in enumerate(('teal', 'orange', 'dred')): B(0, 0, .625 - k * .036, .628, .549, .027, 'plastic:' + c, 0)
    for s in (-1, 1):
        vents(s * .31, .1, .22, 8, .22)
        with at(s * .311, .02, 1.06, 90 * s): disc(0, 0, 0, .125, .006, 'plastic:teal', 'y', 26); T(0, -.006, 0, .125, .007, CR, 'y', seg=48); say('$', 0, -.008, 0, .19, 'plastic:cream')
    # ışıklı başlık
    B(0, -.17, 1.37, .64, .27, .27, 'plastic:teal', .02); B(0, -.306, 1.405, .57, .012, .19, LIT, .005); frame(.575, .195, .009, CR, 0, -.312, 1.5)
    say('CASH', -.09, -.3135, 1.5, .135, 'plastic:teal', 'Inter-SemiBold'); B(.195, -.3125, 1.437, .13, .004, .126, 'plastic:dred', 0); say('24H', .195, -.317, 1.5, .068, 'plastic:white', 'Inter-SemiBold')
    disc(0, -.2, 1.64, .045, .012, CR, n=14); S(0, -.2, 1.65, .032, BK, (1, 1, .8)); S(.012, -.222, 1.665, .006, 'glow:red@2')
    # ekran, iki yanında düğmeler ve perde
    with at(0, -.20, 1.205):
        B(0, 0, -.145, .5, .03, .295, BK, .012); B(0, -.014, -.105, .29, .006, .215, 'plastic:#1d3f9a', 0); frame(.3, .225, .006, ST_, 0, -.019, .0025)
        say('WELCOME', 0, -.021, .072, .04, 'glow:#ffffff@1.4', 'Inter-SemiBold'); say('INSERT CARD', 0, -.021, .024, .028, 'glow:#bfe8ff@2', 'Inter-SemiBold')
        for k, w in enumerate((.18, .13, .16)): B(-.105 + w / 2, -.0195, -.022 - k * .026, w, .002, .011, 'glow:#bfe8ff@2', 0)
        for s in (-1, 1):
            for k in range(4): B(s * .19, -.015, .06 - k * .05, .05, .016, .028, 'plastic:grey', .005); B(s * .19, -.03, .071 - k * .05, .02, .002, .006, 'plastic:white', 0)
            B(s * .262, -.065, -.16, .024, .16, .32, CHAR, .008)
    # tuş takımı ve kart yuvası
    with at(0, -.268, .985, 0, 35):
        B(0, 0, 0, .54, .15, .02, ST_, .006); B(-.13, 0, .02, .2, .128, .004, CHAR, 0)
        for k in range(12): B(-.19 + k % 3 * .042, .044 - k // 3 * .03, .024, .034, .022, .011, 'plastic:white', .0045)
        for k, c in enumerate(('red', 'yellow', 'green')): B(-.06, .044 - k * .038, .024, .044, .028, .011, 'plastic:' + c, .0045)
        B(.13, .005, .02, .17, .075, .014, BK, .005); B(.13, .012, .034, .125, .012, .003, 'glow:#35d07a@3', 0); B(.13, -.028, .026, .085, .055, .004, 'plastic:#1b4c96', 0); B(.13, -.03, .03, .085, .012, .001, GL, 0)
    # fiş ve para gözü
    B(0, F - .004, .845, .24, .014, .034, CHAR, .0); B(0, F - .012, .857, .15, .004, .008, BK, 0)
    GRID(.09, .1, 5, 16, lambda a, b: (a, F - .014 - .035 * sin((.05 - b) / .1 * 2.2), .862 - (.05 - b) * .7), 'plastic:white', thick=.002)
    B(0, F - .006, .685, .46, .034, .13, CR, .012); B(0, F - .02, .71, .38, .016, .078, BK, .004); B(0, F - .034, .682, .46, .03, .022, CR, .008)
    for k in range(5): bill(-.012 + k * .006, F - .028 - k * .006, .728 + k * .005, .17, .075, k * 3 - 5)
    # alt kapak: menteşe, kilit, kasa kolu ve arma
    B(0, F - .002, .16, .52, .008, .36, CREAM, .0); frame(.52, .36, .006, CHAR, 0, F - .006, .34)
    for z in (.22, .46): TU([(-.262, F - .01, z - .028), (-.262, F - .01, z + .028)], .009, CR)
    disc(.16, F - .006, .35, .04, .012, CR, 'y', 16); [TU([(.16, F - .022, .35), (.16 + .055 * cos(a), F - .022, .35 + .055 * sin(a))], .006, CR) for a in (.5, .5 + tau / 3, .5 + 2 * tau / 3)]; lock(.16, F - .006, .43)
    disc(-.08, F - .006, .36, .085, .005, GL, 'y', 24); disc(-.08, F - .011, .36, .072, .003, 'plastic:teal', 'y', 22); say('$', -.08, F - .0155, .36, .11, 'gold')
    for k in range(4): B(-.08, F - .007, .185 + k * .02, .2, .004, .009, BK, 0)
    B(0, F - .002, .105, .58, .01, .045, CR, 0)
    for x in (-.24, .24):
        for z in (.18, .5, .705, .795): disc(x, F - (.006 if z < .6 else .003), z, .009, .004, CR, 'y', 9)
    for k, c in enumerate(('red', '#1b4c96', 'yellow', 'green')): B(-.21 + k * .046, F - .001, .895, .038, .004, .026, 'plastic:' + c, 0); B(-.21 + k * .046, F - .0035, .902, .038, .002, .006, 'plastic:white', 0)
    for k in range(15): disc(.12 + k % 5 * .024, F - .002, .884 + k // 5 * .019, .0065, .002, BK, 'y', 7)  # hoparlör


# ---------- altın telefon: sehpası ayrı dosya, çalınca yalnız telefon titrer ----------
@item(3)
def goldphonetable():
    for a in (90, 210, 330):
        with at(0, 0, 0, a): TU([(.03, 0, .17), (.1, 0, .17), (.17, 0, .06), (.27, 0, .035)], .02, GL, smooth=True); S(.268, 0, .028, .028, GL); S(.105, 0, .155, .02, GL)
    LA(spl([(.001, .05), (.035, .05), (.06, .09), (.066, .14), (.034, .2), (.028, .3), (.046, .345), (.046, .36), (.028, .4), (.032, .56), (.07, .63), (.17, .662)]), GL, seg=34)
    for z in (.205, .352, .555): T(0, 0, z, .04 if z != .352 else .052, .008, GL, seg=40)
    for k in range(8): a = k * tau / 8; TU([(.031 * cos(a), .031 * sin(a), .41), (.034 * cos(a), .034 * sin(a), .55)], .005, 'plastic:cream')
    C(0, 0, .66, .3, .035, 'marble:cream', seg=68); T(0, 0, .672, .302, .011, GL, seg=68); T(0, 0, .652, .27, .008, GL, seg=60)
    disc(0, 0, .695, .222, .004, 'velvet:#8c1420', n=34); T(0, 0, .698, .222, .005, GL, seg=68)
    with at(.215, -.13, .696, -38): B(0, 0, 0, .09, .058, .007, 'plastic:cream', 0); B(0, .018, .007, .07, .006, .001, 'plastic:dred', 0); [B(0, .004 - k * .012, .007, .07, .003, .001, 'plastic:grey', 0) for k in range(3)]; TU([(-.03, -.036, .012), (.055, -.026, .012)], .005, GL)


@item(3)
def goldphone():
    IVORY = 'gloss:cream'
    for sx in (-1, 1):
        for sy in (-1, 1): S(sx * .135, sy * .105, .014, .017, GL, (1, 1, .8))
    with at(0, 0, .012): EXT(rrect(.335, .275, .055, 5), .012, GL, 0)
    with at(0, 0, .022): EXT(rrect(.315, .255, .05, 5), .022, IVORY, .007)
    LA(spl([(.143, .042), (.13, .062), (.104, .1), (.09, .135), (.07, .152), (.001, .157)]), IVORY, sx=1.05, sy=.86, seg=52); T(0, 0, .046, .141, .006, GL, seg=52, sx=1.05, sy=.86); T(0, 0, .147, .078, .004, GL, seg=44, sx=1.05, sy=.86)
    # kadran: altın çark, on parmak deliği, ortası kırmızı
    with at(0, -.098, .092, 0, 52):
        C(0, 0, -.01, .082, .02, GL, seg=52); disc(0, 0, .01, .073, .002, 'plastic:white', n=26); T(0, 0, .013, .074, .005, GL, seg=52)
        for k in range(10): a = rad(-40 + k * 30); disc(.053 * cos(a), .053 * sin(a), .012, .0105, .0015, BK, n=8)
        disc(0, 0, .012, .032, .004, GL, n=16); disc(0, 0, .016, .024, .002, 'plastic:dred', n=14); TU([(.05, -.052, .02), (.072, -.03, .02)], .004, CR)
    # çatal ve ahize
    for s in (-1, 1):
        TU([(s * .07, 0, .13), (s * .088, 0, .172)], .012, GL); TU([(s * .088, -.034, .222), (s * .088, -.03, .176), (s * .088, .03, .176), (s * .088, .034, .222)], .0085, GL)
        for q in (-1, 1): S(s * .088, q * .034, .224, .0115, GL)
        with at(s * .172, 0, .212, 0, 0, s * 14):
            LA(spl([(.001, .034), (.026, .03), (.04, .012), (.05, -.016), (.05, -.03)]), GL, seg=48); disc(0, 0, -.034, .044, .004, BK, n=16); T(0, 0, -.03, .05, .005, GL, seg=40)
        T(s * .118, 0, .2465, .022, .005, IVORY, 'x', seg=30)
    TU([(-.176, 0, .238), (-.11, 0, .25), (0, 0, .256), (.11, 0, .25), (.176, 0, .238)], .02, GL, smooth=True)
    # kıvrımlı kordon: ahizeden iner, sehpanın üstünde kıvrılıp gövdeye girer
    p0, p1, p2, coil = Vector((-.19, 0, .176)), Vector((-.3, -.09, -.03)), Vector((-.125, -.128, .032)), []
    for k in range(14 * 6 + 1):
        t, a = k / 84, k * tau / 6
        way = ((p1 - p0) * (1 - t) + (p2 - p1) * t).normalized(); u = way.cross(Vector((0, 0, 1))).normalized(); v = way.cross(u)
        coil.append(tuple(p0 * (1 - t) ** 2 + p1 * 2 * t * (1 - t) + p2 * t * t + (u * cos(a) + v * sin(a)) * .0115))
    TU(coil, .0042, 'plastic:#7a1220')


# ---------- puro dolabı ----------
def cigars(x, y, z, box, label, n=7):
    """Kapağı açık puro kutusu, içi görünsün diye öne eğik."""
    with at(x, y, z, 0, 14):
        B(0, 0, 0, .262, .2, .05, box, .005); B(0, 0, .05, .244, .182, .001, 'plastic:cream', 0)
        for k in range(n):
            with at((k - (n - 1) / 2) * .034, .088, .06, 0, 90): LA([(.006, 0), (.0135, .012), (.0135, .165), (.005, .176)], 'leather:#6b3a1c', seg=21); LA([(.0145, .118), (.0145, .137)], GL if label != 'gold' else 'plastic:red', seg=21)
        with at(0, .1, .048, 0, -26): B(0, 0, 0, .262, .011, .17, box, .004); B(0, -.0065, .03, .18, .002, .11, 'plastic:cream', 0); disc(0, -.0075, .085, .036, .002, tint(label), 'y', 14); B(0, -.0085, .044, .13, .002, .008, tint(label), 0)


@item(3)
def cigarcabinet():
    W, IN = 'wood:mahog', 'wood:walnut'
    for sx in (-1, 1):
        for sy in (-1, 1): LA(spl([(.001, 0), (.03, 0), (.044, .026), (.03, .055)], 2), GL, sx * .43, sy * .19, seg=34)
    # kaide: iki çekmece, ortada nem saati
    B(0, 0, .05, 1.0, .5, .05, W, .014); B(0, 0, .10, .95, .455, .3, W, .008); B(0, 0, .395, .99, .49, .04, W, .012); ring(rrect(.965, .468, .01, 1), .393, .006, GL)
    for s in (-1, 1):
        B(s * .272, -.226, .135, .36, .016, .225, IN, .007); frame(.32, .185, .005, GL, s * .272, -.236, .2475); disc(s * .272, -.234, .2475, .026, .006, GL, 'y', 14); S(s * .272, -.254, .2475, .018, GL)
    disc(0, -.226, .2475, .062, .016, GL, 'y', 24); disc(0, -.242, .2475, .05, .002, 'plastic:white', 'y', 22); TU([(0, -.246, .2475), (.022, -.246, .276)], .003, 'plastic:red'); disc(0, -.244, .2475, .007, .004, BK, 'y', 8)
    for k in range(7): a = rad(-30 + k * 40); B(.041 * cos(a), -.2445, .2475 + .041 * sin(a) - .003, .005, .001, .006, BK, 0)
    # gövde, raflar ve kutular
    B(0, .21, .43, .94, .03, 1.22, IN, 0)
    for s in (-1, 1):
        B(s * .4575, 0, .43, .045, .45, 1.22, W, .008)
        with at(s * .4805, 0, 1.04, 90 * s): B(0, -.002, -.52, .33, .008, 1.04, IN, .004); frame(.35, 1.06, .008, W, 0, -.003); frame(.27, .98, .004, GL, 0, -.007)
        with at(s * .4765, 0, .2475, 90 * s): B(0, -.002, -.1, .35, .008, .2, IN, .004)
    kinds = (('kutu:oak', 'red'), ('kutu:walnut', 'gold'), ('kutu:pine', 'dred'))
    for r in range(3):
        z = .435 + r * .395
        if r: B(0, 0, z, .87, .4, .018, IN, 0); TU([(-.435, -.2, z + .009), (.435, -.2, z + .009)], .006, GL)
        for i in range(3): cigars((i - 1) * .285, -.01, z + .045, *kinds[(i + r) % 3])
    B(0, -.13, 1.628, .82, .04, .012, 'glow:#ffc37a@1.4', 0)
    # iki camlı kapak
    for s in (-1, 1):
        x = s * .234
        for q in (-1, 1): B(x + q * .208, -.236, .435, .042, .026, 1.205, W, .006); B(x, -.236, .435 + (q + 1) / 2 * 1.163, .374, .026, .042, W, .006)
        glint(.37, 1.12, x, -.236, 1.0375); frame(.378, 1.127, .005, GL, x, -.25, 1.0375); TU([(s * .05, -.262, .92), (s * .05, -.262, 1.08)], .009, GL); [S(s * .05, -.256, z, .0125, GL) for z in (.92, 1.08)]
        for z in (.56, 1.04, 1.52): TU([(s * .468, -.244, z - .026), (s * .468, -.244, z + .026)], .009, GL)
    lock(.026, -.249, .86)
    # taç: friz, tabela ve kat kat silme
    B(0, 0, 1.64, .99, .49, .075, W, .006)
    for k in range(17):
        if abs(k - 8) > 3: B(-.44 + k * .055, -.25, 1.685, .028, .016, .026, IN, 0)
    for s in (-1, 1): [B(s * .5, -.19 + k * .055, 1.685, .016, .028, .026, IN, 0) for k in range(8)]
    B(0, -.246, 1.646, .37, .014, .062, GL, .005); say('CIGARS', 0, -.2545, 1.677, .062, 'plastic:dred')
    B(0, 0, 1.715, 1.03, .53, .03, W, .01); ring(rrect(1.036, .536, .01, 1), 1.747, .008, GL); B(0, 0, 1.745, 1.06, .56, .045, W, .016); B(0, 0, 1.79, .98, .48, .03, IN, .01)


# ---------- şampanya kulesi ----------
@item(3, pitch=22)
def champagne():
    # örtü: masanın çevresini dolanan tek parça, etekte genişleyen kıvrımlar
    CL, n, rows = 'cloth:white', 112, 6
    outline = rrect(.84, .84, .07, 5); length = [0]
    for i in range(len(outline)): a, b = outline[i], outline[(i + 1) % len(outline)]; length.append(length[-1] + math.dist(a, b))
    def edge(q):
        q = q % 1 * length[-1]; i = max(k for k in range(len(outline)) if length[k] <= q); a, b = Vector(outline[i]), Vector(outline[(i + 1) % len(outline)]); p = a.lerp(b, (q - length[i]) / max(1e-9, length[i + 1] - length[i])); out = Vector((b.y - a.y, a.x - b.x)).normalized()
        return p, out
    v = []
    for j in range(rows + 1):
        t = j / rows
        for i in range(n): p, out = edge(i / n); q = p + out * (.012 * t + .02 * t ** .7 * cos(i / n * tau * 28)); v.append((q.x, q.y, .715 - .705 * t))
    f = [(j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n) for j in range(rows) for i in range(n)]
    me = bpy.data.meshes.new('drape'); me.from_pydata(v, [], f); me.update(); put(me, CL, 0, ang=80)
    EXT(rrect(.85, .85, .07, 5), .012, CL, 0).location.z += .71; ring(rrect(.852, .852, .07, 5), .716, .008, GL)
    # altın kordon ve püsküller
    for r in (0, 90, 180, 270):
        with at(0, 0, 0, r):
            for s in (-1, 1): TU([(s * .4, -.45, .69), (s * .32, -.462, .57), (s * .09, -.462, .57), (0, -.45, .69)], .009, GL, smooth=True)
            for x in (0, .405): S(x, -.45, .69, .018, GL); LA([(.007, .68), (.02, .6), (.016, .59)], GL, x, -.455, seg=24)
    # tepsi, beş kat kadeh, en üstten taşan şampanya
    C(0, 0, .722, .425, .016, GL, seg=80); T(0, 0, .737, .42, .009, GL, seg=80)
    z = .74
    for m in (5, 4, 3, 2, 1):
        for i in range(m):
            for j in range(m):
                if m > 2 and 0 < i < m - 1 and 0 < j < m - 1: continue  # içerdekiler görünmez
                x, y = (i - (m - 1) / 2) * .125, (j - (m - 1) / 2) * .125
                LA([(.034, 0), (.005, .008), (.004, .062), (.048, .09), (.0605, .125)], 'glass', x, y, z, seg=18); disc(x, y, z + .088, .047, .032, 'plastic:yellow', n=9, r2=.061)
        z += .128
    # iki buz kovası ve şişeler
    for s in (-1, 1):
        with at(s * .335, -.335, .722, s * 20):
            LA(spl([(.001, 0), (.045, 0), (.05, .012), (.062, .07), (.07, .115), (.076, .118)], 2), CR, seg=36); T(0, 0, .118, .075, .005, GL, seg=36)
            for k in range(5): a = k * tau / 5; B(.042 * cos(a), .042 * sin(a), .095, .03, .03, .03, 'plastic:#cfe6f5', 0, k * 25)
            with at(.0, 0, .03, 0, 10): LA(spl([(.001, 0), (.034, 0), (.036, .16), (.014, .235), (.013, .27)], 2), 'liquid:green', seg=40); LA([(.0165, .222), (.0165, .29), (.019, .3), (.012, .318), (.001, .32)], GL, seg=34); LA([(.0372, .1), (.0372, .155)], 'plastic:cream', seg=40)
    disc(.36, .31, .722, .07, .006, 'plastic:white', n=18)
    for k in range(6): a = k * tau / 6; S(.36 + .035 * cos(a), .31 + .035 * sin(a), .742, .017, 'plastic:red', (1, 1, 1.2))


# ---------- para bozma makinesi ----------
@item(3)
def changemachine():
    OR, F = 'gloss:#c98a14', -.25
    B(0, 0, 0, .70, .48, .12, CHAR, .01); B(0, 0, .12, .72, .5, 1.5, OR, .03); B(0, F - .001, .13, .64, .01, .05, CR, 0)
    for k, z in enumerate((.215, .25)): B(0, 0, z, .727, .507, .02, 'plastic:' + ('cream', 'dred')[k], 0)
    for s in (-1, 1):
        TU([(s * .343, F - .002, .16), (s * .343, F - .002, 1.59)], .011, CR); vents(s * .36, .08, .34, 6, .2)
        with at(s * .3605, 0, 1.0, 90 * s): disc(0, 0, 0, .15, .006, GL, 'y', 28); T(0, -.006, 0, .13, .006, 'plastic:cream', 'y', seg=52); say('$', 0, -.008, 0, .23, 'plastic:dred')
    # tabela: ampul sırasının içinde ışıklı yazı
    B(0, F - .004, 1.315, .66, .03, .27, 'plastic:dred', .01); B(0, F - .018, 1.355, .55, .008, .19, LIT, 0); frame(.56, .2, .008, CR, 0, F - .022, 1.45); say('CHANGE', 0, F - .0235, 1.45, .135, 'plastic:dred')
    bulb_row([(-.3 + k * .0667, F - .024, z) for k in range(10) for z in (1.332, 1.57)] + [(s * .3, F - .024, 1.332 + q * .0595) for s in (-1, 1) for q in (1, 2, 3)], .013)
    # nasıl çalışır: kâğıt para girer, bozukluk çıkar
    B(0, F - .002, 1.155, .6, .01, .13, 'plastic:cream', .004)
    with at(-.18, F - .009, 1.22): B(0, 0, -.035, .17, .003, .07, 'plastic:#4c8a5c', 0); disc(0, -.002, 0, .02, .002, 'plastic:cream', 'y', 10)
    B(-.035, F - .009, 1.212, .06, .003, .016, 'plastic:dred', 0); EXT([(-.005, 1.195), (.03, 1.22), (-.005, 1.245)], .003, 'plastic:dred', 0, 'y').location.y = F - .009
    for k in range(4): disc(.09 + k * .055, F - .008, 1.22, .03, .004 + k * .002, GL, 'y', 14)
    # para girişi, düğmeler
    B(-.15, F - .004, .9, .28, .03, .225, CR, .012); B(-.15, F - .02, .985, .2, .014, .05, BK, .004); B(-.15, F - .02, .925, .2, .008, .014, 'glow:#35d07a@2', 0)
    with at(-.15, F - .03, 1.008, 0, -8): bill(0, -.02, 0, .15, .1)
    for k in range(3): EXT([(-.03 + k * .03 - .15, 1.06), (-.012 + k * .03 - .15, 1.06), (-.021 + k * .03 - .15, 1.078)], .003, 'glow:#35d07a@2', 0, 'y').location.y = F - .021
    for k, c in enumerate(('red', 'yellow', '#35d07a')): B(.17, F - .002, .915 + k * .07, .2, .012, .056, BK, .004); B(.12, F - .01, .924 + k * .07, .07, .016, .038, 'glow:' + c + '@1.3', 0); [disc(.19 + j * .03, F - .008, .943 + k * .07, .012, .004, GL, 'y', 8) for j in range(k + 1)]
    # camın ardında bozukluk haznesi
    R = random.Random(2); B(0, F + .004, .615, .56, .02, .235, BK, 0)
    for row, many in enumerate((12, 11, 10, 7, 4)):
        for k in range(many): coin((k - (many - 1) / 2) * .044 + R.uniform(-.008, .008), F - .008 - (4 - row) * .004, .637 + row * .025, .026, 90 + R.uniform(-28, 12), R.uniform(-25, 25))
    glint(.54, .22, 0, F - .034, .7325); frame(.565, .24, .011, CR, 0, F - .03, .7325); say('COINS', 0, F - .037, .808, .045, 'plastic:cream')
    # bozukluğun döküldüğü kap
    B(0, F - .02, .36, .46, .09, .2, CR, .03); B(0, F - .04, .405, .38, .08, .135, BK, .02); B(0, F - .062, .36, .46, .034, .05, CR, .014)
    for k in range(16): coin(-.15 + k * .02, F - .05 + R.uniform(-.012, .006), .425 + .02 * (k % 3), .026, 60 + R.uniform(-25, 25), R.uniform(-40, 40))
    lock(.29, F, .5); lock(-.29, F, .5)


# ---------- bilet bozdurma kiosku ----------
@item(3)
def ticketkiosk():
    RD, side = 'gloss:#8c1420', [(-.24, .02), (-.24, .9), (-.2, 1.0), (-.08, 1.35), (.24, 1.35), (.24, .02)]
    B(0, 0, 0, .64, .5, .05, BK, .008); EXT([(-.24, .04), (.24, .04), (.24, 1.35), (-.08, 1.35), (-.2, 1.0), (-.24, .9)], .62, RD, .02, 'x')
    for s in (-1, 1):
        TU([(s * .314, a, b) for a, b in side], .013, GL); vents(s * .31, .07, .14, 6, .2)
        for k, c in enumerate(('gold', 'cream', 'orange')):
            with at(s * .311): EXT([(-.2, .42 + k * .06), (.2, .72 + k * .06), (.2, .755 + k * .06), (-.2, .455 + k * .06)], .005, tint(c), 0, 'x')
        with at(s * .312, .06, 1.1, 90 * s): star(.12, .006, GL)
    # tabela
    B(0, .05, 1.35, .66, .4, .26, GL, .03); B(0, -.153, 1.375, .59, .012, .21, 'plastic:dred', .005); B(0, -.16, 1.41, .5, .008, .14, LIT, 0); say('CASH OUT', 0, -.166, 1.48, .1, 'plastic:dred')
    bulb_row([(-.27 + k * .06, -.162, z) for k in range(10) for z in (1.39, 1.57)], .012); disc(0, .05, 1.61, .07, .01, 'plastic:dred', n=18)
    # ekran: kazanan bileti sayar
    with at(0, -.155, 1.165, 0, -19):
        B(0, .012, -.16, .52, .03, .32, BK, .01); B(0, -.004, -.135, .46, .004, .27, 'plastic:#1d3f9a', 0); frame(.48, .29, .008, GL, 0, -.006)
        say('WINNER!', 0, -.0075, .075, .075, 'glow:yellow@1.6'); say('$250', 0, -.0075, -.015, .085, 'glow:#ffffff@1.6', 'Inter-SemiBold')
        bulb_row([(-.24 + k * .06, -.012, q * .145) for k in range(9) for q in (-1, 1)] + [(q * .24, -.012, -.0725 + k * .0725) for q in (-1, 1) for k in range(3)], .0105)
        for k, c in enumerate(('red', '#35d07a')): B(-.1 + k * .2, -.007, -.115, .15, .003, .042, 'glow:' + c + '@1.4', 0)
    # raf, okuyucu ve bilet
    B(0, -.265, .885, .56, .09, .022, GL, .008); B(-.13, -.245, .70, .24, .03, .13, CR, .01); B(-.13, -.262, .735, .18, .012, .05, BK, .003); B(-.13, -.268, .757, .15, .003, .008, 'glow:red@3', 0)
    with at(-.13, -.262, .742, 0, 12): B(0, -.042, 0, .13, .084, .003, 'plastic:white', 0); [B(-.05 + k * .0125, -.052, .003, .004 + .003 * (k % 3 == 0), .045, .0008, BK, 0) for k in range(9)]; B(0, -.02, .003, .1, .01, .0008, 'plastic:dred', 0)
    B(.15, -.245, .70, .2, .03, .13, CR, .01); B(.15, -.262, .72, .15, .012, .07, BK, .003); [bill(.15, -.272 - k * .006, .738 + k * .005, .11, .07, k * 4 - 5) for k in range(4)]
    LA([(.024, 0), (.024, .012), (.016, .02), (.001, .02)], 'glow:#35d07a@2', .01, -.262, .765, seg=34); say('TICKET', -.13, -.2445, .848, .032, GL); say('CASH', .15, -.2445, .848, .032, GL)
    # alt kapak
    B(0, -.242, .1, .5, .008, .52, RD, 0); frame(.5, .52, .007, GL, 0, -.246, .36); lock(.2, -.246, .36); [TU([(-.252, -.25, z - .025), (-.252, -.25, z + .025)], .008, CR) for z in (.2, .52)]
    B(0, -.246, .12, .42, .006, .075, CR, 0)
    with at(0, -.246, .42): disc(0, 0, 0, .125, .005, GL, 'y', 26); disc(0, -.005, 0, .11, .002, 'plastic:dred', 'y', 24)
    with at(0, -.256, .42): star(.095, .006, GL)


# ---------- atari dolapları ----------
def arcade_cabinet(x, c, name, tone, rows, bands):
    out = 1 if x > 0 else -1
    with at(x):
        cab(arc_side(), .60, 'gloss:' + c); B(0, -.342, .02, .54, .008, .1, CR, 0)
        # dışa bakan yan: çapraz şeritler ve güneş
        with at(out * .3015):
            for k, q in enumerate(bands): EXT([(-.3, .22 + k * .085), (.3, .62 + k * .085), (.3, .685 + k * .085), (-.3, .285 + k * .085)], .005, 'plastic:' + q, 0, 'x')
        disc(out * .3, .09, 1.24, .14, out * .006, 'plastic:' + bands[1], 'x', 24); disc(out * .305, .09, 1.24, .1, out * .003, 'plastic:' + bands[0], 'x', 22)
        for k in range(3): B(out * .309, .09, 1.165 + k * .03, .002, .24 - k * .02, .01, 'gloss:' + c, 0)
        # ekran
        with at(0, -.062, 1.17, 0, -13):
            B(0, .03, -.24, .56, .05, .46, BK, .01); Q(0, -.003, 0, .47, .385, BK); frame(.47, .385, .008, 'plastic:' + bands[0], 0, .0, -.0); m3.pix(rows, .40, .31)
            if m3.GAME: say('1UP 9800', -.1, -.007, .172, .026, 'glow:red@1.4', 'Inter-SemiBold'); say('HI 25000', .11, -.007, .172, .026, 'glow:#ffffff@1.4', 'Inter-SemiBold')
        # ışıklı alınlık
        with at(0, -.285, 1.52, 0, 16):
            B(0, .006, -.088, .565, .012, .176, BK, 0); say(name, 0, -.0015, 0, .085, 'glow:' + tone + '@1.6', slant=.25)
            for z in (-.068, .068): B(0, -.001, z - .004, .53, .003, .008, 'glow:' + ('cyan', 'red')[z > 0] + '@1.6', 0)
            frame(.565, .176, .007, CR, 0, -.002)
        # kumanda: iki kol, altı düğme, iki başlatma
        with at(0, -.25, .94, 0, 18):
            B(0, 0, 0, .57, .29, .016, BK, .005); B(0, .118, .016, .55, .02, .002, 'plastic:' + bands[0], 0); B(0, -.125, .016, .55, .02, .002, 'plastic:' + bands[1], 0)
            for s in (-1, 1):
                q = s * .215 - .035 * s - .035
                disc(q, 0, .016, .036, .006, CR, n=14); TU([(q, 0, .02), (q + .008, .004, .094)], .008, CR); S(q + .009, .005, .108, .026, 'gloss:' + ('red', 'blue')[s > 0])
                for k in range(3): disc(q + .062 + k * .043, -.01 + k * .018, .016, .021, .006, CR, n=12); disc(q + .062 + k * .043, -.01 + k * .018, .022, .0155, .008, 'glow:' + ('yellow', 'cyan', 'pink')[k] + '@1.4', n=10)
                disc(s * .05, .088, .016, .014, .008, 'plastic:white', n=10)
        # para kapağı
        B(0, -.342, .2, .36, .016, .44, CHAR, .008); frame(.36, .44, .007, CR, 0, -.352, .42)
        for s in (-1, 1):
            B(s * .08, -.352, .45, .11, .012, .15, BK, .004); B(s * .08, -.36, .505, .07, .008, .075, 'glow:red@1.2', 0); B(s * .08, -.365, .53, .006, .003, .035, BK, 0); B(s * .08, -.36, .464, .07, .008, .022, CR, 0)
            B(s * .08, -.352, .25, .1, .012, .12, CR, .005); B(s * .08, -.36, .265, .07, .006, .07, BK, 0)
        lock(0, -.35, .41); [B(s * .24, -.3445, .16 + k * .035, .06, .006, .014, BK, 0) for s in (-1, 1) for k in range(5)]


@item(2, yaw=34)
def arcade():
    arcade_cabinet(-.34, '#1b4c96', 'STAR RAID', 'yellow', m3.INVADERS, ('cyan', 'yellow', 'red')); arcade_cabinet(.34, '#7a2fb0', 'SUN RIDER', 'pink', m3.ROAD, ('pink', 'orange', 'cyan'))


# ---------- hava hokeyi ----------
@item(2)
def airhockey():
    BL, top = 'gloss:#3e76b5', .787
    for s in (-1, 1):
        EXT([(-.36, 0), (.36, 0), (.3, .52), (-.3, .52)], .2, BK, .02, 'x').location.x = s * .68; B(s * .68, 0, .0, .26, .78, .045, CR, .012); B(s * .68, 0, .26, .206, .69, .03, 'plastic:pink', 0)
    B(0, 0, .5, 1.9, 1.0, .27, BL, .03); B(0, 0, .60, 1.907, 1.007, .028, 'plastic:pink', 0); B(0, 0, .645, 1.907, 1.007, .014, 'plastic:cyan', 0)
    for s in (-1, 1):
        for k in range(5): EXT([(-.62 + k * .3, .52), (-.54 + k * .3, .52), (-.46 + k * .3, .59), (-.54 + k * .3, .59)], .004, 'plastic:' + ('yellow', 'cyan')[k % 2], 0, 'y').location.y = s * .502
        for q in (-1, 1):
            with at(s * .905, q * .455): B(0, 0, .49, .1, .1, .29, CR, .02); [disc(0, q * .05, z, .014, q * -.005, ST_, 'y', 9) for z in (.54, .73)]
    # buz: çizgiler, daireler ve hava delikleri
    EXT(rrect(1.78, .88, .12, 5), .004, 'plastic:white', 0).location.z = .782; B(0, 0, top, .02, .86, .001, 'plastic:red', 0); [B(s * .4, 0, top, .012, .86, .001, 'plastic:#3e76b5', 0) for s in (-1, 1)]
    T(0, 0, top, .16, .006, 'plastic:red'); disc(0, 0, top, .022, .002, 'plastic:red', n=12); [T(s * .72, 0, top, .14, .005, 'plastic:#3e76b5') for s in (-1, 1)]
    for i in range(17):
        for j in range(8):
            x, y = -.8 + i * .1, -.35 + j * .1
            if abs(x) > .03: Q(x, y, top + .0008, .011, .011, 'plastic:grey', 0, -90)
    ring(rrect(1.84, .94, .14, 5), .80, .03, CR); neon([(a, b, .838) for a, b in rrect(1.86, .96, .14, 5)], '#ff4fa6', .009, 5, True)
    # kaleler ve disk yuvaları
    for s in (-1, 1):
        B(s * .895, 0, .772, .06, .36, .05, BK, .006); [S(s * .9, q * .19, .815, .022, CR) for q in (-1, 1)]; B(s * .952, 0, .55, .012, .34, .09, BK, .004)
        with at(s * .955, 0, .595, 90 * s): frame(.35, .1, .008, CR); disc(.05, .003, -.02, .035, .012, 'plastic:yellow', 'y', 14); disc(-.05, .003, -.02, .035, .012, 'plastic:red', 'y', 14)
    # tokmaklar, disk
    for x, y, c in ((-.6, .1, 'red'), (.55, -.12, 'green')): LA(spl([(.001, 0), (.072, 0), (.078, .016), (.056, .03), (.024, .035), (.02, .066), (.026, .08), (.001, .088)], 2), 'plastic:' + c, x, y, top, seg=44); T(x, y, top + .012, .077, .005, 'plastic:white', seg=36)
    disc(-.12, -.16, top, .045, .012, 'plastic:yellow', n=20); disc(-.12, -.16, top + .012, .03, .001, 'plastic:orange', n=16)
    # skor tabelası: iki yüzü de okunur
    TU([(0, .48, .78), (0, .48, 1.46), (0, 0, 1.46)], .022, CR); S(0, .48, 1.46, .026, CR); B(0, 0, 1.33, .52, .1, .23, BK, .015)
    for r in (0, 180):
        with at(0, 0, 1.445, r): frame(.52, .23, .008, 'plastic:pink', 0, -.05); say('3 : 5', 0, -.052, -.02, .15, 'glow:red@3', 'Inter-SemiBold'); say('GAME ON', 0, -.052, .078, .034, 'glow:yellow@1.6', 'Inter-SemiBold')
    # para kutusu
    B(.3, -.505, .53, .16, .02, .15, CR, .006); [B(.27 + k * .06, -.516, .6, .008, .003, .04, BK, 0) for k in (0, 1)]; disc(.3, -.514, .565, .014, .008, 'glow:#35d07a@2', 'y', 10)


# ---------- tilt ----------
@item(2, yaw=30)
def pinball():
    BODY = 'gloss:#4b2290'
    for s in (-1, 1):
        for y, h in ((-.62, .74), (.5, .84)): TU([(s * .28, y, .02), (s * .28, y, h)], .021, CR); disc(s * .28, y, 0, .034, .022, BK, n=12, r2=.026); B(s * .285, y, h - .13, .06, .06, .15, CR, .008)
    with at(0, 0, .72, 0, 7):
        B(0, -.05, 0, .62, 1.22, .2, BODY, .015); [B(s * .295, -.05, .18, .03, 1.22, .06, BODY, .004) for s in (-1, 1)]; B(0, -.645, .18, .62, .03, .06, BODY, .004)
        [TU([(s * .31, -.66, .245), (s * .31, .56, .245)], .014, CR) for s in (-1, 1)]; TU([(-.31, -.66, .245), (.31, -.66, .245)], .017, CR); B(0, -.05, .2, .55, 1.14, .004, 'plastic:#1b2a6a', 0)
        # yan yüzde şimşek ve ad
        for s in (-1, 1):
            with at(s * .3105): EXT([(-.6, .02), (-.28, .02), (-.34, .09), (-.12, .09), (-.44, .185), (-.4, .115), (-.6, .115)], .004, 'plastic:yellow', 0, 'x')
            with at(s * .3115, .22, .1, 90 * s): say('NIGHT RIDER', 0, -.002, 0, .078, 'glow:pink@1.4', slant=.25)
            disc(s * .31, -.57, .15, .02, s * .014, 'plastic:red', 'x', 12)
        # oyun alanı: üç tampon, hedefler, ışıklar, ray
        for x, y, c in ((-.12, .27, 'red'), (.1, .33, 'yellow'), (.02, .12, 'cyan')):
            disc(x, y, .204, .062, .006, 'plastic:white', n=18); disc(x, y, .21, .036, .03, 'plastic:white', n=14); disc(x, y, .238, .056, .012, 'glow:' + c + '@2', n=18, r2=.048); disc(x, y, .25, .022, .004, 'plastic:white', n=10); T(x, y, .222, .05, .005, CR, seg=30)
        for s in (-1, 1):
            with at(0, 0, .205): EXT([(s * .17, -.43), (s * .05, -.5), (s * .045, -.475), (s * .17, -.39)], .03, 'plastic:yellow', .0); disc(s * .165, -.411, 0, .024, .034, 'plastic:red', n=12); EXT([(s * .245, -.16), (s * .245, -.33), (s * .19, -.36)], .024, 'plastic:pink', 0); TU([(s * .25, -.15, .03), (s * .25, -.335, .03), (s * .185, -.37, .03)], .006, 'plastic:white', True); [S(s * a, b, .03, .012, CR) for a, b in ((.25, -.15), (.25, -.335), (.185, -.37))]
        TU([(-.23, .42, .23), (-.255, .02, .28), (-.1, -.13, .28), (.12, -.06, .26), (.22, .3, .225)], .009, CR, smooth=True); TU([(-.2, .42, .23), (-.225, .04, .28), (-.09, -.1, .28), (.11, -.03, .26), (.19, .3, .225)], .009, CR, smooth=True)
        for k in range(12): a = k * tau / 12; disc(.0 + .1 * cos(a), -.24 + .085 * sin(a), .204, .013, .003, 'glow:' + ('yellow', 'pink', 'cyan')[k % 3] + '@2.5', n=8)
        with at(0, -.24, .2045, 0, -90): star(.05, .002, 'glow:#ffffff@1.4')
        for k in range(5): B(-.2 + k * .045, .0, .204, .034, .008, .045, 'plastic:' + ('red', 'white')[k % 2], 0); disc(-.2 + k * .045, -.035, .204, .009, .003, 'glow:red@2', n=8)
        for k in range(4): TU([(-.12 + k * .075, .46, .205), (-.12 + k * .075, .53, .205)], .009, 'plastic:white'); 
        TU([(.235, -.6, .215), (.235, .42, .215)], .006, CR); S(.262, -.42, .222, .018, CR); S(.06, -.36, .222, .018, CR)
        # kırmızı araba, gece süren
        with at(-.12, .43, .206, 25): B(0, 0, .012, .05, .1, .022, 'gloss:red', 0); B(0, .008, .034, .042, .045, .018, 'plastic:black', 0); [disc(q * .026, w, .012, .012, q * .006, BK, 'x', 8) for q in (-1, 1) for w in (-.03, .03)]
        # ön: para kapağı, başlatma, ok
        B(-.03, -.664, .02, .26, .014, .15, CHAR, .004); frame(.26, .15, .005, CR, -.03, -.672, .095); [B(-.08 + k * .1, -.673, .07, .05, .006, .06, 'glow:red@1.2', 0) for k in (0, 1)]; [B(-.08 + k * .1, -.677, .083, .006, .002, .034, BK, 0) for k in (0, 1)]
        disc(-.24, -.66, .12, .02, .012, 'glow:#35d07a@2', 'y', 12); disc(.235, -.66, .115, .026, .008, CR, 'y', 14); TU([(.235, -.66, .115), (.235, -.735, .115)], .007, CR); [T(.235, -.675 - k * .011, .115, .012, .0025, ST_, 'y', seg=22) for k in range(4)]; S(.235, -.742, .115, .02, BK)
    # sırt kutusu
    B(0, .56, .93, .5, .16, .06, BK, .01); B(0, .56, .97, .66, .18, .655, BODY, .015); B(0, .468, 1.03, .6, .012, .56, BK, 0); frame(.605, .565, .012, CR, 0, .462, 1.31)
    with at(0, .459, 1.265): m3.pix(m3.ROAD, .34, .26)
    say('NIGHT RIDER', 0, .4585, 1.525, .083, 'glow:yellow@1.6', slant=.25)
    for k, t in enumerate(('120500', '087300')): B(-.145 + k * .29, .46, 1.055, .25, .008, .062, 'plastic:dred', 0); say(t, -.145 + k * .29, .4545, 1.086, .05, 'glow:red@2', 'Inter-SemiBold')
    for s in (-1, 1): vents(s * .328, .56, 1.2, 6, .1); [S(s * .27, .456, 1.18 + k * .07, .012, 'glow:' + ('yellow', 'pink', 'cyan')[k % 3] + '@2') for k in range(4)]
    B(0, .56, 1.625, .3, .1, .02, CR, .006)


# ---------- fotoğraf kabini ----------
def photo(x, y, z, tone, hair):
    """Vesikalık: renkli fon, omuzlar, yüz ve saç."""
    B(x, y, z - .0525, .09, .004, .105, 'plastic:white', 0)
    with at(x, y - .0045, z): Q(0, 0, .004, .074, .082, 'plastic:' + tone); EXT([(-.028, -.036), (.028, -.036), (.018, -.012), (-.018, -.012)], .002, 'plastic:' + hair, 0, 'y'); disc(0, 0, .012, .021, .003, 'plastic:' + hair, 'y', 10); disc(0, -.002, .005, .0165, .003, 'plastic:skin', 'y', 10)


@item(2, yaw=30)
def photobooth():
    PK, F = 'gloss:#de6f9f', -.375
    B(0, 0, 0, 1.5, .78, .1, CHAR, .01); B(0, -.392, .03, 1.44, .012, .045, CR, 0); B(-.36, .0, .1, .74, .74, 1.85, PK, .02); B(.37, .34, .1, .76, .06, 1.85, PK, .01); B(.72, 0, .1, .06, .74, 1.85, PK, .01)
    for s in (-1, 1): [B(s * .7505, -.27 + k * .18, .11, .004, .07, 1.83, 'plastic:cream', 0) for k in range(4)]
    B(.36, .305, .75, .5, .01, .9, 'plastic:#3e76b5', 0); B(.37, 0, .1, .68, .7, .008, 'plastic:cream', 0)
    # tabela: ampuller, yazı ve fotoğraf makinesi
    B(0, 0, 1.95, 1.54, .8, .26, LIT, .03); ring(rrect(1.545, .805, .03, 2), 1.955, .012, CR); ring(rrect(1.53, .79, .03, 2), 2.21, .012, CR); say('PHOTOS', .12, -.4045, 2.08, .22, 'plastic:#c22a6a')
    B(-.5, -.408, 2.02, .19, .014, .12, BK, .004); B(-.5, -.408, 2.14, .07, .012, .022, BK, 0); disc(-.5, -.415, 2.08, .046, .014, CR, 'y', 18); disc(-.5, -.429, 2.08, .034, .003, 'plastic:#1b4c96', 'y', 16); S(-.437, -.418, 2.125, .01, 'glow:red@2')
    bulb_row([(-.72 + k * .12, -.408, z) for k in range(13) for z in (1.975, 2.19)], .014, 'glow:red@1.4'); bulb_row([(s * .775, -.33 + k * .132, 2.08) for s in (-1, 1) for k in range(6)], .014, 'glow:red@1.4')
    # tabure ve perde
    disc(.35, .08, .108, .15, .02, CR, n=24); C(.35, .08, .12, .035, .38, CR); [T(.35, .08, .2 + k * .06, .036, .005, CR, seg=30) for k in range(5)]; C(.35, .08, .49, .17, .06, 'leather:#7a1220', seg=48); T(.35, .08, .5, .17, .009, CR, seg=48)
    with at(.35, -.3): CLOTH(.66, 1.25, 8, .025, 'velvet:#3e76b5', .66); B(0, -.03, .665, .64, .004, .02, GL, 0); TU([(-.36, 0, 1.92), (.36, 0, 1.92)], .014, CR); [T(-.3 + k * .075, 0, 1.915, .024, .004, GL, 'x', seg=18) for k in range(9)]
    # örnek fotoğraflar
    B(-.36, F, .98, .54, .018, .62, 'plastic:cream', .01); frame(.54, .62, .009, GL, -.36, F - .008, 1.29); say('4 POSES', -.36, F - .0105, 1.535, .075, 'plastic:#c22a6a')
    tones, hairs = ('teal', 'yellow', 'pink', 'orange', '#3e76b5', 'cream', 'purple', 'green'), ('black', '#7a2a14', '#5b3216', 'dred')
    for k in range(8): photo(-.51 + k % 4 * .1, F - .011, 1.41 - k // 4 * .13, tones[k], hairs[(k * 3 + k // 4) % 4])
    B(-.36, F - .01, 1.02, .4, .004, .17, 'plastic:dred', 0); say('ONLY 25c', -.36, F - .0145, 1.105, .075, 'plastic:yellow', 'Inter-SemiBold')
    # ayna, para ve fotoğrafın çıktığı göz
    disc(-.58, F, .72, .095, .01, GL, 'y', 26); disc(-.58, F - .01, .72, .08, .002, 'plastic:#cfe6f5', 'y', 24); [B(-.6 + k * .03, F - .013, .69 + k * .02, .012, .001, .06, 'plastic:white', 0) for k in (0, 1)]
    B(-.36, F, .6, .15, .02, .24, CR, .008); B(-.36, F - .012, .76, .06, .008, .03, BK, 0); disc(-.36, F - .01, .7, .02, .012, 'glow:#35d07a@2', 'y', 12); B(-.36, F - .012, .625, .08, .008, .04, BK, 0)
    B(-.14, F, .52, .15, .024, .36, CR, .008); B(-.14, F - .012, .55, .1, .01, .3, BK, 0); [photo(-.14, F - .022, .63 + k * .088, tones[(k * 3) % 8], 'black') for k in range(2)]
    B(-.36, F - .002, .15, .6, .008, .3, PK, 0); frame(.6, .3, .006, CR, -.36, F - .006, .3); lock(-.12, F - .006, .3); [B(-.42, F - .007, .22 + k * .032, .3, .004, .014, BK, 0) for k in range(5)]


# ---------- langırt ----------
def footballer(x, y, c, way):
    B(x + way * .006, y, .7125, .04, .026, .02, BK, 0); LA([(.012, .73), (.013, .765), (.021, .80), (.023, .84), (.008, .856)], 'plastic:' + c, x, y, seg=20, sx=.82)
    TU([(x, y - .036, .83), (x, y + .036, .83)], .0125, 'plastic:' + c); S(x, y, .872, .019, 'plastic:skin'); LA([(.0195, .876), (.013, .889), (.001, .893)], BK, x - way * .002, y, seg=20)


@item(1)
def foosball():
    L, W = 1.35, .8
    B(0, 0, .55, L, W, .06, 'wood:walnut')
    for s in (-1, 1):
        B(0, s * W / 2, .55, L + .08, .045, .34, 'woodx:oak', .012); B(s * (L / 2 + .02), 0, .55, .045, W + .04, .34, 'woody:oak', .012)
        TU([(-L / 2, s * W / 2, .893), (L / 2, s * W / 2, .893)], .009, GL); TU([(s * (L / 2 + .02), -W / 2, .893), (s * (L / 2 + .02), W / 2, .893)], .009, GL); B(0, s * (W / 2 + .0235), .6, L - .16, .003, .022, GL, 0)
        for q in (-1, 1):
            x, y = s * (L / 2 - .03), q * (W / 2 - .03)
            LA([(.03, 0), (.034, .012), (.034, .035), (.03, .04)], CR, x, y, seg=34); EXT([(-.032, -.032), (.032, -.032), (.032, .032), (-.032, .032)], .28, 'wood:walnut', .006).location = (x, y, .035); B(x, y, .3, .095, .095, .25, 'wood:walnut', .012); B(s * (L / 2 + .024), q * (W / 2 + .004), .55, .05, .05, .345, GL, .008)
        # kale ağzı, top deliği ve skor boncukları
        B(s * (L / 2 - .003), 0, .7, .012, .26, .1, BK, 0); [TU([(s * (L / 2 - .012), q * .13, .705), (s * (L / 2 - .012), q * .13, .8)], .007, CR) for q in (-1, 1)]; TU([(s * (L / 2 - .012), -.13, .8), (s * (L / 2 - .012), .13, .8)], .007, CR)
        B(s * (L / 2 + .044), 0, .6, .012, .2, .11, BK, .004)
        with at(s * (L / 2 + .05), 0, .655, 90 * s): frame(.21, .12, .008, CR); S(-.03, -.008, -.035, .02, 'plastic:white')
        TU([(s * (L / 2 + .02), -.2, .93), (s * (L / 2 + .02), .2, .93)], .004, CR); [TU([(s * (L / 2 + .02), q * .2, .888), (s * (L / 2 + .02), q * .2, .934)], .006, CR) for q in (-1, 1)]
        for k in range(10): S(s * (L / 2 + .02), -.18 + k * .026 + (.12 if k > 5 else 0), .93, .0125, 'plastic:yellow' if k % 5 == 0 else 'plastic:red' if s < 0 else 'plastic:#1b4c96')
    # saha
    B(0, 0, .70, L - .04, W - .04, .006, 'felt:#1c7a43', 0); [B(x, 0, .7065, .008, W - .06, .001, 'plastic:white', 0) for x in (0, -.62, .62)]; T(0, 0, .707, .12, .004, 'plastic:white', seg=48); disc(0, 0, .706, .012, .002, 'plastic:white', n=8)
    for s in (-1, 1): TU([(s * .62, -.2, .707), (s * .43, -.2, .707), (s * .43, .2, .707), (s * .62, .2, .707)], .004, 'plastic:white')
    # sekiz mil, yaylı durdurucular ve tırtıklı tutamaklar
    for i, (n, c) in enumerate(((1, 'red'), (2, 'red'), (3, '#1b4c96'), (5, 'red'), (5, '#1b4c96'), (3, 'red'), (2, '#1b4c96'), (1, '#1b4c96'))):
        x, s = -L / 2 + .1 + i * (L - .2) / 7, -1 if c == 'red' else 1
        TU([(x, -W / 2 - .2, .83), (x, W / 2 + .2, .83)], .008, CR); [disc(x, q * (W / 2 - .05) + .012, .83, .017, .024, BK, 'y', 8) for q in (-1, 1)]; [disc(x, q * (W / 2 + .0225) + (0 if q < 0 else .005), .83, .02, .005, CR, 'y', 10) for q in (-1, 1)]
        with at(x, s * (W / 2 + .13), .83, 0, 90 if s < 0 else -90): LA([(.013, 0), (.021, .01), (.017, .025), (.021, .04), (.017, .055), (.021, .07), (.022, .095), (.012, .105)], BK, seg=26)
        for k in range(n): footballer(x, (k - (n - 1) / 2) * (W - .14) / max(n, 2.2), c, 1 if c == 'red' else -1)
    S(.06, .1, .724, .018, 'plastic:white')
    # para kızağı
    B(-.35, -W / 2 - .026, .6, .16, .012, .12, CR, .006); B(-.35, -W / 2 - .044, .625, .1, .03, .02, ST_, 0); [B(-.38 + k * .06, -W / 2 - .034, .67, .008, .004, .032, BK, 0) for k in (0, 1)]
