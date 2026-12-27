import sys; sys.path.insert(0,'/home/claude/art')
"""第 1 關整張橋面：四個區，100px = 1 單位，透明處看得到城市。原點往左上多留 400px。"""
import deck as K_
from deck import *
random.seed(21); M=400; LW,LH=9200,3600
C='/home/claude/repo/Assets/_Project/Data/Maps/level1.txt'; MAP=[l.rstrip('\n') for l in open(C)]
Z=[(200,2000,2600,3400),(2800,1800,5400,3400),(3200,200,5600,1600),(5800,200,9000,2400),(5600,2600,8400,3800)]
COL=['#c79bff','#2fd8ff','#ff9a3c','#ff5fb0','#4dffa0']
HB='M0 65L50 28 115 40 150 4 230 26 280 0 345 22 370 78 402 110 352 146 326 204 252 188 200 210 138 182 80 218 36 166 -16 140Z'
glass=[(1560,2960,600,300),(5890,1000,560,400),(8260,1000,560,400)]
holes=[(420,3060,.8,.8),(3420,300,1,.95),(6050,1850,1.1,1),(8380,1880,1.1,1),(7560,3380,.9,.85)]
CH='M4650 150L4710 290 4640 420 4720 560 4660 700 4730 860 4650 1010 4720 1160 4640 1300 4700 1450 4650 1660H5120L5170 1500 5140 1350 5190 1190 5140 1040 5185 900 5140 750 5190 600 5145 440 5180 290 5130 150Z'
import base64 as b64
IM=lambda n,x,y,w,a=0:f'<image x="{x}" y="{y}" width="{w}" height="{w}" transform="rotate({a} {x+w/2} {y+w/2})" href="data:image/png;base64,{b64.b64encode(open("cover/"+n+".png","rb").read()).decode()}"/>'
gp=lambda x,y,w,h:f'M{x+50} {y}H{x+w}V{y+h-50}L{x+w-50} {y+h}H{x}V{y+50}Z'
defs='<linearGradient id="dk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#232843"/><stop offset=".4" stop-color="#1a1e34"/><stop offset="1" stop-color="#15182b"/></linearGradient><mask id="k" maskUnits="userSpaceOnUse" x="-400" y="-400" width="10000" height="4700"><rect x="-400" y="-400" width="10000" height="4700" fill="#fff"/>'+''.join(D(gp(*g),'#000') for g in glass)+''.join(f'<g transform="translate({x} {y}) scale({a} {b})">{D(HB,"#000")}</g>' for x,y,a,b in holes)+D(CH,'#000')+'</mask>'
for i,(a,b,c) in enumerate((('#2c2450','#1f1b3a','#18162e'),('#33283a','#241d2e','#1c1726'),('#37232e','#281a28','#1e1520'),('#2e1f4c','#20163a','#18112c'),('#18352e','#122622','#0e1c1a'))): defs+=f'<linearGradient id="dk{i}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{a}"/><stop offset=".45" stop-color="{b}"/><stop offset="1" stop-color="{c}"/></linearGradient>'
for i,c in enumerate(COL): defs+=f'<radialGradient id="p{i}"><stop offset="0" stop-color="{c}" stop-opacity=".30"/><stop offset=".55" stop-color="{c}" stop-opacity=".10"/><stop offset="1" stop-color="{c}" stop-opacity="0"/></radialGradient>'
defs+=f'<clipPath id="hc"><path d="{HB}"/></clipPath><mask id="hw"><rect x="-50" y="-50" width="520" height="320" fill="#fff"/><g transform="translate(6 36)">{D(HB,"#000")}</g></mask>'
und='';flo='';wal='';gl='';N=[0]
T=lambda x,y,t,s,c,o=1,a='middle',f='Noto Sans CJK TC':f'<text x="{x}" y="{y}" font-family="{f}" font-weight="900" font-size="{s}" fill="{c}" opacity="{o}" text-anchor="{a}">{t}</text>'
def cub(x0,y0,x1,y1,n,cs=('#4a5186','#30365a','#8f6cd0','#2a8fb4')): return ''.join(R(U(x0,x1),U(y0,y1),s,s,ch(cs),S(3)) for s in [U(6,22) for _ in range(n)])
def slab(x0,x1,y,h=170,c='#2a9fc0'):
    """南緣：矮牆頂＋橋板側面"""
    global wal,gl,und
    und+=D(f'M{x0} {y+60}H{x1}V{y+60+h}H{x0}Z','#1a1d36',S())+R(x0,y+60+h*.55,x1-x0,h*.45,'#111327')+R(x0,y+72,x1-x0,8,'#3a4170')
    for x in range(int(x0)+40,int(x1)-60,220): und+=D(f'M{x} {y+90}h120l-16 {h*.5:.0f}h-88z','#232848',S(4))+R(x+42,y+104,36,7,'#0b0d19')
    wal+=R(x0,y,x1-x0,62,'#434a7a',S())+R(x0,y,x1-x0,10,'#7580c0')+R(x0,y+40,x1-x0,22,'#262b4a')
    for x in range(int(x0)+30,int(x1),130): wal+=R(x,y+12,22,30,'#30365a',S(4))
    gl+=R(x0,y+50,x1-x0,5,c)
def side(x,y0,y1,s,c):
    """左右矮牆；s=1 內側在右"""
    global wal,gl
    X=x+(90 if s>0 else 0); wal+=R(x,y0-100,200,y1-y0+162,'#1b1f38',S())+R(X,y0-100,110,y1-y0+162,'#3a4170',S(5))+R(X+(12 if s>0 else 84),y0-96,14,y1-y0+154,'#7580c0')
    for y in range(int(y0)-60,int(y1),150): wal+=R(X+20,y,70,54,'#4a5186',S(5))+R(X+20,y,70,16,'#8590d0')+R(X+20,y+54,70,14,'#171a30')
    ox=x if s<0 else x; wal+=R(x+(10 if s>0 else 120),y0-80,70,y1-y0+120,'#232848',S(4))
    gl+=R(X+(98 if s>0 else 6),y0-90,5,y1-y0+140,c)
def rail(x0,x1,yb,lamps,c,gaps=()):
    """北側護欄，yb = 地板上緣"""
    global wal,gl
    y=yb-110; a=x0
    wal+=R(x0,y-14,x1-x0,46,'#434a7a',S())+R(x0,y-14,x1-x0,10,'#7580c0')+R(x0,y+32,x1-x0,34,'#171a30',S())+R(x0,y+66,x1-x0,44,'#262b48')+R(x0,y+66,x1-x0,5,'#4a5384')+R(x0,y+106,x1-x0,5,K)
    for x in range(int(x0),int(x1)-150,480): wal+=R(x+60,y+74,150,26,'#0c0e1c',S(4))+''.join(R(x+68+i*14,y+76,7,22,'#3a4168') for i in range(10))
    segs=[]; 
    for g0,g1 in list(gaps)+[(x1,x1)]: segs.append((a,g0)); a=g1
    for s0,s1 in segs:
        if s1-s0<60: continue
        for x in range(int(s0)+20,int(s1)-10,130): wal+=R(x-6,y-20,30,18,'#30365a',S(5))+R(x,y-92,18,80,'#3b4177',S(5))+R(x+1,y-90,5,74,'#8590d0')
        wal+=R(s0,y-106,s1-s0,22,'#5a63a4',S(5))+R(s0,y-105,s1-s0,6,'#a6b0ea')+R(s0,y-56,s1-s0,11,'#3b4177',S(4))
    for g0,g1 in gaps:   # 斷裂的護欄
        for q,s in ((g0,1),(g1,-1)): wal+=L(f'M{q} {y-95}q{s*50} 6 {s*64} 60',K,20)+L(f'M{q} {y-95}q{s*50} 6 {s*64} 60','#5a63a4',11)+L(f'M{q} {y-50}q{s*30} 4 {s*40} 40',K,13)+L(f'M{q} {y-50}q{s*30} 4 {s*40} 40','#3b4177',6)
        wal+=cub(g0,y-170,g1,y+10,14); gl+=''.join(R(U(g0,g1),U(y-220,y-20),9,9,'#ff9a3c') for _ in range(5))
    gl+=R(x0,y+16,x1-x0,5,c)
    for x in lamps:
        wal+=D(f'M{x-34} {y+34}l8-34h52l8 34z','#30365a',S())+D(f'M{x-13} {y+4}L{x-8} {y-330}h16L{x+13} {y+4}Z','#343b6a',S())+R(x-8,y-320,5,310,'#6f7bc0')+D(f'M{x-96} {y-346}h192l-18 26h-156Z','#4a5186',S())+L(f'M{x-88} {y-340}h176','#98a3e0',4); gl+=R(x-70,y-318,140,8,c)
def board(x,yb,w,t1,t2,c):
    global wal,gl
    y=yb-440; wal+=R(x+30,y+90,16,250,'#343b6a',S())+R(x+w-46,y+90,16,250,'#343b6a',S())+R(x,y,w,130,'#10213a',S(9))+R(x,y,w,9,'#5a63a4'); gl+=T(x+w/2,y+62,t1,46,c)+T(x+w/2,y+108,t2,30,'#ffd9a0')
def free(x0,x1,y0,y1,w,h):
    for _ in range(60):
        x,y=U(x0,x1),U(y0,y1)
        if math.hypot(x+w/2-7400,y+h/2-1300)<760: continue
        if 4500<x+w and x<5320 and y<1700: continue
        if any(x<a+c+40 and x+w>a-40 and y<b+d+40 and y+h>b-40 for a,b,c,d in glass+[(a,b,400*c,220*d) for a,b,c,d in holes]+[(2000,3090,560,120),(3360,1340,560,120)]): continue
        return x,y
    return x0,y0
def floor(i):
    global flo
    x0,y0,x1,y1=Z[i]; w,h=x1-x0,y1-y0; d=R(x0,y0,w,h,f'url(#dk{i})')
    for _ in range(int(w*h/2.2e5)): x,y,a,b=U(x0,x1-330),U(y0+60,y1-110),U(120,330),U(40,110); d+=D(f'M{x:.0f} {y:.0f}l{a:.0f} {U(-8,8):.0f} {U(-14,14):.0f} {b:.0f} {-a:.0f} {U(-8,8):.0f}z',ch(['#14172a','#1f2440','#191d33']),'opacity=".6"')
    for _ in range(int(w*h/5e3)): d+=R(U(x0,x1),U(y0,y1),U(2,7),2,ch(['#2c3254','#0f1120']),'opacity=".55"')
    for x in range(x0+640,x1-200,640):
        d+=R(x-13,y0,30,h,'#080a13')+R(x-19,y0,7,h,'#363d66')+R(x+16,y0,7,h,'#252a48')
        for y in range(y0,y1,38): d+=R(x-13,y,17,12,'#2c3254')+R(x+1,y+19,16,12,'#2c3254')
    d+=worn(x0,y0+34,w,8,'#6a74a8',.4,int(w/60))+worn(x0,y1-104,w,8,'#a8642c',.5,int(w/60))
    d+=f'<clipPath id="z{i}"><rect x="{x0}" y="{y0}" width="{w}" height="{h}"/></clipPath><g clip-path="url(#z{i})">'+''.join(D(f'M{x} {y1}l34-58h26l-34 58z','#a8642c','opacity=".26"') for x in range(x0-20,x1,64))+R(x0,y1-66,w,5,K)+'</g>'
    for _ in range(int(w*h/(1.1e5 if i==2 else 2.6e5))): d+=crack(U(x0+60,x1-160),U(y0+80,y1-140),7 if i==2 else 5)
    for _ in range(int(w*h/9e5)): d+=hatch(*free(x0+60,x1-220,y0+90,y1-260,150,84),ch([100,130,150]),ch([70,84]))
    for _ in range(int(w*h/7e5)): N[0]+=1; X,Y=free(x0+30,x1-350,y0+80,y1-240,320,80); d+=puddle(X+160,Y+40,U(100,155),U(26,40),ch([COL[i],'#2fd8ff','#ff5a8a']),N[0])
    return d
DIM='#7f88bb'
def lane(x0,x1,y): return ''.join(worn(x,y,170,14,DIM,.4) for x in range(x0+60,x1-170,330))
def foot(x,y,n,dx,dy):
    s=''
    for i in range(n):
        t=i/(n-1); X=x+i*dx; Y=y+i*dy+(16 if i%2 else -16)
        if t<.55: s+=f'<g transform="translate({X:.0f} {Y:.0f}) rotate({math.degrees(math.atan2(dy,dx))+90:.0f})" opacity="{.7-t*.6:.2f}"><path d="M-9 -20q9-8 18 0l3 20h-24z" fill="#8f6cd0"/><path d="M-10 6h20l-1 12q-9 6-18 0z" fill="#8f6cd0"/></g>'
        for _ in range(i+1): q=U(4,10); s+=R(X+U(-26,26)*(.4+t),Y+U(-20,20)*(.4+t),q,q,ch(['#9a7ae0','#3fa8a8']),f'opacity="{U(.35,.7):.2f}"')
    return s
rift='';top='';ANIM=dict(chev=[],cable=[])
LED=lambda x,y,w,h,c='#0d1226':D(f'M{x+16} {y}h{w-32}l16 16v{h-32}l-16 16h{-w+32}l-16-16v{-h+32}z',c,S(11))+D(f'M{x+22} {y+9}h{w-44}','none','stroke="#6a74ae" stroke-width="5"')
def pylon(x,y0,y1,c,w=96):
    global top,gl
    top+=D(f'M{x-w*.72} {y1}L{x-w/2} {y0}h{w}L{x+w*.72} {y1}Z','#2c3258',S(11))+D(f'M{x-w*.72} {y1}L{x-w/2} {y0}h{w*.3}L{x-w*.36} {y1}Z','#5a63a4')
    for y in range(int(y0)+60,int(y1)-40,120): top+=R(x-w*.62,y,w*1.24,18,'#6a74ae',S(6))
    gl+=R(x+w*.08,y0+20,10,y1-y0-50,c)
# ========== 1-1 匝道入口 ==========
x0,y0,x1,y1=Z[0]; d=floor(0)
d+=R(x0,2440,x1-x0,520,'#8a6ae0','opacity=".07"')+worn(x0,2432,x1-x0,12,'#a88cf0',.5,30)+worn(x0,2958,x1-x0,12,'#a88cf0',.5,30)
for k in range(6):
    x=330+k*370; q=f'M{x} 2500h130l170 200-170 200h-130l170-200z'; ANIM['chev'].append([x,2500]); d+=D(q,'#2fd8ff','opacity=".17"')+D(q,'none','stroke="#2fd8ff" stroke-width="6" opacity=".45"')
for x in range(260,2600,120):
    for y in (2414,2990): d+=f'<circle cx="{x}" cy="{y}" r="9" fill="{K}"/><circle cx="{x}" cy="{y}" r="5" fill="#a88cf0" opacity=".8"/>'
d+=T(2290,3240,'入口',170,'#c79bff',.38)+lane(x0,x1,2250)+foot(2380,2180,10,-86,34)
for o in (0,36): d+=L(f'M260 {3080+o}Q900 {3060+o} 1300 {2960+o}T2500 {2300+o}','#0a0c17',13,.6)
flo+=d+''.join(f'<ellipse cx="{x}" cy="2110" rx="440" ry="190" fill="url(#p{k})"/>' for x,k in ((560,0),(1400,1),(2250,0)))
und+=R(-400,2160,620,1080,'#211c3e',S())+''.join(lane(-400,230,y) for y in (2500,2850))+''.join(D(f'M-400 {y}h620v14h-620z','#5a4a94',S(4)) for y in (2160,3226))
und+=''.join(IM('car',x,y,215) for x,y in ((-395,2210),(-190,2230),(-300,2520),(-400,2850),(-200,2890)))
gl+=''.join(R(x,y,20,34,'#ff3a5a') for x,y in ((-388,2330),(-183,2350),(-293,2640),(-393,2970),(-193,3010)))
slab(0,2800,3400,c='#8f6cf0'); rail(0,2700,2000,(330,2440),'#8f6cf0'); side(0,2000,3400,1,'#8f6cf0')
pylon(640,1440,1960,'#c79bff'); pylon(2040,1440,1960,'#c79bff')
top+=R(560,1500,1560,44,'#4a5186',S(10))+R(560,1716,1560,36,'#3a4170',S(10))+''.join(L(f'M{x} 1716L{x+90} 1544 {x+180} 1716','#5a63a4',12) for x in list(range(700,900,180))+list(range(1760,1960,180)))
top+=LED(900,1470,880,250); gl+=T(1340,1600,'匝 道 入 口',122,'#8ff0ff')+T(1340,1680,'H-01　往 資料核心 →',52,'#c79bff')
top+=LED(1000,1744,680,84,'#2a0d1c'); gl+=T(1340,1806,'全線封鎖　禁止進入',52,'#ff5a6a')
for x in (740,1900): top+=R(x,1752,70,176,'#14172c',S(9)); gl+=f'<circle cx="{x+35}" cy="1784" r="21" fill="#ff3a4a"/>'; top+=''.join(f'<circle cx="{x+35}" cy="{y}" r="21" fill="#2a2f50"/>' for y in (1838,1892))
for y in (2130,2400,2670,2940,3170): wal+=D(f'M14 {y}h172v130H14z','#51466c',S(8))+D(f'M14 {y}h172v36H14z','#9a86d0')+''.join(D(f'M{x} {y+110}l30-56h28l-30 56z','#ff9a3c') for x in (24,80,132))+R(88,y-40,22,44,'#2a2f50',S(5)); gl+=R(88,y-40,22,18,'#ff5a4a')
# ========== 1-2 收費站封鎖 ==========
x0,y0,x1,y1=Z[1]; d=floor(1); A_='#ffb03a'
for k in range(4):
    y=1800+k*400; c=y+190
    d+=R(x0,y,x1-x0,380,A_,f'opacity="{.055 if k%2 else .10}"')+R(x0,y+380,x1-x0,20,'#0f0b16')+''.join(D(f'M{x} {y+398}l16-16h34l-16 16z',A_,'opacity=".55"') for x in range(x0,x1-40,84))
    d+=T(4900,c+92,str(k+1),270,A_,.42,f='DejaVu Sans Mono')+f'<rect x="4778" y="{y+50}" width="244" height="280" rx="26" fill="none" stroke="{A_}" stroke-width="9" opacity=".42"/>'
    d+=R(5110,y+14,34,352,'#ffe2b0','opacity=".62"')+D(f'M3930 {c-34}h190v-40l96 74-96 74v-40h-190z',A_,'opacity=".32"')
    d+=T(3440,c+48,('減速','停車','繳費','封鎖')[k],140,'#ffe2b0' if k<3 else '#ff5a5a',.36)
for y in (2200,2600,3000): d+=D(f'M4250 {y-62}h560l44 50-44 50h-560l-44-50z','#3a3040',S(9))+D(f'M4250 {y-62}h560l20 22h-600z','#5a4c5c')+''.join(D(f'M{x} {y+36}l22-30h30l-22 30z',A_) for x in (4226,4274,4760,4800))
for x in (3150,3700): d+=R(x,y0,86,y1-y0,'#0f0b16')+''.join(D(f'M{x+6} {y}h74v34h-74z',A_,'opacity=".6"') for y in range(y0+10,y1,64))
flo+=d+R(x0,y0,x1-x0,y1-y0,'#0b0812','opacity=".40"')+f'<ellipse cx="3000" cy="1920" rx="400" ry="190" fill="url(#p2)"/><ellipse cx="4200" cy="1900" rx="480" ry="190" fill="url(#p2)"/>'
slab(2600,5600,3400,c='#e08a2a'); rail(2700,3110,1800,(2960,),'#e08a2a'); side(5400,1800,2800,-1,'none'); side(5400,3200,3800,-1,'none')
for k in range(2):   # 大型收費亭
    y=1868+k*400
    wal+=D(f'M5340 {y+70}h262v250h-262z','#7a4a24',S(11))+D(f'M5340 {y+70}h262v26h-262z','#3a2216')+D(f'M5306 {y-28}h302v104h-302z','#ffb45a',S(11))+R(5314,y-20,286,16,'#ffe2b0')+''.join(D(f'M{x} {y+70}l30-34h34l-30 34z','#2a1a24') for x in range(5312,5560,66))
    wal+=R(5362,y+112,140,104,'#1a0d18',S(8))+R(5522,y+112,62,104,'#143048',S(7))+D(f'M5530 {y+208}l28-84h18l-28 84z','#4f9fd0','opacity=".6"')+R(5340,y+262,262,50,'#1b1226',S(6))+''.join(D(f'M{x} {y+308}l26-42h28l-26 42z',A_) for x in range(5346,5570,56))
    gl+=L(f'M5398 {y+130}l68 68M5466 {y+130}l-68 68','#ff3a4a',17)+R(5312,y+50,290,9,'#ff3a4a')+''.join(f'<circle cx="{x}" cy="{y-46}" r="13" fill="{q}"/>' for x,q in ((5340,'#ff3a4a'),(5574,'#ffb03a')))
    a=(-24,14,-9,22)[k]; wal+=f'<g transform="translate(5330 {y+190}) rotate({a})">{D("M0 -13H-360V13H0Z","#ffe2b0",S(8))}'+''.join(D(f'M{x} 12l24-24h30l-24 24z','#d8343f') for x in range(-350,-40,62))+f'</g><circle cx="5330" cy="{y+190}" r="26" fill="#5a3420" stroke="{K}" stroke-width="8"/>'
# ========== 1-3 斷裂橋面 ==========
x0,y0,x1,y1=Z[2]; d=floor(2)
d+=T(3480,1500,'H-03',120,'#ff7a5a',.26,f='DejaVu Sans Mono')+lane(x0,4700,820)
for x,y,a,k in ((3330,1000,-11,1.5),(4080,280,9,1.5),(5330,300,9,.9),(3830,1010,-7,1.3),(5340,1330,-8,.9),(4080,1340,6,1.4)): d+=f'<g transform="translate({x} {y}) rotate({a}) scale({k})">{D("M8 14h210l26 20v110l-30 24H28L2 134z","#0a0710","opacity=chr(34)")if False else D("M10 16h210l26 20v110l-30 24H30L4 136z","#0a0710")}{D("M0 0h210l26 20v110l-30 24H20L-6 120z","#4a3040",S(6))}{L("M10 9h190","#a06a70",5)}{L("M30 130l40-50 30 20 50-70M100 100l30 34","#140c14",5)}</g>'
for _ in range(16): d+=crack(*((U(4330,4560),U(260,1450)) if rnd()<.5 else (U(5230,5400),U(260,1450))),9)
flo+=d+f'<ellipse cx="4900" cy="820" rx="760" ry="760" fill="url(#pr)"/><ellipse cx="3700" cy="300" rx="420" ry="200" fill="url(#pr)"/>'
flo+=''.join(f'<ellipse cx="{x*200+100}" cy="{y*200+150}" rx="{190}" ry="96" fill="#07050c" opacity=".55"/>'+cub(x*200-90,y*200+60,x*200+290,y*200+230,9,('#574d6c','#4a3040','#ff7a4a')) for x,y in ((20,1),(27,1),(27,7),(19,6)))
defs+='<radialGradient id="pr"><stop offset="0" stop-color="#ff5a3a" stop-opacity=".30"/><stop offset=".6" stop-color="#ff5a3a" stop-opacity=".09"/><stop offset="1" stop-color="#ff5a3a" stop-opacity="0"/></radialGradient>'
defs+=f'<clipPath id="cv"><path d="{CH}"/></clipPath><mask id="cw" maskUnits="userSpaceOnUse" x="4700" y="0" width="1000" height="1800"><rect x="4700" y="0" width="1000" height="1800" fill="#fff"/><g transform="translate(26 62)">{D(CH,"#000")}</g></mask>'
rift+=f'<g clip-path="url(#cv)">{D(CH,"#05070f",chr(111)+"pacity="+chr(34)+".28"+chr(34))}<g mask="url(#cw)">{D(CH,"#3a2636")}<g transform="translate(12 26)">{D(CH,"none",chr(115)+"troke="+chr(34)+"#7a4a50"+chr(34)+" stroke-width="+chr(34)+"10"+chr(34))}</g></g><g transform="translate(26 62)">{D(CH,"none",S(8))}</g>'
rift+=''+'</g>'+D(CH,'none',S(12))+f'<g transform="translate(0 5)">{D(CH,"none",chr(115)+"troke="+chr(34)+"#ff7a4a"+chr(34)+" stroke-width="+chr(34)+"8"+chr(34)+" opacity="+chr(34)+".95"+chr(34))}</g>'
for x,y,a in ((4650,420,20),(4640,1300,-10),(4700,1450,8),(4700,290,16),(5140,1350,190),(5145,440,176),(5140,1190,172),(5175,290,160),(5165,1500,175),(4720,1160,14)):
    a=math.radians(a); X,Y=x+92*math.cos(a),y+92*math.sin(a)+18; q=f'M{x} {y}Q{(x+X)/2:.0f} {(y+Y)/2-22:.0f} {X:.0f} {Y:.0f}'; rift+=L(q,K,16)+L(q,'#c4683a',8)
rift+=D('M4520 600h780v490h-780z','#05060f','opacity=".6" transform="translate(8 22)"')+D('M4520 590h780v490h-780z','#565d7c',S(12))+''.join(R(x,600,6,470,'#2c3148') for x in range(4650,5290,130))+''.join(R(4530+a*62,612+b*28,30,6,'#7a83a8') for a in range(1,12) for b in range(1,16) if (a+b)%2)
rift+=''.join(R(4520,y,780,36,'#1b1226',S(5))+''.join(D(f'M{x} {y+34}l28-32h30l-28 32z','#ffb03a') for x in range(4526,5250,60)) for y in (580,1054))+T(4910,874,'臨時通道',96,'#1b1226',.6)+''.join(D(f'M{x} 780h50v-26l44 56-44 56v-26h-50z','#1b1226','opacity=".5"') for x in (4560,5180))
for x,y in ((4590,250),(4570,540),(4570,1160),(4590,1520),(5235,250),(5240,540),(5240,1160),(5235,1520)): rift+=R(x-10,y-90,20,96,'#d8343f',S(7))+R(x-10,y-62,20,18,'#ffe2d0')+D(f'M{x-30} {y+10}h60l-10-18h-40z','#3a2636',S(6)); gl+=f'<circle cx="{x}" cy="{y-102}" r="12" fill="#ff3a3a"/>'
for a,b_ in (((4590,185),(4570,475)),((4570,1095),(4590,1455)),((5235,185),(5240,475)),((5240,1095),(5235,1455))): q=f'M{a[0]} {a[1]}Q{(a[0]+b_[0])/2-20} {(a[1]+b_[1])/2+20} {b_[0]} {b_[1]}'; rift+=L(q,K,20,.9)+L(q,'#ffb03a',12)+f'<path d="{q}" fill="none" stroke="#1b1226" stroke-width="12" stroke-dasharray="22 22"/>'
slab(3100,5640,1600,150,'#ff5a3a'); rail(3100,5700,200,(3350,5420),'#ff5a3a',((3760,4120),(4660,5110))); side(3000,200,1600,1,'#ff5a3a')
und+=IM('container',3760,-80,420,-24)+IM('car',3700,-250,330,31)   # 掛在護欄外的事故車
def fire(x,y,k):
    global gl
    gl+=f'<g transform="translate({x} {y}) scale({k})">{D("M0 0q-46-30-26-84 8 20 20 22-10-52 28-86-4 40 22 58 26 40-4 90z","#ff6a2a")}{D("M2-2q-24-20-8-54 6 14 14 16 2-20 14-28 0 24 10 34 8 20-8 32z","#ffe08a")}</g>'
fire(3880,20,1.6); fire(4060,-20,1.1); fire(3800,70,1)
for x,y,a,k in ((4640,-150,-16,1.0),(4860,-250,12,1.15),(5010,-80,24,.7),(4470,-280,18,.7),(5090,-300,-14,.6)): und+=f'<g transform="translate({x} {y}) rotate({a}) scale({k})">{D("M0 40L30 0H180L214 34 190 74H20Z","#6a4a5c",S(9))}{D("M0 40L20 74H190L214 34 200 112 150 136H50L16 104Z","#3a2636",S(9))}{L("M36 10h130","#b08a94",5)}{L("M214 50q40-10 52-40M10 60q-34 4-50 34","#c4683a",9)}</g>'
und+=cub(4450,-300,5200,60,40,('#ff7a4a','#6a4a5c','#3a2636','#ffb03a'))
top+=D('M5330 -230L5480 30H5180Z','#ffb03a','stroke="#070812" stroke-width="16" stroke-linejoin="round"')+D('M5330 -186L5442 10H5218Z','none',S(9))+T(5330,4,'!',150,'#070812')+R(5320,30,20,120,'#3a4170',S(8)); top+=LED(5150,48,360,92,'#2a0d14'); gl+=T(5330,114,'前方斷橋',62,'#ff5a4a')
# ========== 1-4 神經元核心 ==========
x0,y0,x1,y1=Z[3]; cx,cy=7400,1300; d=floor(3); q=''
q+=f'<circle cx="{cx}" cy="{cy}" r="680" fill="#5a1a6a" opacity=".22"/>'
for r_,w,o in ((680,22,.75),(610,6,.6),(420,14,.7),(230,16,.8),(120,8,.9)): q+=f'<circle cx="{cx}" cy="{cy}" r="{r_}" fill="none" stroke="#d04a9c" stroke-width="{w}" opacity="{o}" stroke-dasharray="{r_*.62:.0f} {r_*.08:.0f}"/>'
nd=[(cx+r_*math.cos(math.tau*k/n+o),cy+r_*math.sin(math.tau*k/n+o)) for r_,n,o in ((230,6,0),(420,9,.3),(610,14,.1)) for k in range(n)]
for i,(a,b_) in enumerate(nd):
    for c_,e in sorted(nd[:i],key=lambda p:(p[0]-a)**2+(p[1]-b_)**2)[:2]: q+=L(f'M{a:.0f} {b_:.0f}Q{(a+c_)/2+U(-24,24):.0f} {(b_+e)/2+U(-24,24):.0f} {c_:.0f} {e:.0f}','#a050c0',7,.65)
q+=''.join(f'<circle cx="{a:.0f}" cy="{b_:.0f}" r="24" fill="#2a1450" stroke="#ff5fb0" stroke-width="8" opacity=".85"/><circle cx="{a:.0f}" cy="{b_:.0f}" r="9" fill="#ffb0dc" opacity=".8"/>' for a,b_ in nd)
PODS=[(6700,760),(8100,760),(6700,1960),(8100,1960),(7300,370),(7300,2350)]
ends=[(5830,330),(6300,215),(8500,215),(8960,360),(8960,2100),(8500,2370),(6260,2370),(5830,1560)]+PODS
flo+=d+q; q=''; d=''
for ex,ey in ends:   # 神經電纜
    a=math.atan2(ey-cy,ex-cx); sx,sy=cx+690*math.cos(a),cy+690*math.sin(a); m=U(-150,150) if (ex,ey) not in PODS else U(-30,30); c1=(sx+(ex-sx)*.35-math.sin(a)*m,sy+(ey-sy)*.35+math.cos(a)*m); c2=(sx+(ex-sx)*.7+math.sin(a)*m*.8,sy+(ey-sy)*.7-math.cos(a)*m*.8)
    p_=f'M{sx:.0f} {sy:.0f}C{c1[0]:.0f} {c1[1]:.0f} {c2[0]:.0f} {c2[1]:.0f} {ex} {ey}'; ANIM['cable'].append([round(v) for v in (sx,sy,*c1,*c2,ex,ey)])
    q+=L(p_,K,46)+L(p_,'#4a2a7c',32)+f'<g transform="translate(0 -6)">{L(p_,"#8a5ac8",8,.8)}</g>'+f'<path d="{p_}" fill="none" stroke="#1c1040" stroke-width="32" stroke-dasharray="7 46" opacity=".7"/>'+L(p_,'#ff5fb0',4,.7)
    if (ex,ey) in PODS:
        q+=f'<ellipse cx="{ex}" cy="{ey}" rx="168" ry="92" fill="#1c1040" stroke="{K}" stroke-width="12"/><ellipse cx="{ex}" cy="{ey-6}" rx="146" ry="76" fill="#3a2068" stroke="#ff5fb0" stroke-width="7"/><ellipse cx="{ex}" cy="{ey-6}" rx="112" ry="56" fill="none" stroke="#8a5ac8" stroke-width="5" stroke-dasharray="34 14"/>'; continue
    for t in (.33,.68):
        u=1-t; X,Y=(u**3*v0+3*u*u*t*v1+3*u*t*t*v2+t**3*v3 for v0,v1,v2,v3 in ((sx,c1[0],c2[0],ex),(sy,c1[1],c2[1],ey))); q+=f'<ellipse cx="{X:.0f}" cy="{Y:.0f}" rx="38" ry="30" fill="#6a3aa0" stroke="{K}" stroke-width="8"/><ellipse cx="{X-8:.0f}" cy="{Y-9:.0f}" rx="14" ry="8" fill="#c48af0"/>'
rift+=q; flo+=f'<ellipse cx="{cx}" cy="{cy}" rx="1100" ry="950" fill="url(#p3)"/>'
slab(5600,7400,2400,c='#ff5fb0'); slab(7800,9200,2400,c='#ff5fb0'); rail(5600,9200,200,(6200,8600),'#ff5fb0'); side(5600,200,2400,1,'#ff5fb0'); side(9000,200,2400,-1,'#ff5fb0')
# 神經網路全像：中央巨型胞體
bx,by=7400,-60; R2=random.Random(4); pts=[(bx+rr*1.5*math.cos(t),by+rr*.86*math.sin(t)) for rr,n in ((0,1),(110,7),(210,12),(320,17)) for t in [math.tau*k/n+R2.uniform(-.14,.14) for k in range(n)]]
hol=f'<ellipse cx="{bx}" cy="{by}" rx="520" ry="300" fill="#ff5fb0" opacity=".12"/><ellipse cx="{bx}" cy="{by}" rx="520" ry="300" fill="none" stroke="#ff5fb0" stroke-width="7" stroke-dasharray="150 26"/><ellipse cx="{bx}" cy="{by}" rx="570" ry="330" fill="none" stroke="#c79bff" stroke-width="4" stroke-dasharray="40 30"/>'
for i,a in enumerate(pts):
    for b_ in sorted(pts[:i],key=lambda p:(p[0]-a[0])**2+(p[1]-a[1])**2)[:3]: hol+=L(f'M{a[0]:.0f} {a[1]:.0f}L{b_[0]:.0f} {b_[1]:.0f}','#ff9ad4',5,.8)
hol+=''.join(f'<circle cx="{a:.0f}" cy="{b_:.0f}" r="{17 if i else 46}" fill="#ff5fb0"/><circle cx="{a:.0f}" cy="{b_:.0f}" r="{8 if i else 24}" fill="#fff0f8"/>' for i,(a,b_) in enumerate(pts)); gl+=hol
top+=D('M7180 108h440l40 60H7140z','#4a2a7c',S(11))+R(7200,112,400,10,'#c48af0'); gl+=R(7230,134,340,10,'#ff5fb0')
for x in (5700,9100): pylon(x,-390,190,'#ff5fb0',170)
for s_,x in ((1,5790),(-1,9010)):   # 橋塔連到全像的粗神經
    for yy,m in ((-300,-90),(-130,60)):
        p_=f'M{x} {yy}Q{x+s_*560} {yy+m-120} {bx-s_*560} {by+m*.6:.0f}'; top+=L(p_,K,44)+L(p_,'#4a2a7c',30)+L(p_,'#8a5ac8',8); gl+=L(p_,'#ff5fb0',4)
# 東側：資料核心大門（通往第 2 關）
wal+=D('M8960 860h260v900h-260z','#0f3a44',S(14))+D('M8990 900h200v390h-200z','#1f6a74',S(10))+D('M8990 1330h200v390h-200z','#1f6a74',S(10))+R(8990,900,200,20,'#6adcd8')+R(8990,1330,200,20,'#6adcd8')+D('M8930 820h310v64h-310z','#2c8a90',S(12))+R(8940,826,290,14,'#9ffff0')+D('M8930 1740h310v64h-310z','#2c8a90',S(12))
gl+=''.join(T(9090,1010+i*92,t,78,'#3dffd8') for i,t in enumerate('資料'))+''.join(T(9090,1440+i*92,t,78,'#3dffd8') for i,t in enumerate('核心'))+R(8996,1302,188,14,'#3dffd8')+R(8964,860,10,900,'#3dffd8')
def json_anim():
    import json; P_=lambda s:[[float(v) for v in q] for q in zip(*[iter([w for w in __import__('re').findall(r'-?\d+',s)])]*2)]; ch=CH.replace('H5120','L5120 1660'); ANIM['pits']=[[[x+u*a,y+v*b] for u,v in P_(HB)] for x,y,a,b in holes]+[P_(ch)]; ANIM['plate']=[4520,590,5300,1080]; json.dump(ANIM,open('l1/anim.json','w'))
def under():
    """上層橋底的收費站大看板"""
    global top,gl
    top+=LED(3230,1628,740,156,'#2a1608')+LED(4460,1628,860,156,'#2a0a14'); gl+=T(3600,1742,'收 費 站',112,'#ffb03a')+T(4890,1738,'權限不足　禁止通行',86,'#ff4a5a')
    for x in (3216,3984,4446,5334): gl+=f'<circle cx="{x}" cy="1706" r="15" fill="#ffb03a"/>'
under()
# 閘門（開啟狀態）
def gate(x,y,v):
    global flo,wal,gl
    w,h=(200,400) if v else (400,200); flo+=R(x-10,y-10,w+20,h+20,'#1c2038')+''.join(D(f'M{x+a} {y+h}l40-40h30l-40 40z' if not v else f'M{x+20} {y+a}h60l40 26-40 26h-60l40-26z','#a8642c','opacity=".4"') for a in range(10,(w if not v else h)-40,70))
    for X,Y in (((x,y-60),(x,y+h-40)) if v else ((x-60,y-40),(x+w-40,y-40))):
        X0,Y0_=X,Y; ww,hh=(200,100) if v else (100,200); wal+=R(X0,Y0_-50,ww,hh+40,'#30365a',S(8))+R(X0,Y0_-50,ww,36,'#7580c0',S(6))+R(X0+14,Y0_+6,ww-28,18,'#0d0f1c'); gl+=R(X0+20,Y0_+11,ww-40,8,'#3dffb0')

# ========== 岔路 翻覆貨櫃場 ==========
x0,y0,x1,y1=Z[4]; d=floor(4); A_='#4dffa0'
for y in (2720,3650):   # 吊車軌道
    d+=R(x0,y-34,x1-x0,68,'#0a1412')+''.join(R(x,y-44,34,88,'#2a4a42',S(4)) for x in range(x0+20,x1-30,120))+R(x0,y-20,x1-x0,11,'#7ab8a4')+R(x0,y+12,x1-x0,11,'#4a7a6c')
for k in range(6):
    x=5720+k*440; d+=R(x,2850,380,330,'none',f'stroke="{A_}" stroke-width="9" opacity=".30" stroke-dasharray="70 26"')+R(x,3240,380,330,'none',f'stroke="{A_}" stroke-width="9" opacity=".30" stroke-dasharray="70 26"')+T(x+190,3060,f'A-{k+1:02d}',110,A_,.20,f='DejaVu Sans Mono')+T(x+190,3450,f'B-{k+1:02d}',110,A_,.20,f='DejaVu Sans Mono')
def blob(x,y,w,h,s): 
    q=random.Random(s); p=[(x+w*q.uniform(.72,1.12)*math.cos(math.tau*k/16),y+h*q.uniform(.72,1.12)*math.sin(math.tau*k/16)) for k in range(16)]; m=lambda a,b:((a[0]+b[0])/2,(a[1]+b[1])/2); o=m(p[-1],p[0]); t=f'M{o[0]:.0f} {o[1]:.0f}'
    for k in range(16): e=m(p[k],p[(k+1)%16]); t+=f'Q{p[k][0]:.0f} {p[k][1]:.0f} {e[0]:.0f} {e[1]:.0f}'
    return t+'z'
for x,y,w,h,q in ((6420,3190,430,190,3),(7080,3420,230,95,5),(5860,3500,190,80,9),(8080,2960,210,110,12)):   # 外洩的冷卻液
    d+=D(blob(x,y,w,h,q),'#0e2620',S(5))+D(blob(x,y,w*.9,h*.86,q),'#1c5a46','opacity=".5"')+D(blob(x-w*.12,y-h*.16,w*.52,h*.42,q+1),'#2f7a60','opacity=".4"')+L(f'M{x-w*.5:.0f} {y-h*.45:.0f}q{w*.2:.0f} {-h*.24:.0f} {w*.5:.0f} {-h*.16:.0f}','#8ac8b0',5,.35)
d+=''.join(L(f'M{x} {y}q180 -50 330 20t420 -30','#0a1412',22,.75)+L(f'M{x} {y+44}q180 -50 330 20t420 -30','#0a1412',16,.6) for x,y in ((6700,3010),(5750,3330)))   # 貨櫃刮痕
flo+=d+f'<ellipse cx="6500" cy="3200" rx="1000" ry="560" fill="url(#p4)"/>'
und+=''.join(IM(n,x,y,w,a) for n,x,y,w,a in (('container',8640,2600,470,8),('container_rust',9040,2760,440,-34),('container_violet',8700,3060,500,-12),('container',9120,3230,430,62),('container_rust',8640,3500,470,17),('container_violet',5700,3830,360,24),('container',7900,3850,340,-18)))
def solid1(a,b):
    global wal
    wal+=R(a,2440,b-a,160,'#262b48',S())+R(a,2440,b-a,26,'#4a5186')+R(a,2440,b-a,7,'#8590d0')+''.join(R(x,2484,100,84,'#30365a',S(5))+R(x+10,2492,80,6,'#6a74ae') for x in range(a+40,b-90,150))
solid1(5400,7400); solid1(7800,8600); top+=LED(5900,2446,1080,148,'#08201a'); gl+=T(6440,2556,'翻 覆 貨 櫃 場',112,A_)
top+=LED(7860,2446,500,148,'#2a1408'); gl+=T(8110,2550,'液體外洩',84,'#ffb03a')
side(8400,2600,3800,-1,A_); slab(5400,8600,3800,150,A_)
for x in (5560,8440):   # 門式吊車的柱腳
    top+=D(f'M{x-70} 3990L{x-44} 3640h88l26 350z','#c98a2a',S(11))+D(f'M{x-70} 3990L{x-44} 3640h26l-14 350z','#ffd070')
_g=gl; gl=''; gate(5400,2800,1); gate(7400,2400,0); gl=_g+gl.replace('#3dffb0','#ff9a3c')
flo+=R(5600,2600,2800,1200,'#0a0816','opacity=".12"')
# ---- 組合 ----
b_=und
for x in range(0): pass
FL=f'<g mask="url(#k)">'
def glassd(i,g):
    x,y,w,h=g; p=gp(*g); s=D(p,'#0a1030',f'fill-opacity=".62" stroke="{K}" stroke-width="30"')+D(p,'none','stroke="#30365a" stroke-width="20"')+D(p,'none',f'stroke="{K}" stroke-width="7"')+f'<clipPath id="g{i}"><path d="{p}"/></clipPath><g clip-path="url(#g{i})">'
    for a in range(int(w/76)+2):
        for c in range(int(h/66)+2): X,Y=x+a*76+(c%2)*38,y+c*66; s+='<path d="M'+' L'.join(f'{X+44*math.cos(math.radians(60*k+30)):.0f} {Y+44*math.sin(math.radians(60*k+30)):.0f}' for k in range(6))+'Z" fill="none" stroke="#7fb4e8" stroke-width="2.2" opacity=".18"/>'
    return s+D(f'M{x+70} {y+h}L{x+330} {y}h70L{x+140} {y+h}Z','#cfe8ff','opacity=".08"')+R(x,y,w,16,K,'opacity=".5"')+'</g>'
def holed(x,y,a,b):
    global gl
    s=f'<g transform="translate({x} {y}) scale({a} {b})"><g clip-path="url(#hc)">{D(HB,"#05070f",chr(111)+"pacity=\".40\"")}<g mask="url(#hw)">{D(HB,"#232848")}'+''.join(L(f'M{k} -10v240','#12142a',4) for k in range(-10,400,34))+f'</g><g transform="translate(6 36)">{D(HB,"none",S(5))}</g>'
    s+='</g>'
    for u,v,A_ in ((50,42,70),(150,22,96),(280,16,84),(340,150,-120),(138,166,-84),(252,174,-100)):
        A_=math.radians(A_); X,Y=u+52*math.cos(A_),v+52*math.sin(A_); w=f'M{u} {v}Q{(u+X)/2+10:.0f} {(v+Y)/2:.0f} {X:.0f} {Y:.0f}'; s+=L(w,K,10)+L(w,'#a05a32',5)
    return s+D(HB,'none',S(16))+D(HB,'none','stroke="#ff6a3a" stroke-width="6" stroke-linejoin="round"')+'</g>'+cub(x-40,y-50,x+440*a,y+260*b,16)
wal+=R(2694,1800,110,120,'#262b48',S())+R(2694,1800,110,12,'#4a5384'); side(2600,2000,2400,1,'none'); side(2600,2900,3400,1,'none'); gate(2600,2400,1); gate(5600,600,1); gate(4000,1600,0)
flo+=R(200,2000,2400,1400,'#0a0816','opacity=".20"')+R(5800,200,3200,2200,'#0a0816','opacity=".16"')
body=und+FL+flo+'</g>'+''.join(glassd(i,g) for i,g in enumerate(glass))+''.join(holed(*h) for h in holes)+rift+wal+top+gl
json_anim()
def lsvg(b): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-400 -400 10000 4700" width="10000" height="4700"><defs>{defs}</defs>{b}</svg>'
if __name__=='__main__':
    a=png('lv1',lsvg(body)); g=png('lv1g',lsvg(gl)); None
    rgb=Image.new('RGB',g.size); rgb.paste(g,mask=g.split()[3]); import numpy as np
    q=rgb.resize((1250,588),Image.BILINEAR); h=np.maximum(np.asarray(q.filter(ImageFilter.GaussianBlur(1.6))).astype('f4')*.5,np.asarray(q.filter(ImageFilter.GaussianBlur(5))).astype('f4')*.9); m=h.max(2); h=h/np.maximum(m,1)[...,None]*255
    a.alpha_composite(Image.fromarray(np.dstack([h,np.minimum(m*.8,255)]).astype('u1')).resize(a.size,Image.BILINEAR)); a.save('l1/level.png')
    o=Image.new('RGBA',a.size,'#3a4a86'); o.alpha_composite(a); o.convert('RGB').resize((2500,1175),Image.LANCZOS).save('l1/level_view.png')
