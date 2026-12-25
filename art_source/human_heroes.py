"""人類版角色的遊戲小圖：特務、幻影、破壁者、獵手。
骨架、尺寸（256×256）、走路 6 格與檔名都和 heroes.py 相同，眼睛是獨立圖層（player_face），會跟著準星移動。
用法：在 art_source 裡執行 python3 human_heroes.py <輸出資料夾>（需要 rsvg-convert、Pillow）。"""
import math,os,subprocess,sys
from PIL import Image
import heroes as H
K,TAU,lg,rg,glow,sn,G,S,rim=H.K,H.TAU,H.lg,H.rg,H.glow,H.sn,H.G,H.S,H.rim
SKIN=('#ffe3cf','#f0b99c','#c98468')

# ---------------- 配色：c 布料、a 發光線、d 數據化、t 領帶或飾帶 ----------------
BASE={
'agent':dict(c=('#454c5e','#262b38','#12151e'),a='#22e6ff',d=('#e6ffff','#22d8ff','#0a4c86'),t='#22e6ff',ring=('#3debff','#1d6fa8')),
'phantom':dict(c=('#4a4358','#28243a','#13101f'),a='#c65cff',d=('#d8fff8','#2ee0d8','#6a4cf0'),t='#2ee0d0',ring=('#c79bff','#5a3a9a')),
'breaker':dict(c=('#4a4240','#282324','#131011'),a='#ff9a3c',d=('#fff0d0','#ff9a2e','#a83a08'),t='#b8501c',ring=('#ff9a3c','#9a4a20')),
'hunter':dict(c=('#454250','#25222e','#110f17'),a='#ff4a68',d=('#ffe0f0','#ff5a9c','#8a2ab0'),t='#ff4a68',ring=('#ff5a78','#8a2038')),
}
SUITS={
'crimson':dict(c=('#b23a4c','#74202f','#360d18'),a='#ffd06a',d=('#fff4d8','#ff7a6a','#a01838'),t='#ffd06a'),
'gold':dict(c=('#dca83a','#94661c','#46300c'),a='#7ae0ff',d=('#f4ffff','#ffd24a','#a86a10'),t='#4ac8ff'),
'shadow':dict(c=('#4a5068','#262b3e','#0e1019'),a='#8c96b8',d=('#eef2ff','#8c96b8','#2c3350'),t='#ff4a5c'),
}

# ---------------- 小工具 ----------------
def curve(pts,b=.16,close=True):
    """尖尖的髮束：相鄰兩點用弧線相連，彎的方向交替。"""
    s=f'M{pts[0][0]} {pts[0][1]}';n=len(pts)
    for i in range(1,n+(1 if close else 0)):
        (x0,y0),(x1,y1)=pts[i-1],pts[i%n];k=b if i%2 else -b*.55
        s+=f'Q{(x0+x1)/2-(y1-y0)*k:.1f} {(y0+y1)/2+(x1-x0)*k:.1f} {x1} {y1}'
    return s+('z' if close else '')
def data(d,i,w=3.2,op=.86):
    """數據化的部位：半透明底、格線、亮邊，不用黑框。"""
    return f'<path d="{d}" fill="url(#dat)" opacity="{op}" stroke="{K}" stroke-width="{w+3.4}"/><path d="{d}" fill="url(#dat)"/><path d="{d}" fill="url(#grid)"/><path d="{d}" fill="none" stroke="{P["d"][0]}" stroke-width="{w}"/>'
def cubes(l,c=None):return ''.join(f'<rect x="{x}" y="{y}" width="{s}" height="{s}" fill="{c or P["d"][1]}" stroke="{P["d"][0]}" stroke-width="1.6" opacity="{o}"/>' for x,y,s,o in l)
line=lambda d,w=4,c=None,o=1:f'<path d="{d}" fill="none" stroke="{c or P["a"]}" stroke-width="{w}" stroke-linecap="round" opacity="{o}"/>'
flip=lambda b:f'<g transform="translate(256 0) scale(-1 1)">{b}</g>'

BARE=False  # 近戰時武器在手上（方塊、數據腳、大劍、雙刀），身上就不重複畫

# ---------------- 腿、手臂 ----------------
def leg(h,x,s,p,a):
    q=p+(0 if s<0 else .5);up=max(0,sn(q))*9*a;dx=math.cos(TAU*q)*4*a
    boot=f'M{x-15} 210h30l3 18q0 7-7 7h-{"24" if s<0 else "24"}q-7 0-7-7z';sole=f'<path d="M{x-17} 228h34" stroke="{{}}" stroke-width="5"/>'
    if h=='agent':b=f'<path d="M{x-18} 184h36l1 20q-3 8-10 9h-18q-8-1-10-9z" fill="url(#cl)" {S()}/><path d="{boot}" fill="#39404f" {S()}/><path d="M{x-14} 217h28" stroke="#8a94a8" stroke-width="4"/><rect x="{x-5}" y="208" width="10" height="8" rx="2" fill="{P["a"]}"/>'+sole.format('#eef4ff')+line(f'M{x+8*s} 188v14',4.5)
    elif h=='phantom':
        if s<0 and BARE:return ''
        if s<0:b=data(f'M{x-13} 186h27l-1 24 4 16q0 8-8 8h-20q-7 0-7-8l5-16z',h)+cubes([(x-24,204,6,.9),(x-28,220,5,.7),(x-21,190,4,.6)])
        else:b=f'<path d="M{x-11} 186h24l-1 26h-22z" fill="#1b1826" {S()}/><path d="{boot}" fill="#2c2838" {S()}/>'+line(f'M{x+7} 192v16',3,P['t'])+line(f'M{x-12} 216h22',3.5)+sole.format(P['t'])
    elif h=='breaker':b=f'<path d="M{x-17} 184h34l1 24q-17 8-36 0z" fill="url(#cl)" {S()}/><rect x="{x-9+7*s}" y="188" width="17" height="15" rx="3" fill="#3c3434" {S(3)}/><path d="{boot}" fill="#231c1c" {S()}/>'+line(f'M{x-11} 217h22',3.5)+sole.format('#6a4a30')
    else:b=f'<path d="M{x-13} 182h26l1 16h-28z" fill="url(#cl)" {S()}/><path d="M{x-16} 196h32l3 32q0 7-7 7h-24q-7 0-7-7z" fill="#26222c" {S()}/><path d="M{x-10} 194h20l3 24-13 7-13-7z" fill="url(#arm)" {S(3)}/>'+line(f'M{x-6} 200l0 14',2.6,'#ffd0d8')+sole.format('#5a2030')
    return f'<g transform="translate({dx:.1f} {-up:.1f})">{b}</g>'
def arm(h,s,p,a):
    """左邊（s<0）是設計稿裡數據化的那一側。"""
    d=sn(p+(0 if s<0 else .5))*7*a;r=sn(p+(0 if s<0 else .5))*5*a*s;hand=f'<circle cx="60" cy="201" r="10" fill="url(#sk)" {S()}/>'
    slv='M74 139q-20 6-25 34l-1 20q12 9 25 1l11-30z'
    if h=='agent' and s<0:
        b=f'<path d="M75 140q-22 8-27 32l4 12q12 6 24-4l8-18z" fill="url(#cl)" {S()}/>'+line('M50 178q12 6 23-2',4)+data('M34 178q3-8 12-5l10-1q9 2 7 11-3 13-17 13-15-1-18-11-1-6 6-7z',h,2.6)
        if not BARE:b+=f'<g transform="translate(0 {-sn(p,.1)*3:.1f})"><path d="M24 137l20-10 21 7v23l-20 11-21-8z" fill="{P["d"][1]}" {S(3.6)}/><path d="M24 137l21 8 20-11M45 145v23" stroke="{P["d"][0]}" stroke-width="3" fill="none"/><path d="M29 144l11 4v13l-11-4z" fill="#06203c"/></g>'+cubes([(30,171,4,.9),(50,170,4,.8),(20,166,4,.6)])
    elif h=='agent':b=f'<path d="{slv}" fill="url(#cl)" {S()}/><path d="M74 139q-19 6-24 30l25 6 8-20z" fill="#5a6274" {S(3)}/>'+line('M50 170l25 6',4)+hand
    elif h=='phantom':b=f'<path d="M74 138q-26 8-28 38l3 18q12 8 23 0l12-32z" fill="url(#cl)" {S()}/><path d="M49 164l22 5-1 11-23-3z" fill="#3a3450" {S(3)}/>'+line('M49 190q11 6 22 0',4)+hand
    elif h=='breaker' and s<0:b=data('M77 137q-26 5-32 33l1 18q13 8 25 1l12-28z',h,3)+data('M48 188q-2 24 12 24 15 0 13-23-12 7-25-1z',h,2.8)+line('M56 200v8M62 200v9M68 199v8',2.2,P['d'][0])+cubes([(34,150,6,.9),(30,174,7,.8),(34,196,5,.9),(26,162,4,.6)])
    elif h=='breaker':b=f'<path d="M76 136q-26 6-31 34l2 8q14 8 28 0l11-24z" fill="url(#cl)" {S()}/><path d="M47 174q14 8 28 0l-2 22q-11 7-24 0z" fill="url(#sk)" {S()}/>'+line('M47 172q14 8 27 0',4)+hand.replace('url(#sk)','url(#sk)')
    else:b=f'<path d="{slv}" fill="url(#cl)" {S()}/><circle cx="60" cy="201" r="10" fill="#1c1922" {S()}/>'+line('M70 144l-12 18 8 14-12 16',3.4)+f'<path d="M60 142l11-3 4 8-9 5z" fill="#6a6878" {S(2.6)}/><circle cx="67" cy="146" r="3" fill="{P["a"]}"/>'
    return G(0,d,r,b if s<0 else flip(b),128+s*56,140)

# ---------------- 身體 ----------------
def body(h,p,a):
    w=sn(p)*a
    if h=='agent':
        return f'''<path d="M90 184l14 26 16-20 18 22 16-20 12 14 6-24z" fill="#e6eaf4" {S(3.4)}/>
 <path d="M84 134q44-14 88 0l{10+w*2:.1f} 60q-54 16-{108+w*2:.1f} 0z" fill="url(#cl)" {S()}/><path d="M128 132h44l{10+w*2:.1f} 60q-26 8-54 8z" fill="#05070c" opacity=".25"/>'''+line('M128 146v50')+line('M96 146l14 14M160 146l-14 14',3.6)+f'<path d="M128 150l9 9-9 9-9-9z" fill="{K}" stroke="{P["a"]}" stroke-width="3"/>'+line('M76 190q52 15 104 0',4)+line('M92 184l10-16M164 184l-10-16',3.4,None,.8)+f'<rect x="146" y="160" width="17" height="21" rx="2" fill="#f4f8ff" {S(2.6)}/><rect x="150" y="164" width="9" height="8" fill="#9ab"/><path d="M154 160l-8-22" stroke="{P["a"]}" stroke-width="3"/>'
    if h=='phantom':
        return f'''<path d="M94 178h68l{8+w*2:.1f} 28-36 4-6-12-6 12-36-4z" fill="#211d2c" {S()}/><path d="M96 134h64l4 48h-72z" fill="#f4f2ff" {S(3.4)}/><path d="M128 146l36 0v36h-30z" fill="#8a84b0" opacity=".35"/>
 <path d="M122 142h12l4 32-10 11-10-11z" fill="{P['t']}" {S(3)}/><path d="M92 180h72" {S(10)}/><path d="M94 180h68" stroke="#4a4460" stroke-width="4.5"/>
 <path d="M82 134q14-6 26-3l6 14-8 25h-28z" fill="url(#cl)" {S()}/><path d="M174 134q-14-6-26-3l-6 14 8 25h28z" fill="url(#cl)" {S()}/>'''+line('M110 144l-7 23H80M146 144l7 23h23',4)+line(f'M98 186q-22 12-10 24M158 186q{20+w*3:.0f} 10 9 24',5,P['t'])
    if h=='breaker':
        return f'''<path d="M88 134h80l6 64-28 14-18-14-18 14-28-14z" fill="#f2f0f2" {S(3.6)}/><path d="M128 134h40l6 64-28 14-18-14z" fill="#7a7488" opacity=".3"/>
 <path d="M121 140h14l5 44-12 14-12-14z" fill="{P['t']}" {S(3)}/><path d="M121 140h14l-3 11h-8z" fill="#000" opacity=".25"/>
 <path d="M76 134q18-8 34-3l4 16-8 38h-32z" fill="url(#cl)" {S()}/><path d="M180 134q-18-8-34-3l-4 16 8 38h32z" fill="url(#cl)" {S()}/>'''+line('M110 146l-7 36H76M146 146l7 36h27',4)
    return f'''<path d="M90 134q38-12 76 0l{4+w*2:.1f} 34-6 34q-36 10-72 0l-6-34z" fill="url(#cl)" {S()}/><path d="M128 132q22 0 38 4l4 32-6 34-36 6z" fill="#05060c" opacity=".28"/>
 <path d="M112 150q16 8 32 0M128 154v30" stroke="{K}" stroke-width="3" fill="none"/>'''+line('M98 142l10 22-8 20 12 20M158 142l-10 22 8 20-12 20',4)+line('M92 172l10 6M164 172l-10 6',3.4)+f'<path d="M90 186h76" {S(9)}/><path d="M92 186h72" stroke="#4a4654" stroke-width="4"/><path d="M121 180h14v12h-14z" fill="url(#arm)" {S(2.6)}/>'
def collar(h):
    if h=='agent':return f'<path d="M78 122q50 34 100 0l9 17q-59 34-118 0z" fill="url(#cl)" {S()}/>'+line('M76 137q52 28 104 0',4.4)+line('M112 146v14M144 146v12',4)
    if h=='phantom':return f'<path d="M106 128l22 14 22-14 4 12-16 10-10-7-10 7-16-10z" fill="#fff" {S(3)}/><path d="M84 138l10-16 18 12-6 12zM172 138l-10-16-18 12 6 12z" fill="url(#cl)" {S()}/>'+line('M95 124l15 11M161 124l-15 11',3.6)
    if h=='breaker':return f'<path d="M106 130l22 16 22-16 5 12-17 12-10-8-10 8-17-12z" fill="#fff" {S(3)}/><path d="M78 138l10-19 24 15-7 14zM178 138l-10-19-24 15 7 14z" fill="url(#cl)" {S()}/>'+line('M89 121l20 13M167 121l-20 13',4)
    return f'<path d="M100 126h56l6 15q-34 15-68 0z" fill="url(#cl)" {S()}/>'+line('M112 130l6 14M144 130l-6 14',3.6)

# ---------------- 背後：長髮、大劍、雙刀 ----------------
def behind(h,p,a):
    w=sn(p,.2)*a
    if h=='breaker' and BARE:return ''
    if h=='breaker':
        d=P['d']
        return f'''<g transform="translate(0 {-abs(sn(p))*2*a:.1f}) rotate({-27+w*1.2:.1f} 128 104) translate(20 6) scale(.9)"><path d="M58 78H232L256 104 232 130H58z" fill="url(#bld)" {S(4.6)}/><path d="M58 78H232L256 104 232 130H58z" fill="url(#grid)"/><path d="M64 88H226L240 104 226 120H64z" fill="#2a2428" stroke="{d[0]}" stroke-width="2.4"/>'''+line('M70 104H222',4.4)+f'''<path d="M40 68h20q8 36 0 72H40q-8-36 0-72z" fill="#3a3236" {S(4.4)}/>'''+line('M50 80v48',4)+f'''<path d="M4 95h34v18H4z" fill="#2e282c" {S(4)}/>'''+line('M14 97v14M24 97v14',3)+f'<path d="M-10 90h16v28h-16z" fill="{d[1]}" {S(4)}/></g>'
    if h=='hunter':
        def knife(sx):return f'<g transform="translate(128 0) scale({sx} 1)"><path d="M34 160l52 40 10 20-26-8-46-36z" fill="#e4e8f2" {S(3.6)}/><path d="M40 166l46 40" stroke="#8a92a8" stroke-width="3"/><path d="M22 150l16 13-9 12-17-13z" fill="#3a3644" {S(3.4)}/><circle cx="26" cy="163" r="3.4" fill="{P["a"]}"/></g>'
        d0=P['d'][0]
        # 整束往左飄的長髮：根部是紅髮，過了臉頰變成數據，髮尾分成四撮
        T=lambda x,y,i:f'{x} {y+w*(3+i*1.6):.1f}'
        m=f'M110 34C78 24 46 32 {T(16,54,0)}C36 52 44 56 48 64C30 64 12 74 {T(4,96,1)}C20 86 34 90 40 98C22 102 10 118 {T(8,140,2)}C22 126 36 122 46 128C36 138 32 152 {T(36,172,3)}C48 152 70 146 110 140z'
        st=f'M96 50C70 44 44 46 {T(26,55,0)}M96 74C66 70 34 76 {T(12,92,1)}M96 98C66 98 32 108 {T(14,132,2)}M98 120C72 122 46 138 {T(40,162,3)}'
        out=[f'<path d="{m}" fill="url(#tail)" stroke="{K}" stroke-width="8"/><path d="{m}" fill="url(#tail)"/><path d="{m}" fill="url(#gridf)"/><path d="{st}" fill="none" stroke="url(#tline)" stroke-width="2.6" opacity=".85" stroke-linecap="round"/><path d="{m}" fill="none" stroke="url(#tline)" stroke-width="3"/>']
        bx=lambda i:72-i*10.5;by=lambda i:98+i*4.2-i*i*.35+w*i*1.1
        braid=''.join(f'<ellipse cx="{bx(i):.1f}" cy="{by(i):.1f}" rx="8.6" ry="6.2" transform="rotate({-30 if i%2 else 26} {bx(i):.1f} {by(i):.1f})" fill="{HAIR["hunter"]["c"][1] if i<1 else P["d"][1]}" stroke="{K}" stroke-width="5"/><ellipse cx="{bx(i):.1f}" cy="{by(i):.1f}" rx="8.6" ry="6.2" transform="rotate({-30 if i%2 else 26} {bx(i):.1f} {by(i):.1f})" fill="{HAIR["hunter"]["c"][1] if i<1 else P["d"][1]}" stroke="{d0}" stroke-width="2.2"/>' for i in range(6))
        return ('' if BARE else knife(1)+knife(-1))+''.join(out)+braid+cubes([(6,80,6,.9),(9,118,5,.8),(18,150,6,.9),(16,46,5,.8),(28,176,5,.7)])
    if h=='agent':return f'<path d="M70 118q58-26 116 0l6 28q-64 22-128 0z" fill="#1a1e28" {S()}/>'
    return ''

# ---------------- 頭 ----------------
def skin():return f'<path d="M116 122h24v18q-12 9-24 0z" fill="{SKIN[1]}" {S(3.4)}/><path d="M77 86q-11-4-11 8 1 13 13 13M179 86q11-4 11 8-1 13-13 13" fill="url(#sk)" {S(3.6)}/><path d="M76 80q-4 42 26 53 14 8 26 8 12 0 26-8 30-11 26-53-8-34-52-34-44 0-52 34z" fill="url(#sk)" {S(4.4)}/><path d="M78 80q50-22 100 0l1 13q-50-17-102 0z" fill="#8a4a48" opacity=".32"/>'
HAIR={
'agent':dict(c=('#5a68a4','#2c3563','#151a38'),top=[(66,110),(56,98),(62,88),(48,78),(60,68),(52,52),(68,50),(68,32),(84,36),(92,18),(106,28),(120,10),(130,24),(148,12),(154,27),(174,22),(172,38),(192,40),(186,54),(204,64),(192,74),(204,90),(190,96),(190,110)],
  low=[(184,92),(176,102),(170,82),(158,98),(150,80),(140,95),(128,78),(120,97),(108,80),(98,99),(90,82),(80,102),(74,92)],back=[(62,96),(56,120),(74,118),(80,134),(100,128),(156,128),(176,134),(182,118),(200,120),(194,96)]),
'phantom':dict(c=('#a07ae0','#6a44b4','#38206c'),top=[(64,126),(50,130),(56,112),(46,104),(58,92),(56,66),(66,44),(88,26),(112,18),(128,22),(146,18),(170,27),(190,46),(200,68),(198,92),(210,106),(200,112),(206,130),(192,126)],
  low=[(186,104),(178,112),(174,86),(164,98),(152,78),(138,62),(130,52),(126,66),(112,90),(104,80),(92,99),(84,86),(80,112),(70,104)],back=[(62,90),(44,122),(60,122),(50,138),(74,132),(90,136),(166,136),(182,132),(206,138),(196,122),(212,122),(194,90)]),
'breaker':dict(c=('#96643e','#573622','#2a180f'),top=[(68,112),(54,104),(62,92),(46,84),(60,72),(46,56),(66,52),(60,32),(82,36),(82,14),(102,26),(114,6),(126,22),(146,6),(152,25),(174,14),(174,36),(196,32),(190,52),(210,58),(196,72),(210,86),(194,92),(200,106),(188,112)],
  low=[(182,94),(174,106),(166,82),(156,100),(146,80),(136,102),(124,76),(114,98),(104,80),(94,102),(86,84),(78,106),(74,94)],back=[(64,96),(60,120),(78,116),(84,130),(172,130),(178,116),(196,120),(192,96)]),
'hunter':dict(c=('#ff7a86','#d42a48','#74122c'),top=[(70,126),(62,112),(64,86),(58,64),(72,40),(96,24),(122,20),(134,10),(136,20),(160,24),(184,42),(196,66),(192,92),(200,116),(186,132)],
  low=[(184,112),(178,122),(176,90),(166,74),(148,62),(138,48),(132,66),(126,98),(118,74),(106,84),(94,96),(84,100),(80,124),(74,110)],back=[(62,90),(58,126),(78,136),(100,130),(156,130),(180,140),(198,126),(194,90)]),
}
def head(h,sway):
    q=HAIR[h];fr=curve(q['top']+q['low'],.13);bk=curve(q['back'],.12)
    b=f'<path d="{bk}" fill="{q["c"][2]}" {S(4.4)}/>'+skin()
    shine={'agent':'M72 58l10-10 8 10 10-14 10 12 10-14 12 13','phantom':'M70 66q22-20 48-22M140 44q28 2 46 22','breaker':'M70 62l12-12 6 12 14-16 8 14','hunter':'M72 72q16-26 44-32M146 38q26 8 38 32'}[h]
    f=f'<path d="{fr}" fill="url(#hair)" {S(4.6)}/><g clip-path="url(#hc)"><path d="{shine}" fill="none" stroke="{q["c"][0]}" stroke-width="9" stroke-linejoin="bevel" opacity=".75"/>'
    f+={'agent':f'<path d="M138 10L150 40 146 82 140 98 128 80 132 44z" fill="{P["a"]}"/><path d="M158 30L166 60 160 100 152 82 156 54z" fill="{P["a"]}" opacity=".85"/>',
        'breaker':'<path d="M116 4L132 24 146 52 144 84 136 104 126 78 126 46z" fill="#ff9a2e"/><path d="M126 30L138 56 138 84" stroke="#ffd08a" stroke-width="4" fill="none"/>'}.get(h,'')
    f+='</g>'
    st={'agent':'M96 40Q88 58 90 82M112 34Q106 56 108 80M172 48Q178 66 176 88','phantom':'M128 24Q126 40 129 54M98 38Q84 58 84 88M160 38Q174 58 174 86M112 40Q104 60 104 80','breaker':'M96 38Q84 58 86 84M110 30Q100 56 104 80M164 34Q172 56 166 82','hunter':'M134 22Q130 40 136 50M104 36Q86 54 82 98M160 36Q178 56 178 92M118 40Q106 60 104 84'}[h]
    f+=f'<path d="{st}" fill="none" stroke="{q["c"][2]}" stroke-width="3" stroke-linecap="round"/>'
    x=''
    if h=='agent':
        for s in(0,1):
            c=f'<rect x="50" y="74" width="19" height="42" rx="9" fill="url(#wh)" {S()}/><circle cx="59" cy="95" r="6.5" fill="{P["a"]}" {S(2.6)}/>';x+=flip(c) if s else c
        x=f'<path d="M60 78Q58 14 128 12 198 14 196 78" fill="none" {S(13)}/><path d="M60 78Q58 14 128 12 198 14 196 78" fill="none" stroke="#eef2fa" stroke-width="6"/>'+x;return b+x.split('<rect')[0]+f+'<rect'+'<rect'.join(x.split('<rect')[1:])
    if h=='phantom':
        ear=f'<path d="M66 42L62 4 100 24z" fill="#1c1830" {S(4.4)}/><path d="M71 34L69 14 89 25z" fill="{P["t"]}"/><path d="M75 30L74 20 84 26z" fill="{P["a"]}"/>'
        cup=f'<rect x="46" y="74" width="20" height="42" rx="10" fill="#2a2540" {S()}/><circle cx="56" cy="95" r="9" fill="{P["t"]}" {S(2.6)}/><circle cx="56" cy="95" r="4.6" fill="{P["a"]}"/>'
        band='M56 78Q54 16 128 14 202 16 200 78'
        return b+f+f'<path d="{band}" fill="none" {S(12)}/><path d="{band}" fill="none" stroke="{P["t"]}" stroke-width="4.6"/>'+ear+flip(ear)+cup+flip(cup)
    return b+f
def eye(x,c,lid=0,sl=0,gl=0):
    """lid：眼皮垂下多少；sl：眼尾上揚；gl：發光。"""
    s=1 if x>128 else -1;y=99;o=f'<path d="M{x-11} {y-7+lid}q11-8 22 0l-1 11q-10 9-20 0z" fill="#fff"/><g clip-path="url(#e{"r" if s>0 else "l"}{lid})"><ellipse cx="{x}" cy="{y+1}" rx="7.6" ry="10" fill="{c[1]}"/><ellipse cx="{x}" cy="{y+5}" rx="5.4" ry="5" fill="{c[0]}"/><ellipse cx="{x}" cy="{y}" rx="3.4" ry="4.6" fill="{c[2]}"/><circle cx="{x-3}" cy="{y-3+lid*.6:.1f}" r="2.7" fill="#fff"/></g>'
    if gl:o=f'<g filter="url(#g)">{o}</g>'
    return o+f'<path d="M{x-13*s} {y-6+lid+1}Q{x} {y-14+lid} {x+13*s} {y-6+lid-sl}" fill="none" stroke="{K}" stroke-width="5" stroke-linecap="round"/><path d="M{x-7} {y+10}q7 3 14 0" stroke="#7a3a38" stroke-width="2" fill="none"/>'
def eyeclip():
    r=''
    for n,x in(('l',104),('r',152)):
        for lid in(0,2,7):r+=f'<clipPath id="e{n}{lid}"><path d="M{x-11} {92+lid}q11-8 22 0l-1 11q-10 9-20 0z"/></clipPath>'
    return r
def face(h,closed=False):
    if closed:return '<path d="M93 100q11 7 22 0M141 100q11 7 22 0" fill="none" stroke="%s" stroke-width="4.6" stroke-linecap="round"/><path d="M122 122q6-4 12 0" stroke="#8a3a38" stroke-width="3" fill="none"/>'%K
    br=lambda d,c:f'<path d="{d}" fill="none" stroke="{c}" stroke-width="4.6" stroke-linecap="round"/>'
    m=lambda d,w=3:f'<path d="{d}" fill="none" stroke="#7a2e30" stroke-width="{w}" stroke-linecap="round"/>'
    if h=='agent':return eye(104,('#a8ffff','#18c8ec','#064a78'),7)+eye(152,('#a8ffff','#18c8ec','#064a78'),7)+m('M122 124h11')
    if h=='phantom':return br('M92 84l20 3M164 80l-20 5','#38206c')+eye(104,('#ffb0f4','#d02ae0','#5a0a78'),2,3)+eye(152,('#b8fff0','#12c0b4','#04605e'),2,3)+f'<path d="M114 120q14 7 30-6-3 15-16 16-9 0-14-10z" fill="#fff" stroke="#7a2e30" stroke-width="2.8" stroke-linejoin="round"/>'
    if h=='breaker':return br('M90 82l24 9M166 82l-24 9','#2a180f')+eye(104,('#e8b06a','#9a5a20','#3a1c08'),2,3)+eye(152,('#fff6c8','#ff9a1e','#c84a00'),2,3,1)+m('M118 125q10-4 20 0',3.4)
    return br('M90 83l24 8M166 81l-24 9','#74122c')+eye(104,('#ffb0b0','#f02a48','#6a0418'),2,5)+eye(152,('#ffb0b0','#f02a48','#6a0418'),2,5)+m('M120 124q8 2 16-2')

# ---------------- 組合 ----------------
def figure(h,p,a,arms=True):
    bob=-abs(sn(p))*4*a;w=sn(p)*a
    x=G(0,bob,0,behind(h,p,a),128,130)+leg(h,109,-1,p,a)+leg(h,147,1,p,a)
    up=(arm(h,-1,p,a)+arm(h,1,p,a) if arms else '')+body(h,p,a)+collar(h)+G(0,-abs(sn(p,.06))*1.5*a,w*1.6,head(h,w),128,130)
    if h=='phantom' and arms:
        y=sn(p,.3)*2.5
        up+=f'<g transform="translate(0 {y:.1f})"><path d="M196 142l44-8v36l-44 8z" fill="url(#pan)" stroke="{K}" stroke-width="5" opacity=".95"/><path d="M196 142l44-8v36l-44 8z" fill="url(#pan)" stroke="{P["d"][1]}" stroke-width="2.6"/><circle cx="208" cy="154" r="6" fill="none" stroke="{P["a"]}" stroke-width="3"/><path d="M219 150l15-3M219 157l11-2M202 170l9-8 8 4 14-14" stroke="{P["d"][0]}" stroke-width="2.4" fill="none"/></g>'+cubes([(192,132,5,.9),(202,126,4,.7)],P['a'])
    x+=G(0,bob,0,up)
    k=1.05 if h=='breaker' else 1
    t=f'<g filter="url(#r)" stroke-linejoin="round">{x}</g>'
    # 四周留 6 格給亮邊
    return f'<g transform="translate(128 236) scale({k*.95:.3f} .95) translate(-128 -236)">{t}</g>'
def layer(x,h):
    k=1.05 if h=='breaker' else 1
    return f'<g transform="translate(128 236) scale({k*.95:.3f} .95) translate(-128 -236)">{x}</g>'
def defs(h):
    q=HAIR[h];c=P['c'];d=P['d']
    return (lg('cl',(0,c[0]),(.5,c[1]),(1,c[2]))+lg('sk',(0,SKIN[0]),(.7,SKIN[0]),(1,SKIN[1]))+lg('hair',(0,q['c'][0]),(.45,q['c'][1]),(1,q['c'][2]))+lg('wh',(0,'#fff'),(1,'#aab4cc'))
     +lg('dat',(0,d[1],.95),(1,d[2],.9))+lg('arm',(0,'#ffb0b8' if h=='hunter' else d[0]),(.4,P['a']),(1,'#8a1024' if h=='hunter' else d[2]))+lg('bld',(0,d[1],.9),(1,d[2],.9))+lg('pan',(0,'#7a3cf0',.85),(1,'#12b0c0',.85))
     +f'<linearGradient id="tail" gradientUnits="userSpaceOnUse" x1="74" y1="0" x2="8" y2="0"><stop offset="0" stop-color="{q["c"][1]}"/><stop offset=".18" stop-color="{q["c"][1]}"/><stop offset=".5" stop-color="{d[1]}" stop-opacity=".92"/><stop offset="1" stop-color="{d[2]}" stop-opacity=".85"/></linearGradient>'
     +f'<linearGradient id="tline" gradientUnits="userSpaceOnUse" x1="70" y1="0" x2="46" y2="0"><stop offset="0" stop-color="{q["c"][2]}"/><stop offset="1" stop-color="{d[0]}"/></linearGradient>'
     +f'<pattern id="grid" width="8" height="8" patternUnits="userSpaceOnUse"><path d="M0 .8h8M.8 0v8" stroke="{d[0]}" stroke-width="1.5" opacity=".6"/></pattern>'
     +f'<linearGradient id="gm" gradientUnits="userSpaceOnUse" x1="70" y1="0" x2="44" y2="0"><stop offset="0" stop-color="#000"/><stop offset="1" stop-color="#fff"/></linearGradient>'
     +f'<pattern id="gridf" width="8" height="8" patternUnits="userSpaceOnUse"><path d="M0 .8h8M.8 0v8" stroke="{d[0]}" stroke-width="1.2" opacity=".28"/></pattern>'
     +f'<clipPath id="hc"><path d="{curve(q["top"]+q["low"],.13)}"/></clipPath>'+eyeclip()+rim('r',P['ring'][0] if 'ringc' not in P else P['ringc'],2.5,6)+rim('r2','#54607f',2,3,.4)+glow('g',3))
def draw(h,out,suit=None,only=None):
    global P
    P={**BASE[h],**(SUITS[suit] if suit else {})}
    if suit:P['ringc']=P['a'] if suit!='gold' else '#ffd24a'
    D=defs(h);b=lambda p,a,arms=True:figure(h,p,a,arms);f=layer(face(h),h);n='player'
    j={n:b(0,0),n+'_face':f,**{f'{n}_move_{k}':b(k/6,1) for k in range(6)},
       n+'_dodge':f'<g opacity=".28">{G(-26,6,12,b(0,0,False))}</g><g opacity=".5">{G(-13,3,12,b(0,0,False))}</g>'+G(6,0,14,b(.2,1)+f),
       n+'_down':G(0,26,78,b(0,0).replace('url(#r)','url(#r2)')+layer(face(h,True),h),128,140),'portrait':b(0,0)+f}
    global BARE
    BARE=True;j[n+'_melee']=G(7,0,9,b(.2,.9)+f);BARE=False
    for k in(n+'_dodge',n+'_down',n+'_melee'):j[k]=H.fit(D,j[k])
    os.makedirs(f'{out}/{h}',exist_ok=True)
    for k,x in j.items():
        if only and k not in only:continue
        H.render(f'<defs>{D}</defs>{x}').save(f'{out}/{h}/{k}.png')
    if suit:return
    hx=lambda r:' '.join(f'{128+r*math.cos(math.radians(90+60*k)):.1f},{128+r*math.sin(math.radians(90+60*k)):.1f}' for k in range(6))
    c=BASE[h]['ring'];z=1.3
    svg=f'<defs>{D}{lg("abg",(0,c[1]),(1,"#0a1020"))}<clipPath id="hx"><polygon points="{hx(104)}"/></clipPath></defs><polygon points="{hx(118)}" fill="#070b18" stroke="{c[0]}" stroke-width="7"/><polygon points="{hx(104)}" fill="url(#abg)"/><g clip-path="url(#hx)"><g transform="translate(128 192) scale({z}) translate(-128 -128)">{j["portrait"]}</g></g><polygon points="{hx(104)}" fill="none" stroke="{c[0]}" stroke-width="3" opacity=".5"/>'
    H.render(svg).save(f'{out}/{h}/avatar.png')
if __name__=='__main__':
    out=sys.argv[1]
    for h in BASE:draw(h,os.path.join(out,'Characters'))
    if '--no-suits' not in sys.argv:
        for s in SUITS:
            for h in BASE:draw(h,os.path.join(out,'Cosmetics',s),s)
