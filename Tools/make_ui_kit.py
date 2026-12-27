"""Yeni arayüzün çerçeve ve casino-chip görselleri (#817): 12 parça.  Çalıştırma: python Tools/make_ui_kit.py

Çerçeveler gri tonludur ve ortaları saydamdır. Rengi oyunda Kit.uss verir: zemin background-color ile,
ince kenar tint ile gelir. Böylece aynı parça yeşil de olur bordo da, kenarı mekâna göre değişir.
Oyun saydamlığı doğrusal ışıkta karıştırır: beyaz burada göründüğünden güçlü, siyah zayıf çıkar.
Chip renklidir. Kenar payları KitImport.cs'dekiyle aynı olmalı, UiKitTests bakar.
"""
import os
from PIL import Image, ImageChops, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'UI', 'Sprites')
K = 2    # dosyada 2 piksel = ekranda 1 birim (1080p'de 1 piksel, 4K'da 2)
S = 4    # yumuşak kenar: dört kat büyük çizilir, sonra küçülür

IVORY, IVORY_DARK = (240, 226, 196), (196, 172, 128)
OXBLOOD, OXBLOOD_DARK, OXBLOOD_LIGHT = (122, 34, 46), (74, 18, 28), (158, 52, 64)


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


def chip(state='', size=96, inserts=8):
    """Bordo casino-chip: fildişi parçalı kenar, koyu göbek. Simge göbeğe, rozet sağ üste gelir."""
    n = size * K * S; u = n / 100                               # 100'lük ölçü
    im = Image.new('RGBA', (n, n), (0, 0, 0, 0)); d = ImageDraw.Draw(im)

    def disc(r, color, dy=0.0): d.ellipse((n / 2 - r * u, n / 2 - r * u + dy * u, n / 2 + r * u, n / 2 + r * u + dy * u), fill=color)

    def lit(c):
        """Üstüne gelince beyaza doğru açılır, basılınca kararır. Çarpınca fildişi sararıyordu."""
        if state == 'Hover': return tuple(round(v + (255 - v) * .08) for v in c) + (255,)
        return tuple(round(v * (.80 if state == 'Pressed' else 1)) for v in c) + (255,)

    disc(49.5, lit(OXBLOOD_DARK)); disc(48.5, lit(OXBLOOD))
    step = 360 / inserts
    for k in range(inserts):
        a = k * step - 90
        box = (n / 2 - 48.5 * u, n / 2 - 48.5 * u, n / 2 + 48.5 * u, n / 2 + 48.5 * u)
        d.pieslice(box, a - step * .27, a + step * .27, fill=lit(IVORY_DARK))
        d.pieslice(box, a - step * .23, a + step * .23, fill=lit(IVORY))
    disc(37.5, lit(IVORY_DARK)); disc(36, lit(OXBLOOD_DARK)); disc(34.5, lit(OXBLOOD_DARK if state == 'Pressed' else OXBLOOD))
    disc(33.5, lit((92, 24, 36)))

    # üstten ışık, alttan gölge: chip düz durmaz
    shade = Image.new('L', (1, n))
    for y in range(n): shade.putpixel((0, y), round(255 * max(0, y / n - .5) * .62))
    glow = Image.new('L', (1, n))
    for y in range(n): glow.putpixel((0, y), round(255 * max(0, .5 - y / n) * (.10 if state == 'Pressed' else .34)))
    round_ = im.getchannel('A')
    for tone, line in ((0, shade), (255, glow)):
        a = ImageChops.multiply(round_, line.resize((n, n)))
        im.alpha_composite(Image.merge('RGBA', (Image.new('L', (n, n), tone),) * 3 + (a,)))
    if state != 'Hover':
        done(im, size * K, 'Chip' + state); return
    ring = Image.new('L', (n, n), 0); r = ImageDraw.Draw(ring)
    r.ellipse((n / 2 - 36 * u, n / 2 - 36 * u, n / 2 + 36 * u, n / 2 + 36 * u), outline=255, width=round(2 * u))
    warm = Image.new('RGBA', (n, n), (255, 236, 190, 255)); warm.putalpha(ring.filter(ImageFilter.GaussianBlur(.5 * u))); im.alpha_composite(warm)
    done(im, size * K, 'ChipHover')


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for s in ('', 'Hover'): frame('Capsule', 20, s)
    frame('Tray', 18, rim=3, line=True)
    for s in ('', 'Hover', 'Pressed'): frame('Card', 12, s)
    for s in ('', 'Hover', 'Pressed'): frame('Button', 12, s, lip=4)
    for s in ('', 'Hover', 'Pressed'): chip(s)
