"""Kulüp ve kumarhanenin on halısı (#954). Çalıştırmak için: python Tools/make_carpets.py
Çıktı: Assets/Resources/Tex/Floor*.png. Sonra Unity'de Casino > Kurulumu Yenile.
Desen dikişsizdir ve tek karede (Decor.Tile) biter. calm() parlaklığı ve kontrastı kısar: masalar ve insanlar halıdan önce görünsün."""
import math,random,os
from PIL import Image,ImageDraw,ImageFont,ImageStat
H=os.path.dirname(os.path.abspath(__file__)); O=H+'/../Assets/Resources/Tex/'; N=2048
FN=lambda n,s:ImageFont.truetype('C:/Windows/Fonts/'+n+'.'+('TTF' if n.isupper() else 'ttf'),int(s))
NAMES=dict(swirl='FloorSwirl',stargold='FloorStarGold',starblue='FloorStarBlue',medal='FloorMedal',icons='FloorCards',octo='FloorOcto',rings='FloorRings',waves='FloorWaves',deco='FloorFans',retro='FloorRetro')
MEAN,SPREAD,COLOUR=60,13,.68 # ortalama parlaklık, parlaklığın dağılımı, renk canlılığı (eski kumarhane halısı: 53 ve 16)
def calm(im):
    im=im.resize((512,512),Image.LANCZOS); g=im.convert('L'); st=ImageStat.Stat(g); m,k=st.mean[0],min(1,SPREAD/st.stddev[0]); px=[]
    for (r,gr,b),l in zip(im.get_flattened_data(),g.get_flattened_data()):
        t=min(MEAN,m)+(l-m)*k; q=(t/max(l,1)+k)/2 if l>t else 1 # parlak yer kısılır, rengi de onunla solar
        px.append(tuple(max(0,min(255,int(t+(v-l)*COLOUR*min(1,q+.25)))) for v in(r,gr,b)))
    o=Image.new('RGB',im.size); o.putdata(px); return o
class W:
    "dikişsiz tuval: her şekil dokuz kopya çizilir"
    def __init__(s,c): s.i=Image.new('RGB',(N,N),c); s.d=ImageDraw.Draw(s.i)
    def each(s,p):
        xs=[a for a,_ in p]; ys=[b for _,b in p]
        for dx in(-N,0,N):
            for dy in(-N,0,N):
                if max(xs)+dx>-60 and min(xs)+dx<N+60 and max(ys)+dy>-60 and min(ys)+dy<N+60: yield [(a+dx,b+dy) for a,b in p]
    def poly(s,p,c,o=None,w=0):
        for q in s.each(p):
            s.d.polygon(q,fill=c)
            if o: s.d.line(q+[q[0],q[1]],fill=o,width=w,joint='curve')
    def line(s,p,c,w):
        for q in s.each(p): s.d.line(q,fill=c,width=int(w),joint='curve'); [s.d.ellipse((x-w/2,y-w/2,x+w/2,y+w/2),fill=c) for x,y in(q[0],q[-1])]
    def circ(s,x,y,r,c,o=None,w=0): s.poly([(x+r*math.cos(a*math.pi/40),y+r*math.sin(a*math.pi/40)) for a in range(80)],c,o,w)
    def text(s,t,x,y,f,z,c,rot=0):
        m=Image.new('L',(int(z*2.4),)*2,0); ImageDraw.Draw(m).text((z*1.2,z*1.2),t,font=FN(f,z),fill=255,anchor='mm'); m=m.rotate(rot,resample=3)
        for dx in(-N,0,N):
            for dy in(-N,0,N): s.i.paste(Image.new('RGB',m.size,c),(int(x+dx-z*1.2),int(y+dy-z*1.2)),m)
    def save(s,n): calm(s.i).save(O+NAMES[n]+'.png')
def suit(k,x,y,s,rot=0):
    if k=='D': p=[(0,-1.15),(.8,0),(0,1.15),(-.8,0)]
    elif k in 'HS':
        p=[((16*math.sin(t)**3)/17,-(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))/16) for t in [i*math.tau/48 for i in range(48)]]
        if k=='S': p=[(a,-b*.92-.15) for a,b in p]
    ps=[p] if k!='C' else [[(cx+.46*math.cos(a*math.pi/16),cy+.46*math.sin(a*math.pi/16)) for a in range(32)] for cx,cy in((0,-.5),(-.5,.18),(.5,.18))]+[[(-.25,-.3),(.25,-.3),(.25,.3),(-.25,.3)]]
    if k in 'SC': ps.append([(-.09,.1),(.09,.1),(.14,.75),(.36,1.02),(-.36,1.02),(-.14,.75)])
    r=math.radians(rot); return [[(x+s*(a*math.cos(r)-b*math.sin(r)),y+s*(a*math.sin(r)+b*math.cos(r))) for a,b in q] for q in ps]
def put(w,k,x,y,s,c,rot=0,o=None,ow=0):
    if o: [w.poly(q,o,o,ow) for q in suit(k,x,y,s,rot)]
    [w.poly(q,c) for q in suit(k,x,y,s,rot)]
def spiral(x,y,r0,r1,a0,turn,n=60): return [(x+(r0+(r1-r0)*i/n)*math.cos(a0+turn*i/n),y+(r0+(r1-r0)*i/n)*math.sin(a0+turn*i/n)) for i in range(n+1)]
def ribbon(p,wf):
    L=[];R=[]; n=len(p)
    for i,(x,y) in enumerate(p):
        a=p[max(0,i-1)];b=p[min(n-1,i+1)]; dx,dy=b[0]-a[0],b[1]-a[1]; l=math.hypot(dx,dy) or 1; w=wf(i/(n-1))/2; L.append((x-dy/l*w,y+dx/l*w)); R.append((x+dy/l*w,y-dx/l*w))
    return L+R[::-1]
tap=lambda m:lambda t:m*math.sin(math.pi*min(1,max(0,t)))**.7+3
def bez(p,n=60):
    def f(t,q): return q[0] if len(q)==1 else f(t,[(a[0]*(1-t)+b[0]*t,a[1]*(1-t)+b[1]*t) for a,b in zip(q,q[1:])])
    return [f(i/n,p) for i in range(n+1)]
def swirl():
    w=W('#4a0d14')
    for q in range(4):
        oy=q*512; w.poly(ribbon([(x,oy+190*math.sin(x*math.tau/1024+q*math.pi)) for x in range(-40,N+41,32)],lambda t:150),'#b3161c'); w.poly(ribbon([(x,oy+190*math.sin(x*math.tau/1024+q*math.pi)-88) for x in range(-40,N+41,32)],lambda t:26),'#ee7d22'); w.poly(ribbon([(x,oy+190*math.sin(x*math.tau/1024+q*math.pi)+95) for x in range(-40,N+41,32)],lambda t:14),'#f6b13a')
    for i in range(4):
        for j in range(4):
            x,y=i*512+256*(j%2),j*512+256; f=1 if (i+j)%2 else -1; w.circ(x,y,205,'#6d1018'); w.circ(x,y,205,'#6d1018','#f08a26',16)
            for r0,r1,a,tn,m,c in((180,40,0,5.2,58,'#d8221f'),(165,30,.55,5.0,34,'#f5a130'),(120,18,1.6,4.6,26,'#24a79c'),(178,95,3.4,2.4,20,'#f3e2a8')): w.poly(ribbon(spiral(x,y,r0,r1,a*f+j,tn*f),tap(m)),c)
    w.save('swirl')
def star(n,bg,mid,inner,gold,red,blk):
    w=W(bg); S=N; c=N/2
    def oct_(cx,cy,r): return [(cx+r*math.cos(math.pi/8*k)*(1 if k%2==0 else .80),cy+r*math.sin(math.pi/8*k)*(1 if k%2==0 else .80)) for k in range(16)]
    def st(cx,cy,r): # dört köşeli yıldız + kare
        s=r*.74; t=r*.22; return [(cx-s,cy-s),(cx-t,cy-s),(cx,cy-r),(cx+t,cy-s),(cx+s,cy-s),(cx+s,cy-t),(cx+r,cy),(cx+s,cy+t),(cx+s,cy+s),(cx+t,cy+s),(cx,cy+r),(cx-t,cy+s),(cx-s,cy+s),(cx-s,cy+t),(cx-r,cy),(cx-s,cy-t)]
    for x,y in((0,0),):
        for k in range(16): a=k*math.tau/16; w.poly(ribbon([(x+q*math.cos(a),y+q*math.sin(a)) for q in range(150,470,20)],tap(66)),gold)
        w.circ(x,y,150,bg,gold,22); w.circ(x,y,92,gold); w.circ(x,y,58,red)
    for x,y in((c,0),(0,c)):
        for s in(-1,1): put(w,'C',x+(0 if x==c else s*0),y+(0),120,blk,0,gold,14); 
    p=st(c,c,990); w.poly(p,mid,gold,34); w.poly(st(c,c,760),inner,gold,30); w.poly(st(c,c,800),mid) if 0 else None
    ks='SHC'; 
    for s in(-1,1):
        for q in range(-2,3):
            if q==0: put(w,'D',c,c+s*845,64,red,0); put(w,'D',c+s*845,c,64,red,90); continue
            put(w,ks[(q+2)%3],c+q*205,c+s*648,56,red if ks[(q+2)%3]=='H' else blk,0); put(w,ks[(q+1)%3],c+s*648,c+q*205,56,red if ks[(q+1)%3]=='H' else blk,0)
    for a in range(4):
        r=math.radians(a*90); R_=lambda u,v:(c+u*math.cos(r)-v*math.sin(r),c+u*math.sin(r)+v*math.cos(r))
        for f in(-1,1): w.line([R_(f*u,v) for u,v in bez([(0,-60),(250,-150),(235,-420),(0,-400)])],gold,24); w.line([R_(f*(u),v) for u,v in spiral(180,-395,14,78,0,-5.4)],gold,20)
        put(w,'H',*R_(0,-265),92,red,a*90); put(w,'S',*R_(170,-170),70,blk,a*90+45)
        for k in(-2,-1,0,1,2): an=math.radians(-45+k*17); w.poly(ribbon([R_(300+q*math.cos(an)*1,-300+q*math.sin(an)) for q in range(0,230-abs(k)*28,14)],tap(48)),gold)
    w.circ(c,c,58,gold); w.circ(c,c,34,inner); w.circ(c,c,16,gold); w.save(n)
def medal():
    w=W('#33121b'); G='#e9b93a'
    for i in range(2):
        for j in range(2):
            x,y=N/4+i*N/2,N/4+j*N/2; k='SDHC'[j*2+i]; lt=k in 'SC'; w.circ(x,y,350,'#33543a'); w.circ(x,y,318,'#2c4f86'); w.circ(x,y,268,G); 
            for q in range(18): a=q*math.tau/18; w.circ(x+276*math.cos(a),y+276*math.sin(a),33,G); w.circ(x+280*math.cos(a),y+280*math.sin(a),14,'#a5202a')
            w.circ(x,y,232,'#d9c795' if lt else '#2c4f86','#a5202a',18); put(w,k,x,y,138,'#17131a' if lt else '#b3212b')
    for x,y in((0,0),(N/2,N/2),(N/2,0),(0,N/2)):
        big=(x==0)==(y==0)
        if big:
            for q in range(4):
                a=q*math.pi/2; P=lambda r,b:(x+r*math.cos(a+b),y+r*math.sin(a+b)); w.poly([P(26,0),P(330,-.27),P(330,.27)],G); w.poly([P(80,0),P(300,-.16),P(300,.16)],'#2c4f86'); w.poly([P(130,0),P(280,-.07),P(280,.07)],'#b3212b')
                P2=lambda r,b:(x+r*math.cos(a+math.pi/4+b),y+r*math.sin(a+math.pi/4+b)); w.poly([P2(26,0),P2(220,-.14),P2(220,.14)],'#b3212b'); w.poly([P2(26,0),P2(170,-.09),P2(170,.09)],'#4a7a4a')
            w.circ(x,y,46,G); w.circ(x,y,24,'#33543a')
        else: w.circ(x,y,70,G); w.circ(x,y,54,'#33543a'); [w.circ(x+30*math.cos(q),y+30*math.sin(q),11,(G,'#b3212b','#d9c795')[q%3]) for q in range(6)]
    for i in range(4):
        for j in range(4):
            if (i+j)%2==0: continue
            x,y=i*N/4,j*N/4
            [w.circ(x+34*math.cos(q*math.pi/2+.78),y+34*math.sin(q*math.pi/2+.78),30,'#4a7a4a') for q in range(4)]; w.circ(x,y,14,G)
    w.save('medal')
def icons():
    w=W('#12131b'); R=random.Random(12); cs=('#d23b44','#e0b85e','#2a9c99','#3f5fa3','#6f9a6a'); Y='#e3bd66'; K='#12131b'
    for _ in range(330): x,y=R.randrange(N),R.randrange(N); s=R.randint(9,20); c=R.choice(cs); a=R.uniform(0,1.5); w.poly([(x+s*math.cos(a+q*math.pi/2),y+s*math.sin(a+q*math.pi/2)) for q in range(4)],c)
    def rt(x,y,a,p): r=math.radians(a); return [(x+u*math.cos(r)-v*math.sin(r),y+u*math.sin(r)+v*math.cos(r)) for u,v in p]
    def blank(x,y,r): w.circ(x,y,r,K)
    def chip(x,y,r,a,b,t,rot):
        blank(x,y,r+22); w.circ(x,y,r,a); [w.poly([(x+q*math.cos(k*math.pi/4+rot+d),y+q*math.sin(k*math.pi/4+rot+d)) for q,d in((r*.66,-.2),(r,-.2),(r,.0),(r,.2),(r*.66,.2))],b) for k in range(8)]; w.circ(x,y,r*.66,b,K,9); w.text(t,x,y,'ROCKEB',r*.72,K,-math.degrees(rot))
    def die(x,y,s,a,c='#cf3440'):
        blank(x,y,s*1.35); u=[(0,-s),(s*.95,-s*.5),(s*.95,s*.55),(0,s*1.1),(-s*.95,s*.55),(-s*.95,-s*.5)]; w.poly(rt(x,y,a,u),c,K,12); w.line(rt(x,y,a,[(-s*.95,-s*.5),(0,0),(s*.95,-s*.5)]),K,11); w.line(rt(x,y,a,[(0,0),(0,s*1.1)]),K,11)
        for p,q in((0,-.5),(-.72,-.05),(-.48,.32),(-.24,.68),(.3,.25),(.68,.02),(.3,.72),(.68,.5)): X_=rt(x,y,a,[(p*s,q*s)])[0]; w.circ(*X_,s*.085,K)
    def cardp(x,y,a,k,h=210,c=Y):
        r=h*.70; w.poly(rt(x,y,a,[(-r-14,-h-14),(r+14,-h-14),(r+14,h+14),(-r-14,h+14)]),K); w.poly(rt(x,y,a,[(-r,-h),(r,-h),(r,h),(-r,h)]),c); w.line(rt(x,y,a,[(-r+20,-h+20),(r-20,-h+20),(r-20,h-20),(-r+20,h-20),(-r+20,-h+20)]),K,8); put(w,k,x,y,h*.36,K if k in 'SC' else '#c8303a',a); 
    def cherry(x,y,a,s=1):
        blank(x,y,125*s); A,B_,T=rt(x,y,a,[(-55*s,50*s),(55*s,60*s),(10*s,-95*s)]); w.line([A,T],'#6f9a6a',14*s); w.line([B_,T],'#6f9a6a',14*s); w.poly(ribbon([T,rt(x,y,a,[(60*s,-120*s)])[0],rt(x,y,a,[(110*s,-85*s)])[0]],tap(60*s)),'#6f9a6a'); [ (w.circ(*q,56*s,'#d23b44',K,8),w.circ(q[0]-18*s,q[1]-18*s,12*s,'#f2b3a0')) for q in(A,B_)]
    def sev(x,y,a,c1,c2): 
        for k,(dx,c) in enumerate(((-120,c1),(0,Y),(120,c2))): X_=rt(x,y,a,[(dx,dx*.15)])[0]; w.text('7',X_[0],X_[1],'ROCKEB',215,K,-a); w.text('7',X_[0],X_[1],'ROCKEB',180,c,-a)
    chip(300,330,130,'#d23b44',Y,'25',.3); cardp(880,300,14,'S'); cardp(780,330,-12,'H'); die(1420,250,120,12); die(1620,360,105,-20); sev(300,880,-14,'#2a9c99','#d23b44'); cherry(760,880,8,1.25); chip(1180,760,120,'#3f5fa3','#2a9c99','10',.9); cardp(1660,880,22,'D'); cardp(1740,930,42,'C',190); die(260,1420,110,-10); chip(640,1330,105,Y,'#d23b44','5',.1); chip(730,1440,105,'#2a9c99',Y,'50',1.1); put(w,'S',1080,1230,95,'#3f5fa3',-14); sev(1420,1330,12,'#3f5fa3','#d23b44'); cherry(1880,1500,-16,1.15); cardp(420,1830,-24,'C',200); cardp(500,1800,2,'H',200); die(960,1720,125,18); chip(1330,1760,135,'#d23b44',Y,'100',-.3); put(w,'H',1650,1720,95,'#d23b44',14); put(w,'D',60,640,90,Y,10); w.save('icons')
def octo():
    w=W('#1b0f12'); R=random.Random(4); n=16; s=N/n
    for i in range(n):
        for j in range(n):
            v=math.sin(i*math.tau/n*2+j*math.tau/n)+math.sin(j*math.tau/n*3)+R.uniform(-.9,.9)
            if v<-.75: continue
            c='#e8541d' if v>.45 else '#a4202a'; x,y=(i+.5)*s,(j+.5)*s; r=s*.545; w.poly([(x+r*math.cos(math.pi/8+k*math.pi/4),y+r*math.sin(math.pi/8+k*math.pi/4)) for k in range(8)],c)
    w.save('octo')
def rings():
    w=W('#c02228'); R=random.Random(9); el=lambda x,y,a,b,t,k=64:[(x+a*math.cos(q)*math.cos(t)-b*math.sin(q)*math.sin(t),y+a*math.cos(q)*math.sin(t)+b*math.sin(q)*math.cos(t)) for q in [i*math.tau/k for i in range(k)]]
    Pt=[(260,300,240),(860,190,170),(1380,330,270),(1850,840,220),(1130,860,230),(560,900,280),(90,1080,190),(330,1520,260),(930,1450,250),(1500,1390,280),(1900,1660,200),(1250,1900,190),(680,1900,200)]
    Pt=[(x,y,r*1.42) for x,y,r in Pt]
    for x,y,r in Pt: t=R.uniform(0,3); w.poly(el(x,y,r,r*.82,t),'#3b2352' if R.random()<.6 else '#8e1722'); w.poly(el(x+r*.16*math.cos(t),y+r*.16*math.sin(t),r*.72,r*.6,t+.4),'#d22a2a')
    for x,y,r in Pt: t=R.uniform(0,3); [w.line((lambda p:p+[p[0]])(el(x+dx*r,y+dy*r,r*a,r*b,t+q)),'#efae34',13) for dx,dy,a,b,q in((0,0,1,.82,0),(.12,.05,.74,.6,.5),(.2,.12,.42,.34,1.1))]; w.poly(el(x+.22*r,y+.12*r,r*.3,r*.2,t+1),'#3b2352')
    w.save('rings')
def waves():
    w=W('#1b2b33'); 
    cs=[('#c22f2a',150),('#efb743',70),('#16807b',130),('#f0e3bf',34),('#7c1c26',110),('#2b5e86',80)]
    for k in range(6):
        y0=k*N/6
        for q,(c,m) in enumerate(cs[k:]+cs[:k]):
            if q>3: continue
            w.poly(ribbon([(x,y0+q*70+150*math.sin(x*math.tau/N+k*1.05)+70*math.sin(2*x*math.tau/N+k*2+q*.35)) for x in range(-32,N+33,32)],lambda t,q=q,m=m,k=k:m*(.62+.38*math.sin(math.tau*t*2+k+q))),c)
    for x,y,r,f in((540,520,300,1),(1540,1480,330,-1),(1560,430,210,-1),(480,1560,230,1)):
        w.circ(x,y,r,'#1b2b33'); [w.poly(ribbon(spiral(x,y,r*a,r*b,s*f,t*f),tap(r*m)),c) for a,b,s,t,m,c in((.95,.3,0,4.6,.34,'#c22f2a'),(.9,.25,1.2,4.4,.2,'#efb743'),(.92,.2,2.5,4.2,.28,'#16807b'),(.8,.15,3.9,3.6,.1,'#f0e3bf'))]
    w.save('waves')
def deco():
    w=W('#14303a'); r=N/8
    for j in range(-1,9):
        for i in range(-1,6):
            x,y=i*r*2+(j%2)*r,j*r+r
            for k,(q,c) in enumerate(((1,'#d9a83e'),(.93,'#14303a'),(.78,'#1f5560'),(.62,'#d9a83e'),(.57,'#14303a'),(.38,'#d9a83e'),(.33,'#1f5560'))): w.d.pieslice((x-r*q,y-r*q,x+r*q,y+r*q),180,360,fill=c)
            for k in range(1,8): a=math.pi+k*math.pi/8; w.d.line((x+r*.35*math.cos(a),y+r*.35*math.sin(a),x+r*.92*math.cos(a),y+r*.92*math.sin(a)),fill='#d9a83e',width=9)
    w.save('deco')
def retro():
    w=W('#1b1238'); R=random.Random(21); cs=('#ff4fa6','#29d3e6','#ffc93c','#7b52e0')
    for k in range(64):
        x,y=(k%8+.5+.5*((k//8)%2))*256+R.randint(-40,40),(k//8+.5)*256+R.randint(-40,40); c=cs[R.randrange(4)]; t=k%5; s=R.randint(52,82); a=R.uniform(0,6)
        if t==0: w.poly([(x+s*math.cos(a+q*math.tau/3),y+s*math.sin(a+q*math.tau/3)) for q in range(3)],c)
        if t==1: w.line([(x+(q-3)*30*math.cos(a)-(q%2)*38*math.sin(a),y+(q-3)*30*math.sin(a)+(q%2)*38*math.cos(a)) for q in range(7)],c,17)
        if t==2: w.circ(x,y,s*.8,c); w.circ(x,y,s*.45,'#1b1238')
        if t==3: [w.line([(x+(q-1.5)*28*math.cos(a)-60*math.sin(a),y+(q-1.5)*28*math.sin(a)+60*math.cos(a)),(x+(q-1.5)*28*math.cos(a)+60*math.sin(a),y+(q-1.5)*28*math.sin(a)-60*math.cos(a))],c,12) for q in range(4)]
        if t==4: [w.circ(x+(q%3-1)*36,y+(q//3-1)*36,11,c) for q in range(9)]
    w.save('retro')
swirl(); star('stargold','#4b4336','#a59a86','#4b4336','#dba52f','#a3202b','#1a181d'); star('starblue','#1c3c7c','#2f6fc4','#1c3c7c','#e0b14a','#a3202b','#12141d'); medal(); icons(); octo(); rings(); waves(); deco(); retro()
