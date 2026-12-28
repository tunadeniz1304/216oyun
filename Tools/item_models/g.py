import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
import m1; from m1 import chair,ped,teaglass,stool,body,stad,tray,shoe,wheel
import m3; from m3 import neon,cab,arc_side,wheels
IT.clear()
@item(1,pitch=32)
def g_overunder():
    o=rrect(1.5,1.0,.12); body(o,.78,'felt_img:overunder',1.28,.78,rail='wood:walnut',wood='wood:walnut',rr=.04); [leg(sx*.6,sy*.36,.64,'wood:walnut',.045) for sx in(-1,1) for sy in(-1,1)]
    with at(.42,.2,.80,20,0,14): LA(spl([(.001,.0),(.07,0),(.085,.03),(.075,.16),(.088,.2),(.075,.2),(.065,.16),(.07,.02),(.001,.015)]),'leather:#5b2a17'); T(0,0,.19,.082,.007,'brass'); T(0,0,.03,.083,.006,'brass')
    dice(.05,-.02,.80,5,s=.055,rz=20); dice(.17,.05,.80,3,s=.055,rz=48); chips(-.38,-.05,.80,6,'r',.026); chips(-.3,.12,.80,4,'b',.026); chips(.42,-.22,.80,8,'g',.026); teaglass(-.55,.3,.80,1.2)
    chair(0,-.95,0); chair(.0,.95,180); chair(-1.15,0,-90)
@item(1,pitch=32)
def g_highcard():
    o=[(.62*cos(k*tau/48),.62*sin(k*tau/48)) for k in range(48)]; body(o,.78,'felt_img:highcard',1.06,1.06,rail='wood:walnut',wood='wood:walnut',rr=.04); ped(0,0,.64,'wood:walnut',.2)
    card(-.14,.0,.79,'K','red',8,s=2.1); card(.14,.0,.79,'7','black',-6,s=2.1); [card(.0,.32,.79+k*.003,back=True,rz=k*.7,s=1.6) for k in range(14)]; chips(-.3,-.26,.79,7,'r',.027); chips(.28,-.28,.79,5,'b',.027); ashtray(.42,.2,.79); chair(0,-1.0,0); chair(0,1.0,180)
@item(1,yaw=32,pitch=28)
def g_tombala():
    B(0,0,.72,1.7,.8,.05,'wood:walnut',.012); [leg(sx*.75,sy*.32,.72,'wood:walnut',.045) for sx in(-1,1) for sy in(-1,1)]; EXT(rrect(1.6,.7,.03),.006,'cloth:green',.001).location.z=.77
    with at(-.45,.05,.79): 
        for s in(-1,1): TU([(s*.2,-.12,0),(s*.2,0,.28),(s*.2,.12,0)],.012,'brass')
        with at(0,0,.28,0,90,0): pass
        for k in range(14): a=k*tau/14; TU([(-.17,.03*cos(a),.28+.03*sin(a)),(-.09,.17*cos(a),.28+.17*sin(a)),(.09,.17*cos(a),.28+.17*sin(a)),(.17,.03*cos(a),.28+.03*sin(a))],.005,'brass',smooth=True)
        [T(x,0,.28,.165,.006,'brass','x') for x in(-.09,0,.09)]; R=random.Random(2); [S(R.uniform(-.1,.1),R.uniform(-.08,.08),.15+R.uniform(0,.09),.03,'plastic:'+R.choice(('red','yellow','white','blue'))) for _ in range(24)]; TU([(.2,0,.28),(.27,0,.28),(.27,0,.2),(.31,0,.2)],.01,'brass')
    R=random.Random(4)
    for x,y,r,c in((.1,-.17,4,'red'),(.52,-.16,-5,'blue'),(.2,.18,2,'green'),(.6,.16,-3,'orange')):
        with at(x,y,.777,r): B(0,0,0,.36,.2,.008,'plastic:cream',.002); [B(-.15+i*.0375,-.055+j*.055,.008,.033,.048,.002,'plastic:'+(c if R.random()<.45 else 'white'),0) for i in range(9) for j in range(3)]; [C(-.15+i*.075,-.055+(i%3)*.055,.01,.012,.008,'plastic:yellow') for i in range(4)]
    [S(-.13+k*.055,-.28,.797,.024,'plastic:'+('white','yellow','red')[k%3]) for k in range(4)]; chair(-.4,-.85,0); chair(.45,-.85,0); chair(.45,.9,180)
@item(2,pitch=30)
def g_sicbo():
    o=rrect(1.8,1.1,.16); body(o,.82,'felt_img:sicbo',1.62,.92,rail='leather:#1c1216',wood='gloss:black'); [ped(x,0,.68,'gloss:black',.18,'chrome') for x in(-.5,.5)]
    with at(.0,.40,.82): C(0,0,0,.17,.06,'gold'); C(0,0,.06,.15,.012,'cloth:red'); dice(-.05,-.03,.072,6,s=.055,rz=15); dice(.045,-.05,.072,4,s=.055,rz=50); dice(.02,.05,.072,2,s=.055,rz=80); LA(spl([(.145,.07),(.14,.18),(.09,.25),(.02,.27),(.001,.27)]),'glass'); S(0,0,.29,.025,'gold')
    [chips(x,y,.822,n,c,.026) for x,y,n,c in((-.6,-.1,6,'r'),(-.25,-.28,4,'b'),(.3,-.2,8,'g'),(.62,.02,5,'k'))]; tray(-.55,.38,.822,.46); [stool(x,-.98,'#4b2290',180,.6,metal='chrome') for x in(-.55,0,.55)]
@item(2,pitch=32)
def g_threecard():
    o=half(1.05,.36,44,1.12); body(o,.82,'felt_img:threecard',2.2,1.38,cy=-.3,rail='leather:#1c1216',wood='wood:ebony'); ped(0,-.25,.68,'wood:ebony',.24)
    if m1.TABLE: return  # oyunda yalnız masa gövdesi: kartlar, fişler ve sandalyeler C#'ta (#968)
    tray(0,.2,.822,.6); shoe(-.75,.15,.822,30)
    for k in range(3):
        an=rad(-90+(k-1)*42); x,y=.60*cos(an)*1.1,.60*sin(an)
        with at(x,y,.824,(k-1)*40): [card(-.075+j*.075,0,j*.002,('Q','K','A','9','9','4','7','J','2')[k*3+j],('red','black')[(k+j)%2],0,k==1,1.1) for j in range(3)]
        chips(.82*cos(an)*1.09,.82*sin(an),.822,(5,8,4)[k],'rgb'[k],.025); stool(1.48*cos(an)*1.08,1.42*sin(an),'#3a1f6a',math.degrees(an)-90,.6,metal='chrome')
@item(2,yaw=34)
def g_coinpusher():
    B(0,0,0,1.0,.85,.82,'gloss:#4b2290',.02); B(0,0,.82,1.04,.89,.05,'gold',.012); B(0,-.43,.12,.7,.02,.4,'plastic:char',.01); [C(-.2+k*.4,-.44,.62,.045,.03,'glow:'+('red','yellow')[k]+'@1.6','y') for k in(0,1)]; B(0,-.44,.55,.12,.03,.12,'chrome',.008)
    B(0,.0,.87,.94,.8,.03,'steel',.004); B(0,.2,.90,.94,.42,.09,'steel',.004); R=random.Random(1)
    for _ in range(150): x,y=R.uniform(-.42,.42),R.uniform(-.38,-.03); C(x,y,.902+R.random()*.012,.04,.01,'gold' if R.random()<.85 else 'chrome',seg=18,bev=0)
    for _ in range(70): C(R.uniform(-.42,.42),R.uniform(.0,.36),.992+R.random()*.012,.04,.01,'gold',seg=18,bev=0)
    for k in range(5): 
        with at(-.3+k*.15,-.415,.86,0,60+k*7): C(0,0,0,.04,.01,'gold',seg=18)
    B(0,.4,.87,1.0,.03,.85,'plastic:navy',.006); [EXT([((.09,.04)[j%2]*cos(j*pi/5+pi/2),(.09,.04)[j%2]*sin(j*pi/5+pi/2)) for j in range(10)],.012,'glow:yellow@1',0,'y').__setattr__('location',ST[-1]@Vector((x,.37,z))) for x,z in((-.3,1.4),(0,1.52),(.3,1.4))]
    [TU([(sx*.49,sy*.41,.87),(sx*.49,sy*.41,1.72)],.016,'gold') for sx in(-1,1) for sy in(-1,1)]; B(0,0,.88,.96,.8,.82,'glass',.002); B(0,0,1.72,1.06,.9,.34,'gloss:#de6f9f',.03); Q(0,-.455,1.89,.98,.28,'screen:g_coin@1.4'); bulbs([(-.48+k*.12,-.46,1.73) for k in range(9)],r=.016)
@item(2,yaw=30,pitch=28)
def g_derby():
    B(0,0,0,2.1,1.0,.72,'gloss:green',.02); B(0,0,.72,2.16,1.06,.05,'wood:walnut',.012); EXT(rrect(1.98,.9,.4),.012,'plastic:#4c9a52',0).location.z=.77; ring(rrect(1.86,.78,.36),.785,.006,'plastic:white')
    for k,c in enumerate(('red','yellow','cyan','orange','pink')):
        y=-.3+k*.15; B(0,y,.778,1.7,.012,.006,'plastic:char',0); x=(-.1,.42,.1,-.45,.25)[k]
        with at(x,y,.79,0,0,0): TU([(-.07,0,.07),(.07,0,.07)],.032,'plastic:#6b3a1c' if k%2 else 'plastic:cream'); TU([(.08,0,.08),(.13,0,.15),(.18,0,.14)],.02,'plastic:#6b3a1c' if k%2 else 'plastic:cream',smooth=True); [TU([(q,0,.06),(q+d,0,.0)],.009,'plastic:char') for q,d in((-.08,-.05),(-.06,.02),(.07,.05),(.05,-.02))]; TU([(-.0,0,.1),(.03,0,.17)],.026,'plastic:'+c); S(.045,0,.2,.024,'plastic:'+c); TU([(-.09,0,.08),(-.15,0,.05)],.011,'plastic:char')
    B(.75,0,.78,.02,.8,.006,'plastic:white',0); [B(.75,s*.42,.78,.03,.03,.45,'gold',.006) for s in(-1,1)]; B(.75,0,1.2,.05,.88,.12,'gloss:red',.01)
    B(0,.55,.77,2.1,.06,1.0,'plastic:navy',.02); Q(0,.515,1.42,2.0,.5,'screen:g_derby@1.4'); [ (Q(-.8+k*.4,.515,1.0,.34,.2,'glow:'+c+'@.8'),X(str(k+1),-.8+k*.4,.51,1.06,.13,'plastic:black','f','bahn',.001,0)) for k,c in enumerate(('red','yellow','cyan','orange','pink'))]; [stool(x,-.95,'red',180,.55,metal='chrome') for x in(-.75,-.25,.25,.75)]
@item(3,yaw=30,pitch=26)
def g_bingo():
    B(0,.75,0,2.6,1.0,.22,'wood:mahog',.02); TU([(-1.3,.25,.21),(1.3,.25,.21)],.014,'gold'); B(0,1.2,.22,2.5,.06,1.75,'velvet:#8c1420',.01); Q(-.38,1.16,1.3,1.5,.95,'screen:g_bingo@1.2'); TU([(-.38+a,1.16,1.3+b) for a,b in rrect(1.54,.99,.02)],.018,'gold',True)
    with at(.85,.72,.22): C(0,0,0,.22,.5,'gloss:red'); T(0,0,.5,.22,.02,'gold'); S(0,0,.80,.30,'glass'); T(0,0,.80,.302,.012,'gold','y'); R=random.Random(3); [S(p[0],p[1],.8+p[2],.045,'plastic:'+R.choice(('red','yellow','white','blue','green'))) for p in [(R.uniform(-.17,.17),R.uniform(-.17,.17),R.uniform(-.22,.02)) for _ in range(34)]]; TU([(0,0,1.1),(0,0,1.25),(-.2,-.1,1.3),(-.3,-.25,1.1)],.025,'gold',smooth=True)
    with at(-.95,.55,.22): B(0,0,0,.4,.32,.72,'wood:walnut',.015); B(0,-.165,.2,.3,.01,.35,'gold',.004); TU([(0,0,.72),(0,-.05,.92)],.008,'chrome'); S(0,-.06,.94,.03,'plastic:black')
    for x in(-.7,.7):
        with at(x,-.65): 
            C(0,0,.70,.48,.04,'wood:walnut'); ped(0,0,.7,'wood:walnut',.12); C(0,0,.74,.45,.004,'cloth:green'); [ (B(.24*cos(a),.24*sin(a),.745,.2,.24,.006,'plastic:white',.001,math.degrees(a)),[B(.24*cos(a)+q*.05,.24*sin(a)+w*.05,.752,.04,.04,.002,'plastic:'+('red' if (q*w+int(a*3))%3==0 else 'cream'),0) for q in(-1,0,1) for w in(-1,0,1)]) for a in(-1.57,0.6,2.6)]
            chair(0,-.78,0); chair(.72,.25,110); chair(-.72,.25,-110)
@item(3,pitch=34)
def g_baccarat():
    o=stad(2.8,1.42,.6); body(o,.8,'felt_img:baccarat',2.56,1.22,rail='leather:#3a1410',wood='wood:mahog'); [ped(x,0,.66,'wood:mahog',.2,seg=18 if m1.TABLE else 48) for x in(-.75,.75)]; tray(0,.40,.802,.7); shoe(-.6,.38,.802,20)
    if m1.TABLE:  # oyunda kartlar, fişler ve sandalyeler ayrı; çuhanın çizgileri ile yazıları burada geometri
        for d in(.28,.45): p=off(o,-d); TU([(a,b,.803) for a,b in p[9:]+p[:9] if b<.2],.004,'gold')
        X('BANKER',0,-.015,.802,.14,'gold','t','serif',.001); X('PLAYER',0,-.165,.802,.14,'plastic:cream','t','serif',.001)
        return
    [card(-.33+k*.13,.06,.803,t,c,0,s=1.4) for k,(t,c) in enumerate((('9','red'),('K','black')))]; [card(.17+k*.13,.06,.803,t,c,0,s=1.4) for k,(t,c) in enumerate((('4','black'),('3','red')))]; B(.3,.26,.803,.4,.05,.008,'wood:oak',.003,12); [chips(.95*cos(a)*1.05,.42*sin(a),.802,n,c,.026) for a,n,c in((-2.6,9,'k'),(-2,5,'r'),(-1.3,12,'y'),(-.6,7,'g'),(.1,6,'b'))]; [chair(x,-1.08,0,'#7d121d',arms=True) for x in(-.8,0,.8)]; tumbler(-1.1,-.2,.802,'orange')
@item(3)
def g_craps(): m1.craps()
@item(3,yaw=32,pitch=30)
def g_autoroulette():
    o=[(1.15*cos(k*tau/8+pi/8),1.15*sin(k*tau/8+pi/8)) for k in range(8)]; EXT([(a*.55,b*.55) for a,b in o],.78,'gloss:#7a1220',.02); 
    with at(0,0,.74): EXT(o,.08,'gloss:black',.02)
    ring(off(o,-.02),.82,.018,'gold')
    if not m1.TABLE: wheel(0,0,.86,1.25)
    LA(spl([(.56,.86),(.55,1.02),(.44,1.18),(.2,1.28),(.001,1.3)]),'glass'); T(0,0,.87,.56,.018,'gold')
    for k in range(8):
        a=k*tau/8
        with at(.86*cos(a),.86*sin(a),.83,math.degrees(a)+90,0,0):
            with at(0,.0,0,0,24): B(0,0,0,.46,.26,.03,'plastic:char',.01); 
            with at(0,.0,.035,0,24): EXT(rrect(.4,.2,.01),.004,'glow:#1d7a4a@.8',0); [B(-.16+(i%8)*.045,-.06+(i//8)*.05,.005,.036,.04,.002,'glow:'+('red' if (i+i//8)%2 else '#2a2833')+'@.9',0) for i in range(24)]
        if k in(4,5,6,7,0) and not m1.TABLE: stool(1.55*cos(a),1.55*sin(a),'#8c1420',math.degrees(a)-90,.5,metal='gold')
    if m1.TABLE: return  # tabeladaki sayı değişmez, oyunda sonucu top gösterir
    TU([(0,0,1.3),(0,0,1.5)],.02,'gold'); [B(.0,-.0,1.5,.55,.08,.3,'plastic:black',.015)]; X('17',0,-.045,1.75,.24,'glow:red@3','f','bahn',.002,0)
@item(3,yaw=30,pitch=20)
def g_racebook():
    B(0,.6,0,2.8,.14,2.3,'wood:mahog',.02); TU([(-1.4,.52,2.28),(1.4,.52,2.28)],.022,'gold')
    for i,n in enumerate(('s_race','s_ball','s_odds0')): B(-.9+i*.9,.52,1.35,.86,.06,.62,'plastic:black',.012); Q(-.9+i*.9,.485,1.66,.8,.56,f'screen:{n}@1.4')
    [ (B(-.9+i*.9,.52,.86,.86,.05,.42,'plastic:black',.012),Q(-.9+i*.9,.49,1.07,.8,.37,f'screen:s_odds{i%3}@1.3')) for i in range(3)]
    for i in range(3):
        with at(-.9+i*.9,-.45): B(0,0,0,.78,.45,.68,'wood:walnut',.015); B(0,-.02,.68,.84,.52,.04,'gloss:black',.01); B(.2,.1,.72,.24,.03,.2,'plastic:char',.01); Q(.2,.08,.82,.2,.16,'screen:s_keno@1.2'); LA([(.03,.0),(.02,.02),(.08,.2)],'glow:#ffd79a@2',-.26,.12,.80) ; C(-.26,.12,.72,.05,.09,'gold'); EXT([(-.08,-.06),(.08,-.06),(.08,.06),(-.08,.06)],.006,'plastic:white',0).location.z=.0; B(-.05,-.1,.722,.2,.14,.004,'plastic:white',0,8); chair(0,-.72,0,'#7d121d',arms=True)
if __name__=='__main__': main()
