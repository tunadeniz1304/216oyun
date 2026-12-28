"""Kahvehanenin sekiz küçük süsü (#979). Ölçüler oyundaki gibi (1 = 1 birim). Ön yüz -y; duvara asılanların ortası sıfır, arkası y=0."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
IT.clear()
@item(1)
def transistorradio():
    # alçak ahşap sehpada deri kılıflı radyo
    B(0,0,.40,.50,.34,.035,'wood:walnut',.01)
    for x in(-.2,.2):
        for y in(-.12,.12): C(x,y,0,.018,.40,'wood:walnut',r2=.024,seg=12)
    B(0,0,.13,.42,.26,.02,'wood:walnut',.005)
    z=.435; B(0,0,z,.38,.13,.25,'leather:#6e4135',.025); B(0,-.064,z+.02,.34,.012,.21,'plastic:cream',.008)
    C(-.085,-.069,z+.115,.076,.006,'plastic:#2d313c','y',seg=28); T(-.085,-.074,z+.115,.077,.006,'gold','y',seg=28)
    for i in range(5): h=.066*(1-((i-2)/2.6)**2)**.5; B(-.085,-.077,z+.115+(i-2)*.024-.003,2*h,.004,.006,'gold',0)
    B(.085,-.071,z+.15,.13,.006,.055,'plastic:orange',.002); B(.105,-.076,z+.152,.006,.006,.05,'plastic:red',0)
    for x in(.05,.12): C(x,-.07,z+.075,.028,.022,'gold','y',seg=20); B(x-.003,-.094,z+.08,.006,.004,.02,'plastic:black',0)
    TU([(-.15,0,z+.25),(-.13,0,z+.32),(.13,0,z+.32),(.15,0,z+.25)],.012,'leather:#6e4135',smooth=True)
    TU([(.16,.03,z+.24),(.30,.03,z+.56)],.006,'chrome'); S(.30,.03,z+.565,.013,'chrome')
@item(1)
def beadcurtain():
    # kapı üstü çıtası ve boncuk dizileri
    B(0,-.03,.93,1.10,.05,.06,'wood:walnut',.012)
    for x in(-.56,.56): S(x,-.03,.96,.035,'gold')
    n=15; cs=('plastic:red','plastic:yellow','plastic:teal','plastic:orange')
    for i in range(n):
        x=-.49+.98*i/(n-1); low=-.86+.34*(1-abs(i-(n-1)/2)/((n-1)/2)); TU([(x,-.03,.93),(x,-.03,low)],.003,'plastic:cream')
        m=int((.92-low)/.105)
        for j in range(m+1):
            z=.90-j*.105; S(x,-.03,z,.021 if (i+j)%4 else .029,cs[(j+abs(i-(n-1)//2))%4],(1,1,1.25),seg=12)
@item(1)
def beadhooks():
    # tespih ve anahtar askısı
    B(0,-.014,-.09,.74,.028,.2,'wood:walnut',.012); B(0,-.031,-.072,.68,.008,.164,'wood:oak',.004)
    xs=(-.27,-.135,0,.135,.27)
    for x in xs: C(x,-.045,.035,.016,.022,'brass','y',seg=14); TU([(x,-.05,.03),(x,-.075,.012),(x,-.088,.03)],.006,'brass',smooth=True)
    def beads(x,c,R,n):
        for k in range(n):
            a=tau*k/n; S(x+.034*sin(a)*(1+.25*cos(a)),-.078,.018-R+R*cos(a),.0125,c,seg=8)
        z=.018-2*R; C(x,-.078,z-.045,.007,.04,c,seg=8); LA([(.004,0),(.014,-.06),(.001,-.06)][::-1],'plastic:yellow',x,-.078,z-.045,10)
    beads(-.27,'plastic:orange',.10,18); beads(0,'plastic:red',.115,20); beads(.27,'plastic:teal',.095,17)
    for x,c in((-.135,'plastic:red'),(.135,'plastic:navy')):
        T(x,-.08,-.005,.022,.0035,'chrome','y',seg=16)
        for a,l in((-14,.085),(10,.1)):
            with at(x,-.083,-.025,0,0,a):
                C(0,0,-.028,.019,.005,'brass','y',seg=14); B(0,0,-.03-l,.010,.005,l,'brass',0); B(.010,0,-.03-l,.014,.005,.012,'brass',0); B(.010,0,-.008-l,.012,.005,.010,'brass',0)
        with at(x+.012,-.09,-.03,0,0,-4): B(0,0,-.1,.036,.006,.07,c,.004)
@item(1)
def newsstand():
    # gazete sehpası: üstte gazete ve gözlük, alt rafta deste
    for x in(-.31,.31):
        for y in(-.19,.19): C(x,y,0,.02,.46,'wood:walnut',r2=.027,seg=12)
    B(0,0,.455,.74,.5,.035,'wood:walnut',.012); B(0,0,.15,.62,.4,.022,'wood:oak',.006)
    def paper(x,y,z,w,d,rz,h=.012,pic='plastic:grey'):
        with at(x,y,z,rz):
            B(0,0,0,w,d,h,'plastic:cream',.003); q=h+.0008
            B(0,d*.38,h-.001,w*.86,d*.12,.002,'plastic:black',0); B(-w*.2,d*.08,h-.001,w*.44,d*.32,.002,pic,0)
            for i in range(4): B(w*.24,d*(.2-i*.085),h-.001,w*.36,d*.03,.002,'plastic:grey',0)
            for i in range(4): B(-w*.02,d*(-.18-i*.075),h-.001,w*.86,d*.028,.002,'plastic:grey',0)
    paper(-.12,.0,.49,.36,.42,8,pic='plastic:blue'); paper(.17,-.03,.49,.27,.36,-14,.016,'plastic:red')
    for i in range(5): B((i%2)*.012-.01,0,.172+i*.021,.42,.3,.02,'plastic:cream' if i%2 else 'plastic:#e4d2b0',.004,rz=(i*37)%7-3)
    paper(0,0,.277,.42,.3,2,.01,'plastic:orange'); B(0,0,.17,.04,.31,.121,'plastic:red',.003)
    for s in(-1,1): T(-.12+s*.034,-.1,.512,.026,.0035,'plastic:black',seg=18); TU([(-.12+s*.06,-.1,.512),(-.12+s*.064,-.01,.51)],.003,'plastic:black')
    TU([(-.128,-.1,.514),(-.112,-.1,.514)],.003,'plastic:black')
@item(1)
def backgammonbox():
    # tabure üstünde açık tavla sandığı
    for a in range(4): q=tau*a/4+pi/4; TU([(.17*cos(q),.17*sin(q),.40),(.23*cos(q),.23*sin(q),0)],.019,'wood:oak')
    for a in range(4):
        q=tau*a/4+pi/4; p=q+pi/2; TU([(.21*cos(q),.21*sin(q),.14),(.21*cos(p),.21*sin(p),.14)],.011,'wood:oak')
    B(0,0,.40,.46,.46,.03,'wood:oak',.012); z=.43
    def tray(w,d,lid):
        B(0,0,0,w,d,.014,'wood:walnut',.003); B(0,0,.013,w-.05,d-.05,.004,'plastic:#e4d2b0',0)
        for s in(-1,1): B(0,s*(d/2-.012),0,w,.024,.055,'wood:walnut',.004); B(s*(w/2-.012),0,0,.024,d,.055,'wood:walnut',.004)
        for s in(-1,1):
            for i in range(6):
                x=(i-2.5)*(w-.06)/6; EXTat=[(x-.030,s*(d/2-.026)),(x+.030,s*(d/2-.026)),(x,s*.03)]
                with at(0,0,.016): EXT(EXTat if s>0 else EXTat[::-1],.0025,'plastic:red' if i%2 else 'plastic:black',0)
    with at(0,-.09,z): 
        tray(.52,.34,0)
        for i,(x,y,c) in enumerate(((-.19,.11,'w'),(-.19,.07,'w'),(-.19,.03,'w'),(.03,.11,'b'),(.03,.07,'b'),(.19,-.11,'w'),(.19,-.07,'w'),(-.11,-.11,'b'),(-.11,-.07,'b'),(-.11,-.03,'b'),(.11,-.11,'b'))): C(x,y,.018,.019,.011,'plastic:white' if c=='w' else 'plastic:black',seg=16)
        dice(.10,.02,.019,5,s=.022,rz=20); dice(.15,.0,.019,3,s=.022,rz=-30)
    with at(0,.085,z+.02,0,78): 
        with at(0,.17,0): tray(.52,.34,1)
    for x in(-.17,.17): C(x-.02,.082,z+.03,.009,.04,'brass','x',seg=10)
@item(1)
def coalbucket():
    LA([(.001,.015),(.12,.015),(.125,.03),(.185,.33),(.195,.335),(.19,.345),(.175,.335),(.165,.25),(.001,.25)],'plastic:#2d313c',seg=32)
    T(0,0,.338,.19,.009,'steel',seg=32); T(0,0,.11,.149,.006,'steel',seg=32); T(0,0,.02,.123,.008,'steel',seg=32)
    import random; r=random.Random(3)
    for i in range(26):
        q=r.uniform(0,tau); d=.135*r.random()**.5; h=.27+.075*(1-d/.14)+r.uniform(0,.02); w=r.uniform(.042,.07)
        with at(d*cos(q),d*sin(q),h,r.uniform(0,90),r.uniform(-35,35),r.uniform(-35,35)): B(0,0,-w/2,w,w*.8,w*.7,'plastic:black' if i%3 else 'plastic:#3a3f4c',.008)
    TU([(-.192,0,.32),(-.185,.05,.42),(-.09,.09,.50),(.09,.09,.50),(.185,.05,.42),(.192,0,.32)],.008,'steel',smooth=True); C(-.06,.093,.505,.014,.12,'wood:walnut','x',seg=12)
    with at(.27,-.04,.016,-12,0,14): C(0,0,.16,.009,.36,'steel',seg=10); T(0,0,.54,.022,.006,'steel','y',seg=14); B(0,-.012,.0,.12,.012,.16,'steel',.004); B(0,.0,.0,.12,.05,.01,'steel',0)
@item(1)
def fishcrate():
    # buzlu balık kasası, iki kasa üst üste
    def crate(z,rz):
        with at(0,0,z,rz):
            B(0,0,.0,.66,.42,.018,'wood:pine',.003)
            for s in(-1,1):
                for h in(.02,.105): B(0,s*.205,h,.68,.016,.07,'wood:pine',.004); B(s*.335,0,h,.016,.40,.07,'wood:pine',.004)
                for x in(-.315,.315): B(x,s*.19,.0,.03,.03,.185,'wood:walnut',.004)
    crate(0,3); crate(.19,-2); z=.19
    B(0,0,z+.02,.62,.38,.105,'plastic:#cfe6f2',.02)
    import random; r=random.Random(5)
    for i in range(22): w=r.uniform(.03,.055); B(r.uniform(-.27,.27),r.uniform(-.15,.15),z+.115,w,w*.9,.022,'plastic:white',.006,rz=r.uniform(0,90))
    def fish(x,y,rz,c,s=1):
        with at(x,y,z+.142,rz,0,0,s):
            S(0,0,0,.05,c,(2.7,.95,.62),seg=20); S(.012,0,-.008,.048,'plastic:white',(2.3,1.0,.5),seg=16)
            EXTp=[(-.12,0),(-.185,.05),(-.165,0),(-.185,-.05)]
            with at(0,0,-.006): EXT(EXTp[::-1],.012,c,0)
            with at(.0,.03,-.004): EXT([(.03,0),(-.05,0),(-.03,.035)],.01,c,0)
            for s_ in(-1,1): S(.098,s_*.022,.014,.0085,'plastic:black',seg=8)
    fish(-.14,.09,8,'plastic:teal'); fish(.13,.10,186,'plastic:#637c96'); fish(-.10,-.02,176,'plastic:#637c96'); fish(.16,-.01,-6,'plastic:teal'); fish(-.13,-.12,4,'plastic:teal'); fish(.13,-.12,183,'plastic:orange',.95)
@item(1)
def doortray():
    # kapı önünde alçak iskemle, üstünde çay tablası
    for x in(-.17,.17):
        for y in(-.17,.17): C(x,y,0,.018,.34,'wood:walnut',seg=10)
    for y in(-.17,.17): C(-.17,y,.13,.011,.34,'wood:walnut','x',seg=8)
    for x in(-.17,.17): C(x,.17,.17,.011,.34,'wood:walnut','y',seg=8)
    B(0,0,.33,.40,.40,.03,'wood:oak',.012); 
    for i in range(5): B(0,-.15+i*.075,.355,.37,.05,.012,'plastic:yellow' if i%2 else 'plastic:#e4d2b0',.004)
    z=.368; LA([(.001,0),(.20,0),(.225,.022),(.23,.022),(.206,-.004),(.001,-.004)],'chrome',0,0,z,36)
    for a in range(3): q=tau*a/3+.5; TU([(.215*cos(q),.215*sin(q),z+.02),(.10*cos(q),.10*sin(q),z+.30),(0,0,z+.40)],.006,'chrome',smooth=True)
    T(0,0,z+.43,.03,.006,'chrome','y',seg=16)
    for k in range(4): q=tau*k/4+.95; x,y=.125*cos(q),.125*sin(q); C(x,y,z+.002,.05,.006,'plastic:white',r2=.056,seg=20); teaglass(x,y,z+.008,1.1)
    C(0,0,z+.002,.035,.04,'plastic:white',seg=16); [B(.012*(i%2*2-1),.012*(i//2*2-1),z+.036,.02,.02,.018,'plastic:cream',.002,rz=i*20) for i in range(4)]
