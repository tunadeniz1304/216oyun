"""Oyunun simgesi: kırmızı kumarhane jetonu, yumuşak ışıklı 3B. Assets/Settings/GameIcon.png yazar.

Kullanım: python Tools/make_game_icon.py   (numpy ve Pillow gerekir)
"""
import os
import numpy as np
from PIL import Image

N, SS = 512, 2
S = N * SS
R, H, B = 1.0, .17, .055          # jetonun yarıçapı, yarı kalınlığı, kenar yuvarlaklığı
TILT, TURN = np.radians(28), np.radians(-24)


def rot(x, y, z):
    """Dünyadan jetonun kendi eksenine: ekseni z."""
    c, s = np.cos(TURN), np.sin(TURN)
    x, z = c * x + s * z, -s * x + c * z
    c, s = np.cos(TILT), np.sin(TILT)
    y, z = c * y - s * z, s * y + c * z
    return x, y, z


def dist(p):
    x, y, z = rot(*p)
    r = np.hypot(x, y)
    dx, dz = r - (R - B), np.abs(z) - (H - B)
    d = np.hypot(np.maximum(dx, 0), np.maximum(dz, 0)) + np.minimum(np.maximum(dx, dz), 0) - B
    # yüzün ortası hafif çökük, kenarında yumuşak bir basamak
    dish = .035 * (1 - smooth(r, .60, .66))
    return d + dish * (np.abs(z) > H * .5)


def smooth(v, a, b):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def spade(x, y):
    """Maça: 1 içeride."""
    y = y + .02
    best = np.full(x.shape, 9.0)
    for s in (-1, 1):
        best = np.minimum(best, np.hypot(x - s * .145, y + .07) - .165)
    # tepeden iki daireye teğet inen kenarlar: birleşme yerinde köşe kalmaz
    side = np.abs(x) * .767 + (y - .36) * .641
    best = np.minimum(best, np.maximum(side, np.minimum(.036 - y, np.maximum(np.abs(x) - .145, -(y + .07)))))
    stem = np.maximum(np.abs(x) - .035 - np.clip(-y - .16, 0, 1) * .45, np.maximum(y, -y - .37))
    return 1 - smooth(np.minimum(best, stem), -.006, .006)


u = (np.arange(S) + .5) / S * 2 - 1
X, Y = np.meshgrid(u * 1.22, -u * 1.22)
p = np.stack([X, Y, np.full_like(X, -3.0)])
t = np.zeros_like(X)
for _ in range(70):
    d = dist((p[0], p[1], p[2] + t))
    t += np.where(d > 5e-4, d * .85, 0)
q = (p[0], p[1], p[2] + t)
hit = dist(q) < .004

e = .004
n = np.stack([dist(tuple(q[k] + (e if k == a else 0) for k in range(3))) - dist(tuple(q[k] - (e if k == a else 0) for k in range(3))) for a in range(3)])
n /= np.linalg.norm(n, axis=0) + 1e-9

x, y, z = rot(*q)
r, a = np.hypot(x, y), np.arctan2(y, x)
red, dark, cream, gold = (np.array(c, float) / 255 for c in ((178, 40, 54), (128, 24, 38), (247, 239, 222), (226, 172, 74)))
col = np.repeat(red[:, None, None], S, 1).repeat(S, 2)


def paint(c, m):
    global col
    col = col * (1 - m) + c[:, None, None] * m


w = np.abs(np.mod(a / (2 * np.pi) * 6, 1) - .5)               # kenarda altı krem dilim
paint(cream, (1 - smooth(w, .135, .145)) * smooth(r, .735, .745))
paint(gold, smooth(r, .60, .61) * (1 - smooth(r, .665, .675)))
paint(dark, (1 - smooth(r, .59, .60)))
paint(cream, spade(x * .98, y * .98) * (r < .58))

L = np.array([-.45, .72, -.62]); L /= np.linalg.norm(L)
V = np.array([0, 0, -1.0]); h = L + V; h /= np.linalg.norm(h)
diff = np.clip((n * L[:, None, None]).sum(0) * .5 + .5, 0, 1) ** 1.4   # sarılan yumuşak ışık
spec = np.clip((n * h[:, None, None]).sum(0), 0, 1) ** 46
rim = np.clip(1 + n[2], 0, 1) ** 3
lit = col * (.34 + .86 * diff) + spec * .30 + rim * np.array([.32, .24, .2])[:, None, None] * .5
lit = np.clip(lit, 0, 1)

rgba = np.concatenate([lit * hit, hit[None].astype(float)]).transpose(1, 2, 0)
rgba = rgba.reshape(N, SS, N, SS, 4).mean((1, 3))                      # kenar yumuşatma
al = rgba[..., 3:]
rgb = np.where(al > 0, rgba[..., :3] / np.maximum(al, 1e-6), 0)
out = os.path.join(os.path.dirname(__file__), "..", "Assets", "Settings", "GameIcon.png")
Image.fromarray((np.concatenate([rgb, al], 2) * 255 + .5).astype(np.uint8)).save(out)
print("yazıldı", os.path.normpath(out))
