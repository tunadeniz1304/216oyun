"""Yeni arayüzün çerçeve görselleri (#817): 9 parça.  Çalıştırma: python Tools/make_ui_kit.py

Çerçeveler gri tonludur ve ortaları saydamdır. Rengi oyunda Kit.uss verir: zemin background-color ile,
ince kenar tint ile gelir. Böylece aynı parça arduvaz da olur yakut da, kenarı mekâna göre değişir.
Oyun saydamlığı doğrusal ışıkta karıştırır: beyaz burada göründüğünden güçlü, siyah zayıf çıkar.
Casino-chip parçası emekli oldu: simge düz kutuda (Button) durur (#1154). Kenar payları KitImport.cs'dekiyle aynı olmalı, UiKitTests bakar.
"""
import os
from PIL import Image, ImageChops, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'UI', 'Sprites')
K = 2    # dosyada 2 piksel = ekranda 1 birim (1080p'de 1 piksel, 4K'da 2)
S = 4    # yumuşak kenar: dört kat büyük çizilir, sonra küçülür


class Frame:
    """Uzayan çerçeve. Köşeler sabit kalır, aradaki şerit uzar; o yüzden şeritte renk hiç değişmez."""

    def __init__(self, radius, rim=2.0, lip=0.0, middle=4):
        self.radius, self.rim, self.u = radius, rim, K * S
        self.edge = round(radius + 2 + lip)          # kenar payı (birim): alttaki kalınlık da uzayan şeride girmez
        self.side = self.edge * 2 + middle
        n = self.side * self.u
        self.im = Image.new('RGBA', (n, n), (0, 0, 0, 0))

    def shape(self, inset, up=0.0):
        """Kenardan inset birim içeride, altı up birim yukarıda biten yuvarlak kutu."""
        n, i = self.side * self.u, inset * self.u
        m = Image.new('L', (n, n), 0)
        ImageDraw.Draw(m).rounded_rectangle((i, i, n - 1 - i, n - 1 - i - up * self.u), max(1, (self.radius - inset) * self.u), fill=255)
        return m

    def falls(self, top, middle, bottom):
        """Yukarıdan aşağı değişen ton: yalnız üst ve alt payda değişir, ortaya yumuşak bağlanır."""
        def soft(t): return t * t * (3 - 2 * t)
        n, e = self.side * self.u, self.edge * self.u
        line = Image.new('L', (1, n))
        for y in range(n):
            if y < e: v = top + (middle - top) * soft(y / e)
            elif y >= n - e: v = middle + (bottom - middle) * soft((y - (n - e)) / e)
            else: v = middle
            line.putpixel((0, y), round(v * 255))
        return line.resize((n, n))

    def lay(self, mask, tone, alpha):
        """mask'ın içine ton (0 siyah, 1 beyaz ya da falls) koyar."""
        n = self.side * self.u
        t = tone if isinstance(tone, Image.Image) else Image.new('L', (n, n), round(tone * 255))
        a = alpha if isinstance(alpha, Image.Image) else Image.new('L', (n, n), round(alpha * 255))
        self.im.alpha_composite(Image.merge('RGBA', (t, t, t, ImageChops.multiply(mask, a))))

    def ring(self, a, b, up=0.0):
        """a ile b birim arasındaki halka."""
        return ImageChops.subtract(self.shape(a), self.shape(b, up))

    def metal(self, light):
        """Dışta koyu ince çizgi, sonra parlak kenar, içte koyu gölge. Dış çizgi salonun üstünde ayırır."""
        self.lay(self.ring(0, 1), 0, .82)
        self.lay(self.ring(1, 1 + self.rim), self.falls(min(1, light * 1.12), light, light * .74), 1)
        self.lay(self.ring(1 + self.rim, 2 + self.rim), 0, .60)

    def save(self, name):
        done(self.im, self.side * K, name)


def done(im, size, name):
    im.convert('RGBa').resize((size, size), Image.LANCZOS).convert('RGBA').save(os.path.join(OUT, name + '.png'), optimize=True)
    print(name, size)


def frame(name, radius, state='', rim=2.0, lip=0.0, line=False):
    """state: '' olağan, 'Hover' fare üstünde, 'Pressed' basılı."""
    f = Frame(radius, rim, lip)
    inside = 1 + rim
    if state == 'Pressed':
        f.lay(f.shape(inside), 0, f.falls(.72, .46, .30))
    else:
        # beyaz yerine açık gri: aynı ışık daha çok basamakla gelir, koyu zeminde çizgi çizgi görünmez
        f.lay(f.shape(inside), .72, f.falls(.20 if state else .10, .04 if state else 0, .02 if state else 0))
        f.lay(f.shape(inside), 0, f.falls(0, 0, .36))
        if lip: f.lay(f.ring(inside, inside, lip), 0, .62)      # altta kalınlık: basılınca kaybolur
    if line: f.lay(f.ring(inside + 3, inside + 4), 1, .07)       # tepsinin ikinci ince çizgisi
    f.metal({'': .84, 'Hover': 1, 'Pressed': .70}[state])
    if state == 'Hover': f.lay(f.ring(inside, inside + 1.5), 1, .16)
    f.save(name + state)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for s in ('', 'Hover'): frame('Capsule', 20, s)
    frame('Tray', 18, rim=3, line=True)
    for s in ('', 'Hover', 'Pressed'): frame('Card', 12, s)
    for s in ('', 'Hover', 'Pressed'): frame('Button', 12, s, lip=4)
