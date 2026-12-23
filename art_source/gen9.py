"""FR-9 的美術：新圖示、教學提示、警告條紋、修復包、開場與結局圖片。先執行 gen8（需要 *_full.svg 與共用函式）。"""
import random,re,os,subprocess,math
from PIL import Image
g8=open('gen8.py').read();exec(g8.split('# ---------- 面板')[0])
a=g8.index('def inner(n):');b=g8.index("pd,pb,ps=inner(");exec(g8[a:b])
def icon(n,b,w=10,d=UI):out(n,128,128,'',f'<g fill="none" stroke="#fff" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round">{b}</g>',d)
# ---------- 圖示 ----------
icon('ic_book','<path d="M64 34Q44 20 16 24V98Q44 94 64 108 84 94 112 98V24Q84 20 64 34zM64 34V106"/>')
icon('ic_music','<path d="M48 92V30L102 18V80"/><circle cx="34" cy="92" r="14" fill="#fff"/><circle cx="88" cy="80" r="14" fill="#fff"/>')
icon('ic_spark','<path d="M70 12L30 70H60L52 116 98 52H68z" fill="#fff"/>',6)
icon('ic_shake','<rect x="40" y="26" width="48" height="76" rx="8"/><path d="M22 44V84M106 44V84M8 54V74M120 54V74"/>')
icon('ic_screen','<path d="M16 46V22H42M86 22H112V46M112 82V106H86M42 106H16V82"/>',12)
icon('ic_trophy','<path d="M40 18H88V50a24 24 0 0 1-48 0z" fill="#fff"/><path d="M40 28H18q0 30 26 32M88 28H110q0 30-26 32M64 74V94M42 108H86M48 94H80" />',10,RU)
# ---------- 教學提示 192×128 ----------
cap=lambda x,y,w,t:f'<g><rect x="{x}" y="{y}" width="{w}" height="48" rx="9" fill="#5e6f9c"/><rect x="{x}" y="{y}" width="{w}" height="42" rx="9" fill="#e6edfb"/><text x="{x+w/2}" y="{y+31}" text-anchor="middle" font-family="Chakra Petch, Noto Sans CJK TC" font-weight="700" font-size="{28 if len(t)<2 else 24}" fill="#1b2747">{t}</text></g>'
H=lambda n,b,d='':out(n,192,128,d,b,RU)
H('hint_move',cap(72,12,48,'W')+cap(20,64,48,'A')+cap(72,64,48,'S')+cap(124,64,48,'D'))
H('hint_fire',f'<g transform="translate(34 14) scale(1.1)"><rect x="24" y="8" width="48" height="76" rx="24" fill="#dfe8f8" stroke="#5e6f9c" stroke-width="5"/><path d="M26 41V32Q27 12 46 10V41z" fill="{MG}"/><path d="M48 10V40M26 42H70" stroke="#5e6f9c" stroke-width="5"/></g><path d="M128 40H178M128 62H166M128 84H178" stroke="{CY}" stroke-width="9" stroke-linecap="round"/>')
H('hint_dodge',cap(46,44,122,'Space')+f'<path d="M6 58H34M14 78H34" stroke="{CY}" stroke-width="8" stroke-linecap="round"/>')
H('hint_arrow',f'<path d="M24 64H142M104 26L146 64 104 102" fill="none" stroke="{CY}" stroke-width="16" stroke-linecap="round" stroke-linejoin="round"/>')
H('hint_gate',f'<path d="M18 14V114M174 14V114" stroke="#8fa3cf" stroke-width="14"/>'+''.join(f'<path d="M30 {y}H162" stroke="{MG}" stroke-width="9"/>' for y in(34,64,94)))
ci=open('svg/ic_core.svg').read();cd=ci[ci.index('<defs>')+6:ci.index('</defs>')];cb=ci[ci.index('</defs>')+7:ci.rindex('</svg>')]
H('hint_core',f'<g transform="translate(32 0)">{cb}</g>',cd)
H('hint_part',f'<circle cx="96" cy="64" r="34" fill="none" stroke="{CY}" stroke-width="9"/><path d="M96 6V34M96 94V122M38 64H66M126 64H154" stroke="#fff" stroke-width="8" stroke-linecap="round"/><path d="M102 42L86 66 106 70 90 92" fill="none" stroke="{GD}" stroke-width="8" stroke-linejoin="round"/>')
out('warn_stripe',2560,24,'',''.join(f'<path d="M{x} 24L{x+24} 0H{x+60}L{x+36} 24z" fill="#fff"/>' for x in range(-40,2560,72)),RU)
out('pickup_repair',160,160,lg('p',(0,'#eafff2'),(1,'#9fe8bd'))+rim('r','#39ff8a',3,7),'<g filter="url(#r)"><rect x="34" y="44" width="92" height="76" rx="14" fill="url(#p)" stroke="#0c3a22" stroke-width="6"/><path d="M60 44V34q0-6 6-6H94q6 0 6 6V44" fill="none" stroke="#0c3a22" stroke-width="8"/></g><path d="M80 58V106M56 82H104" stroke="#12a85a" stroke-width="18"/><rect x="42" y="52" width="76" height="10" rx="5" fill="#fff" opacity=".7"/>',RU)
# ---------- 劇情圖片 1920×810（文字面板會蓋住下方四分之一） ----------
W,HH,GY=1920,810,560
RS=R+'/Resources/Story';os.makedirs(RS,exist_ok=True)
def city(seed,far,near,lit,cols,h=1.):
    r=random.Random(seed);o=''
    for c,lo,hi,step,k in((far,180,380,78,.6),(near,90,270,64,1.)):
        x=-20
        while x<W:
            w=r.randint(step-18,step+42);t=r.randint(lo,hi)*h;y=GY-t;o+=f'<rect x="{x}" y="{y:.0f}" width="{w}" height="{t+4:.0f}" fill="{c}"/>'
            if r.random()<.25:o+=f'<path d="M{x+w/2} {y:.0f}v-34" stroke="{c}" stroke-width="4"/><circle cx="{x+w/2}" cy="{y-36:.0f}" r="4" fill="{MG}"/>'
            for yy in range(int(y)+16,GY-12,22):
                for xx in range(x+10,x+w-12,17):
                    if r.random()<lit*k:o+=f'<rect x="{xx}" y="{yy}" width="8" height="11" fill="{r.choice(cols)}" opacity="{r.uniform(.45,1):.2f}"/>'
            x+=w+r.randint(0,6)
    return o
def stars(seed,n=130,c='#dfe8ff'):
    r=random.Random(seed);return ''.join(f'<circle cx="{r.randint(0,W)}" cy="{r.randint(0,360)}" r="{r.choice([1,1,1.6])}" fill="{c}" opacity="{r.uniform(.3,.9):.2f}"/>' for _ in range(n))
def floor(c,vx=960,bg='#080418'):
    return f'<rect y="{GY}" width="{W}" height="{HH-GY}" fill="{bg}"/><g stroke="{c}" stroke-width="3" opacity=".75">'+''.join(f'<path d="M0 {GY+i*i*2.4+6:.0f}H{W}"/>' for i in range(11))+''.join(f'<path d="M{vx+k*34} {GY}L{vx+k*260} {HH}"/>' for k in range(-32,33))+'</g>'
sky=lambda n,*s:lg(n,*s)
def actor(n,cx,cy,size,op=1.,ex=''):
    d,b,s=inner(n+'_full');return d,f'<g transform="translate({cx} {cy}) scale({size/s:.4f}) translate({-s/2} {-s/2})" opacity="{op}" {ex}>{b}</g>'
def group(L):
    d=b='';done=set()
    for q in L:
        x=actor(*q);d+='' if q[0] in done else x[0];b+=x[1];done.add(q[0])
    return d,b
def scene(n,defs,body):
    out(n,W,HH,defs,body,'/tmp');Image.open(f'/tmp/{n}.png').convert('RGB').save(f'{RS}/{n}.jpg',quality=88);print(n,os.path.getsize(f'{RS}/{n}.jpg')//1024,'KB')
blur=lambda i,v:f'<filter id="{i}" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="{v}"/></filter>'
WARM=['#ffd97a','#ffe9b0','#8df0ff','#ffb46a'];NEON=['#ff5fa8','#8b5cff','#ffd24a','#37e6ff']
# 1 同一張網路：燈火通明的城市，光線從核心塔連到每一棟樓
r=random.Random(8);links=''.join(f'<path d="M960 190Q{(960+x)/2:.0f} {min(150,y-120)} {x} {y}" fill="none" stroke="{CY}" stroke-width="2.5" opacity="{r.uniform(.35,.8):.2f}"/><circle cx="{x}" cy="{y}" r="6" fill="#e8fdff" filter="url(#g)"/>' for x,y in((120,330),(300,270),(470,350),(640,300),(790,340),(1130,330),(1290,280),(1450,350),(1620,290),(1800,340)))
tower=f'<path d="M930 {GY}L944 210H976L990 {GY}z" fill="#122a55" stroke="{CY}" stroke-width="3"/>'+''.join(f'<path d="M{944-i*2.1:.0f} {230+i*50}H{976+i*2.1:.0f}" stroke="{CY}" stroke-width="4" opacity=".8"/>' for i in range(7))+f'<circle cx="960" cy="186" r="70" fill="{CY}" opacity=".35" filter="url(#b)"/><circle cx="960" cy="186" r="24" fill="#f2feff" filter="url(#g)"/>'
scene('story_open_1',sky('s',(0,'#050a24'),(.7,'#12306a'),(1,'#2a64a8'))+glow('g',6)+blur('b',26),f'<rect width="{W}" height="{HH}" fill="url(#s)"/>{stars(3)}{city(21,"#10204a","#070f2a",.5,WARM)}{links}{tower}{floor("#1f7fb8",bg="#050b20")}')
# 2 沒有人建立的帳號：核心機房，黑影與登入訊息
d,b=actor('root_genesis',1270,318,600,1)
racks=''.join(f'<g><rect x="{x}" y="70" width="104" height="490" fill="#0c0d20" stroke="#2a2350" stroke-width="3"/>'+''.join(f'<rect x="{x+12}" y="{86+i*30}" width="80" height="18" fill="#15152e"/><circle cx="{x+80}" cy="{95+i*30}" r="4" fill="{random.Random(x*31+i).choice(["#ff3d5c","#ff3d5c","#ff9a3d","#5b2350"])}"/>' for i in range(15))+'</g>' for x in range(20,1900,126))
term=f'<g><path d="{cut(0,0,0) if 0 else "M300 150H840V420H300z"}" fill="#060810" opacity=".94"/><path d="M300 150H840V420H300z" fill="none" stroke="{MG}" stroke-width="3"/><rect x="300" y="150" width="540" height="38" fill="{MG}" opacity=".85"/><g font-family="DejaVu Sans Mono, Noto Sans CJK TC" font-size="27"><text x="318" y="178" font-size="22" fill="#180410">core-01　03:14:07</text><text x="322" y="238" fill="#7fe8a8">$ who</text><text x="322" y="282" fill="#ffffff">root_genesis</text><text x="322" y="326" fill="#8a93ae">建立者：（無）</text><text x="322" y="370" fill="#ff5c7a">權限：全部</text></g></g>'
scene('story_open_2',d+sky('s',(0,'#0a0614'),(1,'#2a0820'))+blur('b',60)+glow('g',5),f'<rect width="{W}" height="{HH}" fill="url(#s)"/>{racks}<rect width="{W}" height="{HH}" fill="#0a0614" opacity=".35"/><ellipse cx="1290" cy="330" rx="430" ry="330" fill="#ff1f4c" opacity=".34" filter="url(#b)"/>{b}{term}{floor("#7a1040",1290,"#0a0410")}')
# 3 賽博入侵：高架橋上的怪物群
L=[('quantum_mother',960,215,400,.5),('ransom_mother',560,240,370,.72),('byzantine_core',1370,240,370,.72),('neuron_core',960,300,470,1),('overfit_phantom',330,430,250,1),('deadlock_stalker',1600,430,250,1),('trojan_horse',560,500,230,1),('packet_blocker',1370,470,210,1),('zombie_process',760,540,220,1),('mitm_sniper',1180,530,210,1)]
D,B=group(L)
fire=''.join(f'<ellipse cx="{x}" cy="{GY-20}" rx="170" ry="120" fill="{c}" opacity=".42" filter="url(#b)"/>' for x,c in((180,'#ff5a1f'),(720,'#ff2f6a'),(1250,'#ff5a1f'),(1760,'#ff2f6a')))
scene('story_open_3',D+sky('s',(0,'#14041e'),(.75,'#6a0f3c'),(1,'#d2452a'))+blur('b',44),f'<rect width="{W}" height="{HH}" fill="url(#s)"/>{city(5,"#2a0a30","#120418",.07,["#ff5a3c","#ff9a3d"])}{fire}{floor("#ff3d6a",bg="#10030f")}{B}')
# 4 賽博獵手：主角特寫
d,b=actor('player',1180,350,680)
rays=''.join(f'<path transform="rotate({a} 1180 330)" d="M1180 330L1160 -900H1200z" fill="{CY}" opacity=".07"/>' for a in range(0,360,18))
scene('story_open_4',d+sky('s',(0,'#040a20'),(.8,'#0f3a6a'),(1,'#1c6a9a'))+blur('b',70),f'<rect width="{W}" height="{HH}" fill="url(#s)"/>{stars(9)}{rays}{city(14,"#0d2a52","#06142e",.1,["#37e6ff","#ff5fa8"])}<circle cx="1180" cy="330" r="280" fill="{CY}" opacity=".38" filter="url(#b)"/>{floor("#1f9fd0",1180,"#040c1e")}{b}')
# 5 連線中斷：天亮，燈重新亮起
scene('story_end_1',sky('s',(0,'#1b3a78'),(.45,'#e07a9a'),(.8,'#ffc27a'),(1,'#fff0c0'))+blur('b',40)+lg('u',(0,'#fffbe0'),(1,'#ffc35a')),f'<rect width="{W}" height="{HH}" fill="url(#s)"/><circle cx="960" cy="400" r="260" fill="#fff0b0" opacity=".6" filter="url(#b)"/><circle cx="960" cy="400" r="150" fill="url(#u)"/>{city(21,"#8a4a78","#3a2350",.42,["#fff3c0","#ffe08a","#bff6ff"])}{floor("#ffb07a",bg="#2a1838")}')
# 6 只剩紀錄：怪物散成錯誤訊息
r=random.Random(3);logs=['NullPointerException','Segmentation fault','ERR_CONNECTION_RESET','403 Forbidden','SQLSTATE[42000]','root_genesis: session closed','TLS handshake failed','404 Not Found','deadlock detected','checksum mismatch','stack overflow','access denied','0xC0000005','process 1337 exited','packet dropped']
txt6=''
for y in range(44,GY+30,34):
    x=r.randint(-120,20)
    while x<W:
        t=r.choice(logs);z=r.choice([20,22,24]);txt6+=f'<text x="{x}" y="{y}" font-size="{z}" fill="{r.choice(["#57ff99","#3debff","#57ff99","#8fb6d8"])}" opacity="{r.uniform(.25,.95):.2f}">{t}</text>';x+=int(len(t)*z*.61)+r.randint(50,260)
D,B=group((('neuron_core',470,300,430,.28),('root_genesis',960,290,540,.4),('quantum_mother',1450,300,430,.28)))
scene('story_end_2',D+sky('s',(0,'#03100f'),(1,'#06252a')),f'<rect width="{W}" height="{HH}" fill="url(#s)"/>{B}<g font-family="DejaVu Sans Mono">{txt6}</g>')
# 7 登出：安靜的終端機與離開的主角
d,b=actor('player',1330,420,300)
door='<path d="M1180 560V150H1480V560z" fill="#fff4cf"/><path d="M1180 560L1010 810H1650L1480 560z" fill="#fff4cf" opacity=".3"/><ellipse cx="1330" cy="350" rx="330" ry="300" fill="#ffe9a8" opacity=".35" filter="url(#b)"/>'
term=f'<path d="M280 130H900V440H280z" fill="#050a12"/><path d="M280 130H900V440H280z" fill="none" stroke="#57ff99" stroke-width="3"/><rect x="280" y="130" width="620" height="38" fill="#57ff99" opacity=".85"/><g font-family="DejaVu Sans Mono, Noto Sans CJK TC" font-size="27"><text x="298" y="158" font-size="22" fill="#04140a">core-01　06:02:41</text><text x="304" y="222" fill="#7fe8a8">$ git commit -m</text><text x="304" y="268" fill="#ffffff">"漏洞已修補。記得更新。"</text><text x="304" y="330" fill="#7fe8a8">$ logout</text><text x="304" y="376" fill="#8a93ae">連線已關閉_</text></g>'
scene('story_end_3',d+sky('s',(0,'#060a1c'),(1,'#141c3c'))+blur('b',50),f'<rect width="{W}" height="{HH}" fill="url(#s)"/>{racks.replace("#ff3d5c","#39ff8a").replace("#ff9a3d","#39c8ff").replace("#5b2350","#1f5a3a")}<rect width="{W}" height="{HH}" fill="#060a1c" opacity=".45"/><rect y="{GY}" width="{W}" height="{HH-GY}" fill="#0a0f24"/>{door}{b}{term}')
