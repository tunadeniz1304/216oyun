"""Yeni oyunların masaları: yalnız gövde ve üstündeki yazı. Sandalye, fiş ve kart C#'ta çizilir. Ön yüz -y."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
from m1 import body
IT.clear()
@item(1)
def highcard():
    # High card (#964): yuvarlak masa, ortada krupiyenin ve oyuncuların kart kutuları
    o=[(.62*cos(k*tau/48),.62*sin(k*tau/48)) for k in range(48)]; body(o,.78,'felt_img:highcard',1.06,1.06,rail='wood:walnut',wood='wood:walnut',rr=.04); ped(0,0,.64,'wood:walnut',.2,seg=24)
    def box(x,y,rz):
        with at(x,y,.782,rz):
            for s in(-1,1): B(s*.068,0,0,.005,.205,.0015,'plastic:cream',0); B(0,s*.1,0,.141,.005,.0015,'plastic:cream',0)
    box(0,.25,0)
    for a in(-62,0,62): box(.3*sin(math.radians(a)),-.3*cos(math.radians(a)),a)
    X('HIGH CARD',0,.075,.782,.088,'plastic:yellow','t','broad',ex=.0008,bev=0)
