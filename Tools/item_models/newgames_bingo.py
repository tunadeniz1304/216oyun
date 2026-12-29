"""Bingo salonu (#984): sahne, pano, küre ve dört masa. Sandalye, fiş, çekilen top ve işaretler C#'ta. Ön yüz -y."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
IT.clear()
# BingoShapes.cs ile aynı: masaların ortası, oyuncuların açısı (önden, panoya sırtı dönük olan yok), kartın uzaklığı, küre
TABLES=((-.98,-1.3),(.98,-1.3),(-.98,.45),(.98,.45)); SEATS=(-150,-120,-90,-60,-30); CARD=.4; GLOBE=(1.42,1.95,1.02)
@item(2)
def bingo():
    # sahne ve pano
    B(0,1.95,0,3.7,.95,.22,'wood:mahog',.02); TU([(-1.85,1.475,.21),(1.85,1.475,.21)],.014,'gold')
    B(0,2.38,.22,3.6,.06,1.85,'velvet:#8c1420',.01); B(-.62,2.33,.85,2.2,.05,1.0,'plastic:#1d3f8c',.01); TU([(-.62+a,2.3,1.35+b) for a,b in rrect(2.24,1.04,.03)],.02,'gold',True)
    for k,c in enumerate('BINGO'): X(c,-1.42+k*.4,2.3,1.5,.46,'plastic:yellow','f','Bitter-Bold',ex=.008,bev=0)
    B(-.62,2.28,.98,2.0,.08,.03,'gold',.004)
    # kürenin ayağı ve çağırıcının kürsüsü
    x,y,z=GLOBE; C(x,y,.22,.22,.48,'gloss:red'); T(x,y,.71,.22,.02,'gold'); [TU([(x+s*.31,y,.72),(x+s*.31,y,z)],.014,'gold') for s in(-1,1)]
    B(.8,1.66,.22,.42,.3,.78,'wood:mahog',.015); B(.8,1.505,.42,.3,.01,.38,'gold',.004); TU([(.8,1.62,1.0),(.8,1.56,1.17)],.008,'chrome'); S(.8,1.55,1.18,.03,'plastic:black')
    # masalar: her oyuncunun kartı 3 x 3
    R=random.Random(7)
    for tx,ty in TABLES:
        C(tx,ty,.70,.5,.04,'wood:mahog'); ped(tx,ty,.7,'wood:mahog',.12,seg=20); C(tx,ty,.74,.47,.004,'cloth:green')
        for a in SEATS:
            with at(tx+CARD*cos(rad(a)),ty+CARD*sin(rad(a)),.744,a+90):
                B(0,0,0,.17,.17,.004,'plastic:white',0)
                full=set(R.sample(range(9),4))
                for i in range(9): B(-.05+i%3*.05,-.05+i//3*.05,.004,.043,.043,.0012,'plastic:'+('red' if i in full else 'cream'),0)
@item(2)
def bingoglobe():
    S(0,0,0,.28,'glass',seg=20); T(0,0,0,.282,.012,'gold','y'); T(0,0,0,.282,.012,'gold','z'); TU([(-.31,0,0),(.31,0,0)],.008,'gold')
    R=random.Random(3)
    for k in range(20): S(R.uniform(-.14,.14),R.uniform(-.14,.14),R.uniform(-.15,.13),.045,'plastic:'+('red','yellow','white','blue','green')[k%5])
