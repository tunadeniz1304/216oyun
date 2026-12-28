# Oyundaki butun baski/ekran/zemin dokularini uretir.  Calistirma: python Tools/make_textures.py
# Yazili baskilarin iki dili var: Prints.png Turkce (eski modlar), PrintsEN.png Ingilizce (House Edge). Yerleri aynidir, Mats.cs dile gore secer.
# Yalniz Ingilizcesini yenilemek icin: python Tools/make_textures.py en
import math, random, os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')
OUT=os.path.join(ROOT,'Assets','Resources','Tex')
F=os.path.join(ROOT,'Assets','Resources','UI','Inter-SemiBold.ttf')
SERIF='C:/Windows/Fonts/georgiaz.ttf'
if not os.path.exists(SERIF): SERIF='/System/Library/Fonts/Supplemental/Georgia Bold Italic.ttf'
if not os.path.exists(SERIF): SERIF=F
S=2; N=2048
atlas=Image.new('RGBA',(N,N),(0,0,0,0))
regions={}; english={}
def font(sz,f=F): return ImageFont.truetype(f,int(sz*S))
def hexc(h,a=255): h=h.lstrip('#'); return tuple(int(h[i:i+2],16) for i in (0,2,4))+(a,)
def new(w,h,bg=(0,0,0,0)): 
    im=Image.new('RGBA',(w*S,h*S),bg); return im,ImageDraw.Draw(im)
def put(name,im,x,y):
    w,h=im.size[0]//S,im.size[1]//S
    atlas.paste(im.resize((w,h),Image.LANCZOS),(x,y)); regions[name]=(x,y,w,h)
def both(name,draw,tr,en,x,y):
    '''Yazili baski: Turkcesi atlasa, Ingilizcesi ayni yere PrintsEN.png icine.'''
    put(name,draw(*tr),x,y); english[name]=draw(*en)
def ctext(d,x,y,t,f,c,**k): d.text((x*S,y*S),t,font=f,fill=c,anchor='mm',**k)
W=hexc('#F4EBD8'); GOLD=hexc('#F0C35A'); RED=hexc('#C22F3B'); BLK=hexc('#1E1B22')
REDS={1,3,5,7,9,12,14,16,18,19,21,23,25,27,30,32,34,36}

# --- rulet ortusu
im,d=new(1024,512); cw=68; ch=100; x0=88; y0=20; L=5
def rect(x,y,w,h,fill=None): d.rectangle([x*S,y*S,(x+w)*S,(y+h)*S],fill=fill,outline=W,width=L*S)
rect(20,y0,68,ch*3,hexc('#23875A')); ctext(d,54,y0+ch*1.5,'0',font(54),W)
for c in range(12):
    for r in range(3):
        n=c*3+(3-r); x=x0+c*cw; y=y0+r*ch
        rect(x,y,cw,ch,RED if n in REDS else BLK); ctext(d,x+cw/2,y+ch/2,str(n),font(36),W)
for r in range(3): rect(x0+12*cw,y0+r*ch,80,ch); ctext(d,x0+12*cw+40,y0+r*ch+ch/2,'2:1',font(26),W)
for i,t in enumerate(['1st 12','2nd 12','3rd 12']): rect(x0+i*4*cw,y0+300,4*cw,84); ctext(d,x0+(i*4+2)*cw,y0+342,t,font(36),W)
for i,t in enumerate(['1-18','EVEN','','','ODD','19-36']):
    rect(x0+i*2*cw,y0+384,2*cw,84); cx=x0+(i*2+1)*cw; cy=y0+426
    if t: ctext(d,cx,cy,t,font(32),W)
    else: d.polygon([((cx-50)*S,cy*S),(cx*S,(cy-30)*S),((cx+50)*S,cy*S),(cx*S,(cy+30)*S)],fill=RED if i==2 else BLK,outline=W,width=4*S)
put('roulette',im,0,0)

# --- blackjack yazisi (yay)
def blackjack_felt(payout):
    im,d=new(1024,512)
    def arc_text(t,cx,cy,r,a0,a1,sz,col):
        f=font(sz); tot=sum(f.getlength(c) for c in t); a=a0
        for c in t:
            w=f.getlength(c)/tot*(a1-a0); m=math.radians(a+w/2)
            g=Image.new('RGBA',(int(sz*S*2),)*2,(0,0,0,0)); ImageDraw.Draw(g).text((sz*S,sz*S),c,font=f,fill=col,anchor='mm')
            g=g.rotate(math.degrees(m)-90 if False else -(math.degrees(m)-90),resample=Image.BICUBIC)
            px=cx*S+math.cos(m)*r*S; py=cy*S+math.sin(m)*r*S
            im.alpha_composite(g,(int(px-g.size[0]/2),int(py-g.size[1]/2))); a+=w
    def arc(cx,cy,r,a0,a1,w,col): d.arc([(cx-r)*S,(cy-r)*S,(cx+r)*S,(cy+r)*S],a0,a1,fill=col,width=w*S)
    arc_text(f'BLACKJACK PAYS {payout}'[::-1],512,-330,560,56,124,52,GOLD)
    arc(512,-330,620,55,125,5,W); arc(512,-330,690,55,125,5,W)
    arc_text('INSURANCE PAYS 2 TO 1'[::-1],512,-330,655,66,114,38,W)
    return im
put('blackjack',blackjack_felt('3 TO 2'),1024,0)
put('blackjack65',blackjack_felt('6 TO 5').resize((416*S,208*S),Image.LANCZOS),600,1796)

# --- semboller
def sym(d,k,cx,cy,r):
    def P(pts,c,o=None): d.polygon([((cx+x*r)*S,(cy+y*r)*S) for x,y in pts],fill=hexc(c),outline=o)
    def E(x,y,a,b,c): d.ellipse([(cx+(x-a)*r)*S,(cy+(y-b)*r)*S,(cx+(x+a)*r)*S,(cy+(y+b)*r)*S],fill=hexc(c))
    if k==0: # kiraz
        d.line([(cx*S,(cy-.8*r)*S),((cx-.42*r)*S,(cy+.3*r)*S)],fill=hexc('#3F8F4F'),width=int(.12*r*S)); d.line([(cx*S,(cy-.8*r)*S),((cx+.45*r)*S,(cy+.2*r)*S)],fill=hexc('#3F8F4F'),width=int(.12*r*S))
        E(-.42,.42,.4,.4,'#D0303C'); E(.46,.36,.4,.4,'#D0303C'); E(-.55,.28,.1,.1,'#FFFFFF'); E(.33,.22,.1,.1,'#FFFFFF')
    if k==1: ctext(d,cx,cy,'7',font(r*2.1),hexc('#D0303C'),stroke_width=int(r*.1*S),stroke_fill=hexc('#F0C35A'))
    if k==2: # bar
        P([(-1,-.42),(1,-.42),(1,.42),(-1,.42)],'#22262F'); ctext(d,cx,cy,'BAR',font(r*.72),GOLD)
    if k==3: P([(0,-.9),(.8,-.1),(0,.95),(-.8,-.1)],'#3FA7D6'); P([(0,-.9),(.3,-.1),(0,.95),(-.3,-.1)],'#8FD5F2')
    if k==4: E(0,.0,.62,.7,'#F0B73A'); P([(-.85,.65),(.85,.65),(.6,.2),(-.6,.2)],'#F0B73A'); E(0,.72,.17,.17,'#B97A1E')
    if k==5: P([(math.sin(i*math.pi/5)*(1 if i%2==0 else .45),-math.cos(i*math.pi/5)*(1 if i%2==0 else .45)) for i in range(10)],'#F2C230')
    if k==6: E(0,0,.85,.6,'#F4D94A'); E(-.3,-.15,.2,.1,'#FFF3A8')
random.seed(7)
bgs=['#24578F','#6A3F97','#C8791F','#A92833']
for v in range(4):
    im,d=new(256,256,hexc(bgs[v])); d.rounded_rectangle([14*S,20*S,242*S,236*S],14*S,fill=hexc('#E9B94C')); d.rounded_rectangle([22*S,28*S,234*S,228*S],10*S,fill=hexc('#FFFDF5'))
    for c in range(3):
        x=22+c*70.6; d.rectangle([x*S,28*S,(x+68)*S,228*S],fill=hexc('#FFFDF5' if c%2==0 else '#F6F0DF'))
        if c: d.line([x*S,28*S,x*S,228*S],fill=hexc('#C9A04E'),width=4*S)
        for r in range(3): sym(d,1 if (r==1 and v%2==0) else random.randrange(7),x+35,62+r*66,25)
    d.line([18*S,128*S,238*S,128*S],fill=hexc('#E0303C',150),width=4*S); put(f'reel{v}',im,v*256,512)
names=['LUCKY 7','JOKER','GOLD RUSH','DIAMOND']
for v in range(4):
    im,d=new(256,128,hexc(bgs[v])); d.rounded_rectangle([8*S,8*S,248*S,120*S],16*S,outline=hexc('#FFE08A'),width=6*S)
    ctext(d,128,64,names[v],font(38 if v!=2 else 36),hexc('#FFF1B8'),stroke_width=3*S,stroke_fill=hexc('#5A1720'))
    for i in range(9): d.ellipse([(22+i*26.5-4)*S,12*S,(22+i*26.5+4)*S,20*S],fill=hexc('#FFF6CF')); d.ellipse([(22+i*26.5-4)*S,108*S,(22+i*26.5+4)*S,116*S],fill=hexc('#FFF6CF'))
    put(f'marquee{v}',im,1024+v*256,512)
    im,d=new(256,128,hexc(bgs[v])); 
    for i in range(18):
        a=i*math.pi/9; d.polygon([(128*S,64*S),((128+260*math.cos(a))*S,(64+260*math.sin(a))*S),((128+260*math.cos(a+math.pi/18))*S,(64+260*math.sin(a+math.pi/18))*S)],fill=hexc('#FFFFFF',38))
    base=Image.new('RGBA',im.size,hexc(bgs[v])); base.alpha_composite(im); im=base; d=ImageDraw.Draw(im)
    sym(d,[1,5,4,3][v],128,64,46); sym(d,0,48,70,24); sym(d,6,208,70,24); put(f'belly{v}',im,1024+v*256,640)

# --- tablolar (tamami ozgun, basit sekiller)
def grad(w,h,a,b):
    im=Image.new('RGBA',(w*S,h*S)); d=ImageDraw.Draw(im); a=hexc(a); b=hexc(b)
    for y in range(h*S): t=y/(h*S); d.line([0,y,w*S,y],fill=tuple(int(a[i]+(b[i]-a[i])*t) for i in range(4)))
    return im,d
def El(d,x,y,a,b,c): d.ellipse([(x-a)*S,(y-b)*S,(x+a)*S,(y+b)*S],fill=hexc(c))
def Po(d,p,c): d.polygon([(x*S,y*S) for x,y in p],fill=hexc(c))
def pa(i):
    if i==0: # gun batimi
        im,d=grad(256,256,'#F2A65A','#D9546B'); El(d,128,140,46,46,'#FFE3A0'); Po(d,[(0,170),(70,110),(140,170),(200,120),(256,165),(256,256),(0,256)],'#5B3A6B'); Po(d,[(0,205),(90,165),(180,210),(256,180),(256,256),(0,256)],'#3A2750')
    elif i==1: # soyut
        im,d=grad(256,256,'#F3E7D0','#EADBBE'); El(d,90,100,62,62,'#C8434F'); Po(d,[(130,50),(226,90),(190,200),(110,170)],'#2F5D86'); El(d,170,170,40,40,'#E5B044'); d.line([30*S,220*S,226*S,40*S],fill=hexc('#23222B'),width=6*S)
    elif i==2: # gece sehri
        im,d=grad(256,256,'#1C2B4A','#3B4F80'); El(d,196,54,24,24,'#FFF3C4'); random.seed(3)
        for x in range(0,256,32):
            h=random.randint(70,170); Po(d,[(x,256),(x,256-h),(x+29,256-h),(x+29,256)],'#131B30')
            for yy in range(256-h+10,246,18):
                for xx in (x+6,x+17):
                    if random.random()>.35: d.rectangle([xx*S,yy*S,(xx+6)*S,(yy+8)*S],fill=hexc('#FFD97A'))
    elif i==3: # kupa as
        im,d=grad(256,256,'#FBF6EA','#F0E6D0'); El(d,96,108,40,40,'#C22F3B'); El(d,160,108,40,40,'#C22F3B'); Po(d,[(60,126),(196,126),(128,212)],'#C22F3B'); ctext(d,34,36,'A',font(40),RED); ctext(d,222,220,'A',font(40),RED)
    elif i==4: # deniz
        im,d=grad(256,256,'#BFE3EA','#F6EBD0'); d.rectangle([0,140*S,256*S,256*S],fill=hexc('#2E7F9E')); d.rectangle([0,190*S,256*S,256*S],fill=hexc('#23657F')); Po(d,[(120,60),(120,150),(190,150)],'#FFFFFF'); Po(d,[(112,80),(112,150),(70,150)],'#F0D9B0'); Po(d,[(64,158),(200,158),(176,186),(88,186)],'#A33A3A')
    elif i==5: # vazo
        im,d=grad(256,256,'#355E57','#274842'); d.rectangle([0,196*S,256*S,256*S],fill=hexc('#8A5A3C')); Po(d,[(98,150),(158,150),(172,206),(84,206)],'#E8D9BE')
        for x,y,c in [(100,96,'#E0565F'),(146,80,'#F2B94B'),(172,118,'#E0565F'),(82,128,'#F2B94B'),(126,122,'#F5E9D8')]: d.line([128*S,152*S,x*S,y*S],fill=hexc('#6FA36A'),width=5*S); El(d,x,y,20,20,c); El(d,x,y,7,7,'#6B2F2A')
    elif i==6: # kedi portresi
        im,d=grad(256,256,'#7A2E3B','#54202B'); Po(d,[(70,256),(84,176),(172,176),(186,256)],'#23222B'); Po(d,[(78,90),(84,40),(116,72)],'#E39A4F'); Po(d,[(178,90),(172,40),(140,72)],'#E39A4F'); El(d,128,112,58,52,'#E39A4F'); El(d,106,106,9,11,'#23222B'); El(d,150,106,9,11,'#23222B'); El(d,128,134,20,14,'#FBE8CF'); Po(d,[(120,126),(136,126),(128,136)],'#B4505A'); Po(d,[(128,184),(98,170),(98,200)],'#D9A94A'); Po(d,[(128,184),(158,170),(158,200)],'#D9A94A')
    else: # art deco
        im,d=grad(256,256,'#17303A','#17303A')
        for k in range(6):
            r=150-k*24; d.pieslice([(128-r)*S,(200-r)*S,(128+r)*S,(200+r)*S],180,360,fill=hexc('#D9A94A' if k%2==0 else '#17303A'))
        d.rectangle([20*S,200*S,236*S,210*S],fill=hexc('#D9A94A')); d.rectangle([40*S,218*S,216*S,224*S],fill=hexc('#D9A94A'))
    return im
for i in range(8): put(f'art{i}',pa(i),i*256,768)

# --- neon tabelalar
signs=[('Casino','#FF4D6D','#FFD36B'),('Jackpot','#FFC23D','#FF5A5A'),('VIP','#C77DFF','#FFD36B'),('Bar','#38D6FF','#FF5AA8'),('Poker','#53E08A','#FFD36B'),('Hoş geldin','#FF8A3D','#38D6FF')]
def neon(t,c,c2,sz):
    im,d=new(512,256,hexc('#1A1622')); lay=Image.new('RGBA',im.size,(0,0,0,0)); g=ImageDraw.Draw(lay)
    g.rounded_rectangle([20*S,20*S,492*S,236*S],50*S,outline=hexc(c2),width=8*S)
    g.text((256*S,122*S),t,font=font(sz,SERIF),fill=(255,255,255,255),anchor='mm',stroke_width=5*S,stroke_fill=hexc(c))
    glow=lay.filter(ImageFilter.GaussianBlur(14*S)); im.alpha_composite(glow); im.alpha_composite(glow); im.alpha_composite(lay)
    return im
for i,(t,c,c2) in enumerate(signs):
    sz=[118,92,118,118,112,70][i]; at=((i%4)*512,1024+(i//4)*256)
    if i==5: both('neon5',neon,(t,c,c2,sz),('Welcome',c,c2,92),*at)
    else: put(f'neon{i}',neon(t,c,c2,sz),*at)
# saat
im,d=new(256,256,hexc('#F6F1E4')); 
for i in range(12):
    a=i*math.pi/6; r0=96 if i%3 else 84; d.line([(128+r0*math.sin(a))*S,(128-r0*math.cos(a))*S,(128+110*math.sin(a))*S,(128-110*math.cos(a))*S],fill=hexc('#2A2730'),width=(7 if i%3 else 12)*S)
put('clock',im,1024,1280)
# tv
im,d=new(512,256,hexc('#1C7A48'))
for i in range(8): d.rectangle([i*64*S,0,(i*64+32)*S,256*S],fill=hexc('#238A53'))
d.line([256*S,0,256*S,256*S],fill=W,width=5*S); d.ellipse([200*S,72*S,312*S,184*S],outline=W,width=5*S); d.rectangle([-5*S,60*S,80*S,196*S],outline=W,width=5*S); d.rectangle([432*S,60*S,520*S,196*S],outline=W,width=5*S)
random.seed(5)
for k in range(12): x=random.randint(40,470); y=random.randint(40,226); El(d,x,y,8,8,'#E23B46' if k%2 else '#F5F5F5')
d.rounded_rectangle([14*S,12*S,150*S,46*S],8*S,fill=hexc('#14161F')); ctext(d,82,29,'2 - 1   67\'',font(20),W); put('tv',im,1280,1280)
# kart yuzleri
for i,(t,c) in enumerate([('A',BLK),('K',RED),('7',RED),('10',BLK)]):
    im,d=new(64,96,hexc('#FFFDF7')); ctext(d,32,40,t,font(38),c); r=11
    if c==RED: d.polygon([(32*S,(74-r)*S),((32+r)*S,74*S),(32*S,(74+r)*S),((32-r)*S,74*S)],fill=c)
    else: d.ellipse([(32-r)*S,(74-r)*S,(32+r)*S,(74+r)*S],fill=c)
    put(f'card{i}',im,1792+i*64,1280)
im,d=new(64,96,hexc('#FFFDF7')); d.rounded_rectangle([6*S,6*S,58*S,90*S],5*S,fill=RED); d.rounded_rectangle([14*S,14*S,50*S,82*S],4*S,outline=GOLD,width=3*S); put('cardback',im,1792,1376)
# bahis yeri
im,d=new(128,128); d.ellipse([10*S,10*S,118*S,118*S],outline=W,width=8*S); put('spot',im,1856,1376)
# piyano tuslari
im,d=new(512,64,hexc('#FBF8EF'))
for i in range(28):
    d.line([i*18.3*S,0,i*18.3*S,64*S],fill=hexc('#9A948A'),width=2*S)
    if i%7 not in (0,3): d.rectangle([(i*18.3-5)*S,0,(i*18.3+5)*S,38*S],fill=hexc('#1B1A20'))
put('keys',im,0,1536)
# kasa yazisi
def cashier(t):
    im,d=new(512,128,hexc('#4A2A22')); d.rounded_rectangle([8*S,8*S,504*S,120*S],20*S,outline=GOLD,width=6*S); ctext(d,256,64,t,font(74),GOLD); return im
both('cashier',cashier,('KASA',),('CASHIER',),512,1536)

# --- arka oda: carkifelek yuzu, Hi-Lo ve barbut ortuleri, tabelalar, afisler
im,d=new(512,512); WH=[1,2,1,5,1,2,1,10,1,2,1,5,1,2,1,20]; WC={1:'#EFE3CB',2:'#2F6FA8',5:'#2B7E56',10:'#C22F3B',20:'#E0AE4E'}
for i,v in enumerate(WH):
    a=i*22.5-90-11.25; d.pieslice([6*S,6*S,506*S,506*S],a,a+22.5,fill=hexc(WC[v]),outline=hexc('#54302A'),width=3*S)
for i,v in enumerate(WH):
    g=Image.new('RGBA',(120*S,120*S),(0,0,0,0)); ImageDraw.Draw(g).text((60*S,60*S),str(v),font=font(46 if v<10 else 38),fill=hexc('#54302A') if v in (1,20) else W,anchor='mm'); g=g.rotate(-i*22.5,resample=Image.BICUBIC); a=math.radians(i*22.5); im.alpha_composite(g,(int((256+204*math.sin(a)-60)*S),int((256-204*math.cos(a)-60)*S)))
d.ellipse([140*S,140*S,372*S,372*S],fill=hexc('#A32D3B'),outline=hexc('#E0AE4E'),width=8*S); r=70; d.polygon([((256+r*(1 if i%2==0 else .42)*math.sin(i*math.pi/5))*S,(256-r*(1 if i%2==0 else .42)*math.cos(i*math.pi/5))*S) for i in range(10)],fill=hexc('#F0C35A')); put('fortune',im,1024,1536)
def hilo(low,high):
    im,d=new(512,256)
    for x0,x1,t,up,c in ((14,186,low,False,'#2F6FA8'),(326,498,high,True,'#C22F3B')):
        d.rounded_rectangle([x0*S,14*S,x1*S,242*S],20*S,outline=W,width=5*S); cx=(x0+x1)/2; y=96
        tri=[(cx-46,y+34),(cx+46,y+34),(cx,y-42)] if up else [(cx-46,y-34),(cx+46,y-34),(cx,y+42)]; d.polygon([(a*S,b*S) for a,b in tri],fill=hexc(c),outline=W,width=4*S); ctext(d,cx,194,t,font(34),W)
    d.rounded_rectangle([204*S,66*S,308*S,216*S],10*S,outline=hexc('#F0C35A'),width=5*S); ctext(d,256,40,'7',font(44),hexc('#F0C35A')); return im
both('hilo',hilo,('ALÇAK','YÜKSEK'),('LOW','HIGH'),1536,1536)
def poker_felt(title,sub):
    im,d=new(512,250)
    d.rounded_rectangle([10*S,10*S,502*S,240*S],58*S,outline=GOLD,width=4*S)
    d.rounded_rectangle([22*S,22*S,490*S,228*S],48*S,outline=W,width=2*S)
    ctext(d,256,54,title,font(40,SERIF),GOLD)
    ctext(d,256,88,sub,font(18),W)
    for i in range(5):
        x=213+i*18; d.rounded_rectangle([x*S,112*S,(x+14)*S,148*S],3*S,outline=GOLD,width=2*S)
    for cx,cy,r in ((76,125,15),(132,78,10),(132,172,10),(380,78,10),(380,172,10),(436,125,15),(256,188,10)):
        d.ellipse([(cx-r)*S,(cy-r)*S,(cx+r)*S,(cy+r)*S],outline=W,width=2*S)
        d.ellipse([(cx-4)*S,(cy-4)*S,(cx+4)*S,(cy+4)*S],fill=GOLD)
    return im
both('poker',poker_felt,('HOUSE EDGE','NO LIMIT'),('HOUSE EDGE','NO LIMIT'),1020,1796)
def barbut(name):
    im,d=new(512,256); d.rectangle([8*S,8*S,504*S,248*S],outline=W,width=5*S)
    for i,t in enumerate(['2','3','4','5','6']): x=8+i*70; d.rectangle([x*S,8*S,(x+70)*S,96*S],outline=W,width=4*S); ctext(d,x+35,52,t,font(40),W)
    for i,t in enumerate(['8','9','10','11','12']): x=8+i*70; d.rectangle([x*S,160*S,(x+70)*S,248*S],outline=W,width=4*S); ctext(d,x+35,204,t,font(40),W)
    ctext(d,183,128,name,font(44),hexc('#F0C35A')); d.rectangle([358*S,8*S,504*S,248*S],fill=hexc('#A32D3B'),outline=W,width=5*S); ctext(d,431,128,'7',font(150),hexc('#FFE9B8')); return im
both('barbut',barbut,('BARBUT',),('CRAPS',),1536,1792)
im,d=new(512,128)
for i,v in enumerate([1,2,5,10,20]): x=8+i*99.5; d.rounded_rectangle([x*S,10*S,(x+92)*S,118*S],12*S,fill=hexc(WC[v]),outline=W,width=4*S); ctext(d,x+46,64,str(v),font(54),hexc('#54302A') if v in (1,20) else W)
put('bets',im,0,1664)
def tea(t):
    im,d=new(512,128,hexc('#2B6150')); d.rounded_rectangle([8*S,8*S,504*S,120*S],10*S,outline=hexc('#EFE3CB'),width=5*S); d.text((256*S,62*S),t,font=font(66,SERIF),fill=hexc('#F6EBD0'),anchor='mm'); return im
both('cay',tea,('Çay Ocağı',),('Tea House',),512,1664)
def poster(k,t1,t2):
    if k==0:
        im,d=grad(192,256,'#E9D9B0','#DDC38C'); d.rectangle([0,168*S,192*S,256*S],fill=hexc('#2B7E56')); El(d,96,112,58,58,'#FFFDF5'); Po(d,[(96+22*math.sin(i*2*math.pi/5),112-22*math.cos(i*2*math.pi/5)) for i in range(5)],'#23222B')
        for i in range(5): a=i*2*math.pi/5; d.line([(96+22*math.sin(a))*S,(112-22*math.cos(a))*S,(96+56*math.sin(a))*S,(112-56*math.cos(a))*S],fill=hexc('#23222B'),width=5*S)
        ctext(d,96,30,t1,font(38),hexc('#A32D3B')); ctext(d,96,206,t2,font(34),W); ctext(d,96,236,'21.00',font(22),W)
    elif k==1:
        im,d=grad(192,256,'#F2C98A','#E98F6B'); El(d,140,74,26,26,'#FFF0C4'); d.rectangle([0,150*S,192*S,256*S],fill=hexc('#24577A')); Po(d,[(18,126),(174,126),(150,164),(40,164)],'#23222B'); d.rectangle([54*S,100*S,140*S,126*S],fill=hexc('#F6F3EC')); d.rectangle([84*S,66*S,106*S,100*S],fill=hexc('#BF3340'))
        for i in range(4): El(d,66+i*20,113,5,5,'#24577A')
        ctext(d,96,204,t1,font(40),W); ctext(d,96,238,t2,font(24),W)
    else:
        im,d=grad(192,256,'#BFE0D6','#8FC6BC'); Po(d,[(76,92),(116,92),(126,132),(126,212),(66,212),(66,132)],'#D9542F'); d.rectangle([84*S,50*S,108*S,94*S],fill=hexc('#D9542F')); d.rectangle([80*S,42*S,112*S,54*S],fill=hexc('#E0AE4E')); d.rectangle([66*S,140*S,126*S,186*S],fill=hexc('#FFFDF5')); ctext(d,96,163,'OH!',font(26),hexc('#A32D3B')); ctext(d,96,22,t1,font(36),hexc('#23454F')); ctext(d,96,234,t2,font(22),hexc('#23454F'))
    return im
POSTERS=[(('DERBİ','PAZAR'),('DERBY','SUNDAY')),(('LİMAN','HATLARI'),('HARBOR','FERRIES')),(('GAZOZ','buz gibi'),('SODA','ice cold'))]
for k,(tr,en) in enumerate(POSTERS): both(f'poster{k}',poster,(k,*tr),(k,*en),k*200,1792)
ONLY_EN='en' in sys.argv[1:]
if not ONLY_EN: atlas.save(os.path.join(OUT,'Prints.png'))
atlas_en=Image.open(os.path.join(OUT,'Prints.png')).convert('RGBA')
for name,im in english.items(): x,y,w,h=regions[name]; atlas_en.paste(im.resize((w,h),Image.LANCZOS),(x,y))
atlas_en.save(os.path.join(OUT,'PrintsEN.png')); print(len(english),'Ingilizce baski')
if ONLY_EN: sys.exit()

# --- dosenebilir zeminler
def tile(name,fn,sz=512): im=Image.new('RGB',(sz*S,sz*S)); fn(im,ImageDraw.Draw(im),sz*S); im.resize((sz,sz),Image.LANCZOS).save(os.path.join(OUT,name+'.png'))
def carpet(bg,l1,l2):
    def f(im,d,s):
        im.paste(hexc(bg)[:3],[0,0,s,s]); h=s//2
        for ox in (0,h):
            for oy in (0,h):
                cx,cy=ox+h//2,oy+h//2
                for r,c,w in ((h*.5,l1,5),(h*.36,l2,4)): d.polygon([(cx,cy-r),(cx+r,cy),(cx,cy+r),(cx-r,cy)],outline=hexc(c)[:3],width=w*S)
                d.ellipse([cx-h*.07,cy-h*.07,cx+h*.07,cy+h*.07],fill=hexc(l1)[:3])
    return f
tile('FloorPlum',carpet('#3B2D3A','#463645','#423341')); tile('FloorRed',carpet('#8E2433','#A03344','#992C3C')); tile('FloorNavy',carpet('#26375A','#31456D','#2C3F65')); tile('FloorGreen',carpet('#23493F','#2E5A4E','#295247'))
def parquet(im,d,s):
    random.seed(2); cols=['#9B6A43','#A37149','#93633E','#AA784F']; rows=8; h=s/rows
    for r in range(rows):
        off=(r%2)*s/4
        for c in range(-1,3): x=c*s/2+off; d.rectangle([x,r*h,x+s/2,(r+1)*h],fill=hexc(cols[(r*3+c%2*2+r//3)%4])[:3],outline=hexc('#7E5434')[:3],width=2*S)
tile('FloorWood',parquet)
def marble(im,d,s):
    h=s//2
    for a in range(2):
        for b in range(2): d.rectangle([a*h,b*h,(a+1)*h,(b+1)*h],fill=hexc('#E9E2D6' if (a+b)%2 else '#4A4650')[:3],outline=hexc('#B8AFA0')[:3],width=S)
tile('FloorMarble',marble)

def karo(im,d,s):
    h=s//4; A,B,C,D=[hexc(c)[:3] for c in ('#D8C9A8','#4F7F7C','#B5654A','#3A3E48')]
    for i in range(4):
        for j in range(4):
            x,y=i*h,j*h; d.rectangle([x,y,x+h,y+h],fill=A); r=h*.5
            for cx,cy in ((x,y),(x+h,y),(x,y+h),(x+h,y+h)): d.pieslice([cx-r,cy-r,cx+r,cy+r],(0 if cx==x else 90) if cy==y else (270 if cx==x else 180),(90 if cx==x else 180) if cy==y else (360 if cx==x else 270),fill=B); d.pieslice([cx-r*.62,cy-r*.62,cx+r*.62,cy+r*.62],(0 if cx==x else 90) if cy==y else (270 if cx==x else 180),(90 if cx==x else 180) if cy==y else (360 if cx==x else 270),fill=A)
            q=h*.2; d.polygon([(x+h/2,y+h/2-q),(x+h/2+q,y+h/2),(x+h/2,y+h/2+q),(x+h/2-q,y+h/2)],fill=C); d.rectangle([x,y,x+h-1,y+h-1],outline=hexc('#B3A384')[:3],width=S)
tile('FloorKaro',karo)
def plank(im,d,s):
    random.seed(9); cols=['#7C5C43','#86654B','#73543D','#7F6048','#6D503B']; h=s/6
    for r in range(6):
        off=random.random()*s
        for c in range(-2,2):
            x=off+c*s; col=hexc(random.choice(cols))[:3]; d.rectangle([x,r*h,x+s,(r+1)*h],fill=col,outline=hexc('#4A3528')[:3],width=3*S)
        for k in range(26): x=random.random()*s; y=r*h+random.uniform(.12,.88)*h; w=random.uniform(.05,.2)*s; d.line([x,y,x+w,y],fill=hexc('#6A4D39' if k%2 else '#8B6B52')[:3],width=S)
        for x in (off%s+14*S,(off-14*S)%s): 
            for y in (r*h+h*.25,r*h+h*.75): d.ellipse([x-3*S,y-3*S,x+3*S,y+3*S],fill=hexc('#3A2A20')[:3])
tile('FloorPlank',plank)
# gece kulubunun zeminleri (2. mekan)
def dance(im,d,s):
    h=s//4; cols=['#221E30','#2E2645','#1D1A29','#3B2D60']
    for i in range(4):
        for j in range(4):
            x,y=i*h,j*h; d.rectangle([x,y,x+h,y+h],fill=hexc('#6D4CA8')[:3]); g=h*.022; c=cols[0 if (i+j)%2 else (1 if (i*3+j)%4 else 3)]
            d.rectangle([x+g,y+g,x+h-g,y+h-g],fill=hexc('#120F1E')[:3]); d.rectangle([x+h*.05,y+h*.05,x+h*.95,y+h*.95],fill=hexc(c)[:3])
tile('FloorDance',dance)
def blackmarble(im,d,s):
    random.seed(21); h=s//2
    for a in range(2):
        for b in range(2):
            t=Image.new('RGB',(h,h),hexc('#2C2A36' if (a+b)%2 else '#262430')[:3]); g=ImageDraw.Draw(t)
            for k in range(5):
                x,y=random.random()*h,random.random()*h; dx,dy=random.uniform(-1,1),random.uniform(-1,1); pts=[(x,y)]
                for q in range(9): x+=dx*h*.09+random.uniform(-.05,.05)*h; y+=dy*h*.09+random.uniform(-.05,.05)*h; pts.append((x,y))
                g.line(pts,fill=hexc('#4C4860' if k%2 else '#3D394E')[:3],width=(2 if k%2 else 3)*S,joint='curve')
            im.paste(t,(a*h,b*h)); d.rectangle([a*h,b*h,(a+1)*h,(b+1)*h],outline=hexc('#5B5670')[:3],width=S)
tile('FloorBlack',blackmarble)
def darkparquet(im,d,s):
    random.seed(6); cols=['#43312F','#4B3734','#3A2A2A','#523D38']; rows=8; h=s/rows
    for r in range(rows):
        off=(r%2)*s/4
        for c in range(-1,3): x=c*s/2+off; d.rectangle([x,r*h,x+s/2,(r+1)*h],fill=hexc(cols[(r*3+c%2*2+r//3)%4])[:3],outline=hexc('#271C1D')[:3],width=2*S)
tile('FloorDark',darkparquet)
# kumarhanenin halisi (3. mekan): kirmizi zeminde ince altin kafes, sakin
def casino(im,d,s):
    im.paste(hexc('#6E1A28')[:3],[0,0,s,s]); h=s/2
    gold=hexc('#9C6F36')[:3]; deep=hexc('#5C1220')[:3]
    for i in range(-2,3):
        for j in range(-2,3):
            cx,cy=(i+.5)*h,(j+.5)*h
            d.polygon([(cx,cy-h*.36),(cx+h*.36,cy),(cx,cy+h*.36),(cx-h*.36,cy)],fill=deep)
            d.ellipse([cx-h*.07,cy-h*.07,cx+h*.07,cy+h*.07],outline=gold,width=3*S)
    for k in range(-4,5):
        d.line([(k*h,0),(k*h+s,s)],fill=gold,width=3*S); d.line([(k*h,s),(k*h+s,0)],fill=gold,width=3*S)
    for i in range(5):
        for j in range(5):
            for x,y in ((i*h,j*h),((i+.5)*h,(j+.5)*h-h*.5)): d.polygon([(x,y-h*.05),(x+h*.05,y),(x,y+h*.05),(x-h*.05,y)],fill=hexc('#C79A4C')[:3])
tile('FloorCasino',casino)
with open(os.path.join(ROOT,'Assets','Scripts','PrintAtlas.cs'),'w',encoding='utf-8') as f:
    f.write('// Tools/make_textures.py tarafindan uretildi; elle degistirme.\nusing System.Collections.Generic;\nusing UnityEngine;\nnamespace Casino\n{\n    public static class PrintAtlas\n    {\n        static readonly Dictionary<string, Rect> R = new Dictionary<string, Rect>\n        {\n')
    for k,(x,y,w,h) in regions.items(): f.write(f'            {{ "{k}", new Rect({(x+1)/N:.6f}f, {1-(y+h-1)/N:.6f}f, {(w-2)/N:.6f}f, {(h-2)/N:.6f}f) }},\n')
    f.write('        };\n        public static Rect Get(string key) => R[key];\n    }\n}\n')
print(len(regions),'bolge')

# --- hikaye: baslik ve gazete mansetleri (Resources/Paper)
PAP=os.path.join(ROOT,'Assets','Resources','Paper'); os.makedirs(PAP,exist_ok=True)
SB='C:/Windows/Fonts/georgiab.ttf'
if not os.path.exists(SB): SB=F
INK=hexc('#2A2622')
def paper(name,t,w,h,sz):
    im,d=new(w,h); f=font(sz,SB); lines=[]; cur=''
    for word in t.split():
        c=(cur+' '+word).strip()
        if f.getlength(c)>w*S*.97 and cur: lines.append(cur); cur=word
        else: cur=c
    lines.append(cur); lh=sz*1.14; y=h/2-lh*(len(lines)-1)/2
    for l in lines: ctext(d,w/2,y,l,f,INK); y+=lh
    im.resize((w,h),Image.LANCZOS).save(os.path.join(PAP,name+'.png'))
paper('masthead','Gece Postası',760,96,74)
HEAD={'ilk':'Batık casino kapıyı yeniden açtı','iyi':'Batan gemi yüzmeyi öğrendi','kotu':'Müşteri güldü, kasa ağladı','normal':'Şehrin ışığı sönmeyen köşesi','miknatis':'Top hep aynı yere düşüyor, fizikçiler şaşkın','kart':'As yine kasaya çıktı','slot':'Makine “az kaldı” dedi, sabah oldu','yakalandi':'Mıknatıs deftere geçti','temiz':'Müfettiş aradı, bulamadı','sayan':'Matematikçi kapı dışarı','sayankacti':'Bir kişi kazandı, o da kart sayıyordu','ode':'Emekli öğretmen ikramiyeyi cebine koydu','bozuk':'Makine tam o anda bozuldu','kavga':'Yumruk havada, fişler yerde','ayirdi':'Kavga başlamadan bitti','saat':'Saat kaç diye sordular, duvar sustu','zengin':'Beyaz takım elbise, kabarık hesap'}
for k,t in HEAD.items(): paper('h_'+k,t,760,120,46)
def neon_title(name,t,w,h,sz,c,c2):
    im=Image.new('RGBA',(w*S,h*S),(0,0,0,0)); lay=Image.new('RGBA',im.size,(0,0,0,0)); g=ImageDraw.Draw(lay)
    g.text((w*S/2,h*S/2),t,font=font(sz,SERIF),fill=(255,250,240,255),anchor='mm',stroke_width=7*S,stroke_fill=hexc(c)); gl=lay.filter(ImageFilter.GaussianBlur(18*S)); im.alpha_composite(gl); im.alpha_composite(lay); im.resize((w,h),Image.LANCZOS).save(os.path.join(PAP,name+'.png'))
neon_title('title','7 Gece',900,300,190,'#D8344F','#FFD36B')
print(len(HEAD),'manset')

# --- Arka Odadan Saraya: baslik, defter kagidi, Necmi'nin notlari
im=Image.new('RGBA',(1100*S,380*S),(0,0,0,0)); lay=Image.new('RGBA',im.size,(0,0,0,0)); g=ImageDraw.Draw(lay)
g.text((550*S,92*S),'Arka Odadan',font=font(108,SERIF),fill=(255,250,240,255),anchor='mm',stroke_width=5*S,stroke_fill=hexc('#2B8F6A')); g.text((550*S,246*S),'Saraya',font=font(198,SERIF),fill=(255,250,240,255),anchor='mm',stroke_width=7*S,stroke_fill=hexc('#D8344F'))
im.alpha_composite(lay.filter(ImageFilter.GaussianBlur(18*S))); im.alpha_composite(lay); im.resize((1100,380),Image.LANCZOS).save(os.path.join(PAP,'baslik.png'))
im,d=new(900,620,hexc('#F3EDDC'))
for i in range(15): y=74+i*36; d.line([0,y*S,900*S,y*S],fill=hexc('#E2E1D3'),width=int(1.5*S))
d.line([70*S,0,70*S,620*S],fill=hexc('#D98B8B'),width=2*S)
for i in range(11): y=38+i*54; d.ellipse([22*S,(y-9)*S,40*S,(y+9)*S],fill=hexc('#59616C')); d.arc([-14*S,(y-9)*S,32*S,(y+8)*S],180,360,fill=hexc('#C6C9D0'),width=4*S)
im.resize((900,620),Image.LANCZOS).save(os.path.join(PAP,'defter.png'))
HW='C:/Windows/Fonts/segoeprb.ttf'
if not os.path.exists(HW): HW=SB
NOTE={'ilk':'İlk gece. Kimse kavga etmedi, kimse ağlamadı.','baskin':'Haydar kapıdan girdi. Eli boş çıkmadı.','isik':'Devriye ışığı gördü. Elin düğmede olsun.','karanlik':'Işık söndü, kimse nefes almadı. Aferin.','hasanoynadi':'Hasan Amca maaşını bıraktı. Deftere yazdım. İçime sinmedi.','hasandondu':'Hasan Amca’yı eve yolladın. Kasaya yazmaz, ben yazdım.','hasanis':'Hasan Amca çayı iyi demliyor.','yuzuk':'Kasada bir alyans var. Bakamıyorum.','zarf':'Haydar’ın çayı pahalıya geldi.','zarfyok':'Haydar çayını içti, gülmeden gitti.','kavga':'İki sandalye, üç bardak. Kavganın hesabı bu.','sarhos':'Sarhoşu yolcu ettik. Şapkası bizde kaldı.','mac':'Maç berabere bitti. Biz kazandık.','macyok':'Bütün mahalle maçtaydı. Biz duvara baktık.','harac':'Bir kere veren, hep verir.','direndi':'Kapıdaki adam parasını hak etti.','zarar':'Eksi yazmayı hiç sevmem.','iyi':'Bu gece kalem zor yetişti.','normal':'Sakin gece. Sakin gece iyidir.'}
INK2=INK; 
def note(name,t,w,h,sz):
    im,d=new(w,h); f=font(sz,HW); lines=[]; cur=''
    for word in t.split():
        c=(cur+' '+word).strip()
        if f.getlength(c)>w*S*.98 and cur: lines.append(cur); cur=word
        else: cur=c
    lines.append(cur); lh=sz*1.36; y=h/2-lh*(len(lines)-1)/2
    for l in lines: d.text((4*S,y*S),l,font=f,fill=hexc('#23407A'),anchor='lm'); y+=lh
    im.resize((w,h),Image.LANCZOS).save(os.path.join(PAP,name+'.png'))
for k,t in NOTE.items(): note('n_'+k,t,470,120,27)
print(len(NOTE),'not')
