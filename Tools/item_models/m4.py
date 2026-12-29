import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
import m1; from m1 import chair,ped,tray
import m3; from m3 import neon,wheels,knob
IT.clear()
GL='gold'
def star(x,y,z,r,m,h=.02,ax='y'): 
    with at(x,y,z): return EXT([((r,r*.45)[j%2]*cos(j*pi/5+pi/2),(r,r*.45)[j%2]*sin(j*pi/5+pi/2)) for j in range(10)],h,m,.004,ax)
def plinth(w,d,h,m='marble:cream'): B(0,0,0,w,d,.08,m,.012); B(0,0,.08,w*.88,d*.88,h-.15,m,.01); B(0,0,h-.07,w*.97,d*.97,.07,m,.014); ring([(a,b) for a,b in rrect(w*.89,d*.89,.01)],.1,.012,GL)
def blob(x,y,z,s,m,seg=28): return S(x,y,z,1,m,s,seg) if 0 else LA([(cos(-pi/2+pi*i/14),s[2]*sin(-pi/2+pi*i/14)) for i in range(15)],m,x,y,z,seg,60,s[0],s[1])
@item(3)
def hoststand():
    B(0,0,0,.84,.6,.08,'wood:mahog',.012); B(0,.0,.08,.74,.5,.98,'wood:mahog',.012); B(0,-.255,.18,.6,.012,.72,'velvet:#8c1420',.004); TU([(a,-.262,.54+b) for a,b in rrect(.6,.72,.02)],.01,GL,True); star(0,-.28,.56,.14,GL)
    with at(0,.0,1.08,0,-14): B(0,0,0,.86,.62,.05,'wood:mahog',.015); B(-.02,-.02,.05,.5,.36,.03,'leather:#2a1512',.006); B(-.14,-.02,.08,.22,.32,.012,'plastic:white',.002); B(.10,-.02,.08,.22,.32,.012,'plastic:white',.002); [B(.10,-.14+k*.04,.092,.16,.005,.001,'plastic:grey',0) for k in range(7)]
    LA([(.05,0),(.045,.02),(.012,.03),(.012,.2)],GL,.32,.18,1.1); TU([(.32,.18,1.28),(.30,.1,1.42),(.2,.0,1.42)],.01,GL,smooth=True); S(.19,-.01,1.4,.045,'glow:#ffe2a0@3'); LA(spl([(.001,0),(.05,0),(.045,.03),(.02,.05),(.001,.055)]),GL,-.32,-.05,1.13)
    for s in(-1,1):
        with at(s*.85,-.1): LA(spl([(.001,0),(.16,0),(.16,.02),(.03,.05),(.022,.1),(.022,.9),(.04,.93),(.03,.97)]),GL); S(0,0,1.0,.045,GL)
        TU([(s*.85,-.1,.88),(s*.62,-.18,.62),(s*.4,-.2,.86)],.026,'velvet:red',smooth=True)
@item(3)
def loyaltydesk():
    EXT(rrect(1.7,.6,.28),1.0,'wood:mahog',.012); 
    with at(0,0,1.0): EXT(rrect(1.84,.74,.35),.05,'marble:cream',.014)
    ring(rrect(1.72,.62,.29),.08,.014,GL); ring(rrect(1.72,.62,.29),.93,.014,GL); [EXT([(-.13,.0),(.13,.0),(.13,.6),(-.13,.6)],.012,'velvet:#8c1420',.004,'y').__setattr__('location',ST[-1]@Vector((-.42+k*.42,-.305,.2))) for k in range(3)]; star(0,-.33,.5,.12,GL); X('MEMBERS',0,-.325,.84,.12,GL,'f','bahn',.006,.002)
    B(-.45,.05,1.05,.32,.04,.26,'plastic:cream',.015); TU([(-.45,.08,1.05),(-.45,.08,1.1)],.03,'plastic:cream'); [B(.1+k*.07,-.15,1.052+k*.002,.12,.08,.004,('gold','chrome','plastic:dred')[k],.001,10+k*12) for k in range(3)]; LA(spl([(.001,0),(.05,0),(.045,.03),(.02,.05),(.001,.055)]),GL,.42,-.12,1.05); pot(.68,.02) if 0 else None
    B(0,.72,0,1.9,.06,2.1,'wood:walnut',.01); [ (star(-.6+k*.4,.68,1.7,.1,('plastic:#a8703a','chrome',GL,'mirror:#bfe8ff')[k])) for k in range(4)]; TU([(-.95,.68,2.08),(.95,.68,2.08)],.02,GL); chair(-.0,.42,180) if 0 else None
@item(3,yaw=30,pitch=14)
def jackpottotem():
    C(0,0,0,.6,.14,'gloss:#7a1220'); T(0,0,.13,.6,.018,GL); T(0,0,.03,.6,.014,'glow:#ffb03c@6'); LA(spl([(.36,.14),(.3,.3),(.28,1.1),(.34,1.25)]),'gloss:#7a1220'); [TU([(.31*cos(a),.31*sin(a),.25),(.29*cos(a),.29*sin(a),1.1)],.016,GL) for a in [k*tau/12 for k in range(12)]]
    for r in(0,90,180,270):
        with at(0,0,0,r): B(0,-.40,1.3,1.0,.12,.52,'plastic:black',.02); Q(0,-.465,1.56,.92,.42,'screen:g_jackpot@1.5'); TU([(a,-.465,1.56+b) for a,b in rrect(.96,.48,.03)],.016,GL,True); bulbs([(-.42+k*.105,-.47,1.85) for k in range(9)],r=.018)
    LA(spl([(.5,1.86),(.42,1.95),(.2,2.02),(.1,2.1),(.05,2.14)]),GL); star(0,.02,2.32,.2,'glow:#ffd25a@1.4',.05)
@item(3,yaw=30,pitch=14)
def giantslot():
    B(0,0,0,1.7,.9,.2,'gloss:black',.02); EXT([(-.4,.2),(.42,.2),(.42,2.2),(-.26,2.2),(-.26,1.05),(-.4,.92)],1.6,'gloss:#8c1420',.03,'x',4); [TU([(s*.81,a,b) for a,b in((-.4,.22),(-.4,.92),(-.26,1.05),(-.26,2.18))],.022,GL) for s in(-1,1)]
    B(0,-.27,1.12,1.42,.05,.72,'plastic:black',.015)
    for i,t in enumerate(('r_gold','r_dia','r_joker')):
        with at(-.45+i*.45,-.10,1.48): GRID(.41,.64,4,16,lambda a,b:(a,-.0-.225*cos(b*2.3),b*1.0),f'img:{t}',80,uv=True)
    TU([(a,-.31,1.48+b) for a,b in rrect(1.42,.72,.04)],.025,GL,True); [B(-.225+k*.45,-.31,1.13,.02,.03,.70,GL,.004) for k in(0,1)]; B(0,-.33,1.475,1.36,.006,.008,'glow:red@3',0)
    B(0,0,2.2,1.64,.8,.5,'gloss:#8c1420',.05); Q(0,-.415,2.45,1.45,.38,'screen:g_giant@1.4'); bulbs([(-.76+k*.127,-.42,2.23) for k in range(13)],r=.024); bulbs([(-.76+k*.127,-.42,2.67) for k in range(13)],r=.024)
    with at(0,-.33,.95,0,28): B(0,0,0,1.5,.3,.03,'chrome',.01); [LA([(.001,0),(.07,0),(.07,.03),(.055,.045),(.001,.045)],'glow:'+c+'@1.3',-.4+k*.4,0,.03) for k,c in enumerate(('yellow','red','#35d07a'))]
    B(0,-.42,.32,.9,.05,.26,GL,.02); B(0,-.45,.36,.78,.03,.18,'plastic:black',.01); C(.86,0,1.2,.13,.14,'chrome','x'); TU([(.93,0,1.2),(1.0,-.1,2.0)],.035,'chrome'); S(1.0,-.11,2.07,.12,'gloss:red')
@item(3,pitch=26)
def fountain():
    m='marble:cream'; LA(spl([(1.0,0),(1.0,.08),(.92,.12),(.94,.3),(1.02,.36),(1.0,.42),(.9,.42),(.88,.3),(.86,.14),(.001,.14)]),m,seg=72); T(0,0,.12,.96,.012,GL); C(0,0,.16,.87,.17,'glow:#5fc4d8@.45',seg=64,bev=0)
    LA(spl([(.22,.14),(.2,.3),(.1,.42),(.08,.7),(.14,.8),(.5,.95),(.54,1.02),(.5,1.02),(.14,.9),(.001,.88)]),m); C(0,0,.93,.44,.05,'glow:#7fd6e6@.5'); LA(spl([(.08,.9),(.06,1.1),(.09,1.22),(.27,1.32),(.29,1.38),(.26,1.38),(.001,1.28)]),m); LA(spl([(.06,1.3),(.09,1.42),(.03,1.52),(.05,1.58),(.001,1.64)]),GL)
    for n,r0,z0,r1,z1 in((12,.52,1.02,.72,.33),(8,.28,1.37,.42,.98)): [TU([(r0*cos(a),r0*sin(a),z0),((r0+r1)/2*1.03*cos(a),(r0+r1)/2*1.03*sin(a),z0-.08),(r1*cos(a),r1*sin(a),z1)],.011,'glow:#d8f6ff@.8',smooth=True) for a in [k*tau/n for k in range(n)]]
    R=random.Random(2); [C(.75*cos(a),.75*sin(a),.335,.024,.005,GL,seg=14) for a in [R.uniform(0,tau) for _ in range(26)]]
@item(3)
def aquarium():
    """Akvaryum (#1208): iki yüzü de seyredilen cam bölme; su derinliği renk katmanlarıyla, ışık huzmeleriyle anlatılır."""
    WM, WW = 'wood:mahog', 'wood:walnut'
    GL, CR, STL, BK = 'gold', 'chrome', 'steel', 'plastic:black'
    BEIGE, DARK, CREAM, SLAB, GRAY = 'plastic:#e0d0b8', 'plastic:#c79a68', 'plastic:cream', 'plastic:#6b4637', 'plastic:grey'

    def solid(v, f, m, ang=35, sm=True):
        """Tek renkli kapalı parça; normalleri dışa çevirir."""
        put(mesh(v, f), m, 0, 1, ang, sm)

    def raw(v, groups, center=None, toward=None, ang=35, sm=True):
        """Renk başına yüz grubu; yönü merkezden dışa ya da verilen yöne doğru çevirir."""
        for m, faces in groups.items():
            fs = []
            for f in faces:
                p = [Vector(v[i]) for i in f]
                n = Vector((0, 0, 0)); fc = Vector((0, 0, 0))
                for i in range(len(p)):
                    a, b = p[i], p[(i + 1) % len(p)]
                    n.x += (a.y - b.y) * (a.z + b.z); n.y += (a.z - b.z) * (a.x + b.x); n.z += (a.x - b.x) * (a.y + b.y)
                    fc += a
                fc /= len(p)
                d = (fc - center(fc)) if center else toward
                if n.dot(d) < 0: f = tuple(reversed(f))
                fs.append(tuple(f))
            me = bpy.data.meshes.new('aq'); me.from_pydata(v, [], fs); me.update()
            put(me, m, 0, 1, ang, sm)

    def sand_h(x, y):
        h = .729 + .011 * sin(x * 3.4 + .7) * cos(y * 5.0 - .4) + .006 * sin(x * 8.5 + y * 6.0 + .3)
        h += .014 * math.exp(-((x + .30) ** 2 / .08 + (y + .04) ** 2 / .03))
        h += .011 * math.exp(-((x - .42) ** 2 / .07 + (y - .04) ** 2 / .025))
        h -= .007 * math.exp(-((x - .02) ** 2 / .06 + (y + .12) ** 2 / .02))
        return max(.714, min(.756, h))

    def coin(x, y, z, rx=0, rz=0, m=GL, r=.013):
        with at(x, y, z, rz, rx):
            LA([(r * .92, 0), (r, .0015), (r * .92, .004), (.001, .004)], m, seg=6, ang=35)

    # ---------- dolap: ince gövde, 80'lerin altın çizgileri ve parıltıları ----------
    B(0, 0, 0, 1.76, .44, .06, BK, .01)
    B(0, 0, .052, 1.84, .50, .505, WM, .018)
    B(0, 0, .556, 1.90, .59, .042, WM, .012)
    # altın kuşak ve krom parıltıları
    for sy in (-1, 1): B(0, sy * .254, .538, 1.84, .012, .016, GL, 0)
    for sx in (-1, 1): B(sx * .925, 0, .538, .012, .50, .016, GL, 0)
    for sy in (-1, 1):
        for sx in (-1, 1): B(sx * .46, sy * .2605, .541, .12, .003, .010, CR, 0)
    # üç kapak (iki yüzde de): kabartma ceviz panel, altın çerçeve ve tutamak
    for cx in (-.60, 0, .60):
        for sy in (-1, 1):
            B(cx, sy * .252, .112, .53, .012, .388, 'plastic:#2a1a16', 0)
            B(cx, sy * .255, .125, .47, .022, .36, WW, .008)
            B(cx, sy * .257, .491, .52, .014, .014, GL, 0); B(cx, sy * .257, .105, .52, .014, .014, GL, 0)
            B(cx - .253, sy * .257, .119, .014, .014, .372, GL, 0); B(cx + .253, sy * .257, .119, .014, .014, .372, GL, 0)
            B(cx - .18, sy * .2645, .493, .085, .003, .010, CR, 0)
            # dikey tutamak: yuvarlak çubuk, krom çizgi, iki bağlantı
            with at(cx, sy * .272, .220):
                LA([(.008, 0), (.008, .17)], GL, seg=8)
            B(cx, sy * .2805, .250, .004, .003, .110, CR, 0)
            for dz in (-.062, .062): B(cx, sy * .262, .305 + dz - .007, .016, .022, .014, GL, 0)
    # yan yüzler
    for sx in (-1, 1):
        B(sx * .923, 0, .125, .014, .36, .36, WW, .006)
        B(sx * .926, 0, .497, .012, .42, .012, GL, 0); B(sx * .926, 0, .101, .012, .42, .012, GL, 0)
        B(sx * .9285, -.12, .499, .003, .075, .009, CR, 0)

    # ---------- tank altlığı (çerçeve) ----------
    B(0, -.262, .598, 1.87, .036, .104, WM, 0); B(0, .262, .598, 1.87, .036, .104, WM, 0)
    for sx in (-1, 1): B(sx * .9175, 0, .598, .035, .488, .104, WM, 0)
    for sy in (-1, 1): B(0, sy * .279, .692, 1.87, .008, .012, GL, 0)
    for sx in (-1, 1): B(sx * .934, 0, .692, .008, .48, .012, GL, 0)
    for sx in (-1, 1): B(sx * .50, -.2835, .694, .10, .003, .010, CR, 0)

    # ---------- su: derinliğe göre koyulaşan katman duvarı (iki yüzü de var) ----------
    WY, WT = .012, .024
    bands = [(1.250, 1.402, 'plastic:teal'), (1.060, 1.250, 'plastic:#3e76b5'), (.880, 1.060, 'plastic:#1b4c96'), (.700, .880, 'plastic:navy')]
    for z0, z1, m in bands: B(0, WY, z0, 1.79, WT, z1 - z0, m, 0)
    # duvardaki ışık huzmeleri: her katmanda bir ton açık, iki yüzde ayrı
    def shaft(x, zt, zb, wid, lean, side, col_top, col_mid, col_low):
        # side=-1 ön yüz (-y), +1 arka yüz (+y)
        yy = WY + side * (WT / 2 + .0015)
        toward = Vector((0, side, 0))
        segs = [(zt, zt - (zt - zb) * .38, col_top), (zt - (zt - zb) * .38, zt - (zt - zb) * .72, col_mid), (zt - (zt - zb) * .72, zb, col_low)]
        for za, zb2, m in segs:
            ta, tb = (zt - za) / (zt - zb), (zt - zb2) / (zt - zb)
            xa, xb = x + lean * ta, x + lean * tb
            wa, wb = wid * (1 - .55 * ta), wid * (1 - .55 * tb)
            vv = [(xa - wa / 2, yy, za), (xa + wa / 2, yy, za), (xb + wb / 2, yy, zb2), (xb - wb / 2, yy, zb2)]
            raw(vv, {m: [(0, 1, 2, 3)]}, toward=toward, ang=35, sm=True)
    for side in (-1, 1):
        shaft(-.16, 1.385, .88, .075, .10, side, 'mirror:#bfe8ff', 'plastic:teal', 'plastic:#3e76b5')
        shaft(.44, 1.38, .90, .060, -.09, side, 'mirror:#bfe8ff', 'plastic:teal', 'plastic:#1b4c96')
    # su yüzeyi: dalgalı, açık/koyu mavi parçalı ince tabaka
    snx, sny = 12, 5; sx0, sx1, sy0, sy1 = -.892, .892, -.230, .230
    def surf_h(x, y):
        return 1.416 + .011 * sin(x * 4.2 + y * 2.6) + .006 * sin(x * 9.5 - y * 8.0 + 1.1)
    wv = []
    for j in range(sny + 1):
        for i in range(snx + 1):
            x = sx0 + (sx1 - sx0) * i / snx; y = sy0 + (sy1 - sy0) * j / sny
            wv.append((x, y, surf_h(x, y)))
    wi = lambda i, j: j * (snx + 1) + i
    wg = {'plastic:teal': [], 'plastic:#3e76b5': [], 'mirror:#bfe8ff': [], 'plastic:#1b4c96': []}
    for j in range(sny):
        for i in range(snx):
            q = (wi(i, j), wi(i + 1, j), wi(i + 1, j + 1), wi(i, j + 1))
            h = sum(wv[k][2] for k in q) / 4
            if h > 1.428 and (i * 3 + j * 5) % 5 == 0: c = 'mirror:#bfe8ff'
            elif h < 1.412: c = 'plastic:#3e76b5'
            else: c = 'plastic:teal'
            wg[c].append(q)
    edge = [wi(i, 0) for i in range(snx)] + [wi(snx, j) for j in range(sny)] + [wi(i, sny) for i in range(snx, 0, -1)] + [wi(0, j) for j in range(sny, 0, -1)]
    wb = 1.398; bot = []
    for a in edge:
        x, y, _ = wv[a]; bot.append(len(wv)); wv.append((x, y, wb))
    cb = len(wv); wv.append((0, 0, wb))
    for k, a in enumerate(edge):
        b = edge[(k + 1) % len(edge)]; ba, bb = bot[k], bot[(k + 1) % len(edge)]
        wg['plastic:teal'].append((a, b, bb, ba))
        wg['plastic:#1b4c96'].append((ba, bb, cb))
    raw(wv, wg, center=lambda q: Vector((q.x, q.y, .9)), ang=55, sm=True)

    # ---------- kum: dalgalı zemin, açık/koyu kum tepeleri, çakıl ----------
    nx, ny = 12, 5; x0, x1, y0, y1 = -.895, .895, -.225, .225
    sv = []
    for j in range(ny + 1):
        for i in range(nx + 1):
            x = x0 + (x1 - x0) * i / nx; y = y0 + (y1 - y0) * j / ny
            sv.append((x, y, sand_h(x, y)))
    si = lambda i, j: j * (nx + 1) + i
    sf = [(si(i, j), si(i + 1, j), si(i + 1, j + 1), si(i, j + 1)) for j in range(ny) for i in range(nx)]
    edge = [si(i, 0) for i in range(nx)] + [si(nx, j) for j in range(ny)] + [si(i, ny) for i in range(nx, 0, -1)] + [si(0, j) for j in range(ny, 0, -1)]
    zb = .70; bot = []
    for a in edge:
        x, y, _ = sv[a]; bot.append(len(sv)); sv.append((x, y, zb))
    cb = len(sv); sv.append((0, 0, zb))
    for k, a in enumerate(edge):
        b = edge[(k + 1) % len(edge)]; ba, bb = bot[k], bot[(k + 1) % len(edge)]
        sf.append((a, b, bb, ba)); sf.append((ba, bb, cb))
    solid(sv, sf, BEIGE, ang=55)

    def mound(cx, cy, rx, ry, h, m, seg=8, zoff=0):
        z0 = sand_h(cx, cy) + zoff
        v = []
        rings = [(1.0, -.02), (.64, .52), (.26, .9)]
        for rr, zz in rings:
            for k in range(seg):
                a = k * tau / seg
                v.append((cx + cos(a) * rx * rr, cy + sin(a) * ry * rr, z0 + h * zz))
        v.append((cx, cy, z0 + h))
        botc = len(v); v.append((cx, cy, z0 - .03))
        f = []
        for r in range(2):
            for k in range(seg):
                a = r * seg + k; b = r * seg + (k + 1) % seg; c = (r + 1) * seg + (k + 1) % seg; d = (r + 1) * seg + k
                f.append((a, b, c, d))
        for k in range(seg):
            f.append((2 * seg + k, 2 * seg + (k + 1) % seg, 3 * seg))
            f.append((2 * seg + k, 2 * seg + (k + 1) % seg, botc))
        solid(v, f, m, ang=55)

    mound(-.16, -.09, .23, .135, .012, DARK)
    mound(.36, .09, .19, .115, .010, DARK)
    mound(-.35, .15, .16, .095, .010, DARK)
    mound(.60, -.12, .15, .09, .011, DARK)
    mound(-.62, .12, .12, .08, .010, DARK)
    # çakıl yatakları: koyu, ince kum adaları
    mound(-.72, -.155, .115, .07, .009, SLAB, seg=7, zoff=-.003)
    mound(.50, -.17, .10, .06, .008, SLAB, seg=7, zoff=-.003)
    mound(.12, .165, .09, .055, .008, GRAY, seg=7, zoff=-.003)

    def pebble(x, y, r, h, m, seed=1, sides=5, zb=None):
        R = random.Random(seed)
        zz = (sand_h(x, y) - .006) if zb is None else zb
        v = []; a0 = R.uniform(0, tau)
        for k in range(sides):
            a = a0 + k * tau / sides; rr = r * (.78 + .34 * R.random())
            v.append((x + rr * cos(a), y + rr * .82 * sin(a), zz))
        for k in range(sides):
            a = a0 + (k + .5) * tau / sides; rr = r * (.52 + .25 * R.random())
            v.append((x + rr * cos(a) * .9 + (R.random() - .5) * r * .2, y + rr * .8 * sin(a) + (R.random() - .5) * r * .2, zz + h * (.75 + .3 * R.random())))
        f = [(k, (k + 1) % sides, sides + (k + 1) % sides, sides + k) for k in range(sides)]
        f.append(tuple(range(sides - 1, -1, -1))); f.append(tuple(range(sides, sides * 2)))
        put(mesh(v, f), m, 0, 1, 25, False)

    pebs = [(-.80, -.16, .032, .018, SLAB), (-.73, -.13, .022, .013, GRAY), (-.64, -.17, .026, .015, CREAM), (-.50, -.19, .025, .014, DARK),
            (-.30, -.17, .020, .012, SLAB), (-.20, -.19, .016, .010, CREAM), (.04, -.185, .026, .014, SLAB), (.13, -.155, .018, .011, CREAM),
            (.24, -.19, .024, .013, GRAY), (.44, -.17, .028, .015, SLAB), (.58, -.19, .020, .012, CREAM), (.82, -.15, .026, .014, GRAY),
            (-.78, .15, .026, .015, CREAM), (-.65, .18, .020, .012, GRAY), (-.44, .178, .026, .014, SLAB), (-.16, .185, .022, .013, SLAB),
            (.08, .17, .028, .015, CREAM), (.32, .18, .020, .012, GRAY), (.60, .165, .026, .014, SLAB), (.80, .18, .022, .012, DARK),
            (-.15, -.21, .018, .010, DARK), (.36, -.205, .016, .009, SLAB), (.67, -.17, .015, .009, DARK), (-.60, -.20, .016, .009, GRAY)]
    for i, (x, y, r, h, m) in enumerate(pebs): pebble(x, y, r, h, m, seed=i + 3)

    # ---------- kayalar: köşeli, yosun tutmuş ----------
    def rock(x, y, rx, ry, H, m, seed=1, yaw=0):
        R = random.Random(seed); z0 = sand_h(x, y) - .032; ns = 6
        v = [(x, y, z0)]
        for F, HH in ((.80, .30), (1.0, .58), (.64, .84)):
            for k in range(ns):
                a = k * tau / ns + yaw + (R.random() - .5) * .25
                rr = F * (.84 + .30 * R.random())
                v.append((x + cos(a) * rx * rr, y + sin(a) * ry * rr, z0 + H * HH * (.92 + .14 * R.random())))
        top = len(v); v.append((x + (R.random() - .5) * rx * .2, y + (R.random() - .5) * ry * .2, z0 + H))
        f = []
        for k in range(ns): f.append((0, 1 + (k + 1) % ns, 1 + k))
        for r in range(2):
            for k in range(ns):
                a = 1 + r * ns + k; b = 1 + r * ns + (k + 1) % ns; c = 1 + (r + 1) * ns + (k + 1) % ns; d = 1 + (r + 1) * ns + k
                f.append((a, b, c, d))
        for k in range(ns): f.append((1 + 2 * ns + k, 1 + 2 * ns + (k + 1) % ns, top))
        put(mesh(v, f), m, 0, 1, 22, False)

    rock(-.58, -.12, .075, .065, .112, GRAY, 1, .3); pebble(-.595, -.115, .040, .012, 'plastic:dgreen', 9, 5, sand_h(-.58, -.12) + .094)
    rock(-.47, -.075, .045, .040, .068, DARK, 2, .9)
    rock(-.52, .125, .070, .060, .100, SLAB, 3, .5); pebble(-.535, .12, .034, .010, 'plastic:dgreen', 12, 5, sand_h(-.52, .125) + .082)
    rock(-.40, .155, .040, .035, .055, GRAY, 4, 1.1)
    rock(.23, .165, .050, .045, .070, DARK, 5, .2)

    # ---------- yosunlar: kıvrımlı, yapraklı şeritler ----------
    def ribbon(x, y, h, w, m, phase=0, sway=.075, dsway=.024, twist=.6, nodes=3, segs=4, thick=.004, lean=0):
        z0 = sand_h(x, y) - .016
        v = []
        for k in range(segs + 1):
            t = k / segs
            cz = z0 + h * t
            cx = x + lean * t + sway * (t ** 1.1) * sin(phase + t * 4.0)
            cy = y + dsway * (t ** .85) * sin(phase * 1.7 + t * 4.6)
            ws = (sin(pi * (.03 + .94 * t)) ** .58) * (.68 + .32 * sin(t * nodes * pi * 2 + phase * 2))
            hw = max(.0015, w * ws * (1 - .35 * t))
            a = twist * t + phase * .3
            dx, dy = cos(a) * hw, sin(a) * hw
            ex, ey = -sin(a) * thick / 2, cos(a) * thick / 2
            v += [(cx - dx - ex, cy - dy - ey, cz), (cx + dx - ex, cy + dy - ey, cz), (cx + dx + ex, cy + dy + ey, cz), (cx - dx + ex, cy - dy + ey, cz)]
        f = []
        for k in range(segs):
            a0 = k * 4; b0 = (k + 1) * 4
            for q in range(4): f.append((a0 + q, a0 + (q + 1) % 4, b0 + (q + 1) % 4, b0 + q))
        f.append((3, 2, 1, 0)); f.append(tuple(range(segs * 4, segs * 4 + 4)))
        put(mesh(v, f), m, 0, 1, 60, True)

    G1, G2, G3 = 'plastic:leaf', 'plastic:green', 'plastic:dgreen'
    # ön sol uzun yosun
    ribbon(-.80, -.06, .48, .030, G3, 0.0, .085, .024, .7, 3, 5); ribbon(-.765, -.08, .35, .026, G1, 1.4, .09, .02, .6, 3, 4); ribbon(-.83, -.04, .27, .022, G2, 2.6, .07, .018, .5, 2, 4)
    # ön sağ uzun yosun
    ribbon(.80, -.06, .46, .030, G2, .8, .085, .024, .7, 3, 5); ribbon(.762, -.08, .32, .026, G1, 2.0, .085, .02, .6, 3, 4); ribbon(.838, -.035, .24, .022, G3, 3.0, .06, .018, .5, 2, 4)
    # arka sol
    ribbon(-.76, .12, .45, .029, G2, .5, .085, .024, .7, 3, 5); ribbon(-.722, .135, .33, .025, G1, 1.8, .085, .02, .6, 3, 4); ribbon(-.80, .105, .25, .021, G3, 2.8, .06, .018, .5, 2, 4)
    # arka sağ
    ribbon(.76, .125, .43, .028, G3, 1.1, .085, .024, .7, 3, 5); ribbon(.72, .135, .31, .024, G2, 2.3, .085, .02, .6, 3, 4); ribbon(.80, .11, .24, .021, G1, 3.1, .06, .018, .5, 2, 4)
    # kısa yapraklı çalılar
    for (bx, by, sd) in ((-.67, -.18, 0), (.34, -.06, 1), (-.62, .065, 2), (.17, .10, 3)):
        R = random.Random(40 + sd)
        for k in range(3):
            ribbon(bx + (k - 1) * .035, by + (R.random() - .5) * .03, .12 + .05 * k, .034 - .006 * k, (G1, G2, G3)[(k + sd) % 3], sd + k * 1.3, .04, .014, .65, 2, 3, .0035)

    # ---------- mercanlar ----------
    def limb(pts, r0, r1, m, sides=5, ang=70):
        P_ = [Vector(p) for p in pts]; v = []; n = len(P_)
        for i, p in enumerate(P_):
            t = i / (n - 1)
            tg = (P_[1] - P_[0]) if i == 0 else (P_[-1] - P_[-2]) if i == n - 1 else (P_[i + 1] - P_[i - 1])
            tg.normalize()
            ref = Vector((0, 0, 1)) if abs(tg.z) < .92 else Vector((0, 1, 0))
            u = tg.cross(ref)
            if u.length < 1e-5: u = Vector((1, 0, 0))
            u.normalize(); w = u.cross(tg).normalized()
            r = r0 + (r1 - r0) * t
            for k in range(sides):
                a = k * tau / sides; v.append(tuple(p + (u * cos(a) + w * sin(a)) * r))
        f = []
        for i in range(n - 1):
            for k in range(sides):
                a = i * sides + k; b = i * sides + (k + 1) % sides; c = (i + 1) * sides + (k + 1) % sides; d = (i + 1) * sides + k
                f.append((a, b, c, d))
        f.append(tuple(range(sides - 1, -1, -1))); f.append(tuple(range((n - 1) * sides, n * sides)))
        solid(v, f, m, ang=ang)

    def branchcoral(x, y, m, s=1.0, yaw=0, small=False):
        with at(x, y, sand_h(x, y) - .02, yaw, s_=s):
            limb([(0, 0, 0), (.008, .004, .10), (.012, -.004, .20), (.004, .01, .285)], .026, .014, m)
            br = [([(.006, 0, .075), (-.045, .01, .17), (-.07, 0, .27)], .017, .008),
                  ([(.01, 0, .11), (.055, -.008, .19), (.085, .005, .30)], .016, .0075),
                  ([(.012, 0, .14), (.015, .045, .22), (.0, .06, .335)], .014, .007),
                  ([(.008, 0, .095), (-.02, -.045, .17), (-.05, -.06, .235)], .013, .0065)]
            if not small:
                br += [([(.06, -.006, .20), (.075, -.03, .255), (.10, -.035, .29)], .009, .005),
                       ([(-.04, .008, .16), (-.07, .02, .21), (-.10, .03, .235)], .008, .0045)]
            for pts, r0, r1 in br: limb(pts, r0, r1, m)

    def tubecoral(x, y, m, s=1.0, seed=1, n=4):
        R = random.Random(seed)
        with at(x, y, sand_h(x, y) - .012, 0, s_=s):
            for k in range(n):
                a = k * tau / n + R.uniform(-.3, .3); rr = .036 * R.uniform(.6, 1.0) if k else 0
                ox, oy = rr * cos(a), rr * sin(a)
                hh = R.uniform(.075, .14) * (1.3 if k == 0 else 1)
                limb([(ox * .35, oy * .35, -.01), (ox * .7, oy * .7, hh * .5), (ox, oy, hh)], .018, .024, m, sides=6)

    branchcoral(-.36, -.085, 'plastic:pink', .92, 20)
    branchcoral(-.27, .12, 'plastic:orange', .86, -35)
    tubecoral(.40, -.075, 'plastic:orange', .95, 7, 4)
    tubecoral(.44, .13, 'plastic:purple', .95, 11, 4)
    branchcoral(-.66, .05, 'plastic:pink', .48, 70, True)

    # ---------- süsler: önde açık sandık, arkada paslı çapa ----------
    def chest(x, y, yaw):
        with at(x, y, sand_h(x, y) - .010, yaw, 0, 5):
            B(0, 0, 0, .17, .105, .075, WW, .006)
            B(0, 0, .075, .152, .088, .004, 'plastic:#1a1410', 0)
            for sx in (-1, 1): B(sx * .045, -.0545, -.004, .016, .010, .082, GL, 0)
            # altın kilit plakası ve krom parıltı
            with at(0, -.061, .034): EXT([(-.019, -.022), (.019, -.022), (.022, 0), (.012, .022), (-.012, .022), (-.022, 0)], .008, GL, 0, 'y')
            B(-.004, -.0645, .024, .004, .004, .016, 'plastic:#3a2a10', 0)
            B(-.008, -.0645, .047, .018, .003, .006, CR, 0)
            # açık kapak: yarım silindir, arka kenardan yukarı devrilmiş
            prof = [(0, 0), (-.006, .024), (-.026, .042), (-.052, .05), (-.078, .042), (-.098, .024), (-.104, 0)]
            with at(0, .052, .072, 0, -68):
                EXT(prof, .17, WW, 0, 'x')
                B(0, -.108, -.004, .172, .012, .012, GL, 0)
                B(-.045, -.111, .001, .055, .003, .006, CR, 0)
            # içeride altınlar
            coin(-.045, -.01, .082, 16, 20); coin(.01, .015, .085, -12, 50, 'plastic:yellow'); coin(.045, -.015, .082, 22, -30)
            coin(.04, -.025, .094, 8, 15, 'plastic:yellow', .011)
        # öne dökülmüş birkaç altın
        coin(-.01, -.205, sand_h(-.01, -.205) - .003, 4, 25, r=.012, m=GL)
        coin(.015, -.220, sand_h(.015, -.220) - .002, 8, -40, r=.011, m='plastic:yellow')
        coin(-.065, -.198, sand_h(-.065, -.198) - .002, 3, 60, r=.012, m=GL)

    def ring_torus(x, y, z, R, r, m, seg=8, sides=4):
        """Öne bakan küçük halka (x-z düzlemi): çapa gözü."""
        v = []
        for i in range(seg):
            a = i * tau / seg; ca, sa = cos(a), sin(a)
            for j in range(sides):
                b = j * tau / sides
                v.append((x + ca * (R + r * cos(b)), y + r * sin(b), z + sa * (R + r * cos(b))))
        f = []
        for i in range(seg):
            for j in range(sides):
                a = i * sides + j; b = i * sides + (j + 1) % sides; c = ((i + 1) % seg) * sides + (j + 1) % sides; d = ((i + 1) % seg) * sides + j
                f.append((a, b, c, d))
        solid(v, f, m, ang=60)

    def anchor(x, y, yaw):
        M = 'rust'
        with at(x, y, sand_h(x, y) - .020, yaw, 0, 18, .93):
            limb([(0, 0, 0), (.004, 0, .15), (0, 0, .31)], .019, .014, M)
            limb([(-.095, 0, .262), (0, 0, .270), (.095, 0, .262)], .013, .012, M)
            limb([(-.105, 0, .155), (-.098, 0, .065), (-.058, 0, .005), (0, 0, -.018)], .016, .011, M)
            limb([(.105, 0, .155), (.098, 0, .065), (.058, 0, .005), (0, 0, -.018)], .016, .011, M)
            for sx in (-1, 1):
                with at(sx * .105, 0, .165): EXT([(-.028, -.018), (.038, -.014), (.004, .072)], .026, M, 0, 'y')
            ring_torus(0, 0, .335, .030, .009, STL)
            B(.012, -.019, .11, .004, .004, .10, CR, 0)

    chest(-.11, -.145, -14)
    anchor(-.49, .14, 18)

    # ---------- balıklar: 4 tür, ön/orta/arka derinlikte ----------
    def draw_fish(x, y, z, rz, ry, L, Hb, Tb, sp):
        body, belly, stripe, fin = sp['body'], sp.get('belly'), sp.get('stripe'), sp['fin']
        prof = sp['prof']; NS = 8
        with at(x, y, z, rz, sp.get('rx', 0), ry):
            v = []
            for t, kh, kw in prof:
                for k in range(NS):
                    a = k * tau / NS
                    v.append((t * L, kw * Tb * cos(a), kh * Hb * sin(a)))
            tipn = len(v); v.append((prof[-1][0] * L + .04 * L, 0, sp.get('nosez', 0) * Hb))
            tipt = len(v); v.append((prof[0][0] * L - .035 * L, 0, sp.get('tailz', 0) * Hb))
            g = {body: []}
            if belly: g.setdefault(belly, [])
            if stripe: g.setdefault(stripe, [])
            stripes = sp.get('stripes', ()); bks = sp.get('belly_ks', (5, 6))
            for s in range(len(prof) - 1):
                for k in range(NS):
                    if s in stripes and stripe: col = stripe
                    elif k in bks and belly: col = belly
                    else: col = body
                    g[col].append((s * NS + k, s * NS + (k + 1) % NS, (s + 1) * NS + (k + 1) % NS, (s + 1) * NS + k))
            last = (len(prof) - 1) * NS
            for k in range(NS):
                g[body].append((last + k, last + (k + 1) % NS, tipn))
                g[body].append((k, (k + 1) % NS, tipt))
            raw(v, g, center=lambda q: Vector((q.x, 0, 0)), ang=55, sm=True)

            def finpoly(pts, thick, m):
                EXT([(a * L, b * Hb) for a, b in pts], thick, m, 0, 'y')

            finpoly(sp['tail'], .005, fin)
            finpoly(sp['dorsal'], .005, fin)
            finpoly(sp['anal'], .004, fin)
            # göğüs yüzgeçleri: iki yanda ince üçgen
            def kw_at(xf):
                for i in range(len(prof) - 1):
                    if prof[i][0] <= xf <= prof[i + 1][0]:
                        u = (xf - prof[i][0]) / (prof[i + 1][0] - prof[i][0])
                        return prof[i][2] + (prof[i + 1][2] - prof[i][2]) * u
                return prof[0][2] if xf < prof[0][0] else prof[-1][2]
            pec_x, pec_z = sp['pec']
            pxs = (pec_x * L, pec_z * Hb); ys = max(.002, kw_at(pec_x) * Tb - .0005)
            for sd in (-1, 1):
                with at(pxs[0], sd * ys, pxs[1]):
                    EXT([(0, 0), (-.19 * L, -.02 * Hb), (-.10 * L, -.22 * Hb), (-.02 * L, -.06 * Hb)], .0035, fin, 0, 'y')
            # gözler: siyah eşkenar dörtgen, iki yanda
            ex, ez = sp['eye']; erx = max(.0042, .062 * L); erz = erx * 1.12
            eys = max(.0015, kw_at(ex) * Tb - .0005)
            for sd in (-1, 1):
                with at(ex * L, sd * eys, ez * Hb):
                    EXT([(-erx, 0), (0, erz), (erx, 0), (0, -erz)], .004, BK, 0, 'y')

    CLOWN = dict(body='plastic:orange', stripe='plastic:white', stripes=(1, 3), fin='plastic:yellow',
        prof=[(-.50, .10, .10), (-.34, .42, .34), (-.14, .64, .52), (.12, .62, .50), (.34, .44, .36), (.50, .12, .10)],
        tail=[(-.44, .15), (-.88, .80), (-.72, .05), (-.88, -.78), (-.44, -.15)],
        dorsal=[(-.32, .45), (-.24, .86), (-.04, 1.02), (.14, .82), (.26, .48), (.12, .28), (-.22, .28)],
        anal=[(-.30, -.45), (-.22, -.86), (-.04, -.98), (.10, -.78), (.18, -.42), (.04, -.25), (-.22, -.25)],
        pec=(.10, -.05), eye=(.33, .14))
    TANG = dict(body='plastic:yellow', belly='plastic:cream', fin='plastic:yellow',
        prof=[(-.50, .12, .10), (-.36, .50, .42), (-.14, .72, .58), (.10, .70, .56), (.32, .46, .38), (.50, .10, .12)],
        tail=[(-.46, .14), (-.78, .62), (-.66, .02), (-.78, -.60), (-.46, -.14)],
        dorsal=[(-.34, .44), (-.38, .95), (-.26, 1.38), (-.06, 1.22), (.12, .96), (.26, .68), (.32, .42), (.14, .26), (-.24, .26)],
        anal=[(-.30, -.44), (-.34, -.92), (-.22, -1.26), (-.04, -1.10), (.10, -.82), (.20, -.50), (.08, -.26), (-.20, -.26)],
        pec=(.08, -.10), eye=(.30, .12))
    ANGEL = dict(body='plastic:white', stripe='plastic:char', stripes=(1, 3), fin='plastic:yellow',
        prof=[(-.50, .10, .10), (-.34, .38, .40), (-.12, .66, .62), (.10, .72, .60), (.30, .50, .40), (.50, .12, .10)],
        tail=[(-.44, .16), (-.80, .72), (-.66, .02), (-.80, -.72), (-.44, -.16)],
        dorsal=[(.16, .50), (.02, 1.02), (-.34, 1.55), (-.68, 1.82), (-.42, 1.00), (-.22, .55), (-.05, .30), (.10, .32)],
        anal=[(-.10, -.52), (-.28, -1.00), (-.52, -1.52), (-.64, -1.62), (-.42, -.86), (-.20, -.48), (-.02, -.30)],
        pec=(.06, -.08), eye=(.30, .14))
    BETTA = dict(body='plastic:purple', fin='plastic:pink',
        prof=[(-.50, .12, .10), (-.32, .40, .34), (-.10, .60, .50), (.12, .58, .50), (.32, .44, .38), (.50, .14, .12)],
        tail=[(-.43, .14), (-.72, .70), (-1.02, .98), (-1.16, .56), (-1.12, .0), (-1.16, -.56), (-1.02, -.98), (-.72, -.70), (-.43, -.14)],
        dorsal=[(.10, .50), (.04, 1.00), (-.22, 1.45), (-.58, 1.62), (-.46, 1.00), (-.18, .62), (-.08, .34), (-.20, .26)],
        anal=[(-.06, -.50), (-.12, -.95), (-.38, -1.42), (-.66, -1.50), (-.42, -.82), (-.16, -.46), (-.04, -.28)],
        pec=(.08, -.06), eye=(.32, .12))

    # ön yüz
    draw_fish(-.40, -.155, 1.10, 0, -8, .106, .045, .024, CLOWN)
    draw_fish(.07, -.115, 1.03, 180, -10, .098, .064, .015, ANGEL)
    draw_fish(.55, -.155, 1.14, 180, 6, .102, .057, .020, TANG)
    draw_fish(.30, -.075, 1.27, 0, 10, .080, .037, .015, BETTA)
    # arka yüz
    draw_fish(-.36, .155, 1.15, 180, -8, .100, .042, .023, BETTA)
    draw_fish(.10, .165, .93, 0, 4, .084, .036, .020, CLOWN)
    draw_fish(.56, .155, 1.10, 180, -4, .084, .047, .016, TANG)

    # ışık huzmesi (cam parçası; oyunun ince cam kenarlarıyla uyumlu)
    for (x, y, sd) in ((.28, -.045, -1), (-.10, .075, 1)):
        toward = Vector((0, sd, 0)); yy = y + sd * .001
        vv = [(x - .030, yy, 1.40), (x + .026, yy, 1.40), (x + .055, yy, .93), (x + .030, yy, .93)]
        raw(vv, {'glass': [(0, 1, 2, 3)]}, toward=toward)

    # ---------- kapak ve altındaki lamba ----------
    B(0, 0, 1.525, 1.88, .58, .060, WM, .016)
    for sy in (-1, 1): B(0, sy * .291, 1.530, 1.88, .010, .014, GL, 0)
    for sx in (-1, 1): B(sx * .941, 0, 1.530, .010, .58, .014, GL, 0)
    for sx in (-1, 1): B(sx * .52, -.2965, 1.532, .11, .003, .010, CR, 0)
    # üst panel ve altın çerçeve
    B(0, 0, 1.585, 1.69, .40, .007, WW, 0)
    for sy in (-1, 1): B(0, sy * .188, 1.592, 1.68, .012, .006, GL, 0)
    for sx in (-1, 1): B(sx * .835, 0, 1.592, .012, .376, .006, GL, 0)
    B(-.62, -.1945, 1.592, .10, .003, .006, CR, 0); B(.62, .1945, 1.592, .10, .003, .006, CR, 0)
    with at(0, 0, 1.592, 0): EXT([(-.09, 0), (0, .05), (.09, 0), (0, -.05)], .008, GL, 0, 'z')
    # kapağın altındaki lambalar: metal yuva + sıcak ışık borusu + altın başlık
    for sy in (-1, 1):
        B(0, sy * .18, 1.500, 1.74, .058, .020, STL, 0)
        B(0, sy * .18, 1.472, 1.64, .044, .026, 'glow:#ffe2a0@2', 0)
        for sx in (-1, 1):
            B(sx * .84, sy * .18, 1.466, .040, .052, .036, GL, 0)
            B(sx * .842, sy * .2065, 1.472, .020, .003, .014, CR, 0)
    # cam kenarlar, yüzen balıklar ve kabarcıklar oyunda Shapes.Aquarium içinde eklenir (#1208)

@item(3,yaw=30,pitch=16)
def goldenlion():
    plinth(.8,1.2,.6); m=GL
    with at(0,.05,.6):
        blob(0,.18,.34,(.24,.34,.32),m); blob(0,-.12,.52,(.21,.22,.36),m); [blob(s*.2,.3,.18,(.12,.22,.18),m) for s in(-1,1)]
        for s in(-1,1): TU([(s*.15,-.22,.5),(s*.16,-.30,.25),(s*.16,-.31,.05)],.068,m,smooth=True); blob(s*.16,-.37,.04,(.08,.12,.05),m); blob(s*.24,.02,.04,(.08,.17,.05),m)
        for ring_,(rr,z,y) in enumerate(((.27,.92,-.15),(.22,.94,-.24))): [blob(rr*cos(a)*.95,y+.02*sin(a*3),z+rr*sin(a),(.085,.09,.085),m,14) for a in [k*tau/14 for k in range(14)]]
        blob(0,-.12,.90,(.25,.2,.27),m); blob(0,-.29,.95,(.16,.16,.17),m); blob(0,-.42,.90,(.09,.08,.07),m); blob(0,-.485,.925,(.035,.025,.024),'plastic:#5a3a10'); [ (S(s*.07,-.425,.995,.02,'plastic:black'),blob(s*.17,-.2,1.13,(.055,.04,.06),m)) for s in(-1,1)]; TU([(-.05,-.49,.875),(0,-.497,.865),(.05,-.49,.875)],.006,'plastic:#5a3a10'); TU([(0,.48,.12),(.2,.62,.1),(.34,.5,.12),(.36,.3,.1)],.03,m,smooth=True); blob(.36,.25,.1,(.055,.09,.055),m)
@item(3)
def flowertower():
    LA(spl([(.001,0),(.28,0),(.28,.05),(.1,.1),(.09,.4),(.26,.7),(.28,.78),(.24,.78)]),'marble:cream'); T(0,0,.76,.275,.014,GL); T(0,0,.1,.1,.014,GL); R=random.Random(9)
    for i in range(330):
        ph=math.acos(1-1.55*R.random()); a=R.uniform(0,tau); r=.43; x,y,z=r*sin(ph)*cos(a),r*sin(ph)*sin(a),1.08+r*1.05*cos(ph); c=R.choice(('#de8199','red','white','yellow','pink','#f0b0c0')); 
        with at(x,y,z,math.degrees(a),0,math.degrees(ph)): S(0,0,.0,.045,'plastic:'+c,(1,1,.75),12); T(0,0,.018,.026,.012,'plastic:'+c,seg=12); S(0,0,.034,.012,'plastic:yellow',seg=8)
    [TU([(0,0,.78),(.3*cos(a),.3*sin(a),1.0+.1*sin(a*5)),(.6*cos(a),.6*sin(a),.95+.3*sin(a*3))],.018,'plastic:green',smooth=True) for a in [k*tau/12 for k in range(12)]]; S(0,0,1.05,.38,'plastic:dgreen')
@item(3,pitch=12)
def crystalcurtain():
    TU([(-.95,0,2.0),(.95,0,2.0)],.024,GL); [S(s*.98,0,2.0,.05,GL) for s in(-1,1)]; [ (LA([(r,max(0,h)) for r,h in spl([(.001,0),(.17,0),(.17,.02),(.03,.05),(.022,.1),(.022,2.0)])],GL,s*.95,0)) for s in(-1,1)]
    # 26 sıra, sıra başına 8-11 iri kristal: piyanonun sınırının altında kalsın (#982)
    for i in range(26):
        x=-.9+i*.072; n=int(8+3*abs(cos((i/25-.5)*pi*2)))
        for k in range(n): z=1.95-k*.115; c='glow:#fff2d0@.8' if (i+k)%5==0 else 'mirror:#dfe6ee' if (i*k)%3 else 'mirror:#f0cfa0'; LA([(.001,-.042),(.026,0),(.001,.042)],c,x,0,z,6,10)
@item(3)
def marblebust():
    plinth(.52,.52,1.05); m='marble:#efe9dc'
    with at(0,0,1.05): LA(spl([(.12,0),(.13,.03),(.07,.06),(.06,.1)]),m); blob(0,.0,.25,(.27,.15,.17),m); [blob(s*.2,0,.24,(.12,.12,.12),m) for s in(-1,1)]; TU([(0,0,.32),(0,-.01,.5)],.062,m); blob(0,-.01,.62,(.115,.135,.165),m); blob(0,.02,.70,(.128,.145,.115),m); [blob(.1*cos(a),.01+.115*sin(a),.735+.02*sin(a*4),(.045,.045,.04),m,14) for a in [k*tau/12 for k in range(12)]]; blob(0,-.145,.61,(.02,.035,.04),m); [ (blob(s*.045,-.115,.645,(.028,.02,.012),m),blob(s*.118,0,.61,(.018,.03,.04),m)) for s in(-1,1)]; blob(0,-.125,.55,(.04,.022,.012),m); blob(0,-.115,.50,(.045,.035,.03),m); [TU([(s*.02,-.14,.34),(s*.09,-.15,.28),(s*.05,-.16,.12)],.022,m,smooth=True) for s in(-1,1)]; EXT([(-.06,.03),(0,0),(.06,.03),(.06,-.03),(0,0),(-.06,-.03)],.03,m,.004,'y') if 0 else None; [EXT([(0,0),(s*.075,.035),(s*.075,-.035)],.035,GL,.006,'y').__setattr__('location',ST[-1]@Vector((0,-.155,.36))) for s in(-1,1)]
    B(0,-.26,.45,.26,.012,.12,GL,.004); X('THE BOSS',0,-.268,.53,.042,'plastic:#5a3a10','f','serif',.001,0)
@item(3)
def grandclock():
    m='wood:mahog'; B(0,0,0,.62,.4,.12,m,.015); B(0,0,.12,.54,.34,.35,m,.012); B(0,.03,.47,.44,.26,.95,m,.01); B(0,0,1.42,.56,.34,.5,m,.014); LA(spl([(.001,.0),(.14,0),(.12,.08),(.03,.12),(.03,.16),(.045,.19),(.001,.22)]),GL,0,0,1.98); TU([(-.29,-.17,1.92),(-.2,-.17,2.02),(0,-.17,1.98),(.2,-.17,2.02),(.29,-.17,1.92)],.035,m,smooth=True)
    B(0,-.105,.55,.32,.012,.78,'plastic:#33201a',.004); TU([(a,-.112,.94+b) for a,b in rrect(.32,.78,.02)],.011,GL,True); TU([(0,-.125,1.3),(.05,-.125,.8)],.006,GL); C(.055,-.13,.74,.065,.014,GL,'y'); [C(s*.09,-.12,.98+s*.06,.022,.16,GL) for s in(-1,1)]
    C(0,-.165,1.67,.215,.02,GL,'y',seg=64); C(0,-.18,1.67,.19,.01,'plastic:cream','y',seg=64); [B(.158*sin(k*pi/6),-.19,1.67+.158*cos(k*pi/6)-.013,.012,.004,.026 if k%3 else .036,'plastic:black',0) for k in range(12)]; TU([(0,-.195,1.67),(.075,-.195,1.735)],.007,'plastic:black'); TU([(0,-.198,1.67),(-.05,-.198,1.80)],.005,'plastic:black'); C(0,-.2,1.67,.014,.01,GL,'y'); [LA(spl([(.03,.0),(.024,.03),(.022,.42),(.03,.45)]),m,s*.25,-.15,1.44) for s in(-1,1)]
@item(3,pitch=8)
def photowall():
    B(0,.05,0,2.0,.08,1.5,'velvet:#8c1420',.01); TU([(a,.0,.75+b) for a,b in rrect(1.98,1.48,.02)],.026,GL,True); X('WINNERS',0,-.0,1.40,.17,GL,'f','ROCKEB',.012,.003); P_=((-.68,.88,.42,.5,0),(-.18,.95,.36,.36,1),(.24,.95,.36,.36,2),(.70,.88,.40,.5,3),(-.7,.33,.36,.36,4),(-.24,.44,.42,.48,5),(.25,.44,.42,.48,2),(.7,.33,.36,.36,0))
    for x,z,w,h,i in P_: B(x,-.012,z-h/2,w,.04,h,(GL,'wood:mahog')[i%2],.012); Q(x,-.036,z,w-.07,h-.07,f'img:win{i}')
    [ (B(x,-.12,1.5,.16,.05,.03,GL,.01),TU([(x,.0,1.5),(x,-.12,1.53)],.008,GL)) for x in(-.6,0,.6)]
# ---- yeni
@item(3)
def bellcart():
    B(0,0,.16,1.1,.6,.06,GL,.02); B(0,0,.22,1.04,.54,.02,'velvet:#8c1420',.006); [ (T(sx*.42,sy*.22,.08,.06,.02,'plastic:black','y'),C(sx*.42,sy*.22,.08,.05,.025,GL,'y')) for sx in(-1,1) for sy in(-1,1)]
    for s in(-1,1): TU([(-.5,s*.26,.2),(-.5,s*.26,1.3),(-.3,s*.2,1.62),(0,s*.08,1.75),(.3,s*.2,1.62),(.5,s*.26,1.3),(.5,s*.26,.2)],.022,GL,smooth=True)
    TU([(-.3,0,1.6),(.3,0,1.6)],.016,GL); S(0,0,1.79,.045,GL)
    def case(x,y,z,w,d,h,c,rz=0):
        with at(x,y,z,rz): B(0,0,0,w,d,h,'leather:'+c,.03,seg=4); [B(sx*w*.28,-d/2-.004,.0,.035,.012,h,'leather:#5b2a17',.003) for sx in(-1,1)]; TU([(-.07,0,h),(-.06,0,h+.05),(.06,0,h+.05),(.07,0,h)],.012,'leather:#5b2a17',smooth=True); [B(sx*w*.28,-d/2-.012,h*.6,.045,.01,.035,GL,.003) for sx in(-1,1)]
    case(-.2,0,.24,.55,.34,.3,'#a8703a'); case(.3,.02,.24,.34,.4,.42,'#0f5f43',6); case(-.2,.0,.59,.46,.3,.22,'#7a1220',-5); C(.3,0,.72,.17,.14,'plastic:pink'); C(.3,0,.86,.18,.03,'plastic:white')
@item(3,pitch=8)
def keyrack():
    B(0,.05,0,1.5,.1,1.2,'wood:mahog',.02); TU([(a,-.01,.6+b) for a,b in rrect(1.44,1.14,.02)],.012,GL,True); X('RECEPTION',0,-.005,1.12,.11,GL,'f','serif',.006,.002); R=random.Random(5)
    for i in range(7):
        for j in range(4):
            with at(-.57+i*.19,-.0,.12+j*.21): B(0,0,0,.165,.03,.18,'plastic:#33201a',.004); C(0,-.02,.145,.008,.02,GL,'y'); (T(0,-.03,.125,.014,.003,GL,'y',16),EXT([(-.022,-.03),(.022,-.03),(.022,.03),(0,.045),(-.022,.03)],.008,'plastic:'+('red' if (i+j)%2 else 'green'),.001,'y').__setattr__('location',ST[-1]@Vector((0,-.03,.07)))) if R.random()<.75 else B(0,-.018,.03,.12,.01,.08,'plastic:white',.001,0)
@item(3,pitch=24)
def borne():
    LA(spl([(.001,.06),(.92,.06),(.94,.1),(.94,.3),(.98,.38),(.9,.46),(.5,.46)]),'velvet:#8c1420',seg=64); C(0,0,0,.86,.1,'wood:mahog'); T(0,0,.12,.945,.014,GL); LA(spl([(.5,.44),(.42,.5),(.32,.98),(.34,1.06),(.24,1.08),(.001,1.08)]),'velvet:#8c1420',seg=64); [S(.37*cos(a),.37*sin(a),z,.02,GL,seg=12) for z,o in((.68,0),(.85,.2)) for a in [k*tau/16+o for k in range(16)]]; [TU([(.52*cos(a),.52*sin(a),.47),(.9*cos(a),.9*sin(a),.455)],.009,GL) for a in [k*tau/8 for k in range(8)]]
    C(0,0,1.08,.18,.03,GL); LA(spl([(.1,1.1),(.17,1.2),(.19,1.36),(.13,1.4)]),'gloss:cream'); T(0,0,1.36,.17,.012,GL); plant(0,0,1.38,14,.55)
@item(3,pitch=16)
def goldpalm():
    LA(spl([(.001,0),(.3,0),(.3,.05),(.22,.1),(.26,.32),(.3,.36),(.24,.36)]),'gloss:black'); T(0,0,.34,.29,.016,GL)
    for k in range(16): z=.34+k*.09; LA([(.075-.0018*k,0),(.092-.002*k,.07),(.07-.0018*k,.085)],GL,.03*sin(k*.25),0,z,20)
    top=(.03*sin(4),0,1.80)
    for k in range(11):
        a=k*tau/11; L=.8+.1*(k%3); pts=[(top[0]+L*t*cos(a),L*t*sin(a),top[2]+.38*sin(t*2.4)-.42*t*t) for t in [i/12 for i in range(13)]]; TU(pts,.013,GL,smooth=True)
        for i in range(2,13):
            p=pts[i]; w=.42*(1-abs(i/12-.42)); [mesh_leaf(p,a,s,w) for s in(-1,1)]
    [S(top[0]+.08*cos(a),.08*sin(a),1.74,.05,'glow:#ffd68a@2.2') for a in [k*tau/5 for k in range(5)]]
def mesh_leaf(p,a,s,w):
    t=(cos(a),sin(a)); n=(-t[1]*s,t[0]*s); v=[p,(p[0]+t[0]*.10,p[1]+t[1]*.10,p[2]),(p[0]+n[0]*w+t[0]*w*.55,p[1]+n[1]*w+t[1]*w*.55,p[2]-w*.35)]; put(mesh(v,[(0,1,2)]),GL,0,1,35,False)
@item(3,pitch=20)
def iceswan():
    B(0,0,0,1.0,.8,.72,'cloth:white',.02); EXT(rrect(.84,.6,.2),.05,'chrome',.012).location.z=.72; R=random.Random(1); [B(R.uniform(-.34,.34),R.uniform(-.22,.22),.765,.05,.05,.045,'mirror:#cfe8f4',.008,R.uniform(0,90)) for _ in range(46)]; m='mirror:#c4e6f5'
    with at(0,0,.79): blob(0,0,.14,(.3,.17,.14),m); TU([(-.22,0,.18),(-.36,0,.32),(-.30,0,.50),(-.20,0,.60),(-.26,0,.70),(-.35,0,.68)],.042,m,smooth=True); blob(-.34,0,.685,(.07,.045,.045),m); LA([(.025,0),(.001,.09)],'plastic:orange',seg=14).matrix_world=ST[-1]@Matrix.Translation((-.39,0,.675))@Matrix.Rotation(rad(-105),4,'Y')
    with at(0,0,.79): [blob(.06+k*.07,s*(.13+.01*k),.24+k*.05,(.17-.015*k,.03,.075),m) for s in(-1,1) for k in range(4)]
    [ (blob(x,y,.79,(.05,.03,.02),'plastic:orange'),) for x,y in((.36,-.18),(.24,-.24),(-.1,-.25))]
@item(3,yaw=32)
def buffet():
    B(0,0,0,2.1,.75,.84,'cloth:white',.02); [B(-.95+k*.19,-.385,.56,.19,.02,.26-.05*(k%2),'velvet:#8c1420',.008) for k in range(11)]; TU([(-1.05,-.395,.83),(1.05,-.395,.83)],.012,GL)
    for k,c in enumerate(('#d9803a','#8a3a22','#5d9a4a')):
        with at(-.68+k*.5,.08,.84): B(0,0,.05,.44,.36,.09,'chrome',.02); B(0,0,.13,.38,.3,.02,'plastic:'+c,.004); R=random.Random(k); [S(R.uniform(-.15,.15),R.uniform(-.11,.11),.15,.034,'plastic:'+c,(1,1,.7),12) for _ in range(22)]; o=LA(spl([(.001,.0),(.18,0),(.18,.03),(.12,.12),(.001,.15)]),'chrome',0,.17,.16,40,38,1.2,1); o.matrix_world=ST[-1]@Matrix.Translation((0,.18,.15))@Matrix.Rotation(rad(-62),4,'X')
    with at(.82,.05,.84): [ (C(0,0,z,r,.015,'chrome'),[S(r*.72*cos(a),r*.72*sin(a),z+.04,.035,'plastic:'+('pink','cream','red','yellow')[int(a*3)%4],seg=12) for a in [q*tau/n for q in range(n)]]) for z,r,n in((.05,.22,11),(.24,.16,8),(.42,.1,5))]; TU([(0,0,0),(0,0,.56)],.01,GL); S(0,0,.57,.02,GL)
    [LA([(.001,0),(.09,0),(.13,.02),(.125,.024),(.001,.008)],'plastic:white',-.75+(k%3)*.004,-.24,.84+k*.012,32) for k in range(8)]; LA(spl([(.05,.0),(.03,.02),(.02,.2),(.03,.24)]),GL,-.18,-.24,.84); C(-.18,-.24,1.08,.012,.14,'plastic:cream'); S(-.18,-.24,1.235,.016,'glow:#ffc860@8',(1,1,1.7))
@item(3,yaw=30,pitch=16)
def revolvingdoor():
    C(0,0,0,1.02,.05,'marble:cream',seg=64); T(0,0,.05,1.0,.014,GL,seg=72); C(0,0,2.0,1.05,.3,'wood:mahog',seg=72); [T(0,0,z,1.055,.018,GL,seg=72) for z in(2.02,2.28)]; TU([(0,0,.05),(0,0,2.0)],.035,GL)
    for a in(25,115,205,295):
        with at(0,0,0,a): TU([(.05,0,.1),(.92,0,.1),(.92,0,1.95),(.05,0,1.95)],.024,GL,True); B(.49,0,.12,.84,.008,1.8,'glass',0); TU([(.45,-.05,1.05),(.85,-.05,1.05)],.014,GL); B(.49,0,.1,.84,.02,.18,GL,.004)
    for s in(0,180): 
        with at(0,0,0,s): GRID(1.7,1.9,18,2,lambda u,v:(1.0*cos(u/1.0),1.0*sin(u/1.0),1.0+v),'glass',60); [TU([(1.0*cos(q),1.0*sin(q),.05),(1.0*cos(q),1.0*sin(q),2.0)],.022,GL) for q in(-.85,.85,0)]
@item(3)
def telex():
    B(0,0,0,.95,.6,.66,'wood:walnut',.015); B(0,0,.66,1.05,.7,.04,'wood:walnut',.01); 
    with at(-.12,.02,.70): EXT([(-.26,0),(.26,0),(.26,.2),(-.02,.22),(-.16,.08),(-.26,.06)],.6,'plastic:#d8d2c0',.02,'x',4); [B(-.22+(k%11)*.044,-.23+(k//11)*.042+0,.068+(k//11)*.008,.036,.034,.016,'plastic:'+('grey','cream')[k%7>0],.004) for k in range(33)]; C(0,.13,.24,.055,.5,'plastic:white','x'); GRID(.42,.5,2,14,lambda a,b:(a,.08+.12*((b+.25)*2)**2*.5,.27+(b+.25)*.7),'plastic:white',60,.003); [B(-.02,.083+.0,.33+k*.035,.3-.06*(k%3),.004,.008,'plastic:grey',0) for k in range(5)]
    with at(.36,-.05,.70,-10): B(0,0,0,.22,.24,.08,'plastic:dred',.025); TU([(-.08,0,.11),(.08,0,.11)],.022,'plastic:dred'); [S(s*.085,0,.10,.035,'plastic:dred') for s in(-1,1)]; [B(-.04+(k%3)*.04,-.05-(k//3)*.025,.078,.03,.018,.008,'plastic:white',.002) for k in range(6)]
@item(3)
def mirrorcolumn():
    B(0,0,0,.72,.72,.14,'gloss:black',.012); B(0,0,.14,.64,.64,.05,GL,.012)
    for r in(0,90,180,270):
        with at(0,0,0,r): [B(-.138+i*.276,-.27,.2+j*.36,.27,.02,.35,('mirror:#c9a78a','mirror:#e0c8a8')[(i+j)%2],.012) for i in(0,1) for j in range(5)]
    B(0,0,.19,.52,.52,1.85,'plastic:black',.0); [B(sx*.285,sy*.285,.19,.04,.04,1.85,GL,.006) for sx in(-1,1) for sy in(-1,1)]; B(0,0,2.04,.66,.66,.06,GL,.012); B(0,0,2.1,.76,.76,.14,'gloss:black',.02); ring(rrect(.68,.68,.02),2.09,.012,'glow:#ffb36a@5')
@item(3)
def decolamp():
    LA(spl([(.001,0),(.2,0),(.2,.03),(.16,.05),(.16,.08),(.1,.1),(.03,.14),(.025,1.2),(.06,1.24)]),GL); C(0,0,.03,.205,.02,'gloss:black')
    for k in range(9): a=rad(-80+k*20); r=.34; EXT([(0,0),(r*sin(a-.16),r*cos(a-.16)),(r*1.06*sin(a),r*1.06*cos(a)),(r*sin(a+.16),r*cos(a+.16))],.05,'glow:#ffdf9a@1.3' if k%2 else 'glow:#fff2d0@1.6',.004,'y').__setattr__('location',ST[-1]@Vector((0,0,1.25))); TU([(0,-.035,1.25),(r*1.06*sin(a),-.035,1.25+r*1.06*cos(a))],.007,GL)
    LA(spl([(.001,-.02),(.07,0),(.05,.05),(.001,.07)]),GL,0,-.0,1.22); S(0,-.04,1.27,.03,GL); None
@item(3,pitch=8)
def kenoboard():
    B(0,.05,0,1.7,.1,1.2,'plastic:navy',.02); TU([(a,-.01,.6+b) for a,b in rrect(1.68,1.18,.03)],.02,GL,True); X('KENO',0,-.005,1.10,.17,'glow:#ffc93c@1.8','f','ROCKEB',.004,0); hit={3,11,14,22,27,33,38,41,46,52,57,60,64,69,73,78}
    for k in range(80):
        x,z=-.70+(k%10)*.155,.80-(k//10)*.098-(.03 if k>=40 else 0); on=k+1 in hit; B(x,-.012,z,.135,.02,.08,'glow:#ffb03c@1.3' if on else 'plastic:#2f4a86',.008); X(str(k+1),x,-.026,z+.062,.05,'plastic:black' if on else 'plastic:#aebfe6','f','bahn',.001,0)
@item(3,pitch=14)
def pianogold():
    m='gloss:cream'; out=[(-.72,-.62),(.72,-.62),(.72,.1),(.60,.45),(.35,.72),(.0,1.0),(-.35,1.12),(-.62,1.05),(-.72,.8)]; out=sm2(out)
    with at(0,0,.62): EXT(out,.26,m,.012)
    ring(out,.63,.012,GL); ring(out,.875,.008,GL); [ (LA(spl([(.06,.62),(.07,.5),(.035,.3),(.04,.12),(.055,.06)]),m,x,y),S(x,y,.04,.04,GL)) for x,y in((-.58,-.42),(.58,-.42),(-.3,.85))]
    B(0,-.72,.62,1.44,.24,.09,m,.012); n=30; w=1.3/n; [B(-.65+(k+.5)*w,-.72,.71,w-.003,.2,.016,'plastic:white',.002) for k in range(n)]; [B(-.65+(k+1)*w,-.685,.726,w*.55,.12,.018,'plastic:black',.002) for k in range(n-1) if k%7 not in(2,6)]; B(0,-.60,.71,1.44,.03,.17,m,.006)
    with at(-.70,0,.89,0,0,-38): EXT([(a+.70,b) for a,b in out],.025,m,.006)
    TU([(.45,.1,.88),(.24,.1,1.55)],.012,GL); EXT(off(out,-.05),.01,GL,0).location.z=.80; [TU([(-.55+k*.09,-.5,.83),(-.55+k*.05,.75-k*.06,.83)],.003,'chrome') for k in range(12)]; B(0,-1.25,.42,.7,.32,.08,'velvet:#8c1420',.02); [leg(sx*.28,-1.25+sy*.1,.42,m,.03) for sx in(-1,1) for sy in(-1,1)]
def sm2(p):
    p=[Vector(q) for q in p]; r=list(map(tuple,p[:3])); q=p[2:]
    for i in range(len(q)-1):
        a=q[max(0,i-1)];b=q[i];c=q[i+1];d=q[min(len(q)-1,i+2)]
        for t in(.25,.5,.75,1): r.append(tuple(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)))
    return r
if __name__=='__main__': main()
