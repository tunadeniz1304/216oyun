import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
SEQ=[0,32,15,19,4,21,2,25,17,34,6,27,13,36,11,30,8,23,10,5,24,16,33,1,20,14,31,9,22,18,29,7,28,12,35,3,26]
RED={1,3,5,7,9,12,14,16,18,19,21,23,25,27,30,32,34,36}
TABLE=False # oyuna yazarken yalnız masa gövdesi: sandalye, fiş, kart ve ıvır zıvır C#'ta (#955)
def wheel(x,y,z,s=1):
    with at(x,y,z,s_=s):
        LA(spl([(.001,-.05),(.3,-.05),(.40,-.02),(.425,.03),(.42,.055),(.40,.06),(.385,.05),(.33,.018),(.285,.0)],5),'wood:mahog',seg=96); T(0,0,.056,.408,.006,'brass',seg=96)
        for k in range(8):
            a=k*tau/8+.2
            with at(.345*cos(a),.345*sin(a),.031,math.degrees(a)+(90 if k%2 else 0),0,-18): EXT([(-.022,0),(0,-.009),(.022,0),(0,.009)],.008,'chrome',.002)
        for k,n in enumerate(SEQ):
            a0,a1=k*tau/37,(k+1)*tau/37; c='plastic:#0f7a42' if n==0 else 'plastic:red' if n in RED else 'plastic:black'; am=(a0+a1)/2
            EXT([(.232*cos(a0),.232*sin(a0)),(.284*cos(a0),.284*sin(a0)),(.284*cos(a1),.284*sin(a1)),(.232*cos(a1),.232*sin(a1))],.012,c,0); EXT([(.185*cos(a0),.185*sin(a0)),(.232*cos(a0),.232*sin(a0)),(.232*cos(a1),.232*sin(a1)),(.185*cos(a1),.185*sin(a1))],.004,c,0)
            if not TABLE: X(str(n),.259*cos(am),.259*sin(am),.0125,.028,'plastic:white','t','serif',.0004,0,math.degrees(am)-90)
            with at(.209*cos(a0),.209*sin(a0),.004,math.degrees(a0)): B(0,0,0,.05,.0032,.014,'brass',.001)
        T(0,0,.013,.285,.004,'brass',seg=96); T(0,0,.013,.232,.0035,'brass',seg=96)
        LA(spl([(.186,.004),(.17,.018),(.09,.045),(.045,.06),(.03,.062)],5),'wood:oak',seg=72); T(0,0,.03,.135,.003,'brass')
        LA(spl([(.05,.058),(.045,.07),(.02,.078),(.016,.10),(.026,.115),(.02,.13),(.012,.14),(.018,.155),(.012,.168),(.001,.172)],5),'gold')
        for k in range(4): a=k*pi/2+.4; TU([(.015*cos(a),.015*sin(a),.112),(.075*cos(a),.075*sin(a),.105)],.0055,'gold'); S(.08*cos(a),.08*sin(a),.105,.0115,'gold')
        if not TABLE: S(.208*cos(1.9),.208*sin(1.9),.013,.0105,'gloss:white')
def stad(w,d,r=None): return rrect(w,d,r or d/2-.001,8 if TABLE else 16)
def table(o,h,felt,tex,tw,td,rail='leather:#2a1512',wood='wood:mahog',cx=0,cy=0,rr=.055,cups=(),trim='brass'):
    """gövde, kenar yastığı, çuha, pirinç şerit"""
    EXT(off(o,-.05),.17,wood,.02); 
    with at(0,0,h-.17): pass
def body(o,h,tex,tw,td,rail='leather:#3a1a14',wood='wood:mahog',cx=0,cy=0,rr=.05,ap=.16):
    with at(0,0,h-ap): EXT(off(o,-.06),ap-.012,wood,.012)
    ring(off(o,-.056),h-ap*.75,.007,'brass'); ring(off(o,-.056),h-ap*.30,.007,'brass')
    with at(0,0,h-.02): EXT(o,.02,wood,.008)
    q=off(o,-.10); DEC(q,h+.001,tex,tw,td,cx,cy); ring(off(o,-.045),h+.014,rr,rail); ring(off(o,-.103),h+.004,.006,'brass')
def tray(x,y,z,w=.6,rz=0):
    with at(x,y,z,rz):
        B(0,0,0,w,.17,.018,'wood:ebony',.006); n=int(w/.052)
        for i in range(n):
            c='rbgkpwy'[i%7]; m=CH[c]; xx=-w/2+.03+i*.052; L=.13*random.uniform(.6,1); C(xx,L/2-.065-.0,.024,.021,L,m[0],'y',seg=24,bev=.001)
            for k in range(int(L/.012)): T(xx,-.06+k*.012+.0,.024,.0205,.0011,m[1],'y',24)
def shoe(x,y,z,rz=0):
    with at(x,y,z,rz): EXT([(-.13,0),(.13,0),(.13,.09),(.05,.12),(-.13,.04)],.1,'gloss:black',.006,'x'); [B(0,-.128-k*.0,.004+k*.0,.07,.02,.03,'plastic:white',.002) for k in range(1)]; B(0,.04,.1,.08,.12,.006,'brass',.002)
@item(3)
def roulette():
    o=stad(2.9,1.36,.5); body(o,.8,'felt_img:roulette',1.95,.975,cx=.36,cy=.02)
    if not TABLE: wheel(-.86,.0,.84,1.12)
    if not TABLE: C(-.86,0,.78,.5,.03,'wood:mahog',seg=80); T(-.86,0,.812,.49,.008,'brass',seg=80)
    for x in(-.75,.75): ped(x,0,.66,'wood:walnut',.2,seg=14 if TABLE else 48)
    B(0,0,.12,1.5,.09,.09,'wood:walnut',.02)
    if not TABLE:
        for x,y,n,c in((.1,.2,6,'r'),(.36,.02,9,'b'),(.62,.2,4,'g'),(.75,-.12,7,'y'),(.23,-.23,5,'k'),(.9,.03,11,'r')): chips(x,y,.802,n,c,.024)
        with at(.98,.44,.80): B(0,0,0,.44,.13,.012,'wood:ebony'); heap(-.17,-.03,.012,'rbgkypw',[14,12,16,9,13,11,15],.056); heap(-.17,.03,.012,'bgrykwp',[10,13,9,14,12,8,12],.056)
        TU([(-.18,-.42,.84),(.28,-.37,.812)],.006,'wood:oak'); B(.30,-.367,.803,.03,.16,.02,'wood:oak',.006,6)
        for x in(-.1,.45,1.0): stool(x,-1.02,'#8c1420',random.uniform(-10,10)+180)
        tumbler(1.13,-.46,.815,'orange')
@item(2)
def blackjack():
    o=half(1.12,.38,44,1.12); body(o,.82,'felt_img:blackjack',2.35,1.47,cy=-.33+.02,rail='leather:#1c1216',wood='wood:ebony'); ped(0,-.25,.68,'wood:ebony',.24,seg=18 if TABLE else 48)
    if TABLE: return
    tray(0,.22,.822,.66); shoe(-.78,.16,.822,30)
    for k,(a,b,c,d) in enumerate((('A','red','K','black'),('9','black','7','red'),('J','red','Q','black'))):
        an=rad(-90+(k-1)*41); x,y=.67*cos(an)*1.1,.67*sin(an); card(x-.03,y,.824,a,b,(k-1)*38+4); card(x+.012,y+.02,.826,c,d,(k-1)*38-5); chips(.86*cos(an)*1.09,.86*sin(an),.822,(6,3,9)[k],'rgk'[k],.024)
    card(-.045,.02,.824,'K','red',2); card(.05,.02,.824,back=True,rz=-3); B(.86,.2,.822,.1,.02,.16,'glass:cream',.004,-20)
    for k in range(4): an=rad(-90+(k-1.5)*36); stool(1.55*cos(an)*1.08,1.5*sin(an),'#3a1f6a',math.degrees(an)-90,.6,metal='chrome')
    tumbler(-.88,-.62,.836,'orange'); ashtray(.98,-.40,.836)
def chair(x,y,rz=0,c='#7d121d',w='wood:walnut',arms=False):
    with at(x,y,0,rz): # yüz +y'ye bakar
        for s in(-1,1): leg(s*.2,.2,.43,w,.026); TU([(s*.2,-.22,0),(s*.2,-.2,.43),(s*.19,-.25,.72),(s*.17,-.31,.98)],.021,w,smooth=True)
        EXT(rrect(.48,.47,.06),.05,w,.012) if 0 else None
        with at(0,0,.4): EXT(rrect(.47,.46,.07),.05,w,.012)
        with at(0,0,.445): CUSH(.42,.41,.07,'leather:'+c,puff=.02)
        with at(0,-.265,.73,0,78): CUSH(.36,.40,.05,'leather:'+c,3,4,'brass',.022)
        TU([(-.19,-.31,.96),(-.1,-.325,1.03),(0,-.33,1.05),(.1,-.325,1.03),(.19,-.31,.96)],.022,w,smooth=True); B(0,-.245,.5,.36,.02,.04,w)
        if arms:
            for s in(-1,1): TU([(s*.2,-.24,.66),(s*.25,-.05,.67),(s*.25,.12,.65),(s*.23,.16,.45)],.018,w,smooth=True)
@item(3)
def poker():
    o=stad(2.7,1.45); body(o,.8,'felt_img:poker',2.55,1.38,rail='leather:#17100f',rr=.066)
    for k in range(10): a=k*tau/10+.31; x,y=(.98 if abs(cos(a))>.3 else 1.1)*cos(a)*1.17,.655*sin(a); C(x,y,.80,.04,.022,'brass',seg=14 if TABLE else 28); C(x,y,.812,.033,.012,'plastic:black',seg=14 if TABLE else 28)
    for x in(-.7,.7): ped(x,0,.66,'wood:mahog',.2,seg=18 if TABLE else 48)
    if TABLE: return
    for k,(t,c) in enumerate((('A','red'),('K','black'),('10','red'),('7','black'))): card(-.396+k*.198,-.0+.02,.802,t,c,random.uniform(-3,3),s=1.35)
    for i,(x,y) in enumerate(((-.12,.27),(.0,.31),(.1,.25),(.18,.3),(-.02,.24))): chips(x,y,.802,(9,14,7,11,5)[i],'rbkgy'[i],.024)
    for _ in range(16): chips(random.uniform(-.3,.3),random.uniform(.17,.36),.802,1,random.choice('rbkgy'),.024)
    for a in(35,90,145,215,270,325): x,y=.93*cos(rad(a))*1.05,.47*sin(rad(a)); heap(x-.05,y,.802,random.choice(('rbk','gyr','kbg')),[9,5,12]); card(x+.13,y,.802,back=True,rz=a+90); card(x+.15,y+.01,.804,back=True,rz=a+80)
    tray(0,.5,.803,.5)
    for x,y,r in((-.65,-1.12,0),(.1,-1.14,4),(.85,-1.08,-8),(1.72,-.1,90),(-.6,1.12,180),(.45,1.14,176)): chair(x,y,r)
@item(3)
def craps():
    o=rrect(2.8,1.4,.3,10); h=.72
    with at(0,0,h-.2): EXT(off(o,-.05),.2,'wood:mahog',.012)
    n=len(o); W_=.26
    for d,m,z0,z1 in((-.02,'wood:mahog',h-.05,h+W_),(-.075,'felt:#0f5a38',h,h+W_)):
        p=off(o,d); v=[(a,b,z) for z in(z0,z1) for a,b in p]; f=[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]; q=put(mesh(v,f),m); s=q.modifiers.new('s','SOLIDIFY'); s.thickness=.03; s.offset=0
    DEC(off(o,-.09),h+.002,'felt_img:craps',2.62,1.22); ring(off(o,-.045),h+W_+.012,.05,'leather:#241310'); ring(off(o,.004),h+W_-.05,.009,'brass'); ring(off(o,.004),h-.02,.009,'brass'); ring(off(o,-.02),.18,.02,'brass')
    for x in(-1.0,1.0): 
        for y in(-.42,.42): leg(x,y,h-.15,'wood:walnut',.07)
        C(x,-.62,.18,.016,.0,'brass') if 0 else None
    if TABLE:  # oyunda zar ve fişler ayrı; çuhanın çizgileri ile yazıları burada geometri
        for d in(.17,.27): p=off(o,-d); TU([(a,b,h+.004) for a,b in p[11:]+p[:11] if b<.3],.004,'plastic:white')
        X('PASS LINE',0,-.13,h+.003,.17,'gold','t','serif',.001)
        for k,n in enumerate(('4','5','SIX','8','NINE','10')):
            x=(k-2.5)*.34; TU([(x-.15,.06,h+.004),(x+.15,.06,h+.004),(x+.15,.34,h+.004),(x-.15,.34,h+.004)],.005,'plastic:white',True); X(n,x,.2,h+.003,.125 if len(n)>2 else .17,'plastic:white','t','serif',.001)
        return
    dice(.95,-.18,h+.003,5,'gloss:red',.05,25,'plastic:white'); dice(1.07,-.05,h+.003,2,'gloss:red',.05,60,'plastic:white')
    for x,y,k,c in((-.9,-.44,8,'r'),(-.45,-.45,12,'g'),(.1,-.43,6,'b'),(-.3,.14,9,'k'),(-.65,.43,7,'y'),(.2,.42,10,'r')): chips(x,y,h+.003,k,c,.026)
    for s in(-1,1): 
        with at(s*.55,.62,h+W_+.05): B(0,0,0,.62,.1,.012,'wood:ebony'); heap(-.27,0,.012,'rbgkypwrbgk',[12,14,9,13,11,10,15,8,12,9,14],.054)
    TU([(-.25,.35,h+.02),(.35,-.2,h+.03),(.9,-.5,h+.33)],.008,'wood:oak'); C(.62,-.60,h+W_+.05,.0001,.001,'brass'); C(-.18,-.66,h-.02,.05,.03,'plastic:white','y') ; X('ON',-.18,-.695,h-.02,.035,'plastic:black')
    tumbler(-1.05,-.62,h+W_+.055,'orange',1.2); ashtray(.7,-.62,h+W_+.055,1.1)
@item(1)
def hilo():
    o=rrect(1.9,1.12,.08); body(o,.78,'felt_img:hilo',1.7,.96,rail='wood:walnut',wood='wood:walnut',rr=.032,ap=.12)
    for x in(-.8,.8):
        for y in(-.42,.42): leg(x,y,.67,'wood:walnut',.055)
    for x in(-.8,.8): TU([(x,-.42,.14),(x,.42,.14)],.018,'wood:walnut')
    TU([(-.8,0,.14),(.8,0,.14)],.018,'wood:walnut')
    if TABLE: return
    card(0,.09,.784,'8','red',3,s=2.2); B(.0,.42,.782,.24,.15,.012,'wood:ebony'); [card(-.05,.42,.794+k*.002,back=True,rz=2*k) for k in range(12)]; [card(.06,.42,.794+k*.002,str(k+3),'black',-k*3) for k in range(5)]
    chips(-.55,-.02,.782,7,'r',.027); chips(-.5,.04,.782,4,'g',.027); chips(.52,-.05,.782,11,'b',.027); teaglass(-.8,-.43,.80,1.15); teaglass(.55,-.47,.80,1.15); ashtray(.05,-.47,.80,1.05)
    for x,y,r in((-.5,-.95,0),(.45,-.97,-6),(1.32,.05,90)): chair(x,y,r,'#1c5a3c','wood:oak')
def slotm(x=0,g='g_lucky',r='r_lucky',c='red',trim='gold',top=0,y=0):
    with at(x,y):
        side=[(-.30,0),(.30,0),(.30,1.72),(.12,1.78),(-.10,1.72),(-.13,1.42),(-.05,.98),(-.32,.90),(-.34,.80),(-.26,.76)]
        EXT(side,.56,'gloss:'+c,.018,'x',4)
        for s in(-1,1): 
            p=[(s*.287,a,b) for a,b in off(side,-.012)]; TU(p,.011,trim,True)
        B(0,0,-.0,.62,.66,.08,'plastic:black',.01)
        with at(0,-.095,1.2,0,-10.5): 
            B(0,.03,-.22,.52,.05,.44,trim,.02); Q(0,0,0,.45,.35,'screen:'+r+'@1.1'); [TU([(-.235+k*.0,-.004,-.185),(.235,-.004,-.185),(.235,-.004,.185),(-.235,-.004,.185)],.012,'chrome',True) for k in range(1)]
        with at(0,-.128,1.575,0,9): Q(0,0,0,.47,.235,'screen:'+g+'@1.7'); TU([(-.245,-.004,-.127),(.245,-.004,-.127),(.245,-.004,.127),(-.245,-.004,.127)],.011,'chrome',True)
        Q(0,-.289,.42,.44,.36,'img:'+g,0,6); TU([(-.23,-.27,.235),(.23,-.27,.235),(.23,-.308,.607),(-.23,-.308,.607)],.009,'chrome',True)
        with at(0,-.19,.94,0,16): B(0,0,0,.5,.21,.02,'chrome',.008); [LA([(.001,0),(.024,0),(.026,.014),(.02,.022),(.001,.024)],'glow:'+k+'@2.2',-.18+i*.075,-.04,.02,24) for i,k in enumerate(('yellow','yellow','yellow','red'))]; C(.16,-.03,.02,.042,.026,'glow:red@2.5'); B(-.02,.055,.02,.42,.03,.008,'plastic:black',.002)
        LA(spl([(.001,0),(.11,.01),(.14,.05),(.15,.07),(.135,.07),(.10,.025),(.001,.02)]),'chrome',0,-.35,.12,sy=.62); [C(random.uniform(-.09,.09),-.35+random.uniform(-.04,.04),.145+random.uniform(0,.03),.016,.004,'gold',seg=18) for _ in range(26)]
        C(.292,-.02,1.05,.05,.03,'chrome','x'); TU([(.33,-.02,1.05),(.345,-.06,1.2),(.345,-.075,1.42)],.013,'chrome',smooth=True); S(.345,-.077,1.45,.04,'gloss:red' if c!='red' else 'gloss:black')
        if top==0: LA([(.05,0),(.05,.03),(.045,.12),(.001,.125)],'glow:#ff8a2a@5',0,.05,1.78); C(0,.05,1.76,.065,.03,'chrome')
        if top==1: [S(-.24+k*.08,-.0+.06,1.79,.018,'glow:#ffd27a@8') for k in range(7)]
        lamp((0,-.35,1.55),2.5,'#ffd0a0')
@item(2,yaw=30)
def slot():
    for i,(g,r,c,t) in enumerate((('g_lucky','r_lucky','red','gold'),('g_joker','r_joker','#5a25a8','chrome'),('g_dia','r_dia','#14539c','chrome'))): slotm(-.66+i*.66,g,r,c,t,i%2)
    B(0,.02,-.0,2.05,.74,.05,'wood:ebony'); 
    for x in(-.66,.0,.66): stool(x,-.92,('#8c1420','#4b2290','#16407c')[int(x/.66)+1],180,.55,metal='chrome')
@item(2,yaw=30)
def videopoker(): slotm(-.36,'g_joker','s_vpoker','#12306e','chrome',1); slotm(.36,'g_dia','s_rocket','#22252b','gold',0); [stool(x,-.92,c,180,.55,metal='chrome') for x,c in((-.36,'#16407c'),(.36,'#8c1420'))]
@item(3,yaw=26,pitch=16)
def fortune():
    seg=24; R=.82; cz=1.35; val=[1,2,1,5,1,2,10,1,2,1,5,1,20,1,2,1,5,2,1,10,1,2,5,40]; col={1:'gloss:#e8d9ad',2:'gloss:#1a4f9e',5:'gloss:#0f7a4a',10:'gloss:#b01c26',20:'gloss:#7a2fb0',40:'gold'}
    with at(0,.12,cz,0,90):
        LA([(.001,-.06),(R+.03,-.06),(R+.06,-.02),(R+.06,.015),(R+.0,.03),(R-.01,.005),(.001,.005)],'wood:mahog',seg=96)
        for k,v in enumerate(val):
            a0,a1=(k-.5)*tau/seg+pi/2,(k+.5)*tau/seg+pi/2; p=[(.2*cos(a0),.2*sin(a0))]+[(R*.985*cos(a0+(a1-a0)*q/5),R*.985*sin(a0+(a1-a0)*q/5)) for q in range(6)]+[(.2*cos(a1),.2*sin(a1))]
            EXT(p,.018,col[v],.002); a=(a0+a1)/2; X(str(v),.67*cos(a),.67*sin(a),.019,.115,'plastic:white' if v not in(1,40) else 'plastic:black','t','serif',.002,.0005,math.degrees(a)-90)
            TU([(.2*cos(a0),.2*sin(a0),.02),(R*.98*cos(a0),R*.98*sin(a0),.02)],.004,'gold'); C(.79*cos(a0),.79*sin(a0),.015,.009,.05,'gold',seg=14)
            S((R+.035)*cos(a),(R+.035)*sin(a),.028,.016,'glow:#ffd27a@8')
        LA(spl([(.21,.01),(.2,.035),(.14,.05),(.12,.075),(.05,.09),(.001,.11)]),'gold'); T(0,0,.03,.205,.01,'brass')
        [EXT([(q*cos(k*pi/5+pi/2),q*sin(k*pi/5+pi/2)) for k in range(10) for q in((.13,.055)[k%2],)],.1,'gloss:red',.004)]
    with at(0,-.0,cz+R+.04): EXT([(-.05,.09),(.05,.09),(.012,-.09),(-.012,-.09)],.03,'leather:dred',.006,'y'); B(0,.08,.05,.16,.18,.06,'gold',.02)
    for s in(-1,1): TU([(s*.62,.35,0),(s*.3,.3,.7),(s*.12,.24,cz)],.045,'wood:mahog',smooth=True); LA(spl([(.001,0),(.09,0),(.1,.04),(.05,.08),(.001,.09)]),'brass',s*.62,.35)
    C(0,.2,cz-.09,.09,.18,'brass','y'); TU([(-.45,.31,.35),(.45,.31,.35)],.03,'wood:mahog')
# ---------- oyunun makineleri (#998) ----------
# Sıra, tabure, basılı yüzler ve canlı ekran C#'ta. Gövde oyunun ekranının (ScreenArt.Frame) çevresine çizilir: yc, zc ekranın ortası, tilt geriye yatıklığı.
def cabinet(trim,top,yc,zc,tilt,w,h,wide=.60,tall=.22,lever=True,back=.30,hold=False):
    g=math.tan(math.radians(tilt)); hi=yc+h/2; lo=yc-h/2; f=lambda z: zc+.016+(z-yc)*g
    m0=hi+.045; m1=m0+tall; mz=f(hi)-.055
    side=[(-.23,0),(back,0),(back,m1-.02),(back-.12,m1+.04),(mz,m1+.03),(mz,m0-.01),(f(hi+.02),hi+.02),(f(lo-.03),lo-.03),(-.34,lo-.09),(-.355,lo-.16),(-.25,lo-.21)]
    EXT(side,wide-.04,'gloss:red',.016,'x',4)
    for s in(-1,1): TU([(s*(wide/2-.018),a,b) for a,b in off(side,-.01)],.011,trim,True)
    B(0,.025,0,wide+.02,.58,.05,'plastic:black',0)
    with at(0,zc+.012,yc,0,-tilt): B(0,.012,-h/2-.018,w+.036,.02,h+.036,'steel',0)
    # düğmeler: dört küçük, sağda büyük
    with at(0,(f(lo)-.34)/2-.003,lo-.062,0,math.degrees(math.atan2(.06,.34+f(lo)))):
        B(0,0,0,wide-.1,.2,.016,'steel',0)
        for i,k in enumerate(('yellow',)*5 if hold else ('yellow','yellow','yellow','red')): C((-.235 if hold else -.19)+i*.08,0,.016,.026,.016,'plastic:'+k,seg=10)
        C(.19 if hold else .17,0,.016,.045,.022,'glow:red@2.5',seg=14)
    # ön pano ve para haznesi
    B(0,-.235,.2,wide-.12,.02,lo-.46,'steel',0)
    LA([(.001,0),(.11,.01),(.145,.06),(.13,.06),(.10,.02),(.001,.014)],'chrome',0,-.29,.09,seg=28,sy=.6)
    for x,y,z in((-.05,-.3,.108),(.01,-.28,.114),(.055,-.305,.109)): C(x,y,z,.02,.007,'gold',seg=8)
    # kol, misafirin elinin gittiği yerde (y 1.15)
    if lever: X=wide/2; C(X-.01,.02,.87,.045,.03,'chrome','x',seg=12); TU([(X+.02,.02,.87),(X+.045,-.04,1.14)],.012,'chrome'); S(X+.045,-.045,1.16,.036,'plastic:red')
    B(0,mz+.004,m0-.004,wide-.08,.02,tall+.01,'steel',0)
    if top==0: LA([(.045,0),(.04,.075),(.001,.08)],'glow:#ff8a2a@5',0,.05,m1+.055,seg=20); C(0,.05,m1+.03,.058,.028,'chrome',seg=14)
    if top==1: [B(-.24+k*.08,mz+.03,m1+.03,.028,.028,.028,'glow:#ffd27a@8',0) for k in range(7)]
SLOT=dict(yc=1.005,zc=-.0745,tilt=5,w=.49,h=.45)
@item(1)
def slotlamp(): cabinet('gold',0,**SLOT)
@item(1)
def slotbulbs(): cabinet('chrome',1,tall=.14,**SLOT)
@item(1)
def slotdesk(): cabinet('chrome',2,lever=False,**SLOT)
POKER=dict(yc=1.08,zc=-.095,tilt=14,w=.54,h=.38,wide=.64,hold=True)
@item(1)
def pokerlamp(): cabinet('gold',0,**POKER)
@item(1)
def pokerfan(): cabinet('gold',2,**POKER)
@item(1)
def pokerbulbs(): cabinet('chrome',1,**POKER)
@item(1)
def fortunewheel():
    # dönen parça: ortası sıfır noktası, dilimleri ve sayıları oyun basar
    R=.62
    with at(0,0,0,0,90):
        LA([(.05,-.045),(R+.02,-.045),(R+.055,-.02),(R+.055,.012),(R+.0,.026),(R-.008,.004),(.05,.004)],'wood:mahog',seg=44)
        for k in range(16):
            a=(k+.5)*tau/16+pi/2; LA([(.0085,.004),(.0085,.055),(.001,.058)],'gold',(R-.02)*cos(a),(R-.02)*sin(a),seg=5)
        for k in range(16): a=k*tau/16; LA([(.015,.008),(.013,.03),(.001,.037)],'glow:#ffd27a@8',(R+.03)*cos(a),(R+.03)*sin(a),seg=6)
        LA([(.16,.004),(.155,.026),(.107,.04),(.09,.058),(.04,.072),(.001,.078)],'gold',seg=20)
        EXT([(q*cos(k*pi/5+pi/2),q*sin(k*pi/5+pi/2)) for k in range(10) for q in((.1,.042)[k%2],)],.078,'gloss:red',.003)
@item(1)
def fortunestand():
    # duran parça: iki yana açılan ayaklar, sırt mili ve tepedeki ibre
    R=.62; cz=1.32
    for s in(-1,1): TU([(s*.5,.28,.03),(s*.25,.24,.6),(s*.09,.2,cz)],.038,'wood:mahog',smooth=True,res=2); LA([(.075,0),(.085,.03),(.05,.065),(.001,.075)],'brass',s*.5,.28,seg=16)
    C(0,.16,cz,.075,.15,'brass','y',seg=16); TU([(-.36,.255,.35),(.36,.255,.35)],.026,'wood:mahog',res=2); TU([(0,.2,cz),(0,.2,cz+R+.1)],.024,'wood:mahog',res=2)
    with at(0,-.03,cz+R+.045): EXT([(-.045,.08),(.045,.08),(.011,-.075),(-.011,-.075)],.026,'gloss:red',.005,'y'); B(0,.1,.045,.13,.3,.05,'gold',.016)
@item(2,pitch=20)
def bar():
    L=2.9; B(0,.05,0,L,.5,1.0,'wood:mahog',.01); 
    for i in range(6):
        with at(-L/2+(i+.5)*L/6,-.21,.58,0,90): CUSH(L/6-.05,.62,.05,'leather:#7a1220',3,5,'brass',.03)
        if i: B(-L/2+i*L/6,-.22,.18,.03,.03,.78,'brass',.008)
    B(0,-.22,0,L+.04,.06,.16,'wood:ebony',.012); B(0,.0,1.0,L+.16,.72,.055,'marble:#2a2228',.02); TU([(-L/2-.06,-.34,1.03),(L/2+.06,-.34,1.03)],.034,'leather:#1c1216'); TU([(-L/2,-.4,.2),(L/2,-.4,.2)],.024,'brass'); [TU([(x,-.4,.2),(x,-.23,.12)],.012,'brass') for x in(-1.2,-.4,.4,1.2)]
    TU([(-L/2,-.27,.985),(L/2,-.27,.985)],.012,'glow:#ff4fa6@7'); lamp((0,-.5,.8),7,'#ff4fa6')
    LA(spl([(.05,0),(.045,.03),(.03,.05),(.028,.24),(.04,.27)]),'brass',-.55,.12,1.055); C(-.55,.12,1.3,.045,.38,'brass','x') if 0 else B(-.55,.12,1.3,.42,.09,.09,'brass',.04); 
    for k,c in enumerate(('red','#e8d9ad','green')): x=-.69+k*.14; TU([(x,.07,1.33),(x,.0,1.31),(x,-.005,1.25)],.011,'chrome',smooth=True); LA(spl([(.008,0),(.012,.05),(.02,.13),(.014,.17),(.001,.175)]),'gloss:'+c,x,.12,1.39)
    for i in range(5): bottle(.25+i*.1,.2,1.055,('green','#7a2a0c','#c9a14a','#2a5a9a','#5b1320')[i],1,('plastic:cream','gold','plastic:black')[i%3],.27+.03*(i%3))
    for i in range(6): flute(.95+(i%3)*.07,.1+(i//3)*.08,1.055)
    tumbler(-.1,-.2,1.055,'orange',1.2); tumbler(.55,-.22,1.055,'#c23a5a',1.2); ashtray(.2,-.2,1.055,1.1); LA(spl([(.001,0),(.05,0),(.055,.12),(.05,.16),(.03,.18),(.03,.2),(.001,.21)]),'chrome',-1.15,.1,1.055)
    for i in range(4): stool(-1.08+i*.72,-.78,'#7a1220',180+random.uniform(-12,12),.68)
def sofa_(L=2.1,c='#4d0f10',n=3):
    w='wood:walnut'; lm='leather:'+c
    B(0,0,.1,L-.1,.82,.16,lm,.05); [leg(sx*(L/2-.12),sy*.32,.11,w,.045) for sx in(-1,1) for sy in(-1,1)]
    s=(L-.42)/n
    for i in range(n):
        with at(-L/2+.21+s*(i+.5),-.08,.27): CUSH(s-.012,.62,.17,lm,puff=.035)
    with at(0,.27,.56,0,78): CUSH(L-.42,.50,.12,lm,n*4,5,c and 'brass',.05)
    B(0,.36,.14,L-.06,.17,.70,lm,.05); C(-L/2+.03,.355,.80,.115,L-.06,lm,'x',bev=.03); 
    for s_ in(-1,1):
        x=s_*(L/2-.11); B(x,-.02,.14,.2,.78,.42,lm,.06); C(x,.37,.60,.125,.78,lm,'y',bev=.03); 
        for k in range(12): a=k*tau/12; S(x+.095*cos(a),-.413,.60+.095*sin(a),.0085,'brass',seg=10)
        for k in range(2): S(x+(k-.5)*.12,-.41,.2,.0085,'brass',seg=10)
        S(x,-.413,.60,.018,'brass')
    for k in range(int((L-.18)/.07)): S(-L/2+.1+k*.07,-.412,.135,.0085,'brass',seg=10)
@item(3)
def sofa():
    sofa_()
    with at(.62,-.02,.53,0,58,20): CUSH(.36,.36,.1,'velvet:#b98a35',puff=.05)
@item(3)
def armchair(): sofa_(1.05,'#4d0f10',1)
@item(1)
def chairs(): chair(-.34,0,-28,'#7d121d'); chair(.36,.05,24,'#1c5a3c','wood:oak',True)
@item(2)
def stools(): stool(-.42,0,'#8c1420',195); stool(.05,.1,'#3a1f6a',170,.68,metal='chrome'); stool(.5,.0,'#1c5a3c',200,.5,False)
@item(3,pitch=8,key=.8)
def chandelier():
    LA(spl([(.001,1.5),(.1,1.5),(.13,1.47),(.05,1.43),(.018,1.41)]),'gold'); [T(0,0,1.38-k*.05,.018,.005,'gold','xy'[k%2],20) for k in range(8)]
    LA(spl([(.001,.10),(.03,.13),(.06,.2),(.03,.27),(.05,.33),(.11,.42),(.05,.52),(.03,.62),(.045,.72),(.08,.8),(.03,.9),(.02,1.0),(.001,1.01)]),'gold')
    def cry(x,y,z,l=.07,r=.013): LA([(.001,0),(r,l*.3),(r*.6,l*.9),(.001,l)],'glass:#fff4e0',x,y,z-l,8,10)
    for R,z,n in((.62,.42,10),(.36,.74,6)):
        for k in range(n):
            a=k*tau/n; c_,s_=cos(a),sin(a); P_=lambda r,h:(r*c_,r*s_,h); TU([P_(.05,z),P_(R*.35,z-.13),P_(R*.75,z-.14),P_(R,z-.02),P_(R,z+.05)],.012,'gold',smooth=True)
            with at(R*c_,R*s_,z+.05): LA(spl([(.001,0),(.05,.005),(.06,.025),(.02,.03),(.018,.05)]),'gold',seg=24); C(0,0,.03,.014,.09,'plastic:cream',seg=16); S(0,0,.15,.019,'glow:#ffd9a0@16',(1,1,1.7),16)
            cry(*P_(R,z+.045)); [cry(R*c_+.05*cos(b),R*s_+.05*sin(b),z+.07,.05,.009) for b in(0,2.1,4.2)]
            b=a+tau/n
            for q in range(1,9): t=q/9; x,y=R*(c_*(1-t)+cos(b)*t),R*(s_*(1-t)+sin(b)*t); S(x,y,z+.06-.13*sin(pi*t),.0125,'glass:#fff4e0',seg=10)
            for q in range(1,10): t=q/10; r=.06+(R-.06)*t; S(r*c_,r*s_,1.0-(1.0-z-.1)*t-.16*sin(pi*t)*(1-t*.3),.011,'glass:#fff4e0',seg=10)
    cry(0,0,.1,.12,.03); lamp((0,0,.3),12,'#ffd9a0',.2)
@item(1,pitch=14)
def soba():
    B(0,0,0,.95,.8,.02,'steel',.004); [TU([(.17*cos(a),.17*sin(a),.17),(.25*cos(a),.25*sin(a),.02)],.02,'paint:#1a1a1d') for a in(.6,2.2,3.8,5.4)]
    LA(spl([(.001,.14),(.22,.15),(.25,.2),(.225,.26),(.23,.5),(.225,.74),(.25,.79),(.26,.82),(.2,.86),(.001,.87)],5),'paint:#26262b'); [T(0,0,z,.236,.012,'paint:#151518') for z in(.27,.5,.73)]
    for z,h in((.33,.15),(.56,.12)): 
        GRID(.2,h,16,8,lambda a,b,z=z,h=h:(.247*sin(a/.247),-.247*cos(a/.247),z+h/2+b),'paint:#1a1a1d',70,.02)
        [GRID(.15,.010,14,2,lambda a,b,z=z,k=k:(.26*sin(a/.26),-.26*cos(a/.26),z+.03+k*.026+b),'glow:#ff5a14@9',70) for k in range(int(h/.032))]; TU([(.09,-.245,z+h*.35),(.1,-.275,z+h*.5),(.09,-.245,z+h*.65)],.008,'brass',smooth=True)
    TU([(0,.06,.86),(0,.06,1.7),(0,.10,1.82),(0,.22,1.86),(0,.6,1.86)],.065,'paint:#2b2b31',smooth=False); [T(0,.06,z,.067,.008,'paint:#1a1a1d') for z in(1.1,1.45)]
    LA(spl([(.001,.875),(.1,.875),(.12,.93),(.1,1.0),(.05,1.03),(.001,1.035)]),'gloss:#1b4c96',-.07,-.07); S(-.07,-.07,1.045,.015,'gloss:black'); TU([(.03,-.1,.93),(.09,-.13,.96),(.11,-.14,1.01)],.013,'gloss:#1b4c96',smooth=True); TU([(-.17,-.05,.98),(-.07,-.05,1.13),(.03,-.09,.98)],.008,'plastic:black',smooth=True)
    LA([(.001,0),(.13,0),(.15,.26),(.14,.27),(.12,.02),(.001,.015)],'steel',-.36,-.12,.02); [S(-.36+random.uniform(-.08,.08),-.12+random.uniform(-.08,.08),.24+random.uniform(0,.05),.05,'paint:#0d0d0f',(1,.8,.7),7) for _ in range(12)]; lamp((0,-.45,.4),7,'#ff6a1a')
@item(1,pitch=14)
def tea():
    L=1.7; B(0,-.05,0,L,.6,.86,'wood:mahog',.01); B(0,-.05,0,L-.04,.56,.1,'wood:ebony'); 
    for i in range(3): x=-L/2+(i+.5)*L/3; B(x,-.36,.16,L/3-.07,.02,.62,'wood:walnut',.01); B(x,-.372,.22,L/3-.17,.015,.5,'wood:mahog',.012); S(x+.18,-.385,.5,.016,'brass')
    B(0,-.05,.86,L+.08,.68,.05,'marble:#d8d4ca',.012); B(0,.29,.91,L,.03,.34,'gloss:#1f7f86',.004); [ (B(-L/2+.0+i*.17,.271,.91+j*.17,.006,.006,.17,'paint:cream',0)) for i in range(11) for j in range(2)]; B(0,.271,1.075,L,.006,.006,'paint:cream',0)
    # semaver
    with at(-.5,-.05,.91): B(0,0,0,.26,.26,.03,'brass',.012); LA(spl([(.07,.03),(.05,.07),(.09,.11),(.15,.18),(.165,.3),(.15,.4),(.1,.44),(.1,.47),(.12,.49),(.06,.52),(.055,.58)],5),'gold'); [T(0,0,z,r,.006,'brass') for z,r in((.17,.147),(.41,.143))]; [TU([(s*.15,0,.36),(s*.23,0,.38),(s*.23,0,.27),(s*.16,0,.25)],.011,'brass',smooth=True) for s in(-1,1)]; TU([(0,-.15,.2),(0,-.24,.2),(0,-.25,.16)],.012,'brass',smooth=True); B(0,-.21,.21,.08,.012,.02,'brass',.005); LA(spl([(.001,.58),(.07,.58),(.09,.64),(.07,.71),(.03,.73),(.001,.735)]),'gloss:white'); S(0,0,.745,.014,'gloss:red'); TU([(.07,0,.63),(.13,0,.66),(.15,0,.71)],.012,'gloss:white',smooth=True)
    LA(spl([(.001,.91),(.2,.912),(.215,.93)]),'chrome',.02,-.12); [teaglass(.02+.12*cos(a),-.12+.12*sin(a),.92,1.1) for a in [k*tau/6 for k in range(6)]]
    for k,c in enumerate(('red','#c98a2c','#1b4c96','green')): 
        with at(.38+k*.13,.18,.91): C(0,0,0,.055,.14,'gloss:'+c); C(0,0,.14,.058,.02,'brass'); C(0,0,.045,.0556,.05,'plastic:cream')
    LA(spl([(.001,.91),(.1,.912),(.12,.95),(.09,.96)]),'plastic:white',.42,-.18); [B(.42+random.uniform(-.05,.05),-.18+random.uniform(-.05,.05),.93+random.uniform(0,.03),.022,.022,.02,'plastic:white',.003,random.uniform(0,90)) for _ in range(16)]
    B(.72,-.38,.55,.2,.012,.32,'cloth:white',.004); [B(.72,-.387,.58+k*.05,.2,.004,.014,'cloth:red',0) for k in range(2)]
@item(3,pitch=16)
def cashier():
    L=2.2; B(0,0,0,L,.7,1.02,'wood:mahog',.012); B(0,-.02,0,L+.04,.74,.12,'wood:ebony',.012)
    for i in range(4): x=-L/2+(i+.5)*L/4; B(x,-.36,.2,L/4-.07,.02,.72,'wood:walnut',.01); B(x,-.373,.27,L/4-.18,.016,.58,'wood:mahog',.016); [TU([(x-.13,-.383,.33),(x+.13,-.383,.33),(x+.13,-.383,.79),(x-.13,-.383,.79)],.005,'brass',True)]
    B(0,0,1.02,L+.1,.82,.05,'marble:#3a1a22',.016)
    B(0,-.2,1.9,L+.06,.16,.3,'wood:mahog',.02); X('CASHIER',0,-.29,2.05,.2,'gold','f','broad',.012,.003); bulbs([(s*q,-.29,2.05) for s in(-1,1) for q in(.62,.76,.9)]); TU([(-L/2,-.285,1.93),(L/2,-.285,1.93),(L/2,-.285,2.17),(-L/2,-.285,2.17)],.008,'brass',True)
    for i in range(3): 
        x=-L/2+i*L/2; LA(spl([(.05,1.07),(.055,1.1),(.03,1.14),(.026,1.4),(.034,1.6),(.026,1.8),(.05,1.86),(.055,1.9)]),'gold',x*.98,-.2)
    for i in range(2):
        x0=-L/4+i*L/2-.0
        for k in range(13):
            x=x0-.48+k*.08; lo=1.32 if 3<k<9 else 1.07; TU([(x,-.2,lo),(x,-.2,1.9)],.0075,'gold')
        TU([(x0-.2,-.2,1.32),(x0-.12,-.2,1.42),(x0,-.2,1.45),(x0+.12,-.2,1.42),(x0+.2,-.2,1.32)],.011,'gold',smooth=True); [T(x0-.4+k*.16,-.2,1.72,.034,.006,'gold','y',24) for k in range(6)]; B(x0,-.2,1.055,.36,.42,.022,'brass',.006); TU([(x0-.5,-.2,1.55),(x0+.5,-.2,1.55)],.007,'gold')
    heap(-.78,-.28,1.075,'rbgk',[14,9,17,11],.055); [B(.45,-.3+.0,1.08+k*.013,.16,.075,.011,'plastic:#3d7a4d',.002,k*3) for k in range(6)]; B(.45,-.3,1.09,.025,.082,.075,'plastic:cream',.002)
    lamp((0,.25,1.75),10); 
@item(3)
def safe():
    B(0,0,.08,.95,.8,1.35,'gloss:#1f3a34',.035,seg=5); [B(sx*.36,sy*.28,0,.14,.14,.09,'paint:#151518',.02) for sx in(-1,1) for sy in(-1,1)]; B(0,-.41,.2,.78,.05,1.1,'gloss:#27493f',.022); TU([(-.33,-.44,.26),(.33,-.44,.26),(.33,-.44,1.24),(-.33,-.44,1.24)],.006,'gold',True); [TU([(-.37+k*.0,-.415,.115),(.43,-.415,.115)],.005,'gold')for k in range(1)]
    for z in(.38,.95): C(-.43,-.42,z,.032,.16,'steel'); 
    with at(.05,-.45,.72,0,90): LA([(.001,0),(.05,0),(.05,.05),(.02,.06),(.02,.09),(.001,.09)],'gold'); T(0,0,.075,.15,.013,'gold'); [ (TU([(0,0,.075),(.15*cos(a),.15*sin(a),.075)],.01,'gold'),S(.19*cos(a),.19*sin(a),.075,.02,'gold'),TU([(.15*cos(a),.15*sin(a),.075),(.19*cos(a),.19*sin(a),.075)],.009,'gold')) for a in [k*tau/5+.3 for k in range(5)]]
    with at(.05,-.45,1.06,0,90): LA([(.001,0),(.085,0),(.085,.012),(.05,.02),(.045,.045),(.001,.045)],'chrome'); [B(.068*cos(a),.068*sin(a),.012,.004,.004,.002,'plastic:black',0) for a in [k*tau/20 for k in range(20)]]
    X('EDGE & SON',0,-.44,1.33,.055,'gold','f','broad',.003,.001); X('1931',0,-.44,.32,.045,'gold','f','broad',.003,.001)
@item(2,pitch=14)
def jukebox():
    def arch(w,h,k=24): return [(w/2,0)]+[(w/2*cos(pi*i/k),h-w/2+w/2*sin(pi*i/k)) for i in range(k+1)]+[(-w/2,0)]
    EXT(arch(.95,1.55),.6,'wood:mahog',.02,'y',4)
    for r,m,q in((.455,'chrome',.02),(.405,'glow:#ff8a1c@4',.028),(.35,'chrome',.012),(.31,'glow:#ff3d8a@4',.022)):
        w=r*2; p=[(r,.12)]+[(r*cos(pi*i/24),1.55-.475+r*sin(pi*i/24)) for i in range(25)]+[(-r,.12)]; TU([(a,-.31,b) for a,b in p],q,m)
    B(0,-.3,.98,.5,.02,.2,'plastic:cream',.004); [B(-.2+(i%5)*.1,-.314,1.0+(i//5)*.045,.09,.006,.036,('plastic:white','plastic:#f0c0c8')[i%2],.001) for i in range(20)]
    with at(0,-.28,1.29,0,50): C(0,0,0,.2,.012,'gloss:black',seg=60); [T(0,0,.012,.08+k*.022,.0014,'plastic:char',seg=60) for k in range(5)]; C(0,0,.01,.06,.006,'glow:yellow@1.5'); TU([(.2,.12,.03),(.15,.0,.035),(.1,-.06,.02)],.006,'chrome',smooth=True)
    B(0,-.33,.86,.56,.1,.07,'chrome',.02); [B(-.2+k*.1,-.385,.875,.06,.02,.03,'glow:'+('red','yellow','#35d07a','cyan','pink')[k]+'@2',.006) for k in range(5)]
    EXT([(-.25,.16),(.25,.16),(.25,.78),(.0,.83),(-.25,.78)],.02,'cloth:#8a5a20',.004,'y') and None
    with at(0,-.30): EXT([(-.25,.16),(.25,.16),(.25,.76),(0,.82),(-.25,.76)],.03,'cloth:#a8762c',.004,'y'); [TU([(x,-.02,.16),(x,-.02,.8-abs(x)*.16)],.008,'chrome') for x in(-.2,-.1,0,.1,.2)]; C(0,-.03,.48,.09,.03,'chrome','y'); C(0,-.05,.48,.06,.02,'glow:#ff3d8a@3','y')
    B(0,0,0,1.0,.66,.1,'wood:ebony',.015); lamp((0,-.7,1.0),9,'#ff7a4a')
@item(0,pitch=16)
def plants():
    pot(-.45,0,'gloss:#b0522a',1.0); TU([(-.45,0,.3),(-.44,.01,.7)],.035,'wood:brown'); plant(-.44,.01,.68,15,.72,seed=2)
    pot(.4,.05,'brass',.9); [TU([(.4+random.uniform(-.05,.05),.05+random.uniform(-.05,.05),.27),(.4+cos(a)*.12,.05+sin(a)*.12,.75),(.4+cos(a)*.2,.05+sin(a)*.2,1.05)],.007,'plastic:#4d7a34',smooth=True) for a in range(7)]
    for a in range(7): plant(.4+cos(a)*.2,.05+sin(a)*.2,1.05,5,.26,seed=a,wd=.05)
@item(2,yaw=30,pitch=14)
def dj():
    EXT([(-.95,0),(.95,0),(1.05,1.0),(-1.05,1.0)],.62,'gloss:#1c1424',.02,'y',4); 
    for k in range(5): z=.14+k*.17; w=.9+z*.1; TU([(-w,-.325,z),(w,-.325,z)],.012,'glow:'+('#ff4fa6','#c65bff','#7a6bff','#3aa8ff','#25d6ee')[k]+'@6')
    B(0,0,1.0,2.2,.74,.05,'gloss:black',.015)
    for s in(-1,1):
        with at(s*.6,0,1.05): B(0,0,0,.52,.42,.07,'steel',.015); C(-.05,0,.07,.18,.016,'gloss:black',seg=60); [T(-.05,0,.087,.08+k*.02,.0012,'plastic:char',seg=48) for k in range(5)]; C(-.05,0,.084,.055,.006,'plastic:'+('red','yellow')[s>0]); LA([(.001,0),(.035,0),(.035,.03),(.001,.035)],'chrome',.19,.13,.07); TU([(.19,.13,.12),(.19,-.05,.11),(.12,-.12,.1)],.007,'chrome',smooth=True); [C(.2,-.16+k*.03,.07,.007,.01,'glow:red@4',seg=12) for k in range(2)]
    with at(0,0,1.05): B(0,0,0,.42,.44,.09,'plastic:char',.012); [ (C(-.15+i*.1,.13-j*.07,.09,.014,.022,'chrome',seg=20)) for i in range(4) for j in range(3)]; [ (B(-.15+i*.1,-.13,.09,.006,.12,.003,'plastic:black',0),B(-.15+i*.1,-.15+.03*i,.09,.03,.018,.02,'plastic:white',.003)) for i in range(4)]; [B(-.04+q*.08,.19,.09,.05,.015,.006*k+.004,'glow:'+('#35d07a' if k<5 else 'red')+'@3',0) for q in(0,1) for k in range(1)]
    for s in(-1,1):
        with at(s*1.5,.1): B(0,0,0,.6,.55,.85,'cloth:#17151b',.02); B(0,.02,.87,.5,.45,.62,'cloth:#17151b',.02); [ (LA(spl([(.001,-.0),(.05,.0),(.06,.02),(r*.8,.0),(r*.95,.03),(r,.03)]),'plastic:black') if 0 else None) for r in(.2,)]
        for z,r,y in((.42,.23,-.18),(1.1,.16,-.115),(1.37,.07,-.115)):
            with at(s*1.5,y+.0,z,0,90): LA(spl([(.001,.0),(r*.25,.012),(r*.32,-.02),(r*.82,.02),(r*.93,.035),(r,.012)]),'plastic:#2a2730'); T(0,0,.012,r,.012,'chrome'); T(0,0,.02,r*.86,.006,'glow:#c65bff@5')
if __name__=='__main__': main()
