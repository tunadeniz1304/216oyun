"""Tombala masası ve dönen kafesi (#966). Sandalye, fiş, çekilen top ve işaretler C#'ta. Ön yüz -y."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
IT.clear()
@item(1)
def tombala():
    B(0,0,.72,1.7,.8,.05,'wood:walnut',.012); [leg(sx*.75,sy*.32,.72,'wood:walnut',.045) for sx in(-1,1) for sy in(-1,1)]; EXT(rrect(1.6,.7,.03),.006,'felt:tombala',.001).location.z=.77
    # kafesin ayakları
    for s in(-1,1): TU([(-.55+s*.21,-.08,.777),(-.55+s*.21,0,1.07),(-.55+s*.21,.08,.777)],.012,'brass')
    # herkesin kartı: 9 x 3 kutu, her sütunda bir iki dolu göz
    R=random.Random(4)
    for x,y,r,c in((-.15,-.2,0,'red'),(.4,-.2,0,'blue'),(-.15,.2,180,'green'),(.71,0,90,'orange')):
        with at(x,y,.777,r):
            B(0,0,0,.32,.17,.006,'plastic:cream',0)
            for j in range(3):
                full=set(R.sample(range(9),5))
                for i in range(9): B(-.136+i*.034,-.05+j*.05,.006,.03,.044,.0015,'plastic:'+(c if i in full else 'white'),0)
    # çekilen topların oluğu
    B(-.02,.0,.777,.42,.05,.008,'wood:walnut',.003)
@item(1)
def tombalacage():
    TU([(-.215,0,0),(.215,0,0)],.007,'brass')
    for k in range(14): a=k*tau/14; TU([(-.17,.03*cos(a),.03*sin(a)),(-.09,.17*cos(a),.17*sin(a)),(.09,.17*cos(a),.17*sin(a)),(.17,.03*cos(a),.03*sin(a))],.005,'brass',smooth=True)
    [T(x,0,0,.165,.006,'brass','x') for x in(-.09,0,.09)]
    # tutamak: kafesin yanındaki iki oyuncu buradan çevirir (TombalaRound, #1172)
    TU([(.215,0,0),(.24,0,0),(.24,.05,0),(.255,.05,0)],.008,'brass'); C(.255,.05,0,.012,.045,'wood:walnut','x')
    R=random.Random(2)
    for k in range(14): S(R.uniform(-.09,.09),R.uniform(-.09,.09),R.uniform(-.09,.09),.03,'plastic:'+('red','yellow','white','blue')[k%4])
