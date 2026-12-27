import random,math,subprocess
from PIL import Image,ImageFilter,ImageChops,ImageDraw
random.seed(11); rnd=random.random; ch=random.choice; U=random.uniform
W,H=2560,1408; CX,CY,F=1290,400,1100
K='#070812'
def h2(c): return tuple(int(c[i:i+2],16) for i in (1,3,5))
def mix(a,b,t):
    a,b=h2(a),h2(b); t=max(0,min(1,t)); return '#%02x%02x%02x'%tuple(round(x+(y-x)*t) for x,y in zip(a,b))
def fogc(y):
    s=[(0,'#4a3a8c'),(260,'#7a70c8'),(430,'#7fa6e0'),(700,'#3d58a6'),(1000,'#232e70'),(1408,'#141845')]
    y=max(0,min(1407,y))
    for (a,c),(b,d) in zip(s,s[1:]):
        if y<=b: return mix(c,d,(y-a)/(b-a))
fog=lambda z:1-math.exp(-max(0,z-12)/88)
P=lambda x,y,z:(CX+F*x/z,CY-F*y/z)
MX,MY=440,220
LAY=[]   # (名稱, 種類, 參數, svg, glow)
items=[]   # (depth, svg, glow svg)
class G:
    def __init__(s,z): s.z=z; s.b=[]; s.g=[]
    def poly(s,pts,c,o=1,line=0,lc=K,f=True,z=None):
        q=[P(*p) for p in pts]; zz=z or sum(p[2] for p in pts)/len(pts)
        if all(p[0]<-MX for p in q) or all(p[0]>W+MX for p in q) or all(p[1]<-MY for p in q) or all(p[1]>H+MY for p in q): return
        ym=sum(max(0,min(H,p[1])) for p in q)/len(q); fc=fogc(ym); t=fog(zz)
        if f: c=mix(c,fc,t)
        st=f' stroke="{mix(lc,fc,t)}" stroke-width="{line*10/zz:.2f}" stroke-linejoin="round"' if line else ''
        s.b.append(f'<polygon points="{" ".join(f"{a:.1f},{b:.1f}" for a,b in q)}" fill="{c}" fill-opacity="{o}"{st}/>')
        if o==1: s.g.append(f'<polygon points="{" ".join(f"{a:.1f},{b:.1f}" for a,b in q)}" fill="#000"/>')
    def glow(s,pts,c,o=1):
        q=[P(*p) for p in pts]; zz=sum(p[2] for p in pts)/len(pts)
        d=f'<polygon points="{" ".join(f"{a:.1f},{b:.1f}" for a,b in q)}" fill="{mix(c,fogc(q[0][1]),fog(zz)*.55)}" fill-opacity="{o}"/>'
        s.b.append(d); s.g.append(d)
    def raw(s,x,glow=False,occ=''):
        s.b.append(x)
        if occ: s.g.append(occ)
        if glow: s.g.append(x)
    def done(s): items.append((s.z,''.join(s.b),''.join(s.g)))
NEON=['#2fd8ff','#c79bff','#2fd8ff','#ff9a3c','#ff5fb0']
def face(g,m,wu,y0,y1,cu,cv,pal,lit,hot=.1):
    """m(u,y,out)->3D 牆面；cu,cv 模組大小"""
    base,hi,sh,ln=pal
    g.poly([m(0,y0,0),m(wu,y0,0),m(wu,y1,0),m(0,y1,0)],base,line=5)
    nu=max(1,round(wu/cu)); cu=wu/nu; nv=int((y1-y0)/cv)
    q=lambda a,b,c,d,o=0:[m(a,b,o),m(c,b,o),m(c,d,o),m(a,d,o)]
    kind=[ch('wwwsvbp') for _ in range(nu)]
    for i in range(nu):
        if rnd()<.35: g.poly(q(i*cu,y0,(i+1)*cu,y1),ch([hi,sh]),.45)
    for j in range(nv):
        v=y1-(j+1)*cv; yy=P(*m(0,v,0))[1]
        if yy<-MY-60 or yy>H+MY+60: continue
        if j%4==0:       # 樓層腰線
            g.poly(q(0,v+cv*.86,wu,v+cv*1.04,.05),hi,line=2.2); g.poly(q(0,v+cv*.80,wu,v+cv*.86,.0),K,.55)
            if rnd()<.3: g.glow(q(0,v+cv*.90,wu*U(.3,1),v+cv*.94,.06),ch(NEON[:2]),.9)
        for i in range(nu):
            a,b=i*cu,(i+1)*cu; k=kind[i] if rnd()<.8 else ch('wsvb'); x=lambda t:a+(b-a)*t; y=lambda t:v+cv*t
            if k=='w':
                on=rnd()<lit; c=ch(['#ffd59a','#9fe9ff','#d9c2ff','#7be8ff']) if on else ch([sh,mix(sh,'#3f6fb0',.35)])
                g.poly(q(x(.16),y(.16),x(.84),y(.74)),K,.9)
                (g.glow if on else g.poly)(q(x(.22),y(.21),x(.78),y(.69)),c)
                if on: g.poly(q(x(.22),y(.21),x(.78),y(U(.3,.5))),mix(c,'#3a3f7a',.65),.8)
                else: g.poly([m(x(.3),y(.21),0),m(x(.45),y(.21),0),m(x(.7),y(.69),0),m(x(.55),y(.69),0)],mix(hi,'#8fc0ee',.3),.35)
                g.poly(q(x(.48),y(.21),x(.52),y(.69)),K); g.poly(q(x(.12),y(.1),x(.88),y(.17),.05),hi)
            elif k=='s':
                g.poly(q(x(.12),y(.14),x(.88),y(.78)),sh,line=1.6)
                for t in (.25,.38,.51,.64): g.poly(q(x(.16),y(t),x(.84),y(t+.045)),hi,.8)
            elif k=='v' :
                g.poly(q(x(.14),y(.12),x(.86),y(.76),.18),hi,line=2.2); g.poly(q(x(.14),y(.02),x(.86),y(.12),.08),K,.6)
                g.poly(q(x(.24),y(.22),x(.62),y(.66),.19),K,.85)
                for t in (.3,.42,.54): g.poly(q(x(.26),y(t),x(.6),y(t+.04),.2),hi)
                if rnd()<.5: g.glow(q(x(.7),y(.54),x(.77),y(.62),.2),ch(['#2fd8ff','#ff9a3c','#ff4a5a']))
            elif k=='b':
                g.poly(q(x(.05),y(.3),x(.95),y(.8)),mix(sh,K,.4)); 
                if rnd()<lit*1.3: g.glow(q(x(.3),y(.3),x(.7),y(.72)),'#ffb870',.85)
                g.poly(q(x(0),y(.06),x(1),y(.16),.3),hi,line=2)
                for t in (.05,.27,.5,.73,.95): g.poly(q(x(t-.015),y(.16),x(t+.015),y(.42),.3),ln)
                g.poly(q(x(0),y(.41),x(1),y(.46),.3),hi,line=1)
            elif k=='p':
                for t,wid in ((.25,.12),(.5,.16),(.76,.09)):
                    g.poly(q(x(t),v,x(t+wid),v+cv,.1),sh,line=1.6); g.poly(q(x(t+wid*.55),v,x(t+wid*.85),v+cv,.1),hi)
                    if j%2==0: g.poly(q(x(t-.03),y(.4),x(t+wid+.03),y(.55),.12),hi,line=1.6)
def mega(g,m,wu,y0,y1,cu,cv,pal,lit):
    base,hi,sh,ln=pal; q=lambda a,b,c,d,o=0:[m(a,b,o),m(c,b,o),m(c,d,o),m(a,d,o)]
    def box(a,b,c,d,o,c1=base,c2=hi,c3=sh,l=3):
        g.poly([m(a,b,0),m(c,b,0),m(c,b,o),m(a,b,o)],c3,line=l); g.poly([m(a,d,0),m(c,d,0),m(c,d,o),m(a,d,o)],c2,line=l)
        g.poly([m(a,b,0),m(a,d,0),m(a,d,o),m(a,b,o)],c3,line=l); g.poly([m(c,b,0),m(c,d,0),m(c,d,o),m(c,b,o)],c3,line=l); g.poly(q(a,b,c,d,o),c1,line=l)
    g.poly(q(0,y0,wu,y1),base,line=5); y=y1; last=''; ac=ch(NEON[:3])
    while y>y0:
        hz=cv*ch([3,4,5,7]); v=max(y0,y-hz); yy0,yy1=P(*m(0,y,0))[1],P(*m(0,v,0))[1]
        if yy1<-MY-60 or yy0>H+MY+60: y=v; continue
        k=ch([t for t in ('strip','ribs','plate','pipe','pod','grid','strip') if t!=last]); last=k; a=cv*.45; T,B=y-a,v+cv*.12
        if k=='grid': face(g,lambda u,yv,o:m(u,yv,o),wu,v,y-a,cu*.8,cv*.85,pal,lit)
        elif k=='strip':
            n=max(2,int((T-B)/(cv*.95)))
            for j in range(n):
                p=B+(T-B)*j/n; e=B+(T-B)*(j+.62)/n; g.poly(q(0,p,wu,e),K); g.poly(q(0,p+(e-p)*.1,wu,e-(e-p)*.1),mix(sh,'#3f6fb0',.3)); u=0
                while u<wu:
                    w=cu*U(.5,2.4)
                    if rnd()<lit*1.9: g.glow(q(u,p+(e-p)*.14,min(wu,u+w),e-(e-p)*.14),ch(['#ffd59a','#9fe9ff','#c9b2ff','#5fc8f0']),U(.55,1))
                    g.poly(q(min(wu,u+w),p,min(wu,u+w+cu*.07),e),K); u+=w
                g.poly(q(0,e,wu,e+(T-B)*.1/n,.1),hi)
        elif k=='ribs':
            g.poly(q(0,B,wu,T),sh); n=max(3,int(wu/(cu*.8)))
            for j in range(n):
                u=wu*(j+.2)/n; w=wu*.42/n; box(u,B,u+w,T,.35*cu,l=2)
                if j%3==1: g.glow(q(u+w*1.5,B,u+w*1.75,T),ac,.9)
        elif k=='plate':
            u=0
            while u<wu-cu*.3:
                w=min(cu*ch([1.5,2,3]),wu-u); g.poly([m(u,B,.08),m(u+w-cu*.3,B,.08),m(u+w,B+cu*.3,.08),m(u+w,T,.08),m(u+cu*.3,T,.08),m(u,T-cu*.3,.08)],ch([base,hi,mix(base,hi,.5)]),line=3.5)
                if rnd()<.55:
                    for t in (.2,.32,.44,.56): g.poly(q(u+w*.2,B+(T-B)*t,u+w*.7,B+(T-B)*(t+.05),.09),K,.8)
                elif rnd()<.6: g.glow(q(u+w*.25,B+(T-B)*.7,u+w*.75,B+(T-B)*.76,.09),ch([ac,'#ff9a3c']))
                u+=w
        elif k=='pipe':
            g.poly(q(0,B,wu,T),sh); n=3
            for j in range(n):
                p=B+(T-B)*(j+.12)/n; e=B+(T-B)*(j+.8)/n; g.poly(q(0,p,wu,e,.2),base,line=3); g.poly(q(0,p+(e-p)*.6,wu,p+(e-p)*.86,.2),hi); g.poly(q(0,p,wu,p+(e-p)*.25,.2),sh)
                u=U(.2,1.5)*cu
                while u<wu: g.poly(q(u,p-(e-p)*.1,min(wu,u+cu*.25),e+(e-p)*.1,.24),hi,line=2.5); u+=cu*U(2,4)
        elif k=='pod':
            g.poly(q(0,B,wu,T),sh); u=cu*U(.1,.6)
            while u<wu-cu*1.2:
                w=min(cu*ch([1.6,2.2]),wu-u-.1*cu); p=B+(T-B)*U(.02,.25); e=T-(T-B)*U(.02,.2); o=cu*U(.5,.9); box(u,p,u+w,e,o,l=3)
                f=(g.glow if rnd()<.6 else g.poly); g.poly(q(u+w*.1,p+(e-p)*.3,u+w*.9,e-(e-p)*.18,o),K); f(q(u+w*.14,p+(e-p)*.34,u+w*.86,e-(e-p)*.22,o),ch(['#ffb870','#7be8ff','#c9b2ff']))
                g.poly(q(u+w*.14,p+(e-p)*.34,u+w*.86,p+(e-p)*.5,o),mix(sh,K,.3),.75)
                for t in (.38,.62): g.poly(q(u+w*t,p+(e-p)*.3,u+w*(t+.03),e-(e-p)*.18,o),K)
                g.glow(q(u,p,u+w,p+(e-p)*.05,o),ac); u+=w+cu*U(.3,.9)
        box(0,y-a,wu,y,.28*cu,hi,mix(hi,ln,.6),K,3.5)
        if rnd()<.4: g.glow(q(0,y-a*.66,wu*U(.4,1),y-a*.4,.29*cu),ac)
        y=v
def bld(side,xi,z0,z1,top,xo,cu,cv,pal,pals,lit=.2,bot=-60):
    """side=-1 左 /1 右；內牆 x=side*xi，z0..z1"""
    g=G(z0); s=side; bot=max(bot,-(H-CY+MY+60)*z1/F)
    f1=mega
    f1(g,lambda u,y,o:(s*(xi-o),y,z1-u*(z1-z0)/(z1-z0)),z1-z0,bot,top,cu,cv,pals,lit)
    w=g; g=G(z0)
    f1(g,lambda u,y,o:(s*(xi+u),y,z0-o),xo-xi,bot,top,cu,cv,pal,lit*.8)
    # 屋頂輪廓
    if P(0,top,z0)[1]>-40:
        for t in range(4):
            a=xi+U(.05,.8)*(xo-xi); ww=U(.05,.18)*(xo-xi); hh=U(.4,1.6)*cv
            g.poly([(s*a,top,z0),(s*(a+ww),top,z0),(s*(a+ww),top+hh,z0),(s*a,top+hh,z0)],pal[0],line=4)
        a=xi+U(.2,.6)*(xo-xi); g.poly([(s*a,top,z0),(s*a+cv*.08,top,z0),(s*a+cv*.03,top+cv*5,z0)],K)
        g.glow([(s*a-cv*.1,top+cv*5,z0),(s*a+cv*.16,top+cv*5,z0),(s*a+cv*.16,top+cv*5.25,z0),(s*a-cv*.1,top+cv*5.25,z0)],'#ff4a5a')
    # 朝霧縫的亮邊
    e=.0035*z0; g.glow([(s*xi,bot,z0),(s*(xi+e),bot,z0),(s*(xi+e),top,z0),(s*xi,top,z0)],'#8fd6ff',.6)
    return w,g,s*xi,z0
DK=('#262a52','#3b4177','#171a38','#4a528c'); DV=('#2f2852','#4a3f7c','#1b1735','#5a4d92'); DT=('#1f3352','#33547a','#121f38','#416890')
SB=('#34508c','#5279b8','#1f3164','#5f8cc8'); SV=('#4a4390','#7067c0','#2b2760','#7f78cc')
def deck(pts,y,w,th,c=('#3a4076','#5a63a4','#20244a'),lamp='#2fd8ff',piers=0):
    """沿 (x,z) 曲線的高架路"""
    for i,((x0,z0),(x1,z1)) in enumerate(zip(pts,pts[1:])):
        dx,dz=x1-x0,z1-z0; l=math.hypot(dx,dz); nx,nz=-dz/l*w/2,dx/l*w/2
        g=G((z0+z1)/2-.5); A,B=(x0+nx,z0+nz),(x1+nx,z1+nz); C,D=(x1-nx,z1-nz),(x0-nx,z0-nz); yb=y-th
        g.poly([(a,yb,b) for a,b in (A,B,C,D)],c[2]); g.poly([(a,y,b) for a,b in (A,B,C,D)],c[0]) if y<0 else None
        N=(A,B) if A[1]+B[1]<C[1]+D[1] else (D,C)
        (a,za),(b,zb)=N
        g.poly([(a,yb,za),(b,yb,zb),(b,y+th*.5,zb),(a,y+th*.5,za)],c[0],line=0)
        g.poly([(a,y+th*.32,za),(b,y+th*.32,zb),(b,y+th*.5,zb),(a,y+th*.5,za)],c[1])
        g.poly([(a,yb,za),(b,yb,zb),(b,yb+th*.25,zb),(a,yb+th*.25,za)],c[2])
        g.glow([(a,y-th*.12,za),(b,y-th*.12,zb),(b,y+th*.03,zb),(a,y+th*.03,za)],lamp)
        for yy in (yb,y+th*.5):
            (p,q),(r,s)=P(a,yy,za),P(b,yy,zb); zz=(za+zb)/2
            g.raw(f'<line x1="{p:.1f}" y1="{q:.1f}" x2="{r:.1f}" y2="{s:.1f}" stroke="{mix(K,fogc(q),fog(zz))}" stroke-width="{55/zz:.1f}"/>')
        if piers and i%piers==0:
            wp=w*.16; g.poly([(x0-wp,-70,z0),(x0+wp,-70,z0),(x0+wp,yb,z0),(x0-wp,yb,z0)],c[0],line=3); g.poly([(x0+wp*.3,-70,z0),(x0+wp,-70,z0),(x0+wp,yb,z0),(x0+wp*.3,yb,z0)],c[2])
        if y<0:  # 車流
            for off,col in ((-.24,'#ffd9a0'),(.24,'#ff6a7a')):
                ox,oz=-dz/l*w*off,dx/l*w*off; e=.03*w
                if rnd()<.8: g.glow([(x0+ox-e,y,z0+oz-e),(x1+ox-e,y,z1+oz-e),(x1+ox+e,y,z1+oz+e),(x0+ox+e,y,z0+oz+e)],col,.9)
        g.done()
def emit(n,kind,par,gs):
    LAY.append((n,kind,par,''.join(''.join(g.b) for g in gs),''.join(''.join(g.g) for g in gs)))
def B(n,*a):
    w,g,X,z=bld(*a); emit(n+'_w','W',X,[w]); emit(n+'_f','T',z,[g])
def road(n,kind,par,*a,**k):
    items.clear(); deck(*a,**k); items.sort(key=lambda i:-i[0]); LAY.append((n,kind,par,''.join(i[1] for i in items),''.join(i[2] for i in items)))
def grab(n,z,f):
    items.clear(); f(); LAY.append((n,'T',z,''.join(i[1] for i in items),''.join(i[2] for i in items)))
def mist(o): LAY.append(('mist','S',0,f'<ellipse cx="{CX}" cy="560" rx="1250" ry="350" fill="url(#mist)" opacity="{o}"/>',''))
def core():
    """被入侵的核心塔（地標）"""
    g=G(130); z=130; x=0
    q=lambda a,b,c,d:[(x+a,b,z),(x+c,b,z),(x+c,d,z),(x+a,d,z)]
    L=dict(z=62)
    for w,b,t in ((11,-70,12),(8.6,12,21),(6.2,21,30),(3.6,30,36)):
        g.poly(q(-w,b,w,t),'#2a2560',line=30,**L); g.poly(q(-w,b,-w*.45,t),'#4d48a0',**L); g.poly(q(w*.55,b,w,t),'#1b1745',**L)
        for yy in range(int(b),int(t),3):
            if yy>-40: g.poly(q(-w,yy,w,yy+.35),'#15123a',.8,**L)
            for k in range(6):
                if rnd()<.4 and yy>-40: xx=U(-w*.95,w*.85); g.glow([(xx,yy+1,z),(xx+.6,yy+1,z),(xx+.6,yy+1.7,z),(xx,yy+1.7,z)],ch(['#9fe9ff','#ffd59a']),.8)
        g.poly(q(-w*1.08,t-.9,w*1.08,t),'#6a64c4',line=16,**L)
    X,Y=P(0,0,z)[0],0; top=P(0,36,z)[1]
    g.raw(f'<rect x="{X-13}" y="{top}" width="26" height="1000" fill="#ff5a8a"/><rect x="{X-5}" y="{top}" width="10" height="1000" fill="#ffe3ea"/>',True)
    g.raw(f'<path d="M{X-9} {top} L{X} {top-78} L{X+9} {top}Z" fill="#2a2560" stroke="{K}" stroke-width="3"/>')
    for yy,r,o,c in ((P(0,16,z)[1],158,1,'#ff5a8a'),(P(0,24,z)[1],112,1,'#ff9a3c')):
        for a0 in (12,132,252):   # 斷裂的環
            pts=[(X+r*math.cos(math.radians(a)),yy+r*.2*math.sin(math.radians(a))-(r*.12*math.cos(math.radians(a)))) for a in range(a0,a0+98,4)]
            if a0==132 or True:
                front=[p for p in pts]
                d='M'+' L'.join(f'{u:.1f} {v:.1f}' for u,v in front)
                g.raw(f'<path d="{d}" fill="none" stroke="{K}" stroke-width="13"/>'); g.raw(f'<path d="{d}" fill="none" stroke="{c}" stroke-width="7"/>',True)
    g.done()
    g=G(128)          # 塔側碎成數據方塊
    for i in range(70):
        a=rnd()**1.6; xx=X+58+a*210; yy=top+40+U(-60,170)*(.4+a)-a*70; s=U(4,17)*(1.15-a)
        c=ch(['#4d48a0','#2a2560','#ff5a8a','#8a84e0']); g.raw(f'<rect x="{xx:.1f}" y="{yy:.1f}" width="{s:.1f}" height="{s:.1f}" fill="{c}" stroke="{K}" stroke-width="1.6"/>',c=='#ff5a8a')
    g.done()
def car(x,y,s,d=1,c=('#5b6aa8','#8fa2dc','#2c3566'),dep=20):
    g=G(dep); t=f'translate({x} {y}) scale({s*d} {s})'
    b=f'''<g transform="{t}" stroke="{K}" stroke-width="5" stroke-linejoin="round">
    <path d="M-110 8 L-92 -10 L-40 -18 L-8 -32 L38 -31 L72 -14 L128 0 L132 8 L104 20 L-84 20Z" fill="{c[0]}"/>
    <path d="M-92 -10 L-40 -18 L72 -14 L128 0 L-104 1Z" fill="{c[1]}" stroke="none"/><path d="M-30 -18 L-6 -28 L36 -27 L62 -14Z" fill="#6fd0f4" stroke-width="3"/><path d="M10 -28 L22 -28 L30 -15 L16 -15Z" fill="{c[2]}" stroke="none"/>
    <path d="M-104 8 L130 8 L104 20 L-84 20Z" fill="{c[2]}" stroke-width="3"/><path d="M-110 6 L-126 -26 L-104 -26 L-80 -8Z" fill="{c[2]}" stroke-width="4"/><path d="M-70 20 L-60 30 L-20 30 L-10 20Z M44 20 L52 29 L82 29 L92 20Z" fill="{c[2]}" stroke-width="3"/></g>'''
    g.raw(b); g.raw(f'<g transform="{t}"><rect x="-58" y="30" width="36" height="5" fill="#7be8ff"/><rect x="54" y="29" width="26" height="5" fill="#7be8ff"/><rect x="-113" y="1" width="8" height="6" fill="#ff4a6a"/><rect x="122" y="1" width="9" height="5" fill="#fff0c0"/><path d="M-114 4 L-330 1 L-330 8Z" fill="#ff5a8a" opacity=".6"/></g>',True); g.done()
def sign(X,Y,w,h,c,kind,dep,txt=''):
    """只有少數大招牌；w,h 為畫面像素"""
    g=G(dep); g.raw(f'<rect x="{X-9}" y="{Y-9}" width="{w+18}" height="{h+18}" fill="#1c1f42" stroke="{K}" stroke-width="7"/><rect x="{X-9}" y="{Y-9}" width="5" height="{h+18}" fill="#5a63a4"/>')
    g.raw(f'<rect x="{X}" y="{Y}" width="{w}" height="{h}" fill="{mix(c,"#141433",.72)}"/>')
    if txt:
        n=len(txt); fs=min(w*.78,h/n*.86)
        for i,t in enumerate(txt): g.raw(f'<text x="{X+w/2}" y="{Y+h*(i+.5)/n+fs*.36}" font-family="Noto Sans CJK TC" font-weight="900" font-size="{fs}" text-anchor="middle" fill="{c}">{t}</text>',True)
    else:
        for i in range(int(h/22)):
            l=U(.2,.8)*w; g.raw(f'<rect x="{X+w*.1}" y="{Y+10+i*22}" width="{l:.0f}" height="8" fill="{c}" opacity="{U(.35,1):.2f}"/>',True)
    for yy in range(int(Y),int(Y+h),7): g.raw(f'<rect x="{X}" y="{yy}" width="{w}" height="2" fill="{K}" opacity=".28"/>')
    g.done()
def holo(x,y,r):
    """投影在樓角的全像地球"""
    g=G(13); c='#2fd8ff'; o=f'<path d="M{x-r*.5} {y+r*1.75} L{x-r} {y} A{r} {r} 0 0 1 {x+r} {y} L{x+r*.5} {y+r*1.75}Z" fill="{c}" opacity=".10"/>'
    g.raw(o); b=f'<circle cx="{x}" cy="{y}" r="{r}"/>'
    for t in (.3,.72): b+=f'<ellipse cx="{x}" cy="{y}" rx="{r*t}" ry="{r}"/>'
    for t in (-.6,0,.6): b+=f'<ellipse cx="{x}" cy="{y+r*t}" rx="{r*math.sqrt(1-t*t)}" ry="{r*.13}"/>'
    g.raw(f'<g fill="none" stroke="{c}" stroke-width="3" opacity=".85">{b}</g><ellipse cx="{x}" cy="{y}" rx="{r*1.4}" ry="{r*.3}" fill="none" stroke="#ff9a3c" stroke-width="5" stroke-dasharray="90 26" transform="rotate(-14 {x} {y})"/>',True)
    g.raw(f'<path d="M{x-r*.7} {y+r*1.75} h{r*1.4} l-12 26 h{-r*1.4+24}Z" fill="#3b4177" stroke="{K}" stroke-width="6"/><rect x="{x-r*.5}" y="{y+r*1.75}" width="{r}" height="6" fill="{c}"/>'); g.done()
def svg(body,defs=''): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}"><defs>{defs}</defs>{body}</svg>'
def png(n,s):
    open(n+'.svg','w').write(s); subprocess.run(['rsvg-convert','--unlimited',n+'.svg','-o',n+'.png'],check=True); return Image.open(n+'.png').convert('RGBA')
def bloom(img,gl,rs=((8,.7),(36,.65))):
    base=img.convert('RGB'); bg=Image.new('RGB',gl.size); bg.paste(gl,mask=gl.split()[3])
    q=bg.resize((W//4,H//4),Image.BILINEAR)
    for r,o in rs: base=ImageChops.screen(base,q.filter(ImageFilter.GaussianBlur(r/4)).resize((W,H),Image.BICUBIC).point(lambda v:int(v*o)))
    return base
def sky():
    s=''.join(f'<stop offset="{y/H:.3f}" stop-color="{c}"/>' for y,c in ((0,'#2a1c5c'),(150,'#5b3f9c'),(300,'#a56cc4'),(400,'#f0a07c'),(470,'#8fc0ee'),(720,'#4a6cb8'),(1050,'#27347a'),(H,'#141848')))
    b=f'<rect width="{W}" height="{H}" fill="url(#s)"/><circle cx="1475" cy="150" r="128" fill="#ffe9f4"/><circle cx="1440" cy="120" r="24" fill="#e9c3de"/><circle cx="1510" cy="190" r="34" fill="#e9c3de"/><circle cx="1530" cy="105" r="13" fill="#e9c3de"/>'
    for i in range(60): b+=f'<circle cx="{U(700,1900):.0f}" cy="{U(0,200):.0f}" r="{ch([1.3,2,2.6])}" fill="#fff" opacity="{U(.3,1):.2f}"/>'
    for x,y,w in ((960,235,420),(1400,262,520),(1120,120,300),(1560,60,260)):
        b+=f'<path d="M{x} {y} q{w*.1} -26 {w*.24} -14 q{w*.1} -34 {w*.28} -10 q{w*.14} -20 {w*.24} 6 q{w*.12} -8 {w*.24} 18Z" fill="#7b55b4"/><path d="M{x+w*.1} {y} q{w*.12} -14 {w*.3} -4 q{w*.2} -12 {w*.45} 4Z" fill="#c987cf"/>'
    return b,f'<linearGradient id="s" x1="0" y1="0" x2="0" y2="1">{s}</linearGradient>'

arc=lambda x0,x1,z0,z1,n=16,b=0:[(x0+(x1-x0)*t+b*math.sin(math.pi*t),z0+(z1-z0)*t) for t in [i/n for i in range(n+1)]]
def build():
    far=[]
    for z,xi,n in ((165,27,7),(120,21,6),(88,18,5)):
        gs=[]
        for s in (-1,1):
            x=xi*U(.9,1.25)
            for i in range(n):
                w=U(8,16)*z/110; top=U(.08,.24)*z if i==0 else U(.14,.42)*z
                a=bld(s,x,z*U(.97,1.03),z*1.18,top,x+w,z/22,z/34,ch([DK,DV]),SB,.3); gs+=[a[0],a[1]]
                if rnd()<.7: a=bld(s,x+w*.25,z*.97,z*1.1,top+U(.05,.1)*z,x+w*.8,z/26,z/36,ch([DK,DV]),SB,.3); gs+=[a[0],a[1]]
                x+=w*U(.9,1.15)
        far.append((z,gs))
    emit('far165','T',165,far[0][1]); grab('core',130,core); emit('far120','T',120,far[1][1])
    road('r88','T',88,arc(-56,58,96,80,22),9.5,6,1.5,piers=6); mist(.5); emit('far88','T',88,far[2][1])
    rows=[((-1,15.5,56,72,11,36,DV,SV,(3,20)),(1,17,60,78,8,38,DK,SB,(4,17))),((-1,14.2,38,50,5.2,34,DK,SB,(3.4,11.5)),(1,13.4,42,55,10.5,34,DV,SV,(-1.6,15.5))),((-1,12.2,25,33,2.6,30,DT,SB,(2.4,9.2)),(1,12.6,27,36,5.2,30,DK,SV,(2.8,12)))]
    for k,row in enumerate(rows):
        for s,xi,z0,z1,top,xo,p,ps,up in row:
            B(f'm{k}{"L" if s<0 else "R"}up',s,xi+up[0],z0+.4,z1-1,up[1],xo,z0/15,z0/24,p,ps,.24); B(f'm{k}{"L" if s<0 else "R"}',s,xi,z0,z1,top,xo,z0/15,z0/24,p,ps,.24)
        if k==0: road('r55','T',55,arc(19,-17.5,59,52,16),4.2,4.6,1.1,lamp='#ff9a3c',piers=6); mist(.36)
        if k==1: road('r42','T',42,arc(16,-16,46,40,14),-13,5,1.1,lamp='#2fd8ff',piers=5)
    road('r22','T',22.5,arc(-14,14,24,22,10),-13,2.6,.6,lamp='#ff9a3c'); mist(.26)
    road('main','G',-7.6,arc(4.2,8,5.2,125,62,-13),-7.6,4.2,.9,lamp='#c79bff')
    road('r33','T',33.5,arc(-12.6,13,31,36,12),-4.6,3.4,.8)
    B('nLup',-1,11.9,14.9,20,9,26,1.05,.62,DK,SB,.2); B('nL',-1,10.6,14.5,21,1.1,26,1.05,.62,DV,SV,.2)
    B('nRup',1,11.6,15.6,20,9,27,1.1,.66,DV,SV,.2); B('nR',1,10.4,15.2,22.5,3.1,27,1.1,.66,DT,SB,.2)
    grab('signL',14.5,lambda:(sign(300,40,104,270,'#ff9a3c','t',14,'入侵中'),holo(575,250,96))); grab('signR',15.2,lambda:sign(2290,190,64,190,'#2fd8ff','b',15))
DEFS='<radialGradient id="mist"><stop offset="0" stop-color="#b8dcff" stop-opacity=".62"/><stop offset="1" stop-color="#7fa8f0" stop-opacity="0"/></radialGradient>'
def wsvg(body,d='',mx=None,my=None):
    mx=MX if mx is None else mx; my=MY if my is None else my
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{-mx} {-my} {W+2*mx} {H+2*my}" width="{W+2*mx}" height="{H+2*my}"><defs>{DEFS}{d}</defs>{body}</svg>'
def bake(a,g,rs=((8,.75),(30,.6))):
    """把光暈烘進有透明度的圖層。"""
    import numpy as np
    w,h=a.size; rgb=Image.new('RGB',(w,h)); rgb.paste(g,mask=g.split()[3]); q=rgb.resize((w//4,h//4),Image.BILINEAR); acc=None
    for r,o in rs:
        x=np.asarray(q.filter(ImageFilter.GaussianBlur(r/4)).resize((w,h),Image.BILINEAR)).astype('f4')*o; acc=x if acc is None else acc+x
    acc=np.clip(acc,0,255); m=acc.max(2); c=acc/np.maximum(m,1)[...,None]*255; return Image.alpha_composite(a,Image.fromarray(np.dstack([c,m]).astype('u1')))
def xf(kind,par,dx,dy):
    """鏡頭在城市裡移動 (dx,dy) 時的仿射矩陣 a,b,c,d,e,f：x'=ax+cy+e，y'=bx+dy+f。"""
    if kind=='T': k=F/par; return 1,0,0,1,-k*dx,k*dy
    if kind=='W': return 1-dx/par,dy/par,0,1,CX*dx/par,-CX*dy/par
    if kind=='G': return 1,0,dx/par,1-dy/par,-dx*CY/par,CY*dy/par
    return 1,0,0,1,0,0
def view(L,dx,dy):
    out=Image.new('RGBA',(W,H))
    for l in L:
        a,b,c,d,e,f=xf(l['k'],l['p'],dx,dy); im=l['im']; ox,oy=l['x'],l['y']; D_=a*d-b*c
        ia,ic,ib,id_=d/D_,-c/D_,-b/D_,a/D_
        out.alpha_composite(im.transform((W,H),Image.AFFINE,(ia,ic,-(ia*e+ic*f)-ox,ib,id_,-(ib*e+id_*f)-oy),Image.BILINEAR))
    return out
def make():
    import json,os
    build(); b,d=sky(); L=[]; os.makedirs('layers',exist_ok=True)
    s=png('t',wsvg(b.replace(f'<rect width="{W}" height="{H}"',f'<rect x="{-MX}" y="{-MY}" width="{W+2*MX}" height="{H+2*MY}"'),d)); L.append(dict(n='sky',k='S',p=0,im=s,x=-MX,y=-MY))
    for n,k,p,b,g in LAY:
        a=png('t',wsvg(b)); 
        if g: a=bake(a,png('t2',wsvg(g)))
        bb=a.split()[3].point(lambda v:255 if v>3 else 0).getbbox(); L.append(dict(n=n,k=k,p=p,im=a.crop(bb),x=bb[0]-MX,y=bb[1]-MY))
    return L
if __name__=='__main__':
    import json,time
    L=make(); js=[]
    for i,l in enumerate(L): f=f'layers/{i:02d}_{l["n"]}.png'; l['im'].save(f); js.append(dict(file=f[7:],kind=l['k'],par=l['p'],x=l['x'],y=l['y'],w=l['im'].width,h=l['im'].height))
    json.dump(js,open('layers/layers.json','w'),indent=0); print(len(L),'層',round(sum(j['w']*j['h'] for j in js)/1e6,1),'Mpx')
    fr=[view(L,*v).convert('RGB').resize((1280,704)) for v in ((-3.5,0),(0,0),(3.5,0),(0,1.2))]
    o=Image.new('RGB',(2560,1408)); [o.paste(f,(1280*(i%2),704*(i//2))) for i,f in enumerate(fr)]; o.save('views.png')
