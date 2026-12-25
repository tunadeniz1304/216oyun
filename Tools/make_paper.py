# Defterin ve gazetenin kagit dokusu ile gazete fotografinin baski noktalarini uretir.  Calistirma: python Tools/make_paper.py
import os, random
from PIL import Image, ImageDraw, ImageFilter
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','Resources','UI','Tycoon')
dice=random.Random(1985)

# --- eski kagit: lekeler, lifler ve ince tanecik. Saydamdir, rengi alttaki zeminden gelir. Kenarlari birbirine uyar.
N=512
def wrap(draw):
    '''Her sekli dokuz kere cizer: kenardan tasan oteki kenardan girer.'''
    for x in (-N,0,N):
        for y in (-N,0,N): draw(x,y)
stain=Image.new('L',(N,N),0); d=ImageDraw.Draw(stain)
for _ in range(26):
    x,y,r=dice.randrange(N),dice.randrange(N),dice.randrange(30,90)
    wrap(lambda a,b: d.ellipse([x+a-r,y+b-r,x+a+r,y+b+r],fill=dice.choice((26,34))))
big=Image.new('L',(N*3,N*3)); [big.paste(stain,(i*N,j*N)) for i in range(3) for j in range(3)]
stain=big.filter(ImageFilter.GaussianBlur(26)).crop((N,N,2*N,2*N))
grain=Image.new('L',(N,N),0); d=ImageDraw.Draw(grain); px=grain.load()
for _ in range(15000): px[dice.randrange(N),dice.randrange(N)]=dice.randrange(10,42)
for _ in range(170):
    x,y,a,b=dice.randrange(N),dice.randrange(N),dice.randrange(-12,13),dice.randrange(-5,6)
    wrap(lambda i,j: d.line([x+i,y+j,x+i+a,y+j+b],fill=30))
alpha=Image.new('L',(N,N)); alpha.putdata([min(70,s+g) for s,g in zip(stain.getdata(),grain.getdata())])
im=Image.new('RGBA',(N,N),(122,84,36,0)); im.putalpha(alpha); im.save(os.path.join(OUT,'OldPaper.png'))

# --- baski noktalari: 45 derece, 80'lerin gazete fotografi
T,S=64,4; step=8
dots=Image.new('L',(T*S,T*S),0); d=ImageDraw.Draw(dots)
for i in range(-1,T//step+2):
    for j in range(-1,T//step+2):
        for o in (0,step/2):
            x,y,r=(i*step+o)*S,(j*step+o)*S,1.5*S
            d.ellipse([x-r,y-r,x+r,y+r],fill=90)
im=Image.new('RGBA',(T,T),(42,30,18,0)); im.putalpha(dots.resize((T,T),Image.LANCZOS)); im.save(os.path.join(OUT,'PrintDots.png'))
print('kagit ve baski noktalari hazir')
