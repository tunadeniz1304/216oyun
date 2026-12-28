import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
IT.clear(); PN=('#ff4fa6','#7a6bff','#25d6ee','#ffb347')
@item(1)
def k_merdiven():
    for k in range(5): B(0,k*.32,0,1.5,.32,.18*(k+1),'plastic:char',.01); B(0,k*.32-.17,.18*k+.13,1.46,.02,.03,'glow:'+PN[k%4]+'@3',.005)
    for s in(-1,1): TU([(s*.75,-.1,.0),(s*.75,-.1,.95),(s*.75,1.3,1.75),(s*.75,1.3,.9)],.022,'chrome')
@item(1)
def k_vestiyer():
    B(0,.1,0,1.2,.4,.95,'wood:walnut',.02); B(0,.1,.95,1.3,.5,.05,'wood:mahog',.01); B(0,.28,1.0,1.1,.05,.75,'plastic:char',.01); B(0,.245,1.45,.6,.03,.24,'glow:#141414@1',.01); X('47',0,.22,1.57,.22,'glow:#ff4a3a@3','f','sans',.002,0)
    [(C(-.42+(i%5)*.21,.235,1.36-(i//5)*.17,.012,.04,'brass','y'),C(-.42+(i%5)*.21,.205,1.30-(i//5)*.17,.045,.012,'plastic:'+('red','cream','yellow')[i%3],'y')) for i in range(10)]; C(-.4,0,1.0,.06,.05,'brass'); S(-.4,0,1.06,.05,'brass')
@item(1)
def k_kinetik():
    B(0,0,2.0,2.2,.9,.05,'plastic:char',.01)
    for i in range(9):
        for j in range(3): x,y=-.92+i*.23,-.3+j*.3; z=.95+.35*sin(i*.75+j*.6); TU([(x,y,2.0),(x,y,z+.42)],.004,'plastic:grey'); C(x,y,z,.03,.42,'glow:'+PN[(i//3+j)%4]+'@3')
@item(1)
def k_bardak():
    B(0,0,0,1.7,.5,.9,'wood:walnut',.02); B(0,0,.9,1.8,.6,.06,'wood:mahog',.01); [TU([(s*.8,.0,.95),(s*.8,.0,1.85)],.02,'brass') for s in(-1,1)]; B(0,0,1.85,1.75,.5,.05,'wood:walnut',.01)
    [TU([(-.8,y,1.82),(.8,y,1.82)],.01,'brass') for y in(-.15,.15)]
    for i in range(9):
        for y in(-.15,.15): C(-.7+i*.175,y,1.79,.05,.01,'plastic:white'); C(-.7+i*.175,y,1.68,.007,.11,'plastic:white'); C(-.7+i*.175,y,1.54,.062,.14,'plastic:#d9ecf2',r2=.03)
@item(1)
def k_buz():
    B(0,0,0,.8,.65,1.5,'steel',.03); B(0,-.33,.85,.68,.03,.55,'plastic:#dfe8ee',.015); B(0,-.35,.16,.66,.05,.5,'plastic:char',.02); B(0,-.37,.36,.5,.02,.24,'plastic:#7fc4e6',.01); R=random.Random(3)
    [B(R.uniform(-.2,.2),-.385,.38+R.uniform(0,.14),.065,.03,.065,'plastic:#e8f7ff',.012,R.uniform(-20,20)) for _ in range(16)]; X('ICE',0,-.352,1.12,.26,'plastic:#1b6fb8','f','sans',.004,0)
@item(1,pitch=14)
def k_afis():
    B(0,.05,0,2.6,.08,1.7,'plastic:#5a3a44',.005)
    for i,(c,d,t) in enumerate((('#ff4fa6','#2a1140','LIVE'),('#f2b632','#a3202c','DISCO'),('#25a6b8','#10203c','JAZZ'),('#e8e0cc','#c23a2a','DJ'),('#7a6bff','#160f30','SAT'))):
        with at(-1.0+i*.5,0,.45+.06*(i%2)): B(0,0,0,.44,.012,.66,'plastic:'+c,.002); C(0,-.008,.38,.14,.01,'plastic:'+d,'y'); T(0,-.014,.38,.08,.008,'plastic:'+c,'y'); X(t,0,-.012,.11,.13,'plastic:'+d,'f','sans',.002,0)
@item(1)
def k_halat():
    B(0,.1,0,2.2,1.5,.012,'velvet:#8d1622',.004)
    for s in(-1,1):
        for y in(-.45,.6): C(s*.9,y,0,.16,.03,'gold'); C(s*.9,y,0,.025,.9,'gold'); S(s*.9,y,.94,.05,'gold')
        rope([(s*.9,-.45,.85),(s*.9,-.1,.62),(s*.9,.25,.62),(s*.9,.6,.85)])
    B(0,.85,0,1.4,.06,2.0,'plastic:char',.01); B(0,.81,0,.8,.03,1.7,'wood:mahog',.01)
    for s in(-1,1): B(s*.55,.80,1.45,.08,.1,.08,'gold',.01); C(s*.55,.74,1.35,.07,.26,'glow:#ffc45a@4',r2=.1)
@item(1,pitch=14)
def k_graffiti():
    B(0,.06,0,2.4,.1,1.6,'plastic:#7a4a40',.005); [B(-1.05+(i%7)*.35+(.17 if (i//7)%2 else 0),.005,.02+(i//7)*.2,.33 if (i//7)%2==0 or i%7<6 else .16,.012,.18,'plastic:'+('#87534a','#93594e','#7c4c43')[i%3],.003) for i in range(56)]
    X('LUCKY',.03,-.02,.82,.58,'plastic:#1c1430','f','sans',.012,0); X('LUCKY',0,-.035,.86,.56,'gloss:#ff4fa6','f','sans',.012,0); TU([(-.95,-.02,.5),(-.3,-.02,.42),(.4,-.02,.5),(1.0,-.02,.4)],.025,'gloss:#25d6ee',smooth=True); [S(x,-.02,z,.05,'gloss:#f2c632',(1,1,1)) for x,z in((-.95,1.3),(.95,1.25),(.75,.25))]
@item(2,pitch=14)
def k_fresk():
    B(0,.05,0,2.6,.1,1.9,'plastic:#efe3cc',.01); B(0,-.005,.14,2.3,.02,1.62,'plastic:#8fc6e6',0)
    for a,z,w,h in((0,1.76,2.42,.07),(0,.07,2.42,.07),(1.18,.07,.07,1.76),(-1.18,.07,.07,1.76)): B(a,-.03,z,w,.06,h,'gold',.015)
    for x,z,r in((-.7,1.25,.22),(-.45,1.36,.26),(-.2,1.25,.2),(.45,.5,.24),(.7,.6,.2),(.25,.45,.17)): C(x,-.02,z,r,.02,'plastic:white','y')
    C(.6,-.03,1.3,.15,.03,'gold','y'); [C(.6+cos(rad(k*30))*.25,-.03,1.3+sin(rad(k*30))*.25,.028,.03,'gold','y') for k in range(12)]
    T(0,-.04,.95,.2,.03,'gold','y'); C(0,-.18,.95,.02,.3,'gold','y'); S(0,-.36,.95,.1,'glow:#ffd58a@3')
@item(2)
def k_korkuluk():
    B(0,0,0,2.4,.3,.12,'marble:#efe9df',.02); B(0,0,.78,2.4,.3,.12,'marble:#efe9df',.03)
    for i in range(9): LA(spl([(.05,.12),(.075,.16),(.04,.24),(.085,.42),(.05,.62),(.075,.72),(.06,.78)]),'marble:#efe9df',-.96+i*.24,0,0)
    for s in(-1,1): B(s*1.25,0,0,.32,.36,1.0,'marble:#e6ddd0',.02); S(s*1.25,0,1.12,.14,'gold')
@item(2)
def k_seker():
    C(0,0,0,.55,.06,'gold'); C(0,0,.06,.05,1.1,'gold'); cs=('#ff4fa6','#f2c632','#35b06a','#3a8fe0','#e8432f','#f3e9da'); R=random.Random(5)
    for r,z in((.5,.1),(.36,.5),(.24,.85)):
        LA(spl([(.05,z),(r*.7,z+.02),(r,z+.10),(r+.02,z+.11)]),'glass' if 0 else 'chrome')
        for k in range(int(r*110)): a=R.uniform(0,tau); q=r*.86*R.random()**.5; S(q*cos(a),q*sin(a),z+.09+R.uniform(0,.04)+(r-q)*.12,.035,'gloss:'+R.choice(cs),seg=14)
    S(0,0,1.22,.09,'gloss:#ff4fa6'); 
if __name__=='__main__': main()
