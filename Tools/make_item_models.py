"""Berke'nin seçtiği eşyaların modeli (#949). Tools/item_models içindeki kitten kurulur, oyunun okuduğu küçük dosyaya yazılır.

Çalıştırmak için (Blender 5.2 LTS, iki tireden sonra model adları; ad yoksa CHOSEN'dakilerin hepsi):
    blender --background --factory-startup --python Tools/make_item_models.py -- samovar discoball

Yapabildiği bütün adlar:  ... --python Tools/make_item_models.py -- liste
Çıktı: Assets/Resources/Models/<ad>.bytes. Biçimi ModelFile.cs anlatır; malzemenin adı renktir (A, B, B2 ya da Palette adı).
Resimleri docs/gorseller/atmosfer/<ad>.webp. Kitteki basılı yüzler (çuha yazısı, ekran resmi) dosyaya düz renk çıkar:
oyunda onların üstüne PrintAtlas ya da MachineScreen basar.
"""
import colorsys
import importlib
import os
import re
import struct
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Assets", "Resources", "Models")
sys.path.insert(0, os.path.join(HERE, "item_models"))
import kit  # noqa: E402

LIMIT = 9210  # piyanonun üçgen sayısı: hiçbir eşya bundan ağır olmaz

# Dükkândaki modeller. A: oyuncunun seçtiği birinci rengin (kumaş, çuha, boya) kitteki malzemeleri.
# Ahşaplar kendiliğinden B, ikinci ahşap B2 olur. size: oyundaki ölçüsü (kitteki 1). paint: kendiliğinden bulunan renk uymazsa Palette adı.
CHOSEN = {
    "housecat": {},
    "samovar": {"paint": {"brass:#a87a32": "GoldDark", "gloss:white": "Porcelain", "glass:#d9e8ee": "White", "liquid:#8f2408": "BottleRed"}},
    "discoball": {},
    "pooltable": {"A": ("felt:#0f5f43", "felt:#0c4f38")},
    "decolamp": {"size": .82},
    "mirrorcolumn": {"size": .74, "paint": {"mirror:#c9a78a": "Copper", "mirror:#e0c8a8": "Beige"}},
    "pianogold": {"A": ("velvet:#8c1420",), "size": .8},
    # small2.py: on küçük parçanın yeni çeşitleri
    "tulipsconce": {}, "marbletable": {}, "sunsetpainting": {}, "sunburstclock": {}, "retromic": {}, "traveltrunk": {}, "glassscreen": {},
    # statues.py: heykeller, çiçek kulesi ve ayaklı saat; kuğu m4'ten
    "goldenlion": {}, "flowertower": {}, "flowertowerdry": {}, "marblebust": {}, "grandclock": {}, "iceswan": {},
    # cafe.py: kahvehanenin sekiz küçük süsü
    "transistorradio": {}, "beadcurtain": {}, "beadhooks": {}, "newsstand": {}, "backgammonbox": {}, "coalbucket": {}, "fishcrate": {}, "doortray": {},
    "speakers": {}, "vinylwall": {}, "synth": {}, "mirrorwall": {"paint": {"mirror:#c9a78a": "SlabBrown", "mirror:#8d7a78": "Charcoal"}}, "banquette": {"A": ("velvet:#643e9c", "velvet:#7a4fb0")}, "glassblocks": {},
    "gumball": {}, "ceilingfan": {}, "crttv": {}, "sodafridge": {},
    "roulette": {"A": ("felt_img:roulette",)},
    "roulettewheel": {},
    "blackjack": {"A": ("felt_img:blackjack",)},
    "poker": {"A": ("felt_img:poker",)},
    "hilo": {"A": ("felt_img:hilo",)},
    # newgames.py: yeni oyunların masaları
    "highcard": {"A": ("felt_img:highcard",)},
    # newgames_tombala.py: tombala masası ve kafesi (#966)
    "tombala": {"A": ("felt:tombala",)}, "tombalacage": {},
    "baccarat": {"A": ("felt_img:baccarat",)},
    "g_threecard": {"A": ("felt_img:threecard",)},
    "autoroulette": {"paint": {"glow:#2a2833@.9": "Black", "glow:#1d7a4a@.8": "FeltGreen"}},
    "craps": {"A": ("felt_img:craps", "felt:#0f5a38")},
    # yeni oyunlar
    "coinpusher": {"A": ("gloss:#4b2290",)}, "coinpushershelf": {},
    # newgames_derby.py: mekanik at yarışı (#932). A: gövde ya da jokeyin forması
    "derby": {"A": ("gloss:#6a1420",)}, "derbyhorse": {"A": ("gloss:#aa0000",)},
    "bingo": {}, "bingoglobe": {},
    # kahvehanenin arka odası (#977)
    "bellbutton": {}, "moneycounter": {}, "dummystock": {"size": .72}, "rotaryphone": {},
    # car.py: bir haftalık araba çekilişi (#987)
    "carstand": {}, "carcity": {}, "carclassic": {}, "carsport": {},
    # m3.py: kulübün küçük gelir makineleri (#981)
    # m3.py: kulübün ışıkları ve sisi (#996); disko topu yukarıda
    "lasers": {}, "smokemachine": {}, "bubblelamp": {}, "lavalamp": {}, "neonpalm": {}, "neonarrow": {},
    "karaoke": {}, "popcorn": {}, "jackpottotem": {},
    # machines.py: servis eşyaları ve küçük makineler (#1171); masa bekleyeni oyalayanlar aşağıda
    "atm": {}, "photobooth": {}, "cigmachine": {}, "ticketkiosk": {}, "changemachine": {}, "goldphone": {}, "goldphonetable": {},
    "cigarcabinet": {"paint": {"kutu:oak": "WoodLight", "kutu:walnut": "WoodMid", "kutu:pine": "Beige"}}, "champagne": {"A": ("cloth:white",)},
    # m3.py: çalışanlara yardım eden altı eşya (#999)
    "shuffler": {"size": .5}, "numberboard": {}, "cleaningcart": {"size": .8}, "toolcabinet": {}, "smokefilter": {"paint": {"glow:#2a4a38@2": "Charcoal"}}, "doorscanner": {},
    # slot, video poker ve şans çarkı (#998): gövdenin boyası oyuncunun rengidir
    "slotlamp": {"A": ("gloss:red",)}, "slotbulbs": {"A": ("gloss:red",)}, "slotdesk": {"A": ("gloss:red",)},
    "pokerlamp": {"A": ("gloss:red",)}, "pokerfan": {"A": ("gloss:red",)}, "pokerbulbs": {"A": ("gloss:red",)},
    "fortunewheel": {}, "fortunestand": {},
    # güvenlik odasının kamera masası (#993)
    "monitordesk": {},
    # kumarhanenin lobi süsleri (#982)
    "fountain": {}, "aquarium": {}, "goldpalm": {}, "crystalcurtain": {}, "telex": {},
    # casino80.py: pit şefinin kürsüsü ve değişim arabası (#1240)
    "pitstand": {}, "changecart": {},
    # liman ve duvar süsleri (#975)
    "umbrella": {}, "dartboard": {"size": .85}, "birdcage": {}, "shipwheel": {"size": .72},
    "fishnet": {"size": .85}, "modelship": {"size": .9}, "boombox": {"A": ("plastic:#b9bcc0",), "size": .75}, "wallcal": {"size": .9},
    # jeneratör (#1264)
    "generator": {"A": ("gloss:#c47e20",)},
    # masa bekleyeni oyalayanlar (#995); bilardo masası yukarıda
    "foosball": {}, "airhockey": {}, "arcade": {}, "pinball": {}, "cocktailarcade": {}, "queuebench": {"A": ("velvet:#643e9c",)}, "borne": {"A": ("velvet:#8c1420",)},
    # mafia.py: mafya misillemesi ve güvenlik modelleri (#1262)
    "mafiacar": {}, "guardbooth": {}, "steelshutter": {}, "shuttercurtain": {}, "bulletglass": {},
}

# ---------- renk: kitteki ad -> Palette adı ----------
METAL = dict(brass="Gold", gold="Gold", chrome="SteelBright", steel="Steel", copper="Copper", rust="SlabBrown", mirror="MirrorBlue")
WOODS = ("wood", "woodx", "woody")
GLOW = ("GlowWarm", "GlowRed", "GlowBlue", "GlowPink", "GlowGreen", "GlowWhite", "GlowPurple")
FLAT = ("Black Charcoal DarkGray Gray LightGray White Cream Beige BeigeDark SlabBrown Red RedDark Navy Blue Green GreenDark Purple Teal "
        "Orange Yellow Pink Leaf LeafDark Leather LeatherDark Skin2 Hair2 Brick BrickDark Iron FeltGreen FeltBlue FeltRed FeltPurple").split()


def palette():
    """Renkler tek yerde dursun diye Palette.cs'ten okunur."""
    text = open(os.path.join(HERE, "..", "Assets", "Scripts", "Palette.cs"), encoding="utf8").read()
    return {n: tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)) for n, h in re.findall(r'\(Pal\.(\w+),"#(\w{6})"', text)}


PAL = palette()


def nearest(rgb, names):
    def far(name):
        a, b = colorsys.rgb_to_yiq(*rgb), colorsys.rgb_to_yiq(*PAL[name])
        return (a[0] - b[0]) ** 2 + 2 * ((a[1] - b[1]) ** 2 + (a[2] - b[2]) ** 2)
    return min(names, key=far)


def slot(mat, chosen, woods):
    if mat in chosen.get("A", ()):
        return "A"
    if mat in chosen.get("paint", {}):
        return chosen["paint"][mat]
    kind, _, rest = mat.partition(":")
    if kind in METAL:
        return METAL[kind]
    if kind in WOODS:
        return "B" if rest == woods[0] else "B2"
    if kind == "glass" and not rest:
        return "GlassClear"
    colour = rest.split("@")[0]
    if kind in ("img", "screen", "felt_img"):
        return "FeltGreen" if kind == "felt_img" else "Charcoal"
    rgb = tuple(x / 12.92 if x < 0 else (1.055 * x ** (1 / 2.4) - .055 if x > .0031308 else x * 12.92) for x in kit.lin(colour or "grey")[:3])
    return nearest(rgb, GLOW if kind == "glow" else FLAT)


# ---------- ayrıntı: kit resim içindir, oyunda daha az kenar yeter ----------
detail = 1.0


def fewer(n, least):
    return max(least, int(round(n * detail)))


def plain(name):
    return bpy.data.materials.get(name[:60]) or bpy.data.materials.new(name[:60])


def thin_kit():
    """Kitin parçalarını oyunun ayrıntısına indirir. Model dosyaları kitten sonra yüklendiği için hepsi bunları görür."""
    lathe, torus, tube, grid, put, spline, text = kit.LA, kit.T, kit.TU, kit.GRID, kit.put, kit.spl, kit.X
    kit.M = plain
    kit.LA = lambda p, m, x=0, y=0, z=0, seg=48, ang=38, sx=1, sy=1: lathe(p, m, x, y, z, fewer(seg * (.5 if max(q[0] for q in p) > .06 else .3), 6), ang, sx, sy)
    kit.spl = lambda p, k=6: spline(p, fewer(k * .5, 1))
    kit.S = lambda x, y, z, r, m, sc=(1, 1, 1), seg=32: ball(lathe, x, y, z, r, m, sc, fewer((20 if r > .1 else 14 if r > .04 else 8), 6))
    kit.T = lambda x, y, z, R, r, m, ax="z", seg=56, sx=1, sy=1: hoop(x, y, z, R, r, m, ax, fewer(28 if R > .08 else 16, 8), sx, sy)
    kit.TU = lambda p, r, m, cyc=False, smooth=False, res=6: curve(tube(p, r, m, cyc, smooth, 1 if r > .01 else 0))
    kit.GRID = lambda w, h, nx, ny, fn, m, ang=60, thick=0, uv=False: grid(w, h, fewer(nx * .4, 2), fewer(ny * .4, 2), fn, m, ang, thick, uv)
    kit.put = lambda me, m, bev=0, seg=3, ang=35, sm=True: put(me, m, bev if bev > .004 else 0, 1, ang, sm)
    def letters(*a, **k):
        o = text(*a, **k)
        o.data.resolution_u, o.data.bevel_depth = 1, 0
        return o
    kit.X = letters
    kit.chips = stack


def stack(x, y, z, n, c, r=.021):
    """Fiş destesi: fişler tek tek değil, tek silindir ve kenarında üç şerit."""
    from math import cos, sin, tau
    body, edge = kit.CH[c]
    kit.LA([(r, 0), (r, n * .0062), (0, n * .0062)], body, x, y, z, 24)
    for i in range(3):
        a = i * tau / 3 + x * 40
        with kit.at(x + cos(a) * (r - .003), y + sin(a) * (r - .003), z, a * 360 / tau):
            kit.B(0, 0, .0002, .0075, .009, n * .0062, edge, 0)


def ball(lathe, x, y, z, r, m, sc, seg):
    from math import cos, pi, sin
    half = max(3, seg // 2)
    return lathe([(abs(r * sin(pi * i / half)), -r * cos(pi * i / half) * sc[2]) for i in range(half + 1)], m, x, y, z, seg, 60, sc[0], sc[1])


def hoop(x, y, z, R, r, m, ax, seg, sx, sy):
    from math import cos, sin, tau
    k = 6 if r > .008 else 4
    v = [((R + r * cos(tau * j / k)) * cos(tau * i / seg) * sx, (R + r * cos(tau * j / k)) * sin(tau * i / seg) * sy, r * sin(tau * j / k)) for i in range(seg) for j in range(k)]
    f = [(i * k + j, (i + 1) % seg * k + j, (i + 1) % seg * k + (j + 1) % k, i * k + (j + 1) % k) for i in range(seg) for j in range(k)]
    with kit.at(x, y, z, 0, 90 if ax == "y" else 0, 90 if ax == "x" else 0):
        return kit.put(kit.mesh(v, f), m)


def curve(o):
    o.data.resolution_u = 3
    return o


def squeeze(ratio):
    """Hâlâ ağır olan modelin kalabalık parçalarını birleştirerek inceltir."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in bpy.data.objects:
        if o.type in ("CURVE", "FONT"):
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
    if bpy.context.selected_objects:
        bpy.ops.object.convert(target="MESH")
    for o in bpy.data.objects:
        if o.type == "MESH" and len(o.data.polygons) > 20:
            o.modifiers.new("ince", "DECIMATE").ratio = ratio
    bpy.context.view_layer.update()


# ---------- dosya ----------
def gather(chosen):
    """Bütün parçaları tek listede toplar. Biçim: ModelFile.cs."""
    deps = bpy.context.evaluated_depsgraph_get()
    objs = [o for o in bpy.data.objects if o.type in ("MESH", "CURVE", "FONT") and o.data.materials]
    area = {}
    for o in objs:
        kind, _, rest = o.data.materials[0].name.partition(":")
        if kind in WOODS:
            area[rest] = area.get(rest, 0) + sum(p.area for p in o.evaluated_get(deps).to_mesh().polygons)
    woods = sorted(area, key=area.get, reverse=True) or [""]
    slots, verts, tris, index = [], [], [], {}
    for o in objs:
        name = slot(o.data.materials[0].name, chosen, woods)
        if name not in slots:
            slots.append(name)
        mesh = o.evaluated_get(deps).to_mesh()
        mesh.calc_loop_triangles()
        turn = o.matrix_world.to_3x3().inverted_safe().transposed()
        normals = [(turn @ n.vector).normalized() for n in mesh.corner_normals]
        flip = o.matrix_world.determinant() < 0
        for t in mesh.loop_triangles:
            if t.area < 1e-9:
                continue
            ids = []; ps = []; ns = []
            for loop, v in zip(t.loops, t.vertices):
                p, n = o.matrix_world @ mesh.vertices[v].co, normals[loop]
                ps.append(p); ns.append(n)
                key = (round(p.x, 4), round(p.z, 4), round(p.y, 4), round(n.x * 127) * 258, round(n.z * 127) * 258, round(n.y * 127) * 258)
                ids.append(index.setdefault(key, len(verts)))
                if ids[-1] == len(verts):
                    verts.append(key)
            if len(set(ids)) == 3:
                # Bazen ince dilim ters bakıyor: yönü yüzey normaline uydur (ModelFile'da x,z,y sırası ters çevirir).
                cw = (ps[1] - ps[0]).cross(ps[2] - ps[0]).dot(ns[0] + ns[1] + ns[2]) >= 0
                rev = cw != flip
                tris.append((ids[0], ids[2], ids[1], slots.index(name)) if rev else (ids[0], ids[1], ids[2], slots.index(name)))
    return slots, verts, tris


def write(name, slots, verts, tris):
    if len(verts) > 65535:
        raise ValueError(name + ": nokta sayısı 65535'i aştı")
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, name + ".bytes"), "wb") as f:
        f.write(b"HEM1" + struct.pack("<B", len(slots)))
        for s in slots:
            f.write(struct.pack("<B", len(s)) + s.encode("ascii"))
        f.write(struct.pack("<ii", len(verts), len(tris)))
        for v in verts:
            f.write(struct.pack("<3f3h", *v))
        for t in tris:
            f.write(struct.pack("<3HB", *t))
    lo, hi = ([round(g(v[i] for v in verts), 2) for i in range(3)] for g in (min, max))
    print(f"MODEL {name}: {len(verts)} nokta, {len(tris)} üçgen, ayrıntı {detail:.2f}, {slots}, {lo} .. {hi}")


def main():
    global detail
    thin_kit()
    makers = {}
    mods = {}
    for module in ("m1", "m2", "m3", "m4", "m5", "machines", "generator", "g", "small", "small2", "cafe", "statues", "car", "casino80", "mafia", "newgames_bingo", "newgames_coin", "newgames_derby", "newgames_tombala", "newgames"):
        kit.IT.clear()
        mods[module] = importlib.import_module(module)
        makers.update({name: item[0] for name, item in kit.IT.items()})
    makers["baccarat"] = makers["g_baccarat"]
    makers["autoroulette"] = makers["g_autoroulette"]
    makers["roulettewheel"] = lambda: mods["m1"].wheel(0, 0, 0, 1.12)
    names = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if names == ["liste"]:
        print("ADLAR", *sorted(makers))
        return
    for name in names or CHOSEN:
        detail = 1.0
        while True:
            kit.reset()
            mods["m3"].GAME = True  # ekran resimleri oyuna girmez, yerine piksel çizilir (#995)
            mods["m1"].TABLE = name in ("roulette", "roulettewheel", "blackjack", "poker", "hilo", "baccarat", "g_threecard", "craps", "autoroulette")
            makers[name]()
            bpy.context.view_layer.update()
            slots, verts, tris = gather(CHOSEN.get(name, {}))
            if len(tris) <= LIMIT or detail < .3:
                break
            detail -= .1
        for _ in range(4):
            if len(tris) <= LIMIT:
                break
            squeeze(.93 * LIMIT / len(tris))
            slots, verts, tris = gather(CHOSEN.get(name, {}))
        if len(tris) > LIMIT:
            print(f"AGIR {name}: {len(tris)} üçgen, yazılmadı, elle sadeleştir")
            continue
        size = CHOSEN.get(name, {}).get("size", 1)
        if -.01 < min(v[1] for v in verts) < 0:  # yuvarlatma tabanı bir iki milimetre yere sokabilir
            verts = [(v[0], max(v[1], 0), *v[2:]) for v in verts]
        write(name, slots, [(v[0] * size, v[1] * size, v[2] * size, *v[3:]) for v in verts], tris)


main()
