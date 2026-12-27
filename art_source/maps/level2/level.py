"""第 2 關場地：四個平台，100px = 1 單位，四周透明處看得到機房。原點往左上多留 400px。"""
import sys,ast,re,os,json; os.chdir('/home/claude/art'); sys.path.insert(0,'/home/claude/art')
from deck import *
random.seed(42)
# 沿用第 1 關的零件函式，金屬改成冷青色
PAL=dict(zip('434a7a 7580c0 262b4a 30365a 3a4170 4a5186 8590d0 5a63a4 a6b0ea 3b4177 343b6a 6f7bc0 98a3e0 6a74ae 1a1d36 111327 171a30 1b1f38 232848 262b48 4a5384 2c3258 1c2038 0d1226 3a4168'.split(),'2f5a74 5fa0bc 1a3446 24485c 2a5066 386880 78b8d0 4484a0 a0dcec 2c5870 28506a 5a9ab8 8cd0e4 5490ac 10222e 0b1822 0e1e2a 122430 183040 1a3444 3a7088 20425a 13262f 0a1822 2a5066'.split()))
src=open('level2.py').read(); lines=src.split('\n'); need={'T','cub','slab','side','rail','LED','pylon','gate'}; code=[]
for n in ast.parse(src).body:
    nm=n.name if isinstance(n,ast.FunctionDef) else n.targets[0].id if isinstance(n,ast.Assign) and isinstance(n.targets[0],ast.Name) else None
    if nm in need: code.append('\n'.join(lines[n.lineno-1:n.end_lineno]))
code='\n'.join(code)
for a,b in PAL.items(): code=code.replace('#'+a,'#'+b)
und=flo=wal=gl=top=''; exec(code)
X0,Y0_,WW,HH=-400,-400,9200,5400
Z=[(200,200,2200,1600),(2400,200,5200,2000),(2600,2200,4800,3600),(5000,2200,8200,4400),(5400,400,8000,2000)]
COL=['#4aa8ff','#3dffd8','#ff4a7a','#ffc94a','#9ae04a']; BASE=[('#16304e','#102440','#0c1a30'),('#123c40','#0d2c32','#0a2028'),('#331a34','#261428','#1c0f20'),('#2e2620','#221c1c','#181418'),('#20281c','#181e16','#111510')]
ANIM={}
defs=''.join(f'<linearGradient id="f{i}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{a}"/><stop offset=".5" stop-color="{b}"/><stop offset="1" stop-color="{c}"/></linearGradient><radialGradient id="p{i}"><stop offset="0" stop-color="{COL[i]}" stop-opacity=".26"/><stop offset=".55" stop-color="{COL[i]}" stop-opacity=".09"/><stop offset="1" stop-color="{COL[i]}" stop-opacity="0"/></radialGradient>' for i,(a,b,c) in enumerate(BASE))
defs+=''.join(f'<clipPath id="z{i}"><rect x="{a}" y="{b}" width="{c-a}" height="{e-b}"/></clipPath>' for i,(a,b,c,e) in enumerate(Z))
C_=lambda x,y,r,f='none',e='':f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r}" fill="{f}" {e}/>'
HX=lambda x,y,r:'M'+'L'.join(f'{x+r*math.cos(math.radians(60*k+30)):.0f} {y+r*math.sin(math.radians(60*k+30)):.0f}' for k in range(6))+'Z'
def lock(x,y,s,a='#f0b030',b='#ffe28a',h='#c9ced8',sw=10): return f'<g transform="translate({x} {y}) scale({s})">{L("M-34 -10v-34a34 34 0 0 1 68 0v34",K,22+sw)}{L("M-34 -10v-34a34 34 0 0 1 68 0v34",h,18)}{D("M-60 -14h120v86h-120z",a,S(sw))}{D("M-60 -14h120v18h-120z",b)}{C_(0,26,13,K)}{D("M-6 28h12l5 28h-22z",K)}</g>'
def floor(i,n=200):
    """機房高架地板：200px 方磚＋散熱孔"""
    x0,y0,x1,y1=Z[i]; hi,dk=mix(BASE[i][0],'#ffffff',.10),mix(BASE[i][2],'#000000',.45); d=R(x0,y0,x1-x0,y1-y0,f'url(#f{i})')
    for x in range(x0,x1,n):
        for y in range(y0,y1,n):
            q=rnd()
            if q<.22: d+=R(x+8,y+8,n-16,n-16,'#000',f'opacity="{U(.08,.2):.2f}"')
            elif q<.34: d+=R(x+8,y+8,n-16,n-16,'#fff',f'opacity="{U(.02,.045):.3f}"')
            elif q<.43: d+=''.join(R(x+34,y+36+k*24,n-68,9,dk)+R(x+34,y+45+k*24,n-68,2,hi) for k in range(6))
            d+=''.join(C_(x+a,y+b,4.5,dk) for a in (18,n-18) for b in (18,n-18))
        d+=R(x-3,y0,6,y1-y0,dk)+R(x+3,y0,2,y1-y0,hi,'opacity=".6"')
    for y in range(y0,y1,n): d+=R(x0,y-3,x1-x0,6,dk)+R(x0,y+3,x1-x0,2,hi,'opacity=".6"')
    for _ in range(int((x1-x0)*(y1-y0)/9e3)): d+=R(U(x0,x1),U(y0,y1),U(2,8),2,ch([hi,dk]),'opacity=".5"')
    c=COL[i]; d+=R(x0+26,y0+26,x1-x0-52,y1-y0-52,'none',f'stroke="{c}" stroke-width="7" opacity=".28"')
    for x,y,a,b in ((x0,y0,1,1),(x1,y0,-1,1),(x0,y1,1,-1),(x1,y1,-1,-1)): d+=L(f'M{x+a*50} {y+b*210}V{y+b*50}H{x+a*210}',c,16,.5)
    return d
def solid(x0,x1,y0,y1,c):
    """兩區之間的實牆正面"""
    global wal,gl
    wal+=R(x0,y0,x1-x0,y1-y0,'#1a3444',S())+R(x0,y0,x1-x0,26,'#386880')+R(x0,y0,x1-x0,7,'#78b8d0')+R(x0,y1-14,x1-x0,14,'#0b1822')
    for x in range(int(x0)+40,int(x1)-90,150): wal+=R(x,y0+44,100,y1-y0-76,'#24485c',S(5))+R(x+10,y0+52,80,6,'#5490ac')
    gl+=R(x0,y1-20,x1-x0,6,c)
glow=lambda i,*q:''.join(f'<ellipse cx="{x}" cy="{y}" rx="{a}" ry="{b}" fill="url(#p{i})"/>' for x,y,a,b in q)
# ========== 2-1 外部節點：六角防火牆被破壁者打穿 ==========
x0,y0,x1,y1=Z[0]; d=floor(0); b=COL[0]
nodes=[(420,420),(980,360),(1580,470),(2040,360),(620,1000),(1300,930),(1860,1010),(420,1420),(1080,1440),(1700,1430)]; ANIM['net']=[]
for i,j in ((0,1),(1,2),(2,3),(0,4),(4,5),(5,6),(1,5),(2,6),(4,7),(5,8),(8,9),(6,9),(7,8)):
    (a,e),(f,g)=nodes[i],nodes[j]; m=[[a,e],[f,e],[f,g]] if abs(a-f)>abs(e-g) else [[a,e],[a,g],[f,g]]; ANIM['net'].append(m); q='M'+'L'.join(f'{u} {v}' for u,v in m); d+=L(q,'#081428',30,.8)+L(q,'#2a6cae',14,.75)+L(q,'#7bc4ff',3,.55)
for (x,y),t in zip(nodes,('22','25','53','80','HTTP','443','3306','21','8080','3389')): d+=D(HX(x,y,112),'#0c1f3a',S(9))+D(HX(x,y,96),'none','stroke="#4aa8ff" stroke-width="8" opacity=".65"')+T(x,y+22,t,62 if len(t)<4 else 46,'#8ac8ff',.75,f='DejaVu Sans Mono')
random.seed(5)
for _ in range(34): # 打穿後散落的六角磚
    x,y=1120+random.gauss(0,330),330+abs(random.gauss(0,260)); r_=U(16,46)
    if 260<x<2140: d+=D(HX(x+6,y+12,r_),'#040a14','opacity=".6"')+D(HX(x,y,r_),ch(['#d8702a','#a84a1e','#7a3418','#2a6cae']),S(6))
flo+=d+glow(0,(700,300,700,320),(1900,1300,500,330))+f'<ellipse cx="1120" cy="260" rx="560" ry="260" fill="url(#po)"/>'
defs+='<radialGradient id="po"><stop offset="0" stop-color="#ff8a2a" stop-opacity=".42"/><stop offset="1" stop-color="#ff8a2a" stop-opacity="0"/></radialGradient>'
slab(0,2400,1600,c='#2a7ac8'); rail(0,2300,200,(330,2060),'#4aa8ff',((820,1420),))
fw=''; fg=''
for j in range(4):   # 巨型六角防火牆：中央破洞
    for i in range(12):
        x=300+i*150+(j%2)*75; y=85-j*126; r_=math.hypot((x-1120)/1.35,y+130)
        if r_<215 or x>2080: continue
        hot=r_<330; c1=ch(['#ff9a3c','#d8702a']) if hot else ch(['#2a6cae','#245a94','#3a86cc']); fw+=D(HX(x,y,84),c1,S(11))+D(HX(x,y,56),mix(c1,'#081428',.55),S(5))+L(f'M{x-58} {y-40}L{x} {y-74}L{x+58} {y-40}',mix(c1,'#ffffff',.45),6)
        if rnd()<.4 and not (1500<x<2240 and y>-90): fg+=D(HX(x,y,30),'#ffb860' if hot else '#4aa8ff','opacity=".85"')
top+=fw; gl+=fg
for a in range(0,360,30):  # 裂痕
    t=math.radians(a+U(-8,8))
    if -130+225*math.sin(t)<-270: continue
    q=f'M{1120+300*math.cos(t):.0f} {-130+225*math.sin(t):.0f}l{math.cos(t)*70+U(-30,30):.0f} {math.sin(t)*60:.0f} {math.cos(t)*70:.0f} {math.sin(t)*50+U(-24,24):.0f}'; gl+=L(q,'#ffe28a',8)
top+=cub(900,-300,1340,80,18,('#ff9a3c','#7a3418','#d8702a'))
top+=LED(1560,-20,620,128,'#081a34'); gl+=T(1870,70,'防火牆失效',84,'#ff9a3c')
# 西側大門：來自第 1 關
side(0,200,1600,1,'#4aa8ff'); wal+=D('M-20 560h250v700H-20z','#0b1626',S(14))+D('M-50 510h300v66H-50z','#386880',S(12))+R(-40,516,280,13,'#a0dcec')+D('M-50 1240h300v66H-50z','#386880',S(12))+D('M20 590h170v110H20z','#2f5a74',S(9))+D('M20 1120h170v110H20z','#2f5a74',S(9))
gl+=''.join(T(105,810+i*110,t,92,'#c79bff') for i,t in enumerate('高架橋'))+R(196,590,10,640,'#8f6cf0')
# ========== 2-2 資料交換區：輸送軌＋旋轉交換環 ==========
x0,y0,x1,y1=Z[1]; d=floor(1); A_=COL[1]; ANIM['belt']=[[2430,700,5170,1],[2430,1500,5170,-1]]
for y,s in ((700,1),(1500,-1)):   # 地板內嵌的資料軌
    d+=R(x0,y-96,x1-x0,192,'#06161a')+R(x0,y-96,x1-x0,16,'#2c7a80')+R(x0,y+80,x1-x0,16,'#1d5a62')+R(x0,y-80,x1-x0,6,K)+R(x0,y+74,x1-x0,6,K)
    for x in range(x0+30,x1-60,110): d+=D(f'M{x} {y-56}l{s*46} 56 {-s*46} 56h{s*30}l{s*46}-56 {-s*46}-56z','#3dffd8','opacity=".20"')
    d+=L(f'M{x0} {y-88}H{x1}M{x0} {y+88}H{x1}',A_,4,.6)
cx,cy=3800,1100; ANIM['hub']=[cx,cy]
for x in (3300,4300): d+=R(x-60,796,120,608,'#06161a')+R(x-60,796,10,608,'#2c7a80')+R(x+50,796,10,608,'#1d5a62')+''.join(D(f'M{x-34} {y}l34 30 34-30v26l-34 30-34-30z',A_,'opacity=".24"') for y in range(830,1370,90))
d+=C_(cx+10,cy+18,404,'#020a0c','opacity=".7"')+C_(cx,cy,400,'#174a50',S(14))+C_(cx,cy,372,'#0c2a30',S(6))+C_(cx,cy,330,'none','stroke="#2a8a90" stroke-width="40" stroke-dasharray="128 45"')+C_(cx,cy,262,'#123c42',S(9))+C_(cx,cy,222,'none',f'stroke="{A_}" stroke-width="10" opacity=".7" stroke-dasharray="90 26"')
d+=''.join(D(f'M0 -190l52 64h-30v84h-44v-84h-30z',A_,f'opacity=".42" transform="translate({cx} {cy}) rotate({a})"') for a in (0,90,180,270))+D(HX(cx,cy,60),'#0a2026',S(8))+D(HX(cx,cy,42),A_,'opacity=".55"')
for x,y,t in ((2700,1000,'A'),(4900,1000,'B'),(2700,1840,'C'),(4900,1840,'D'),(2700,440,'E'),(4900,440,'F')): d+=T(x,y+80,t,250,A_,.17,f='DejaVu Sans Mono')
for x in (2990,4610): d+=''.join(R(x+k*26,900,12,400,A_,f'opacity="{.10+.05*(k%2)}"') for k in range(5))
flo+=d+glow(1,(3800,1100,800,620),(3000,260,500,240),(4700,260,500,240))
slab(2300,3600,2000,c='#1f9a90'); slab(4000,5400,2000,c='#1f9a90'); rail(2300,5400,200,(2700,4950),A_)
X,Y=3800,-70   # 地標：立體交換環＋機械手臂
top+=D(f'M{X-240} 120h480l50 66h-580z','#2f5a74',S(12))+R(X-220,126,440,12,'#a0dcec'); h_=f'<ellipse cx="{X}" cy="{Y}" rx="560" ry="250" fill="#3dffd8" opacity=".10"/>'
for rx,ry,w,q,da in ((560,250,16,A_,'260 40'),(450,190,9,'#4aa8ff','120 34'),(620,290,6,'#8affea','40 30')): h_+=f'<ellipse cx="{X}" cy="{Y}" rx="{rx}" ry="{ry}" fill="none" stroke="{q}" stroke-width="{w}" stroke-dasharray="{da}"/>'
for k in range(10):
    t=math.tau*k/10; u,v=X+560*math.cos(t),Y+250*math.sin(t); s=34+16*math.sin(t); h_+=D(f'M{u:.0f} {v-s:.0f}l{s} {s*.5:.0f}v{s}l{-s} {s*.5:.0f} {-s} {-s*.5:.0f}v{-s}z',ch([A_,'#4aa8ff','#8affea']),S(6))+L(f'M{u:.0f} {v:.0f}L{X} {Y}','#8affea',3,.35)
gl+=h_; top+=LED(X-400,-140,800,176,'#06222a'); gl+=T(X,-12,'資料交換區',134,'#8affea')
for s,x in ((1,3010),(-1,4590)):
    pt=[(x,150),(x-s*60,-90),(x+s*110,-270),(x+s*250,-190)]; q='M'+'L'.join(f'{a} {e}' for a,e in pt); top+=R(x-80,110,160,80,'#28506a',S(11))+L(q,K,78)+L(q,'#e0a02a',54)+L(q,'#ffdc8a',9)+''.join(C_(a,e,40,'#24485c',S(9))+C_(a,e,15,'#78b8d0') for a,e in pt[1:])+D(f'M{pt[3][0]-50} {pt[3][1]+36}h100l14 70h-30l-14-34h-40l-14 34h-30z','#24485c',S(8)); gl+=R(pt[3][0]-34,pt[3][1]+114,68,60,A_,S(6))
# ========== 2-3 加密通道：滿地密文與大鎖 ==========
x0,y0,x1,y1=Z[2]; d=floor(2); A_=COL[2]; q=''
random.seed(9); HEXS='0123456789ABCDEF'
for x in range(x0+70,x1-60,92):
    for k,y in enumerate(range(y0+80,y1-20,62)): q+=T(x,y,ch(HEXS)+ch(HEXS),44,ch([A_,'#c03a6a','#8a3a9a']),round(U(.12,.38),2),f='DejaVu Sans Mono')
d+=q; cx,cy=3700,2920; ANIM['lock']=[cx,cy]
d+=C_(cx,cy,470,'#1a0c1c','opacity=".88"')+C_(cx,cy,470,'none',f'stroke="{A_}" stroke-width="16" opacity=".75" stroke-dasharray="210 36"')+C_(cx,cy,420,'none',f'stroke="{A_}" stroke-width="5" opacity=".6"')+lock(cx,cy+10,4.1,'#7a2248','#b84a74','#6a3a60',4)
for a,e in ((2650,2250),(4750,2250),(2650,3550),(4750,3550)): # 四角鎖鏈
    t=math.atan2(e-cy,a-cx); n=int((math.hypot(a-cx,e-cy)-470)/62)
    for k in range(n): u,v=cx+(505+k*62)*math.cos(t),cy+(505+k*62)*math.sin(t); d+=f'<g transform="translate({u:.0f} {v:.0f}) rotate({math.degrees(t):.0f})">'+(f'<rect x="-42" y="-24" width="84" height="48" rx="24" fill="none" stroke="{K}" stroke-width="28"/><rect x="-42" y="-24" width="84" height="48" rx="24" fill="none" stroke="#a8507a" stroke-width="13"/>' if k%2==0 else R(-42,-12,84,24,'#7a3458',S(7)))+'</g>'
flo+=d+glow(2,(3700,2900,900,640))
solid(2300,3600,2040,2200,'#6a2a5a'); solid(4000,5400,2040,2200,'#6a2a5a'); slab(2400,5000,3600,c='#8a3a6a'); side(2400,2200,3600,1,'none')
for x,t in ((2660,'你的檔案'),(4060,'已被加密')): top+=LED(x,2052,860,136,'#2a0814'); gl+=T(x+430,2154,t,106,'#ff5a80')
for y in (2330,2650,2970,3290): wal+=R(2404,y,150,230,'#2a1428',S(9))+R(2404,y,150,16,'#8a4a7a'); gl+=lock(2479,y+118,.95,'#ff4a7a','#ffa0bc','#ff7aa0',7)
# ========== 2-4 加密勒索母體：金庫大門＋倒數 ==========
x0,y0,x1,y1=Z[3]; d=floor(3); A_=COL[3]; cx,cy=6600,3300; ANIM['vault']=[cx,cy]
ends=[(5040,2240),(6000,2230),(7300,2230),(8160,2240),(8160,4360),(7250,4370),(5950,4370),(5040,4360)]; ANIM['chain']=[]
def chain(a,e,f,g,z=1):
    t=math.atan2(g-e,f-a); n=int(math.hypot(f-a,g-e)/(74*z)); s=''
    for k in range(n+1):
        s+=f'<g transform="translate({a+k*74*z*math.cos(t):.0f} {e+k*74*z*math.sin(t):.0f}) rotate({math.degrees(t):.0f}) scale({z})">'+(f'<rect x="-52" y="-30" width="104" height="60" rx="30" fill="none" stroke="{K}" stroke-width="34"/><rect x="-52" y="-30" width="104" height="60" rx="30" fill="none" stroke="#b07a24" stroke-width="17"/><path d="M-26 -34h52" stroke="#ffdc8a" stroke-width="6"/>' if k%2==0 else R(-50,-14,100,28,'#8a5a1a',S(8))+R(-44,-10,88,6,'#e0b050'))+'</g>'
    return s
for a,e in ends: t=math.atan2(e-cy,a-cx); f,g=cx+860*math.cos(t),cy+860*math.sin(t); d+=chain(round(f),round(g),a,e); ANIM['chain'].append([round(f),round(g),a,e])
d+=C_(cx+14,cy+24,852,'#060406','opacity=".7"')+C_(cx,cy,846,'#5a4220',S(18))+C_(cx,cy,800,'#2c2118',S(8))+C_(cx,cy,700,'#3c2e1c',S(12))+C_(cx,cy,690,'none','stroke="#a07028" stroke-width="7" opacity=".8"')
for k in range(24): t=math.tau*k/24; u,v=cx+752*math.cos(t),cy+752*math.sin(t); d+=C_(u,v,30,'#a87828',S(9))+C_(u-7,v-8,10,'#ffe28a')
for k in range(8): d+=f'<g transform="translate({cx} {cy}) rotate({k*45+22.5})">{D("M-50 -670h100l22 260H-72z","#281e16",S(8))}{R(-30,-650,60,12,"#a07028")}{R(-16,-620,32,170,"#5a4220",S(5))}</g>'
d+=C_(cx,cy,400,'#4a3620',S(12))+C_(cx,cy,372,'none',f'stroke="{A_}" stroke-width="11" opacity=".65" stroke-dasharray="116 30"')+C_(cx,cy,300,'#231a14',S(9))+lock(cx,cy-6,2.7,'#c08a2a','#ffdc8a','#a89a80',5)
flo+=d+glow(3,(cx,cy,1300,1000)); flo+=f'<rect x="{x0}" y="{y0}" width="{x1-x0}" height="{y1-y0}" fill="#0a0608" opacity=".16"/>'
slab(4800,8400,4400,c='#d8942a'); side(4800,3600,4400,1,A_); side(8200,2200,4400,-1,A_)
# 勒索倒數螢幕：北邊有岔路房間，改掛在牆上
slab(5200,6600,2000,c='#6a9a34'); slab(7000,8200,2000,c='#6a9a34'); solid(5400,6600,2040,2200,'#d8942a'); solid(7000,8400,2040,2200,'#d8942a')
top+=LED(5480,2046,1040,150,'#1c0a08')+LED(7080,2046,1240,150,'#1c0a08'); gl+=T(6040,2156,'檔案永久刪除倒數',96,'#ffc94a')+lock(5556,2122,.72,'#ffb42a','#ffe28a','#ffd070',8); ANIM['timer']=[7700,2164]
# ========== 岔路 廢棄備援線：巨大備份磁帶 ==========
x0,y0,x1,y1=Z[4]; d=floor(4); A_=COL[4]; ANIM['reel']=[]
for x in (6120,7280):
    cy=1230; ANIM['reel'].append([x,cy]); d+=C_(x+12,cy+18,436,'#040604','opacity=".7"')+C_(x,cy,430,'#3a4a34',S(14))+C_(x,cy,398,'#1a2218',S(8))+C_(x,cy,330,'#2c2018',S(9))+''.join(C_(x,cy,r_,'none','stroke="#5a4028" stroke-width="5" opacity=".7"') for r_ in range(200,330,22))
    d+=''.join(f'<g transform="translate({x} {cy}) rotate({a})">{D("M-52 -120L-96 -372Q0 -404 96 -372L52 -120Q0 -146 -52 -120z","#46583e",S(9))}{D("M-40 -140L-74 -352Q-40 -362 -20 -364L-14 -150z","#6a8258")}</g>' for a in (0,120,240))+C_(x,cy,120,'#6a8258',S(11))+C_(x,cy,48,'#0c100a',S(7))+C_(x,cy,420,'none',f'stroke="{A_}" stroke-width="8" opacity=".5" stroke-dasharray="120 50"')
d+=L('M6120 800Q6700 640 7280 800',K,44)+L('M6120 800Q6700 640 7280 800','#5a4028',28)+L('M6120 1660Q6400 1760 6560 1700',K,44)+L('M6120 1660Q6400 1760 6560 1700','#5a4028',28)+L('M7280 1660Q7060 1770 6860 1690',K,44)+L('M7280 1660Q7060 1770 6860 1690','#5a4028',28)   # 斷掉的磁帶
for k,(y,q) in enumerate(((560,'#4a6a2a'),(620,'#7a4a2a'))): d+=L(f'M5400 {y}H{6300+k*90}q60 0 70 40M8000 {y}H{6960-k*60}q-60 0 -80 46',K,40)+L(f'M5400 {y}H{6300+k*90}q60 0 70 40M8000 {y}H{6960-k*60}q-60 0 -80 46',q,24)
d+=T(6700,1130,'備援',130,A_,.30)+T(6700,1290,'OFFLINE',96,A_,.30,f='DejaVu Sans Mono')+cub(6560,1640,6860,1780,16,('#5a4028','#9ae04a','#2c2018'))
for x,y,s_ in ((x0+30,y1-30,-1),(x1-30,y1-30,-1)):   # 蜘蛛網狀的灰線
    sx=1 if x<6000 else -1; d+=''.join(L(f'M{x} {y}l{sx*330*math.cos(t):.0f} {-330*math.sin(t):.0f}','#c8d8b8',4,.28) for t in (.05,.4,.78,1.16,1.52))+''.join(L('M'+'L'.join(f'{x+sx*r_*math.cos(t):.0f} {y-r_*math.sin(t):.0f}' for t in (.05,.4,.78,1.16,1.52)),'#c8d8b8',4,.28) for r_ in (90,180,270))
flo+=d+glow(4,(6700,1200,1300,760)); rail(5400,8200,400,(5560,7860),A_)
X,Y=6700,60; top+=D(f'M{X-760} {Y-260}h1520l40 40v420h-1600v-420z','#3a4a34',S(16))+R(X-770,Y-246,1540,16,'#8aa878')+D(f'M{X-700} {Y-200}h1400v330h-1400z','#10160e',S(10))   # 地標：磁帶機
for s_ in (-1,1): top+=C_(X+s_*500,Y-40,140,'#4a5c40',S(12))+C_(X+s_*500,Y-40,108,'#2c2018',S(7))+''.join(f'<g transform="translate({X+s_*500} {Y-40}) rotate({a})">{R(-13,-104,26,76,"#6a8258",S(5))}</g>' for a in (20,140,260))+C_(X+s_*500,Y-40,34,'#8aa878',S(7)); ANIM['reel'].append([X+s_*500,Y-40,108])
gl+=T(X,Y-60,'廢棄備援線',110,A_)+T(X,Y+44,'最後備份　3650 天前',58,'#ffb03a'); top+=''.join(R(X-690+k*76,Y+146,48,22,'#6a8258' if k%3 else '#ffb03a',S(4)) for k in range(19))
side(5200,200,1000,1,'none') if False else None; side(8000,400,2000,-1,A_)
wal+=D('M8160 2920h260v760h-260z','#1c1440',S(14))+D('M8190 2960h200v320h-200z','#4a34a0',S(10))+D('M8190 3320h200v320h-200z','#4a34a0',S(10))+D('M8130 2880h310v64h-310z','#6a4ad0',S(12))+R(8140,2886,290,14,'#c8b0ff')+D('M8130 3660h310v64h-310z','#6a4ad0',S(12)); gl+=''.join(T(8290,3070+i*172,t,86,'#c8a8ff') for i,t in enumerate('伺服器塔'))+R(8164,2960,10,680,'#a07cff')
# ---- 牆與閘門 ----
wal+=R(2194,200,212,110,'#1a3444',S())
side(2200,200,800,-1,'#4aa8ff'); side(2200,1200,1600,-1,'#4aa8ff'); side(5200,200,1000,-1,'#3dffd8'); side(5200,1400,2000,-1,'#3dffd8'); side(4800,2200,2800,-1,'none'); side(4800,3200,3600,-1,'none')
gate(2200,800,1); gate(3600,2000,0); gate(4800,2800,1)
_g=gl; gl=''; gate(5200,1000,1); gate(6600,2000,0); gl=_g+gl.replace('#3dffb0','#ff9a3c')
flo+=''.join(f'<rect x="{a}" y="{b}" width="{c-a}" height="{e-b}" fill="#05070f" opacity="{o}"/>' for (a,b,c,e),o in zip(Z,(.16,.2,.1,.08,.22)))
body=und+flo+wal+top+gl
json.dump(ANIM,open('l2/anim.json','w'))
lsvg=lambda b:f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{X0} {Y0_} {WW} {HH}" width="{WW}" height="{HH}"><defs>{defs}</defs>{b}</svg>'
if __name__=='__main__':
    a=png('lv',lsvg(body)); g=png('lvg',lsvg(gl)); import numpy as np; q=Image.new('RGB',g.size); q.paste(g,mask=g.split()[3]); q=q.resize((WW//8,HH//8),Image.BILINEAR)
    h=np.maximum(np.asarray(q.filter(ImageFilter.GaussianBlur(1.6))).astype('f4')*.5,np.asarray(q.filter(ImageFilter.GaussianBlur(5))).astype('f4')*.9); m=h.max(2); h=h/np.maximum(m,1)[...,None]*255
    a.alpha_composite(Image.fromarray(np.dstack([h,np.minimum(m*.8,255)]).astype('u1')).resize(a.size,Image.BILINEAR)); a.save('l2/level.png')
    o=Image.new('RGBA',a.size,'#1c5a68'); o.alpha_composite(a); o=o.convert('RGB'); o.resize((2300,1350),Image.LANCZOS).save('l2/level_view.png')
    print('地板亮度',[round(ImageStat.Stat(o.crop((z[0]+400,z[1]+400,z[2]+400,z[3]+400)).convert('L')).mean[0]) for z in Z])
