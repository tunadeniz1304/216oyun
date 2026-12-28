import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
import m1; from m1 import chair
import m3; from m3 import neon
IT.clear()
def loft(st_,m,p=3.2,n=40,bev=0):
    """st_: (x, alt z, üst z, yarı en, üst daralma) -> gövde"""
    v=[];f=[]
    for x,z0,z1,w,tp in st_:
        zc,h=(z0+z1)/2,(z1-z0)/2
        for k in range(n):
            a=k*tau/n; c,s=cos(a),sin(a); u=abs(c)**(2/p)*(1 if c>=0 else -1); q=abs(s)**(2/p)*(1 if s>=0 else -1); ww=w*(1-tp*max(0,q)); v.append((x,u*ww,zc+q*h))
    N=len(st_); f=[(i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k) for i in range(N-1) for k in range(n)]; f+=[tuple(range(n))[::-1],tuple((N-1)*n+k for k in range(n))]
    return put(mesh(v,f),m,bev,2,30)
def ip(rows,k=6):
    r=[]
    for i in range(len(rows)-1): 
        a,b=rows[i],rows[i+1]
        for t in range(k): u=t/k; u=u*u*(3-2*u); r.append(tuple(a[j]+(b[j]-a[j])*(u if j else t/k) for j in range(len(a))))
    return r+[rows[-1]]
def wheel_(x,y,r,w,rim='chrome',sp=5):
    s=1 if y>0 else -1
    c0=lambda yy,rr,h,m,**k: C(x,yy+h/2,r,rr,h,m,'y',**k)
    c0(y-s*.05,r*1.13,w*.9,'plastic:black'); c0(y,r,w,'plastic:#33313a',bev=.03); c0(y+s*w/2,r*.70,.02,rim); c0(y+s*(w/2+.008),r*.58,.02,'plastic:char'); [TU([(x,y+s*(w/2+.015),r),(x+r*.6*cos(a),y+s*(w/2+.012),r+r*.6*sin(a))],r*.085,rim) for a in [k*tau/sp+.3 for k in range(sp)]]; c0(y+s*(w/2+.02),r*.18,.025,rim)
def stand(R,m='gloss:#7a1220'):
    C(0,0,0,R,.16,m,seg=96); T(0,0,.03,R,.016,'glow:#ffb03c@6',seg=96); T(0,0,.155,R,.02,'gold',seg=96); C(0,0,.16,R*.95,.02,'plastic:#e9dcc4',seg=96); bulbs([(R*1.005*cos(a),R*1.005*sin(a),.095) for a in [k*tau/44 for k in range(44)]],r=.02)
def sign(x,y,t,rz=0):
    with at(x,y,0,rz): [TU([(s*.3,0,0),(s*.3,0,1.0)],.018,'gold') for s in(-1,1)]; B(0,0,.98,.86,.06,.46,'plastic:dred',.02); TU([(a,-.035,1.21+b) for a,b in rrect(.82,.42,.02)],.01,'gold',True); X('WIN THIS CAR',0,-.04,1.36,.105,'glow:#ffe2a0@1.5','f','bahn',.002,0); X(t,0,-.04,1.2,.085,'gold','f','bahn',.002,0); X('DRAW ON SUNDAY',0,-.04,1.07,.055,'plastic:white','f','bahn',.001,0)
def box_(x,y):
    with at(x,y,0,12): B(0,0,0,.42,.34,.75,'gloss:#7a1220',.015); B(0,0,.75,.38,.3,.36,'glass',.004); B(0,0,1.11,.44,.36,.04,'gold',.01); R=random.Random(1); [B(R.uniform(-.12,.12),R.uniform(-.09,.09),.76+R.uniform(0,.16),.09,.05,.004,'plastic:'+R.choice(('white','yellow','pink')),0,R.uniform(0,180)) for _ in range(46)]
def ribbon(x,z,w):
    pass
def bow(x,y,z,s=.2,c='gloss:red'):
    for q in(-1,1):
        with at(x,y,z+s*.3,0,q*-24): S(0,q*s*.55,0,s*.34,c,(.62,1.65,.95),24)
        with at(x,y,z+s*.02,0,0): B(-s*.3,q*s*.35,0,s*.8,s*.28,.012,c,.004,q*28)
    S(x,y,z+s*.3,s*.24,c)
def glass_(side,w0,w1,m='plastic:#6d93b4'):
    """yan camlı kabin: side=(x alt ön, x üst ön, x üst arka, x alt arka, z alt, z üst)"""
    a,b,c,d,z0,z1=side; v=[(a,-w0,z0),(b,-w1,z1),(c,-w1,z1),(d,-w0,z0),(a,w0,z0),(b,w1,z1),(c,w1,z1),(d,w0,z0)]; put(mesh(v,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]),m,.03,3,20)
    return v
def frame(v,m,r=.022): [TU([v[i],v[j]],r,m) for i,j in((0,1),(1,2),(2,3),(4,5),(5,6),(6,7),(1,5),(2,6))]
@item(3,yaw=34,pitch=20)
def car1():
    stand(1.75); c='gloss:#3e76b5'
    with at(0,0,.18,180):
        loft(ip([(-1.42,.34,.60,.55,.05),(-1.38,.26,.72,.66,.06),(-.62,.20,.80,.72,.06),(.7,.20,.82,.72,.06),(1.30,.24,.80,.70,.07),(1.40,.32,.74,.62,.05)]),c,5)
        v=glass_((-.62,-.16,1.02,1.34,.78,1.27),.64,.54); frame(v,c,.032); loft([(-.18,1.24,1.30,.54,0),(-.1,1.24,1.325,.56,0),(.95,1.24,1.325,.56,0),(1.05,1.24,1.30,.54,0)],c,5); [TU([(.42,s*.645,.80),(.42,s*.552,1.27)],.03,c) for s in(-1,1)]
        for x in(-.88,.86): [wheel_(x,s*.66,.265,.2,'chrome',8) for s in(-1,1)]
        B(-1.43,0,.26,.08,1.28,.12,'plastic:char',.03); B(1.42,0,.28,.08,1.24,.12,'plastic:char',.03); [B(-1.405,s*.44,.48,.05,.24,.15,'glow:#fff2d0@1.2',.02) for s in(-1,1)]; B(-1.415,0,.48,.03,.56,.13,'plastic:black',.01); [B(1.385,s*.5,.5,.05,.14,.22,'glow:red@.9',.015) for s in(-1,1)]; [B(0,s*.722,.44,1.5,.015,.05,'plastic:char',.004) for s in(-1,1)]; [B(.2,s*.725,.66,.12,.02,.025,'chrome',.004) for s in(-1,1)]; bow(-.9,0,.80,.2)
    sign(-1.25,-1.55,'CITY HATCH',-0); 
@item(3,yaw=34,pitch=20)
def car2():
    stand(1.9); c='gloss:red'
    with at(0,0,.18,180):
        loft(ip([(-1.78,.24,.42,.62,.05),(-1.70,.18,.50,.74,.08),(-.75,.15,.66,.80,.10),(.0,.15,.70,.80,.10),(.9,.16,.76,.84,.12),(1.55,.20,.76,.82,.10),(1.68,.30,.70,.76,.06)]),c,4.2)
        v=glass_((-.62,.12,.62,1.12,.66,1.05),.66,.50,'plastic:#4a4f66'); frame(v,c,.026); loft([(.08,1.02,1.06,.50,0),(.18,1.02,1.085,.52,0),(.56,1.02,1.085,.52,0),(.66,1.02,1.06,.50,0)],c,5)
        for x,r in((-1.1,.27),(1.02,.29)): [wheel_(x,s*.74,r,.24,'gold',5) for s in(-1,1)]
        [B(.55+k*.0,s*.835,.36+k*.055,.55,.02,.02,'plastic:black',.003) for k in range(4) for s in(-1,1)]; [TU([(1.45,s*.66,.74),(1.5,s*.66,.95)],.028,c) for s in(-1,1)]; B(1.52,0,.95,.32,1.5,.045,c,.018); [B(-1.3,s*.42,.555,.26,.28,.05,'plastic:black',.012) for s in(-1,1)]; [B(-1.755,s*.42,.30,.04,.3,.05,'glow:#ffb03c@1.6',.01) for s in(-1,1)]; B(1.675,0,.46,.04,1.3,.1,'glow:red@1.2',.01); [B(1.05+k*.12,0,.79,.05,.8,.02,'plastic:black',.004) for k in range(4)]; [C(1.70,s*q,.27,.045,.08,'chrome','x') for s in(-1,1) for q in(.3,.44)]; bow(-1.15,0,.60,.22,'gold')
    sign(-1.35,-1.72,'RED COMET')
@item(3,yaw=34,pitch=22)
def car3():
    stand(2.15); c='gloss:cream'
    with at(0,0,.18,180):
        loft(ip([(-2.05,.30,.62,.66,.04),(-1.98,.24,.72,.80,.06),(-1.0,.20,.80,.84,.06),(-.35,.20,.80,.85,.06),(1.1,.20,.80,.85,.06),(1.85,.24,.82,.80,.06),(2.0,.32,.74,.68,.04)]),c,5)
        EXT([(a+.45,b) for a,b in rrect(1.55,1.26,.14)],.05,'plastic:#33201a',.01).location.z+=.785; ring([(a+.45,b) for a,b in rrect(1.6,1.32,.16)],.82,.028,'chrome')
        for x in(.22,.95): 
            for s in((-1,1) if x<.5 else (0,)): 
                with at(x,s*.31,.80): CUSH(.42,.5 if s else 1.14,.12,'leather:#a5283a',3,3 if s else 7,None,.03)
                with at(x+.25,s*.31,1.0,90,0,0): 
                    with at(0,0,0,0,80): CUSH(.5 if s else 1.14,.36,.1,'leather:#a5283a',3 if s else 7,3,None,.03)
        v=[(-.42,-.72,.80),(-.22,-.60,1.20),(-.22,.60,1.20),(-.42,.72,.80)]; put(mesh(v,[(0,1,2,3)]),'glass',0); TU(v,.022,'chrome'); B(-.24,0,.8,.18,1.2,.1,'plastic:#33201a',.03); T(-.02,-.31,1.0,.14,.014,'plastic:black','x')
        with at(1.42,0,.82): B(0,0,0,.36,1.2,.12,'leather:#a5283a',.05,seg=4)
        for x in(-1.32,1.28): [wheel_(x,s*.76,.29,.2,'gold',12) for s in(-1,1)]; [C(x,s*.865,.29,.20,.01,'plastic:white','y') for s in()]
        B(-2.06,0,.26,.12,1.62,.12,'chrome',.04); B(2.02,0,.28,.12,1.56,.12,'chrome',.04); B(-2.03,0,.44,.05,.62,.26,'chrome',.02); [B(-2.055,-.26+k*.065,.46,.02,.02,.22,'plastic:char',.003) for k in range(9)]; [ (C(-2.03,s*q,.55,.085,.05,'glow:#fff2d0@1.2','x'),T(-2.055,s*q,.55,.088,.012,'chrome','x')) for s in(-1,1) for q in(.46,.65)]; [B(0,s*.852,.50,3.2,.014,.03,'gold',.004) for s in(-1,1)]; [B(1.99,s*.6,.5,.04,.12,.2,'glow:red@.9',.01) for s in(-1,1)]; TU([(-1.95,0,.72),(-1.98,0,.80),(-1.9,0,.86)],.014,'gold',smooth=True); [C(-1.0,0,.80,.001,.001,'gold')]; bow(-1.0,0,.80,.24)
    sign(-1.5,-1.95,'BOSS CABRIO')
@item(3,yaw=36,pitch=20)
def carnight():
    car2(); box_(1.75,-1.35); [ (LA(spl([(.001,0),(.15,0),(.15,.02),(.03,.05),(.022,.1),(.022,.88),(.04,.92),(.001,.99)]),'gold',2.35*cos(rad(a)),2.35*sin(rad(a)))) for a in(215,250,290,325)]; p=[(2.35*cos(rad(a)),2.35*sin(rad(a))) for a in(215,250,290,325)]; [TU([(p[i][0],p[i][1],.88),((p[i][0]+p[i+1][0])/2,(p[i][1]+p[i+1][1])/2,.62),(p[i+1][0],p[i+1][1],.88)],.026,'velvet:red',smooth=True) for i in range(3)]
    R=random.Random(5); 
    for x,y,z,c in((-2.2,1.2,1.7,'red'),(-1.95,1.4,1.95,'yellow'),(-2.4,1.45,1.5,'cyan'),(2.2,.9,1.7,'pink'),(2.0,1.15,1.95,'orange'),(2.35,1.2,1.45,'yellow')): S(x,y,z,.19,'gloss:'+c,(1,1,1.18)); TU([(x,y,z-.22),((-2.15 if x<0 else 2.15),1.3,.1)],.004,'plastic:white')
def cctv(x,y,z,s):
    with at(x,y,z): B(0,0,0,s,.45*s/.6,s*.82,'plastic:#4a4754',.02*s/.6); w=s*.8; GRID(w,w*.78,10,8,lambda a,b:(a,-.23*s/.6-.012,s*.42+b),f'screen:s_cam{random.randint(1,5)}@1.25',80,uv=True); C(s*.42,-.23*s/.6,s*.08,.012,.012,'glow:#35d07a@4','y')
def room(tvs,man=True,cams=True):
    W,D,H=3.4,2.6,2.0; B(0,0,-.1,W,D,.1,'plastic:#7d8494',0); [B(-W/2+.2125+i*.425,-D/2+.2167+j*.433,0,.42,.428,.006,'plastic:'+('#8e95a5' if (i+j)%2 else '#7a8192'),0) for i in range(8) for j in range(6)]; B(0,D/2+.05,-.1,W+.2,.1,H,'plastic:#5d6f8c',0); B(-W/2-.05,0,-.1,.1,D,H,'plastic:#53647f',0); B(0,D/2-.01,0,W,.03,.12,'plastic:char',0); B(-W/2+.01,0,0,.03,D,.12,'plastic:char',0); B(0,D/2+.05,H-.1,W+.24,.14,.06,'plastic:#d9d2c0',.01); B(-W/2-.05,0,H-.1,.14,D+.1,.06,'plastic:#d9d2c0',.01)
    if tvs: 
        B(-.1,D/2-.28,0,2.2,.5,.5,'plastic:#6c7785',.02)
        for i in range(4):
            for j in range(3): cctv(-.88+i*.52,D/2-.26,.5+j*.43,.5)
    B(-.1,.05,.70,2.0,.6,.05,'wood:walnut',.012); [B(-.1+s*.9,.05,0,.06,.5,.7,'plastic:char',.006) for s in(-1,1)]
    if tvs:
        with at(-.2,.12,.75): B(0,0,0,.6,.26,.05,'plastic:char',.012); [B(-.24+(k%9)*.05,.07-(k//9)*.05,.05,.034,.034,.014,'glow:'+('red','yellow','#35d07a','cyan')[k%4]+'@1' if k%3==0 else 'plastic:grey',.003) for k in range(27)]
    LA(spl([(.001,.75),(.04,.75),(.042,.84),(.034,.84),(.001,.765)]),'gloss:red',.55,.05); B(.75,.1,.75,.05,.05,.03,'plastic:black',.005); TU([(.55+.24,.2,.75),(.79,.2,1.0),(.66,.15,1.06)],.012,'chrome',smooth=True); LA([(.02,.0),(.075,-.07)],'glow:#ffe2a0@2',.65,.14,1.07)
    chair(-.2,-.55,0,'#27385c')
    if man: 
        with at(-.2,-.52): 
            [TU([(s*.09,.0,.56),(s*.1,.28,.55),(s*.1,.3,.08)],.065,'plastic:#26283a',smooth=False) for s in(-1,1)]; [B(s*.1,.36,0,.1,.22,.08,'plastic:black',.02) for s in(-1,1)]; LA(spl([(.001,.5),(.17,.52),(.2,.75),(.21,.92),(.12,1.02),(.06,1.05)]),'plastic:#33364a',sy=.72); TU([(0,0,1.02),(0,0,1.1)],.05,'plastic:#d9a07a'); S(0,.0,1.2,.125,'plastic:#d9a07a',(1,1,1.1)); LA(spl([(.135,1.2),(.138,1.28),(.09,1.345),(.001,1.355)]),'plastic:#2b1d18',sy=1.02); [TU([(s*.2,0,.9),(s*.27,.14,.76),(s*.13,.42,.80)],.05,'plastic:#33364a',smooth=True) for s in(-1,1)]; [S(s*.13,.45,.80,.045,'plastic:#d9a07a') for s in(-1,1)]; T(0,0,1.2,.135,.012,'plastic:black','y')
    B(1.35,D/2-.22,0,.5,.4,1.35,'plastic:#6c7785',.012); [B(1.35,D/2-.43,.1+k*.31,.42,.014,.28,'plastic:#7d8a9b',.006) for k in range(4)]; [B(1.35,D/2-.445,.26+k*.31,.12,.02,.02,'chrome',.004) for k in range(4)]; B(-W/2+.03,-.55,.75,.03,.8,.62,'wood:oak',.006); [B(-W/2+.05,-.8+(k%4)*.17,.85+(k//4)*.25,.006,.13,.17,'plastic:'+('white','cream','yellow','white')[k%4],0) for k in range(8)]
    for x in(-1.2,1.2): B(x,D/2-.12,1.72,.1,.2,.08,'plastic:cream',.01) if cams else None; C(x,D/2-.24,1.76,.04,.04,'plastic:black','y') if cams else None
@item(2,yaw=34,pitch=30,floor=False)
def secroom0(): room(False,False,False)
@item(2,yaw=34,pitch=30,floor=False)
def secroom1(): room(True,False,False)
@item(2,yaw=34,pitch=30,floor=False)
def secroom2(): room(True,True,True)
@item(1,yaw=32,pitch=24)
def cartonbox():
    m='plastic:#c79a62'; [B(sx*.34,0,0,.03,.6,.46,m,.004) for sx in(-1,1)]; [B(0,sy*.285,0,.68,.03,.46,m,.004) for sy in(-1,1)]; B(0,0,0,.68,.58,.02,'plastic:#a97c48',0)
    for sx in(-1,1):
        with at(sx*.35,0,.455,0,0,sx*35): B(sx*.13,0,0,.27,.58,.018,'plastic:#d6ac74',.003)
    for sy in(-1,1):
        with at(0,sy*.295,.455,0,-sy*30): B(0,sy*.12,0,.66,.24,.018,'plastic:#d6ac74',.003)
    B(0,-.302,.0,.1,.004,.46,'plastic:#e6cfa0',0); B(-.2,-.303,.1,.14,.004,.1,'plastic:white',0); EXT([(-.02,0),(.02,0),(.02,.05),(.045,.05),(0,.1),(-.045,.05),(-.02,.05)],.004,'plastic:#7a5226',0,'y').__setattr__('location',ST[-1]@Vector((.2,-.304,.1)))
    LA(spl([(.02,.28),(.02,.5),(.11,.52),(.07,.72),(.001,.72)]),'glow:#ffe2a0@.8',-.14,.05); S(.12,.06,.45,.13,'plastic:green'); [TU([(.12,.06,.5),(.12+.16*cos(a),.06+.16*sin(a),.66),(.12+.24*cos(a),.06+.2*sin(a),.6)],.022,'plastic:green',smooth=True) for a in [k*tau/8 for k in range(8)]]; card(.0,-.17,.0,'A') if 0 else None; C(-.02,-.14,.44,.09,.03,'plastic:red','y'); T(-.02,-.155,.44,.085,.01,'plastic:white','y')
if __name__=='__main__': main()
