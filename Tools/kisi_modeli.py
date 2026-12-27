"""Kişi modellerinin (Assets/Resources/Models/People, HEF2) düzeltme aracı (#772).

    python Tools/kisi_modeli.py sac [kişi ...]   saçın içinden çıkan deri üçgenlerini saç rengine boyar
    python Tools/kisi_modeli.py cicek            turistlerin desenli gömleğini çiçekli yapar

Üçgen sayısı değişirse Unity'de "Casino > El Ölçülerini Hazırla" çalıştırılır. numpy ve scipy gerekir."""
import glob, gzip, os, struct, sys
import numpy as np
from scipy import ndimage
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Models", "People")
FIELDS = [("q", "<u2", 3), ("nor", "i1", 3), ("bone", "u1", 4), ("wt", "u1", 4)]
TORSO, HEAD = 1, 2


def read(name):
    raw = gzip.decompress(open(os.path.join(DIR, name + ".bytes"), "rb").read())
    magic, b, v, t = struct.unpack("<4i", raw[:16])
    m, at = {"name": name, "head": raw[16:16 + 12 * b + 24]}, 16 + 12 * b + 24
    def take(count, kind, width):
        nonlocal at
        a = np.frombuffer(raw, kind, count * width, at).reshape(-1, width).copy(); at += a.nbytes
        return a
    for key, kind, width in FIELDS: m[key] = take(v, kind, width)
    m["tri"] = take(t, "<u2", 3); m["col"] = take(t, "u1", 1)[:, 0]; m["mask"] = take(t, "u1", 1)[:, 0]; m["pal"] = take(256, "u1", 3)
    low, high = np.frombuffer(m["head"][-24:], "<f4").reshape(2, 3).astype(float)
    m["low"], m["size"] = low, high - low
    m["pos"] = low + m["size"] * m["q"] / 65535.
    return m


def write(m):
    body = m["head"] + b"".join(m[k].astype(kind).tobytes() for k, kind, _ in FIELDS)
    body += m["tri"].astype("<u2").tobytes() + m["col"].astype("u1").tobytes() + m["mask"].astype("u1").tobytes() + m["pal"].tobytes()
    raw = struct.pack("<4i", 0x32464548, (len(m["head"]) - 24) // 12, len(m["q"]), len(m["tri"])) + body
    with open(os.path.join(DIR, m["name"] + ".bytes"), "wb") as f: f.write(gzip.compress(raw, 9, mtime=0))


def draw(m, size, yaw, pitch, box, sel):
    """Ekranda görünen üçgenin sırası; boşsa -1. Yalnız sel üçgenleri çizilir."""
    a, b, p = np.radians(yaw), np.radians(pitch), m["pos"]
    x = p[:, 0] * np.cos(a) + p[:, 2] * np.sin(a); z = -p[:, 0] * np.sin(a) + p[:, 2] * np.cos(a)
    y, z = p[:, 1] * np.cos(b) - z * np.sin(b), z * np.cos(b) + p[:, 1] * np.sin(b)
    x0, x1, y0, y1 = box
    P = np.stack([(x - x0) / (x1 - x0) * size, (y1 - y) / (y1 - y0) * size, z], 1)
    A, B, C = (P[m["tri"][:, i]] for i in range(3))
    area = (B[:, 0] - A[:, 0]) * (C[:, 1] - A[:, 1]) - (B[:, 1] - A[:, 1]) * (C[:, 0] - A[:, 0])
    ids, depth = np.full((size, size), -1), np.full((size, size), -9.)
    for i in np.nonzero(sel & (np.abs(area) > 1e-9))[0]:
        u, v, w = A[i], B[i], C[i]
        lx, hx = int(max(0, min(u[0], v[0], w[0]))), int(min(size - 1, max(u[0], v[0], w[0])))
        ly, hy = int(max(0, min(u[1], v[1], w[1]))), int(min(size - 1, max(u[1], v[1], w[1])))
        if hx < lx or hy < ly: continue
        gx, gy = np.arange(lx, hx + 1)[None] + .5, np.arange(ly, hy + 1)[:, None] + .5
        s = ((gx - u[0]) * (w[1] - u[1]) - (gy - u[1]) * (w[0] - u[0])) / area[i]
        r = ((v[0] - u[0]) * (gy - u[1]) - (v[1] - u[1]) * (gx - u[0])) / area[i]
        d = u[2] + s * (v[2] - u[2]) + r * (w[2] - u[2]); near = depth[ly:hy + 1, lx:hx + 1]
        ok = (s >= 0) & (r >= 0) & (s + r <= 1) & (d > near)
        near[ok] = d[ok]; ids[ly:hy + 1, lx:hx + 1][ok] = i
    return ids


def skin_of(m):
    first = m["tri"][:, 0]
    hand = np.isin(m["bone"][first, 0], (5, 6)) & (m["pos"][first, 1] < .5)
    return m["pal"][np.bincount(m["col"][hand], minlength=256).argmax()].astype(int)


# ---------- saç ----------
def fix_hair(m, size=130):
    """Her yanı saçla çevrili deri lekesi: oradaki üçgenler başka yerden de yüz ya da kulak olarak görünmüyorsa saç rengini alır."""
    first, pal = m["tri"][:, 0], m["pal"].astype(int)
    head = (m["bone"][first, 0] == HEAD) & ((m["mask"] & 1) > 0)
    y = m["pos"][m["tri"][head]][:, :, 1]; lo, hi = y.min(), y.max()
    skin = np.abs(pal - skin_of(m)).sum(1) < 60
    top = head & (m["pos"][first, 1] > hi - (hi - lo) * .3)
    shades = np.bincount(m["col"][top], minlength=256); shades[skin] = 0
    hair_id = shades.argmax(); hair = (np.abs(pal - pal[hair_id]).sum(1) < 50) & ~skin
    hole, face = set(), set()
    for pitch in (12, 42):
        for yaw in range(0, 360, 40):
            c, h = (lo + hi) / 2 * np.cos(np.radians(pitch)), (hi - lo) * .62 + .03
            ids = draw(m, size, yaw, pitch, (-h, h, c - h, c + h), head); seen = ids >= 0
            col = m["col"][np.maximum(ids, 0)]; bare = seen & skin[col]; cover = seen & hair[col]
            spots, n = ndimage.label(bare, np.ones((3, 3)))
            for i in range(1, n + 1):
                spot = spots == i; ring = ndimage.binary_dilation(spot, np.ones((3, 3))) & ~spot
                small = spot.sum() < size * size * .006
                (hole if small and cover[ring].mean() > .92 else face).update(np.unique(ids[spot]).tolist())
    fix = np.array(sorted(hole - face), int)
    # yalnız kulak hizasının üstü: ensedeki ve sakaldaki deri gerçekten deridir
    fix = fix[m["pos"][m["tri"][fix]].mean(1)[:, 1] > lo + (hi - lo) * .5] if len(fix) else fix
    m["col"][fix] = hair_id
    return len(fix)


# ---------- gömlek ----------
SHIRTS = {  # zemin, yaprak, göbek
    "tourist_hakan": ((38, 128, 118), (244, 142, 96), (250, 222, 130)),
    "tourist_lale": ((52, 104, 176), (246, 240, 226), (246, 196, 72)),
    "tourist_yusuf": ((104, 62, 140), (170, 226, 170), (250, 226, 120)),
}


def welded(m):
    _, w = np.unique(m["q"], axis=0, return_inverse=True)
    return w.ravel()[m["tri"]]


def shirt_of(m):
    """Desen, her biri birkaç üçgende geçen yüzlerce renktir: bu renklerin çoğunlukta olduğu parçalar gömlektir."""
    t = welded(m); n = t.max() + 1
    g = coo_matrix((np.ones(2 * len(t)), (np.r_[t[:, 0], t[:, 1]], np.r_[t[:, 1], t[:, 2]])), (n, n))
    part = connected_components(g, False)[1][t[:, 0]]
    count = np.bincount(m["col"], minlength=256); rare = count[m["col"]] < 60
    shirt = np.zeros(len(t), bool)
    for i in np.unique(part):
        own = part == i
        if own.sum() > 20 and len(np.unique(m["col"][own])) > 15 and rare[own].mean() > .6: shirt |= own
    return shirt


def flower_shirt(m):
    ground, petal, heart = SHIRTS[m["name"]]
    shirt = shirt_of(m); before = len(m["tri"])
    used = np.bincount(m["col"][~shirt], minlength=256); free = np.nonzero(used == 0)[0][:3]
    assert len(free) == 3 and shirt.sum() > 1000, (m["name"], len(free), shirt.sum())
    m["pal"][free] = (ground, petal, heart); m["col"][shirt] = free[0]

    tri = m["tri"][shirt]; P = m["pos"][tri]; N = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])
    area = np.linalg.norm(N, axis=1); N /= area[:, None] + 1e-12
    mid = P.mean(1); vn = m["nor"].astype(float); vn /= np.linalg.norm(vn, axis=1, keepdims=True) + 1e-9

    # yalnız dışarıdan görünen kumaş: iç yüze, yakanın altına çiçek konmaz
    out = visible(m)[np.nonzero(shirt)[0]]
    rng = np.random.default_rng(772); order = rng.permutation(np.nonzero(out)[0]); order = order[np.argsort(-(area[order] * rng.random(len(order))))]
    chosen, gap = [], .082
    for i in order:
        if all(np.linalg.norm(mid[i] - mid[j]) > gap for j in chosen): chosen.append(i)

    new = {k: [] for k, _, _ in FIELDS}; faces, cols = [], []; base = len(m["q"])
    def vertex(at, near, up):
        """Kumaşın üstündeki nokta; kemiğini en yakın gömlek köşesinden alır, kolla birlikte bükülür."""
        f = near[np.linalg.norm(P[near] - at, axis=2).min(1).argmin()]; v = tri[f][np.linalg.norm(P[f] - at, axis=1).argmin()]
        c = near[np.linalg.norm(mid[near] - at, axis=1).argsort()[:6]]  # altındaki kumaşın düzlemine iner
        at = at + up * (np.clip(np.median(((P[c, 0] - at) * N[c]).sum(1) / np.maximum(N[c] @ up, .5)), -.02, .02) + .004)
        q = np.clip(np.round((at - m["low"]) / m["size"] * 65535), 0, 65535)
        new["q"].append(q); new["nor"].append(np.round(up * 127)); new["bone"].append(m["bone"][v]); new["wt"].append(m["wt"][v])
        return base + len(new["q"]) - 1
    for i in chosen:
        up = vn[tri[i]].mean(0); up /= np.linalg.norm(up); near = np.nonzero(np.linalg.norm(mid - mid[i], axis=1) < .08)[0]
        near = near[N[near] @ up > .2]
        if len(near) < 3: continue
        side = np.cross(up, (0, 1, 0)); side = side / np.linalg.norm(side) if np.linalg.norm(side) > .1 else np.array([1., 0, 0]); high = np.cross(side, up)
        size, turn = rng.uniform(.027, .034), rng.uniform(0, 6.28)
        point = lambda a, r: mid[i] + (side * np.cos(a) + high * np.sin(a)) * r
        def face(a, b, c, col):
            pa, pb, pc = (np.array(new["q"][k - base]) / 65535 * m["size"] for k in (a, b, c))
            faces.append((a, b, c) if np.cross(pb - pa, pc - pa) @ up > 0 else (a, c, b)); cols.append(col)
        hub = vertex(mid[i], near, up)
        for k in range(5):
            a = turn + k * 2 * np.pi / 5
            l, t, r = vertex(point(a - .5, size * .72), near, up), vertex(point(a, size), near, up), vertex(point(a + .5, size * .72), near, up)
            face(hub, l, t, free[1]); face(hub, t, r, free[1])
        heart_v = [vertex(point(turn + .6 + k * 2 * np.pi / 3, size * .34) + up * .003, near, up) for k in range(3)]
        for k in heart_v: new["q"][k - base] = np.clip(new["q"][k - base] + np.round(up * .002 / m["size"] * 65535), 0, 65535)
        face(*heart_v, free[2])
    for k, _, _ in FIELDS: m[k] = np.concatenate([m[k], np.array(new[k])]).astype(m[k].dtype)
    m["tri"] = np.concatenate([m["tri"], np.array(faces, dtype=m["tri"].dtype)]); m["col"] = np.concatenate([m["col"], np.array(cols, "u1")])
    m["mask"] = np.concatenate([m["mask"], np.full(len(faces), 15, "u1")]); m["pos"] = m["low"] + m["size"] * m["q"] / 65535.
    drop_hidden(m, np.r_[shirt, np.ones(len(faces), bool)])
    return len(chosen), len(m["tri"]) - before


def drop_hidden(m, shirt):
    """Gömleğin altında kalan, hiçbir yönden görünmeyen deri ve şort beli atılır: çiçekler modeli büyütmesin."""
    first = m["tri"][:, 0]; y = m["pos"][m["tri"]][:, :, 1]
    under = ~shirt & np.isin(m["bone"][first, 0], (0, TORSO)) & (y.min(1) > .49) & (y.max(1) < .74)
    seen = np.zeros(len(first), bool)
    for pitch in (-25, 10, 45):
        for yaw in range(0, 360, 45):
            c = .62 * np.cos(np.radians(pitch)); ids = draw(m, 260, yaw, pitch, (-.3, .3, c - .3, c + .3), np.ones(len(first), bool)); seen[np.unique(ids[ids >= 0])] = True
    keep = ~(under & ~seen)
    for k in ("tri", "col", "mask"): m[k] = m[k][keep]
    used, back = np.unique(m["tri"], return_inverse=True); m["tri"] = back.reshape(-1, 3).astype("<u2")
    for k in ("q", "nor", "bone", "wt", "pos"): m[k] = m[k][used]


def visible(m, size=260):
    seen = np.zeros(len(m["tri"]), bool); body = np.isin(m["bone"][m["tri"][:, 0], 0], (0, 1, 3, 4, 5, 6)) | (m["pos"][m["tri"][:, 0], 1] < .9)
    for yaw in range(0, 360, 45):
        ids = draw(m, size, yaw, 15, (-.3, .3, .35, .95), body); seen[np.unique(ids[ids >= 0])] = True
    return seen


if __name__ == "__main__":
    what, who = (sys.argv[1:2] or [""])[0], sys.argv[2:]
    people = who or sorted(os.path.basename(f)[:-6] for f in glob.glob(os.path.join(DIR, "*.bytes")))
    if what == "sac":
        for name in people:
            m = read(name); total = 0
            for _ in range(3):
                n = fix_hair(m); total += n
                if n == 0: break
            if total: write(m); print(name, total, "üçgen")
    elif what == "cicek":
        for name in SHIRTS: m = read(name); print(name, *flower_shirt(m), "çiçek, eklenen üçgen"); write(m)
    else: print(__doc__)
