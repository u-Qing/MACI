"""四名角色的所有動作。A＝正面（待機、往上下瞄準），B＝側身（往左右；朝左由遊戲左右翻轉）。
每名角色每個方向一張總圖：10 欄、每格 384×384、格子中心＝角色中心，順序見 TABLE。
用法：python3 frames.py <輸出資料夾> [--no-suits]（需要 rsvg-convert、Pillow）。"""
import math,os,sys
import human_heroes as B
import heroes as H
import acts as A
import gear as W
import styles as T
from PIL import Image
K,S=H.K,H.S;rad=math.radians;seg=A.seg;line=B.line;mix=A.mix;swoosh=T.swoosh
# 名稱、格數、說明。順序就是總圖裡的順序，HeroActs.cs 用同一張表。
TABLE=[('idle',4,'待機'),('blinkpad',0,''),('hurt',2,'受擊'),('shoot',2,'開槍（平射）'),
('move',6,'走路'),('shoot_up',2,'開槍（往上）'),
('run',6,'邊走邊開槍'),('shoot_down',2,'開槍（往下）'),
('run_up',6,'邊走邊開槍（往上）'),('charge',2,'蓄力（破壁者）'),
('run_down',6,'邊走邊開槍（往下）'),('special',2,'特別射擊'),
('dodge',4,'閃避'),('down',4,'倒下'),
('melee_0',4,'近戰第一段'),('melee_1',4,'近戰第二段'),
('melee_2',4,'近戰第三段／蓄力斬'),('melee_up',4,'往上近戰（正面）'),
('skill_f',4,'專屬技能 F'),('skill_q',4,'技能 Q'),
('skill_e',4,'技能 E'),('skill_r',4,'技能 R'),
('win',4,'過關'),('face',4,'臉：平常、眨眼、瞄準、用力')]
TABLE=[x for x in TABLE if x[1]]
COLS=10;CELL=384;A.BOX=(-64,384)
FACELESS={'idle','move','shoot','shoot_up','shoot_down','run','run_up','run_down','special'}

def hands(h,ang,back=0):
    """槍在遊戲裡繞著角色中心轉；算出兩隻手要放的位置（姿勢座標）。"""
    g,f={'agent':((34,20),(62,6)),'phantom':((32,22),(60,14)),'breaker':((30,20),(64,16)),'hunter':((30,18),(66,8))}[h]
    a=rad(ang);o=[];low=19*math.cos(a);out=52*max(0,-math.sin(a)) # 平舉時槍放低一點，不擋臉；往上時往外伸
    for x,y in(g,f):
        q=x-back+out;X=q*math.cos(a)-y*math.sin(a);Y=q*math.sin(a)+y*math.cos(a);o.append((128+X/.95,122.3+low+Y/.95))
    return o
def fist2(h,s,p,z=1.5,kind='fist'):
    """伸向鏡頭的手，畫大一點。"""
    x,y=p;return f'<g transform="translate({x} {y}) scale({z}) translate({-x} {-y})">{A.fist(h,s,(x+(2 if s<0 else -2),y-12),p,kind,(h=="agent" or h=="breaker") and s<0)}</g>'
def cracks(x,y,k=1):return ''.join(line(f'M{x} {y}l{a*k:.0f} {b*k:.0f} {c*k:.0f} {d*k:.0f}',4,None,.9) for a,b,c,d in((-26,4,-22,-3),(26,4,24,-4),(-14,9,-16,6),(15,9,18,5)))
def dust(x,y,n=1):return ''.join(f'<circle cx="{x+a}" cy="{y+b}" r="{r*n}" fill="#c8d4e4" opacity=".55"/>' for a,b,r in((-30,2,8),(-16,-3,6),(20,-2,7),(34,3,8)))
def spark(l,c='#7dffa8'):return ''.join(f'<path d="M{x-6} {y}h12M{x} {y-6}v12" stroke="{c}" stroke-width="4.4" stroke-linecap="round" filter="url(#g)"/>' for x,y in l)
def wrench(x,y,a,k=1):return f'<g transform="translate({x} {y}) rotate({a}) scale({k})"><path d="M-6-5h42l8-9 12 2-8 8v8l8 8-12 2-8-9h-42q-6-5 0-10z" fill="url(#st)" {S(4)}/></g>'
def oneblade(x,y,a,k=.42):
    d=B.P['d'];return f'<g transform="translate({x} {y}) rotate({a}) scale({k})"><path d="M-60 0L10-26 74 0 10 26z" fill="url(#dt)" {S(8)}/><path d="M-60 0L10-26 74 0 10 26z" fill="none" stroke="{d[0]}" stroke-width="5"/><path d="M-30 0H56" stroke="#fff" stroke-width="5"/></g>'
def fade(x,o):return f'<g opacity="{o}">{x}</g>'
def move(x,dx,dy=0,o=1,r=0):return f'<g transform="translate({dx} {dy}) rotate({r} 128 160)" opacity="{o}">{x}</g>'

def frame(h,name,i,t):
    """name 動作的第 i 格；t：0 正面（A）、16 側身（B）。"""
    P=B.P;a=P['a'];d=P['d'];side=t>0
    p=lambda L,R,mood='normal',**k:T.pose(h,L,R,mood,turn=t,**k)
    nf=dict(face=False)
    wide=((-9,0,8),(9,0,-7));lunge=((-16,0,14),(14,0,-8))
    IL,IR=T.IDLE[h]
    # ---------- 待機、走路、開槍 ----------
    if name=='idle':
        if not side:return B.figure(h,i/4,0)
        b=(0,.8,1.6,.8)[i];bob=(0,-3,-5,-2)[i];fr=''
        if h=='agent':fr=A.cube(IL[0]-8,IL[1]-40+bob,.36,-6+bob)+B.cubes([(IL[0]-30,IL[1]-14+bob,5,.9),(IL[0]+10,IL[1]-18-bob,4,.8)])
        if h=='phantom':fr=A.panel(218,150+bob*.7,46,36,-9)+B.cubes([(196,122+bob,5,.9),(238,176-bob,4,.7)],a)
        return p((IL[0],IL[1]-b),(IR[0],IR[1]-b),down=b,front=fr,kL='open' if h=='agent' else 'fist',bL=1,bR=-1,**nf)
    if name=='move':
        q=i/6
        if not side:return B.figure(h,q,1.15)
        s=math.sin(math.tau*q);c=math.cos(math.tau*q)
        fr=A.panel(216,146+c*3,42,33,-9) if h=='phantom' else ''
        return p((86-30*c,192-8*abs(c)),(168+26*c,190-10*abs(c)),lean=7,run=(q,1.5),front=fr,bL=1,bR=-1,**nf)
    AN={'shoot':0,'run':0,'special':0,'shoot_up':-42 if side else -90,'run_up':-42 if side else -90,'shoot_down':40 if side else 90,'run_down':40 if side else 90}
    if name in AN:
        ang=AN[name];kick=0;le=0;hd=(0,0,0);r=None;y=0
        if name.startswith('run'):r=(i/6,1.4 if side else 1.15);le=5 if side else 0
        elif name=='special':kick=(13,5)[i];le=(-10,-4)[i] if side else 0;hd=(-3,-2,-4) if side and i==0 else hd
        else:kick=(7,0)[i];le=(-5,0)[i] if side else 0
        if not side and name in('shoot','special'):ang=0
        g,f=hands(h,ang,kick);up=ang<-20
        lo=dict(oL='back',oR='back') if up else dict(oL='front',oR='front' if ang>20 and not side else 'mid')
        if not side and ang==90:g,f=(g[0]+2,g[1]),(f[0]+4,f[1])
        return p(g,f,lean=le,run=r,hd=hd,legs=wide if not r else ((0,0,0),)*2,down=3 if kick>4 and not r else 0,bL=1,bR=-1 if side else 1,**lo,**nf)
    if name=='face':
        m=('normal','blink','focus','power')[i];f=A.face(h,m)
        if side:f=f'<g transform="translate({128+t*1.15:.1f} 0) scale({1-t*.006:.3f} 1) translate(-128 0)">{f}</g>'
        return B.layer(f,h)
    # ---------- 受擊、閃避、倒下、過關 ----------
    if name=='hurt':
        if i==0:return p((40,140),(214,128),'hurt',lean=-13 if side else 6,hd=(-4,0,-8 if side else 7),kL='open',kR='open',legs=((6,-4,-10),(4,0,-6)),y=-3,front=A.rays(206,96,10,24,(-60,-20,20),'#fff',5))
        return p((66,178),(188,180),'grit',lean=-6 if side else 3,down=6,legs=wide)
    if name=='dodge':
        if i==0:return p((66,176),(196,190),'grit',lean=22,down=8,legs=((-22,-4,34),(12,0,-10)),front='',back='')
        if i in(1,2):
            x=lambda q,dx:p((104,196),(156,196),'closed',down=22,lean=6,bare=True,legs=((6,-6,0),(-6,-6,0)),rot=q,rc=(128,166),x=dx,y=-8)
            r=(110,235)[i-1];return fade(x(r-46,-30),.22)+fade(x(r-22,-14),.42)+x(r,0)
        return p((74,206),(186,196),'focus',lean=14,down=16,legs=wide,ground=dust(128,234,.8),kL='open')
    if name=='down':
        if i==0:return p((54,150),(204,146),'hurt',lean=-16 if side else 8,hd=(-3,0,-8),kL='open',kR='open',x=-6,legs=((4,0,-8),(6,-3,-10)),rim='r2')
        if i==1:return p((92,214),(166,212),'closed',lean=14 if side else 4,down=22,hd=(2,4,10 if side else 6),rim='r2',bare=h in('agent','hunter') and False)
        q,dx,dy=((46,6,10),(80,0,26))[i-2]
        return p((70,196),(184,198),'closed',kL='open',kR='open',rim='r2',rot=q,rc=(128,140),x=dx,y=dy)
    if name=='win':
        if i==0:return p((84,196),(172,196),'smile',down=12,legs=wide)
        if i==1:return p((58,86) if h!='agent' else (62,70),(198,150),'happy',y=-20,kL='open' if h!='breaker' else 'fist',bL=-1,legs=((-4,-4,12),(6,-8,-18)),oL='back',ground=f'<ellipse cx="128" cy="256" rx="40" ry="6" fill="#000" opacity=".25"/>')
        if i==2:return p((66,150),(190,150),'happy',down=9,legs=wide,bL=1,bR=-1)
        if h=='agent':return p((72,66),(178,196),'smile',kL='point',bL=-1,oL='back',back=A.cube(70,24,.5,10)+B.cubes([(40,40,7,.9),(98,20,6,.8),(44,70,5,.7)]))
        if h=='phantom':return p((70,204),(176,92),'wink',kR='point',bR=1,oR='front',front=A.panel(58,150,44,34,8),hd=(0,0,5))
        if h=='breaker':return p((86,130),(178,200),'smile',bare=True,oL='front',back=A.blade(92,136,-142,.58),bL=1)
        return p((108,176),(150,170),'calm',oL='front',oR='front',bL=1,bR=-1,sway=1,hd=(0,0,-4))
    SK={'charge','melee_0','melee_1','melee_2','melee_up','skill_f','skill_q','skill_e','skill_r'}
    assert name in SK,name
    return globals()[h](name,i,t,p,wide,lunge)
def two(p,draw,grip,ang,layer,mood,gap=15,**k):
    """雙手握的武器：grip 握把、ang 武器朝向（0 右、90 下、-90 上）。"""
    x,y=grip;L=(x,y);R=(x+gap*math.cos(rad(ang)),y+gap*math.sin(rad(ang)));w=draw(x,y,ang)
    ex={layer:k.pop(layer,'')+w};o={'back':dict(oL='back',oR='back'),'mid':dict(oL='front',oR='mid'),'front':dict(oL='front',oR='front')}[layer]
    if layer=='back':ex={'back':k.pop('over','')+w} # 舉過頭：武器在最後面
    o={**o,**{q:k.pop(q) for q in('oL','oR') if q in k}}
    return p(L,R,mood,bare=True,**ex,**o,**k)

# ================= 特務：方塊鎚、權限接管、衝擊波、護盾、過載 =================
def agent(n,i,t,p,wide,lunge):
    c=B.P['d'][1];side=t>0;Hm=lambda x,y,a:T.hammer(x,y,a,.6 if side else .5)
    two_=lambda *q,**k:two(p,Hm,*q,**k)
    if n=='charge':return ''
    if n=='melee_0':
        if side:return [lambda:two_((92,166),-152,'mid','grit',lean=-10,legs=wide,oL='front'),lambda:two_((142,172),-8,'mid','attack',lean=12,legs=lunge,front=swoosh(158,150,98,-84,16,c,22)),
            lambda:two_((150,184),30,'mid','attack',lean=14,legs=lunge,front=T.A.B.cubes([(250,190,9,.9),(262,160,7,.7),(240,214,6,.7)])),lambda:two_((132,180),14,'mid','focus',lean=5,legs=wide)][i]()
        return [lambda:two_((88,92),-122,'back','grit',lean=-6,legs=wide),lambda:two_((120,170),76,'front','attack',lean=3,down=5,legs=wide,mid=swoosh(128,170,92,-170,60,c,18) if 0 else '',ground=''),
            lambda:two_((126,180),104,'front','attack',down=8,legs=wide),lambda:two_((116,176),140,'front','focus',down=3,legs=wide)][i]()
    if n=='melee_1':
        if side:return [lambda:two_((100,190),146,'mid','grit',lean=4,down=5,legs=wide),lambda:two_((146,166),-6,'mid','attack',lean=4,legs=lunge,front=swoosh(158,160,98,70,-26,c,22)),
            lambda:two_((140,140),-52,'mid','attack',lean=-6,legs=lunge,oR='back'),lambda:two_((134,172),-14,'mid','focus',lean=2,legs=wide)][i]()
        return [lambda:two_((172,94),-56,'back','grit',lean=6,legs=wide),lambda:two_((136,172),102,'front','attack',lean=-3,down=5,legs=wide),
            lambda:two_((130,180),78,'front','attack',down=8,legs=wide),lambda:two_((134,176),44,'front','focus',down=3,legs=wide)][i]()
    if n=='melee_2':
        hit=lambda x:A.ring(x,238,58,15,c,6)+B.cubes([(x-52,206,9,.9),(x+44,200,10,.9),(x-34,184,7,.8),(x+58,176,7,.7)])+cracks(x,240)
        if side:return [lambda:two_((108,112),-112,'back','grit',lean=-12,y=-18,legs=((-4,-6,16),(8,-6,-14)),bL=-1),lambda:two_((150,164),34,'mid','attack',lean=16,down=6,legs=lunge,ground=hit(204),front=swoosh(142,140,96,-100,28,c,22)),
            lambda:two_((150,168),36,'mid','attack',lean=17,down=9,legs=lunge,ground=A.ring(200,240,72,17,c,4,.6)+dust(204,238)),lambda:two_((136,176),20,'mid','focus',lean=7,down=5,legs=wide)][i]()
        return [lambda:two_((114,58),-94,'back','grit',y=0,legs=((-4,-6,12),(4,-6,-12))),lambda:two_((122,176),90,'front','attack',down=9,legs=wide,ground=hit(128)),
            lambda:two_((122,172),90,'front','attack',down=12,legs=wide,ground=A.ring(128,242,78,18,c,4,.6)+dust(128,240)),lambda:two_((118,180),120,'front','focus',down=6,legs=wide)][i]()
    if n=='melee_up':return [lambda:two_((112,170),116,'front','grit',down=6,legs=wide),lambda:two_((116,56),-88,'back','attack',y=14,legs=wide,over=swoosh(128,92,104,-158,-22,c,20)),
            lambda:two_((142,60),-64,'back','attack',y=14,legs=wide),lambda:two_((122,168),-120,'front','focus',legs=wide)][i]()
    if n=='skill_f':
        if side:return [lambda:p((56,150),(180,176),'focus',lean=-8,legs=wide,bare=True,kL='open',bL=-1,oL='front',front=A.cube(44,122,.5,-10)+A.hexa(44,122,34,c,.16,3)),
            lambda:p((196,134),(104,196),'attack',lean=11,legs=lunge,bare=True,kL='open',bL=1,oL='front',front=line('M160 112Q196 92 226 96',6,c,.7)+A.cube(236,98,.48,14)+B.cubes([(210,116,7,.9),(224,82,6,.8)])),
            lambda:p((198,140),(104,196),'focus',lean=8,legs=lunge,bare=True,kL='open',bL=1,front=A.hexa(234,100,36,c,.2,4)+A.cube(234,100,.32)+B.cubes([(216,130,7,.8),(256,144,6,.7)])),
            lambda:p((112,176),(180,192),'normal',lean=2,bare=True,kL='open',front=B.cubes([(96,156,6,.9),(118,150,5,.7)]))][i]()
        return [lambda:p((74,80),(184,190),'focus',bare=True,kL='open',bL=-1,oL='back',back=A.cube(70,38,.5,-8)+A.hexa(70,38,36,c,.16,3),legs=wide),
            lambda:p((120,178),(188,186),'attack',down=5,legs=wide,bare=True,oL='front',front=fist2('agent',-1,(120,178),1.4,'open')+A.cube(122,218,.7,8)+B.cubes([(80,200,8,.9),(164,214,7,.8)])),
            lambda:p((120,178),(188,186),'focus',down=4,legs=wide,bare=True,front=A.hexa(122,206,48,c,.2,4)+A.cube(122,206,.38)),
            lambda:p((104,180),(180,196),'normal',bare=True,kL='open',front=B.cubes([(92,158,6,.9),(114,154,5,.7)]))][i]()
    if n=='skill_q':return [lambda:p((112,172),(146,172),'focus',down=9,legs=wide,bare=True,kL='open',kR='open',oL='front',oR='front',front=f'<circle cx="129" cy="168" r="17" fill="{c}" opacity=".7" filter="url(#g)"/><circle cx="129" cy="168" r="8" fill="#fff"/>'+A.rays(129,168,22,34,range(0,360,45),c,4)),
        lambda:p((52,168),(208,168),'attack',down=4,legs=lunge,bare=True,kL='open',kR='open',oL='front',oR='front',ground=A.ring(128,226,84,22,c,8)+A.ring(128,226,58,15,'#fff',4,.8)),
        lambda:p((44,158),(214,158),'attack',legs=lunge,bare=True,kL='open',kR='open',oL='front',oR='front',ground=A.ring(128,228,126,32,c,7,.8)+A.ring(128,228,94,24,c,4,.6)+B.cubes([(30,206,8,.8),(214,206,8,.8),(60,240,6,.7),(190,242,6,.7)])),
        lambda:p((72,196),(180,194),'normal',legs=wide,bare=True,kL='open',ground=A.ring(128,230,146,36,c,3,.35))][i]()
    if n=='skill_e':return [lambda:p((158,158),(108,158),'focus',down=5,legs=wide,bare=True,oL='front',oR='front',bL=1,bR=-1),
        (lambda:p((186,146),(206,164),'focus',lean=6,legs=lunge,bare=True,kL='open',kR='open',front=A.hexa(222,150,44,c,.3,5,.6))) if side else (lambda:p((96,166),(160,166),'focus',down=3,legs=wide,bare=True,oL='front',oR='front',kL='open',kR='open',front=A.hexa(128,176,46,c,.28,5))),
        lambda:p((178,150),(196,166),'focus',lean=3,legs=wide,bare=True,kL='open',kR='open') .replace('</g></g></g>','</g></g></g>')+A.hexa(128,136,118,c,.13,5) if side else p((92,164),(164,164),'focus',legs=wide,bare=True,oL='front',oR='front',kL='open',kR='open')+A.hexa(128,136,118,c,.13,5),
        lambda:p((82,192),(176,190),'normal',legs=wide,bare=True,kL='open')+A.hexa(128,136,122,c,.06,3)][i]()
    return [lambda:p((70,102),(180,192),'focus',legs=wide,bare=True,bL=-1,oL='front',kL='point'),
        lambda:p((92,176),(166,176),'grit',down=11,legs=wide,bare=True,front=A.rays(128,150,92,112,range(200,341,20),B.P['a'],5)),
        lambda:p((42,152),(214,152),'power',y=-6,legs=lunge,bare=True,oL='front',oR='front',kL='open',kR='open',back=A.rays(128,130,112,138,range(0,360,24),B.P['a'],6,.9),front=B.cubes([(28,110,10,.9),(222,100,10,.9),(40,72,8,.8),(212,60,8,.8),(24,190,7,.7),(228,184,7,.7)])),
        lambda:p((66,186),(190,186),'power',legs=wide,bare=True,oL='front',oR='front',back=A.rays(128,130,112,126,range(12,372,30),B.P['a'],4,.7),front=B.cubes([(34,92,8,.8),(216,84,8,.8),(48,46,6,.7),(204,40,6,.7)]))][i]()

# ================= 幻影：相位踢、後門、殘影飛刃、相位閃、複製貼上 =================
def phantom(n,i,t,p,wide,lunge):
    a=B.P['a'];d=B.P['d'];te=B.P['t'];side=t>0;kick=T.kick
    one=((0,0,0),(-8,0,0))
    if n=='charge':return ''
    cu=B.cubes([(238,150,8,.9),(250,178,6,.8),(226,196,7,.8)])
    def front_kick(k,x=112,y=228):
        """朝鏡頭踢：小腿縮短，鞋底放大。"""
        return seg([(116,198),(x,y-22)],34*k,K)+seg([(116,198),(x,y-22)],26*k,d[2],.95)+seg([(116,198),(x,y-22)],26*k,d[1],.6)+seg([(116,198),(x,y-22)],26*k,'url(#grid)')+f'<g transform="translate({x} {y}) scale({k})">'+B.data('M-20-16q20-10 40 0 6 16-2 32-18 8-36 0-8-16-2-32z','phantom',3.4)+f'<path d="M-12-8h24M-13 1h26M-11 10h22" stroke="{d[0]}" stroke-width="4" stroke-linecap="round"/></g>'
    if n=='melee_0':
        if side:return [lambda:p((92,170),(186,170),'focus',lean=-6,legs=one,bare=True,front=kick((132,200),(164,184),(140,206),28)),lambda:p((96,196),(196,134),'attack',lean=-9,legs=one,bare=True,kR='open',front=kick((132,200),(172,190),(222,180))+swoosh(140,196,118,-34,16,a,16)+cu),
            lambda:p((94,192),(194,142),'attack',lean=-7,legs=one,bare=True,kR='open',front=kick((132,200),(172,194),(216,190))+cu),lambda:p((88,186),(186,178),'smile',lean=-3,legs=one,bare=True,front=kick((132,200),(158,190),(150,216),28))][i]()
        return [lambda:p((74,166),(186,166),'focus',legs=((0,0,0),(4,0,0)),bare=True,front=kick((112,198),(100,186),(104,212),30)),lambda:p((58,160),(200,160),'attack',legs=((0,0,0),(6,0,0)),y=-4,bare=True,kL='open',kR='open',front=front_kick(1.35)+A.rays(112,226,40,56,(150,180,210,30,0,-30),a,5)),
            lambda:p((62,168),(196,168),'attack',legs=((0,0,0),(6,0,0)),bare=True,front=front_kick(1.2)),lambda:p((70,190),(186,190),'smile',legs=((0,0,0),(4,0,0)),bare=True,front=kick((112,198),(104,196),(106,220),29))][i]()
    if n=='melee_1':
        if side:return [lambda:p((84,186),(182,176),'focus',lean=-10,legs=one,bare=True,front=kick((130,198),(166,170),(146,188),28)),lambda:p((88,204),(182,170),'attack',lean=-20,legs=one,bare=True,kL='open',front=kick((130,198),(172,164),(220,128))+swoosh(140,176,124,24,-46,a,17)+B.cubes([(246,98,9,.9),(256,126,7,.8),(232,84,6,.8)])),
            lambda:p((88,204),(184,172),'attack',lean=-17,legs=one,bare=True,kL='open',front=kick((130,198),(172,170),(216,140))),lambda:p((88,190),(184,180),'smile',lean=-4,legs=one,bare=True,front=kick((130,198),(158,188),(152,214),28))][i]()
        return [lambda:p((68,176),(188,160),'focus',lean=5,legs=((0,0,0),(4,0,0)),bare=True,front=kick((112,198),(94,180),(112,196),30)),lambda:p((52,176),(202,140),'attack',lean=8,y=-6,legs=((0,0,0),(6,0,0)),bare=True,kL='open',kR='open',front=front_kick(1.5,120,222)+A.rays(120,222,46,62,(150,180,210,30,0,-30),a,5)),
            lambda:p((56,180),(198,150),'attack',lean=6,legs=((0,0,0),(6,0,0)),bare=True,front=front_kick(1.3,118,224)),lambda:p((70,190),(186,190),'smile',legs=((0,0,0),(4,0,0)),bare=True,front=kick((112,198),(104,196),(106,220),29))][i]()
    if n in('melee_2','melee_up'):
        ringf=A.ring(128,204,122,34,a,8)+A.ring(128,204,92,24,te,5,.8)
        f1=p((84,140),(196,150),'attack',lean=-8,y=-8,legs=one,bare=True,kL='open',kR='open',front=kick((132,200),(178,196),(228,192))+B.cubes([(246,168,9,.9),(240,212,8,.8)]))
        f2=f'<g transform="translate(256 0) scale(-1 1)">{p((84,140),(196,150),"attack",lean=-8,y=-8,legs=one,bare=True,kL="open",kR="open",front=kick((132,200),(178,198),(224,204)))}</g>'
        if n=='melee_up':
            up=lambda k:p((88,196),(176,190),'attack',lean=-14 if k else -6,legs=one,bare=True,kL='open',front=kick((122,198),(168,150),(188,84) if k==1 else (192,102))+(swoosh(128,150,116,-6,-74,a,17)+B.cubes([(206,46,9,.9),(228,70,7,.8)]) if k==1 else ''))
            return [lambda:p((84,186),(182,176),'focus',down=8,legs=wide,bare=False),lambda:up(1),lambda:up(2),lambda:p((88,190),(184,180),'smile',legs=wide)][i]()
        return [lambda:p((112,170),(150,168),'focus',down=12,lean=-6,legs=wide,oL='front',oR='front',bL=1,bR=-1),lambda:ringf+f1,lambda:fade(ringf,.6)+f2,lambda:p((76,196),(182,186),'smile',down=9,legs=wide,ground=dust(128,236,.7))][i]()
    ghost=lambda dx,o,m='smile':move(p(T.IDLE['phantom'][0],T.IDLE['phantom'][1],m),dx,0,o)
    door=lambda x,o=1:f'<g opacity="{o}"><path d="M{x} 30h64v204h-64z" fill="{te}" opacity=".16"/><path d="M{x} 30h64v204h-64z" fill="none" stroke="{te}" stroke-width="5" filter="url(#g)"/><path d="M{x+52} 128v18" stroke="#fff" stroke-width="5" stroke-linecap="round"/></g>'
    if n=='skill_f':
        def slices(x):
            o=''
            for k,(y0,h0,dx) in enumerate(((-32,86,0),(54,22,14),(76,34,-10),(110,20,18),(130,40,-6),(170,24,12),(194,100,0))):o+=f'<clipPath id="sl{k}"><rect x="-60" y="{y0}" width="400" height="{h0}"/></clipPath><g transform="translate({dx} 0)"><g clip-path="url(#sl{k})">{x}</g></g>'
            return o
        return [lambda:door(20,.6)+p((150,142),(178,206),'wink',kL='point',bL=1,lean=3,oL='front'),
            lambda:door(20)+ghost(-34,.25)+ghost(-16,.4)+move(p((100,176),(186,172),'smile',lean=16,legs=lunge),2,0,.62)+B.cubes([(70,70,10,.9),(60,120,9,.9),(80,176,10,.9),(196,90,8,.8),(212,150,8,.8)]),
            lambda:slices(p((84,186),(178,186),'smile',lean=6,down=4,legs=wide))+B.cubes([(40,60,10,.9),(214,70,9,.9),(36,150,9,.8),(220,176,10,.9)],te),
            lambda:p((78,206),(184,186),'wink',lean=8,down=15,legs=wide,ground=dust(128,236,.7)+A.ring(128,238,62,14,te,4,.7),kL='open')][i]()
    if n=='skill_q':
        bl=lambda l:''.join(oneblade(*q) for q in l)
        if side:return [lambda:p((158,160),(108,162),'focus',down=4,legs=wide,oL='front',oR='front',back=bl(((62,60,-120),(48,110,-170),(196,52,-60)))),
            lambda:p((190,150),(206,132),'attack',lean=12,legs=lunge,kL='open',kR='open',front=bl(((240,92,-14),(248,134,0),(238,176,14)))+line('M196 96h26M200 136h28M196 178h24',4,a,.8)),
            lambda:p((190,156),(206,140),'attack',lean=10,legs=lunge,kL='open',kR='open',front=line('M204 92h64M214 134h60M204 176h64',4,a,.55)),lambda:p((84,190),(180,186),'smile',legs=wide)][i]()
        return [lambda:p((158,160),(98,162),'focus',down=4,legs=wide,oL='front',oR='front',back=bl(((44,84,-160),(128,-8,-90),(212,84,-20)))),
            lambda:p((74,176),(182,176),'attack',down=4,legs=wide,oL='front',oR='front',kL='open',kR='open',front=bl(((70,226,110),(128,236,90),(186,226,70)))),
            lambda:p((66,170),(190,170),'attack',legs=wide,oL='front',oR='front',kL='open',kR='open',front=line('M72 216v34M128 222v40M184 216v34',4,a,.55)),lambda:p((74,192),(182,190),'smile',legs=wide)][i]()
    if n=='skill_e':
        me=lambda *q,**k:p(*q,**k);x=lambda:p((84,186),(178,182),'smile',lean=4,legs=wide)
        return [lambda:p((78,196),(188,112),'focus',kR='point',bR=1,oR='front',front=A.rays(192,86,8,20,(-120,-90,-60),te,4),legs=wide),
            lambda:move(x(),-22,0,.3)+move(x(),22,0,.3)+fade(x(),.72)+A.ring(128,140,96,112,te,4,.7),
            lambda:move(x(),-38,0,.18)+move(x(),38,0,.18)+move(x(),-18,0,.3)+move(x(),18,0,.3)+fade(x(),.55)+B.cubes([(28,80,9,.8),(216,72,9,.8),(20,170,8,.7),(224,180,8,.7)],te),
            lambda:fade(p((74,192),(182,190),'smile',legs=wide),.8)+A.ring(128,140,112,124,te,3,.4)][i]()
    return [lambda:p((112,168),(152,166),'focus',oL='front',oR='front',kL='point',kR='point',front=A.panel(128,184,74,32,0,2)+A.panel(210,120,48,38,-8)),
        lambda:p((96,170),(196,108),'smile',oL='front',oR='front',kR='point',bR=1,front=A.panel(214,84,58,46,-8)+A.rays(200,92,12,24,(-150,-110,150),'#fff',4)),
        lambda:ghost(-54,.55)+ghost(54,.55)+p((92,176),(176,92),'wink',kR='point',bR=1,oR='front',legs=wide)+B.cubes([(10,60,9,.9),(232,60,9,.9),(6,180,8,.8),(240,190,8,.8)],te),
        lambda:ghost(-60,.3)+ghost(60,.3)+p((74,196),(182,192),'smile',legs=wide)][i]()

# ================= 破壁者：大劍、蓄力斬、開門、震地、防火門、搶修模式 =================
def breaker(n,i,t,p,wide,lunge):
    a=B.P['a'];side=t>0;Bl=lambda x,y,q:A.blade(x,y,q,.62 if side else .5);two_=lambda *q,**k:two(p,Bl,*q,gap=14,**k)
    if n=='charge':
        r=A.rays(128,120,112,(132,142)[i],range((0,12)[i],360,24),a,(4,6)[i],.8);g=(-150,-153)[i] if side else (-122,-125)[i]
        return two_((88,164) if side else (84,122),g,'mid' if side else 'back','grit',lean=-9 if side else -4,down=7+i*2,legs=lunge,**({'back':r} if side else {'over':r}))
    if n=='melee_0':
        if side:return [lambda:two_((104,108),-128,'back','grit',lean=-12,legs=wide,bL=-1),lambda:two_((152,170),-4,'mid','attack',lean=13,legs=lunge,front=swoosh(146,146,112,-100,10,a,26)),
            lambda:two_((154,184),32,'mid','attack',lean=18,down=6,legs=lunge,front=cracks(246,236,.7)),lambda:two_((136,184),20,'mid','focus',lean=8,down=3,legs=wide)][i]()
        return [lambda:two_((108,78),-100,'back','grit',y=6,legs=wide),lambda:two_((122,166),84,'front','attack',down=6,legs=wide),
            lambda:two_((124,174),94,'front','attack',down=11,legs=wide,ground=cracks(126,250)+dust(128,242)),lambda:two_((114,174),130,'front','focus',down=5,legs=wide)][i]()
    if n=='melee_1':
        if side:return [lambda:two_((96,184),152,'mid','grit',lean=2,down=6,legs=wide),lambda:two_((152,166),-10,'mid','attack',lean=8,legs=lunge,front=swoosh(146,160,132,64,-34,a,30)),
            lambda:two_((146,136),-58,'mid','attack',lean=-6,legs=lunge,oR='back'),lambda:two_((130,168),-22,'mid','focus',lean=-1,legs=wide)][i]()
        return [lambda:two_((166,132),-34,'back','grit',lean=7,legs=wide),lambda:two_((142,172),128,'front','attack',lean=-4,down=6,legs=wide,ground=''),
            lambda:two_((112,176),158,'front','attack',lean=-7,down=8,legs=wide),lambda:two_((118,178),140,'front','focus',down=4,legs=wide)][i]()
    if n=='melee_2':
        rg=A.ring(128,190,140,44,a,10)+A.ring(128,190,110,34,'#ffe0a8',4,.8)
        if side:return [lambda:two_((100,112),-140,'back','grit',lean=-16,y=-8,legs=lunge,over=A.rays(60,70,20,38,range(0,360,45),a,5)),lambda:rg+two_((156,172),4,'mid','attack',lean=16,legs=lunge),
            lambda:fade(rg,.5)+two_((150,170),32,'mid','attack',lean=18,down=8,legs=lunge,ground=cracks(228,240,1.2)+dust(210,240)),lambda:two_((134,186),26,'mid','grit',lean=9,down=7,legs=wide)][i]()
        return [lambda:two_((114,74),-92,'back','grit',y=2,legs=wide,over=A.rays(112,-34,18,32,range(0,360,45),a,5)),lambda:rg+two_((120,168),88,'front','attack',down=7,legs=wide),
            lambda:fade(rg,.5)+two_((122,178),92,'front','attack',down=14,legs=wide,ground=cracks(126,250,1.3)+dust(128,242)),lambda:two_((112,178),128,'front','grit',down=7,legs=wide)][i]()
    if n=='melee_up':return [lambda:two_((106,180),118,'front','grit',down=8,legs=wide),lambda:two_((124,74),-88,'back','attack',y=14,legs=wide,over=swoosh(128,96,108,-162,-18,a,24)),
            lambda:two_((146,84),-56,'back','attack',y=14,legs=wide),lambda:two_((118,166),-130,'front','focus',legs=wide)][i]()
    if n=='skill_f':
        wind=lambda s:''.join(line(f'M{x+s} {y}h{l}',5,a,.75) for x,y,l in((14,110,38),(-6,150,48),(10,196,34)))
        if side:return [lambda:two_((104,178),-4,'mid','grit',lean=-6,down=9,legs=wide),*[lambda k=k:two_((146,170+(k%2)*2),4,'mid','attack',lean=20,run=(k/3,1.9),front=wind(k*6),y=-2) for k in range(3)]][i]()
        up=lambda k:two_((120,172+(k%2)*2),90,'front','attack',down=4,run=(k/3,1.6),back=''.join(line(f'M{x} {y}v-{l}',5,a,.7) for x,y,l in((52,40+k*5,34),(204,46-k*4,38),(128,6,20))))
        return [lambda:two_((112,150),100,'front','grit',down=9,legs=wide),*[lambda k=k:up(k) for k in range(3)]][i]()
    if n=='skill_q':return [lambda:p((66,58),(180,186),'grit',y=-12,legs=((-6,-4,12),(6,-6,-14)),bL=-1,oL='front',front=A.rays(66,52,18,32,range(180,361,30),a,5)),
        lambda:p((112,222),(182,196),'attack',lean=16 if side else 4,down=18,legs=lunge,oL='front',ground=cracks(112,240,1.5)+A.ring(112,238,70,18,a,8),front=A.rays(112,226,22,40,(200,230,310,340),a,5)),
        lambda:p((112,224),(184,198),'attack',lean=17 if side else 4,down=20,legs=lunge,oL='front',ground=cracks(112,240,2)+A.ring(118,238,128,30,a,7,.8)+A.ring(118,238,92,22,a,4,.6)+dust(80,226)+dust(176,228)),
        lambda:p((82,200),(182,194),'normal',down=5,legs=wide,oL='front',ground=cracks(112,240,1.4))][i]()
    if n=='skill_e':
        dr=lambda x,w,o,h0=150:f'<g opacity="{o}"><path d="M{x} {238-h0}h{w}v{h0}h-{w}z" fill="url(#bld)" {S(6)}/><path d="M{x} {238-h0}h{w}v{h0}h-{w}z" fill="url(#grid)"/><path d="M{x+5} {238-h0+5}h{w-10}v{h0-10}h-{w-10}z" fill="none" stroke="{B.P["d"][0]}" stroke-width="3"/></g>'
        if side:return [lambda:p((150,206),(176,204),'grit',lean=16,down=14,legs=lunge,kL='open',kR='open',front=dr(208,34,.7,34)),lambda:p((186,120),(204,130),'attack',lean=2,legs=lunge,kL='open',kR='open',front=dr(214,36,.85,120)),
            lambda:p((192,150),(206,166),'focus',lean=9,legs=lunge,kL='open',kR='open',front=dr(216,38,1,168)),lambda:p((96,186),(184,180),'normal',legs=wide,front=dr(220,38,.6,168))][i]()
        return [lambda:p((90,210),(166,210),'grit',down=16,legs=wide,oL='front',oR='front',kL='open',kR='open',front=dr(66,124,.7,24)),lambda:p((84,150),(172,150),'attack',legs=wide,oL='front',oR='front',kL='open',kR='open',front=dr(60,136,.5,62)),
            lambda:p((86,158),(170,158),'focus',legs=wide,oL='front',oR='front',kL='open',kR='open',front=dr(56,144,.62,86)),lambda:p((66,196),(184,192),'normal',legs=wide,front=dr(56,144,.35,86))][i]()
    g='#7dffa8'
    return [lambda:p((112,176),(178,150),'focus',legs=wide,oL='front',oR='front',bR=-1,front=wrench(178,150,-60,.95)),
        lambda:p((108,178),(142,166),'grit',down=3,legs=wide,oL='front',oR='front',bL=1,front=wrench(138,166,170,.95)+spark([(88,140),(110,206),(70,176)])),
        lambda:p((108,178),(142,176),'grit',down=4,legs=wide,oL='front',oR='front',bL=1,front=wrench(138,178,196,.95)+spark([(76,150),(122,212),(96,214),(62,190)])),
        lambda:p((54,118),(202,118),'power',legs=lunge,bL=1,bR=-1,oL='front',oR='front',back=A.rays(128,120,112,132,range(180,361,20),g,5,.85),front=spark([(34,90),(222,88),(44,176),(214,180)]))][i]()

# ================= 獵手：雙刀、鎖定、穿甲彈、迴旋刀、日誌追蹤 =================
def hunter(n,i,t,p,wide,lunge):
    a=B.P['a'];side=t>0;kn=A.knife
    def cut(L,R,aL,aR,mood,oL='front',oR='back',**k):
        """左右手各一把刀。"""
        kl,kr=kn(*L,aL,.46),kn(*R,aR,.46);ex={'back':'','mid':'','front':''}
        ex[oL]+=kl;ex[oR]+=kr
        for q in ex:ex[q]=k.pop(q,'')+ex[q] if q=='back' else ex[q]+k.pop(q,'') # 背後的刀光要在刀的後面
        return p(L,R,mood,bare=True,oL=oL,oR=oR,**ex,**k)
    if n=='charge':return ''
    if n in('melee_0','melee_1'):
        z=n=='melee_1'
        if side:return [lambda:cut((62,150) if not z else (78,190),(196,96) if not z else (190,186),-150 if not z else 150,-110 if not z else 70,'grit',lean=-8 if not z else 4,legs=wide,oR='back',down=0 if not z else 5),
            lambda:cut((168,184),(200,138),24 if not z else -20,-26 if not z else 20,'attack',lean=14,legs=lunge,front=swoosh(168,160,88,-64 if not z else 60,40 if not z else -44,a,14)+swoosh(168,160,70,56 if not z else -50,-36 if not z else 34,'#ffd0d8',8)),
            lambda:cut((150,204) if not z else (164,150),(196,176) if not z else (190,110),62 if not z else -40,40 if not z else -66,'attack',lean=16 if not z else 6,legs=lunge),lambda:cut((104,190),(184,180),28,-14,'focus',lean=5,legs=wide)][i]()
        return [lambda:cut((60,92),(196,92),-120 if not z else -60,-60 if not z else -120,'grit',legs=wide,oL='back'),lambda:cut((112,178),(148,178),52 if not z else 116,128 if not z else 64,'attack',down=6,legs=wide,oR='front',mid=''),
            lambda:cut((82,196),(178,196),128,52,'attack',down=7,legs=wide,oR='front'),lambda:cut((74,186),(184,186),110,70,'focus',down=3,legs=wide,oR='front')][i]()
    if n=='melee_2':
        if side:return [lambda:cut((66,176),(150,170),168,176,'grit',lean=-6,down=10,legs=wide,oR='mid'),lambda:cut((196,152),(208,164),0,4,'attack',lean=20,legs=((-24,-4,34),(16,0,-10)),front=line('M88 120h70M70 150h80M92 196h60',5,a,.7)+A.rays(276,150,-4,10,(150,180,210),'#fff',5)),
            lambda:cut((184,176),(206,132),40,-38,'attack',lean=16,legs=lunge),lambda:cut((104,190),(184,180),28,-14,'focus',lean=5,legs=wide)][i]()
        return [lambda:cut((104,120),(152,120),-70,-110,'grit',y=-8,legs=wide,oR='front'),lambda:cut((116,186),(142,186),86,94,'attack',down=10,legs=wide,oR='front'),lambda:cut((90,192),(168,192),140,40,'attack',down=8,legs=wide,oR='front'),lambda:cut((74,186),(184,186),110,70,'focus',down=3,legs=wide,oR='front')][i]()
    if n=='melee_up':return [lambda:cut((86,196),(170,196),130,50,'grit',down=8,legs=wide,oR='front'),lambda:cut((84,62),(172,62),-72,-108,'attack',y=14,legs=wide,oL='back',back=swoosh(128,94,104,-158,-22,a,15)),
            lambda:cut((54,92),(204,92),-122,-58,'attack',y=10,legs=wide,oL='back'),lambda:cut((74,186),(184,186),110,70,'focus',legs=wide,oR='front')][i]()
    if n=='skill_f':
        if side:return [lambda:p((112,92),(184,190),'aim',kL='point',bL=-1,oL='front',legs=wide,front=A.rays(150,98,18,28,(-60,-30,0,30),a,4)),lambda:p((202,142),(176,186),'aim',lean=5,kL='point',bL=1,oL='front',legs=wide,front=A.reticle(250,130,34)),
            lambda:p((204,142),(176,186),'focus',lean=5,kL='point',bL=1,oL='front',legs=wide,front=A.reticle(250,130,20)+''.join(f'<path d="M{250+sx*30} {130+sy*18}v{sy*12}h{-sx*12}" stroke="#fff" stroke-width="4" fill="none"/>' for sx in(-1,1) for sy in(-1,1))),
            lambda:p((82,192),(182,188),'normal',legs=wide)][i]()
        return [lambda:p((100,86),(184,190),'aim',kL='point',bL=-1,oL='front',legs=wide,front=A.rays(152,98,18,28,(-60,-30,0,30),a,4)),lambda:p((118,172),(184,190),'aim',legs=wide,oL='mid',front=fist2('hunter',-1,(118,172),1.35,'point')+A.reticle(122,214,34)),
            lambda:p((118,172),(184,190),'focus',legs=wide,front=fist2('hunter',-1,(118,172),1.35,'point')+A.reticle(122,214,21)),lambda:p((74,192),(182,190),'normal',legs=wide)][i]()
    if n=='skill_q':
        glowr=lambda x,y:f'<circle cx="{x}" cy="{y}" r="10" fill="{a}" filter="url(#g)"/><circle cx="{x}" cy="{y}" r="5" fill="#fff"/>'
        q=[lambda:p((112,190),(146,160),'focus',legs=wide,oL='front',oR='front',mid=A.rifle(118,186,-68,.56),front=glowr(164,196)),
            lambda:p((116,182),(142,140),'grit',legs=wide,oL='front',oR='front',mid=A.rifle(118,182,-68,.56),front=A.rays(142,140,16,28,(-120,-60,0,60),a,4)),
            (lambda:p((158,150),(192,142),'aim',lean=4,legs=lunge,oL='front',oR='mid',mid=A.rifle(156,146,0,.6),front=glowr(274,142)+A.rays(274,142,14,26,(-60,-20,20,60),a,4))) if side else (lambda:p((108,152),(120,182),'aim',legs=wide,oL='front',oR='front',mid='',front='').replace('</g></g></g>','</g></g></g>')),
            lambda:p((112,190),(146,168),'normal',legs=wide,oL='front',oR='front',mid=A.rifle(118,186,-60,.56))]
        if not side and i==2:return p((112,156),(120,180),'aim',legs=wide,oL='front',oR='front',mid=A.rifle(118,146,84,.56),front=glowr(130,258))
        return q[i]()
    if n=='skill_e':
        rg=A.ring(128,182,118,36,a,9)+A.ring(128,182,92,27,'#ffd0d8',4,.9)
        f1=lambda:cut((58,176),(204,166),172,-8,'attack',legs=lunge,oR='front',sway=1)
        return [lambda:cut((150,176),(110,178),-14,194,'grit',down=13,legs=wide,oR='front'),lambda:rg+f1(),lambda:fade(rg,.5)+f'<g transform="translate(256 0) scale(-1 1)">{f1()}</g>',
            lambda:cut((66,204),(190,176),160,-20,'focus',down=16,lean=10 if side else 0,legs=lunge,oR='front',ground=dust(128,236))][i]()
    pn=lambda k,o:fade(A.panel(34,96,62,54,6,4)+A.panel(224,96,62,54,-6,4)+(A.panel(40,170,50,34,6,3)+A.panel(218,170,50,34,-6,3) if k else ''),o)
    return [lambda:p((74,100),(184,190),'closed' if 0 else 'focus',kL='point',bL=-1,oL='front',legs=wide,front=A.rays(62,92,10,22,(150,180,210),a,4)),
        lambda:pn(0,.9)+p((74,100),(196,150),'focus',kL='point',kR='open',bL=-1,oL='front',oR='front',legs=wide),
        lambda:pn(1,1)+p((58,150),(200,150),'power',kL='open',kR='open',oL='front',oR='front',legs=wide)+A.reticle(34,96,13)+A.reticle(224,96,13)+A.reticle(218,170,10),
        lambda:pn(1,.35)+p((76,192),(182,190),'normal',legs=wide)][i]()

# ================= 五官跟著頭 =================
def faceat(h,name,i,t):
    """這一格的頭比正常位置移動多少（像素，y 往下）、轉幾度；臉的圖層照著放。"""
    if t==0 and name in('idle','move'):
        q,a=(i/4,0) if name=='idle' else (i/6,1.15);m=T.mul(T.rotm(0,-abs(H.sn(q))*4*a,0),T.rotm(0,-abs(H.sn(q,.06))*1.5*a,H.sn(q)*a*1.6,128,130))
    else:frame(h,name,i,t);m=T.HEAD
    k=.95;cx,cy=128,236+(128-236)/k # 格子中心換回姿勢座標
    x,y=m[0]*cx+m[1]*cy+m[2],m[3]*cx+m[4]*cy+m[5]
    return round((x-cx)*k,2),round((y-cy)*k,2),round(math.degrees(math.atan2(m[3],m[0])),2)
def facetable():
    """產生 HeroFaces.cs；四名角色相同，逐一核對。"""
    o=[]
    for t in(0,16):
        for n,k,_ in TABLE:
            if n not in FACELESS:continue
            r=[]
            for h in B.BASE:palette(h,None);r.append([faceat(h,n,i,t) for i in range(k)])
            assert all(q==r[0] for q in r),(n,r)
            o.append((t,n,r[0]))
    return o
CS={'idle':'Idle','move':'Move','shoot':'Shoot','shoot_up':'ShootUp','shoot_down':'ShootDown','run':'Run','run_up':'RunUp','run_down':'RunDown','special':'Special'}
def facecs(path):
    u=lambda v:f'{v/150:.4f}'.rstrip('0').rstrip('.').replace('-0','-0') if abs(v)>.004 else '0'
    f=lambda v:(u(v)+'f') if '.' in u(v) else u(v)
    g=lambda v:(f'{v:g}f' if '.' in f'{v:g}' else f'{v:g}')
    body=[]
    for t in(0,16):
        body.append(f'        private static readonly Dictionary<HeroAct, Vector3[]> {"Side" if t else "Front"} = new Dictionary<HeroAct, Vector3[]>\n        {{')
        rows=[(n,l) for q,n,l in facetable() if q==t]
        for j,(n,l) in enumerate(rows):
            body.append(f'            {{ HeroAct.{CS[n]}, new[] {{ '+', '.join(f'new Vector3({f(x)}, {f(-y)}, {g(-r+0)})' for x,y,r in l)+' } }'+(',' if j<len(rows)-1 else ''))
        body.append('        };\n')
    open(path,'w').write('''using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 五官跟著頭移動：待機、走路、開槍的每一格，頭比平常移動多少（x、y，單位）與轉幾度（z）。
    /// 由 art_source/frames.py 的 facecs 產生，圖改了要一起重新產生，不要手動修改。
    /// </summary>
    public static class HeroFaces
    {
'''+'\n'.join(body)+'''
        public static int CountOf(HeroAct act, bool side)
        {
            Vector3[] frames;
            return (side ? Side : Front).TryGetValue(act, out frames) ? frames.Length : 0;
        }

        /// <param name="flip">身體左右翻轉時，位移與角度也要翻。</param>
        public static Vector3 At(HeroAct act, int frame, bool side, bool flip)
        {
            Vector3[] frames;
            if (!(side ? Side : Front).TryGetValue(act, out frames))
            {
                return Vector3.zero;
            }

            Vector3 offset = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
            return flip ? new Vector3(-offset.x, offset.y, -offset.z) : offset;
        }
    }
}
''')

# ================= 輸出 =================
SETS=[None,'crimson','gold','shadow']
def palette(h,suit):
    B.P={**B.BASE[h],**(B.SUITS[suit] if suit else {})}
    if suit:B.P['ringc']=B.P['a'] if suit!='gold' else '#ffd24a'
def cells(h,t,suit=None):
    palette(h,suit)
    for n,k,_ in TABLE:
        for i in range(k):
            sv=frame(h,n,i,t);yield n,i,(T.render(h,sv,t) if sv else None)
def sheet(h,t,suit=None):
    o=Image.new('RGBA',(COLS*CELL,-(-sum(k for _,k,_ in TABLE)//COLS)*CELL))
    for j,(n,i,im) in enumerate(cells(h,t,suit)):
        if im:o.paste(im,(j%COLS*CELL,j//COLS*CELL))
    return o
def path(out,h,t,suit):return os.path.join(out,*(['Cosmetics',suit,h] if suit else ['Characters',h]),'acts_'+('side' if t else 'front')+'.png')
def reduce(im,n=256):
    """整張圖歸到 256 色（含透明度），檔案約四分之一大小，看不出差別。"""
    import cv2,numpy as np
    a=np.asarray(im).astype(np.float32);al=a[...,3];m=al>0;px=a[m];f=np.c_[px[:,:3]*(px[:,3:]/255),px[:,3]*1.2].astype(np.float32)
    rng=np.random.default_rng(1);u=np.unique(f.round().astype(np.int16),axis=0).astype(np.float32)
    # 一半照面積、一半照出現過的顏色取樣，小面積的亮色才不會不見
    sm=np.r_[f[rng.integers(0,len(f),40000)],u[rng.integers(0,len(u),20000)]];cv2.setRNGSeed(5)
    _,_,c=cv2.kmeans(sm,n-1,None,(3,14,.5),1,cv2.KMEANS_PP_CENTERS)
    lab=np.empty(len(f),np.uint8);cc=(c*c).sum(1)
    for i in range(0,len(f),200000):lab[i:i+200000]=(cc-2*f[i:i+200000]@c.T).argmin(1)
    ca=np.clip(c[:,3]/1.2,1,255);rgb=np.clip(c[:,:3]/(ca[:,None]/255),0,255);ca[ca>250]=255
    idx=np.zeros(al.shape,np.uint8);idx[m]=lab+1
    o=Image.fromarray(idx,'P');o.putpalette(np.r_[[[0,0,0]],rgb].round().astype(np.uint8).tobytes(),'RGB')
    return o,bytes([0,*ca.round().astype(int).tolist()])
def job(a):
    """原色 150 PPU；配色版縮成三分之二（100 PPU），遊戲畫面約 77 PPU，仍然夠清楚。"""
    out,h,t,suit=a;p=path(out,h,t,suit);os.makedirs(os.path.dirname(p),exist_ok=True);im=sheet(h,t,suit)
    if suit:
        import cv2,numpy as np
        q=np.asarray(im).astype(np.float32);q[...,:3]*=q[...,3:]/255;q=cv2.resize(q,None,fx=2/3,fy=2/3,interpolation=cv2.INTER_AREA);q[...,:3]/=np.maximum(q[...,3:]/255,1e-3);im=Image.fromarray(np.clip(q,0,255).round().astype(np.uint8),'RGBA')
    im,tr=reduce(im);im.save(p,transparency=tr);return p
if __name__=='__main__':
    from multiprocessing import Pool
    out=sys.argv[1];J=[(out,h,t,s) for s in(SETS[:1] if '--no-suits' in sys.argv else SETS) for h in B.BASE for t in(0,16)]
    with Pool(2) as q:
        for p in q.imap_unordered(job,J):print(p,flush=True)
