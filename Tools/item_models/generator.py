"""1980'ler dizel yedek jeneratör modeli (#1264)."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *  # noqa: F401,F403

IT.clear()


@item(1, yaw=32, pitch=14)
def generator():
    """Ağır şasi üstünde 1980'ler yedek dizel jeneratör: radyatör ızgarası, motor bloğu, alternatör, yakıt tankı, egzoz borusu ve kontrol panosu."""
    BODY = 'gloss:#c47e20'   # oyuncunun seçtiği gövde rengi (A)
    FRAME = 'iron:#26282c'   # şasi demiri
    DARK = 'plastic:char'    # koyu gövde/kauçuk
    STEEL = 'steel'          # motor/alternatör çeliği
    CHROME = 'chrome'        # egzoz ve kollar
    BRASS = 'brass'          # yakıt kapağı ve pirinç detaylar
    RUBBER = 'plastic:black' # ayaklar ve kablolar

    # 1. Ağır çelik şasi kızakları ve kauçuk titreşim takozları (0.86 x 0.56 m taban)
    for sx in (-1, 1):
        for sy in (-1, 1):
            C(sx * .36, sy * .22, 0, .042, .035, RUBBER)
            C(sx * .36, sy * .22, .035, .026, .012, STEEL)
        B(0, sx * .22, .035, .84, .065, .055, FRAME, .006)
    for sy in (-.34, 0, .34):
        B(sy, 0, .042, .06, .46, .04, FRAME, .005)
    B(0, 0, .082, .78, .48, .028, FRAME, .004)

    # 2. Ana gövde kaputu (üstten açılı yan kapaklar, havalandırma yarıkları)
    B(-.04, 0, .11, .66, .44, .48, BODY, .018)
    # Üst çatı kapağı ve kenar çıtaları
    B(-.04, 0, .59, .69, .46, .04, DARK, .01)
    for s in (-1, 1):
        # Yan servis kapağı çerçevesi ve kulp
        B(-.04, s * .222, .22, .44, .012, .28, BODY, .006)
        TU([(-.12, s * .232, .36), (.04, s * .232, .36)], .009, CHROME)
        # Yan havalandırma panjurları
        for k in range(5):
            B(-.18 + k * .065, s * .226, .43, .036, .01, .08, DARK, .002)

    # 3. Ön radyatör ızgarası (+X yüzü)
    B(.295, 0, .15, .04, .36, .38, DARK, .008)
    for k in range(8):
        B(.312, 0, .18 + k * .042, .012, .30, .016, STEEL, .002)
    # Radyatör kapağı (üstte)
    C(.24, 0, .63, .032, .025, BRASS)

    # 4. Arka alternatör tamburu ve soğutma kanatçıkları (-X yüzü)
    C(-.38, 0, .33, .145, .14, STEEL, 'x', .015)
    for k in range(4):
        T(-.33 - k * .028, 0, .33, .148, .007, DARK, 'x')
    # Arka şalter kutusu
    B(-.44, .08, .28, .08, .16, .20, DARK, .008)

    # 5. Üst yakıt tankı ve pirinç dolum kapağı
    B(-.10, 0, .63, .34, .32, .12, BODY, .016)
    B(-.10, 0, .63, .36, .04, .125, DARK, .005)
    C(-.20, .08, .75, .034, .028, BRASS)
    C(-.20, .08, .778, .022, .012, DARK)

    # 6. Susturucu ve kıvrımlı dikey egzoz borusu
    C(.14, -.08, .69, .055, .18, STEEL, 'x', .01)
    TU([(.22, -.08, .69), (.28, -.08, .72), (.28, -.08, .92), (.33, -.08, .97)], .024, CHROME)

    # 7. Kontrol panosu (-Y ön/yan yüzünde, okunaklı göstergeler ve şalter)
    B(.14, -.235, .30, .22, .035, .26, DARK, .008)
    # Voltaj ve basınç göstergeleri
    for gx in (.08, .19):
        C(gx, -.255, .48, .032, .012, CHROME, 'y')
        C(gx, -.259, .48, .025, .008, 'plastic:cream', 'y')
        B(gx, -.264, .485, .005, .004, .018, 'plastic:red', 0)
    # Çalışma ikaz lambası (glow) ve ana şalter kolu
    C(.08, -.256, .39, .016, .012, 'glow:#35d07a@3', 'y')
    C(.15, -.256, .39, .016, .012, 'glow:#ffcf70@2', 'y')
    # Şalter kolu
    B(.20, -.258, .36, .036, .018, .055, STEEL, .003)
    TU([(.20, -.265, .36), (.20, -.305, .39)], .009, 'plastic:red')
    C(.20, -.305, .39, .016, .016, 'plastic:red', 'y')
