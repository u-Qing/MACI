"""第 5 關：岩漿河上的黑石神殿與根系樹"""
import sys; sys.path.insert(0,'/home/claude/art'); from citykit import *
c=load({'#8fd6ff':'#ffb84a','#ff4a5a':'#ffc72e','#ffd9a0':'#ffc72e','#ff6a7a':'#ff8a3a'}); random.seed(23); U=random.uniform; ch=random.choice; rnd=random.random; mix=c.mix; K=c.K; P=c.P; CX=c.CX
fog(c,[(0,'#2c0c18'),(260,'#7a2420'),(430,'#d8643a'),(700,'#8a3024'),(1000,'#5a1c1c'),(1408,'#2c0c14')]); c.NEON=['#ffc72e','#ff7a2a','#ffc72e','#ff4a3a','#ffc72e']
A=('#2a1c24','#4a323a','#170e14','#6a4a4c'); Bp=('#301a1e','#552e30','#1a0d10','#744440'); W1=('#5a2c28','#8a4838','#331614','#a85e44'); W2=('#4a2a30','#74444a','#2a151a','#8e5a5a')
def temple(g,m,wu,y0,y1,cu,cv,pal,lit):
    base,hi,sh,ln=pal; q=lambda a,b,d,e,o=0:[m(a,b,o),m(d,b,o),m(d,e,o),m(a,e,o)]; g.poly(q(0,y0,wu,y1),base,line=5); y=y1; k=0
    while y>y0:
        hz=cv*(8 if k%2==0 else 3); v=max(y0,y-hz); a,b=P(*m(0,y,0))[1],P(*m(0,v,0))[1]
        if b<-280 or a>c.H+280: y=v; k+=1; continue
        T=y-cv*.7
        if k%2==0:    # 柱廊
            g.poly(q(0,v,wu,T),K,.75); n=max(2,round(wu/(cu*1.9))); w=wu/n
            for i in range(n):
                x=i*w
                if rnd()<lit*1.8: g.glow(q(x+w*.5,v+hz*.05,x+w*.98,v+hz*U(.3,.6)),ch(['#ff7a2a','#ffb03a']),.8)
                if rnd()<.4: g.poly(q(x+w*.6,v,x+w*.88,v+hz*.42),sh); g.poly(q(x+w*.66,v+hz*.42,x+w*.82,v+hz*.55),sh)
                g.poly(q(x+w*.06,v,x+w*.44,T,.3*cu),base,line=3); g.poly(q(x+w*.10,v,x+w*.18,T,.31*cu),hi); g.poly(q(x+w*.34,v,x+w*.44,T,.31*cu),sh)
                for t in (.0,.86): g.poly(q(x,v+hz*.9*t,x+w*.5,v+hz*(.9*t+.07),.36*cu),'#a8742a',line=2.5); g.poly(q(x,v+hz*(.9*t+.05),x+w*.5,v+hz*(.9*t+.07),.37*cu),'#ffd870')
        else:         # 浮雕帶與岩漿裂縫
            u=0
            while u<wu-cu*.3:
                w=min(cu*ch([1.5,2.4]),wu-u); g.poly(q(u+cu*.08,v+hz*.08,u+w-cu*.08,T-hz*.05,.08),ch([base,hi,sh]),line=3); r=rnd()
                if r<.35: a=u+w*.5; g.poly([m(a-w*.2,v+hz*.4,.1),m(a,v+hz*.18,.1),m(a+w*.2,v+hz*.4,.1),m(a,v+hz*.62,.1)],'#c8902e',line=2)
                elif r<.62:
                    X=u+w*.2; Y=T-hz*.08; 
                    for _ in range(4): X2,Y2=X+w*U(.02,.22),Y-hz*.15; g.glow([m(X,Y,.1),m(X+cu*.1,Y,.1),m(X2+cu*.1,Y2,.1),m(X2,Y2,.1)],'#ff7a2a'); X,Y=X2,Y2
                u+=w
        g.poly(q(0,T,wu,y,.4*cu),hi,line=3.5); g.poly(q(0,T+cv*.12,wu,T+cv*.26,.42*cu),'#c8902e'); 
        y=v; k+=1
c.mega=temple
def sky():
    H,W=c.H,c.W; s=''.join(f'<stop offset="{y/H:.3f}" stop-color="{q}"/>' for y,q in ((0,'#1c0812'),(180,'#5a1820'),(380,'#e8743a'),(440,'#ffb45a'),(520,'#a83a24'),(H,'#2c0c14')))
    b=f'<rect x="{-c.MX}" y="{-c.MY}" width="{W+2*c.MX}" height="{H+2*c.MY}" fill="url(#s)"/>'
    for x,y,w in ((300,140,700),(900,60,900),(1700,130,800),(2200,40,700),(1200,230,600)): b+=f'<path d="M{x} {y}q{w*.1} -40 {w*.24} -20 q{w*.1} -50 {w*.28} -14 q{w*.14} -30 {w*.24} 8 q{w*.12} -12 {w*.24} 26z" fill="#3a1018" opacity=".8"/><path d="M{x+w*.1} {y}q{w*.12} -18 {w*.3} -6 q{w*.2} -16 {w*.45} 6z" fill="#a83a2a" opacity=".7"/>'
    return b,f'<linearGradient id="s" x1="0" y1="0" x2="0" y2="1">{s}</linearGradient>'
def tree():
    g=c.G(120); X,Y=CX,440; R=random.Random(6); g.raw(f'<ellipse cx="{X}" cy="190" rx="560" ry="330" fill="url(#cg)"/>')
    seg=[]
    def br(x,y,a,l,w,d):
        x2,y2=x+l*math.cos(a),y+l*math.sin(a); mx,my=(x+x2)/2+R.uniform(-l,l)*.16,(y+y2)/2+R.uniform(-l,l)*.12; seg.append((f'M{x:.0f} {y:.0f}Q{mx:.0f} {my:.0f} {x2:.0f} {y2:.0f}',w,d))
        if d: [br(x2,y2,a+k*R.uniform(.28,.62),l*R.uniform(.66,.84),w*.64,d-1) for k in ((-1,1) if d<4 else (-1,0.05,1))]
    br(X,Y+30,-math.pi/2,120,70,5)
    for a in (.15,.5,1.0,2.1,2.65,3.0): br(X,Y+10,a,110,36,2)
    for k,(col,dw) in enumerate(((K,12),('#4a1420',0))): 
        for p,w,d in seg: g.raw(f'<path d="{p}" fill="none" stroke="{col}" stroke-width="{w+dw:.0f}" stroke-linecap="round"/>')
    for p,w,d in seg: g.raw(f'<path d="{p}" fill="none" stroke="{"#ff4a3a" if d<3 else "#ff8a3a"}" stroke-width="{max(3,w*.2):.0f}" stroke-linecap="round"/>',True)
    g.raw(f'<path d="M{X} 318l52 60-52 66-52-66z" fill="#ffc72e" stroke="{K}" stroke-width="9"/><path d="M{X} 340l28 38-28 40-28-40z" fill="#fff0b0"/>',True); g.done()
def lava():
    g=c.G(30); y=-16
    g.poly([(-60,y,6),(60,y,6),(60,y,150),(-60,y,150)],'#b83818',z=20)
    z=6
    while z<140:
        d=z*.16
        for i in range(-7,8):
            x=i*z*.34+U(-.1,.1)*z
            if rnd()<.72: r=z*U(.07,.15); g.poly([(x+r*1.3*q*math.cos(t),y,z+d*.55*q*math.sin(t)+d*.5) for t,q in ((k*math.tau/7,U(.7,1.1)) for k in range(7))],ch(['#3a1418','#4e1c1a','#2a0e12']),z=max(z,14))
            if rnd()<.6: x+=U(.05,.2)*z; g.glow([(x,y,z),(x+z*.10,y,z+d*.1),(x+z*.12,y,z+d*.22),(x+z*.01,y,z+d*.14)],ch(['#ff9a3a','#ffc050']))
        z+=d
    g.done()
def lay(n,k,par,f): c.items.clear(); f(); c.LAY.append((n,k,par,''.join(i[1] for i in c.items),''.join(i[2] for i in c.items)))
lay('lava','G',-16,lava)
far=[]
for z,xi,n in ((165,36,5),(118,27,5),(88,20,4)):
    gs=[]
    for s in (-1,1):
        x=xi
        for i in range(n): w=U(9,15)*z/110; a=c.bld(s,x,z*U(.98,1.02),z*1.18,U(.1,.34)*z,x+w,z/22,z/34,ch([A,Bp]),W1,.3,bot=-16); gs+=[a[0],a[1]]; x+=w*1.1
    far.append(gs)
c.emit('far165','T',165,far[0]); c.grab('core',120,tree); c.emit('far120','T',118,far[1]); c.mist(.42); c.emit('far88','T',88,far[2]); DC=('#3a242a','#6a4644','#1e1014')
rows=[((-1,15.5,56,72,10,36,A,W1,(3,19)),(1,16.5,60,78,8,38,Bp,W2,(3.5,17))),((-1,14,38,50,5.5,34,Bp,W2,(3,12)),(1,13.6,42,55,9,34,A,W1,(2,15))),((-1,12.2,25,33,2.6,30,A,W1,(2.4,9)),(1,12.6,27,36,5,30,Bp,W2,(2.6,11.5)))]
for k,row in enumerate(rows):
    for s,xi,z0,z1,top,xo,p,ps,up in row:
        n='L' if s<0 else 'R'; c.B(f'm{k}{n}up',s,xi+up[0],z0+.4,z1-1,up[1],xo,z0/15,z0/24,p,ps,.24,-16); c.B(f'm{k}{n}',s,xi,z0,z1,top,xo,z0/15,z0/24,p,ps,.24,-16)
    if k==0: c.road('r55','T',55,arc(18.5,-17.5,55,55,16),3.6,3.4,1.4,c=DC,lamp='#ffc72e',piers=4); c.mist(.3)
    if k==1: c.road('r42','T',42,arc(16,-16,43,42,14),-8,3.4,1.2,c=DC,lamp='#ff8a3a')
c.mist(.2)
def roots():
    g=c.G(26)
    for d,w in (('M560 900Q900 700 1010 820T1500 760T2050 900',54),('M700 1180Q1000 980 1300 1100T2000 1020',40),('M900 640Q1200 760 1420 690T1800 640',28)):
        for q,e in ((K,16),('#4a1420',0)): g.raw(f'<path d="{d}" fill="none" stroke="{q}" stroke-width="{w+e}" stroke-linecap="round"/>')
        g.raw(f'<path d="{d}" fill="none" stroke="#8a2a30" stroke-width="{w*.3:.0f}" transform="translate(0 {-w*.2:.0f})"/>'); g.raw(f'<path d="{d}" fill="none" stroke="#ff6a3a" stroke-width="7" stroke-dasharray="90 34"/>',True)
    g.done()
c.grab('roots',26,roots)
c.B('nLup',-1,11.9,14.9,20,8.5,26,1.05,.62,Bp,W2,.2,-16); c.B('nL',-1,10.6,14.5,21,1.3,26,1.05,.62,A,W1,.2,-16); c.B('nRup',1,11.6,15.6,20,8.5,27,1.1,.66,A,W1,.2,-16); c.B('nR',1,10.4,15.2,22.5,2.8,27,1.1,.66,Bp,W2,.2,-16)
c.grab('signL',14.5,lambda:tag(c,130,150,330,104,'#ffc72e','終局核心',14,'#200c0c','#c8902e')); c.grab('signR',15.2,lambda:tag(c,2170,210,300,96,'#ff7a4a','ROOT',15,'#200a0a','#c8902e'))
out(c,'/home/claude/art/l5',sky(),'<radialGradient id="cg"><stop offset="0" stop-color="#ffd870" stop-opacity=".7"/><stop offset=".5" stop-color="#ff6a2a" stop-opacity=".3"/><stop offset="1" stop-color="#ff4a2a" stop-opacity="0"/></radialGradient>',('#ffb070','#d04a2a'))
