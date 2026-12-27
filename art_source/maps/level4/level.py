"""第 4 關 奇點主機：太空平台"""
import sys,os; sys.path.insert(0,'/home/claude/art'); os.chdir('/home/claude/art')
from deck import *
random.seed(88); OUTD='l4'
PAL='34489a 7ea4e8 1c2858 283878 30428c 4058b0 98c0f8 5070c8 c0e0ff 34489a 2c3c84 6a90e0 a8c8ff 5c78c8 141c44 0c1230 121a40 161f4a 1e2a60 202c66 4058b0 263674 162048 0a0f2a 30428c'
Z=[(1000,2600,3200,4000),(3400,2400,6200,4200),(3800,600,6200,2200),(200,200,3600,2200),(6400,2000,8600,4000)]
COL=['#8ff0ff','#c08aff','#6a8cff','#ffd08a','#ff6ad8']; BASE=[('#17305a','#112246','#0b1732'),('#2c2258','#1f1842','#150f30'),('#182048','#111738','#0b0f28'),('#2a2440','#1d1a32','#131024'),('#341c44','#241434','#170e24')]
BOX=(-600,-600,9900,5600); holes=[(1250,3640,.85,.85),(4400,3640,.95,.9),(5560,1240,.9,.9),(2980,330,.85,.85),(2980,1900,.85,.85),(7340,3420,.9,.9)]; glass=[(2560,2740,480,330),(5580,2720,480,340),(3940,1720,560,340),(420,1720,560,340)]; DARK=(.22,.20,.04,.08,.14)
exec(open('lvkit.py').read())
def star(n,x0,y0,x1,y1): return ''.join(C_(U(x0,x1),U(y0,y1),ch([3,4,6]),'#9ab8f0','opacity=".5"') for _ in range(n))
# ========== 4-1 外環通道：軌道圖＋特務的實體金鑰 ==========
cx,cy=2100,3300; d=floor(0,'crystal'); A_=COL[0]; o=''; ANIM['orbit']=[cx,cy,[]]
for r_,a in ((620,40),(800,170),(980,300)): o+=RG(cx,cy,r_,A_,9,.38,'60 22')+C_(cx+r_*math.cos(math.radians(a)),cy+r_*math.sin(math.radians(a)),36,'#4c78c8',S(8)); ANIM['orbit'][2].append(r_)
o+=star(60,1000,2600,3200,4000)
key=R(-60,-150,620,300,'#22386e',S(14))+R(-40,-132,580,18,'#8ff0ff','opacity=".7"')+R(560,-96,200,192,'#a8b8d8',S(12))+R(590,-52,46,34,K)+R(590,18,46,34,K)+C_(-60,0,220,'#22386e',S(14))+C_(-60,0,186,'#0c1730',S(8))+RG(-60,0,164,A_,10,.8)+R(210,-70,250,140,'#0c1730',S(7))
hand='<g fill="#8ff0ff" opacity=".85" transform="translate(-62 18) rotate(-6)">'+'<path d="M-52 10Q-60 70 -10 92 50 92 60 40L58 0H-50z"/>'+''.join(f'<rect x="{x}" y="{y}" width="24" height="{h}" rx="12"/>' for x,y,h in ((-50,-76,92),(-22,-98,112),(6,-94,108),(34,-72,88)))+'<rect x="-14" y="-16" width="24" height="78" rx="12" transform="translate(-58 26) rotate(-48)"/></g>'
d+=clip(0,o)+AT(cx-200,cy+16,f'<g opacity=".6">{D("M-280 0a220 220 0 0 1 440-150H760v300H160a220 220 0 0 1-440-150z","#040814")}</g>',1.02,-8)+AT(cx-210,cy,key+hand+T(335,28,'AGENT',62,'#8ff0ff',.9,f=MONO),1,-8); ANIM['key']=[cx-270,cy+8]
flo+=d+glow(0,(cx,cy,1000,680))
# ========== 4-2 量子艙室：雙源干涉 ==========
d=floor(1,'crystal'); A_=COL[1]; o=''; ANIM['wave']=[[4350,3200],[5250,3200]]
for k,(x,y) in enumerate(ANIM['wave']):
    for r_ in range(110,1500,110): o+=RG(x,y,r_,('#8ff0ff',A_)[k],13,round(max(.10,.5-r_/3200),2))
for i in range(-6,7):    # 干涉亮點
    for j in range(-7,8):
        x,y=4800+i*165,3200+j*120
        if abs(i)<6 and (i+j)%2==0 and 2460<y<4150: o+=D(f'M{x} {y-22}l22 22-22 22-22-22z','#d8c0ff','opacity=".22"')
d+=clip(1,o)
for x,y in ANIM['wave']: d+=C_(x,y,120,'#1a1238',S(12))+RG(x,y,96,A_,10,.9)+C_(x,y,46,'#d8c0ff','opacity=".8"')
d+=T(4350,2560,'|0⟩',150,'#8ff0ff',.4,f=MONO)+T(5250,2560,'|1⟩',150,A_,.4,f=MONO)
flo+=d+glow(1,(4350,3200,700,620),(5250,3200,700,620))
# ========== 4-3 潛伏走廊：監視之眼 ==========
cx,cy=5000,1400; d=floor(2,'crystal'); A_=COL[2]; o=''
for a in range(0,360,20): t=math.radians(a); o+=L(f'M{cx+520*math.cos(t):.0f} {cy+520*math.sin(t):.0f}L{cx+1500*math.cos(t):.0f} {cy+1500*math.sin(t):.0f}','#4a64c8',7,.3)
for r_ in (700,900,1100): o+=RG(cx,cy,r_,'#4a64c8',7,.3,'30 24')
o+=D(f'M{cx-760} {cy}Q{cx} {cy-640} {cx+760} {cy}Q{cx} {cy+640} {cx-760} {cy}z','#0a0e28',S(14))+D(f'M{cx-700} {cy}Q{cx} {cy-570} {cx+700} {cy}Q{cx} {cy+570} {cx-700} {cy}z','none',f'stroke="{A_}" stroke-width="13" opacity=".7"')+C_(cx,cy,262,'#26388c',S(12))+''.join(L(f'M{cx+130*math.cos(t):.0f} {cy+130*math.sin(t):.0f}L{cx+240*math.cos(t):.0f} {cy+240*math.sin(t):.0f}','#8aa8ff',10,.6) for t in [math.tau*k/22 for k in range(22)])+C_(cx,cy,112,'#04050f',S(8))+C_(cx-46,cy-50,32,'#c8d8ff','opacity=".85"'); ANIM['eye']=[cx,cy]
d+=clip(2,o)+T(4020,1100,'APT',130,A_,.25,f=MONO)
flo+=d+glow(2,(cx,cy,900,620))
# ========== 4-4 後量子奇點：被拉進中心的格線 ==========
cx,cy=1900,1200; d=floor(3,'crystal'); A_=COL[3]; o=C_(cx,cy,1080,'#0c0a1c','opacity=".55"'); ANIM['sing']=[cx,cy]
for k in range(9): r_=250+k*k*13+k*48; o+=RG(cx,cy,r_,'#b08ae8' if k%2 else '#e0a860',9,round(.62-k*.045,2))
for i in range(18):
    pts=[]; 
    for j in range(22): r_=230+j*78; t=math.tau*i/18+2.1*math.exp(-(r_-230)/330); pts.append(f'{cx+r_*math.cos(t):.0f} {cy+r_*math.sin(t):.0f}')
    o+=L('M'+'L'.join(pts),'#8a6cd0' if i%2 else '#c89058',8,.42)
o+=''.join(f'<ellipse cx="{cx}" cy="{cy}" rx="{a}" ry="{a*.92:.0f}" fill="none" stroke="{q}" stroke-width="{w}" opacity=".7" stroke-dasharray="{da}"/>' for a,q,w,da in ((330,'#ff9a5a',30,'420 60'),(280,'#ffd08a',26,'300 50'),(238,'#fff0d0',14,'260 40')))+C_(cx,cy,208,'#030308',S(12))
d+=glow(3,(cx,cy,1500,980))+clip(3,o); flo+=d
# 地標：約束環
rail(0,3800,200,(420,3400),A_); X,Y=1900,-130; h_=''
top+=D(f'M{X-300} 120h600l50 66h-700z','#34489a',S(12))+R(X-280,126,560,12,'#c0e0ff')+C_(X,Y,300,'none',f'stroke="{K}" stroke-width="86"')+C_(X,Y,300,'none','stroke="#4058b0" stroke-width="60"')+C_(X,Y,320,'none','stroke="#98c0f8" stroke-width="9"')+C_(X,Y,262,'#05050f',S(8))
for a in range(0,360,45): top+=AT(X,Y,R(-40,-350,80,96,'#7a5cd0',S(10))+R(-24,-338,48,12,'#d8c0ff'),1,a)
for r_,w,q in ((226,14,'#ff9a5a'),(190,18,'#ffd08a'),(152,12,'#fff0d0')): h_+=RG(X,Y,r_,q,w)
gl+=h_+f'<ellipse cx="{X}" cy="{Y}" rx="430" ry="62" fill="none" stroke="#ffb05a" stroke-width="24" transform="rotate(-10 {X} {Y})"/>'; ANIM['ring']=[X,Y]
for s,x in ((-1,1080),(1,2720)): pylon(x,-160,180,'#c08aff',110)
top+=LED(300,-30,640,130,'#1c1408')+LED(2860,-30,640,130,'#1c1408'); gl+=T(620,64,'約束失效',88,A_)+T(3180,64,'事件視界',88,A_)
# 4-3 地標：監視之眼
rail(3800,6400,600,(4000,6150),COL[2]); X,Y=5000,265
gl+=D(f'M{X-520} {Y}Q{X} {Y-330} {X+520} {Y}Q{X} {Y+330} {X-520} {Y}z','#6a8cff','opacity=".16"')+D(f'M{X-520} {Y}Q{X} {Y-330} {X+520} {Y}Q{X} {Y+330} {X-520} {Y}z','none','stroke="#8aa8ff" stroke-width="16"')+RG(X,Y,128,'#8aa8ff',14)+C_(X,Y,62,'#c8d8ff')+''.join(L(f'M{X+a} {Y-150+abs(a)*.12:.0f}l{a*.14:.0f} -70','#8aa8ff',11) for a in (-300,-150,0,150,300))
for x in (4390,5610): pylon(x,300,580,COL[2],80)
top+=LED(4700,470,600,110,'#0a1030'); gl+=T(5000,550,'潛伏走廊',78,'#a8c0ff')
# ---- 牆 ----
slab(0,3800,2200,c=A_); rail(800,3200,2600,(),COL[0]); top+=LED(1760,2430,680,126,'#081830'); gl+=T(2100,2524,'外環通道',88,COL[0]); slab(800,3400,4000,c=COL[0])
stack(2200,(3800,6400),(3200,6400),5000,COL[2],COL[1]); top+=LED(3900,2252,960,136,'#180c30')+LED(5460,2252,740,136,'#180c30'); gl+=T(4380,2352,'量子艙室',96,COL[1])+T(5830,2352,'疊加中',96,'#8ff0ff'); slab(3200,6400,4200,c=COL[1])
side(0,200,900,1,A_); side(0,1560,2200,1,A_); side(3600,200,1200,-1,A_); side(3600,1600,2200,-1,A_); side(6200,600,2200,-1,COL[2])
side(800,2600,4000,1,COL[0]); side(3200,2400,3200,1,COL[1]); side(3200,3600,4200,1,COL[1]); side(6200,2400,2800,-1,COL[1]); side(6200,3200,4200,-1,COL[1])
door(0,900,1560,1,'終局核心','#8a3a1c','#d89a2a','#ffc72e')
gate(3600,1200,1); gate(5000,2200,0); gate(3200,3200,1)
# ========== 岔路 量子裂隙 ==========
A_=COL[4]; cx,cy=8300,3100; d=floor(4,'crystal'); o=''; ANIM['portal']=[cx,cy]; RR=random.Random(17); ANIM['crack']=[]
for _ in range(15):   # 錯位的地磚殘影
    x,y=6400+200*RR.randrange(0,10),2000+200*RR.randrange(0,10); a,b=RR.choice((-46,-30,34,52)),RR.choice((-34,-22,26,38)); o+=R(x+a,y+b,190,190,'#3a2450','opacity=".75" stroke="#0a0614" stroke-width="7"')+R(x+a,y+b,190,190,'none','stroke="#8ff0ff" stroke-width="5" opacity=".55"')+R(x+a+12,y+b+9,190,190,'none','stroke="#ff6ad8" stroke-width="5" opacity=".5"')
for t0,n in ((2.62,9),(2.95,10),(3.22,10),(3.55,9),(2.2,6),(4.1,6)):
    x,y=cx+230*math.cos(t0),cy+230*math.sin(t0); pt=[[round(x),round(y)]]
    for _ in range(n): t=t0+RR.uniform(-.75,.75); l_=RR.uniform(130,240); x+=l_*math.cos(t); y+=l_*math.sin(t); pt.append([round(x),round(y)])
    q='M'+'L'.join(f'{u} {v}' for u,v in pt); ANIM['crack'].append(pt); o+=L(q,'#0a0614',34)+L(q,'#8a2a78',20)+L(q,'#ffb0ec',6,.9)
d+=clip(4,o)+C_(cx,cy,236,'#0a0614',S(12))
for k,(r_,q) in enumerate(((214,'#ff6ad8'),(172,'#c08aff'),(130,'#8ff0ff'),(88,'#ffd0f4'))): d+=RG(cx,cy,r_,q,20,.85,f'{r_*1.7:.0f} {r_*.5:.0f}')
d+=C_(cx,cy,56,'#fff0fc','opacity=".9"')+T(6900,2440,'裂隙',150,A_,.22)
flo+=d+clip(4,glow(4,(cx,cy,1000,800),(7000,2700,800,560)))
rail(6200,8800,2000,(6420,8620),A_); X,Y=7500,1530; top+=D(f'M{X-280} 1870h560l50 110h-660z','#34489a',S(12))   # 地標：破掉的傳送環
for a0,a1 in ((-215,-100),(-78,-8),(8,38),(142,150)):
    P1=[(X+330*math.cos(math.radians(t)),Y+330*math.sin(math.radians(t))) for t in range(a0,a1+1,4)]; q='M'+'L'.join(f'{u:.0f} {v:.0f}' for u,v in P1); top+=L(q,K,104)+L(q,'#5a3c9c',76)+L(q,'#b090f0',14)
gl+=''.join(f'<ellipse cx="{X}" cy="{Y}" rx="{a}" ry="{b}" fill="none" stroke="{q}" stroke-width="{w}" stroke-dasharray="{da}" transform="rotate({t} {X} {Y})"/>' for a,b,q,w,da,t in ((250,250,'#ff6ad8',16,'300 70',0),(196,206,'#c08aff',18,'220 90',30),(140,132,'#8ff0ff',14,'160 60',-20)))+C_(X,Y,62,'#ffe0f8'); ANIM['arch']=[X,Y]
top+=cub(X-560,1180,X+560,1780,34,('#5a3c9c','#ff6ad8','#34489a','#8ff0ff'))+LED(X-330,1820,660,140,'#200a28'); gl+=T(X,1924,'量子裂隙',108,A_)
side(8600,2000,4000,-1,A_); slab(6200,8800,4000,c=A_)
_g=gl; gl=''; gate(6200,2800,1); gl=_g+gl.replace('#3dffb0','#ff9a3c')
finish('#1c2468')
