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
def ticketkiosk():
    EXT([(-.24,0),(.24,0),(.24,1.35),(-.08,1.35),(-.2,1.0),(-.24,.9)],.62,'gloss:#8c1420',.02,'x',4); [TU([(s*.32,a,b) for a,b in((-.24,.02),(-.24,.9),(-.2,1.0),(-.08,1.35),(.24,1.35))],.013,GL) for s in(-1,1)]; B(0,.05,1.35,.66,.4,.26,'gold',.03); B(0,-.155,1.38,.58,.01,.2,'plastic:dred',.004); X('CASH OUT',0,-.165,1.52,.11,'glow:#ffe2a0@1.6','f','bahn',.002,0)
    with at(0,-.155,1.16,0,-19): Q(0,0,0,.46,.28,'screen:s_keno@1.3'); TU([(a,0,b) for a,b in rrect(.48,.3,.01)],.01,GL,True)
    B(0,-.25,.72,.34,.03,.09,'chrome',.008); B(0,-.27,.74,.26,.02,.03,'plastic:black',.003); B(-.0,-.3,.70,.2,.09,.004,'plastic:white',.001,4); B(0,-.25,.3,.42,.02,.18,'chrome',.01); LA([(.001,0),(.03,0),(.03,.02),(.001,.022)],'glow:#35d07a@2',.24,-.25,.76)
@item(3)
def hoststand():
    B(0,0,0,.84,.6,.08,'wood:mahog',.012); B(0,.0,.08,.74,.5,.98,'wood:mahog',.012); B(0,-.255,.18,.6,.012,.72,'velvet:#8c1420',.004); TU([(a,-.262,.54+b) for a,b in rrect(.6,.72,.02)],.01,GL,True); star(0,-.28,.56,.14,GL)
    with at(0,.0,1.08,0,-14): B(0,0,0,.86,.62,.05,'wood:mahog',.015); B(-.02,-.02,.05,.5,.36,.03,'leather:#2a1512',.006); B(-.14,-.02,.08,.22,.32,.012,'plastic:white',.002); B(.10,-.02,.08,.22,.32,.012,'plastic:white',.002); [B(.10,-.14+k*.04,.092,.16,.005,.001,'plastic:grey',0) for k in range(7)]
    LA([(.05,0),(.045,.02),(.012,.03),(.012,.2)],GL,.32,.18,1.1); TU([(.32,.18,1.28),(.30,.1,1.42),(.2,.0,1.42)],.01,GL,smooth=True); S(.19,-.01,1.4,.045,'glow:#ffe2a0@3'); LA(spl([(.001,0),(.05,0),(.045,.03),(.02,.05),(.001,.055)]),GL,-.32,-.05,1.13)
    for s in(-1,1):
        with at(s*.85,-.1): LA(spl([(.001,0),(.16,0),(.16,.02),(.03,.05),(.022,.1),(.022,.9),(.04,.93),(.03,.97)]),GL); S(0,0,1.0,.045,GL)
        TU([(s*.85,-.1,.88),(s*.62,-.18,.62),(s*.4,-.2,.86)],.026,'velvet:red',smooth=True)
@item(3)
def cigarcabinet():
    B(0,0,0,1.0,.5,.12,'wood:mahog',.015); B(0,.2,.12,.96,.06,1.6,'wood:mahog',.01); [B(s*.46,0,.12,.05,.44,1.6,'wood:mahog',.01) for s in(-1,1)]; B(0,0,1.72,1.06,.56,.1,'wood:mahog',.03); TU([(-.5,-.27,1.73),(.5,-.27,1.73)],.012,GL)
    for k in range(4):
        z=.14+k*.39; B(0,0,z,.88,.4,.02,'wood:oak',.004)
        for i in range(3):
            with at(-.29+i*.29,-.02,z+.02): B(0,0,0,.25,.26,.07,'wood:'+('oak','walnut','pine')[(i+k)%3],.006); [C(-.1+j*.028,-.11,.085,.0125,.22,'leather:#6b3a1c','y',seg=12) for j in range(8)]; [T(-.1+j*.028,-.06,.085,.0128,.003,'plastic:red' if i%2 else GL,'y',12) for j in range(8)]
            if k%2==0: 
                with at(-.29+i*.29,.12,z+.11,0,-15): B(0,0,0,.25,.012,.2,'wood:'+('oak','walnut','pine')[(i+k)%3],.004); B(0,-.008,.05,.16,.004,.1,'plastic:'+('cream','yellow','cream')[i],0)
    [TU([(sg*.02+a,-.235,.92+b) for a,b in((0,-.76),(0,.76),(sg*.44,.76),(sg*.44,-.76))],.018,'wood:mahog',True) for sg in(-1,1)]; [TU([(s*.045,-.26,.85),(s*.045,-.26,1.02)],.01,GL) for s in(-1,1)]; lamp((0,-.1,1.65),6,'#ffc37a')
@item(3,pitch=22)
def champagne():
    B(0,0,0,.9,.9,.72,'cloth:white',.02); [CLOTH] and [TU([(sx*.45,sy*.45,.02),(sx*.45,sy*.45,.72)],.022,'cloth:white') for sx in(-1,1) for sy in(-1,1)]; C(0,0,.72,.42,.02,'mirror:#d8c8a0')
    z=.74
    for n in(5,4,3,2,1):
        for i in range(n):
            for j in range(n): 
                x,y=(i-(n-1)/2)*.125,(j-(n-1)/2)*.125
                if n>2 and 0<i<n-1 and 0<j<n-1: continue
                LA(spl([(.001,0),(.032,0),(.03,.004),(.005,.012),(.004,.06),(.02,.07),(.058,.10),(.062,.125)]),'glass:cream',x,y,z,20); C(x,y,z+.095,.05,.022,'glow:#f0b840@.55',seg=20,bev=0)
        z+=.128
    TU([(.0,0,z+.2),(.0,0,z-.02)],.008,'glow:#f6c95a@1'); bottle(.35,-.33,.72,'green',1.1,GL,.34); bottle(-.36,-.33,.72,'green',1.1,GL,.34)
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
    B(0,0,0,1.9,.56,.6,'wood:mahog',.015); TU([(-.95,-.285,.58),(.95,-.285,.58)],.014,GL); [ (TU([(-.6+k*.6+a,-.285,.3+b) for a,b in rrect(.5,.4,.02)],.009,GL,True)) for k in range(3)]; B(0,.2,.62,1.84,.02,.86,'glow:#1d7fb0@.55',.002); B(0,0,.6,1.86,.5,.09,'plastic:#e7cf96',.02)
    R=random.Random(6)
    for x in(-.8,-.55,.25,.7,.85): [TU([(x+R.uniform(-.06,.06),R.uniform(-.1,.12),.66),(x+R.uniform(-.08,.08),0,.85),(x+R.uniform(-.06,.06),0,.95+R.uniform(0,.3))],.014,'plastic:'+R.choice(('green','#35d07a','teal')),smooth=True) for _ in range(5)]
    for x,c in((-.2,'pink'),(.45,'orange'),(-.68,'purple')): [TU([(x,-.05,.68),(x+cos(a)*.08,-.05+.04*sin(a),.8),(x+cos(a)*.14,-.05+.05*sin(a),.92)],.022,'plastic:'+c,smooth=True) for a in [k*tau/6 for k in range(6)]]
    for x,z,c,d in((-.5,1.2,'orange',1),(-.1,1.05,'yellow',-1),(.2,1.28,'red',1),(.55,1.1,'cyan',-1),(.05,.86,'pink',1),(-.8,1.32,'yellow',1),(.78,1.33,'orange',-1)):
        with at(x,-.12,z,0 if d>0 else 180): blob(0,0,0,(.085,.025,.05),'plastic:'+c); EXT([(-.075,0),(-.14,.045),(-.14,-.045)],.012,'plastic:'+c,.002,'y'); S(.05,-.022*d,.012,.009,'plastic:black')
    [S(R.uniform(-.1,.0),-.15,.8+k*.07,.012,'glass') for k in range(8)]; [B(sx*.93,sy*.25,.6,.03,.03,.9,GL,.004) for sx in(-1,1) for sy in(-1,1)]; B(0,0,1.5,1.9,.56,.1,'wood:mahog',.02); TU([(-.95,-.285,1.51),(.95,-.285,1.51)],.012,GL)
    # cam kutu modelde opak kalıyor; cam panelleri oyunda Shapes.Aquarium GlassPane ile çizer (#982)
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
    LA(spl([(.001,.06),(.92,.06),(.94,.1),(.94,.3),(.98,.38),(.9,.46),(.5,.46)]),'velvet:#8c1420',seg=64); C(0,0,.02,.86,.08,'wood:mahog'); T(0,0,.12,.945,.014,GL); LA(spl([(.5,.44),(.42,.5),(.32,.98),(.34,1.06),(.24,1.08),(.001,1.08)]),'velvet:#8c1420',seg=64); [S(.37*cos(a),.37*sin(a),z,.02,GL,seg=12) for z,o in((.68,0),(.85,.2)) for a in [k*tau/16+o for k in range(16)]]; [TU([(.52*cos(a),.52*sin(a),.47),(.9*cos(a),.9*sin(a),.455)],.009,GL) for a in [k*tau/8 for k in range(8)]]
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
@item(3)
def changemachine():
    B(0,0,0,.72,.5,.12,'plastic:char',.01); B(0,0,.12,.72,.5,1.5,'gloss:#c98a14',.03); [TU([(s*.36,-.25,.14),(s*.36,-.25,1.6)],.012,'chrome') for s in(-1,1)]; Q(0,-.255,1.42,.62,.3,'screen:g_change@1.3'); TU([(a,-.255,1.42+b) for a,b in rrect(.64,.32,.02)],.011,'chrome',True)
    B(-.12,-.255,.92,.3,.03,.24,'chrome',.01); B(-.12,-.275,1.05,.2,.02,.02,'plastic:black',.002); B(-.12,-.30,1.055,.16,.1,.004,'plastic:#4c8a5c',.001); [B(.2,-.26,.94+k*.08,.12,.02,.05,'glow:'+('red','yellow','#35d07a')[k]+'@1.3',.006) for k in range(3)]; B(0,-.27,.42,.44,.1,.2,'chrome',.03); B(0,-.29,.47,.36,.09,.13,'plastic:black',.02); R=random.Random(2); [C(R.uniform(-.14,.14),-.31+R.uniform(-.02,.02),.49+R.uniform(0,.04),.028,.007,GL,seg=16) for _ in range(26)]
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
def goldphone():
    LA(spl([(.001,0),(.26,0),(.26,.03),(.05,.07),(.035,.12),(.035,.62),(.06,.66)]),GL); C(0,0,.66,.3,.035,'marble:cream'); T(0,0,.675,.3,.012,GL)
    with at(0,0,.695,8): EXT(rrect(.32,.26,.05),.03,'gloss:cream',.012); LA(spl([(.14,.03),(.11,.07),(.09,.13),(.07,.15),(.001,.155)]),'gloss:cream',sx=1.05,sy=.9); C(0,-.105,.06,.001,.001,GL); 
    with at(0,-.0,.695,8): 
        with at(0,-.10,.085,0,52): C(0,0,0,.075,.014,GL); [C(.052*cos(a),.052*sin(a),.012,.011,.006,'plastic:black',seg=12) for a in [k*tau/12 for k in range(10)]]; C(0,0,.012,.025,.006,'plastic:white')
        [TU([(s*.09,0,.14),(s*.10,0,.2)],.013,GL) for s in(-1,1)]; TU([(-.17,0,.225),(-.1,0,.245),(.1,0,.245),(.17,0,.225)],.02,GL,smooth=True); [LA(spl([(.02,.05),(.045,.02),(.05,0),(.001,0)]),GL,s*.18,0,.17) for s in(-1,1)]; TU([(-.18,0,.18),(-.26,-.02,.08),(-.22,-.08,.02),(-.12,-.1,.02)],.008,'plastic:#7a1220',smooth=True)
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
