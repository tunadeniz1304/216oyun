"""Küçük parçaların yeni çeşitleri (#958). Ölçüler oyundaki gibi (1 = 1 birim). Duvara asılanların ortası sıfır, arkası y=0."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
IT.clear()
@item(1)
def tulipsconce():
    with at(0,0,0,0,90): LA([(.001,0),(.07,0),(.07,.012),(.045,.026),(.001,.034)],'brass',seg=28,sx=1,sy=1.7)
    S(0,-.05,-.03,.024,'brass')
    for s in(-1,1):
        TU([(0,-.045,-.03),(s*.05,-.075,-.075),(s*.105,-.09,-.06),(s*.115,-.09,.0)],.009,'brass',smooth=True)
        LA([(.001,0),(.03,.004),(.034,.016),(.02,.022)],'brass',s*.115,-.09,-.005,20)
        LA(spl([(.016,0),(.042,.03),(.046,.07),(.038,.105),(.056,.14)])+[(.046,.138),(.001,.05)],'glow:#ffd58a@3',s*.115,-.09,.012,24)
@item(1)
def marbletable():
    LA(spl([(.001,.10),(.06,.10),(.075,.13),(.035,.19),(.03,.26),(.05,.33),(.058,.39),(.03,.45),(.035,.49),(.13,.525),(.001,.526)]),'wood:walnut',seg=28)
    for k in range(3):
        a=tau*k/3+pi/2; c,s=cos(a),sin(a); TU([(.03*c,.03*s,.17),(.11*c,.11*s,.15),(.17*c,.17*s,.06),(.235*c,.235*s,.028)],.02,'wood:walnut',smooth=True); S(.235*c,.235*s,.026,.026,'brass')
    C(0,0,.525,.395,.035,'marble:cream',seg=56,bev=.01); T(0,0,.541,.396,.011,'brass')
    for a,b in(((-.3,.1),(.05,.22)),((-.1,-.3),(.26,-.05)),((-.02,.02),(.2,.14))): TU([(a[0],a[1],.5595),((a[0]+b[0])/2+.03,(a[1]+b[1])/2-.02,.5595),(b[0],b[1],.5595)],.003,'plastic:grey',smooth=True)
@item(1)
def sunsetpainting():
    W,H=.5,.4
    for x,z,w,h in((0,H-.03,1,.06),(0,-H+.03,1,.06),(W-.03,0,.06,.8),(-W+.03,0,.06,.8)): B(x,-.02,z-h/2,w,.04,h,'gold',.012)
    for x,z,w,h in((0,H-.075,.86,.02),(0,-H+.075,.86,.02),(W-.075,0,.02,.68),(-W+.075,0,.02,.68)): B(x,-.022,z-h/2,w,.044,h,'plastic:cream',.004)
    for sx in(-1,1):
        for sz in(-1,1): S(sx*(W-.035),-.04,sz*(H-.035),.032,'gold')
    for i,c in enumerate(('#7a2a5a','#c23a5a','#e8643c','#f2a03c','#f4c85a')): B(0,-.006,.32-.085*(i+1),.84,.012,.086,'plastic:'+c,0)
    B(0,-.006,-.325,.84,.012,.22,'plastic:#1c4a6a',0); C(.08,-.012,-.10,.13,.004,'plastic:#f7e08a','y',seg=32); B(0,-.0175,-.325,.84,.002,.22,'plastic:#1c4a6a',0)
    for k,w in enumerate((.24,.18,.12,.07)): B(.08,-.02,-.135-k*.045,w,.004,.014,'plastic:#f4c85a',0)
    TU([(-.27,-.022,-.31),(-.25,-.022,-.1),(-.2,-.022,.12)],.011,'plastic:#1c1420',smooth=True)
    for a in(15,60,110,160,200,-25): r=rad(a); TU([(-.2,-.022,.12),(-.2+.09*cos(r),-.022,.12+.09*sin(r)+.03),(-.2+.16*cos(r),-.022,.12+.15*sin(r)-.02)],.009,'plastic:#1c1420',smooth=True)
@item(1)
def sunburstclock():
    for k in range(24):
        a=tau*k/24; r=.33 if k%2==0 else .27; w=.011 if k%2==0 else .017; c,s=cos(a),sin(a)
        ray=[(.14*c-w*s,.14*s+w*c),(r*c,r*s),(.14*c+w*s,.14*s-w*c)]
        with at(0,-.012,0,0,90): EXT(ray[::-1],.012,'gold' if k%2==0 else 'wood:walnut',0)
        if k%2==0: S(r*c,-.018,r*s,.013,'gold')
    C(0,0,0,.165,.03,'gold','y',seg=40); C(0,-.03,0,.145,.006,'plastic:cream','y',seg=40)
    for k in range(12): a=tau*k/12; q=.118; b=.02 if k%3==0 else .011; C(q*cos(a),-.036,q*sin(a),b*.6,.003,'plastic:black','y',seg=10)
@item(1)
def retromic():
    LA(spl([(.001,0),(.15,0),(.155,.02),(.12,.04),(.03,.055),(.018,.09)]),'plastic:black',seg=32); T(0,0,.022,.152,.008,'chrome')
    C(0,0,.05,.012,.88,'chrome',seg=14); C(0,0,.5,.019,.05,'brass',seg=16); TU([(-.052,0,1.06),(-.05,0,.96),(0,0,.93),(.05,0,.96),(.052,0,1.06)],.008,'chrome',smooth=True)
    with at(0,0,1.055,0,-14):
        LA([(.001,-.095),(.03,-.09),(.05,-.07),(.055,-.045),(.055,.045),(.05,.07),(.03,.09),(.001,.095)],'chrome',seg=28)
        [T(0,0,z,.056,.0055,'plastic:black') for z in(-.045,-.027,-.009,.009,.027,.045)]; B(0,-.054,-.075,.026,.012,.15,'chrome',.004); C(0,-.056,-.0,.011,.006,'plastic:red','y',seg=14)
@item(1)
def traveltrunk():
    c='leather:#5a3420'; B(0,0,.03,.72,.42,.25,c,.02); B(0,0,.285,.72,.42,.13,c,.03); B(0,0,.274,.735,.435,.018,'brass',.004)
    for x in(-.2,.2): B(x,0,.024,.05,.434,.405,'wood:walnut',.01); B(x,-.222,.24,.036,.012,.07,'brass',.004)
    for sx in(-1,1):
        for sy in(-1,1): B(sx*.343,sy*.193,.022,.055,.055,.06,'brass',.008); B(sx*.343,sy*.193,.362,.055,.055,.06,'brass',.008); C(sx*.3,sy*.16,0,.025,.03,'plastic:black',seg=12)
        TU([(sx*.362,-.07,.21),(sx*.392,-.05,.225),(sx*.392,.05,.225),(sx*.362,.07,.21)],.012,'wood:walnut',smooth=True)
    B(0,-.218,.235,.09,.02,.085,'brass',.008); C(0,-.228,.275,.012,.006,'plastic:black','y',seg=10)
    B(-.055,-.2125,.09,.13,.006,.08,'plastic:cream',.002,0); B(-.055,-.2155,.112,.10,.004,.025,'plastic:red',0); C(.09,-.21,.14,.045,.006,'plastic:teal','y',seg=20); C(.09,-.2155,.14,.026,.003,'plastic:yellow','y',seg=16)
@item(1)
def glassscreen():
    # üç kanat, hafif zikzak; camları oyun çizer (Shapes.GlassScreen)
    for i in range(3):
        with at((i-1)*.545,.05 if i==1 else .0,0,(12,-12,12)[i]):
            for s in(-1,1): C(s*.27,0,0,.018,1.5,'brass',seg=14); S(s*.27,0,1.53,.03,'brass')
            for z in(.12,.62,1.46): B(0,0,z,.52,.022,.026,'brass',.004)
            B(0,0,.146,.5,.014,.474,'wood:walnut',.004); [TU([(0,s*.010,.17),(.21*sin(rad(a)),s*.010,.17+.4*cos(rad(a)))],.006,'brass') for a in(-50,-25,0,25,50) for s in(-1,1)]
