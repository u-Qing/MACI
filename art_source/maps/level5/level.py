"""第 5 關 終局核心：岩漿神殿"""
import sys,os; sys.path.insert(0,'/home/claude/art'); os.chdir('/home/claude/art')
from deck import *
random.seed(99); OUTD='l5'
PAL='7a5420 e8b850 3a2426 4a3032 60402c 9a6c28 ffe090 b07c2c fff0b8 70502c 5a3c2c c8942e ffe8a0 b88430 2a1a1e 180e12 22151a 2c1c20 3a2628 3c282a 8a6028 44302c 2c1c20 1a0e12 60402c'
Z=[(200,2800,2800,4600),(200,600,3000,2600),(3200,600,6000,2600),(3200,2800,7400,5600)]
COL=['#ffc72e','#c070ff','#6dff9a','#ff5a4a']; BASE=[('#3a2a20','#2a1e1a','#1c1414'),('#2e2038','#221828','#17101c'),('#1e2c24','#16211c','#0f1714'),('#3a1c20','#281418','#1a0e12')]
BOX=(-600,-500,8800,6700); holes=[(1950,3010,.85,.85),(1950,1900,.95,.95),(5480,1280,.95,.8)]; glass=[(420,4080,520,360),(880,760,520,330),(3880,2070,480,340)]; DARK=(.34,.08,.14,.12)
exec(open('lvkit.py').read())
def rt(q,w,c='#5a1c26',g='#ff5a3a',o=.75): return L(q,K,w+14)+L(q,c,w)+L(q,g,max(4,w*.14),o)
# ========== 5-1 權限外環：Ring 3 → Ring 0 ==========
cx,cy=1500,3700; d=floor(0,'stone'); A_=COL[0]; ANIM['rings']=[cx,cy]; o=''
for r_,q,n in ((820,'#2c201c',3),(620,'#382820',2),(420,'#483322',1),(220,'#6a4a20',0)):
    o+=C_(cx,cy,r_,q,S(13))+RG(cx,cy,r_-22,A_,9,.55,f'{r_*.5:.0f} 30')+''.join(AT(cx,cy,D(f'M0 {-r_+46}l16 24-16 24-16-24z','#d89a2a','opacity=".7"'),1,a) for a in range(0,360,30 if r_>300 else 60))
    if n: o+=T(cx,cy-r_+134,f'RING {n}',70,A_,.6,f=MONO)+T(cx,cy+r_-66,f'RING {n}',70,A_,.6,f=MONO)
o+=T(cx,cy+44,'0',150,'#ffe28a',.9,f=MONO); d+=clip(0,o)
d+=''.join(RG(500,3700,r_,'#ff9a5a',10,.5,'40 16') for r_ in (120,170,230))+D('M470 3560h60v90h40l-70 80-70-80h40z','#ff9a5a','opacity=".5"')   # 引力井落點
flo+=d+glow(0,(cx,cy,1200,900))
# ========== 5-2 記憶體迴廊 ==========
d=floor(1,'stone'); A_=COL[1]; ANIM['mem']=[]; random.seed(5)
for j in range(9):
    for i in range(12):
        x,y=300+i*218,700+j*200; q=rnd(); c_=(i in (0,1,2,9,10,11) or j in (0,1,7,8))
        if not c_: continue
        d+=R(x,y,190,168,'#150e1c',S(6))
        if q<.55: d+=R(x+12,y+12,166,144,'#4a2c70' if q<.3 else '#33204e')+T(x+95,y+100,f'{int(rnd()*65536):04X}',50,A_,.55,f=MONO); ANIM['mem'].append([x+12,y+12])
        elif q<.75: d+=L(f'M{x+30} {y+30}l130 108M{x+160} {y+30}l-130 108','#4a3060',9,.8)
        else: d+=R(x+12,y+12,166,144,'none','stroke="#4a3060" stroke-width="5" stroke-dasharray="18 12"')
d+=R(954,1100,1296,1000,'#1a1222','opacity=".8"')+R(980,1126,1244,948,'none',f'stroke="{A_}" stroke-width="10" opacity=".5" stroke-dasharray="120 34"')+C_(1600,1600,330,'#2a1a3c',S(12))+RG(1600,1600,296,A_,14,.75,'150 32')+R(1470,1470,260,260,'#4a2c70',S(12))+R(1500,1500,200,200,'#1a1026',S(6))+T(1600,1630,'RAM',84,'#e0b8ff',.9,f=MONO)+''.join(R(1440 if s<0 else 1730,1488+k*46,30,22,'#d89a2a',S(4)) for s in (-1,1) for k in range(5))
flo+=d+glow(1,(1600,1600,1100,800))
# ========== 5-3 根目錄前廳 ==========
d=floor(2,'stone'); A_=COL[2]; cx,cy=4600,1560; nd=((3620,900,'/bin'),(4600,860,'/etc'),(5560,900,'/usr'),(3560,1660,'/var'),(5640,1760,'/tmp'),(3700,2360,'/home') if False else (3460,2330,'/home'),(5560,2340,'/dev')); ANIM['tree']=[]
for x,y,t in nd:
    m=[[cx,cy],[cx,(cy+y)//2],[x,(cy+y)//2],[x,y]] if abs(y-cy)>200 else [[cx,cy],[x,cy],[x,y]]; ANIM['tree'].append(m); q='M'+'L'.join(f'{a} {b}' for a,b in m); d+=L(q,'#08120c',34)+L(q,'#2a7a48',16)+L(q,'#a0ffc0',4,.6)
for x,y,t in nd: d+=D(f'M{x-170} {y-92}h120l30 30h190v170h-340z','#1c3a28',S(10))+D(f'M{x-170} {y-40}h340v148h-340z','#2a5a3c',S(8))+T(x,y+58,t,72,'#b8ffd0',.9,f=MONO)
for q,w in (('M3200 1980Q3420 2060 3560 1980T3860 2100',34),('M6000 1100Q5820 1010 5700 1100T5340 1060',30),('M6000 2500Q5860 2300 5900 2180',26),('M3200 700Q3300 860 3420 760',24)): d+=rt(q,w)
d+=C_(cx,cy,330,'#0f1a14',S(14))+RG(cx,cy,296,A_,14,.75,'160 34')+C_(cx,cy,230,'#1c3a28',S(9))+T(cx,cy+92,'/',280,'#b8ffd0',.95,f=MONO)
flo+=d+glow(2,(cx,cy,1000,760))
# ========== 5-4 Root Genesis：3×2 可刪除地板＋四色光束 ==========
d=floor(3,'stone'); cx,cy=5300,4200; ANIM['root']=[cx,cy]; HC=('#2fd8ff','#c79bff','#ff9a3c','#ff5a7a'); ANIM['beam']=[]
for k,t in enumerate(('/boot','/bin','/etc','/home','/usr','/var')):
    x,y=3200+k%3*1400,2800+k//3*1400; d+=R(x+16,y+16,1368,1368,'#ffffff' if k%2 else '#000000',f'opacity="{.03 if k%2 else .16}"')+R(x+34,y+34,1332,1332,'none','stroke="#d89a2a" stroke-width="12" opacity=".5"')+R(x+60,y+60,1280,1280,'none','stroke="#d89a2a" stroke-width="4" opacity=".4"')+''.join(D(f'M{x+a} {y+b}l44 44-44 44-44-44z','#d89a2a','opacity=".55"') for a in (110,1290) for b in (66,1246))+T(x+(330,700,1070)[k%3],y+((960,250,960)[k] if k<3 else (580,1250,580)[k-3]),t,130,'#ffc72e',.34,f=MONO)
for c,(x,y),(mx,my) in zip(HC,((3260,2860),(7340,2860),(3260,5540),(7340,5540)),((4500,3000),(6100,3000),(4500,5400),(6100,5400))):
    q=f'M{x} {y}Q{mx} {my} {cx} {cy}'; ANIM['beam'].append([x,y,mx,my,cx,cy,c]); d+=L(q,K,96,.85)+L(q,mix(c,'#1a0e12',.62),74)+L(q,c,20,.55)
d+=C_(cx+14,cy+22,560,'#060304','opacity=".7"')+C_(cx,cy,552,'#6a4a20',S(18))+C_(cx,cy,508,'#2a1418',S(10))+RG(cx,cy,470,'#ffc72e',14,.6,'170 40')
R3=random.Random(8)
for i in range(10):
    t=math.tau*i/10; pts=[(cx+r_*math.cos(t+R3.uniform(-.13,.13)),cy+r_*math.sin(t+R3.uniform(-.13,.13))) for r_ in (90,210,330,440)]; d+=rt(f'M{pts[0][0]:.0f} {pts[0][1]:.0f}Q{pts[1][0]:.0f} {pts[1][1]:.0f} {pts[2][0]:.0f} {pts[2][1]:.0f}T{pts[3][0]:.0f} {pts[3][1]:.0f}',30)
d+=C_(cx,cy,130,'#7a5420',S(12))+D(f'M{cx} {cy-92}l72 92-72 92-72-92z','#ffc72e',S(8))+D(f'M{cx} {cy-50}l38 50-38 50-38-50z','#fff0b0')
flo+=d+glow(3,(cx,cy,1900,1200))
# ---- 地標 ----
rail(0,3200,600,(260,2900),COL[1]); rail(3000,6200,600,(3400,5900),COL[2]); rail(6200,7600,2800,(6330,7380),'#d89a2a')
def temple(X,yb,w,t,c,n=6):
    global top,gl
    top+=R(X-w/2-40,yb-90,w+80,60,'#7a5420',S(12))+R(X-w/2-40,yb-90,w+80,12,'#ffe090')
    for k in range(n): x=X-w/2+20+k*(w-120)/(n-1); top+=R(x,yb-420,80,330,'#9a6c28',S(10))+R(x+10,yb-414,14,318,'#ffe090')+R(x+52,yb-414,18,318,'#5a3c2c')+R(x-14,yb-436,108,28,'#e8b850',S(8))+R(x-14,yb-112,108,26,'#e8b850',S(8))
    top+=D(f'M{X-w/2-60} {yb-436}L{X} {yb-680}L{X+w/2+60} {yb-436}z','#4a3032',S(14))+D(f'M{X-w/2+50} {yb-456}L{X} {yb-640}L{X+w/2-50} {yb-456}z','#2a1a1e',S(8))+R(X-w/2-60,yb-446,w+120,24,'#e8b850',S(9)); top+=LED(X-w*.34,yb-330,w*.68,176,'#180c1c'); gl+=T(X,yb-200,t,128,c)+D(f'M{X} {yb-610}l44 62-44 62-44-62z',c)
temple(1600,600,1500,'記憶體迴廊',COL[1])
X=4600; pylon(X-640,100,580,COL[2],110); pylon(X+640,100,580,COL[2],110); top+=D(f'M{X-610} -40h1220l40 40v470l-40 40h-1220l-40-40v-470z','#7a5420',S(16))+D(f'M{X-560} 6h1120v440h-1120z','#06120a',S(12))+R(X-600,-32,1200,16,'#ffe090'); gl+=T(X-510,120,'root@core:~#',92,COL[2],1,'start',MONO); ANIM['term']=[X-510,250]
X,Y=6800,2690; R4=random.Random(12); sg=[]
def br(x,y,a,l,w,k):
    x2,y2=x+l*math.cos(a),y+l*math.sin(a); sg.append((f'M{x:.0f} {y:.0f}Q{(x+x2)/2+R4.uniform(-l,l)*.2:.0f} {(y+y2)/2+R4.uniform(-l,l)*.15:.0f} {x2:.0f} {y2:.0f}',w,k))
    if k: [br(x2,y2,a+s*R4.uniform(.32,.6),l*R4.uniform(.68,.84),w*.66,k-1) for s in ((-1,1) if k<4 else (-1.2,0.05,1.2))]
br(X,Y-60,-math.pi/2,200,130,4); n0=len(sg)
for a in (.12,.5,2.65,3.02): br(X,Y-30,a,190,70,1)
top+=''.join(L(q,K,w+26) for q,w,k in sg)+''.join(L(q,'#5a1c26',w) for q,w,k in sg)+''.join(f'<g transform="translate({-w*.16:.0f} {-w*.1:.0f})">{L(q,"#94343c",w*.24)}</g>' for q,w,k in sg); gl+=''.join(L(q,'#ff5a3a' if k<3 else '#ff9a3a',max(6,w*.13)) for q,w,k in sg[:n0])+D(f'M{X} {Y-330}l70 92-70 92-70-92z','#ffc72e',S(10))+D(f'M{X} {Y-290}l36 52-36 52-36-52z','#fff0b0'); top+=LED(X-330,Y-60,660,140,'#240a0a'); gl+=T(X,Y+44,'最高權限',104,'#ff7a5a')
# ---- 牆 ----
stack(2600,(0,3000),(0,3000),1200,COL[1],COL[0]); stack(2600,(3200,6200),(3000,6200),4400,COL[2],'#a8702a'); top+=LED(1700,2652,1000,136,'#1c1206')+LED(4960,2652,1080,136,'#240a0a'); gl+=T(2200,2754,'權限外環',98,COL[0])+T(5500,2754,'rm -rf /',98,'#ff7a5a',f=MONO)
slab(0,3000,4600,c=COL[0]); slab(3000,7600,5600,c='#d89a2a')
side(0,600,2600,1,COL[1]); side(3000,600,1400,-1,COL[1]); side(3000,1800,2600,-1,COL[1]); side(6000,600,2600,-1,COL[2])
side(0,2800,4600,1,COL[0]); side(2800,2800,4600,-1,COL[0]); side(3000,2800,5600,1,'none'); side(7400,2800,5600,-1,'none')
gate(3000,1400,1); gate(1200,2600,0); gate(4400,2600,0)
finish('#a83a1c')
