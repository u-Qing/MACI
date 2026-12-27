"""第 3 關：巨大散熱塔內部，兩側是風扇牆，盡頭是主風扇"""
import sys; sys.path.insert(0,'/home/claude/art'); from citykit import *
c=load({'#ffd9a0':'#e8a0ff','#ff6a7a':'#a8d83a'}); random.seed(7); U=random.uniform; ch=random.choice; rnd=random.random; mix=c.mix; K=c.K; P=c.P
fog(c,[(0,'#3a1a5c'),(260,'#8a3f9c'),(430,'#d07ac8'),(700,'#6a3a9a'),(1000,'#33206a'),(1408,'#1a1040')]); c.NEON=['#ff5ad0','#c8ff3d','#ff5ad0','#a07cff','#c8ff3d']
A=('#33264e','#54407c','#1d1533','#6a5298'); Bp=('#2a2450','#46407e','#181434','#5a5498'); W1=('#5a3a80','#8656b0','#36204f','#9a6cc4'); W2=('#403a80','#625cb4','#262250','#7872c8')
def fans(g,m,wu,y0,y1,cu,cv,pal,lit):
    base,hi,sh,ln=pal; q=lambda a,b,d,e,o=0:[m(a,b,o),m(d,b,o),m(d,e,o),m(a,e,o)]; g.poly(q(0,y0,wu,y1),base,line=5); y=y1; k=ch([0,1,2]); n=max(1,round(wu/(cu*3.4))); w=wu/n
    while y>y0:
        hz=w*(1 if k%3!=1 else .5); v=y-hz; a,b=P(*m(0,y,0))[1],P(*m(0,v,0))[1]
        if b<-280 or a>c.H+280: y=v; k+=1; continue
        for i in range(n):
            x=i*w
            if k%3==1:      # 散熱鰭片
                for j in range(9): g.poly(q(x+w*(.05+j*.1),v+hz*.08,x+w*(.1+j*.1),y-hz*.08,.25*cu),hi if j%2 else ln,line=2)
                if rnd()<.5: g.glow(q(x+w*.08,v+hz*.42,x+w*U(.4,.9),v+hz*.5,.3*cu),ch(c.NEON[:3]))
                continue
            C=lambda r,o,n_=18,a0=0:[m(x+w/2+r*w*math.cos(math.tau*t/n_+a0),v+hz/2+r*w*math.sin(math.tau*t/n_+a0),o) for t in range(n_)]
            g.poly(q(x+w*.03,v+hz*.03,x+w*.97,y-hz*.03,.05),sh,line=4); g.poly(C(.44,.1),hi,line=5); g.poly(C(.385,.11),K)
            on=rnd()<.75; a0=U(0,1)
            if on: g.glow(C(.40,.12)[:5]+C(.375,.12)[:5][::-1],ch(c.NEON[:2]))
            for j in range(6):
                t=a0+j*math.tau/6; pt=lambda r,s:m(x+w/2+r*w*math.cos(t+s),v+hz/2+r*w*math.sin(t+s),.13); g.poly([pt(.07,0),pt(.36,.1),pt(.36,.62),pt(.2,.6)],mix(base,ln,.6),line=2.5)
            g.poly(C(.09,.16,10),ln,line=3)
            if on: g.glow(C(.04,.17,8),'#c8ff3d')
        g.poly(q(0,y-cv*.12,wu,y+cv*.12,.3),hi,line=3); y=v; k+=1
old=c.mega; c.mega=lambda *a:(fans if rnd()<.7 else old)(*a)
def sky():
    H,W=c.H,c.W; s=''.join(f'<stop offset="{y/H:.3f}" stop-color="{q}"/>' for y,q in ((0,'#24103c'),(200,'#6a2c80'),(400,'#e080c8'),(560,'#8a4cb0'),(900,'#3a2478'),(H,'#160e38')))
    return f'<rect x="{-c.MX}" y="{-c.MY}" width="{W+2*c.MX}" height="{H+2*c.MY}" fill="url(#s)"/>'+''.join(f'<path d="M{c.CX+x*34} 380L{c.CX+x*760} -220" stroke="#1a0c30" stroke-width="{24 if x%2 else 9}"/>' for x in range(-10,11)),f'<linearGradient id="s" x1="0" y1="0" x2="0" y2="1">{s}</linearGradient>'
def fan(X,Y,R,dep):
    g=c.G(dep); g.raw(f'<circle cx="{X}" cy="{Y}" r="{R*1.9}" fill="url(#cg)"/><circle cx="{X}" cy="{Y}" r="{R*1.16}" fill="#4a2a70" stroke="{K}" stroke-width="12"/><circle cx="{X}" cy="{Y}" r="{R}" fill="#f0a0dc" stroke="{K}" stroke-width="9"/>')
    for i in range(24): t=math.tau*i/24; g.raw(f'<circle cx="{X+R*1.08*math.cos(t):.0f}" cy="{Y+R*1.08*math.sin(t):.0f}" r="7" fill="#a878d0" stroke="{K}" stroke-width="3"/>')
    for i in range(9):
        p=lambda r,s:f'{X+r*R*math.cos(math.tau*i/9+s):.0f} {Y+r*R*math.sin(math.tau*i/9+s):.0f}'; g.raw(f'<path d="M{p(.14,0)}Q{p(.6,-.08)} {p(.97,.1)}L{p(.97,.52)}Q{p(.55,.42)} {p(.18,.5)}Z" fill="#5a3488" stroke="{K}" stroke-width="7"/><path d="M{p(.2,.05)}Q{p(.6,-.02)} {p(.95,.13)}" stroke="#b888e0" stroke-width="6" fill="none"/>')
    g.raw(f'<circle cx="{X}" cy="{Y}" r="{R*1.0}" fill="none" stroke="#ff5ad0" stroke-width="9" stroke-dasharray="{R*1.2:.0f} {R*.17:.0f}"/><circle cx="{X}" cy="{Y}" r="{R*.13}" fill="#c8ff3d"/>',True); g.raw(f'<circle cx="{X}" cy="{Y}" r="{R*.2}" fill="none" stroke="{K}" stroke-width="16"/>'); g.done()
far=[]
for z,xi,n in ((165,34,5),(120,25,5),(88,19,4)):
    gs=[]
    for s in (-1,1):
        x=xi
        for i in range(n): w=U(10,16)*z/110; a=c.bld(s,x,z*U(.98,1.02),z*1.18,U(.3,.5)*z,x+w,z/20,z/34,ch([A,Bp]),W1,.3); gs+=[a[0],a[1]]; x+=w
    far.append(gs)
c.emit('far165','T',165,far[0]); c.grab('core',112,lambda:fan(c.CX,250,205,112)); c.emit('far120','T',118,far[1]); DC=('#3a2a62','#6a50a0','#20163c')
c.road('r88','T',88,arc(-54,54,84,88,20),8,4,1.4,c=DC,lamp='#ff5ad0'); c.mist(.4); c.emit('far88','T',88,far[2])
rows=[((-1,15.5,56,72,16,36,A,W1,(3,26)),(1,16.5,60,78,13,38,Bp,W2,(3.5,25))),((-1,14,38,50,9,34,Bp,W2,(3,17)),(1,13.6,42,55,14,34,A,W1,(2,20))),((-1,12.2,25,33,5,30,A,W1,(2.4,12)),(1,12.6,27,36,8,30,Bp,W2,(2.6,15)))]
for k,row in enumerate(rows):
    for s,xi,z0,z1,top,xo,p,ps,up in row:
        n='L' if s<0 else 'R'; c.B(f'm{k}{n}up',s,xi+up[0],z0+.4,z1-1,up[1],xo,z0/12,z0/24,p,ps,.24); c.B(f'm{k}{n}',s,xi,z0,z1,top,xo,z0/12,z0/24,p,ps,.24)
    if k==0: c.road('r55','T',55,arc(18.5,-17.5,55,55,16),4,3.4,1.6,c=DC,lamp='#c8ff3d'); c.mist(.3)
    if k==1: c.road('r42','T',42,arc(16,-16,43,42,14),-11,3.4,1.6,c=DC,lamp='#ff5ad0')
c.road('r22','T',22.5,arc(-14,14,22.5,22.5,10),-12,1.8,.8,c=DC,lamp='#c8ff3d'); c.mist(.22)
def pipes():
    g=c.G(33.5)
    for y,w,q,l in ((-3.6,1.5,'#6a4a9c','#a878d8'),(-6.2,.9,'#5a7a2a','#c8ff3d')):
        g.poly([(-13,y,33.5),(13,y,33.5),(13,y+w,33.5),(-13,y+w,33.5)],q,line=12); g.poly([(-13,y+w*.62,33.5),(13,y+w*.62,33.5),(13,y+w*.82,33.5),(-13,y+w*.82,33.5)],l)
        for x in range(-12,13,4): g.poly([(x,y-.2,33.4),(x+.6,y-.2,33.4),(x+.6,y+w+.2,33.4),(x,y+w+.2,33.4)],l,line=8)
    g.done()
c.grab('pipes',33.5,pipes)
c.B('nLup',-1,11.9,14.9,20,11,26,1.3,.62,Bp,W2,.2); c.B('nL',-1,10.6,14.5,21,2,26,1.3,.62,A,W1,.2); c.B('nRup',1,11.6,15.6,20,11,27,1.4,.66,A,W1,.2); c.B('nR',1,10.4,15.2,22.5,3.4,27,1.4,.66,Bp,W2,.2)
c.grab('signL',14.5,lambda:tag(c,110,120,330,104,'#ff8ae0','伺服器塔',14,'#1a0c28','#8656b0')); c.grab('signR',15.2,lambda:tag(c,2170,170,300,96,'#c8ff3d','過熱警告',15,'#141c08','#8656b0'))
out(c,'/home/claude/art/l3',sky(),'<radialGradient id="cg"><stop offset="0" stop-color="#ffd0f4" stop-opacity=".8"/><stop offset=".5" stop-color="#ff5ad0" stop-opacity=".3"/><stop offset="1" stop-color="#ff5ad0" stop-opacity="0"/></radialGradient>',('#ffb0ec','#a05cd0'))
