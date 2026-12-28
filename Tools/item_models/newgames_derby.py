"""Mekanik at yarışı (#932): art deco gövde, oval pist ve tek oyuncak at. Atları, ampulleri, tabureleri C# koyar. Ön yüz -y."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
IT.clear()
A_=.42 # düz yolun yarısı; Derby.cs ile aynı
def oval(r,k=12): return [(A_+r*cos(-pi/2+pi*i/k),r*sin(-pi/2+pi*i/k)) for i in range(k+1)]+[(-A_+r*cos(pi/2+pi*i/k),r*sin(pi/2+pi*i/k)) for i in range(k+1)]
@item(2)
def derby():
    # gövde: koyu cila, pirinç kuşaklar, önde ve arkada deco çıtalar
    EXT(oval(.6),.07,'plastic:char',0)
    with at(0,0,.07): EXT(oval(.66),.63,'gloss:#6a1420',.01)
    ring(oval(.665),.12,.012,'gold'); ring(oval(.665),.64,.012,'gold')
    for s in(-1,1):
        for x,h in((-.36,.3),(-.3,.38),(-.24,.46),(.24,.46),(.3,.38),(.36,.3)): B(x,s*.665,.14,.022,.02,h,'gold',0)
    X('DERBY',0,-.668,.39,.13,'gold','f','broad',ex=.006,bev=0)
    # kenar: oyuncuların önü
    with at(0,0,.70): EXT(oval(.75),.09,'wood:walnut',.012)
    ring(oval(.75),.745,.014,'gold')
    # pist: yeşil çuha, beş yarık, ortada deco ada
    with at(0,0,.79): EXT(oval(.605),.012,'felt:#1d7a4a',0)
    ring(oval(.605),.81,.012,'gold')
    for i in range(5): TU([(a,b,.803) for a,b in oval(.2+i*.085,8)],.0035,'steel',True,res=0)
    B(.15,-.37,.802,.02,.44,.003,'plastic:white',0)
    with at(0,0,.80): EXT(oval(.13),.04,'gloss:#6a1420',.006); EXT(oval(.09),.07,'gold',.006)
    # arkadaki tabela: basamaklı, üstünde güneş
    B(0,.71,.79,1.1,.07,.2,'gloss:#6a1420',.008); B(0,.71,.99,.84,.06,.09,'gloss:#6a1420',.008); B(0,.71,1.08,.56,.05,.05,'gold',.006)
    B(0,.672,.80,1.1,.01,.02,'gold',0); B(0,.672,.975,1.1,.01,.015,'gold',0)
    X('DERBY',0,.676,1.035,.085,'gold','f','broad',ex=.004,bev=0)
    for j in range(7):
        a=pi*(j+.5)/7; TU([(cos(a)*.06,.71,1.13+sin(a)*.05),(cos(a)*.2,.71,1.13+sin(a)*.16)],.009,'gold')
    # beş oyuncunun düğmeleri: on ikili için iki sıra beşer düğme
    for x,y,rz in((-.52,-.67,0),(0,-.67,0),(.52,-.67,0),(1.1,0,90),(-1.1,0,-90)):
        with at(x,y,.79,rz):
            B(0,0,0,.2,.09,.012,'chrome',.003)
            for k in range(10): B(-.072+k%5*.036,-.02+k//5*.04,.012,.024,.024,.008,'plastic:cream' if k%2 else 'plastic:orange',0)
@item(2)
def derbyhorse():
    # çubuğun üstünde koşan teneke at ve jokeyi; +x'e koşar, ayağı pistte
    C(0,0,0,.005,.05,'chrome',seg=8,bev=0); h='gloss:#663311'; d='plastic:black'
    S(0,0,.088,.03,h,(1.75,.72,.85),14); S(.04,0,.095,.024,h,(1,.8,1),12); S(-.042,0,.093,.026,h,(1,.8,1),12)
    TU([(.045,0,.1),(.072,0,.128),(.088,0,.148)],.0145,h,res=2); S(.103,0,.147,.013,h,(1.75,.75,.85),10)
    [B(.09,s*.007,.157,.006,.005,.014,h,0) for s in(-1,1)]
    TU([(.04,0,.118),(.062,0,.142),(.08,0,.163)],.006,d,res=1); TU([(-.066,0,.1),(-.092,0,.102),(-.112,0,.085)],.0065,d,res=1)
    for s in(-1,1):
        TU([(.042,s*.013,.08),(.078,s*.013,.066),(.1,s*.013,.046)],.0062,h,res=1); TU([(-.045,s*.013,.08),(-.072,s*.013,.058),(-.1,s*.013,.04)],.0062,h,res=1)
    silk='gloss:#aa0000'
    B(-.004,0,.111,.034,.05,.006,silk,.002); S(.0,0,.136,.018,silk,(1.05,.85,1.25),10); S(.016,0,.166,.0125,'plastic:#e0a878',(1,1,1),10)
    S(.016,0,.171,.0135,silk,(1.1,1,.75),10); [TU([(.006,s*.014,.145),(.036,s*.01,.13)],.0052,silk,res=1) for s in(-1,1)]; [TU([(-.002,s*.017,.12),(.012,s*.024,.098)],.006,'plastic:white',res=1) for s in(-1,1)]
