"""第 4 關：太空中的主機，漂浮運算方塊與黑洞"""
import sys; sys.path.insert(0,'/home/claude/art'); from citykit import *
c=load({'#ffd9a0':'#8ff0ff','#ff6a7a':'#c08aff'}); random.seed(19); U=random.uniform; ch=random.choice; rnd=random.random; mix=c.mix; K=c.K; P=c.P; CX=c.CX
fog(c,[(0,'#141a4c'),(260,'#2c3c8c'),(430,'#4a62b8'),(700,'#26327c'),(1000,'#121848'),(1408,'#080a26')]); c.NEON=['#8ff0ff','#c08aff','#8ff0ff','#ffd08a','#c08aff']; c.fog=lambda z:(1-math.exp(-max(0,z-12)/120))
A=('#1c2858','#34488c','#101738','#4a62ac'); Bp=('#2a2260','#463c94','#181338','#5c50b0'); W1=('#30509a','#4c78c8','#1c3166','#6a98e0'); W2=('#4a3c9c','#6c5cc8','#2a2260','#8474dc')
def mono(g,m,wu,y0,y1,cu,cv,pal,lit):
    base,hi,sh,ln=pal; q=lambda a,b,d,e,o=0:[m(a,b,o),m(d,b,o),m(d,e,o),m(a,e,o)]; g.poly(q(0,y0,wu,y1),sh,line=6); h=y1-y0; e=min(wu,h)*.05
    g.poly(q(e,y0+e,wu-e,y1-e,.03),base,line=3); g.poly(q(e,y1-e*1.9,wu-e,y1-e,.04),hi); g.poly(q(e,y0+e,wu-e,y0+e*1.7,.04),K,.5); col=ch(['#8ff0ff','#c08aff'])
    n=max(1,round(h/(wu*.8))) if h>wu else 1; k=max(1,round(wu/(h*1.1))) if wu>h else 1; W_,H_=(wu-2*e)/k,(h-2*e)/n; r=min(W_,H_)*.33
    for i in range(k):
        for j in range(n):
            X,Y=e+W_*(i+.5),y0+e+H_*(j+.5); t=(i+j+int(rnd()*2))%3
            C=lambda R,o,a0=0,a1=math.tau,N=22:[m(X+R*math.cos(a0+(a1-a0)*z/N),Y+R*math.sin(a0+(a1-a0)*z/N),o) for z in range(N+1)]
            arc_=lambda R,w,a0,a1,o:C(R,o,a0,a1)+C(R-w,o,a0,a1)[::-1]
            if t==0:      # 量子環
                g.poly(C(r*1.15,.05),K,.75); g.poly(C(r*1.05,.06),hi,line=3); g.poly(C(r*.86,.07),sh); a=U(0,6); g.glow(arc_(r*.98,r*.09,a,a+4.4,.08),col); g.glow(arc_(r*.62,r*.08,-a,-a+3.6,.08),'#c08aff'); g.poly(C(r*.34,.08),base,line=3); g.glow(C(r*.2,.09,N=10),col)
            elif t==1:    # 電路紋
                for z in range(6):
                    y=Y-H_*.4+z*H_*.15; a=X-W_*.42; b=a+W_*U(.2,.5); w=min(W_,H_)*.018; y2=y+H_*.07*ch([-1,1]); d=X+W_*U(.2,.42); on=rnd()<.6; f=g.glow if on else g.poly; cc=col if on else ln
                    f(q(a,y-w,b,y+w,.05),cc); f(q(b-w,min(y,y2)-w,b+w,max(y,y2)+w,.05),cc); f(q(b,y2-w,d,y2+w,.05),cc); f(q(d-w*2.4,y2-w*2.4,d+w*2.4,y2+w*2.4,.06),cc)
            else:         # 刻痕石碑
                g.poly(q(X-W_*.4,Y-H_*.4,X+W_*.4,Y+H_*.4,.04),mix(base,hi,.35),line=3)
                for z in range(4): g.poly(q(X-W_*.32,Y-H_*(.26-z*.16),X+W_*U(-.1,.3),Y-H_*(.21-z*.16),.05),K,.7)
                g.glow(q(X-W_*.32,Y+H_*.3,X+W_*.32,Y+H_*.325,.05),col)
c.mega=mono
def sky():
    H,W=c.H,c.W; s=''.join(f'<stop offset="{y/H:.3f}" stop-color="{q}"/>' for y,q in ((0,'#0a0c2e'),(300,'#1c2468'),(520,'#24307c'),(900,'#10163e'),(H,'#05061a')))
    b=f'<rect x="{-c.MX}" y="{-c.MY}" width="{W+2*c.MX}" height="{H+2*c.MY}" fill="url(#s)"/>'
    for x,y,rx,ry,a,q in ((500,250,900,170,-18,'#7a3cc0'),(2000,330,900,190,14,'#2a6cc8'),(1290,900,1500,200,-6,'#4a2c9c'),(1700,80,600,110,-10,'#c04a9c')): b+=''.join(f'<ellipse cx="{x+k*60}" cy="{y+k*18}" rx="{rx*(1-k*.22)}" ry="{ry*(1-k*.25)}" fill="{mix(q,"#ffffff",k*.12)}" opacity=".16" transform="rotate({a} {x} {y})"/>' for k in range(4))
    for i in range(420): b+=f'<circle cx="{U(-440,3000):.0f}" cy="{U(-220,1628):.0f}" r="{ch([1.3,1.8,2.4,3.4])}" fill="{ch(["#fff","#bfe0ff","#e0c8ff"])}" opacity="{U(.3,1):.2f}"/>'
    return b,f'<linearGradient id="s" x1="0" y1="0" x2="0" y2="1">{s}</linearGradient>'
def hole():
    X,Y,R=CX,235,120; g=c.G(140); g.raw(f'<circle cx="{X}" cy="{Y}" r="{R*3.6}" fill="url(#cg)"/>')
    disk=lambda a0,a1,r,ky,w,q,gl=True:(lambda d:(g.raw(f'<path d="{d}" transform="rotate(-9 {X} {Y})" fill="none" stroke="{q}" stroke-width="{w}"/>',gl)))('M'+'L'.join(f'{X+r*math.cos(math.radians(t)):.0f} {Y+r*ky*math.sin(math.radians(t)):.0f}' for t in range(a0,a1+1,3)))
    for r,w,q in ((R*1.62,16,'#ff9a5a'),(R*1.42,20,'#ffd08a'),(R*1.22,18,'#fff0d0')): g.raw(f'<circle cx="{X}" cy="{Y}" r="{r:.0f}" fill="none" stroke="{q}" stroke-width="{w}"/>',True)
    for r,w,q in ((R*3.3,12,'#c05a9c'),(R*2.9,22,'#ff7a4a'),(R*2.45,26,'#ffb05a'),(R*2.02,24,'#ffe0a0')): disk(180,360,r,.2,w,q)
    g.raw(f'<circle cx="{X}" cy="{Y}" r="{R*1.1}" fill="#04040e" stroke="{K}" stroke-width="8"/>')
    for r,w,q in ((R*3.3,12,'#c05a9c'),(R*2.9,22,'#ff7a4a'),(R*2.45,26,'#ffb05a'),(R*2.02,24,'#ffe0a0'),(R*1.72,16,'#fff6e0')): disk(0,180,r,.2,w+8,K,False); disk(0,180,r,.2,w,q)
    for i in range(46):
        t=U(0,360); r=R*U(2.2,4.2); s=U(5,18); g.raw(f'<rect x="{X+r*math.cos(math.radians(t)):.0f}" y="{Y+r*.42*math.sin(math.radians(t)):.0f}" width="{s:.0f}" height="{s:.0f}" fill="{ch(["#6a98e0","#8474dc","#ffb05a","#34488c"])}" stroke="{K}" stroke-width="3"/>')
    g.done()
def rock(n,dep,lst):
    def f():
        g=c.G(dep)
        for x,y,s in lst:
            pts=[(x+s*r*math.cos(t),y+s*r*.8*math.sin(t)) for t,r in ((i*math.tau/8+U(-.2,.2),U(.7,1.05)) for i in range(8))]; q=lambda k,p:' '.join(f'{x+(a-x)*k+p[0]:.0f},{y+(b-y)*k+p[1]:.0f}' for a,b in pts)
            g.raw(f'<polygon points="{q(1,(0,0))}" fill="#26306c" stroke="{K}" stroke-width="{max(4,s*.07):.0f}"/><polygon points="{q(.72,(-s*.1,-s*.14))}" fill="#4a62ac"/><polygon points="{q(.3,(-s*.2,-s*.26))}" fill="#7ea4e8"/>',False,f'<polygon points="{q(1,(0,0))}" fill="#000"/>'); g.raw(f'<path d="M{x-s*.4:.0f} {y+s*.2:.0f}l{s*.3:.0f} {-s*.1:.0f} {s*.2:.0f} {s*.24:.0f}" stroke="#c08aff" stroke-width="{max(3,s*.05):.0f}" fill="none"/>',True)
        g.done()
    c.grab(n,dep,f)
def fl(items):
    fr=[]
    for a in items:
        w,f=box(c,*a,lit=.25); c.LAY.append((w[0],w[1],w[2],''.join(w[3][0].b),''.join(w[3][0].g))); fr.append(f)
        c.LAY.append((f[0],f[1],f[2],''.join(f[3][0].b),''.join(f[3][0].g)))
c.grab('core',140,hole)
rock('rock1',90,[(560,420,60),(2010,470,74),(860,610,44),(1700,640,52)])
fl([('f1',-1,24,88,104,14,34,40,5,3,A,W1),('f2',1,26,92,108,10,28,44,5,3,Bp,W2),('f3',-1,20,84,96,-24,-2,40,5,3,Bp,W2),('f4',1,18,80,94,-30,-6,42,5,3,A,W1)])
c.mist(.3); DC=('#22306a','#4c6cc0','#141a40')
c.road('ring','T',70,arc(-46,46,70,70,26),8,2.6,1.6,c=DC,lamp='#8ff0ff')
fl([('m0L',-1,16,56,70,7,20,28,3.7,2.3,Bp,W2),('m0R',1,17,60,76,-3,15,38,4,2.5,A,W1),('m0La',-1,15,52,64,-20,-5,27,3.7,2.3,A,W1)])
c.road('r42','T',42,arc(16,-16,42,42,14),-10,2.6,1.2,c=DC,lamp='#c08aff')
fl([('m1L',-1,14,38,50,3,13,24,2.6,1.6,A,W1),('m1Ra',1,14,42,54,8,20,32,2.8,1.7,Bp,W2),('m1R',1,13,40,52,-15,0,25,2.8,1.7,A,W1)])
rock('rock2',34,[(1010,760,70),(1560,900,96),(820,980,48)])
c.mist(.16); c.road('main','G',-7.8,arc(-4,1,5.2,105,50,8),-7.8,3,.8,c=DC,lamp='#8ff0ff')
fl([('m2L',-1,12.2,25,33,-12,-2,20,1.7,1,Bp,W2),('m2R',1,12.6,27,36,4.4,11,22,1.8,1.1,Bp,W2),('m2Ra',1,12.2,26,35,-15,-6,21,1.8,1.1,A,W1)])
fl([('nLup',-1,12.4,15.4,20,3.4,9.5,21,1.05,.62,Bp,W2),('nL',-1,11.2,14.5,21,-9.5,-1.6,20,1.05,.62,A,W1),('nRup',1,13,15.6,20,5.2,10,22,1.1,.66,A,W1),('nR',1,11,15.2,22.5,-6.5,2.4,19.5,1.1,.66,Bp,W2)])
rock('rock3',18,[(1120,1230,110),(1790,1330,80)])
c.grab('signL',14.5,lambda:tag(c,130,215,330,104,'#8ff0ff','奇點主機',14,'#0a1030','#4c78c8')); c.grab('signR',15.2,lambda:tag(c,2150,205,300,96,'#c8a0ff','重力異常',15,'#140c30','#6c5cc8'))
out(c,'/home/claude/art/l4',sky(),'<radialGradient id="cg"><stop offset="0" stop-color="#ffd0a0" stop-opacity=".75"/><stop offset=".45" stop-color="#ff7a5a" stop-opacity=".25"/><stop offset="1" stop-color="#8a5cff" stop-opacity="0"/></radialGradient>',('#8ab0ff','#4a50c0'))
