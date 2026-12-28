"""Kumarhanenin heykelleri, çiçeği ve saati (#983). Ölçüler oyundaki gibi (1 = 1 birim), ön yüz -y.
Yuvarlak gövdeler metaball'dan: parçalar birbirine kaynar, bilye dizisi gibi durmaz."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
import kit
import bmesh
from mathutils import Euler
IT.clear()
GL='gold'; GD='gold:#a87a32'; MB='marble:cream'; count=[0]
def META(parts,m,res=.035):
    """parts: (x,y,z,(sx,sy,sz)[,(rx,ry,rz)]) yarı eksenler. Kaynaşan yerler biraz şişer."""
    count[0]+=1; mb=bpy.data.metaballs.new('mb%dx'%count[0]); mb.resolution=res; o=bpy.data.objects.new('mb%dx'%count[0],mb); bpy.context.collection.objects.link(o)
    for p in parts:
        e=mb.elements.new(type='ELLIPSOID'); e.co=p[:3]; e.radius=1.74; e.size_x,e.size_y,e.size_z=p[3]
        if len(p)>4: e.rotation=Euler([rad(a) for a in p[4]]).to_quaternion()
    bpy.context.view_layer.update(); d=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(d)); me.materials.clear()
    bpy.data.objects.remove(o); return kit.put(me,m,0,1,75)
def both(*parts): return [q for p in parts for q in (p,(-p[0],p[1],p[2],p[3])+(((p[4][0],-p[4][1],-p[4][2]),) if len(p)>4 else ()))]
def plinth(w,d,h):
    B(0,0,0,w,d,.07,MB,.012); B(0,0,.07,w*.9,d*.9,h-.13,MB,.01); B(0,0,h-.065,w*.98,d*.98,.065,MB,.014)
    for z in(.075,h-.07): TU([(a,b,z) for a,b in rrect(w*.915,d*.915,.01,2)],.010,GL,True)
@item(3)
def goldenlion():
    plinth(.66,.98,.34)
    with at(0,.06,.34):
        META([(0,.20,.25,(.22,.25,.25)),(0,.02,.44,(.18,.19,.28),(18,0,0)),(0,-.12,.56,(.17,.15,.22))]+both((.17,.15,.19,(.11,.20,.17)),(.22,-.03,.045,(.065,.14,.05)),(.115,-.20,.30,(.062,.066,.27)),(.115,-.27,.045,(.078,.115,.052)),(.13,-.12,.5,(.09,.1,.13))),GL,.034)
        # yele: başın arkasından göğse inen iri tutamlar
        lock=[]
        for k in range(13):
            a=rad(-128+k*256/12); R=.215; lock.append((R*sin(a),-.115+.02*cos(3*a),.90+R*cos(a),(.062,.075,.115),(0,math.degrees(a),0)))
        for k in range(7):
            a=rad(118+k*124/6); lock.append((.19*sin(a),-.215,.80+.27*cos(a),(.055,.055,.12),(0,math.degrees(a)-180,0)))
        META([(0,-.07,.88,(.20,.15,.22)),(0,-.02,.72,(.19,.15,.2))]+lock,GD,.032)
        inner=[]
        for k in range(12):
            a=rad(k*360/12+15); inner.append((.135*sin(a),-.185,.895+.15*cos(a),(.05,.075,.085),(0,math.degrees(a),0)))
        META(inner,GD,.03)
        META([(0,-.25,.905,(.125,.12,.135)),(0,-.365,.865,(.062,.075,.05)),(0,-.345,.805,(.045,.05,.034)),(0,-.33,.935,(.03,.075,.04))]+both((.055,-.325,.955,(.045,.035,.022)),(.035,-.385,.848,(.038,.04,.032)),(.115,-.262,1.045,(.044,.028,.050))),GL,.024)
        S(0,-.437,.893,.022,'plastic:#4a2c10',(1.3,.7,.8),10)
        for s in(-1,1): S(s*.052,-.356,.925,.0145,'plastic:black',seg=8)
        TU([(-.032,-.418,.838),(0,-.43,.852),(.032,-.418,.838)],.005,'plastic:#4a2c10')
        TU([(.05,.42,.06),(.22,.45,.05),(.33,.28,.045),(.32,.08,.05)],.028,GL,smooth=True); META([(.315,.0,.055,(.05,.10,.045))],GD,.03)
        for s in(-1,1):
            for k in(-1,0,1): TU([(s*.115+k*.028,-.375,.05),(s*.115+k*.028,-.355,.085)],.0055,GD)
def tower(dry):
    LA(spl([(.001,0),(.25,0),(.25,.04),(.16,.07),(.075,.13),(.07,.20),(.13,.27),(.235,.42),(.265,.56),(.25,.60),(.27,.62)])+[(.27,.645),(.23,.645),(.001,.60)],MB,seg=32)
    T(0,0,.045,.245,.011,GL,seg=36); T(0,0,.16,.076,.013,GL,seg=24); T(0,0,.63,.272,.013,GL,seg=36)
    for s in(-1,1): TU([(s*.24,0,.42),(s*.35,0,.46),(s*.36,0,.57),(s*.27,0,.60)],.014,GL,smooth=True)
    prof=lambda t:.30*(1-t)**.62+.045
    LA([(prof(i/8)-.05,.62+i/8*1.02) for i in range(8)]+[(.001,1.66)],'plastic:#6b6238' if dry else 'plastic:#2c6e3e',seg=16)
    n=78; cs=('plastic:pink','plastic:white','plastic:pink','plastic:red','plastic:white','plastic:#f4c85a')
    if dry: cs=('plastic:#a5806a','plastic:#b7a27e','plastic:#8c6a55')*2; n=52
    for i in range(n):
        t=((i+.5)/n)**1.22; a=i*2.39996; r=prof(t)-.012; z=.66+t*.98; size=.078-.022*t
        with at(r*cos(a),r*sin(a),z,math.degrees(a),0,118-40*t if dry else 62-46*t):
            LA([(size*.45,-size*.35),(size*.95,size*.02),(size*.98,size*.22),(size*.55,size*.30),(size*.60,size*.52),(.001,size*.46)],cs[int(t*5.99) if i%5 else 1],seg=14,ang=20)
            if i%3==0 and not dry: S(0,0,size*.5,size*.2,'plastic:yellow',seg=8)
    with at(0,0,1.665): LA([(.03,-.03),(.072,.0),(.07,.03),(.035,.035),(.04,.06),(.001,.055)],cs[1],seg=14)
    for k in range(9):
        a=tau*k/9+.2; c,s=cos(a),sin(a); w=.05
        kit.put(mesh([(.24*c-w*s,.24*s+w*c,.63),(.24*c+w*s,.24*s-w*c,.63),(.36*c+w*s,.36*s-w*c,.60),(.44*c,.44*s,.48),(.36*c-w*s,.36*s+w*c,.60)],[(0,1,2,4),(2,3,4),(4,2,1,0),(4,3,2)]),'plastic:#85753f' if dry else 'plastic:#4a9a50')
@item(3)
def flowertower(): tower(False)
@item(3)
def flowertowerdry(): tower(True) # yedi gece sonra
@item(3)
def marblebust():
    B(0,0,0,.52,.46,.08,MB,.012); B(0,0,.08,.44,.38,.84,MB,.01); B(0,0,.92,.50,.44,.06,MB,.014)
    for z in(.085,.915): TU([(a,b,z) for a,b in rrect(.45,.39,.01,2)],.011,GL,True)
    B(0,-.196,.50,.25,.014,.13,GL,.004)
    LA([(.13,0),(.13,.025),(.075,.05),(.065,.10),(.10,.14)],MB,0,0,.98,24)
    w='plastic:white'
    with at(0,0,1.10):
        META([(0,.01,.10,(.17,.10,.13)),(0,-.02,.15,(.13,.10,.12)),(0,.0,.28,(.062,.066,.11))]+both((.16,.015,.13,(.095,.085,.085)),(.08,-.035,.10,(.08,.075,.1))),w,.03)
        with at(0,0,-.035):
            # yüz: düz alın, burun ve kaş tek çizgi; ince ayrıntı izometrik uzaklıkta yumru gibi durur
            META([(0,.0,.50,(.100,.118,.125)),(0,-.045,.415,(.066,.068,.058)),(0,-.095,.385,(.034,.028,.026))]+both((.102,.015,.475,(.014,.026,.036))),w,.02)
            with at(0,-.112,.475): EXT([(-.004,.055),(-.046,-.022),(-.030,-.036),(.03,-.036),(.03,.055)],.030,w,.008,'x')
            # taranmış saç, bıyık
            META([(0,.05,.545,(.108,.10,.095)),(-.02,-.045,.605,(.085,.065,.036),(0,-10,0)),(.045,-.055,.612,(.055,.05,.032),(0,24,0)),(0,.085,.46,(.09,.055,.09))]+both((.092,.01,.545,(.024,.055,.05))),'plastic:#d8d4c8',.026)
            META(both((.026,-.124,.428,(.034,.016,.013),(0,14,0)),(.060,-.106,.420,(.022,.014,.010),(0,-14,0))),'plastic:#cfc9ba',.012)
            for s in(-1,1):
                S(s*.042,-.112,.488,.013,'plastic:#cfc9ba',(1.2,.6,.8),8)
                with at(s*.043,-.112,.517,0,0,s*8): B(0,0,0,.048,.02,.012,'plastic:#cfc9ba',.004)
        # yaka ve papyon
        for s in(-1,1): 
            with at(0,-.012,0): EXT([(s*.02,.235),(s*.115,.21),(s*.10,.15),(s*.035,.09)][::s],.215,'plastic:#e8e4d8',.004,'y')
            with at(s*.040,-.128,.225): EXT([(-.032*s,-.012),(.030*s,-.034),(.030*s,.034),(-.032*s,.012)][::s],.024,GL,.004,'y')
        S(0,-.135,.225,.016,GL,seg=10)
@item(3)
def grandclock():
    m='wood:mahog'; k_='wood:walnut'
    B(0,0,0,.60,.40,.10,m,.014); B(0,0,.10,.54,.35,.34,m,.01); B(0,-.178,.15,.40,.014,.24,k_,.006); B(0,0,.44,.58,.38,.045,m,.014)
    for s in(-1,1): B(s*.185,.02,.485,.055,.27,.86,m,.006); C(s*.20,-.115,.485,.018,.86,GL,seg=12)
    B(0,.135,.485,.40,.03,.86,k_,.004); B(0,-.05,.485,.32,.17,.03,m,.004); B(0,.02,1.315,.42,.27,.03,m,.004)
    TU([(a,-.112,.915+b) for a,b in rrect(.31,.80,.02,3)],.012,GL,True)
    TU([(0,.02,1.31),(.045,.02,.80)],.007,GL); C(.05,.015,.75,.062,.016,GL,'y',seg=24); C(.05,.004,.75,.045,.012,'gold:#a87a32','y',seg=20)
    for s,z in((-.085,.98),(.095,1.06)): TU([(s,.05,1.31),(s,.05,z+.17)],.004,GL); C(s,.05,z,.024,.17,GL,seg=12)
    B(0,0,1.345,.60,.39,.05,m,.014); B(0,.01,1.395,.52,.33,.50,m,.01); [C(s*.265,-.15,1.395,.020,.50,GL,seg=12) for s in(-1,1)]; B(0,0,1.895,.62,.40,.045,m,.014)
    # tacı: iki kıvrım ve üç topuz
    for s in(-1,1):
        TU([(s*.29,-.15,1.95),(s*.23,-.15,2.0),(s*.14,-.15,2.02),(s*.075,-.15,2.09)],.026,m,smooth=True); C(s*.07,-.155,2.09,.034,.03,GL,'y',seg=16); C(s*.27,-.05,1.94,.02,.05,m,seg=12); S(s*.27,-.05,2.02,.034,GL,seg=14)
    EXT([(-.27,1.94),(.27,1.94),(.24,1.985),(.10,2.01),(0,2.03),(-.10,2.01),(-.24,1.985)][::-1],.26,m,.004,'y'); C(0,-.05,2.02,.026,.05,m,seg=12); LA(spl([(.001,0),(.03,.0),(.045,.04),(.02,.085),(.012,.11),(.001,.15)]),GL,0,-.05,2.07,16)
    # kadran: akrep ve yelkovanı oyun çizer (Shapes.GrandClock)
    C(0,-.165,1.645,.205,.03,GL,'y',seg=40); C(0,-.194,1.645,.182,.006,'plastic:cream','y',seg=40)
    for k in range(12):
        with at(.15*sin(tau*k/12),-.202,1.645+.15*cos(tau*k/12),0,0,360*k/12): B(0,0,-.019 if k%3==0 else -.012,.016 if k%3==0 else .009,.004,.038 if k%3==0 else .024,'plastic:black',0)
    for sx in(-1,1):
        for z in(1.44,1.85): S(sx*.20,-.158,z,.016,GL,seg=8)
if __name__=='__main__': main()
