import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
from m1 import chair,ped,teaglass,stool
IT.clear()
def frame(w,h,z=0,m='wood:walnut',t=.05,y=0,d=.05):
    for s in(-1,1): B(s*(w/2-t/2),y,z,t,d,h,m,.01); B(0,y,z+(h-t if s>0 else 0),w,d,t,m,.01)
def crate_(x,y,z,w=.62,d=.5,h=.4,t='FISH',c='pine',rz=0):
    with at(x,y,z,rz):
        B(0,0,.02,w-.05,d-.05,h-.05,'wood:#7a5430',.004)
        for k in range(3):
            zz=.0+k*h/3; hh=h/3-.016; [B(0,s*(d/2-.01),zz,w,.02,hh,'woodx:'+c,.004) for s in(-1,1)]; [B(s*(w/2-.01),0,zz,.02,d-.04,hh,'woody:'+c,.004) for s in(-1,1)]
        for sx in(-1,1):
            B(sx*(w/2-.04),-d/2-.008,-.0,.06,.016,h-.016,'wood:'+c,.004); [C(sx*(w/2-.04),-d/2-.018,.06+k*.13,.006,.005,'rust','y',seg=10) for k in range(3)]
        for k in range(4): B(0,-d/2+(k+.5)*d/4,h-.016,w,d/4-.014,.018,'woodx:'+c,.004)
        if t: X(t,0,-d/2-.012,h*.5,.13,'plastic:#1d1512','f','stencil',.001,0)
def fishbits(): pass
@item(1,yaw=30)
def shelfdoor():
    w='wood:mahog'; B(-.0,.12,0,1.3,.04,2.1,w); [B(s*.63,0,0,.05,.32,2.1,'wood:walnut',.01) for s in(-1,1)]; B(0,-.01,2.08,1.42,.38,.09,'wood:walnut',.03); B(0,-.01,0,1.36,.36,.14,'wood:walnut',.02)
    R=random.Random(4)
    for k in range(5):
        z=.14+k*.39; B(0,0,z,1.22,.3,.03,'wood:oak',.006); x=-.58
        if k in(0,3):
            for i in range(6): 
                with at(-.5+i*.2,-.03,z+.03): C(0,0,0,.075,.2,'gloss:'+R.choice(('red','#c98a2c','green','#1b4c96','cream'))); C(0,0,.2,.077,.02,'brass'); C(0,0,.06,.0758,.08,'plastic:cream')
        else:
            while x<.55:
                b=R.uniform(.025,.06); h=R.uniform(.22,.31); c=R.choice(('dred','green','navy','brown','#8a6a2a','#5a2a4a','cream')); B(x+b/2,-.02,z+.03,b-.004,.2,h,'leather:'+c,.004); [B(x+b/2,-.122,z+.03+h*q,b-.003,.004,.008,'gold',.001) for q in(.2,.75)]; x+=b
    with at(.68,.16,0,-52): B(.42,0,0,.84,.05,2.06,'woodx:walnut',.01); TU([(.72,-.05,.95),(.72,-.1,1.0),(.72,-.1,1.15),(.72,-.05,1.2)],.012,'brass',smooth=True)
    TU([(.66,.0,2.12),(1.6,.2,2.12)],.012,'steel'); lamp((1.05,-.35,1.2),14,'#ff9a3c',.2); B(1.10,.30,0,.86,.02,2.08,'glow:#ffb765@1.1',0); B(1.60,.24,0,.16,.1,2.3,'plastic:#cdbb98',.01); B(.43,.24,2.1,2.5,.1,.2,'plastic:#cdbb98',.01); B(-.74,.24,0,.16,.1,2.3,'plastic:#cdbb98',.01)
@item(1)
def dummystock():
    crate_(-.36,0,0); crate_(.32,.02,0,t='TEA'); crate_(-.05,.0,.41,t='ROPE',rz=6); crate_(-.62,-.55,0,.5,.42,.32,'NAILS','oak',-14)
    LA(spl([(.001,0),(.2,.0),(.25,.2),(.26,.35),(.25,.5),(.2,.7),(.001,.7)],5),'wood:oak',.86,-.35); [T(.86,-.35,z,r,.012,'rust') for z,r in((.1,.232),(.24,.258),(.46,.258),(.6,.232))]
    LA(spl([(.001,.82),(.22,.82),(.26,.93),(.2,1.05),(.1,1.12),(.13,1.17),(.001,1.16)],5),'cloth:tan',.12,.0); T(.12,0,1.12,.1,.012,'cloth:cream')
    for k in range(3): T(-.05,-.62,.05+k*.055,.2-.02*k,.03,'cloth:#b79a63')
@item(1,pitch=30)
def fliptable():
    for q,x in((0,-.62),(1,.62)):
        with at(x,q*.12):
            for sx in(-1,1): [TU([(sx*.42,s*.32,0),(sx*.42,0,.70)],.03,'wood:walnut') for s in(-1,1)]; TU([(sx*.42,-.32,.03),(sx*.42,.32,.03)],.026,'wood:walnut'); C(sx*.50-.04,0,.70,.05,.08,'brass','x')
            with at(0,0,.72,0,-0 if q==0 else 14):
                B(0,0,0,.98,.84,.05,'woodx:walnut',.014); ring(rrect(.98,.84,.03),.025,.013,'brass')
                if q==0: [B(-.28+i*.08,-.28+j*.08,.05,.079,.079,.006,'plastic:'+('cream' if (i+j)%2 else 'dred'),.001) for i in range(8) for j in range(8)]; [C(-.28+i*.08,-.28+j*.08,.056,.03,.014,'plastic:'+('black' if j<3 else 'white')) for i in range(8) for j in(0,1,6,7) if (i+j)%2==0]
                else: DEC(rrect(.88,.74,.03),.052,'felt_img:hilo',.94,.76); chips(-.2,-.05,.053,5,'r',.026); chips(.25,.02,.053,7,'b',.026)
    TU([(-.45,-.62,.35),(0,-.8,.42),(.42,-.55,.35)],.018,'gold',smooth=True); LA([(.05,0),(.001,.11)],'gold',seg=20).matrix_world=Matrix.Translation((.42,-.55,.35))@Matrix.Rotation(rad(58),4,'Z')@Matrix.Rotation(rad(100),4,'Y')
@item(1)
def bellbutton():
    B(0,0,0,.9,.42,.66,'wood:mahog',.012); B(0,-.0,.66,.98,.5,.05,'marble:#3a2a24',.014); B(0,-.22,.1,.74,.02,.46,'wood:walnut',.012)
    LA(spl([(.001,.71),(.1,.71),(.105,.725),(.085,.735),(.09,.76),(.075,.8),(.03,.825),(.001,.828)]),'gold',-.2,-.02); C(-.2,-.02,.82,.012,.03,'brass')
    with at(.18,-.24,.60): B(0,.0,-.07,.17,.045,.13,'steel',.012); [C(sx*.065,-.024,.0-.005+sz*.045-.0,.007,.006,'brass','y',seg=8) for sx in(-1,1) for sz in(-1,1)]; C(0,-.022,-.005,.045,.012,'chrome','y'); C(0,-.032,-.005,.034,.022,'glow:red@3','y')
    TU([(.18,-.235,.53),(.18,-.24,.3),(.3,-.24,.2),(.44,-.235,.18)],.007,'plastic:black',smooth=True); lamp((.18,-.4,.6),1.2,'#ff3030'); teaglass(.2,.05,.711,1.2); B(-.02,-.1,.711,.18,.13,.012,'plastic:cream',.003,12); TU([(-.08,-.14,.73),(.06,-.08,.73)],.005,'plastic:#1b4c96')
@item(1,pitch=12)
def blackout():
    frame(1.3,1.25,.25,'wood:walnut',.07); Q(0,.01,.87,1.16,1.1,'glow:#8fb4d0@1.6'); [B(0,-.0,.25+k*.41,1.16,.03,.025,'wood:walnut',.004) for k in(1,2)]; B(0,0,.3,.025,.03,1.15,'wood:walnut',.004); B(0,-.04,.2,1.45,.16,.05,'wood:walnut',.012)
    TU([(-.88,-.13,1.62),(.88,-.13,1.62)],.02,'brass'); [S(s*.9,-.13,1.62,.038,'gold') for s in(-1,1)]; [T(-.8+k*.1,-.13,1.62,.03,.005,'brass','x',18) for k in range(17) if abs(-.8+k*.1)>.18]
    for s in(-1,1):
        with at(s*.53,-.13): CLOTH(.62,1.5,5,.035,'velvet:#101a33',.09); GRID(.66,.03,40,2,lambda x,y:(x,.036*cos(tau*5*x/.62)*.9-.004,.13+y),'cloth:#b98a35')
@item(1)
def samovar():
    # Pirinç semaver (#1207): dilimli gövde, önde musluk, tepede porselen demlik, tepside dört ince belli
    DK='brass:#a87a32'; W='gloss:white'
    LA([(0,0),(.27,0),(.27,.03),(.24,.055),(0,.055)],'brass',seg=64)
    LA([(.225,.055),(.215,.095),(.13,.15),(.085,.215),(.1,.29),(.15,.34),(.145,.375),(.095,.41),(.115,.45),(.23,.5)],'wood:walnut',seg=60,ang=60)
    LA([(.23,.496),(.418,.496),(.418,.532),(.33,.532)],'wood:mahog',seg=80); T(0,0,.514,.42,.013,'brass',seg=80)
    LA([(.001,.536),(.325,.536),(.352,.556),(.362,.556),(.342,.53)],'chrome',seg=76)
    with at(0,.045,-.035,-14,s_=1.07):
        # ayaklar, iki katlı kare kaide, boyun
        [S(sx*.11,sy*.11,.553,.02,DK) for sx in(-1,1) for sy in(-1,1)]; B(0,0,.566,.27,.27,.026,'brass',.008); B(0,0,.592,.205,.205,.02,DK,.006)
        LA([(.092,.612),(.066,.63),(.05,.655),(.056,.688),(.09,.712),(.125,.73)],'gold',seg=48,ang=60)
        # dilimli gövde: 14 boğum, omuza doğru genişler
        pr=[(.125,.73),(.158,.762),(.18,.83),(.194,.915),(.196,.985),(.182,1.03),(.166,1.05)]; n=14*6; v=[]; f=[]; m=len(pr)
        for i in range(n):
            a=tau*i/n
            for k,(r,z) in enumerate(pr): q=r*(1-.085*(1-abs(cos(7*a)))**2*sin(pi*(k+.4)/(m-.2))); v.append((q*cos(a),q*sin(a),z))
        for i in range(n): f+=[(i*m+k,(i+1)%n*m+k,(i+1)%n*m+k+1,i*m+k+1) for k in range(m-1)]
        put(mesh(v,f),'gold',ang=50)
        T(0,0,.733,.13,.011,DK); T(0,0,1.053,.168,.013,DK)
        LA([(.168,1.058),(.158,1.088),(.125,1.112),(.094,1.126),(.084,1.15)],'gold',seg=60,ang=60)
        # taç: demliğin oturduğu delikli bilezik
        LA([(.084,1.148),(.104,1.156),(.104,1.168),(.07,1.168)],DK,seg=52); [B(.093*cos(tau*k/10),.093*sin(tau*k/10),1.166,.014,.018,.03,DK,0,math.degrees(tau*k/10)) for k in range(10)]
        LA([(.001,1.19),(.1,1.19),(.104,1.198),(.1,1.206),(.06,1.206)],'gold',seg=52)
        # yan kulplar: pirinç kollar, koyu tutamak
        for s in(-1,1):
            for z in(.915,1.0): TU([(s*.17,0,z),(s*.225,0,z+.012),(s*.252,0,.965)],.012,'brass',smooth=True); rod_(s*.17,0,z,.026,.02,DK,'x',s)
            LA([(.001,.895),(.012,.897),(.021,.92),(.021,1.01),(.012,1.033),(.001,1.035)],'plastic:black',s*.248,0,0,40)
        # musluk: gövdeden çıkan boru, aşağı bükülen ağız, kelebek anahtar
        rod_(0,-.165,.815,.044,.03,DK,'y',-1); rod_(0,-.18,.815,.021,.09,'brass','y',-1); S(0,-.265,.815,.032,'gold')
        TU([(0,-.27,.815),(0,-.31,.812),(0,-.322,.79),(0,-.322,.752)],.017,'brass',smooth=True); rod_(0,-.322,.74,.023,.022,DK)
        rod_(0,-.265,.84,.012,.04,DK); [S(sx*.027,-.265,.895,.024,'brass',(1,.45,.85),16) for sx in(-1,1)]
        # iki madalya
        for a in(-38,38):
            with at(0,0,.93,a): rod_(0,-.18,0,.03,.016,DK,'y',-1); rod_(0,-.194,0,.02,.008,'gold','y',-1)
        # demlik: basık porselen gövde, kırmızı kuşak, kapak
        LA([(.05,1.206),(.086,1.22),(.112,1.262),(.117,1.31),(.1,1.36),(.062,1.395)],W,seg=64,ang=70); T(0,0,1.312,.115,.0085,'gloss:red')
        LA([(.066,1.394),(.064,1.41),(.042,1.434),(.012,1.446),(.001,1.447)],W,seg=44,ang=60); T(0,0,1.396,.065,.0082,'gold'); S(0,0,1.462,.021,'gloss:red')
        # gaga ve kulp yanlardan okunsun
        sp=((-.09,1.268,.036),(-.135,1.295,.029),(-.172,1.335,.021),(-.196,1.378,.016),(-.222,1.402,.013)); k=10; v=[]
        for i,(x,z,r) in enumerate(sp):
            (x0,z0,_),(x1,z1,_)=sp[max(0,i-1)],sp[min(len(sp)-1,i+1)]; d=math.hypot(x1-x0,z1-z0); nx,nz=-(z1-z0)/d,(x1-x0)/d
            v+=[(x+r*cos(tau*j/k)*nx,r*sin(tau*j/k),z+r*cos(tau*j/k)*nz) for j in range(k)]
        put(mesh(v,[tuple(range(k)),tuple(range(k*(len(sp)-1),k*len(sp)))]+[(i*k+j,i*k+(j+1)%k,(i+1)*k+(j+1)%k,(i+1)*k+j) for i in range(len(sp)-1) for j in range(k)]),W,ang=60)
        TU([(.09,0,1.365),(.145,0,1.405),(.198,0,1.378),(.192,0,1.3),(.145,0,1.258),(.096,0,1.258)],.0135,W,smooth=True)
    # damla tası
    LA([(.001,.545),(.042,.538),(.062,.565),(.068,.596),(.06,.596),(.048,.565),(.001,.556)],'brass',-.083,-.289,0,44,60)
    for a in(-2.98,-2.46,-1.13,-.6): teacup(.283*cos(a),.283*sin(a),.538,math.degrees(a))
def rod_(x,y,z,r,h,m,ax='z',s=1): 
    with at(x,y,z,0,-90*s if ax=='y' else 0,90*s if ax=='x' else 0): return LA([(.001,0),(r,0),(r,h),(.001,h)],m,seg=34)
def teacup(x,y,z,rz):
    """Uzaktan da ince belli okunan bardak: çayı dolu, ağzı açık renk, altın halkalı; tabağında şeker ve kaşık"""
    with at(x,y,z,rz,s_=1.32):
        LA([(.034,0),(.054,.015),(.03,.008),(.001,.008)],'gloss:white',seg=48)
        # cam oyunda görünmez: ağzı ve dibi açık renk, çayın üstü yukarıdan seçilir
        LA([(.001,.008),(.024,.008),(.028,.02)],'glass:#d9e8ee',seg=36); LA([(.028,.02),(.0275,.032),(.0205,.05),(.0225,.062)],'liquid:#8f2408',seg=36,ang=70)
        LA([(.0225,.062),(.0305,.09),(.0315,.1),(.0265,.1),(.0255,.09)],'glass:#d9e8ee',seg=36,ang=60); LA([(.001,.086),(.0268,.086),(.0268,.091),(.001,.091)],'liquid:#8f2408',seg=36)
        B(.037,.016,.011,.015,.013,.012,'gloss:white',0,25); B(0,-.04,.0145,.06,.005,.003,'chrome',0); S(.036,-.04,.017,.009,'chrome',(1.4,1,.5),10)
@item(1,pitch=-14,yaw=30,floor=False)
def ceilingfan():
    C(0,0,.36,.09,.05,'brass'); C(0,0,.1,.018,.3,'brass'); LA(spl([(.001,-.06),(.08,-.05),(.14,0),(.14,.06),(.08,.1),(.001,.1)]),'brass'); LA(spl([(.001,-.2),(.07,-.19),(.12,-.13),(.09,-.06)]),'glow:#ffe2b0@4')
    for a in range(5):
        with at(0,0,.02,a*72+10): EXT([(.12,-.02),(.24,-.045),(.3,-.03),(.3,.03),(.24,.045),(.12,.02)],.012,'brass',.004)
        with at(0,0,.012,a*72+10,8): EXT([(.26,-.05),(.4,-.075),(.8,-.085),(.86,-.05),(.86,.05),(.8,.085),(.4,.075),(.26,.05)],.014,'woodx:walnut',.005)
    TU([(.05,0,-.1),(.05,0,-.42)],.003,'brass'); S(.05,0,-.43,.014,'wood:oak')
@item(1)
def moneycounter():
    B(0,0,0,1.0,.55,.05,'wood:walnut',.012); 
    with at(-.18,.0,.05): EXT([(-.17,0),(.17,0),(.17,.2),(.06,.27),(-.06,.2),(-.17,.12)],.36,'plastic:#d8d2c0',.016,'x'); B(0,.10,.2,.25,.02,.16,'plastic:char',.004); [B(0,.06-k*.008,.225+k*.004,.2,.004,.1,'plastic:#4c8a5c',.001) for k in range(6)]; B(0,-.19,.02,.26,.08,.02,'plastic:char',.004); [B(0,-.2-k*.0,.04+k*.009,.2,.09,.008,'plastic:#4c8a5c',.001,k*2) for k in range(4)]
    with at(-.18,-.118,.215,0,37): B(0,0,0,.2,.07,.006,'plastic:black',.002); X('0850',-.03,0,.007,.05,'glow:#40ff8a@4','t','mono',.001,0); [C(.075,.02-k*.03,.006,.009,.006,'plastic:'+('red','green')[k],seg=16) for k in range(2)]
    for i in range(3):
        for j in range(4-i):
            with at(.2+i*.14,.0-(i%2)*.1,.05+j*.042,R_(6)): B(0,0,0,.17,.085,.04,'plastic:#3f7f50',.003); B(0,0,.0,.035,.088,.041,'plastic:'+('cream','#c98a2c')[j%2],.002); B(.055,0,.0402,.02,.05,.001,'plastic:#2d5f3a',0)
    LA(spl([(.001,.05),(.03,.05),(.035,.12),(.06,.2),(.055,.23)]),'cloth:#8a7a5a',.34,-.19) if 0 else None; TU([(-.42,.15,.06),(-.48,.2,.03),(-.5,.27,.0)],.006,'plastic:black',smooth=True)
def R_(a): return random.uniform(-a,a)
@item(1)
def pooltable():
    L,W=2.3,1.25; h=.78; [leg(sx*(L/2-.17),sy*(W/2-.17),h-.12,'wood:mahog',.075) for sx in(-1,1) for sy in(-1,1)]; B(0,0,h-.2,L-.06,W-.06,.16,'wood:mahog',.02); B(0,0,h-.04,L-.1,W-.1,.04,'felt:#0f5f43',.002)
    for s in(-1,1): 
        B(0,s*(W/2-.05),h-.03,L,.1,.07,'woodx:walnut',.018); B(s*(L/2-.05),0,h-.03,.1,W-.18,.07,'woody:walnut',.018)
        for q in(-1,1): EXT([(q*.07,s*(W/2-.1)),(q*(L/2-.16),s*(W/2-.1)),(q*(L/2-.2),s*(W/2-.145)),(q*.1,s*(W/2-.145))],.04,'felt:#0c4f38',.004).location.z=h
        EXT([(s*(L/2-.1),W/2-.17),(s*(L/2-.1),-W/2+.17),(s*(L/2-.145),-W/2+.21),(s*(L/2-.145),W/2-.21)],.04,'felt:#0c4f38',.004).location.z=h
        [S(-L/2+.3+k*.285,s*(W/2-.05),h+.041,.008,'plastic:cream',(1,1,.3),12) for k in range(7)]
    for x,y in((-1,-1),(1,-1),(-1,1),(1,1),(0,-1),(0,1)):
        px,py=x*(L/2-.09),y*(W/2-.085); C(px,py,h+.002,.062,.004,'plastic:black'); T(px,py,h+.042,.062,.011,'brass'); LA(spl([(.06,0),(.055,-.08),(.03,-.13),(.001,-.14)]),'leather:#3a2010',px,py,h-.02)
    k=0; cs=('yellow','#1b4c96','red','purple','orange','green','dred','black','yellow','#1b4c96','red','purple','orange','green','dred')
    for r in range(5):
        for q in range(r+1): S(.45+r*.05,(q-r/2)*.058,h+.029,.0285,'gloss:'+cs[k]); C(.45+r*.05,(q-r/2)*.058,h+.055,.011,.003,'plastic:white',seg=14); k+=1
    S(-.55,.02,h+.029,.0285,'gloss:white'); TU([(-1.75,.12,h+.22),(-.62,.025,h+.045)],.011,'wood:oak'); TU([(-1.75,.12,h+.22),(-1.35,.087,h+.158)],.0145,'wood:ebony'); B(.2,W/2-.05,h+.04,.03,.03,.025,'plastic:#4aa0d8',.004)
@item(1)
def umbrella():
    LA(spl([(.001,0),(.14,0),(.15,.02),(.13,.06),(.14,.5),(.155,.54),(.14,.55),(.125,.5),(.12,.05),(.001,.04)]),'brass'); [T(0,0,z,.139,.006,'gold') for z in(.12,.44)]
    for k,(c,a) in enumerate((('black',10),('dred',130),('green',250))):
        with at(.035*cos(rad(a)),.035*sin(rad(a)),.05,a,0,5): 
            LA([(.012,.0),(.03,.12),(.045,.45),(.03,.52),(.014,.55)],'cloth:'+c,seg=16,sx=1); TU([(0,0,.0),(0,0,.72),(0,.02,.8),(0,.07,.82),(0,.11,.77)],.013,'wood:oak',smooth=True); T(0,0,.38,.045,.006,'cloth:'+c)
@item(1)
def gumball():
    LA(spl([(.001,0),(.17,0),(.18,.03),(.08,.06),(.035,.1),(.03,.55),(.05,.6)]),'gloss:black'); LA(spl([(.05,.6),(.15,.62),(.16,.66),(.13,.7),(.12,.86),(.16,.92),(.15,.94)]),'gloss:red'); B(0,-.13,.72,.13,.05,.13,'chrome',.012); C(0,-.155,.80,.028,.03,'chrome','y'); B(0,-.18,.8,.06,.015,.012,'chrome',.004); B(0,-.15,.665,.09,.05,.045,'chrome',.01)
    LA(spl([(.13,.93),(.21,1.02),(.225,1.14),(.18,1.27),(.12,1.32)],7),'glass'); R=random.Random(1)
    for _ in range(170):
        z=R.uniform(.96,1.2); r=.185*math.sqrt(max(0,1-((z-1.12)/.2)**2))*R.uniform(.0,1)**.35; a=R.uniform(0,tau); S(r*cos(a),r*sin(a),z,.026,'gloss:'+R.choice(('red','yellow','#1b7ac8','#2ca05a','pink','white','orange')),seg=12)
    LA(spl([(.13,1.31),(.15,1.33),(.12,1.38),(.03,1.41),(.03,1.43),(.001,1.44)]),'gloss:red')
@item(1,pitch=12)
def dartboard():
    EXT(rrect(1.0,1.0,.04),.04,'cloth:#5a3a22',.006,'y') ; frame(1.06,1.06,-.53,'wood:walnut',.05,0,.07)
    with at(0,-.02,0,0,90):
        LA([(.001,0),(.4,0),(.4,.05),(.38,.055),(.001,.055)],'plastic:black',seg=80); order=[20,1,18,4,13,6,10,15,2,17,3,19,7,16,8,11,14,9,12,5]
        for k,n in enumerate(order):
            a0,a1=pi/2-(k-.5)*tau/20,pi/2-(k+.5)*tau/20
            for r0,r1,c in((.03,.17,('#111015','#e8dcbc')[k%2]),(.17,.19,('red','green')[k%2]),(.19,.29,('#111015','#e8dcbc')[k%2]),(.29,.31,('red','green')[k%2])): p=[(r0*cos(a0+(a1-a0)*q/4),r0*sin(a0+(a1-a0)*q/4)) for q in range(5)]+[(r1*cos(a1+(a0-a1)*q/4),r1*sin(a1+(a0-a1)*q/4)) for q in range(5)]; EXT(p,.004,'felt:'+c,0).location.z+=0; bpy.data.objects[-1] if 0 else None
            X(str(n),.35*cos((a0+a1)/2),.35*sin((a0+a1)/2),.056,.048,'chrome','t','sans',.002,0)
            TU([(.03*cos(a0),.03*sin(a0),.06),(.312*cos(a0),.312*sin(a0),.06)],.0015,'chrome')
        [T(0,0,.06,r,.0018,'chrome',seg=64) for r in(.03,.17,.19,.29,.312)]; C(0,0,.055,.03,.006,'felt:green'); C(0,0,.057,.013,.006,'felt:red')
    # dart sektörlerini öne taşı
    for o in bpy.data.objects:
        if o.type=='MESH' and o.data.materials and o.data.materials[0].name.startswith('felt:') and len(o.data.vertices)==20: o.matrix_world=o.matrix_world@Matrix.Translation((0,0,.0555))
    for x,z,c in((.03,.12,'red'),(-.11,-.05,'#1b4c96'),(.18,-.1,'red')):
        with at(x,-.08,z,0,90,4): LA([(.001,0),(.003,.03),(.007,.04),(.007,.09),(.003,.095),(.003,.15)],'brass',seg=12); [EXT([(0,0),(.028,.012),(.028,.05),(0,.06)],.0015,'plastic:'+c,0,'y') for _ in(0,)]; B(0,0,.13,.05,.002,.045,'plastic:'+c,0); B(0,0,.13,.002,.05,.045,'plastic:'+c,0)
@item(1,pitch=32)
def housecat():
    LA(spl([(.001,0),(.36,0),(.42,.06),(.4,.14),(.33,.12),(.28,.07),(.001,.06)]),'cloth:dred'); LA(spl([(.001,.06),(.29,.07),(.3,.1),(.001,.12)]),'cloth:cream'); f='velvet:#b5622a'; g='velvet:#e9d6bb'
    S(.0,.02,.2,.2,f,(1.15,.95,.62)); S(-.13,-.02,.2,.13,f,(1,1,.75)); S(.15,-.12,.22,.105,f,(1.02,.95,.92)); S(.17,-.2,.195,.048,g,(1.25,.8,.75)); 
    for s in(-1,1): 
        with at(.15+s*.055,-.12,.29,0,0,s*14): LA([(.036,0),(.02,.04),(.002,.07)],f,seg=16,sy=.5); LA([(.022,.002),(.012,.03),(.001,.05)],'velvet:#e9a596',0,-.012,0,12,sy=.35)
        TU([(.15+s*.055-.022,-.208,.232),(.15+s*.055,-.215,.225),(.15+s*.055+.022,-.206,.232)],.0045,'plastic:#2a150c',smooth=True); [TU([(.17+s*.035,-.235,.195+q*.01),(.17+s*.13,-.24,.19+q*.022)],.0012,'plastic:white') for q in(-1,0,1)]
    S(.172,-.24,.208,.009,'plastic:#c25a5a',(1.3,.8,.8)); TU([(-.2,.05,.16),(-.25,-.1,.13),(-.14,-.22,.12),(.02,-.255,.12),(.12,-.25,.125)],.034,f,smooth=True); S(.125,-.25,.125,.036,g); S(.05,-.17,.12,.04,g,(1.5,1,.7))
    for k in range(4): 
        a=-.12+k*.075; TU([(a,-.12+.0,.29-abs(a)*.2),(a+.0,.03,.327-abs(a)*.25),(a,.15,.27-abs(a)*.2)],.0095,'velvet:#7a3a14',smooth=True)
@item(1,pitch=14)
def birdcage():
    LA(spl([(.001,0),(.17,0),(.18,.02),(.06,.05),(.02,.1),(.018,.9),(.05,.95),(.001,.96)]),'brass'); z=.96; LA([(.001,z),(.2,z),(.21,z+.02),(.2,z+.05),(.001,z+.05)],'brass'); 
    for k in range(22): a=k*tau/22; TU([(.195*cos(a),.195*sin(a),z+.04),(.195*cos(a),.195*sin(a),z+.36),(.16*cos(a),.16*sin(a),z+.47),(.08*cos(a),.08*sin(a),z+.55),(.01*cos(a),.01*sin(a),z+.58)],.0035,'gold',smooth=True)
    [T(0,0,z+q,.196,.005,'gold') for q in(.2,.36)]; T(0,0,z+.62,.035,.006,'gold','y'); S(0,0,z+.58,.02,'gold'); TU([(-.1,0,z+.3),(.1,0,z+.3)],.007,'wood:oak'); [TU([(s*.1,0,z+.3),(s*.05,0,z+.5)],.002,'gold') for s in(-1,1)]
    S(.02,0,z+.225,.05,'velvet:yellow',(.85,1,1.25)); S(.02,-.02,z+.3,.034,'velvet:yellow'); LA([(.011,0),(.001,.024)],'plastic:orange',seg=10).matrix_world=Matrix.Translation((.02,-.052,z+.298))@Matrix.Rotation(pi/2,4,'X'); [S(.02+s*.015,-.047,z+.308,.005,'gloss:black') for s in(-1,1)]; [TU([(.02+s*.045,.0,z+.25),(.02+s*.04,.05,z+.19)],.014,'velvet:#c99a1a') for s in(-1,1)]; TU([(.02,.04,z+.19),(.02,.08,z+.12)],.011,'velvet:#c99a1a')
    LA(spl([(.001,z+.055),(.03,z+.055),(.035,z+.08)]),'gloss:white',-.1,-.08)
@item(1,pitch=10)
def shipwheel():
    for r,q in((.44,.03),(.40,.014),(.48,.012)): T(0,0,0,r,q,'wood:mahog' if q>.02 else 'brass','y',80)
    with at(0,0,0,0,90): LA(spl([(.001,-.05),(.09,-.05),(.1,-.02),(.1,.02),(.06,.05),(.05,.07),(.001,.08)]),'brass'); [C(.075*cos(a),.075*sin(a),.03,.008,.01,'gold',seg=8) for a in [k*tau/8 for k in range(8)]]
    for k in range(8):
        a=k*tau/8+pi/8
        with at(0,0,0,0,0,math.degrees(a)): LA(spl([(.018,.09),(.016,.14),(.026,.2),(.016,.27),(.02,.34),(.02,.38)]),'wood:oak',seg=20); LA(spl([(.016,.50),(.018,.54),(.028,.61),(.024,.67),(.012,.695),(.001,.70)]),'wood:oak',seg=20); C(0,0,.40,.021,.08,'brass',seg=20)
@item(1,pitch=10)
def fishnet():
    EXT(rrect(1.5,1.1,.03),.03,'woodx:#5a4330',.004,'y').location.y=.06; f=lambda u,v:(u*1.4,-.02-.05*sin(pi*(u+.5))*(1-v)-.02*sin(u*9),.45-(v+.5)*.95*(.75+.25*cos(u*3))-.0)
    N=17; Mv=12
    for i in range(N): TU([f(-.5+(i+(j%2)*.5)/N,-.5+j/Mv) for j in range(Mv+1)],.0045,'cloth:#c9b98a'); TU([f(-.5+(i+1-(j%2)*.5)/N,-.5+j/Mv) for j in range(Mv+1)],.0045,'cloth:#c9b98a')
    TU([f(-.5+k/20,-.5) for k in range(21)],.012,'cloth:#b08a4a'); [S(*f(-.45+k*.15,-.49),.036,'plastic:'+('orange','#d8d2c0')[k%2],(1,.9,.7)) for k in range(7)]
    LA(spl([(.001,-.1),(.06,-.08),(.1,0),(.06,.08),(.001,.1)],8),'glass:#3a9a8a',.42,-.13,-.12); [T(.42,-.13,-.12,.102,.006,'cloth:#b08a4a',q,30) for q in 'xyz']
    with at(-.28,-.1,-.02,0,0,-12): S(0,0,0,.1,'chrome',(1.9,.45,.75)); EXT([(-.17,0),(-.27,.08),(-.24,0),(-.27,-.08)],.012,'steel',.003,'y'); EXT([(-.04,.06),(.06,.06),(-.02,.12)],.01,'steel',.002,'y'); S(.13,-.035,.015,.012,'gloss:black')
    with at(.12,-.09,.2): [EXT([(.012*cos(b),.012*sin(b)) if 0 else (.11*cos(k*tau/5+pi/2)*(1 if q==0 else .45),.11*sin(k*tau/5+pi/2+(0 if q==0 else 0))*(1 if q==0 else .45)) for k in range(0) for q in(0,1)] or [((.11,.05)[k%2]*cos(k*pi/5+pi/2),(.11,.05)[k%2]*sin(k*pi/5+pi/2)) for k in range(10)],.03,'cloth:#d2602a',.01,'y')]
@item(1,pitch=14)
def modelship():
    B(0,0,0,.95,.3,.04,'wood:mahog',.012); [LA(spl([(.03,.04),(.012,.08),(.02,.14)]),'brass',x,0) for x in(-.2,.2)]; z=.14
    hull=lambda t,s:(.40*t+.0,s*.085*(1-abs(t)**3.0)**.6)
    v=[];f=[]; n=30; L=[(0,.0),(.45,.35),(.85,.75),(1,1.0)]
    for i in range(n+1):
        t=-1+2*i/n; w=.09*max(.02,(1-abs(t)**(2.6 if t>0 else 6)))**.7; sh=.05*t*t
        v+=[(.4*t,s*w*q,z+.0+(.12+sh)*h_) for s in(-1,1) for h_,q in L]
    for i in range(n): 
        for b in(0,4): 
            for k in range(3): a=i*8+b+k; f.append((a,a+1,a+9,a+8))
        a=i*8; f.append((a+3,a+7,a+15,a+11))
    put(mesh(v,f),'wood:mahog',0,ang=50); [TU([(.4*(-1+2*i/n),s*.092*max(.02,(1-abs(-1+2*i/n)**(2.6 if i>n/2 else 6)))**.7,z+q+(.05*(-1+2*i/n)**2)) for i in range(n+1)],.005,'gold') for s in(-1,1) for q in(.12,.085)]
    for x,h in((-.2,.42),(.02,.55),(.22,.42)):
        TU([(x,0,z+.1),(x,0,z+.1+h)],.007,'wood:oak')
        for k in range(3):
            w=.17-.035*k; zz=z+.17+k*h*.27; hh=h*.24; TU([(x+.01,-w*0-.0-.0,zz+hh),(x+.01,.0,zz+hh)],.004,'wood:oak'); GRID(w*1.6,hh,12,8,lambda a,b,x=x,zz=zz,hh=hh:(x+a*.62+.035*(1-(2*b/hh)**2),a*.78,zz+hh/2+b),'cloth:#e8dcbc',80,.002); TU([(x-w*.5,-w*.63,zz+hh),(x+w*.5,w*.63,zz+hh)],.004,'wood:oak')
        EXT([(0,0),(.06,.012),(0,.03)],.002,'plastic:red',0,'y').matrix_world=Matrix.Translation((x,0,z+.1+h-.03))
    TU([(.36,0,z+.18),(.54,0,z+.27)],.006,'wood:oak'); [TU([(.52,0,z+.26),(.22,0,z+.1+.40)],.0015,'plastic:black'),TU([(-.38,0,z+.17),(-.2,0,z+.52)],.0015,'plastic:black'),TU([(.22,0,z+.5),(.02,0,z+.64)],.0015,'plastic:black')]
# ---- yeni, 80'ler
@item(1)
def crttv():
    B(0,0,0,1.0,.5,.45,'wood:walnut',.012); [B(-.24+i*.48,-.25,.05,.44,.02,.35,'wood:mahog',.01) for i in(0,1)]; [S(-.06+i*.12,-.27,.24,.014,'brass') for i in(0,1)]; GRID(1.02,.6,50,30,lambda x,y:(x,y-.04,.453+(-.0 if y>-.26 else -(abs(y+.26)*1.0+.0)) ),'cloth:white',70,.004) if 0 else None
    with at(0,.02,.455): B(0,.02,0,.78,.44,.6,'woodx:walnut',.03); B(0,-.205,.03,.72,.03,.54,'plastic:char',.012); GRID(.5,.42,24,20,lambda a,b:(a-.09,-.225-.022*(1-(2*a/.5)**2)*(1-(2*b/.42)**2),.31+b),'screen:s_news@1.5',80,uv=True); TU([(a-.09,-.224,.31+b) for a,b in rrect(.52,.44,.05)],.012,'plastic:black',True)
    with at(.27,-.21,.455): [ (C(0,-.015,.47-k*.12,.036,.03,'chrome','y'),B(0,-.05,.465-k*.12,.008,.012,.06,'plastic:black',.002)) for k in range(2)]; [B(0,-.012,.07+k*.022,.09,.008,.01,'plastic:grey',.002) for k in range(7)]
    GRID(.62,.5,40,30,lambda x,y:(x,y,1.062-(0 if abs(x)<.4 and y>-.24 else (abs(y+.24))*1.0*(1+.25*cos(x*40)) )),'cloth:white',70,.003); C(-.05,0,1.06,.05,.02,'plastic:black'); [TU([(-.05,0,1.08),(-.05+s*.24,.02,1.48)],.005,'chrome') for s in(-1,1)]; LA(spl([(.001,1.065),(.035,1.065),(.05,1.11),(.025,1.16),(.03,1.19)]),'gloss:#1f7f86',.24,.03); plant(.24,.03,1.18,6,.13,'red',2,.03)
@item(1)
def vhsrack():
    B(0,.1,0,1.0,.03,1.45,'wood:mahog'); [B(s*.5,0,0,.04,.24,1.45,'wood:walnut',.008) for s in(-1,1)]; [B(0,0,k*.35,.98,.24,.03,'wood:walnut',.006) for k in range(5)]; R=random.Random(6)
    for k in range(1,4):
        x=-.46
        while x<.42: c=R.choice(('red','#1b4c96','black','#c98a2c','purple','teal','cream','pink')); B(x+.018,-.02,k*.35+.03,.033,.12,.21,'plastic:'+c,.003); B(x+.018,-.082,k*.35+.08,.026,.003,.12,'plastic:white',0); B(x+.018,-.084,k*.35+.13,.026,.003,.02,'plastic:'+R.choice(('red','yellow','cyan')),0); x+=.037
    with at(0,-.02,.03): B(0,0,0,.62,.26,.12,'plastic:char',.01); B(-.1,-.133,.045,.3,.006,.045,'plastic:black',.003); X('12:00',.2,-.137,.075,.05,'glow:#38ffc0@4','f','mono',.001,0); [B(-.24+k*.05,-.135,.02,.035,.01,.012,'chrome',.003) for k in range(8)]
    with at(-.2,-.02,1.43): B(0,0,0,.19,.105,.025,'plastic:black',.003,12); 
@item(1)
def rotaryphone():
    B(0,0,0,.55,.45,.06,'wood:walnut',.02); GRID(.42,.36,36,30,lambda x,y:(x,y,.066+.003*cos(x*60)*cos(y*60)),'cloth:cream',70,.004)
    with at(0,0,.07): EXT([(-.13,0),(.13,0),(.12,.05),(.06,.13),(.02,.15),(-.06,.05)],.24,'gloss:dred',.02,'x',4) if 0 else EXT([(-.13,0),(.12,0),(.11,.06),(.06,.13),(-.02,.12),(-.11,.045)],.25,'gloss:dred',.022,'x',5)
    with at(0,-.065,.155,0,40):
        C(0,0,-.012,.082,.014,'plastic:cream'); LA([(.03,.004),(.075,.004),(.075,.012),(.03,.012)],'chrome'); [C(.054*cos(a),.054*sin(a),.0105,.0115,.0035,'plastic:black',seg=20) for a in [rad(60+k*28) for k in range(10)]]; C(0,0,.004,.028,.01,'plastic:cream'); TU([(.06,-.05,.02),(.075,-.065,.015)],.004,'chrome')
    for s in(-1,1): TU([(s*.085,.06,.19),(s*.085,.06,.225)],.012,'chrome'); 
    TU([(-.13,.06,.235),(-.09,.06,.258),(.09,.06,.258),(.13,.06,.235)],.018,'gloss:dred',smooth=True); [LA(spl([(.001,0),(.036,.0),(.04,.02),(.02,.04)]),'gloss:dred',s*.13,.06,.205) for s in(-1,1)]; TU([(-.13+.0*k+.02*sin(k*1.3)-.0008*k,.09+k*.0012+.0,.2-k*.0017+.02*cos(k*1.3)) for k in range(80)],.0035,'plastic:black',smooth=True)
@item(1)
def okeytable():
    from m1 import body
    B(0,0,.70,1.0,1.0,.05,'wood:oak',.012); B(0,0,.745,.9,.9,.012,'felt:#0f5a38',.003); [leg(sx*.42,sy*.42,.70,'wood:oak',.045) for sx in(-1,1) for sy in(-1,1)]; R=random.Random(2); cs=('red','#1b4c96','black','#d08a10')
    for a in range(4):
        with at(0,0,.757,a*90,0): EXT([(-.455,0),(-.36,0),(-.37,.02),(-.40,.025),(-.43,.07),(-.455,.07)],.66,'wood:walnut',.004,'x'); [ (B(-.29+k*.043,-.392-q*.028,.03+q*.035,.036,.012,.05,'plastic:cream',.004),X(str(R.randint(1,13)),-.29+k*.043,-.399-q*.028,.062+q*.035,.024,'plastic:'+R.choice(cs),'f','sans',.0005,0)) for q in(0,1) for k in range(14) if R.random()<.8 ]
    [B(-.09+(k%3)*.05,-.05+(k//3)*.062,.757,.036,.05,.012*R.randint(1,5),'plastic:cream',.003,R_(5)) for k in range(9)]; [B(R.uniform(-.2,.2),R.uniform(.1,.24),.757,.036,.05,.012,'plastic:cream',.003,R.uniform(0,180)) for _ in range(6)]; [teaglass(x,y,.757,1.0) for x,y in((.3,.27),(-.3,-.27),(-.28,.3))]
    chair(0,-.86,0,'#1c5a3c','wood:oak'); chair(.86,.0,90,'#1c5a3c','wood:oak'); chair(0,.86,180,'#1c5a3c','wood:oak')
@item(1,pitch=14)
def sodafridge():
    B(0,0,.08,.72,.62,1.62,'gloss:red',.05,seg=5); B(0,0,0,.66,.56,.09,'plastic:black',.01); B(0,-.31,.34,.6,.03,1.14,'chrome',.02); B(0,-.3,.38,.53,.05,1.06,'glow:#e8f2ff@.55',.004); [B(0,-.325,.40+k*.26,.52,.02,.008,'chrome',.002) for k in range(4)]
    for k in range(4): [bottle(-.215+i*.072,-.34,.41+k*.26,('#a8480c','#1f7a3a','#7a1220','#c98a14')[(k+i//4)%4],.72,'plastic:white',.29) for i in range(7)]
    B(0,-.365,.36,.56,.006,1.1,'glass',.002); TU([(.31,-.33,.75),(.35,-.40,.78),(.35,-.40,1.12),(.31,-.33,1.15)],.013,'chrome',smooth=True); B(0,-.30,1.50,.62,.04,.17,'glow:#f5ead0@1.6',.02); X('SODA',0,-.325,1.585,.14,'gloss:red','f','script',.004,.001); lamp((0,-.7,1.0),4,'#dfeaff')
@item(1,pitch=12)
def fusebox():
    B(0,0,0,.6,.08,.8,'paint:#6d7468',.012); B(0,-.045,.06,.5,.02,.68,'paint:#d6d0bd',.004)
    for r in range(2):
        for k in range(4):
            x=-.175+k*.117; z=.5-r*.2; C(x,-.05,z,.042,.035,'gloss:white','y'); C(x,-.085,z,.028,.016,'plastic:cream','y'); C(x,-.098,z,.012,.004,'plastic:'+('red','green','#1b4c96','yellow')[k],'y')
    B(0,-.07,.12,.12,.04,.12,'plastic:black',.008); TU([(0,-.09,.18),(0,-.17,.24)],.014,'gloss:red'); X('MAIN',.14,-.058,.18,.04,'plastic:#1a1a1a','f','stencil',.001,0)
    with at(-.31,-.04,0,-68): B(-.29,0,0,.58,.02,.8,'paint:#6d7468',.006); EXT([(-.36,.3),(-.2,.3),(-.28,.45)],.004,'plastic:yellow',.004,'y').location.y-=.014; X('!',-.28,-.018,.35,.1,'plastic:black','f','sans',.002,0)
    [TU([(-.2+k*.1,0,.8),(-.2+k*.1,.0,1.0),(-.22+k*.12,0,1.15)],.012,'plastic:'+('black','grey','black','grey','black')[k],smooth=True) for k in range(5)]
@item(1)
def ashstand():
    LA(spl([(.001,0),(.15,0),(.16,.02),(.05,.05),(.018,.1),(.03,.3),(.016,.36),(.016,.56),(.03,.6)]),'brass'); LA(spl([(.03,.6),(.13,.62),(.15,.65),(.14,.665),(.1,.64),(.001,.635)]),'chrome'); [TU([(.14*cos(a),.14*sin(a),.668),(.05*cos(a),.05*sin(a),.65)],.006,'plastic:white') for a in(.3,2.5)]; S(.05*cos(.3),.05*sin(.3),.65,.007,'glow:orange@4'); T(0,0,.7,.045,.007,'brass','y'); 
    LA(spl([(.001,0),(.2,.0),(.22,.03),(.2,.05)]),'brass',.5,0) if 0 else None
@item(1,pitch=30)
def kilim(): 
    GRID(1.9,1.2,60,40,lambda x,y:(x,y,.012+.004*sin(x*3+y*5)+.03*max(0,(x-.8)/.15)**2*(y<-.3)*0),'img:kilim',60,.012,True); [TU([(s*.95,-.58+k*.04,.012),(s*1.02,-.58+k*.04+R_(.012),.006)],.006,'cloth:cream') for s in(-1,1) for k in range(30)]
@item(1)
def boombox():
    B(0,0,0,.74,.17,.36,'plastic:#b9bcc0',.025); B(0,-.08,.03,.7,.02,.3,'plastic:char',.012)
    for s in(-1,1):
        with at(s*.235,-.09,.165,0,90): LA(spl([(.001,.02),(.03,.02),(.035,.0),(.095,.012),(.105,.024),(.115,.0)]),'plastic:black'); T(0,0,.012,.117,.007,'chrome'); [T(0,0,.013,.04+k*.018,.002,'plastic:grey') for k in range(4)]
    B(0,-.092,.06,.2,.012,.12,'plastic:black',.006); B(0,-.10,.075,.15,.004,.085,'plastic:cream',.004); [C(s*.035,-.104,.12,.016,.004,'plastic:char','y') for s in(-1,1)]; B(0,-.095,.205,.22,.014,.06,'glow:#ffcf7a@1.4',.004); TU([(.03,-.105,.21),(.03,-.105,.26)],.0025,'plastic:red'); [B(-.09+k*.036,-.1,.29,.03,.02,.02,'chrome',.004) for k in range(6)]
    [C(-.31+k*.05,-.09,.30,.016,.02,'chrome','y') for k in range(3)]; [B(.2+k*.022,-.095,.285,.014,.008,.012+.006*k,'glow:'+('#35d07a','#35d07a','#35d07a','yellow','red')[k]+'@3',.001) for k in range(5)]
    TU([(-.33,0,.34),(-.33,0,.45),(-.3,0,.47),(.3,0,.47),(.33,0,.45),(.33,0,.34)],.013,'chrome',smooth=False); TU([(.25,.05,.36),(.42,.08,.72)],.004,'chrome'); [ (B(-.55,-.12+k*.0,k*.018,.11,.07,.016,'plastic:'+c,.003,k*9)) for k,c in enumerate(('white','red','#1b4c96','yellow'))]
@item(1,pitch=12)
def wallcal():
    EXT(rrect(.42,.62,.012),.03,'wood:walnut',.004,'y'); Q(0,-.02,.02,.36,.46,'img:calendar'); [B(0,-.022-k*.001,-.205+.0,.36,.002,.004,'plastic:white',0) for k in range(3)]
    TU([(.42,0,.42),(.42,-.01,.26)],.004,'cloth:cream'); 
    for r,c,y in((.115,'gloss:#0f3f9a',0),(.078,'gloss:white',-.02),(.052,'gloss:#3aa0e0',-.032),(.026,'gloss:black',-.042)): 
        with at(.42,y,.14,0,90): LA(spl([(.001,.03),(r*.6,.028),(r*.92,.016),(r,.0),(r*.9,-.012),(.001,-.014)]),c)
    [TU([(.42+q*.05,0,.03),(.42+q*.06,0,-.12)],.004,'cloth:#1b4c96') for q in(-1,0,1)]; [S(.42+q*.055,0,-.04,.018,'gloss:'+('#0f3f9a','white','#3aa0e0')[q+1]) for q in(-1,0,1)]
if __name__=='__main__': main()
