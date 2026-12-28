"""Jeton itici (#969): kabin ve ileri geri giden raf. Düşen jetonlar ve tabure C#'ta. Ön yüz -y."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
IT.clear()
def coins(n,x,y,z,seed):
    R=random.Random(seed)
    for _ in range(n): C(R.uniform(-x,x),R.uniform(*y),z+R.random()*.014,.042,.011,'gold' if R.random()<.85 else 'chrome',seg=12,bev=0)
@item(2)
def coinpusher():
    B(0,0,0,1.0,.85,.82,'gloss:#4b2290',.02); B(0,0,.82,1.04,.89,.05,'gold',.012); B(0,-.43,.1,.7,.02,.36,'plastic:char',.01)
    [C(-.2+k*.4,-.44,.62,.045,.03,'glow:'+('red','yellow')[k],'y') for k in(0,1)]; B(0,-.44,.55,.12,.03,.12,'chrome',.008)
    # öndeki tepsi: kazanılan jetonlar buraya düşer, iki yanına oyuncunun fişi konur
    B(0,-.5,.78,1.0,.16,.03,'gold',.008); B(0,-.575,.81,1.0,.014,.035,'gold',.004); [B(s*.25,-.505,.81,.012,.13,.03,'gold',0) for s in(-1,1)]; B(0,-.505,.81,.48,.12,.004,'velvet:red',0)
    # yatak ve öndeki jetonlar
    B(0,0,.87,.94,.8,.03,'steel',.004); coins(85,.42,(-.37,-.15),.902,1)
    # arka duvar, yıldızlar, direkler, cam
    B(0,.4,.87,1.0,.03,.85,'plastic:navy',.006)
    for x,z in((-.3,1.4),(0,1.52),(.3,1.4)):
        EXT([((.09,.04)[j%2]*cos(j*pi/5+pi/2),(.09,.04)[j%2]*sin(j*pi/5+pi/2)) for j in range(10)],.012,'plastic:yellow',0,'y').location=(x,.37,z)
    [TU([(sx*.49,sy*.41,.87),(sx*.49,sy*.41,1.72)],.016,'gold') for sx in(-1,1) for sy in(-1,1)]
    [B(sx*.48,0,.9,.006,.78,.82,'glass',0) for sx in(-1,1)]; B(0,-.41,1.0,.94,.006,.72,'glass',0)
    # tabela
    B(0,0,1.72,1.06,.9,.34,'gloss:#de6f9f',.03); B(0,-.455,1.76,.98,.012,.26,'plastic:orange',.004)
    X('COIN PUSHER',0,-.464,1.89,.15,'plastic:#6a1420','f','cooper',ex=.004,bev=0); bulbs([(-.48+k*.12,-.46,1.73) for k in range(9)],r=.016)
@item(2)
def coinpushershelf():
    B(0,.2,.90,.93,.42,.09,'steel',.004); coins(55,.42,(.03,.36),.992,2)
