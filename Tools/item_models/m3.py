import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
import m1; from m1 import chair,ped,teaglass,stool,body,stad,tray,shoe,sofa_
IT.clear()
st=lambda x,y,c='#4b2290',r=180,h=.6:stool(x,y,c,r,h,metal='chrome')
def wheels(w,d,r=.05): [ (C(sx*w/2,sy*d/2-.0,r,r,.03,'plastic:black','y'),C(sx*w/2,sy*d/2,r,r*.4,.034,'chrome','y')) for sx in(-1,1) for sy in(-1,1)]
def knob(x,y,z,r=.02,m='chrome'): C(x,y,z,r,.02,m,'y')
def neon(p,c,r=.013,e=6,cyc=False,sm=False): TU(p,r,f'glow:{c}@{e}',cyc,sm)
def cab(side,w,m,trim='chrome'):
    EXT(side,w,m,.016,'x',4); [TU([(s*(w/2+.002),a,b) for a,b in side],.009,trim,True) for s in(-1,1)]
@item(2,pitch=8)
def discoball():
    C(0,0,.55,.05,.05,'chrome'); TU([(0,0,.42),(0,0,.56)],.008,'chrome'); R=.42; R_=random.Random(2)
    LA([(.001,-R*.97)]+[(R*.97*cos(a),R*.97*sin(a)) for a in [rad(-85+k*10) for k in range(18)]]+[(.001,R*.97)],'steel',seg=40)
    for i in range(1,22):
        ph=pi*i/22; n=max(6,int(44*sin(ph)))
        for k in range(n):
            a=k*tau/n; c=R_.random(); m='mirror' if c<.62 else 'plastic:white' if c<.74 else 'glow:#ff7fc4@1.2' if c<.80 else 'glow:#7fdcff@1.2' if c<.86 else 'mirror:#8f9fc4'
            with at(R*sin(ph)*cos(a),R*sin(ph)*sin(a),R*cos(ph),math.degrees(a),0,math.degrees(ph)): B(0,0,-.004,.054,min(.056,tau*R*sin(ph)/n*.92),.008,m,.001)
    LA(spl([(.001,.44),(.05,.44),(.06,.41),(.09,.39)]),'chrome')
@item(2,yaw=30)
def lasers():
    TU([(-.75,0,1.55),(.75,0,1.55)],.022,'steel'); TU([(-.75,0,1.35),(.75,0,1.35)],.022,'steel'); [TU([(-.75+k*.25,0,1.35),(-.75+(k+.5)*.25,0,1.55),(-.75+(k+1)*.25,0,1.35)],.011,'steel') for k in range(6)]
    for s in(-1,1): TU([(s*.75,0,0),(s*.75,0,1.58)],.026,'steel'); [TU([(s*.75,0,.35),(s*.75+q[0]*.28,q[1]*.28,0)],.014,'steel') for q in((s,0),(-s*.2,1),(-s*.2,-1))]
    for x,c in((-.45,'#3dff8a'),(0,'#ff4fb4'),(.45,'#36d8ff')):
        with at(x,-.02,1.3,0,25): B(0,0,-.12,.17,.2,.15,'plastic:black',.015); C(0,-.105,-.045,.05,.03,'glow:'+c+'@7','y'); [B(0,.04+k*.03,.03,.15,.008,.02,'steel',.002) for k in range(3)]
        if not GAME: # oyunda ışını kendi çizer (#996)
            for k in(-1,0,1): TU([(x,-.12,1.22),(x+k*.34,-1.0,.05)],.0055,'glow:'+c+'@5')
@item(2)
def smokemachine():
    B(0,0,.05,.62,.36,.3,'plastic:char',.03); [B(s*.27,0,.0,.06,.32,.06,'plastic:black',.012) for s in(-1,1)]; TU([(-.24,.0,.35),(-.24,.0,.46),(.24,.0,.46),(.24,.0,.35)],.014,'chrome'); C(0,-.2,.2,.075,.08,'chrome','y',.055); C(0,-.245,.2,.045,.01,'plastic:black','y'); [B(-.16+k*.04,.0,.35,.02,.22,.008,'plastic:black',.002) for k in range(9)]; [C(.2,-.185,.12+k*.07,.014,.02,'glow:'+('red','#35d07a')[k]+'@3','y') for k in(0,1)]
    if GAME: return # sis oyunda hareketlidir (#996)
    R=random.Random(3)
    for i in range(34): t=i/34; S(-.02+R.uniform(-.28,.28)*t,-.32-t*.75,.17+R.uniform(-.12,.05)*t,.045+.12*t*R.uniform(.7,1.1),'plastic:#ece6f4',(1.15,1.1,.75),20)
def spk(x,y,z,w,h,rs):
    with at(x,y,z):
        B(0,0,0,w,.5,h,'cloth:#262330',.02); [B(sx*(w/2-.02),-.245,sz*(h-.045),.05,.02,.045,'chrome',.006) for sx in(-1,1) for sz in(0,1)]
        for zz,r in rs:
            with at(0,-.255,zz,0,90): LA(spl([(.001,-.02),(r*.25,-.015),(r*.32,-.045),(r*.80,-.012),(r*.92,.012),(r,.0)]),'plastic:#3b3747'); T(0,0,.004,r,.011,'chrome'); T(0,0,.008,r*.84,.006,'glow:#c65bff@4'); [C(r*1.0*cos(a),r*1.0*sin(a),.008,.008,.008,'chrome',seg=8) for a in [k*tau/6 for k in range(6)]]
@item(2)
def speakers():
    spk(-.36,0,0,.62,.9,((.45,.25),)); spk(-.36,.02,.92,.62,.75,((.24,.17),(.58,.1))); spk(.36,0,0,.62,.9,((.45,.25),)); spk(.36,.02,.92,.62,.5,((.25,.19),)); B(.36,.0,1.43,.5,.36,.1,'plastic:black',.01); [B(.18+k*.045,-.185,1.45,.025,.01,.012+.012*(k%4),'glow:'+('#35d07a','yellow','red')[min(2,k%4//1 if k%4<3 else 2)]+'@3',.002) for k in range(8)]
@item(2,pitch=12)
def lavalamp():
    for x,c,l in((-.17,'#ff7a2a','#ffd6a8'),(.17,'#ff4fa6','#8a6bff')):
        with at(x,0): LA(spl([(.001,0),(.105,0),(.11,.02),(.06,.13),(.055,.16),(.075,.2)]),'chrome'); LA(spl([(.074,.2),(.088,.28),(.07,.45),(.045,.6)]),f'glow:{l}@.8'); LA(spl([(.047,.6),(.04,.68),(.03,.72),(.001,.725)]),'chrome'); GAME or [S(q*.03,-.062+abs(h-.4)*.05,h,r,f'glow:{c}@1.6',(1,.8,1.25)) for q,h,r in((-.6,.27,.04),(.5,.36,.028),(-.2,.45,.034),(.3,.54,.02))] # lav oyunda hareketlidir (#996)
@item(2,pitch=10)
def vinylwall():
    EXT(rrect(1.6,1.2,.03),.05,'wood:walnut',.008,'y').location.y=.05
    for i in range(4):
        for j in range(3):
            with at(-.57+i*.38,0,.38-j*.38,0,90): 
                if (i*2+j)%5==0: B(0,0,.0,.33,.33,.02,'plastic:'+('orange','pink','teal')[j],.004); C(0,0,.02,.11,.004,'plastic:'+('cream','yellow','white')[j]); EXT([(-.13,-.13),(.13,-.13),(.0,.02)],.026,'plastic:'+('dred','navy','yellow')[j],0)
                else: C(0,0,0,.165,.012,'gloss:black',seg=64); [T(0,0,.0125,.075+k*.017,.0014,'plastic:grey',seg=56) for k in range(5)]; C(0,0,.012,.058,.003,'plastic:'+('red','yellow','cyan','pink','orange')[(i+j)%5]); C(0,0,.013,.01,.004,'plastic:black')
    B(0,-.0,.62,1.0,.06,.05,'plastic:black',.01); neon([(-.75,-.03,-.63),(.75,-.03,-.63)],'#ff4fa6')
@item(2,pitch=8)
def neonarrow():
    B(0,.05,-.33,1.5,.05,.66,'plastic:#262038',.03); TU([(a,.02,b) for a,b in rrect(1.44,.6,.05)],.008,'chrome',True)
    for k,c in enumerate(('#ff4fa6','#ffc93c','#29d3e6')):
        x=-.45+k*.4; neon([(x-.12,-.01,.2),(x+.12,-.01,0),(x-.12,-.01,-.2)],c,.017); neon([(x-.02,-.01,.2),(x+.22,-.01,0),(x-.02,-.01,-.2)],c,.009,4); [TU([(x-.12,-.01,s*.2),(x-.12,.04,s*.2)],.006,'plastic:black') for s in(-1,1)]
def arc_side(h=1.72): return [(-.36,0),(.34,0),(.34,h),(-.18,h),(-.30,h-.10),(-.24,h-.30),(-.02,h-.38),(-.10,.98),(-.40,.88),(-.42,.80),(-.34,.72)]
GAME=False # oyunda ekran resmi yok: görüntü ışıklı karelerden çizilir (#995)
INVADERS=("..r...r...r...r.",".rrr.rrr.rrr.rrr",".r.r.r.r.r.r.r.r","................","..c...c...c...c.",".ccc.ccc.ccc.ccc",".c.c.c.c.c.c.c.c","................","......y.........","................","..gg...gg...gg..","................",".......w........","......www.......")
ROAD=("......rrrr......",".....rrrrrr.....","....yyyyyyyy....","....yyyyyyyy....","................","cccccccccccccccc","......p..p......","................",".....p....p.....","....p......p....","................","...p...ww...p...","..p...wwww...p..","......r..r......")
def pix(rows,w,h):
    if not GAME: return
    cw,ch=w/len(rows[0]),h/len(rows); col=dict(r='red',c='cyan',y='yellow',g='#35d07a',p='pink',w='white')
    for j,row in enumerate(rows):
        i=0
        while i<len(row):
            k=i
            while k<len(row) and row[k]==row[i]: k+=1
            if row[i]!='.': Q(((i+k)/2-len(row)/2)*cw,-.006,(len(rows)/2-j-.5)*ch,(k-i)*cw*.9,ch*.85,'glow:'+col[row[i]]+'@1.5')
            i=k
def arcade_(x,c,scr,g,n=0):
    with at(x): 
        cab(arc_side(),.60,'gloss:'+c); 
        with at(0,-.062,1.17,0,-13): B(0,.03,-.24,.55,.05,.46,'plastic:black',.01); Q(0,-.0,0,.44,.35,'screen:'+scr+'@1.5'); pix(INVADERS if scr=='s_inv' else ROAD,.40,.31)
        with at(0,-.285,1.52,0,16): Q(0,0,0,.56,.17,'screen:'+g+'@1.6'); GAME and X('STAR RAID' if scr=='s_inv' else 'SUN RIDER',0,-.006,0,.095,'glow:'+('yellow' if scr=='s_inv' else 'pink')+'@1.6','f','BAUHS93',.002,0)
        with at(0,-.25,.94,0,18): B(0,0,0,.56,.28,.015,'plastic:black',.005); C(-.15,0,.015,.03,.01,'chrome'); TU([(-.15,0,.02),(-.15,0,.09)],.008,'chrome'); S(-.15,0,.105,.026,'gloss:red'); [LA([(.001,0),(.023,0),(.023,.012),(.016,.02),(.001,.02)],'glow:'+q+'@1.4',.02+k*.07,.02-(k%2)*.05,.015,24) for k,q in enumerate(('yellow','cyan','pink'))]
        B(0,-.345,.28,.3,.02,.34,'plastic:char',.008); [B(-.06+k*.12,-.36,.44,.07,.01,.1,'glow:red@1.2',.006) for k in(0,1)]; 
@item(2,yaw=34)
def arcade(): arcade_(-.34,'#1b4c96','s_inv','g_gold'); arcade_(.34,'#7a2fb0','s_sun','g_pinball')
@item(2)
def drinkscart():
    for z in(.18,.52,.84): B(0,0,z,.86,.46,.018,'glass:cream' if z>.3 else 'mirror:#d8c8a0',.006); ring(rrect(.88,.48,.05),z+.04,.009,'gold')
    for sx in(-1,1):
        for sy in(-1,1): TU([(sx*.41,sy*.21,.08),(sx*.41,sy*.21,.9)],.013,'gold'); S(sx*.41,sy*.21,.91,.022,'gold'); T(sx*.41,sy*.21,.055,.045,.012,'plastic:black','y'); C(sx*.41,sy*.21,.055,.034,.02,'gold','y')
    TU([(.41,-.21,.86),(.56,-.18,.95),(.56,.18,.95),(.41,.21,.86)],.014,'gold',smooth=True); [bottle(-.3+i*.1,.1,.858,('green','#a8480c','#7a1220','#c98a14','#1b4c96')[i],.95,h=.28+.03*(i%2)) for i in range(5)]
    LA(spl([(.001,.86),(.07,.86),(.09,.94),(.1,1.02),(.09,1.02),(.08,.95),(.001,.88)]),'chrome',.27,.05); bottle(.27,.06,.9,'green',.9,'gold',.3); [flute(-.3+k*.075,-.12,.858,1.1) for k in range(5)]; [tumbler(-.28+k*.1,-.05+(k%2)*.12,.538,('orange','#c23a5a','yellow')[k%3],1.1) for k in range(6)]; [bottle(-.25+k*.17,0,.198,('#5b1320','green')[k%2],.9) for k in range(4)]
@item(2)
def atm():
    B(0,0,0,.62,.55,.12,'plastic:char',.01); EXT([(-.27,.1),(.27,.1),(.27,1.55),(-.12,1.55),(-.19,1.38),(-.19,1.05),(-.27,.95)],.62,'plastic:#e2dccb',.02,'x',4); B(0,-.24,1.4,.62,.12,.24,'glow:teal@1.1',.02); X('CASH 24H',0,-.31,1.52,.105,'plastic:white','f','bahn',.003,.001)
    with at(0,-.20,1.2): B(0,0,-.13,.4,.03,.27,'plastic:black',.012); Q(-.06,-.018,.01,.24,.19,'glow:#1d3f9a@.9'); X('HELLO',-.06,-.022,.05,.05,'glow:#bfe8ff@2','f','mono',.001,0); X('INSERT CARD',-.06,-.022,-.02,.026,'glow:#bfe8ff@2','f','mono',.001,0); [B(.13,-.02,.06-k*.045,.05,.012,.03,'plastic:grey',.004) for k in range(4)]
    with at(0,-.255,.99,0,35): B(0,0,0,.5,.12,.02,'steel',.006); [B(-.12+(k%3)*.04,.03-(k//3)*.03,.02,.032,.022,.008,'plastic:white',.002) for k in range(12)]; [B(.02+0*k,.03-k*.03,.02,.05,.022,.008,'plastic:'+('red','yellow','green')[k],.002) for k in range(3)]; B(.17,0,.02,.1,.02,.01,'glow:#35d07a@3',.002)
    B(0,-.275,.72,.36,.03,.09,'plastic:black',.008); [B(0,-.30-k*.008,.745,.2,.09,.003,'plastic:#4c8a5c',.001,k*2) for k in range(4)]; B(0,-.28,.3,.42,.012,.28,'plastic:teal',.006)
@item(2)
def queuebench():
    L=1.7; B(0,.05,0,L-.24,.34,.11,'plastic:black',.008); B(0,.02,.1,L,.5,.24,'gloss:#2b1d42',.02); neon([(-L/2+.04,-.245,.1),(L/2-.04,-.245,.1)],'#ff4fa6',.012); 
    for i in range(3):
        with at(-L/2+(i+.5)*L/3,-.02,.33): CUSH(L/3-.012,.5,.13,'velvet:#643e9c',4,4,'gold',.03)
        with at(-L/2+(i+.5)*L/3,.24,.66,0,80): CUSH(L/3-.012,.5,.1,'velvet:#643e9c',4,4,'gold',.03)
    B(0,.33,.1,L,.06,.84,'gloss:#2b1d42',.02); TU([(-L/2,.3,.95),(L/2,.3,.95)],.014,'gold')
@item(2,yaw=32)
def monitordesk():
    B(0,.0,.70,1.6,.62,.05,'woodx:walnut',.012); [B(s*.74,0,0,.05,.56,.7,'plastic:char',.008) for s in(-1,1)]; B(.5,-.02,.05,.44,.52,.64,'plastic:grey',.012); [ (B(.5,-.285,.1+k*.2,.4,.012,.18,'plastic:#6c7785',.006),B(.5,-.30,.2+k*.2,.12,.02,.015,'chrome',.004)) for k in range(3)]
    B(0,.24,1.0,1.56,.05,.98,'plastic:char',.01); [TU([(s*.6,.24,.75),(s*.6,.24,1.02)],.02,'steel') for s in(-1,1)]
    for i in range(3):
        for j in range(2):
            with at(-.5+i*.5,.12,1.06+j*.46): B(0,.05,0,.46,.3,.41,'plastic:#4a4754',.02); GRID(.37,.3,12,10,lambda a,b:(a-.02,-.105-.012*(1-(5.4*a*a+8*b*b)),.215+b),f'screen:s_cam{(i+j*3)%5+1}@1.2',80,uv=True); C(.195,-.105,.06,.012,.012,'glow:#35d07a@4','y')
    with at(-.2,-.1,.75,0,8): B(0,0,0,.52,.24,.04,'plastic:black',.01); [B(-.2+(k%8)*.04,.06-(k//8)*.045,.04,.028,.03,.012,'glow:'+('red','yellow','#35d07a','cyan')[k%4]+'@.9' if k%3==0 else 'plastic:grey',.003) for k in range(24)]; TU([(.18,-.02,.04),(.18,-.02,.11)],.008,'chrome'); S(.18,-.02,.125,.022,'plastic:black')
    LA(spl([(.001,.75),(.04,.75),(.042,.84),(.036,.84),(.034,.77),(.001,.765)]),'gloss:white',.35,-.12); B(.62,-.05,.75,.18,.24,.02,'plastic:cream',.003,12); chair(-.05,-.72,0,'#27385c')
@item(2,pitch=14)
def doorscanner():
    for s in(-1,1): B(s*.46,0,0,.1,.5,2.05,'plastic:#e2dccb',.02); B(s*.46,-.0,.0,.13,.56,.1,'plastic:char',.01); [B(s*.46,-.255,.3+k*.22,.03,.012,.16,'glow:'+('#35d07a' if k<6 else 'red')+'@2.4',.004) for k in range(7)]
    B(0,0,2.05,1.04,.5,.18,'plastic:#e2dccb',.03); B(0,-.255,2.09,.5,.012,.1,'plastic:black',.004); X('WALK SLOWLY',0,-.264,2.14,.06,'glow:#35d07a@3','f','mono',.001,0); B(0,0,0,.82,.6,.02,'cloth:char',.004); [C(s*.3,-.26,2.14,.03,.02,'glow:red@4','y') for s in(-1,1)]
    B(.86,-.05,.0,.36,.4,.72,'plastic:char',.012); B(.86,-.05,.72,.4,.44,.03,'chrome',.006); LA(spl([(.001,.75),(.13,.752),(.16,.79),(.15,.79),(.12,.765),(.001,.762)]),'plastic:#3e76b5',.86,-.05); [B(.84+k*.03,-.05,.765,.012,.05,.008,'gold',.002,k*40) for k in range(3)]
@item(2)
def shuffler():
    if GAME: # oyunda masanın üstünde durur: yalnız makine (#999)
        with at(.05,-.03,-.03): shufflerbody()
        return
    EXT(rrect(.95,.7,.05),.03,'wood:walnut',.008); DEC(rrect(.89,.64,.03),.031,'felt:#0f5a38',1,1); shufflerbody()
    [card(-.12+k*.16,-.23+.02*k,.034,('A','K','9')[k],('red','black','red')[k],-14+k*13,s=1.5) for k in range(3)]; heap(.28,.12,.033,'rbg',[8,5,10],.055)
def shufflerbody():
    B(-.05,.03,.03,.42,.32,.13,'plastic:char',.02); B(-.05,.05,.16,.17,.22,.02,'plastic:black',.004); [card(-.05,.06,.17+k*.0035,back=True,rz=k*.8,s=1.4) for k in range(16)]; B(-.05,-.13,.07,.2,.012,.05,'plastic:black',.003); X('SHUFFLE',-.05,-.138,.095,.032,'glow:#35d07a@3','f','mono',.001,0); C(.1,.0,.16,.018,.012,'glow:red@3')
@item(2,pitch=12)
def numberboard():
    LA(spl([(.001,0),(.2,0),(.21,.025),(.05,.06),(.03,.1),(.028,1.0)]),'brass'); B(0,0,.95,.42,.12,1.25,'plastic:black',.02); TU([(a,-.066,1.575+b) for a,b in rrect(.40,1.23,.02)],.009,'gold',True); X('ROULETTE',0,-.07,2.11,.062,'gold','f','sans',.002,0)
    if GAME: return # sayılar oyunda ruletten gelir (#999)
    for k,(n,c) in enumerate(((17,'black'),(32,'red'),(0,'green'),(5,'red'),(26,'black'),(19,'red'))): B(0,-.062,1.87-k*.165,.32,.015,.145,'glow:'+{'black':'#2a2833','red':'#d3303c','green':'#2b9a5c'}[c]+'@.8',.01); X(str(n),{'black':-.07,'red':.07,'green':0}[c]*.9,-.072,1.942-k*.165,.125,'glow:#fff3d0@1.4','f','sans',.002,0)
    B(0,-.062,.99,.32,.012,.05,'glow:#ffb03c@1.2',.004)
@item(2)
def cleaningcart():
    B(0,0,.13,1.0,.46,.05,'plastic:grey',.015); wheels(.84,.36,.06); [TU([(s*.46,q*.2,.15),(s*.46,q*.2,.9)],.014,'chrome') for s in(-1,1) for q in(-1,1)]; [B(0,0,z,.94,.44,.025,'plastic:grey',.01) for z in(.55,.88)]
    EXT([(.02+a,b) for a,b in rrect(.42,.42,.05)],.34,'plastic:#e0b030',.02).location.z=.18; LA(spl([(.001,.18),(.17,.18),(.2,.5),(.21,.5),(.18,.2)]),'plastic:#e0b030',-.28,0) if 0 else None
    with at(.70,0): LA(spl([(.16,.3),(.2,.4),(.2,.8),(.17,.9)]),'cloth:#3e76b5',sy=.95); T(0,0,.9,.18,.014,'chrome')
    with at(-.7,.0): LA([(.001,.0),(.15,.0),(.18,.3),(.17,.3),(.14,.03),(.001,.02)],'plastic:#e0b030'); TU([(.02,.0,.05),(-.05,.05,1.35)],.013,'wood:oak'); [TU([(.02,0,.33),(.02+.1*cos(a),.1*sin(a),.2),(.02+.13*cos(a),.13*sin(a),.05)],.013,'cloth:white',smooth=True) for a in [k*tau/12 for k in range(12)]]
    for k,c in enumerate(('#3e76b5','pink','green','orange')):
        with at(-.33+k*.14,.05,.905): LA(spl([(.001,0),(.04,0),(.042,.13),(.018,.17),(.016,.2)]),'plastic:'+c); B(0,-.02,.2,.03,.08,.035,'plastic:white',.008)
    [LA([(.02,0),(.055,0),(.055,.11),(.02,.11)],'plastic:white',.28+(k%2)*.12,(k//2-.5)*.14,.905) for k in range(4)]; B(-.1,.0,.575,.3,.26,.07,'cloth:#de8199',.02); B(-.1,.0,.645,.3,.26,.06,'cloth:white',.02)
@item(2)
def toolcabinet():
    B(0,0,.12,.8,.48,.82,'gloss:red',.02); wheels(.66,.36,.055); B(0,0,.94,.84,.52,.03,'plastic:char',.01)
    for k,h in enumerate((.2,.16,.13,.1,.1)): z=.15+sum((.2,.16,.13,.1,.1)[:k])+k*.013; B(0,-.245,z,.74,.012,h,'gloss:#d8424c',.008); TU([(-.28,-.265,z+h-.03),(.28,-.265,z+h-.03)],.011,'chrome')
    with at(-.12,.0,.97,18): B(0,0,.0,.06,.42,.02,'chrome',.006); T(0,.22,.012,.04,.016,'chrome'); T(0,-.22,.012,.04,.016,'chrome')
    with at(.18,.02,.985,-30): C(0,-.16,0,.022,.17,'plastic:yellow','y'); C(0,.06,0,.007,.26,'chrome','y')
    with at(.0,.12,.99,70): TU([(0,-.16,0),(0,.1,0)],.014,'wood:oak'); C(-.05,.12,0,.025,.1,'steel','x')
    B(.28,.14,.97,.2,.16,.11,'plastic:#3e76b5',.015); TU([(.2,.14,1.08),(.2,.14,1.13),(.36,.14,1.13),(.36,.14,1.08)],.01,'plastic:black')
@item(2)
def smokefilter():
    B(0,0,.05,.52,.42,1.0,'plastic:#e9e4d6',.05,seg=5); B(0,0,0,.44,.34,.06,'plastic:char',.01); [B(0,-.212,.3+k*.055,.4,.012,.022,'plastic:#b9b3a4',.006) for k in range(8)]; B(0,-.212,.86,.34,.012,.1,'plastic:black',.012); [C(-.11+k*.055,-.222,.91,.014,.01,'glow:'+('#35d07a' if k<3 else '#2a4a38')+'@2','y') for k in range(5)]; [B(0,-.1+k*.05,1.05,.38,.02,.012,'plastic:char',.003) for k in range(5)]
    if GAME: return # duran buğu oyunda çizilmez
    R=random.Random(1); [TU([(-.14+k*.14,0,1.12),(-.18+k*.16,0,1.24),(-.12+k*.12,0,1.36),(-.17+k*.15,0,1.46)],.011,'glow:#bfeaf5@1',smooth=True) for k in range(3)]
@item(2,pitch=8)
def licenceframe():
    EXT(rrect(1.0,.8,.02),.05,'wood:mahog',.016,'y'); TU([(a,-.03,b) for a,b in rrect(.87,.67,.01)],.012,'gold',True); Q(0,-.027,0,.85,.65,'img:licence'); 
    with at(.34,-.05,-.27,0,90): LA([(.001,0),(.09,0),(.1,.01),(.08,.02),(.001,.02)],'gloss:green',seg=18); EXT([((.045,.02)[k%2]*cos(k*pi/5+pi/2),(.045,.02)[k%2]*sin(k*pi/5+pi/2)) for k in range(10)],.03,'gold',.002); [B(q*.035,-.13,0,.045,.13,.006,'cloth:green',.001,q*10) for q in(-1,1)]
@item(2)
def shoeshine():
    B(0,.05,0,.85,1.0,.3,'wood:mahog',.015); B(0,-.5,0,.62,.24,.15,'wood:mahog',.012); TU([(-.4,-.44,.31),(.4,-.44,.31)],.012,'gold'); B(0,.2,.3,.66,.56,.24,'wood:walnut',.015)
    with at(0,.18,.54): CUSH(.6,.54,.12,'leather:#7a1220',4,4,'gold',.03)
    with at(0,.46,.98,0,80): CUSH(.6,.72,.12,'leather:#7a1220',4,5,'gold',.03)
    B(0,.55,.3,.7,.06,1.12,'wood:walnut',.03); [ (TU([(s*.34,.48,.92),(s*.36,.2,.92),(s*.36,-.04,.86),(s*.35,-.06,.5)],.026,'wood:walnut',smooth=True)) for s in(-1,1)]
    for s in(-1,1): LA(spl([(.05,0),(.018,.03),(.016,.14),(.03,.16)]),'gold',s*.17,-.24,.3); B(s*.17,-.26,.46,.085,.27,.025,'gold',.012)
    B(.55,-.35,0,.24,.36,.2,'wood:oak',.012); TU([(.55,-.5,.2),(.55,-.5,.3),(.55,-.2,.3),(.55,-.2,.2)],.012,'wood:oak'); [C(.5+k*.09,-.35,.2,.035,.03,'gloss:'+('black','#7a4a20')[k]) for k in(0,1)]
# ---- yeni 80'ler
@item(2,pitch=30,yaw=32)
def pinball():
    for s in(-1,1): TU([(s*.27,-.62,0),(s*.27,-.62,.74)],.022,'chrome'); TU([(s*.27,.5,0),(s*.27,.5,.82)],.022,'chrome')
    with at(0,0,.72,0,7):
        B(0,-.05,0,.62,1.22,.2,'gloss:#4b2290',.015); [B(s*.295,-.05,.18,.03,1.22,.06,'gloss:#4b2290',.004) for s in(-1,1)]; B(0,-.645,.18,.62,.03,.06,'gloss:#4b2290',.004); [TU([(s*.31,-.66,.245),(s*.31,.56,.245)],.014,'chrome') for s in(-1,1)]; TU([(-.31,-.66,.245),(.31,-.66,.245)],.014,'chrome'); B(0,-.05,.2,.55,1.14,.004,'plastic:#1b2a6a',0)
        [ (C(x,y,.205,.05,.035,'plastic:white'),C(x,y,.24,.055,.012,'glow:'+c+'@2')) for x,y,c in((-.1,.25,'red'),(.1,.3,'yellow'),(.0,.1,'cyan'))]
        for s in(-1,1): 
            with at(0,0,.205): EXT([(s*.17,-.44),(s*.05,-.5),(s*.045,-.475),(s*.17,-.40)],.03,'plastic:yellow',.004); TU([(s*.24,-.2,.02),(s*.19,-.36,.02),(s*.24,-.3,.02)],.008,'plastic:red',True)
        TU([(-.22,.4,.23),(-.24,.0,.27),(-.1,-.12,.27),(.12,-.05,.25),(.2,.3,.22)],.012,'chrome',smooth=True); [C(-.2+(k%5)*.1,-.05-(k//5)*.12,.204,.017,.004,'glow:'+('yellow','pink','cyan','#35d07a','orange')[k%5]+'@2.5') for k in range(10)]; S(.14,-.2,.222,.018,'chrome'); [EXT([(-.02,0),(.02,0),(.02,.06),(-.02,.06)],.004,'plastic:'+c,0,'y').matrix_world for c in()]; [B(-.18+k*.05,.02,.204,.03,.008,.05,'plastic:'+('red','white')[k%2],.002) for k in range(5)]
        X('NIGHT RIDER',-.315,-.05,.1,.14,'glow:#ffc93c@1','f','BAUHS93',.002,0).matrix_world=ST[-1]@Matrix.Translation((.314,-.05,.11))@Matrix.Rotation(pi/2,4,'Z')@Matrix.Rotation(pi/2,4,'X')
    B(0,.56,.96,.66,.18,.68,'gloss:#4b2290',.015); Q(0,.462,1.31,.58,.52,'screen:g_pinball@1.5')
    if GAME:
        with at(0,.458,1.24): pix(ROAD[:10],.44,.3)
        X('NIGHT RIDER',0,.452,1.47,.085,'glow:yellow@1.5','f','BAUHS93',.002,0)
    TU([(a,.46,1.31+b) for a,b in rrect(.6,.56,.01)],.01,'chrome',True); C(.2,-.7,.78,.02,.08,'chrome','y')
@item(2,yaw=30)
def photobooth():
    B(0,0,0,1.5,.78,.1,'plastic:char',.01); B(-.36,.0,.1,.74,.74,1.85,'gloss:#de6f9f',.02); B(.37,.34,.1,.76,.06,1.85,'gloss:#de6f9f',.01); B(.72,0,.1,.06,.74,1.85,'gloss:#de6f9f',.01); B(0,0,1.95,1.54,.8,.26,'glow:#fff0d0@.9',.03); X('PHOTOS',0,-.41,2.08,.22,'gloss:#c22a6a','f','BAUHS93',.006,.002); C(.35,.08,.1,.16,.42,'chrome'); C(.35,.08,.5,.18,.07,'leather:black')
    with at(.35,-.3): CLOTH(.66,1.25,8,.025,'velvet:#3e76b5',.66); TU([(-.36,0,1.9),(.36,0,1.9)],.014,'chrome')
    B(-.36,-.375,1.0,.5,.02,.6,'plastic:cream',.01); [ (B(-.5+(k%4)*.095,-.39,1.32-(k//4)*.24,.08,.006,.2,'plastic:white',.001),Q(-.5+(k%4)*.095,-.395,1.43-(k//4)*.24,.066,.08,f'img:win{k%6}')) for k in range(8)]; B(-.36,-.39,.62,.2,.03,.2,'chrome',.01); B(-.36,-.4,.66,.14,.02,.12,'plastic:black',.004); bulbs([(-.7+k*.14,-.42,2.22) for k in range(11)],r=.022)
@item(2,pitch=14)
def cigmachine():
    B(0,0,.12,.82,.42,1.4,'wood:walnut',.02); [LA([(.02,0),(.028,.12)],'chrome',sx*.34,sy*.15) for sx in(-1,1) for sy in(-1,1)]; B(0,-.215,.98,.74,.02,.46,'plastic:black',.006); Q(0,-.23,1.36,.7,.16,'screen:g_smoke@1.1'); cs=('red','white','#c98a2c','#1b4c96','green','#7a2a14','black','cream')
    for k in range(8): x=-.31+k*.089; B(x,-.225,1.04,.074,.03,.17,'plastic:'+cs[k],.003); B(x,-.243,1.13,.074,.004,.04,'plastic:'+('white','red','cream','white','gold','cream','red','dred')[k],.001) if k!=4 else None; TU([(x,-.21,.88),(x,-.27,.88)],.008,'chrome'); S(x,-.28,.88,.02,'plastic:cream' if k%2 else 'chrome')
    B(0,-.22,.3,.6,.05,.13,'chrome',.012); B(0,-.245,.325,.54,.02,.08,'plastic:black',.004); B(.3,-.22,.55,.1,.02,.16,'chrome',.01); B(.3,-.235,.62,.04,.01,.006,'plastic:black',0); X('PULL',-.15,-.217,.66,.08,'gold','f','ROCKEB',.002,.001)
@item(2,yaw=30,pitch=12)
def videowall():
    scr=('s_sun','s_heart','s_kar','s_news','s_ball','s_sun','s_heart','s_race','s_vpoker')
    B(0,.28,.0,2.0,.1,1.75,'plastic:char',.01); B(0,.05,0,2.0,.6,.14,'plastic:black',.01)
    for i in range(3):
        for j in range(3):
            with at(-.66+i*.66,0,.14+j*.53,0,0): B(0,.06,0,.63,.5,.51,'plastic:#4a4754',.025); B(0,-.195,.02,.6,.02,.47,'plastic:black',.012); GRID(.5,.4,14,12,lambda a,b:(a,-.207-.016*(1-(4*a*a/.25+4*b*b/.16)/2),.265+b),f'screen:{scr[i+j*3]}@1.5',80,uv=True)
    lamp((0,-.9,.8),8,'#d07aff')
@item(2,pitch=10)
def neonpalm():
    B(0,.05,-.62,1.3,.05,1.35,'plastic:#231c3a',.04); T(.18,0,.12,.30,.012,'glow:#ffb03c@6','y'); neon([(-.5,0,-.45),(.55,0,-.45)],'#36d8ff'); neon([(-.42,0,-.53),(.42,0,-.53)],'#36d8ff',.01)
    neon([(-.2,-.02,-.44),(-.16,-.02,-.15),(-.2,-.02,.12),(-.1,-.02,.3)],'#ff7a4a',.016,6,sm=True)
    for a,l in((10,.42),(48,.36),(100,.26),(140,.36),(172,.42),(205,.34),(-25,.34)): r=rad(a); x,z=-.1,.3; neon([(x,-.025,z),(x+l*.55*cos(r),-.025,z+l*.55*sin(r)+.09),(x+l*cos(r),-.025,z+l*sin(r)-.10)],'#35e07a',.014,5,sm=True)
    TU([(.5,.02,-.55),(.55,.03,-.62)],.006,'plastic:black')
@item(2,pitch=12)
def mirrorwall():
    B(0,.04,0,1.6,.06,1.9,'plastic:black',.01)
    for i in range(5):
        for j in range(6):
            c='mirror:#c9a78a' if (i+j)%2 else 'mirror:#8d7a78'; x,z=-.64+i*.32,.16+j*.315
            with at(x,0,z,0,90): EXT(rrect(.312,.307,.004),.014,c,.012)
            C(x+.16,-.012,z+.157,.012,.012,'gold','y',seg=16) if i<4 and j<5 else None
    TU([(-.82,.0,0),(-.82,0,1.92),(.82,0,1.92),(.82,0,0)],.022,'gold'); B(0,-.12,0,1.5,.22,.42,'gloss:black',.02); LA(spl([(.001,.42),(.08,.42),(.1,.55),(.05,.7),(.07,.76)]),'gloss:pink',-.45,-.12); [TU([(-.45,-.12,.74),(-.45+cos(a)*.1,-.12+sin(a)*.05,1.0),(-.45+cos(a)*.26,-.12+sin(a)*.12,1.12)],.008,'plastic:#e9d6bb',smooth=True) for a in [k*tau/9 for k in range(9)]]; tumbler(.3,-.12,.42,'#c23a5a',1.3); lamp((0,-.7,1.2),8,'#ff9acb')
@item(2,pitch=30)
def banquette():
    R1,R2=.62,1.18; a0,a1=rad(-20),rad(200); n=15
    def seg(r0,r1,z,h,m,b=.02): P_=[(r1*cos(a0+(a1-a0)*k/40),r1*sin(a0+(a1-a0)*k/40)) for k in range(41)]+[(r0*cos(a1+(a0-a1)*k/40),r0*sin(a1+(a0-a1)*k/40)) for k in range(41)]; o=EXT(P_,h,m,b); o.matrix_world=ST[-1]@Matrix.Translation((0,0,z)); return o
    seg(R1+.05,R2,.0,.12,'gloss:black'); seg(R1,R2,.12,.2,'velvet:#643e9c',.03); seg(R1,R2-.12,.32,.12,'velvet:#7a4fb0',.045); seg(R2-.06,R2+.03,.12,.78,'gloss:#2b1d42',.02)
    for k in range(n): a=a0+(a1-a0)*(k+.5)/n; S((R2-.13)*cos(a),(R2-.13)*sin(a),.64,.1,'velvet:#643e9c',(1.0,1.0,2.4),20)
    for k in range(n-1): a=a0+(a1-a0)*(k+1)/n; S((R2-.16)*cos(a),(R2-.16)*sin(a),.62,.016,'gold')
    TU([((R2-.02)*cos(a0+(a1-a0)*k/40),(R2-.02)*sin(a0+(a1-a0)*k/40),.91) for k in range(41)],.016,'gold'); TU([((R1-.0)*cos(a0+(a1-a0)*k/40),(R1-.0)*sin(a0+(a1-a0)*k/40),.1) for k in range(41)],.013,'glow:#ff4fa6@6')
    LA(spl([(.001,0),(.2,0),(.2,.02),(.04,.05),(.035,.5)]),'chrome'); C(0,0,.5,.36,.03,'marble:#33323d'); T(0,0,.515,.36,.012,'gold'); LA(spl([(.05,.53),(.075,.56),(.06,.63)]),'glow:#ffb36a@4'); flute(.15,-.1,.53,1.3); flute(-.12,-.14,.53,1.3); LA(spl([(.001,.53),(.07,.53),(.1,.68),(.09,.68),(.001,.56)]),'chrome',-.1,.14); bottle(-.1,.14,.58,'green',1,'gold',.3)
@item(2,pitch=32)
def cocktailarcade():
    B(0,0,.0,.5,.4,.08,'plastic:char',.01); B(0,0,.08,.62,.56,.52,'wood:walnut',.015); EXT(rrect(.95,.7,.1),.05,'plastic:black',.012).location.z=.6; ring(rrect(.95,.7,.1),.625,.014,'chrome'); Q(0,0,.652,.46,.36,'screen:s_inv@1.5',0,-90)
    with at(0,0,.654,0,-90): pix(INVADERS,.42,.32)
    for s in(-1,1): B(s*.0,s*.335,.5,.5,.1,.06,'plastic:char',.012); C(-.1,s*.40,.54,.012,.05,'chrome','y'); S(-.1,s*.44,.54,.022,'gloss:red'); [C(.05+k*.07,s*.39,.54,.016,.03,'glow:'+('yellow','cyan')[k]+'@1.5','y') for k in(0,1)]
    B(.26,-.29,.2,.08,.02,.2,'chrome',.006); tumbler(.37,-.2,.65,'#3e9ac0',1.1); tumbler(-.38,.2,.65,'orange',1.1); st(0,-.78,'#c0408a',180,.42); st(0,.8,'#c0408a',0,.42)
@item(2,pitch=14)
def gogocage():
    C(0,0,0,.72,.28,'gloss:black'); T(0,0,.05,.725,.016,'glow:#ff4fa6@6'); T(0,0,.27,.72,.02,'gold'); C(0,0,.28,.68,.02,'mirror:#8d7bb0')
    [TU([(.68*cos(a),.68*sin(a),.28),(.68*cos(a),.68*sin(a),1.75),(.55*cos(a),.55*sin(a),2.05),(.1*cos(a),.1*sin(a),2.3)],.012,'gold',smooth=True) for a in [k*tau/18 for k in range(18)] if not(-1.95<((a+pi)%tau-pi)<-1.0)]; [TU([(.68*cos(a),.68*sin(a),z) for a in [rad(-55+k*8.4) for k in range(36)]],.014,'gold') for z in(.75,1.75)]
    S(0,0,2.34,.07,'gold'); C(0,0,.3,.025,1.98,'chrome'); lamp((0,0,1.9),16,'#ff6ab8'); LA(spl([(.05,2.12),(.12,2.05),(.13,2.0)]),'glow:#ff9ad0@4')
@item(2,yaw=30)
def karaoke():
    B(0,.1,0,1.9,1.1,.2,'gloss:#2b1d42',.02); neon([(-.94,-.46,.1),(.94,-.46,.1)],'#29d3e6'); bulbs([(-.86+k*.172,-.47,.17) for k in range(11)],r=.018)
    with at(-.5,.3,.2): B(0,0,0,.72,.5,.55,'plastic:char',.02); B(0,-.02,.57,.66,.46,.54,'plastic:#4a4754',.025); GRID(.52,.42,14,12,lambda a,b:(a,-.255-.014*(1-(4*a*a/.27+4*b*b/.18)/2),.84+b),'screen:s_kar@1.6',80,uv=True); B(0,-.255,.32,.5,.01,.12,'plastic:black',.004); X('07',-.12,-.263,.38,.08,'glow:red@3','f','mono',.001,0); [knob(.05+k*.07,-.265,.38,.022) for k in range(3)]; B(0,-.255,.08,.52,.01,.16,'cloth:black',.004)
    with at(.25,-.05,.2): LA(spl([(.001,0),(.15,0),(.15,.02),(.03,.04),(.012,.06),(.012,1.1)]),'chrome'); 
    with at(.25,-.05,1.28,0,-55): LA(spl([(.012,0),(.02,.12),(.026,.15)]),'plastic:black'); S(0,0,.18,.038,'steel')
    spk(.72,.35,.2,.42,.95,((.3,.17),(.7,.11)))
@item(2)
def synth():
    for s in(-1,1): TU([(-.42,s*.17,0),(.42,s*.17,.72)],.018,'plastic:black'); TU([(.42,s*.17,0),(-.42,s*.17,.72)],.018,'plastic:black')
    def kb(z,y,w,c,n):
        with at(0,y,z,0,6): B(0,0,0,w,.32,.075,'plastic:'+c,.012); B(0,-.07,.07,w-.12,.15,.012,'plastic:black',.002); kw=(w-.14)/n; [B(-w/2+.07+(k+.5)*kw,-.07,.078,kw-.003,.145,.016,'plastic:white',.002) for k in range(n)]; [B(-w/2+.07+(k+1)*kw,-.04,.09,kw*.55,.09,.018,'plastic:black',.002) for k in range(n-1) if k%7 not in(2,6)]; [knob for _ in()]; [LA([(.001,0),(.011,0),(.011,.016),(.001,.017)],'plastic:grey',-w/2+.12+k*.045,.09,.075,14) for k in range(9)]; B(.12,.09,.075,.18,.05,.004,'glow:#35d07a@1.5',.001); [B(.28+k*.045,.09,.075,.03,.05,.01,'glow:'+('red','orange','yellow','cyan','pink')[k%5]+'@1',.002) for k in range(int((w/2-.34)/.045))]
    kb(.72,-.02,1.2,'#d8d2c0',24); kb(.95,.13,.98,'#33323d',19); [TU([(s*.4,.2,.75),(s*.4,.26,.97)],.014,'plastic:black') for s in(-1,1)]
@item(2,yaw=34)
def popcorn():
    B(0,0,.55,.75,.6,.05,'gloss:red',.01); [TU([(-.32,s*.24,.55),(-.32,s*.24,.12)],.02,'chrome') for s in(-1,1)]; [ (T(.12,s*.3,.3,.29,.014,'plastic:black','y'),T(.12,s*.3,.3,.27,.012,'gold','y'),[TU([(.12,s*.3,.3),(.12+.27*cos(a),s*.3,.3+.27*sin(a))],.006,'gold') for a in [k*tau/10 for k in range(10)]],C(.12,s*.3,.3,.035,.04,'gold','y')) for s in(-1,1)]
    B(0,0,.6,.72,.56,.1,'gloss:red',.01); [TU([(sx*.33,sy*.25,.7),(sx*.33,sy*.25,1.36)],.014,'gold') for sx in(-1,1) for sy in(-1,1)]; B(0,0,.7,.64,.48,.66,'glass',.002); R=random.Random(5); [S(R.uniform(-.29,.29),R.uniform(-.21,.21),.71+R.uniform(0,.2)*(1-0.5*R.random()),.03,'plastic:'+R.choice(('#fff2cc','#fbe3a0','#fffaf0')),(1,1,.8),8) for _ in range(300)]
    LA(spl([(.001,1.05),(.1,1.05),(.12,1.18),(.1,1.2)]),'chrome'); TU([(0,0,1.18),(0,0,1.36)],.01,'chrome'); B(0,0,1.36,.76,.6,.05,'gloss:red',.012); 
    for k in range(9): B(-.32+k*.08,-.31,1.30,.08,.012,.07,'plastic:'+('red','white')[k%2],.004)
    EXT([(-.38,-.3),(.38,-.3),(.2,.0+.2),(-.2,.2)],.001,'gloss:red') if 0 else None; LA([(.42,0),(.12,.2),(.04,.23),(.001,.25)],'gloss:red',0,0,1.41,4,sx=1.15,sy=.95); X('POPCORN',0,-.31,.65,.085,'gold','f','ROCKEB',.003,.001); lamp((0,0,1.25),4,'#ffd79a'); TU([(-.36,-.24,.9),(-.55,-.24,.95),(-.55,.24,.95),(-.36,.24,.9)],.014,'chrome',smooth=True)
@item(2,pitch=32)
def airhockey():
    B(0,0,.5,1.9,1.0,.28,'gloss:#3e76b5',.03); [B(s*.7,0,0,.22,.7,.5,'plastic:black',.03) for s in(-1,1)]; EXT(rrect(1.78,.88,.12),.004,'plastic:white',0).location.z=.782; ring(rrect(1.84,.94,.14),.80,.03,'chrome'); neon([(a,b,.835) for a,b in rrect(1.86,.96,.14)],'#ff4fa6',.009,5,True); B(0,0,.787,.02,.86,.001,'plastic:red',0); T(0,0,.788,.16,.007,'plastic:red'); [T(s*.75,0,.788,.14,.006,'plastic:#3e76b5') for s in(-1,1)]; [B(s*.905,0,.77,.05,.34,.04,'plastic:black',.004) for s in(-1,1)]
    for x,y,c in((-.6,.1,'red'),(.55,-.12,'green')): LA(spl([(.001,0),(.07,0),(.075,.02),(.05,.03),(.022,.035),(.022,.07),(.001,.08)]),'plastic:'+c,x,y,.788)
    C(-.12,-.16,.788,.045,.014,'plastic:yellow'); TU([(-.0,.48,.78),(0,.48,1.45),(0,0,1.45)],.022,'chrome'); B(0,0,1.36,.4,.1,.2,'plastic:black',.015); X('3 : 5',0,-.055,1.46,.13,'glow:red@3','f','mono',.001,0)
@item(2,pitch=10)
def bubblelamp():
    for x,c in((-.32,'#29d3e6'),(0,'#ff4fa6'),(.32,'#ffc93c')):
        C(x,0,0,.13,.14,'gloss:black'); C(x,0,1.6,.13,.09,'gloss:black'); C(x,0,.14,.1,1.46,f'glow:{c}@.75'); T(x,0,.15,.105,.012,'chrome'); T(x,0,1.59,.105,.012,'chrome'); R=random.Random(int(x*100)+50); GAME or [S(x+R.uniform(-.075,.075),-.085+R.uniform(0,.02),R.uniform(.2,1.55),R.uniform(.01,.024),'glow:#ffffff@1.6',seg=12) for _ in range(30)]
@item(2,yaw=32,pitch=16)
def glassblocks():
    R=random.Random(4)
    for i in range(9):
        for j in range(5):
            a=rad(150+i*15); r=1.0; c=('#8fe0ea','#e6a0d0','#b7a6ee')[(i+j)%3]
            with at(r*cos(a),r*sin(a)+0,.1+j*.215,math.degrees(a)+90): B(0,0,0,.235,.1,.2,f'glow:{c}@.55',.03); B(0,-.052,.045,.15,.01,.11,f'glow:{c}@1.1',.02)
    TU([(1.07*cos(rad(140+k*5)),1.07*sin(rad(140+k*5)),.05) for k in range(29)],.03,'chrome'); P_=[(1.16*cos(rad(142+k*4.9)),1.16*sin(rad(142+k*4.9))) for k in range(29)]; P_+= [(.8*cos(rad(142+k*4.9)),.8*sin(rad(142+k*4.9))) for k in range(28,-1,-1)]; EXT(P_,.05,'gloss:black',.015).location.z=1.19; EXT(P_,.08,'gloss:black',.01)
    [tumbler(.98*cos(rad(q)),.98*sin(rad(q)),1.24,c,1.3) for q,c in((205,'#c23a5a'),(228,'yellow'),(250,'#29a3c6'))]
@item(2)
def memphis():
    GRID(1.5,1.5,30,30,lambda x,y:(x,y,.01+.003*sin(x*5)),'img:memphis',60,.012,True)
    with at(-.32,.32): C(0,0,.01,.16,.05,'plastic:black'); S(0,0,.14,.09,'plastic:yellow'); C(0,0,.22,.035,.5,'plastic:#29b3c6'); [T(0,0,.3+k*.09,.045,.012,'plastic:'+('pink','white')[k%2]) for k in range(5)]; LA([(.24,.70),(.09,1.0)],'glow:#ffe2a0@1.8'); T(0,0,.70,.24,.012,'plastic:pink'); S(0,0,1.03,.03,'plastic:red')
    with at(.3,.05,0,-20): B(0,0,.30,.55,.55,.1,'plastic:pink',.02); EXT([(-.27,0),(.27,0),(.27,.55),(0,.8),(-.27,.55)],.07,'plastic:#29b3c6',.015,'y').location.z=0; o=EXT([(-.27,.38),(.27,.38),(.27,.8),(0,1.02),(-.27,.8)],.07,'plastic:#29b3c6',.015,'y'); o.location=o.location+Vector((.08,.24,0)); [S(sx*.2,sy*.2,.1,.09,'plastic:'+c) for sx,sy,c in((-1,-1,'yellow'),(1,-1,'purple'),(-1,1,'purple'),(1,1,'yellow'))]; [B(sx*.2,sy*.2,.16,.05,.05,.15,'plastic:black',.005) for sx in(-1,1) for sy in(-1,1)]
@item(2,pitch=10)
def cassetteart():
    B(0,0,-.42,1.4,.12,.9,'plastic:#e9e4d6',.05,seg=5); B(0,-.063,-.18,1.2,.012,.56,'plastic:'+'orange',.02); [B(0,-.071,-.18+k*.09,1.2,.004,.05,'plastic:'+('red','yellow','teal')[k],0) for k in range(3)]; B(0,-.075,.16,1.1,.004,.16,'plastic:white',.004); X('MIX TAPE  No.1',0,-.08,.24,.1,'plastic:#1b4c96','f','BRUSHSCI',.001,0); B(0,-.073,-.12,.66,.012,.2,'plastic:black',.03)
    for s in(-1,1): 
        with at(s*.24,-.08,-.02,0,90): T(0,0,0,.075,.018,'plastic:white'); [B(.055*cos(a),.055*sin(a),0,.03,.014,.01,'plastic:white',.002,math.degrees(a)) for a in [k*tau/6 for k in range(6)]]
    EXT([(-.42,-.42),(.42,-.42),(.36,-.24),(-.36,-.24)],.15,'plastic:#cfc8b6',.01,'y'); [C(x,-.078,z,.025,.012,'chrome','y') for x,z in((-.63,.4),(.63,.4),(-.63,-.36),(.63,-.36))]; [C(x,-.08,-.34,.03,.01,'plastic:black','y') for x in(-.22,.22)]
if __name__=='__main__': main()
