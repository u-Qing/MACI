"""第 2 關背景：巨型資料機房。用第 1 關的透視引擎，換成機櫃、天花板與核心球。"""
import sys,json,os,math,random; sys.path.insert(0,'/home/claude/art')
import types
src=open('/home/claude/art/city2.py').read().replace('#ffd9a0','#7bffe6').replace('#ff6a7a','#6ab8ff')
c=types.ModuleType('city2l'); c.__file__='city2'; exec(compile(src,'city2l','exec'),c.__dict__)
globals().update({k:v for k,v in c.__dict__.items() if not k.startswith('__')})
random.seed(31); U=random.uniform; ch=random.choice; rnd=random.random
def fogc(y):
    s=[(0,'#164a5c'),(260,'#2b8a96'),(430,'#4cc4c4'),(700,'#2a7a94'),(1000,'#173f62'),(1408,'#0e2140')]; y=max(0,min(1407,y))
    for (a,p),(b,q) in zip(s,s[1:]):
        if y<=b: return mix(p,q,(y-a)/(b-a))
c.fogc=fogc; c.NEON=['#3dffd8','#4aa8ff','#3dffd8','#ffc94a','#4aa8ff']
A1=('#1d3a4c','#2f5a70','#10222f','#3d7088'); A2=('#1c3050','#305078','#101c33','#40659a'); W1=('#28607a','#3d8ca6','#173d52','#4fa5bf'); W2=('#2c5088','#4474b4','#1a315a','#5a8ccc')
old=c.mega
def rackface(g,m,wu,y0,y1,cu,cv,pal,lit):
    base,hi,sh,ln=pal; q=lambda a,b,d,e,o=0:[m(a,b,o),m(d,b,o),m(d,e,o),m(a,e,o)]
    g.poly(q(0,y0,wu,y1),base,line=5); y=y1; k=0
    while y>y0:
        hz=cv*(4.4 if k%3!=2 else 1.7); v=max(y0,y-hz); a,b=P(*m(0,y,0))[1],P(*m(0,v,0))[1]
        if b<-MY-60 or a>H+MY+60: y=v; k+=1; continue
        if k%3==2:    # 走道與管線
            g.poly(q(0,v,wu,y),sh)
            for t,wd in ((.15,.22),(.5,.16),(.74,.12)): g.poly(q(0,v+hz*t,wu,v+hz*(t+wd),.2),base,line=2.5); g.poly(q(0,v+hz*(t+wd*.6),wu,v+hz*(t+wd*.9),.2),hi)
            g.glow(q(0,v+hz*.04,wu,v+hz*.1,.22),'#3dffd8',.9)
        else:
            n=max(1,int(wu/(cu*.95))); w=wu/n
            for i in range(n):
                x=i*w; T,B=y-cv*.12,v+cv*.12; dead=rnd()<.13; gold=rnd()<.10
                g.poly(q(x+w*.05,B,x+w*.95,T,.06),hi if not dead else sh,line=3); g.poly(q(x+w*.12,B+cv*.1,x+w*.88,T-cv*.22,.07),K,.92)
                g.poly(q(x+w*.12,T-cv*.16,x+w*.88,T-cv*.06,.07),ln)
                if gold: g.glow(q(x+w*.3,B+hz*.3,x+w*.7,B+hz*.56,.08),'#c98a1e',.85); g.poly(q(x+w*.38,B+hz*.36,x+w*.62,B+hz*.5,.09),K)
                r=9
                for j in range(r):
                    b0=B+cv*.16+(T-B-cv*.44)*j/r; b1=b0+(T-B-cv*.44)*.72/r; g.poly(q(x+w*.16,b0,x+w*.84,b1,.075),mix(sh,'#2f6f8a',.35) if not dead else '#0c1620')
                    if not dead:
                        for t in (.2,.27,.34):
                            if rnd()<.62: g.glow(q(x+w*t,b0+(b1-b0)*.28,x+w*(t+.04),b0+(b1-b0)*.72,.08),ch(['#3dffd8','#3dffd8','#4aa8ff','#ffc94a']))
                        if rnd()<lit*1.5: g.glow(q(x+w*.46,b0+(b1-b0)*.3,x+w*U(.58,.8),b0+(b1-b0)*.66,.08),ch(['#4aa8ff','#3dffd8']),.8)
        g.poly(q(0,y-cv*.1,wu,y+cv*.08,.3),hi,line=3); y=v; k+=1
def face_mix(*a): (rackface if rnd()<.95 else old)(*a)
c.mega=face_mix
LAY=c.LAY; LAY.clear()
def sky2():
    s=''.join(f'<stop offset="{y/H:.3f}" stop-color="{q}"/>' for y,q in ((0,'#0b2430'),(200,'#14485a'),(400,'#48b8b8'),(560,'#2f8ea6'),(900,'#173f66'),(H,'#0c1c38')))
    b=f'<rect x="{-MX}" y="{-MY}" width="{W+2*MX}" height="{H+2*MY}" fill="url(#s)"/>'
    for x in range(-14,15): b+=f'<path d="M{CX+x*30} {CY-60} L{CX+x*620} {-MY}" stroke="#0a1c28" stroke-width="{10 if x%2 else 22}"/>'        # 天花板縱樑
    for i in range(1,11):
        y=CY-60-(i/10)**2.1*560; b+=f'<rect x="{-MX}" y="{y:.0f}" width="{W+2*MX}" height="{4+i*2.6:.0f}" fill="#0a1c28"/>'
        for x in range(-6,7): X=CX+x*(30+590*((CY-60-y)/560))*2; b+=f'<rect x="{X-(8+i*7):.0f}" y="{y+8+i*3:.0f}" width="{16+i*14}" height="{3+i*1.2:.0f}" fill="#9ffff0" opacity=".75"/>'
    return b,f'<linearGradient id="s" x1="0" y1="0" x2="0" y2="1">{s}</linearGradient>'
def sphere():
    g=G(110); X,Y,R=CX,232,176; o=''
    g.raw(f'<circle cx="{X}" cy="{Y}" r="{R*2.1}" fill="url(#cg)"/>')
    g.raw(f'<circle cx="{X}" cy="{Y}" r="{R}" fill="#0e4a58" stroke="{K}" stroke-width="9"/><path d="M{X-R} {Y}A{R} {R} 0 0 1 {X+R} {Y}Q{X} {Y+R*.5} {X-R} {Y}Z" fill="#1f8a92"/>')
    for t in (.32,.7): g.raw(f'<ellipse cx="{X}" cy="{Y}" rx="{R*t}" ry="{R}" fill="none" stroke="#7bffe6" stroke-width="5"/>',True)
    for t in (-.62,-.2,.25,.65): g.raw(f'<ellipse cx="{X}" cy="{Y+R*t}" rx="{R*math.sqrt(1-t*t)}" ry="{R*.13}" fill="none" stroke="#3dffd8" stroke-width="5"/>',True)
    g.raw(f'<circle cx="{X}" cy="{Y}" r="58" fill="#c8fff4"/><circle cx="{X}" cy="{Y}" r="58" fill="none" stroke="{K}" stroke-width="7"/><path d="M{X-20} {Y-8}v-14a20 20 0 0 1 40 0v14M{X-28} {Y-8}h56v38h-56z" fill="#c98a1e" stroke="{K}" stroke-width="7"/>',True)
    for r,a,q,w in ((206,-16,'#3dffd8',10),(236,14,'#ffc94a',9),(262,-4,'#4aa8ff',7)):
        for d0 in (10,140,255): 
            pts=[(X+r*math.cos(math.radians(t)),Y+r*.24*math.sin(math.radians(t))) for t in range(d0,d0+92,4)]; p='M'+'L'.join(f'{x:.0f} {y:.0f}' for x,y in pts)
            for col,sw,gl in ((K,w+8,0),(q,w,1)): g.raw(f'<path d="{p}" transform="rotate({a} {X} {Y})" fill="none" stroke="{col}" stroke-width="{sw}"/>',gl)
    g.raw(f'<rect x="{X-46}" y="{Y+R-8}" width="92" height="1400" fill="#123c50" stroke="{K}" stroke-width="8"/><rect x="{X-46}" y="{Y+R}" width="22" height="1390" fill="#2a7488"/>'); g.raw(f'<rect x="{X-7}" y="{Y+R}" width="14" height="1390" fill="#7bffe6"/>',True)
    g.done()
def tag(X,Y,w,h,q,t,dep):
    g=G(dep); g.raw(f'<rect x="{X}" y="{Y}" width="{w}" height="{h}" fill="#0b1a26" stroke="{K}" stroke-width="9"/><rect x="{X+8}" y="{Y+8}" width="{w-16}" height="7" fill="#3d7088"/>'); g.raw(f'<text x="{X+w/2}" y="{Y+h*.74}" font-family="Noto Sans CJK TC" font-weight="900" font-size="{h*.6}" text-anchor="middle" fill="{q}">{t}</text>',True); g.done()
arc=lambda x0,x1,z0,z1,n=16,b=0:[(x0+(x1-x0)*t+b*math.sin(math.pi*t),z0+(z1-z0)*t) for t in [i/n for i in range(n+1)]]
DC=('#1d4a5e','#357a92','#112c3c')
def build():
    far=[]
    for z,xi,n in ((165,30,6),(120,24,5),(88,19,4)):
        gs=[]
        for s in (-1,1):
            x=xi*U(.95,1.15)
            for i in range(n): w=U(9,16)*z/110; a=bld(s,x,z*U(.97,1.03),z*1.18,U(.16,.4)*z,x+w,z/22,z/34,ch([A1,A2]),W1,.3); gs+=[a[0],a[1]]; x+=w*U(.95,1.1)
        far.append(gs)
    emit('far165','T',165,far[0]); grab('core',112,sphere); emit('far120','T',118,far[1])
    road('r88','T',88,arc(-54,54,84,88,20),10,5,1.3,c=DC,lamp='#4aa8ff',piers=6); mist(.42); emit('far88','T',88,far[2])
    rows=[((-1,15.5,56,72,12,36,A1,W1,(3,21)),(1,16.5,60,78,9,38,A2,W2,(3.5,18))),((-1,14,38,50,6,34,A2,W2,(3,12.5)),(1,13.6,42,55,9.5,34,A1,W1,(2,16))),((-1,12.2,25,33,3,30,A1,W1,(2.4,9.6)),(1,12.6,27,36,5.2,30,A2,W2,(2.6,12)))]
    for k,row in enumerate(rows):
        for s,xi,z0,z1,top,xo,p,ps,up in row:
            n='L' if s<0 else 'R'; B(f'm{k}{n}up',s,xi+up[0],z0+.4,z1-1,up[1],xo,z0/15,z0/24,p,ps,.24); B(f'm{k}{n}',s,xi,z0,z1,top,xo,z0/15,z0/24,p,ps,.24)
        if k==0: road('r55','T',55,arc(18.5,-17.5,55,55,16),4.6,4,1,c=DC,lamp='#ffc94a',piers=6); mist(.3)
        if k==1: road('r42','T',42,arc(16,-16,44,41,14),-12,4.4,1,c=DC,lamp='#3dffd8',piers=5)
    road('r22','T',22.5,arc(-14,14,23,22,10),-12.6,2.4,.6,c=DC,lamp='#4aa8ff'); mist(.2)
    road('main','G',-7.8,arc(-5,-3,5.2,125,62,10),-7.8,3.6,.8,c=DC,lamp='#3dffd8')
    road('r33','T',33.5,arc(-12.6,13,34,33,12),-4.8,3,.7,c=DC,lamp='#4aa8ff')
    B('nLup',-1,11.9,14.9,20,10,26,1.05,.62,A2,W2,.2); B('nL',-1,10.6,14.5,21,1.5,26,1.05,.62,A1,W1,.2); B('nRup',1,11.6,15.6,20,10,27,1.1,.66,A1,W1,.2); B('nR',1,10.4,15.2,22.5,3.2,27,1.1,.66,A2,W2,.2)
    grab('signL',14.5,lambda:tag(120,150,330,104,'#3dffd8','資料核心',14)); grab('signR',15.2,lambda:tag(2170,210,300,96,'#ffc94a','已被加密',15))
for k,v in dict(LAY=LAY).items(): setattr(c,k,v)
if __name__=='__main__':
    build(); b,d=sky2(); D=d+'<radialGradient id="cg"><stop offset="0" stop-color="#9ffff0" stop-opacity=".7"/><stop offset=".45" stop-color="#3dffd8" stop-opacity=".28"/><stop offset="1" stop-color="#3dffd8" stop-opacity="0"/></radialGradient>'
    c.DEFS=c.DEFS.replace('#b8dcff','#a8fff0').replace('#7fa8f0','#3dc4c4'); os.makedirs('l2/layers',exist_ok=True); L=[]
    L.append(dict(n='sky',k='S',p=0,im=png('t',wsvg(b,D)),x=-MX,y=-MY))
    for n,k,p,b,g in LAY:
        a=png('t',wsvg(b,D)); a=bake(a,png('t2',wsvg(g))) if g else a
        bb=a.split()[3].point(lambda v:255 if v>3 else 0).getbbox()
        if bb: L.append(dict(n=n,k=k,p=p,im=a.crop(bb),x=bb[0]-MX,y=bb[1]-MY))
    js=[]
    for i,l in enumerate(L): f=f'{i:02d}_{l["n"]}.png'; l['im'].save('l2/layers/'+f); js.append(dict(file=f,kind=l['k'],par=l['p'],x=l['x'],y=l['y'],w=l['im'].width,h=l['im'].height))
    json.dump(js,open('l2/layers/layers.json','w'),indent=0); print(len(L),'層')
    o=Image.new('RGB',(2560,704)); [o.paste(view(L,*v).convert('RGB').resize((1280,704)),(1280*i,0)) for i,v in enumerate(((0,0),(3.5,.4)))]; o.save('l2/views.png')
