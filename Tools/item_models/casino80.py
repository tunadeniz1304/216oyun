"""1980'ler kumarhanesinin iki parçası (#1240): pit şefinin kürsüsü ve bozukluk satan tekerlekli değişim arabası. Ön yüz -y."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from machines import BK, CR, GL, ST_, bill, coin, disc, frame, lock, say, star

IT.clear()
MAH, WAL, RED, CREAM = 'wood:mahog', 'wood:walnut', 'plastic:dred', 'plastic:cream'


def cut(w, d, c):
    """Köşeleri kesik dikdörtgen: kürsünün planı."""
    a, b = w / 2, d / 2
    return [(-a + c, -b), (a - c, -b), (a, -b + c), (a, b), (-a, b), (-a, -b + c)]


@item(3, yaw=30, pitch=18)
def pitstand():
    """Salona bakan yüzü pirinç çerçeveli bordo pano, arkası raflı; üstünde telefon, lamba, defter ve fiş makbuzları."""
    W, D, c = .86, .56, .16
    EXT(cut(W, D, c), .09, BK, .006); EXT(cut(W - .02, D - .02, c), .03, GL, .004).location.z = .09
    EXT(cut(W - .08, D - .08, c - .02), .8, MAH, .008).location.z = .12
    EXT(cut(W - .03, D - .03, c), .035, WAL, .008).location.z = .9; EXT(cut(W - .05, D - .05, c), .011, GL, .003).location.z = .935; EXT(cut(W - .085, D - .085, c - .01), .014, MAH, .002).location.z = .935
    # ön pano ve köşelerdeki iki dar pano
    F = -(D - .08) / 2
    B(0, F - .001, .2, .46, .014, .62, RED, .004); frame(.46, .62, .009, GL, 0, F - .01, .51)
    frame(.38, .54, .004, GL, 0, F - .009, .51, .03)
    say('PIT', 0, F - .0095, .66, .15, GL); say('1', 0, F - .0095, .4, .27, GL)
    for s in (-1, 1): B(s * .115, F - .009, .53, .1, .003, .007, GL, 0)
    with at(0, F - .01, .5315): star(.026, .004, GL)
    for s in (-1, 1):
        with at(s * (W / 2 - .04 - (c - .02) / 2), F + (c - .02) / 2, 0, 45 * s):
            B(0, -.002, .2, .13, .012, .62, RED, .003); frame(.13, .62, .007, GL, 0, -.009, .51)
            for z in (.3, .72): disc(0, -.008, z, .02, .008, GL, 'y', 12)
        # yanlar: kabartma ahşap
        with at(s * (W / 2 - .04), .06, 0, 90 * s): B(0, -.002, .2, .26, .012, .62, WAL, .004); frame(.26, .62, .006, GL, 0, -.009, .51)
    # pirinç ayak çubuğu
    TU([(-.24, F - .085, .16), (.24, F - .085, .16)], .014, GL)
    for s in (-1, 1): S(s * .25, F - .085, .16, .021, GL); TU([(s * .19, F - .085, .16), (s * .19, F + .01, .16)], .009, GL)
    # arka yüz: üst çekmece, iki gözlü raf; gözlerde deste ve fiş tepsisi
    K = (D - .08) / 2
    B(0, K + .002, .76, .68, .012, .115, WAL, .004)
    for s in (-1, 1): frame(.31, .09, .004, GL, s * .17, K + .009, .8175); disc(s * .17, K + .02, .8175, .014, .012, GL, 'y', 10)
    B(0, K - .001, .17, .68, .008, .56, BK, 0)
    for z in (.17, .44, .72): B(0, K + .012, z, .7, .03, .02, WAL, .003)
    for x in (-.345, 0, .345): B(x, K + .012, .17, .02, .03, .56, WAL, .003)
    for k in range(5): B(-.29 + k * .058, K + .012, .19, .048, .024, .078, ('plastic:red', 'plastic:blue')[k % 2], .002); B(-.29 + k * .058, K + .0245, .212, .026, .002, .034, 'plastic:white', 0)
    for k in range(4): B(-.27 + k * .058, K + .012, .268, .048, .024, .078, ('plastic:blue', 'plastic:red')[k % 2], .002)
    B(.17, K + .014, .19, .27, .026, .03, BK, .004)
    for k, m in enumerate(('red', 'green', 'black', 'blue', 'yellow')): C(.066 + k * .052, K + .014, .22, .021, .03 + (k * 3 % 4) * .022, 'plastic:' + m, seg=24, bev=0)
    for k, (m, h) in enumerate((('dred', .2), ('green', .18), ('#1b4c96', .21), ('black', .19))): B(-.29 + k * .042, K + .012, .46, .036, .026, h, 'plastic:' + m, .003); B(-.29 + k * .042, K + .026, .46 + h * .7, .03, .002, .014, GL, 0)
    for k in range(3): B(.17, K + .013, .46 + k * .032, .26 - k * .02, .026, .028, ('plastic:cream', 'plastic:white')[k % 2], .003)
    # üst: hafif eğimli deri yazı yüzü, önünde kalem çıtası
    with at(0, .02, .949, 0, 0):
        B(.02, .06, 0, .42, .3, .012, 'leather:#2a1512', .003); TU([(.02 + a, .06 + b, .012) for a, b in rrect(.39, .27, .012, 2)], .0028, GL, True)
        # açık defter: iki yaprak, satırlar, kurdele
        for s in (-1, 1):
            with at(.02 + s * .085, .06, .012, 0, 0, s * -4): B(0, 0, 0, .168, .22, .014, 'plastic:white', .003); [B(-.002, .075 - k * .024, .0142, .13 - .03 * ((k * 5 + s) % 3), .003, .0006, 'plastic:grey', 0) for k in range(7)]
        B(.02, -.064, .02, .012, .05, .002, 'plastic:red', 0); TU([(.12, .0, .036), (.2, .1, .036)], .0045, GL)
    # sol: krem telefon, ahize yatağında, sarmal kordon
    with at(-.29, .1, .949, 14):
        EXT([(-.095, 0), (.095, 0), (.095, .07), (.03, .078), (-.095, .035)], .15, CREAM, .01, 'x'); B(0, .055, .07, .13, .05, .022, CREAM, .006)
        for s in (-1, 1): S(s * .078, .055, .105, .027, CREAM, (1, 1.15, .8), 18)
        TU([(-.078, .055, .118), (0, .055, .124), (.078, .055, .118)], .0145, CREAM)
        for k in range(12):
            with at(-.034 + k % 3 * .034, -.068 + k // 3 * .026, .044 + k // 3 * .0086, 0, 18): B(0, 0, 0, .025, .019, .008, BK, .002)
        TU([(-.085, .055, .1), (-.115, .05, .05), (-.118, .02, .006), (-.105, -.03, .005), (-.076, -.05, .012)], .0045, CREAM, smooth=True)
    # sağ arka: yeşil camlı masa lambası
    LA(spl([(.001, 0), (.062, 0), (.06, .012), (.02, .022), (.01, .04)]), GL, .33, .17, .949, 32); TU([(.33, .17, .96), (.33, .17, 1.2), (.3, .13, 1.235)], .008, GL)
    with at(.28, .1, 1.2, -28):
        EXT([(-.07, 0), (-.056, .034), (-.02, .058), (.02, .058), (.056, .034), (.07, 0)], .24, 'plastic:green', .004, 'x'); B(0, 0, -.004, .235, .13, .006, 'glow:#fff0d0@1.4', 0)
        for s in (-1, 1): disc(s * .12, 0, .028, .012, .008 * s, GL, 'x', 10)
        TU([(.05, -.05, -.004), (.05, -.05, -.07)], .002, GL); S(.05, -.05, -.075, .007, GL)
    # sağ ön: makbuz kutusu ve iki sütun fiş; sol ön: makbuz şişi
    B(.29, -.075, .949, .13, .1, .028, BK, .005)
    for k, m in enumerate(('white', 'pink', 'yellow')): B(.29, -.075 + k * .004, .972 + k * .005, .105, .078, .005, 'plastic:' + m, 0, k * 5 - 4)
    for k, (m, n) in enumerate((('k', 9), ('g', 6), ('r', 7))): chips(-.13 + k * .05, -.17 + (k % 2) * .012, .949, n, m)
    disc(-.27, -.12, .949, .04, .01, BK, n=16); TU([(-.27, -.12, .95), (-.27, -.12, 1.07)], .003, CR)
    for k in range(5): B(-.27, -.12, .975 + k * .012, .075, .052, .0015, ('plastic:white', 'plastic:yellow', 'plastic:pink')[k % 3], 0, k * 37)


def wheel(x, y, R):
    """Tel jantlı büyük tekerlek; ekseni x."""
    T(x, y, R, R - .014, .014, BK, 'x', 40); T(x, y, R, R - .032, .006, CR, 'x', 40); disc(x - .022, y, R, .03, .044, CR, 'x', 14)
    for k in range(10): a = k * tau / 10; TU([(x, y + .02 * cos(a), R + .02 * sin(a)), (x, y + (R - .03) * cos(a), R + (R - .03) * sin(a))], .004, CR)


def bucket(x, y, z):
    """Para kovası: beyaz plastik, kırmızı şerit, ağzına kadar jeton."""
    LA([(.036, 0), (.05, .095), (.053, .097), (.053, .104), (.046, .104), (.046, .085), (.001, .085)], 'plastic:white', x, y, z, 36)
    LA([(.0415, .036), (.0472, .072)], 'plastic:red', x, y, z, 36)
    [coin(x + .026 * cos(k * 2.4) * (k > 0), y + .026 * sin(k * 2.4) * (k > 0), z + .086 + k % 3 * .005, .017, k * 23 % 40 - 20, k * 50, ST_) for k in range(7)]


@item(3, yaw=30, pitch=18)
def changecart():
    """Bozukluk satan görevlinin arabası: iki tel jantlı tekerlek, önde iki ayak, çizgili gövde, bölmeli jeton tepsisi ve CHANGE tabelası."""
    W, D, Z = .9, .5, .36
    wheel(-W / 2 - .03, .1, .19); wheel(W / 2 + .03, .1, .19); TU([(-W / 2 - .05, .1, .19), (W / 2 + .05, .1, .19)], .012, CR)
    for s in (-1, 1):
        TU([(s * .36, .1, .19), (s * .36, .1, Z + .02)], .013, CR)
        TU([(s * .36, -.19, .03), (s * .36, -.19, Z + .02)], .014, CR); disc(s * .36, -.19, 0, .026, .034, BK, n=14)
        TU([(s * .36, -.19, .19), (s * .36, .1, .19)], .009, CR)
    # çizgili gövde: kırmızı kutu, önünde ve yanlarında krem şeritler
    EXT(rrect(W, D, .05, 4), .4, 'gloss:red', .006).location.z = Z; ring(rrect(W + .006, D + .006, .05, 4), Z + .012, .011, CR)
    F = -D / 2
    for k in range(9):
        x = -.36 + k * .09
        if abs(x) > .2: B(x, F - .001, Z + .03, .042, .006, .34, CREAM, 0)
    for s in (-1, 1):
        for k in range(4): B(s * (W / 2 + .001), -.135 + k * .09, Z + .03, .006, .042, .34, CREAM, 0)
    # ortada pirinç çerçeveli pano: dolar işareti
    B(0, F - .004, Z + .045, .34, .014, .31, 'plastic:dred', .003); frame(.34, .31, .008, GL, 0, F - .012, Z + .2)
    disc(0, F - .011, Z + .2, .115, .008, GL, 'y', 28); disc(0, F - .019, Z + .2, .098, .003, 'plastic:dred', 'y', 28); say('$', 0, F - .0235, Z + .2, .19, GL)
    # arkada para çekmecesi
    B(0, -F + .002, Z + .21, .5, .012, .13, ST_, .004); frame(.5, .13, .005, CR, 0, -F + .01, Z + .275); TU([(-.09, -F + .03, Z + .3), (.09, -F + .03, Z + .3)], .007, CR)
    for s in (-1, 1): TU([(s * .09, -F + .004, Z + .3), (s * .09, -F + .03, Z + .3)], .006, CR)
    with at(.19, -F, 0, 180): lock(0, -.009, Z + .27)
    B(0, -F + .002, Z + .04, .5, .01, .13, 'plastic:dred', .004)
    # tepsi: yastıklı bordo kenar, içinde bölmeler
    T_ = Z + .4
    EXT(rrect(W + .05, D + .05, .06, 4), .02, BK, .004).location.z = T_; ring(rrect(W + .01, D + .01, .05, 4), T_ + .032, .026, 'leather:#8c1420'); ring(rrect(W + .065, D + .065, .065, 4), T_ + .01, .008, CR)
    z = T_ + .02
    for y in (-.21, -.075): B(0, y, z, .82, .008, .045, CR, 0)
    for k in range(7): B(-.41 + k * .1367, -.1425, z, .008, .14, .045, CR, 0)
    # öndeki altı göz: kâğıda sarılı bozukluk ruloları
    for k, m in enumerate(('#d9742c', '#1b4c96', 'green', 'red', '#d9742c', '#1b4c96')):
        x = -.3417 + k * .1367
        for row in range(2):
            for q in range(4 - row):
                xx = x - .048 + q * .032 + row * .016
                disc(xx, -.0875, z + .016 + row * .027, .0155, .11, 'plastic:' + m, 'y', 8); disc(xx, -.1975, z + .016 + row * .027, .012, .0015, ST_, 'y', 8)
    # arka yarı: dolu kovalar, üst üste boş kovalar, banknot destesi, zil
    bucket(-.35, .03, z); bucket(-.235, .03, z); bucket(-.35, .15, z); bucket(-.235, .15, z)
    LA([(.036, 0), (.05, .1), (.053, .2), (.046, .2), (.034, .11), (.001, .11)], 'plastic:white', .36, .13, z, 36)
    for k in range(5): LA([(.05, 0), (.056, .002), (.056, .009), (.05, .011)], 'plastic:white', .36, .13, z + .095 + k * .021, 36)
    for k in range(4): bill(.02, .02, z + k * .004, .16, .075, k * 3 - 4)
    B(.02, .02, z + .016, .03, .078, .004, 'plastic:white', 0, 5)
    for k in range(3): bill(.03, .14, z + k * .004, .16, .075, 6 - k * 4)
    LA(spl([(.001, .052), (.012, .05), (.034, .034), (.042, .012), (.042, .008), (.001, .008)]), GL, .22, .01, z, 32); disc(.22, .01, z, .05, .009, BK, n=18); disc(.22, .01, z + .05, .008, .012, GL, n=8)
    # itme kolu
    for s in (-1, 1): TU([(s * .4, D / 2, T_ - .05), (s * .4, D / 2 + .09, T_ + .06), (s * .4, D / 2 + .13, T_ + .1)], .012, CR)
    TU([(-.4, D / 2 + .13, T_ + .1), (.4, D / 2 + .13, T_ + .1)], .013, CR); TU([(-.24, D / 2 + .13, T_ + .1), (.24, D / 2 + .13, T_ + .1)], .02, BK)
    # iki direk üstünde ışıklı tabela, iki yüzü de yazılı
    for s in (-1, 1): TU([(s * .3, .215, z), (s * .3, .215, 1.42)], .011, CR); S(s * .3, .215, 1.61, .018, GL)
    B(0, .215, 1.38, .72, .07, .21, 'gloss:red', .012)
    for s in (-1, 1):
        with at(0, .215, 0, 0 if s > 0 else 180):
            B(0, -.034, 1.402, .66, .006, .166, CREAM, .002); frame(.7, .19, .007, CR, 0, -.037, 1.485); say('CHANGE', 0, -.0378, 1.484, .148, 'plastic:red')
            for k in range(10): B(-.315 + k * .07, -.03, 1.584, .016, .012, .014, 'glow:#ffcf70@2', 0)
    for s in (-1, 1): TU([(s * .3, .215, 1.58), (s * .3, .215, 1.6)], .008, GL)
