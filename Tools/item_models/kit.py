"""Eşya modellerinin kiti (#949). z yukarı, ön yüz -y, ölçüler metre. Kısa adlar: B kutu, EXT uzatma, LA torna, C silindir, S küre,
T halka, TU boru, GRID kumaş, X yazı; `with at(x,y,z,dönüş)` içindekiler oraya taşınır. Oyuna Tools/make_item_models.py yazar;
resmi görmek için: blender -b --factory-startup -P Tools/item_models/m2.py -- samovar (Tools/item_models/oyun klasörüne düşer)."""
import bpy,bmesh,math,os,sys,random
from mathutils import Vector,Matrix
from math import sin,cos,pi,tau,radians as rad
H=os.path.dirname(os.path.abspath(__file__)); STY=os.environ.get('STY','oyun'); OYUN=STY=='oyun'; OUT=H+('/oyun' if OYUN else '/out'); TEX=H+'/tex/'
P=dict(walnut='#4a2715',oak='#a8703a',mahog='#5e2414',pine='#c89558',ebony='#1d1310',red='#a81622',dred='#5f0c17',green='#0f5a38',dgreen='#0b3323',blue='#1b4c96',navy='#131f3f',teal='#0f8480',purple='#4b2290',plum='#3a1440',cream='#e6d5ae',white='#ece9e1',grey='#858b91',char='#22252b',black='#0b0b0e',pink='#ef4fa6',orange='#dc5f16',yellow='#f0b820',tan='#b98352',brown='#53301c',skin='#c98e6a',leaf='#2c6b2f',stone='#b9b0a0',cyan='#25d6ee',mint='#7fd6b8',mauve='#a77d9c')
if OYUN: P.update(walnut='#6b3c2e',oak='#b67f52',mahog='#7a3a2c',pine='#c9935f',ebony='#352a30',brown='#7d4b35',red='#bf3340',dred='#86222f',green='#2b7e56',dgreen='#2c5c46',blue='#3e76b5',navy='#27385c',teal='#3b9aa0',purple='#643e9c',plum='#4a2a5c',cream='#efe3cb',white='#f6f3ec',grey='#8a8d98',char='#33323d',black='#1f1d25',pink='#de6f9f',orange='#dc843b',yellow='#ebc04f',tan='#c79a68',skin='#edbb92',leaf='#4c9a4e',stone='#d2c6b2')
SOFT={'#4d0f10':'#8a2c2c','#8c1420':'#bf3340','#7a1220':'#a5283a','#7a1220':'#a5283a','#7d121d':'#a5283a','#0f5a38':'#2b7e56','#0f5f43':'#2b7e56','#0c4f38':'#256b4a','#1c5a3c':'#2c7a56','#3a1f6a':'#643e86','#4b2290':'#643e9c','#101a33':'#27385c','#3a1a14':'#54302a','#2a1512':'#472a26','#1c1216':'#2b2328','#17100f':'#2b2328','#241310':'#3a2622','#2a2228':'#4a4048','#3a1a22':'#5a2a34','#1f3a34':'#2c5c50','#27493f':'#3a7061','#1c1424':'#33294a','#16407c':'#2b5c94','#14539c':'#3e76b5','#5a25a8':'#76509c'}
def lin(h):
    h=P.get(h,h); h=(SOFT.get(h,h) if OYUN else h).lstrip('#'); f=lambda v:v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
    return tuple(f(int(h[i:i+2],16)/255) for i in(0,2,4))+(1,)
mats={}
def M(s):
    if s in mats: return mats[s]
    k,_,a=s.partition(':'); m=bpy.data.materials.new(s[:60]); m.use_nodes=True; t=m.node_tree; N=t.nodes; L=t.links
    b=next(n for n in N if n.type=='BSDF_PRINCIPLED'); I=b.inputs
    def new(ty,**kw):
        n=N.new(ty)
        for q,v in kw.items(): setattr(n,q,v)
        return n
    def ramp(f,c0,c1,p0=.3,p1=.7):
        r=new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position=p0; r.color_ramp.elements[1].position=p1; r.color_ramp.elements[0].color=c0; r.color_ramp.elements[1].color=c1; L.new(f,r.inputs[0]); return r.outputs[0]
    def co(sc=(1,1,1)):
        c=new('ShaderNodeTexCoord'); mp=new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=sc; L.new(c.outputs['Object'],mp.inputs[0]); return mp.outputs[0]
    def noise(sc,det=4,v=None,dis=0):
        n=new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=sc; n.inputs['Detail'].default_value=det; n.inputs['Distortion'].default_value=dis; L.new(v or co(),n.inputs['Vector']); return n.outputs[0]
    def bump(f,st,d=.01):
        u=new('ShaderNodeBump'); u.inputs['Strength'].default_value=st; u.inputs['Distance'].default_value=d; L.new(f,u.inputs['Height']); L.new(u.outputs[0],I['Normal'])
    mul=lambda c,f:tuple(min(1,x*f) for x in c[:3])+(1,)
    c=lin(a) if a and k not in('img','screen','glow','felt_img') else (1,1,1,1)
    I['Base Color'].default_value=c
    if OYUN and k not in('img','screen','felt_img','glow','glass','mirror','cloth0'):
        I['Roughness'].default_value=dict(gloss=.32,liquid=.2,plastic=.5,leather=.5,marble=.35).get(k,.72); I['Specular IOR Level'].default_value=.35
        if k in('brass','gold','chrome','steel','copper','rust'): I['Base Color'].default_value=lin(dict(brass='#cf9a42',gold='#e6b04a',chrome='#c3ccd6',steel='#8e98a6',copper='#c0693a',rust='#6b4637')[k]); I['Metallic'].default_value=.35; I['Roughness'].default_value=.34
        if k in('wood','woodx','woody'):
            sc={'wood':(5,5,.35),'woodx':(.35,5,5),'woody':(5,.35,5)}[k]; g=noise(1.6,1.5,co(sc),.4); L.new(ramp(g,mul(c,.86),mul(c,1.07),.44,.56),I['Base Color'])
        if k=='marble': g=noise(1.5,2,None,1.2); L.new(ramp(g,mul(c,.8),c,.47,.51),I['Base Color'])
    elif k in('wood','woodx','woody'):
        sc={'wood':(9,9,.9),'woodx':(.9,9,9),'woody':(9,.9,9)}[k]; g=noise(2.2,8,co(sc),1.6); L.new(ramp(g,mul(c,.5),mul(c,1.45),.32,.68),I['Base Color']); I['Roughness'].default_value=.34; I['Coat Weight'].default_value=.35; I['Coat Roughness'].default_value=.15; bump(g,.12,.004)
    elif k in('brass','gold','chrome','steel','copper','rust'):
        I['Base Color'].default_value=dict(brass=(.72,.45,.16,1),gold=(.95,.62,.2,1),chrome=(.8,.82,.85,1),steel=(.42,.44,.47,1),copper=(.8,.36,.2,1),rust=(.25,.09,.04,1))[k]; I['Metallic'].default_value=1; g=noise(14,3); r=new('ShaderNodeMapRange'); L.new(g,r.inputs[0]); lo,hi=dict(chrome=(.04,.12),steel=(.28,.45),rust=(.6,.9)).get(k,(.14,.3)); r.inputs[3].default_value=lo; r.inputs[4].default_value=hi; L.new(r.outputs[0],I['Roughness'])
    elif k=='felt':
        g=noise(260,2); L.new(ramp(g,mul(c,.72),mul(c,1.2)),I['Base Color']); I['Roughness'].default_value=.95; I['Sheen Weight'].default_value=.25; bump(g,.3,.002)
    elif k=='velvet':
        I['Roughness'].default_value=.75; I['Sheen Weight'].default_value=.9; I['Sheen Roughness'].default_value=.35; I['Sheen Tint'].default_value=mul(c,2.5); 
    elif k=='cloth':
        g=noise(120,3); L.new(ramp(g,mul(c,.8),mul(c,1.12)),I['Base Color']); I['Roughness'].default_value=.9; bump(g,.25,.003)
    elif k=='leather':
        v=new('ShaderNodeTexVoronoi'); v.inputs['Scale'].default_value=95; L.new(co(),v.inputs['Vector']); I['Roughness'].default_value=.36; I['Coat Weight'].default_value=.25; bump(v.outputs[0],.22,.003); g=noise(5); L.new(ramp(g,mul(c,.75),mul(c,1.2)),I['Base Color'])
    elif k=='cloth0': I['Roughness'].default_value=.8
    elif k=='plastic': I['Roughness'].default_value=.3; I['Coat Weight'].default_value=.25
    elif k=='gloss': I['Roughness'].default_value=.12; I['Coat Weight'].default_value=1; I['Coat Roughness'].default_value=.04
    elif k=='paint':
        g=noise(7,6); L.new(ramp(g,mul(c,.86),mul(c,1.08)),I['Base Color']); I['Roughness'].default_value=.55; bump(noise(60,3),.06,.003)
    elif k=='marble':
        g=noise(1.7,9,None,2.2); L.new(ramp(g,mul(c,.35),c,.42,.53),I['Base Color']); I['Roughness'].default_value=.12; I['Coat Weight'].default_value=.6
    elif k=='glass': I['Roughness'].default_value=.02; I['Transmission Weight'].default_value=1; I['IOR'].default_value=1.12 if not a else 1.3; I['Base Color'].default_value=c if a else(.93,.97,1,1)
    elif k=='liquid': I['Roughness'].default_value=.05; I['Coat Weight'].default_value=1
    elif k=='mirror': I['Metallic'].default_value=1; I['Roughness'].default_value=.03; I['Base Color'].default_value=c if a else(.8,.8,.84,1)
    elif k=='glow':
        c,_,e=a.partition('@'); q=lin(c); I['Base Color'].default_value=q; I['Emission Color'].default_value=q; I['Emission Strength'].default_value=float(e or 4)
    elif k in('img','screen','felt_img'):
        f,_,e=a.partition('@'); i=new('ShaderNodeTexImage'); i.image=bpy.data.images.load(TEX+f+'.png',check_existing=True); L.new(i.outputs[0],I['Base Color'])
        if k=='screen': L.new(i.outputs[0],I['Emission Color']); I['Emission Strength'].default_value=float(e or 1.6); I['Roughness'].default_value=.12; I['Coat Weight'].default_value=.5
        elif k=='felt_img':
            I['Roughness'].default_value=.95
            if not OYUN: I['Sheen Weight'].default_value=.2; bump(noise(260,2),.3,.002)
        else: I['Roughness'].default_value=.5
        if i.image.depth==32: L.new(i.outputs[1],I['Alpha'])
    else: raise KeyError(s)
    mats[s]=m; return m
ST=[Matrix()]
class at:
    def __init__(s,x=0,y=0,z=0,rz=0,rx=0,ry=0,s_=1): s.m=Matrix.Translation((x,y,z))@Matrix.Rotation(rad(rz),4,'Z')@Matrix.Rotation(rad(ry),4,'Y')@Matrix.Rotation(rad(rx),4,'X')@Matrix.Scale(s_,4)
    def __enter__(s): ST.append(ST[-1]@s.m)
    def __exit__(s,*a): ST.pop()
def put(me,m,bev=0,seg=3,ang=35,sm=True):
    o=bpy.data.objects.new('o',me); bpy.context.collection.objects.link(o); o.matrix_world=ST[-1]
    if m: me.materials.append(M(m))
    if sm and hasattr(me,'polygons') and len(me.polygons):
        me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.set_sharp_from_angle(angle=rad(ang))
    if bev:
        b=o.modifiers.new('b','BEVEL'); b.width=bev*(1.35 if OYUN else 1); b.segments=seg; b.limit_method='ANGLE'; b.angle_limit=rad(30); b.harden_normals=True
    return o
def mesh(v,f):
    me=bpy.data.meshes.new('m'); me.from_pydata(v,[],f); 
    b=bmesh.new(); b.from_mesh(me); bmesh.ops.recalc_face_normals(b,faces=b.faces); b.to_mesh(me); b.free(); me.update(); return me
def B(x,y,z,w,d,h,m,r=.012,rz=0,seg=3):
    with at(x,y,z,rz):
        X,Y=w/2,d/2; v=[(a*X,b*Y,c) for c in(0,h) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]
        return put(mesh(v,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]),m,min(r,min(w,d,h)*.45),seg)
def EXT(p,h,m,r=.01,axis='z',seg=3):
    """p: 2B dış çizgi. z: (x,y) yukarı; x: (y,z) yana (ortalı); y: (x,z) öne (ortalı)"""
    n=len(p); f={'z':lambda a,b,t:(a,b,t*h),'x':lambda a,b,t:((t-.5)*h,a,b),'y':lambda a,b,t:(a,(t-.5)*h,b)}[axis]
    v=[f(a,b,0) for a,b in p]+[f(a,b,1) for a,b in p]
    return put(mesh(v,[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]),m,r,seg)
def rrect(w,d,r,k=8):
    o=[]
    for cx,cy,a in((w/2-r,d/2-r,0),(-w/2+r,d/2-r,90),(-w/2+r,-d/2+r,180),(w/2-r,-d/2+r,270)): o+=[(cx+r*cos(rad(a+90*i/k)),cy+r*sin(rad(a+90*i/k))) for i in range(k+1)]
    return o
def half(R,back,k=40,sx=1): return [(R*sx*cos(-pi*i/k),R*sin(-pi*i/k)) for i in range(k+1)]+[(-R*sx,back),(R*sx,back)]
def off(p,d):
    n=len(p); o=[]; ar=sum(p[i][0]*p[(i+1)%n][1]-p[(i+1)%n][0]*p[i][1] for i in range(n)); s=1 if ar>0 else -1
    for i in range(n):
        a,b,c=Vector(p[i-1]),Vector(p[i]),Vector(p[(i+1)%n]); e,f=(b-a),(c-b)
        if e.length<1e-6: e=f
        if f.length<1e-6: f=e
        e.normalize(); f.normalize(); q=Vector((e.y+f.y,-(e.x+f.x)))
        if q.length<1e-6: q=Vector((e.y,-e.x))
        q.normalize(); co_=max(.4,q.dot(Vector((e.y,-e.x)))); o.append(tuple(b+q*d*s/co_))
    return o
def LA(p,m,x=0,y=0,z=0,seg=48,ang=38,sx=1,sy=1):
    v=[];f=[];n=len(p)
    for i in range(seg):
        a=tau*i/seg; v+=[(r*cos(a)*sx,r*sin(a)*sy,h) for r,h in p]
    for i in range(seg):
        j=(i+1)%seg
        for k in range(n-1): f.append((i*n+k,j*n+k,j*n+k+1,i*n+k+1))
    if p[0][0]>1e-5: f.append(tuple(i*n for i in range(seg)))
    if p[-1][0]>1e-5: f.append(tuple(i*n+n-1 for i in range(seg)))
    with at(x,y,z):
        me=mesh(v,f); b=bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b,verts=b.verts,dist=1e-5); bmesh.ops.recalc_face_normals(b,faces=b.faces); b.to_mesh(me); b.free(); return put(me,m,0,ang=ang)
def spl(p,k=6):
    """Catmull-Rom: yumuşak profil"""
    o=[]; q=[p[0]]+list(p)+[p[-1]]
    for i in range(1,len(q)-2):
        for t in range(k):
            t/=k; o.append(tuple(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3) for a,b,c,d in zip(q[i-1],q[i],q[i+1],q[i+2])))
    return o+[tuple(p[-1])]
def C(x,y,z,r,h,m,ax='z',r2=None,seg=40,bev=.006):
    r2=r if r2 is None else r2; e=min(bev,h*.4,r*.5,max(r2,.001)*.5)
    p=[(r-e,0),(r-e*.3,e*.3),(r,e),(r2,h-e),(r2-e*.3,h-e*.3),(max(r2-e,0),h)]
    with at(x,y,z,0,90 if ax=='y' else 0,90 if ax=='x' else 0): return LA(p,m,seg=seg)
def S(x,y,z,r,m,sc=(1,1,1),seg=32): return LA([(abs(r*sin(pi*i/(seg//2)))*1,-r*cos(pi*i/(seg//2))*sc[2]) for i in range(seg//2+1)],m,x,y,z,seg,60,sc[0],sc[1])
def T(x,y,z,R,r,m,ax='z',seg=56,sx=1,sy=1):
    v=[];f=[];k=14
    for i in range(seg):
        a=tau*i/seg
        for j in range(k): b=tau*j/k; v.append(((R+r*cos(b))*cos(a)*sx,(R+r*cos(b))*sin(a)*sy,r*sin(b)))
    for i in range(seg):
        for j in range(k): f.append((i*k+j,((i+1)%seg)*k+j,((i+1)%seg)*k+(j+1)%k,i*k+(j+1)%k))
    with at(x,y,z,0,90 if ax=='y' else 0,90 if ax=='x' else 0): return put(mesh(v,f),m)
def TU(p,r,m,cyc=False,smooth=False,res=6):
    c=bpy.data.curves.new('c','CURVE'); c.dimensions='3D'; c.bevel_depth=r; c.bevel_resolution=res; c.use_fill_caps=True; c.resolution_u=12
    s=c.splines.new('NURBS' if smooth else 'POLY'); s.points.add(len(p)-1)
    for q,a in zip(s.points,p): q.co=(*a,1)
    s.use_cyclic_u=cyc
    if smooth: s.order_u=min(4,len(p)); s.use_endpoint_u=not cyc
    c.materials.append(M(m)); o=bpy.data.objects.new('o',c); bpy.context.collection.objects.link(o); o.matrix_world=ST[-1]; return o
def ring(p,z,r,m): return TU([(a,b,z) for a,b in p],r,m,True)
def GRID(w,h,nx,ny,fn,m,ang=60,thick=0,uv=False):
    v=[(*fn((i/nx-.5)*w,(j/ny-.5)*h),) for j in range(ny+1) for i in range(nx+1)]
    f=[(j*(nx+1)+i,j*(nx+1)+i+1,(j+1)*(nx+1)+i+1,(j+1)*(nx+1)+i) for j in range(ny) for i in range(nx)]
    me=bpy.data.meshes.new('g'); me.from_pydata(v,[],f); me.update()
    if uv:
        u=me.uv_layers.new(); 
        for q in me.polygons:
            for l in q.loop_indices: k=me.loops[l].vertex_index; u.data[l].uv=((k%(nx+1))/nx,(k//(nx+1))/ny)
    o=put(me,m,0,ang=ang)
    if thick: s=o.modifiers.new('s','SOLIDIFY'); s.thickness=thick; s.offset=0
    return o
def CUSH(w,d,h,m,bx=0,by=0,btn=None,puff=.05):
    """Kapitone minder: z yukarı, düğmeli"""
    pts=[]
    if bx:
        for j in range(by):
            n=bx if j%2==0 else bx-1
            for i in range(n): pts.append(((i-(n-1)/2)*w/bx,(j-(by-1)/2)*d/by))
    sx,sy=w/max(bx,1),d/max(by,1)
    def fn(x,y):
        ex=1-abs(2*x/w)**8; ey=1-abs(2*y/d)**8; e=max(0,min(ex,ey))**.35; z=h*e
        if pts:
            u,v=x/sx,(y/sy); a=abs(sin(pi*(u+v/2+ (0 if by%2 else .25))));b_=abs(sin(pi*(u-v/2+(0 if by%2 else .25))))
            q=min(((x-a0)**2+(y-b0)**2) for a0,b0 in pts)**.5/min(sx,sy)
            z+=e*puff*(min(1,q*2.0)**.7-1)+e*puff*.35*(min(a,b_)**.5-1)
        else: z+=puff*e*(cos(pi*x/w)*cos(pi*y/d))
        return(x*(.985+.015*e),y,z)
    o=GRID(w,d,max(40,bx*16),max(32,by*14),fn,m,80); B(0,0,-.002,w*.995,d*.995,max(.012,h*.5),m,min(.03,h*.2))
    for a0,b0 in pts: S(a0,b0,h-puff*.95,.012,btn or m,(1,1,.6),12)
    return o
def CLOTH(w,h,folds,amp,m,z=0,wav=0,scal=0):
    return GRID(w,h,folds*10,24,lambda x,y:(x+.15*w/folds*sin(2*tau*folds*x/w),amp*cos(tau*folds*x/w)*(.75+.25*(0.5-y/h)),z+h/2+y-(scal*abs(cos(pi*x/w*folds/3))*(.5-y/h) if scal else 0)),m,80,.006)
def Q(x,y,z,w,h,m,rz=0,rx=0,uvs=None):
    """Dik resim yüzü, -y'ye bakar; rx=-90 yatık"""
    with at(x,y,z,rz,rx):
        me=bpy.data.meshes.new('q'); me.from_pydata([(-w/2,0,-h/2),(w/2,0,-h/2),(w/2,0,h/2),(-w/2,0,h/2)],[],[(0,1,2,3)]); u=me.uv_layers.new()
        for l,c in zip(u.data,((0,0),(1,0),(1,1),(0,1))): l.uv=c
        me.update(); return put(me,m,sm=False)
def DEC(pts,z,m,w,d,cx=0,cy=0):
    """Dış çizgiye oturan basılı örtü: uv düzlemden"""
    me=bpy.data.meshes.new('d'); me.from_pydata([(a,b,z) for a,b in pts],[],[tuple(range(len(pts)))]); u=me.uv_layers.new()
    for l in me.loops: a,b,_=me.vertices[l.vertex_index].co; u.data[l.index].uv=((a-cx)/w+.5,(b-cy)/d+.5)
    me.update(); o=put(me,m,sm=False)
    if me.polygons[0].normal.z<0: me.flip_normals()
    return o
FONTS=H+'/../../Assets/Resources/UI/'
F=dict(sans='arialbd',serif='georgiab',impact='impact',script='BRUSHSCI',cooper='COOPBL',broad='BROADW',bahn='bahnschrift',mono='consolab',stencil='STENCIL')
def X(t,x,y,z,s,m,face='f',font='sans',ex=.006,bev=.0015,rz=0,spc=1):
    c=bpy.data.curves.new('t','FONT'); c.body=t; c.size=s; c.align_x='CENTER'; c.align_y='CENTER'; c.extrude=ex; c.bevel_depth=bev; c.space_character=spc
    # Oyunun kendi yazı tipleri (Bitter-Bold, Inter-SemiBold) her bilgisayarda vardır; Windows'unkiler yoksa da onlara düşer (#1171)
    for p in('C:/Windows/Fonts/'+F.get(font,font)+'.ttf',FONTS+F.get(font,font)+'.ttf','C:/Windows/Fonts/arialbd.ttf',FONTS+'Bitter-Bold.ttf'):
        if os.path.exists(p): c.font=bpy.data.fonts.load(p,check_existing=True); break
    c.materials.append(M(m)); o=bpy.data.objects.new('t',c); bpy.context.collection.objects.link(o)
    o.matrix_world=ST[-1]@Matrix.Translation((x,y,z))@Matrix.Rotation(rad(rz),4,'Z')@(Matrix.Rotation(pi/2,4,'X') if face=='f' else Matrix()); return o
# ---- parçalar
def leg(x,y,h,m,r=.04): LA(spl([(r*.55,0),(r*.7,h*.03),(r*.45,h*.08),(r*.6,h*.4),(r*.95,h*.62),(r*.6,h*.72),(r*1.15,h*.78),(r*.8,h*.82),(r*1.1,h*.88),(r*1.1,h)]),m,x,y,0,24)
def ped(x,y,h,m='wood:walnut',r=.16,foot='brass',seg=48):
    LA(spl([(r*1.5,.05),(r*1.45,.09),(r*.8,.15),(r*.55,.22),(r*.75,h*.5),(r*1.0,h*.62),(r*.62,h*.74),(r*.8,h*.86),(r*1.5,h)]),m,x,y,0,seg); LA([(0,0),(r*1.7,0),(r*1.7,.03),(r*1.5,.055),(0,.055)],foot,x,y,0,seg)
CH=dict(r=('plastic:red','plastic:white'),b=('plastic:blue','plastic:white'),g=('plastic:green','plastic:yellow'),k=('plastic:black','plastic:yellow'),p=('plastic:purple','plastic:pink'),w=('plastic:white','plastic:blue'),y=('plastic:yellow','plastic:red'))
def chips(x,y,z,n,c,r=.021):
    a,b=CH[c]; h=.0062
    for i in range(n):
        dx,dy=random.uniform(-.0012,.0012),random.uniform(-.0012,.0012); t=random.uniform(0,60); LA([(0,0),(r-.001,0),(r,.001),(r,h-.0012),(r-.001,h-.0002),(0,h-.0002)],a,x+dx,y+dy,z+i*h,28)
        for k in range(6):
            q=rad(t+k*60)
            with at(x+dx+cos(q)*(r-.0032),y+dy+sin(q)*(r-.0032),z+i*h,math.degrees(q)): B(0,0,.0002,.0072,.0085,h-.0002,b,0)
    LA([(r*.55,0),(r*.55,.0006),(0,.0006)],b,x,y,z+n*h-.0002,24)
def heap(x,y,z,cs='rbg',ns=None,g=.047):
    for i,c in enumerate(cs): chips(x+i*g,y+random.uniform(-.006,.006),z,(ns or [5,8,4,7,10,6,9])[i%7],c)
def card(x,y,z,t='A',col='red',rz=0,back=False,s=1):
    with at(x,y,z,rz,s_=s):
        EXT(rrect(.064,.09,.006,4),.0012,'plastic:white' if not back else 'plastic:dred',0)
        if back: EXT(rrect(.052,.078,.004,4),.0016,'plastic:cream',0); EXT(rrect(.047,.073,.004,4),.002,'plastic:dred',0)
        else: X(t,-.017,.027,.0015,.03,'plastic:'+col,'t',ex=.0003,bev=0); X({'red':'♥','black':'♠'}[col],.006,-.01,.0015,.05,'plastic:'+col,'t','seguisym',.0003,0)
def dice(x,y,z,n=5,m='plastic:white',s=.03,rz=20,pip='plastic:black'):
    with at(x,y,z,rz):
        B(0,0,0,s,s,s,m,s*.2); q=s*.27; pp={1:[(0,0)],2:[(-1,-1),(1,1)],3:[(-1,-1),(0,0),(1,1)],4:[(-1,-1),(1,1),(-1,1),(1,-1)],5:[(-1,-1),(1,1),(-1,1),(1,-1),(0,0)],6:[(-1,-1),(-1,0),(-1,1),(1,-1),(1,0),(1,1)]}
        for a,b in pp[n]: S(a*q,b*q,s,s*.09,pip,(1,1,.3),10)
        for a,b in pp[max(1,n-2)]: S(a*q,-s/2,s/2+b*q,s*.09,pip,(1,.3,1),10)
        for a,b in pp[(n%6)+1]: S(s/2,a*q,s/2+b*q,s*.09,pip,(.3,1,1),10)
def bottle(x,y,z,c='green',s=1,lab='plastic:cream',h=.3):
    with at(x,y,z,random.uniform(0,40),s_=s):
        LA(spl([(.001,0),(.034,0),(.037,.008),(.037,h*.55),(.033,h*.65),(.014,h*.76),(.013,h*.95),(.015,h*.96),(.015,h)],4),'liquid:'+c,seg=28); LA([(.0378,h*.16),(.0378,h*.45)],lab,seg=28); C(0,0,h*.95,.0165,h*.08,'gold',seg=20)
def tumbler(x,y,z,liq='orange',s=1):
    with at(x,y,z,s_=s): LA([(.001,0),(.03,0),(.035,.085),(.032,.085),(.028,.01),(.001,.01)],'glass',seg=28); LA([(.001,.012),(.027,.012),(.03,.05),(.001,.05)],'liquid:'+liq,seg=28)
def flute(x,y,z,s=1): 
    with at(x,y,z,s_=s): LA(spl([(.03,0),(.028,.003),(.005,.008),(.004,.08),(.012,.1),(.022,.14),(.02,.2)],4),'glass',seg=24); LA(spl([(.001,.098),(.011,.105),(.019,.14),(.019,.18),(.001,.18)],3),'liquid:yellow',seg=24)
def teaglass(x,y,z,s=1):
    with at(x,y,z,s_=s): LA(spl([(.001,.002),(.04,.004),(.05,.014)],3),'plastic:white',seg=28); LA(spl([(.001,.012),(.018,.012),(.021,.03),(.015,.05),(.022,.078)],4),'liquid:#8f2408',seg=28); LA(spl([(.0222,.078),(.0235,.09)],2),'glass',seg=28); B(.03,0,.012,.012,.02,.01,'plastic:white',.002,20)
def ashtray(x,y,z,s=1):
    with at(x,y,z,s_=s): LA([(.001,0),(.05,0),(.055,.025),(.047,.028),(.04,.01),(.001,.008)],'glass:orange',seg=32); TU([(.01,0,.014),(.06,.012,.034)],.0038,'plastic:white'); TU([(.004,-.001,.012),(.012,0,.0148)],.0039,'glow:orange@3')
def stool(x,y,c='red',rz=0,h=.62,back=True,metal='brass'):
    with at(x,y,0,rz):
        LA(spl([(.001,0),(.19,0),(.2,.012),(.17,.03),(.06,.045),(.028,.08),(.024,.2),(.024,h-.1),(.04,h-.03),(.12,h-.01)]),metal); T(0,0,.2,.135,.011,metal)
        for a in(0,120,240): TU([(.02*cos(rad(a)),.02*sin(rad(a)),.2),(.135*cos(rad(a)),.135*sin(rad(a)),.2)],.007,metal)
        LA(spl([(.001,h-.01),(.17,h-.01),(.185,h+.015),(.18,h+.055),(.13,h+.08),(.001,h+.085)]),'leather:'+c); T(0,0,h+.004,.176,.008,metal)
        if back:
            GRID(.3,.2,24,14,lambda a,b:(.19*sin(a/.19),.19*cos(a/.19)-.0+.012*0,h+.24+b),'leather:'+c,70,.045)
            for s in(-1,1): TU([(s*.1,.13,h),(s*.1,.17,h+.06),(s*.1,.185,h+.2)],.009,metal,smooth=True)
def rope(p,m='velvet:red'): TU(p,.022,m,smooth=True)
def bulbs(p,m='glow:#ffcf70@7',r=.014,base='brass'):
    for q in p: S(*q,r,m,seg=16)
def line(a,b,n): return [tuple(a[k]+(b[k]-a[k])*i/(n-1) for k in range(3)) for i in range(n)]
def plant(x,y,z,n=11,l=.6,c='leaf',seed=1,wd=.06):
    R=random.Random(seed)
    for i in range(n):
        a=tau*i/n+R.uniform(-.2,.2); L_=l*R.uniform(.75,1.1); up=R.uniform(.5,1.1)
        with at(x,y,z,math.degrees(a)):
            def fn(u,v,L_=L_,up=up): t=u/1+.5; w=wd*sin(pi*min(1,t*1.02+.02))**.6*(1 if t<.99 else 0)*(1-.45*t)+.004; return(L_*t*(.75+.1*up),v*w*2,L_*(up*t-1.05*up*t*t*.75)+.0-abs(v)*.08)
            GRID(1,1,14,4,fn,'plastic:'+c if i%3 else 'plastic:#3d8238',70,.002)
def pot(x,y,c='gloss:cream',s=1): 
    with at(x,y,0,s_=s): LA(spl([(.001,0),(.13,0),(.17,.08),(.2,.24),(.185,.3),(.2,.33),(.17,.33),(.15,.3),(.001,.29)]),c); LA([(.001,.295),(.16,.295)],'cloth:brown')
# ---- sahne
BGO={1:'#d3c6ae',2:'#a59cb8',3:'#cbaaa0',0:'#c9c8c0'}
BG={1:'#8f8069',2:'#3d3152',3:'#61403a',0:'#8c8a80'}
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); mats.clear(); ST[:]=[Matrix()]; random.seed(7)
def area(p,t,size,e,col=(1,1,1)):
    l=bpy.data.lights.new('l','AREA'); l.energy=e; l.size=size; l.color=col; l.shape='DISK'; o=bpy.data.objects.new('l',l); bpy.context.collection.objects.link(o); o.location=p; o.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler()
def lamp(p,e,col='#ffb060',r=.05):
    l=bpy.data.lights.new('l','POINT'); l.energy=e; l.color=lin(col)[:3]; l.shadow_soft_size=r; o=bpy.data.objects.new('l',l); bpy.context.collection.objects.link(o); o.location=ST[-1]@Vector(p)
def gpu(s):
    pr=bpy.context.preferences.addons['cycles'].preferences
    for t in('OPTIX','CUDA'):
        try: pr.compute_device_type=t; pr.get_devices()
        except TypeError: continue
        if any(d.type==t for d in pr.devices):
            for d in pr.devices: d.use=d.type==t
            s.cycles.device='GPU'; return
def shot(name,w=640,h=560,tier=0,pitch=24,yaw=38,samples=90,fill=.93,key=1,world=.55,floor=True,aim=None,dist=None,lens=95,wall=None,look='AgX - Medium High Contrast',exp=-.15):
    s=bpy.context.scene; bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); pts=[]
    for o in s.objects:
        if o.type in('MESH','CURVE','FONT'):
            
            e=o.evaluated_get(dg); me=e.to_mesh(); vs=me.vertices if me else []
            if len(vs): st=max(1,len(vs)//400); pts+=[o.matrix_world@vs[i].co for i in range(0,len(vs),st)]+[o.matrix_world@Vector(q) for q in (e.bound_box if o.type=='MESH' else [])]
            e.to_mesh_clear()
    lo=Vector([min(p[i] for p in pts) for i in range(3)]); hi=Vector([max(p[i] for p in pts) for i in range(3)]); c=Vector(aim) if aim else (lo+hi)/2; R=max((p-c).length for p in pts)
    cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co; cam.lens=lens; cam.clip_end=500
    co.rotation_euler=(rad(90-pitch),0,rad(yaw)); rt=co.rotation_euler.to_matrix(); r,u,f=rt@Vector((1,0,0)),rt@Vector((0,1,0)),rt@Vector((0,0,-1)); tx=18/lens*fill; ty=tx*h/w
    if dist: co.location=c-f*dist
    else:
        for _ in range(9):
            d=max(max(abs((p-c).dot(r))/tx,abs((p-c).dot(u))/ty)-(p-c).dot(f) for p in pts); co.location=c-f*d
            xs=[(p-co.location).dot(r)/(p-co.location).dot(f) for p in pts]; ys=[(p-co.location).dot(u)/(p-co.location).dot(f) for p in pts]; c=c+r*(max(xs)+min(xs))/2*d+u*(max(ys)+min(ys))/2*d
    if floor:
        g=bpy.data.meshes.new('f'); z=lo.z-.001; n=40; back=hi.y+R*1.6; v=[];q=[]
        prof=[(-60,z),(back,z)]+[(back+R*1.5*sin(rad(a)),z+R*1.5*(1-cos(rad(a)))) for a in range(6,91,6)]+[(back+R*1.5,z+60)]
        for y,zz in prof: v+=[(-90,y,zz),(90,y,zz)]
        g.from_pydata(v,[],[(2*i,2*i+1,2*i+3,2*i+2) for i in range(len(prof)-1)]); o=bpy.data.objects.new('f',g); s.collection.objects.link(o); g.polygons.foreach_set('use_smooth',[True]*len(g.polygons))
        o.matrix_world=Matrix.Translation((c.x,c.y,0))@Matrix.Rotation(rad(yaw),4,'Z')@Matrix.Translation((-c.x,-c.y,0)); m=M('cloth0:'+(BGO if OYUN else BG).get(tier,'#cfcabc') if not isinstance(tier,str) else tier); g.materials.append(m)
    wd=bpy.data.worlds.new('w'); s.world=wd; wd.use_nodes=True; t=wd.node_tree; bg=next(n for n in t.nodes if n.type=='BACKGROUND'); tc=t.nodes.new('ShaderNodeTexCoord'); sp=t.nodes.new('ShaderNodeSeparateXYZ'); rp=t.nodes.new('ShaderNodeValToRGB'); t.links.new(tc.outputs['Generated'],sp.inputs[0]); t.links.new(sp.outputs[2],rp.inputs[0]); t.links.new(rp.outputs[0],bg.inputs[0]); rp.color_ramp.elements[0].color=(.16,.13,.13,1); rp.color_ramp.elements[1].color=(.75,.8,.95,1); bg.inputs[1].default_value=world
    if OYUN:
        rp.color_ramp.elements[0].color=(.42,.36,.36,1); rp.color_ramp.elements[1].color=(.72,.74,.84,1); bg.inputs[1].default_value=world*1.25
        l=bpy.data.lights.new('s','SUN'); l.energy=2.5*key; l.angle=rad(9); l.color=(1,.94,.85); o=bpy.data.objects.new('s',l); s.collection.objects.link(o); o.rotation_euler=(Vector((0,0,0))-(rt@Vector((-.75,0,0))+Vector((0,0,1.35))-Vector((f.x,f.y,0)).normalized()*.65)).to_track_quat('-Z','Y').to_euler()
    k=R*R*key*(.16 if OYUN else 1); A=lambda x,y,z:c+rt@Vector((x*R,0,0))+Vector((0,0,z*R))-Vector((f.x,f.y,0)).normalized()*y*R
    area(A(-2.2,1.8,2.8),c,R*1.6,230*k,(1,.93,.82)); area(A(2.6,.6,1.6),c,R*1.2,70*k,(.72,.82,1)); area(A(.6,-2.4,2.6),c,R*1.3,150*k,(1,.86,.7))
    s.render.engine='CYCLES'; s.cycles.samples=samples; s.cycles.use_denoising=True; s.cycles.max_bounces=8; gpu(s); s.render.film_transparent=not floor; s.render.resolution_x=w; s.render.resolution_y=h; s.view_settings.view_transform='Standard' if OYUN else 'AgX'; s.view_settings.exposure=(-.12 if OYUN else exp)
    if not OYUN: s.view_settings.look=look
    s.render.filepath=f'{OUT}/{name}.png'; bpy.ops.render.render(write_still=True)
IT={}
def item(tier=0,**kw):
    def d(f): IT[f.__name__.lstrip('_')]=(f,tier,kw); return f
    return d
def main():
    a=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for n in a or list(IT):
        f,t,kw=IT[n]
        try: reset(); kw2=dict(kw); f(); shot(n,tier=t,**kw2)
        except Exception as e:
            import traceback; traceback.print_exc(); print('HATA',n,repr(e))
    print('BITTI',len(a or IT))
