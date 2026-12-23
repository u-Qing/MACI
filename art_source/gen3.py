"""角色與怪物（分層＋動畫影格）。取代 gen.py／gen2.py 裡同名的靜態圖。"""
import math,random,subprocess,os
from concurrent.futures import ThreadPoolExecutor
src=open('gen.py').read()
exec(src[:src.index("svg('gun'")])
from PIL import Image
N=6;TAU=math.tau;JOBS=[]
sn=lambda p,o=0.:math.sin(TAU*(p+o))
def put(n,sub,size,px,defs,body,png=True):
    f=f'svg/{n}.svg';open(f,'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {size} {size}" width="{px}" height="{px}"><defs>{defs}</defs>{body}</svg>')
    if png:
        os.makedirs(f'{OUT}/{sub}',exist_ok=True);JOBS.append(['rsvg-convert','-w',str(px),'-h',str(px),f,'-o',f'{OUT}/{sub}/{n}.png'])
def character(n,sub,size,px,defs,body,face,charge):
    """body(p, a)：p 是步態相位，a 是動作幅度（0 = 待機）。"""
    put(n,sub,size,px,defs,body(0,0));put(n+'_face',sub,size,px,defs,face);put(n+'_charge',sub,size,px,defs,charge)
    for k in range(N):put(f'{n}_move_{k}',sub,size,px,defs,body(k/N,1))
    put(n+'_full',sub,size,px,defs,body(0,0)+face,False)
G=lambda x,y,r,b,cx=128,cy=128:f'<g transform="translate({x:.2f} {y:.2f}) rotate({r:.2f} {cx} {cy})">{b}</g>'
S=lambda w=4:f'stroke="{K}" stroke-width="{w}"'
# ================= 玩家 =================
PD=lg('coat',(0,'#3c5ca4'),(.55,'#22356e'),(1,'#111a38'))+lg('hel',(0,'#f4faff'),(.5,'#9db6da'),(1,'#42557c'))+lg('vis',(0,'#c8feff'),(.45,'#19d9ff'),(1,'#0a5cc0'))+lg('sc',(0,'#ff6cb8'),(1,'#a8156b'))+lg('boot',(0,'#33457c'),(1,'#141c3c'))+lg('sh',(0,'#000'),(1,'#000'),v=False).replace('stop-color="#000"/>','stop-color="#060a1c" stop-opacity="0"/>',1).replace('stop-color="#000"/>','stop-color="#060a1c" stop-opacity=".55"/>',1)+rim('r','#25e6ff')+glow('g',4)
def leg(x,s,p,a):
    q=p+(0 if s<0 else .5);up=max(0,sn(q))*9*a;dx=math.cos(TAU*q)*4*a
    return f'<g transform="translate({dx:.1f} {-up:.1f})"><path d="M{x-14} 188h28v16h-28z" fill="#1b2547" {S()}/><path d="M{x-16} 202h32l3 26q0 6-6 6h-{"27"}q-6 0-6-6z" fill="url(#boot)" {S()}/><path d="M{x-12} 203h24l-3 10h-18z" fill="#8fa9cf" {S(3)}/><path d="M{x-15} 225h32" stroke="#25e6ff" stroke-width="5"/></g>'
def parm(s,p,a):
    d=sn(p+(0 if s<0 else .5))*7*a;r=sn(p+(0 if s<0 else .5))*5*a*s
    b=f'<path d="M72 138q-22 8-24 34l2 18h24l8-30z" fill="url(#coat)" {S()}/><path d="M48 172h27l-1 20q-13 8-24 0z" fill="#8fa9cf" {S()}/><path d="M51 180h21" stroke="#25e6ff" stroke-width="4"/><circle cx="61" cy="200" r="10" fill="#2a3a6c" {S()}/>'
    if s>0:b=f'<g transform="translate(256 0) scale(-1 1)">{b}</g>'
    return G(0,d,r,b,128+s*56,140)
def player(p,a,arms=True):
    bob=-abs(sn(p))*4*a;w=sn(p)*a;sway=sn(p,.2)*5*a
    back=f'<path d="M94 112h68l8 70h-84z" fill="#1a2650" {S()}/><path d="M172 118l22 {22+sway:.0f}-9 5 {16+sway:.0f} 16-12 3 {8+sway*1.6:.0f} 15-38-24z" fill="url(#sc)" {S(3.5)}/>'
    body=f'''<path d="M80 130h96l{14+w*2:.1f} 78-32 5-30-18-30 18-32-5z" fill="url(#coat)" {S()}/>
 <path d="M128 130h48l{14+w*2:.1f} 78-32 5-30-18z" fill="#060a1c" opacity=".28"/>
 <path d="M128 148v46M100 148l-9 60M156 148l9 60" stroke="#25e6ff" stroke-width="3.5" fill="none"/>
 <path d="M104 152h16v14h-16z M136 152h16v14h-16z" fill="#2c437f" {S(3)}/><path d="M107 159h10" stroke="#ff5fb0" stroke-width="3"/><path d="M139 159h10" stroke="#25e6ff" stroke-width="3"/>
 <path d="M92 180h72" {S(11)}/><path d="M94 180h68" stroke="#5a6ea4" stroke-width="5"/><rect x="116" y="171" width="24" height="18" rx="4" fill="#ffd84a" {S(3)}/><path d="M122 180h12" stroke="#a36c00" stroke-width="4"/><rect x="146" y="176" width="13" height="17" rx="3" fill="#33457c" {S(3)}/>'''
    pads=f'<path d="M50 150q6-28 38-24l4 24q-20 14-42 0z M206 150q-6-28-38-24l-4 24q20 14 42 0z" fill="url(#hel)" {S()}/><path d="M59 143q8-10 24-9M197 143q-8-10-24-9" stroke="#fff" stroke-width="4" fill="none" opacity=".8"/><path d="M62 151l10-7M194 151l-10-7" stroke="#ff5fb0" stroke-width="4"/>'
    scarf=f'<path d="M82 124q46 24 92 0l5 18q-51 26-102 0z" fill="url(#sc)" {S()}/><path d="M92 137q36 14 72 0" stroke="#ffb0d8" stroke-width="3" fill="none" opacity=".8"/>'
    head=f'''<path d="M70 84q0-60 58-60t58 60v18q-4 34-58 36-54-2-58-36z" fill="url(#hel)" {S(5)}/>
 <path d="M128 24q58 0 58 60v18q-4 34-58 36 34-20 36-60 2-36-36-54z" fill="#1b2a55" opacity=".35"/>
 <path d="M121 25h14l5 36h-24z" fill="#34508c" {S(3)}/><path d="M86 52q10-16 26-20" stroke="#fff" stroke-width="6" stroke-linecap="round" fill="none" opacity=".9"/>
 <path d="M76 70q52-18 104 0l-4 38q-20 14-38 10l-10-8-10 8q-18 4-38-10z" fill="{K}"/><path d="M80 73q48-15 96 0" stroke="#42557c" stroke-width="3" fill="none"/>
 <path d="M104 124h14M138 124h14" stroke="#42557c" stroke-width="4"/>
 <rect x="58" y="72" width="20" height="40" rx="8" fill="#34508c" {S()}/><rect x="178" y="72" width="20" height="40" rx="8" fill="#34508c" {S()}/><path d="M64 82v20M192 82v20" stroke="#25e6ff" stroke-width="4"/>
 <path d="M188 72l{9+sway*.5:.1f}-38" {S(8)}/><path d="M188 72l{9+sway*.5:.1f}-38" stroke="#9db6da" stroke-width="3.5"/><circle cx="{197+sway*.5:.1f}" cy="33" r="6" fill="#ff5fb0" {S(2.5)}/>'''
    return f'<g filter="url(#r)" stroke-linejoin="round">{leg(109,-1,p,a)}{leg(147,1,p,a)}'+G(0,bob,0,back+(parm(-1,p,a)+parm(1,p,a) if arms else '')+body+pads+scarf+G(0,-abs(sn(p,.06))*1.5*a,w*1.6,head,128,130))+'</g>'
def visor(c='url(#vis)'):
    return f'<path d="M90 78q38-11 76 0l-3 24q-12 8-25 5l-10-9-10 9q-13 3-25-5z" fill="{c}" filter="url(#g)"/><path d="M96 81q14-5 30-5l-11 11-17 4z" fill="#fff" opacity=".8"/><path d="M94 93h68" stroke="#fff" stroke-width="1.5" opacity=".35"/>'
character('player','Player',256,256,PD,player,visor(),visor('#ffe9f6'))
JOBS[:]=[j for j in JOBS if 'player_charge' not in j[-1]]
put('player_dodge','Player',256,256,PD,f'<g opacity=".28">{G(-26,6,12,player(0,0,False))}</g><g opacity=".5">{G(-13,3,12,player(0,0,False))}</g>'+G(6,0,14,player(.2,1)+visor()))
put('player_down','Player',256,256,PD+rim('r2','#54607f',2,3,.4),G(0,26,78,player(0,0).replace('url(#r)','url(#r2)')+'<path d="M96 84h64" stroke="#44537a" stroke-width="9" stroke-linecap="round"/>',128,140))
# ================= 特洛伊木馬 =================
TD=lg('w',(0,'#ffc07a'),(.45,'#dd6d2b'),(1,'#742812'))+lg('w2',(0,'#c45a24'),(1,'#531a10'))+lg('mn',(0,'#ff6f9b'),(1,'#9c0f3a'))+rg('wh',(0,'#586083',1),(1,'#171b32',1))+lg('st',(0,'#7a86b0'),(1,'#2a3052'))+rim('r','#ff8a3c')+glow('g',4)
def wheel(x,ang,k=1):
    return f'<circle cx="{x}" cy="200" r="{28*k:.0f}" fill="url(#wh)" {S(5)}/><circle cx="{x}" cy="200" r="{20*k:.0f}" fill="#22284a" stroke="#ff8a3c" stroke-width="4"/><g transform="rotate({ang:.1f} {x} 200)">'+''.join(f'<path transform="rotate({i*60} {x} 200)" d="M{x} {200-19*k:.0f}V200" stroke="#ff8a3c" stroke-width="4"/>' for i in range(6))+f'<path d="M{x} {200-26*k:.0f}v5" stroke="#ffe08a" stroke-width="5"/></g><circle cx="{x}" cy="200" r="7" fill="#ffe08a" {S(3)}/>'
def horse(p,a):
    b=-abs(sn(p))*4*a;hr=sn(p)*3.2*a;m=sn(p,.25)*4*a
    body=f'''<path d="M60 130q68-36 136 0l10 60q-78 36-156 0z" fill="url(#w2)" {S(5)}/><path d="M64 146q64-26 128 0M60 164q68-24 136 0" stroke="#3d120a" stroke-width="3" fill="none"/>
 <path d="M66 134q62-30 124 0" stroke="#ffb066" stroke-width="5" fill="none" opacity=".6"/>
 <path d="M46 148l-14-20h16l10 14z M210 148l14-20h-16l-10 14z" fill="url(#st)" {S()}/><path d="M33 126l-4-{10+abs(m):.0f}M223 126l4-{10+abs(m):.0f}" stroke="#ff5a2a" stroke-width="7" stroke-linecap="round"/>
 {''.join(f'<circle cx="{x}" cy="{y}" r="4" fill="#ffe08a" {S(2)}/>' for x,y in((70,172),(186,172),(64,150),(192,150)))}'''
    mane=f'<path d="M128 {18+m*.3:.1f}l12 22 {17+m:.1f}-13 3 27 21-3-7 30H82l-7-30 21 3 3-27 {17-m:.1f} 13z" fill="url(#mn)" {S()}/><path d="M128 34l5 16M108 46l5 12M150 46l-5 12" stroke="#ffc1d6" stroke-width="3"/>'
    head=f'''<path d="M84 72L64 24l40 28z M172 72l20-48-40 28z" fill="url(#w)" {S(5)}/><path d="M85 60l-11-23 19 15z M171 60l11-23-19 15z" fill="#531a10"/>
 <path d="M82 66q46-26 92 0l6 42-20 66q-4 36-32 38-28-2-32-38l-20-66z" fill="url(#w)" {S(5)}/><path d="M140 54q20 2 34 12l6 42-20 66q-4 36-32 38 22-30 22-80 0-50-10-78z" fill="#531a10" opacity=".35"/>
 <path d="M110 60l-2 46 8 60M146 60l2 46-8 60M90 128h22M144 128h22" stroke="#742812" stroke-width="3" fill="none"/><path d="M92 70q16-10 34-10" stroke="#ffe2bd" stroke-width="5" stroke-linecap="round" fill="none" opacity=".8"/>
 <path d="M96 168q32 12 64 0l-4 22q-4 22-28 23-24-1-28-23z" fill="#8f3a1a" {S()}/><path d="M106 198q22 10 44 0" stroke="{K}" stroke-width="5" fill="none"/><path d="M112 200v8M122 203v8M134 203v8M144 200v8" stroke="#ffe2bd" stroke-width="4"/>
 <path d="M82 138l14 16h64l14-16" stroke="{K}" stroke-width="13" fill="none"/><path d="M82 138l14 16h64l14-16" stroke="url(#st)" stroke-width="8" fill="none"/><circle cx="94" cy="152" r="7" fill="#ffe08a" {S(3)}/><circle cx="162" cy="152" r="7" fill="#ffe08a" {S(3)}/>
 <ellipse cx="114" cy="184" rx="5" ry="7" fill="{K}"/><ellipse cx="142" cy="184" rx="5" ry="7" fill="{K}"/>
 <path d="M78 88l40 15-4 24-32-8z M178 88l-40 15 4 24 32-8z" fill="{K}"/><rect x="113" y="64" width="30" height="30" rx="5" fill="{K}" stroke="#ffb066" stroke-width="3"/>'''
    return f'<g filter="url(#r)" stroke-linejoin="round">{wheel(54,p*60*a)}{wheel(202,p*60*a)}'+G(0,b,0,body)+G(0,b-1.5*a*abs(sn(p,.1)),hr,mane+head,128,170)+'</g>'
def horse_face(c,g,k):
    return f'<path d="M87 99l26 10-3 {11*k:.0f}-20-6z M169 99l-26 10 3 {11*k:.0f} 20-6z" fill="{c}" filter="url(#g)"/><g filter="url(#g)" stroke="{g}" stroke-width="2.5" fill="{g}"><circle cx="128" cy="79" r="5"/><path d="M128 69v20M119 74l18 10M137 74l-18 10"/></g>'
character('trojan_horse','Enemies',256,256,TD,horse,horse_face('#ffe94a','#ff3d6e',1),horse_face('#ff3b3b','#fff04a',1.35)+'<path d="M112 192l-16-8M144 192l16-8" stroke="#ffd0a0" stroke-width="5" stroke-linecap="round" filter="url(#g)"/>')
# ================= 阻斷封包獸 =================
QD=lg('b',(0,'#c893ff'),(.45,'#7d36e0'),(1,'#2c0d70'))+lg('b2',(0,'#8d4bea'),(1,'#2c0d70'))+rg('e',(0,'#fff',1),(.25,'#ffd0f0',1),(.6,'#ff2f9a',1),(1,'#6a0a50',1))+rg('e2',(0,'#fff',1),(.5,'#fff3a8',1),(.8,'#ff5a2a',1),(1,'#8a0f0f',1))+rim('r','#c26bff')+glow('g',4)+glow('g2',8)
def cube(x,y,s,c='#b06bff'):
    h=s*.5
    return f'<g {S(3)} stroke-linejoin="round"><path d="M{x:.1f} {y-s:.1f}l{s} {h}-{s} {h}-{s}-{h}z" fill="#eedcff"/><path d="M{x-s:.1f} {y-h:.1f}l{s} {h}v{s}l-{s}-{h}z" fill="{c}"/><path d="M{x+s:.1f} {y-h:.1f}l-{s} {h}v{s}l{s}-{h}z" fill="#5a1fa8"/></g>'
def packet(p,a):
    f=sn(p)*a;b=sn(p)*3*a;cb=[]
    for i in range(3):
        t=TAU*(p*a/3+i/3+.04);cb.append((math.sin(t),128+94*math.cos(t),140+40*math.sin(t)))
    back=''.join(cube(x,y,10+2*z) for z,x,y in cb if z<0);front=''.join(cube(x,y,10+2*z) for z,x,y in cb if z>=0)
    fin=lambda s:f'<g transform="translate(128 0) scale({s} 1) rotate({f*9*s:.1f} 70 150)"><path d="M70 148q32 4 36 38l-16-9-1 21-24-25z" fill="url(#b2)" {S(5)}/><path d="M78 156q14 6 18 22" stroke="#d9b5ff" stroke-width="4" fill="none"/></g>'
    legs=''.join(f'<path d="M{x-9} 208l{d*f*5-2:.1f} 26 11-9 10 8 {-d*f*3-1:.1f}-25z" fill="#5a1fa8" {S()}/>' for x,d in((98,1),(128,-1),(158,1)))
    body=f'''<path d="M76 76Q48 56 52 20q26 10 50 38z M180 76q28-20 24-56-26 10-50 38z" fill="#eedcff" {S(5)}/><path d="M78 68Q62 52 61 34M178 68q16-16 17-34" stroke="#a66cf0" stroke-width="5" fill="none"/>
 <polygon points="{poly(128,134,90,8,22.5)}" fill="url(#b)" {S(6)}/><path d="M128 44l34 7 49 49v68l-49 49-34 7z" fill="#160440" opacity=".28"/>
 <polygon points="{poly(128,134,77,8,22.5)}" fill="none" stroke="#ecd6ff" stroke-width="4" opacity=".75"/><path d="M62 110q8-32 36-46" stroke="#fff" stroke-width="6" stroke-linecap="round" fill="none" opacity=".7"/>
 {''.join(f'<circle cx="{128+84*math.cos(math.radians(t)):.0f}" cy="{134+84*math.sin(math.radians(t)):.0f}" r="4" fill="#ecd6ff" {S(2)}/>' for t in range(22,382,45))}
 <path d="M72 102h112v26q-14 36-56 38-42-2-56-38z" fill="{K}"/><path d="M82 176h92l-9 22H91z" fill="{K}"/>
 <g fill="#ffb3e6">{''.join(f'<path d="M{x} 176h12l-6 {11 if x%32 else 14}z"/>' for x in (88,102,116,130,144,156))}{''.join(f'<path d="M{x} 198h11l-5-9z"/>' for x in (96,110,124,138,152))}</g>
 <g fill="#fff" opacity=".9">{''.join(f'<rect x="{90+k*13}" y="64" width="8" height="{12 if b1 else 5}" rx="1.5"/>' for k,b1 in enumerate([1,0,1,1,0,1]))}</g>'''
    return f'<g filter="url(#r)" stroke-linejoin="round">{back}'+G(0,b,f*1.5,legs+fin(1)+fin(-1)+body)+front+'</g>'
brow=f'<path d="M72 90l56 20 56-20v15l-56 17-56-17z" fill="#5a22b8" {S()} stroke-linejoin="round"/><path d="M78 96l50 17 50-17" stroke="#b98aff" stroke-width="3" fill="none"/>'
character('packet_blocker','Enemies',256,256,QD,packet,f'<ellipse cx="128" cy="130" rx="32" ry="26" fill="url(#e)" filter="url(#g)"/><rect x="123" y="112" width="10" height="38" rx="5" fill="#1a0420"/><circle cx="140" cy="121" r="6" fill="#fff"/>{brow}',
 f'<ellipse cx="128" cy="131" rx="36" ry="30" fill="url(#e2)" filter="url(#g2)"/><rect x="125" y="112" width="6" height="38" rx="3" fill="#5a0a0a"/>{brow}<ellipse cx="128" cy="187" rx="24" ry="8" fill="#ff7ad0" filter="url(#g2)"/>')
# ================= 殭屍行程 =================
ZD=lg('b',(0,'#5a8a52'),(1,'#183022'))+lg('m',(0,'#cbd8c0'),(.5,'#82947c'),(1,'#36463b'))+lg('s',(0,'#0f331d'),(1,'#020d08'))+lg('a',(0,'#a2e27a'),(1,'#38753a'))+rim('r','#7dff5a')+glow('g',4)
def zombie(p,a):
    w=sn(p)*a;tilt=-3+w*4;b=-abs(sn(p))*3*a
    def zl(x,s,q):
        up=max(0,sn(q))*8*a;return f'<g transform="translate({math.cos(TAU*q)*4*a:.1f} {-up:.1f})"><path d="M{x-12} 192h26l{s*2} 22h-30z" fill="#22382c" {S(5)}/><path d="M{x-17} 212h34l5 18h-42z" fill="#33503f" {S(5)}/><path d="M{x-10} 220l8 6M{x+4} 218l6 8" stroke="#7dff5a" stroke-width="3"/></g>'
    armL=f'<path d="M84 142l-42 8-20 24 8 11 10-8 1 14 10 0 4-12 8 8 8-6-4-10 22-6z" fill="url(#a)" {S(5)}/><path d="M76 151l-28 6" stroke="#d3ffb8" stroke-width="4" opacity=".7"/><path d="M84 142l22-4-4 24-22 4z" fill="#2d5340" {S()}/>'
    armR=f'<path d="M172 142l40-4 24 20-5 12-12-5 3 14-10 2-7-12-5 10-9-5 1-11-20-2z" fill="url(#a)" {S(5)}/><path d="M180 149l28-2" stroke="#d3ffb8" stroke-width="4" opacity=".7"/><path d="M172 142l-20-4 2 22 20 4z" fill="#2d5340" {S()}/>'
    torso=f'''<path d="M80 134h96l12 64q-14 9-26-2l-10 11-12-11-14 13-12-13-14 9-10-9-12 6z" fill="url(#b)" {S(5)}/><path d="M136 134h40l12 64q-14 9-26-2l-10 11-12-11z" fill="#04120a" opacity=".3"/>
 <path d="M92 144l10 18M90 168l12-6" stroke="#183022" stroke-width="4"/><path d="M150 176h20M152 184h16" stroke="#a2e27a" stroke-width="3" opacity=".7"/><rect x="108" y="150" width="38" height="30" rx="3" fill="#0b1811" {S(3)}/><path d="M114 158h24M114 165h14M114 172h20" stroke="#7dff5a" stroke-width="3.5"/>'''
    head=f'''<path d="M86 24l{-10+w*3:.1f}-16M168 24l{14+w*4:.1f}-16" {S(8)}/><path d="M86 24l{-10+w*3:.1f}-16M168 24l{14+w*4:.1f}-16" stroke="#9aab93" stroke-width="4"/><circle cx="{76+w*3:.1f}" cy="10" r="6" fill="#ff4f5e" {S(2)}/><circle cx="{182+w*4:.1f}" cy="10" r="4" fill="#9aab93" {S(2)}/>
 <path d="M60 34q0-11 11-11l58 2 8 10 10-12 40 2q11 0 10 11l-2 90q0 10-10 10H71q-11 0-11-10z" fill="url(#m)" {S(6)}/><path d="M66 38q0-8 8-8h40" stroke="#fff" stroke-width="5" stroke-linecap="round" fill="none" opacity=".7"/>
 <path d="M74 42h108l-2 76H74z" fill="url(#s)" {S(5)}/><g stroke="#8dff6a" stroke-width="2" opacity=".22">{''.join(f'<path d="M76 {y}h104"/>' for y in range(47,118,6))}</g>
 <path d="M128 26l-10 20 13 12-10 14M176 60l-14 8 6 12" fill="none" stroke="#cfeac0" stroke-width="2.5" opacity=".65"/>
 <path d="M82 127h30" stroke="#36463b" stroke-width="4"/><circle cx="172" cy="126" r="4" fill="#ff4f5e"/><circle cx="160" cy="126" r="4" fill="#7dff5a"/>
 <path d="M64 120l-8 {18+w*3:.1f} 14-5 M192 118l10 {18-w*3:.1f}-15-4" fill="none" stroke="#82947c" stroke-width="6"/>'''
    return f'<g filter="url(#r)" stroke-linejoin="round" transform="translate(10.2 17) scale(.92)">{zl(106,-1,p)}{zl(152,1,p+.5)}'+G(0,b,tilt*.6,G(0,-w*5,-w*6,armL,90,148)+G(0,w*5,-w*6,armR,166,148)+torso+G(0,0,tilt-w*2,head,128,130),128,200)+'</g>'
ZF=lambda b:f'<g transform="translate(10.2 17) scale(.92)">{b}</g>'
character('zombie_process','Enemies',256,256,ZD,zombie,ZF('<g filter="url(#g)" fill="none" stroke="#8dff6a" stroke-width="7" stroke-linecap="square"><path d="M92 60l17 15M109 60l-17 15"/><path d="M146 58h20l-20 19h20"/><path d="M94 100l9-8 10 8 10-8 10 8 10-8 10 8 9-8" stroke-width="5"/></g>'),
 ZF('<g filter="url(#g)" fill="none" stroke="#ff5a4a" stroke-width="8" stroke-linecap="square"><path d="M88 56l22 10-22 10M168 56l-22 10 22 10"/><path d="M96 92h64v16H96z" fill="#5a0a08" stroke-width="5"/><path d="M108 92v8M120 92v8M134 92v8M147 92v8" stroke="#fff" stroke-width="4"/></g>'))
# ================= 中間人狙擊手 =================
MD=lg('c',(0,'#f0bf38'),(.55,'#a06512'),(1,'#422406'))+lg('c2',(0,'#ffe784'),(.6,'#d59a26'),(1,'#9c6410'))+rg('l',(0,'#fff',1),(.3,'#ffe9a0',1),(.7,'#ff5a2a',1),(1,'#6a1208',1))+rg('l2',(0,'#fff',1),(.55,'#fff',1),(.8,'#ff7a5a',1),(1,'#ff2a1a',1))+lg('m',(0,'#9aa9d0'),(1,'#262d4b'))+rim('r','#ffd23f')+glow('g',5)+glow('g2',9)
def sniper(p,a):
    f=sn(p)*a;b=sn(p)*3.5*a
    def plug(s):
        y=sn(p,.25 if s>0 else .6)*5*a
        return f'<g transform="translate(128 {y:.1f}) scale({s} 1)"><path d="M54 {150-y:.1f}q28 32 52 8 9-10 2-28" fill="none" {S(15)}/><path d="M54 {150-y:.1f}q28 32 52 8 9-10 2-28" fill="none" stroke="#3cc8ff" stroke-width="7"/><path d="M92 104h32v28H92z" fill="#eef2ff" {S(5)}/><path d="M97 124h22" stroke="#97a3c4" stroke-width="4"/><path d="M100 104V90M116 104V90" {S(10)}/><path d="M100 104V90M116 104V90" stroke="#eef2ff" stroke-width="5"/><circle cx="108" cy="114" r="3.5" fill="#39ffb0"/></g>'
    hem=' '.join(f'{x},{y+sn(p,i*.17)*6*a:.1f}' for i,(x,y) in enumerate([(78,206),(86,238),(100,216),(113,244),(128,220),(143,244),(156,216),(170,238),(178,206)]))
    cloak=f'''<polygon points="76,196 {hem} 180,196" fill="#422406" {S()}/><path d="M128 222l-52-14q-22-30-8-72l60-34 60 34q14 42-8 72z" fill="url(#c)" {S(5)}/><path d="M128 102l60 34q14 42-8 72l-52 14z" fill="#2a1402" opacity=".32"/>
 <path d="M92 212l10-66M164 212l-10-66M128 220V150" stroke="#422406" stroke-width="5" fill="none"/><path d="M74 150q-8 26 4 48" stroke="#ffe9a0" stroke-width="5" stroke-linecap="round" fill="none" opacity=".6"/>
 <path d="M84 176l28 10M172 176l-28 10" stroke="#6b4210" stroke-width="10"/><rect x="116" y="178" width="24" height="20" rx="4" fill="url(#m)" {S(4)}/><path d="M122 188h12" stroke="#3cc8ff" stroke-width="4"/>'''
    hood=f'''<path d="M128 14q64 20 66 94-6 42-66 60-60-18-66-60 2-74 66-94z" fill="url(#c2)" {S(6)}/><path d="M128 14q64 20 66 94-6 42-66 60 40-24 40-62 0-60-40-92z" fill="#6b3d06" opacity=".4"/><path d="M82 70q10-30 34-42" stroke="#fffbe0" stroke-width="6" stroke-linecap="round" fill="none" opacity=".85"/>
 <path d="M128 46q44 14 46 64-6 28-46 42-40-14-46-42 2-50 46-64z" fill="#0f0a16" {S(5)}/><path d="M128 14v32" stroke="#9c6410" stroke-width="5"/><path d="M70 120l10 6M186 120l-10 6" stroke="#9c6410" stroke-width="5"/>
 <rect x="90" y="138" width="76" height="20" rx="7" fill="url(#m)" {S()}/><g fill="#3cc8ff"><circle cx="104" cy="148" r="4"/><circle cx="120" cy="148" r="4"/><circle cx="136" cy="148" r="4"/></g><path d="M148 148h10" stroke="#ff5a2a" stroke-width="5"/>'''
    return f'<g filter="url(#r)" stroke-linejoin="round" transform="translate(12.8 12) scale(.9)">{plug(1)}{plug(-1)}'+G(0,b,f*1.5,cloak+G(0,f*1.2,-f*2,hood,128,150),128,200)+'</g>'
MF=lambda lens,x:f'<g transform="translate(12.8 12) scale(.9)"><circle cx="128" cy="98" r="33" fill="url(#m)" {S(5)}/><path d="M128 60v10M128 126v10M90 98h10M156 98h10" stroke="#ffe9a0" stroke-width="5"/><circle cx="128" cy="98" r="25" fill="{K}"/><circle cx="128" cy="98" r="21" fill="url(#{lens})" filter="url(#{"g2" if x else "g"})"/>{x or "<path d=%sM128 80v36M110 98h36%s stroke=%s#3a0505%s stroke-width=%s3%s/><circle cx=%s135%s cy=%s90%s r=%s5%s fill=%s#fff%s/>"%((chr(34),)*14)}</g>'
character('mitm_sniper','Enemies',256,256,MD,sniper,MF('l',''),MF('l2','<path d="M128 46v104M76 98h104" stroke="#ffb0a0" stroke-width="5" stroke-linecap="round" filter="url(#g2)"/><circle cx="128" cy="98" r="10" fill="#fff"/>'))
# ================= 神經元核心 =================
BPX=640
ND=lg('td',(0,'#4f86ff'),(1,'#16266f'))+lg('pl',(0,'#6a97ff'),(.5,'#2f55cc'),(1,'#121e5c'))+rg('in',(0,'#3257d6',1),(.65,'#0f1a5c',1),(1,'#060a26',1))+rg('ey',(0,'#fff',1),(.2,'#fff2b0',1),(.55,'#ff9a2e',1),(1,'#a81f1f',1))+rg('ey2',(0,'#fff',1),(.5,'#fff',1),(.8,'#ffd24a',1),(1,'#ff4a1a',1))+rim('r','#3fb4ff',4,14)+glow('g',5)+glow('g2',11)
pt=lambda r,t:f'{320+r*math.cos(math.radians(t)):.1f} {320+r*math.sin(math.radians(t)):.1f}'
TEN=[(-112,118,17,20,.1),(-68,118,17,-18,.4),(-90,132,15,22,.7),(52,120,18,-20,.2),(128,120,18,19,.55),(90,128,17,-22,.85),(20,96,15,17,.3),(160,96,15,-17,.65)]
def tendril(a,L,w,amp,o,p,m):
    pts=[];a0=math.radians(a);n=14
    for k in range(n+1):
        t=k/n;r=150+L*t;off=amp*math.sin(t*math.pi*1.5+(TAU*(p+o) if m else TAU*o))*t
        pts.append((320+r*math.cos(a0)-off*math.sin(a0),320+r*math.sin(a0)+off*math.cos(a0),w*(1-t)**.8+3))
    l=[];q=[];hi=''
    for k,(x,y,ww) in enumerate(pts):
        x2,y2,_=pts[min(k+1,n)];x1,y1,_=pts[max(k-1,0)];d=math.hypot(x2-x1,y2-y1);nx,ny=-(y2-y1)/d,(x2-x1)/d
        l.append(f'{x+nx*ww:.1f},{y+ny*ww:.1f}');q.append(f'{x-nx*ww:.1f},{y-ny*ww:.1f}');hi+=f'{"M" if k==0 else "L"}{x+nx*ww*.45:.1f} {y+ny*ww*.45:.1f}'
    rings=''.join(f'<circle cx="{pts[k][0]:.0f}" cy="{pts[k][1]:.0f}" r="{pts[k][2]*.35:.1f}" fill="#6ff3ff"/>' for k in(4,7,10));ex,ey,_=pts[-1]
    return f'<polygon points="{" ".join(l+q[::-1])}" fill="url(#td)" {S(5)}/><path d="{hi}" stroke="#9cc8ff" stroke-width="3" fill="none" opacity=".7"/>{rings}<circle cx="{ex:.0f}" cy="{ey:.0f}" r="11" fill="#b6fbff" {S()}/>'
def narm(s):
    f=lambda x:320+s*x
    return f'<path d="M{f(120)} 262Q{f(190)} 200 {f(278)} 226L{f(278)} 262Q{f(200)} 250 {f(140)} 340z" fill="url(#td)" {S(6)}/><path d="M{f(150)} 258Q{f(205)} 218 {f(270)} 240" fill="none" stroke="#6ff3ff" stroke-width="6"/>'+''.join(f'<path d="M{f(x)} {y}l{s*4} 24" {S(4)}/>' for x,y in((180,232),(206,224),(232,222)))
def neuron(p,m):
    pl=''
    for k in range(6):
        a=k*60+4+p*60*m;b=a+52;c=(a+b)/2
        pl+=f'<path d="M{pt(192,a)}A192 192 0 0 1 {pt(192,b)}L{pt(146,b-4)}A146 146 0 0 0 {pt(146,a+4)}z" fill="url(#pl)" {S(6)}/><path d="M{pt(182,a+4)}A182 182 0 0 1 {pt(182,b-4)}" fill="none" stroke="#c2dcff" stroke-width="4" opacity=".85"/><path d="M{pt(156,a+9)}L{pt(156,a+18)}M{pt(156,b-18)}L{pt(156,b-9)}" stroke="#0a1240" stroke-width="5"/><circle cx="{pt(167,c).split()[0]}" cy="{pt(167,c).split()[1]}" r="8" fill="#6ff3ff" {S(3)}/>'
    nd=[(320+118*math.cos(math.radians(t)),320+112*math.sin(math.radians(t))) for t in range(10,370,40)]
    net=''.join(f'<path d="M{x:.0f} {y:.0f}L{nd[(i+1)%9][0]:.0f} {nd[(i+1)%9][1]:.0f}M{x:.0f} {y:.0f}L{320+(x-320)*.62:.0f} {320+(y-320)*.62:.0f}" stroke="#4fd0ff" stroke-width="4"/>' for i,(x,y) in enumerate(nd))+''.join(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{8+3*m*sn(p,i/9):.1f}" fill="#d6fbff"/>' for i,(x,y) in enumerate(nd))
    return f'''<g filter="url(#r)" stroke-linejoin="round">{''.join(tendril(*t,p,m) for t in TEN)}{narm(1)}{narm(-1)}<circle cx="320" cy="320" r="190" fill="{K}"/>{pl}<circle cx="320" cy="320" r="143" fill="url(#in)" {S(6)}/></g>
 <g filter="url(#g)" opacity=".9">{net}</g><path d="M222 320Q320 218 418 320 320 422 222 320z" fill="#070310" stroke="#ffb04a" stroke-width="6"/><path d="M236 318Q320 236 404 318" fill="none" stroke="#5a1c08" stroke-width="5"/>'''
lids=f'<path d="M200 256l100 24-11 18-80-13z M440 256l-100 24 11 18 80-13z" fill="#5b8cff" {S(5)} stroke-linejoin="round"/><path d="M212 264l78 19M428 264l-78 19" stroke="#c2dcff" stroke-width="4"/>'
eye=lambda g,r,pw,gl:f'<circle cx="320" cy="322" r="{r}" fill="url(#{g})" filter="url(#{gl})"/><path d="M320 {322-r+5}q{pw} {r-5} 0 {2*r-10}-{pw}-{r-5} 0-{2*r-10}z" fill="#3a0505"/><circle cx="331" cy="309" r="6" fill="#fff"/>'
cracks=lambda c,segs:f'<g filter="url(#g)" fill="none" stroke="{c}" stroke-width="5" stroke-linejoin="bevel">{"".join(f"<path d={chr(34)}{s}{chr(34)}/>" for s in segs)}</g><g fill="none" stroke="#fff" stroke-width="1.8" opacity=".8">{"".join(f"<path d={chr(34)}{s}{chr(34)}/>" for s in segs)}</g>'
NC=['M170 200l34 26-8 26 36 18M204 226l26-14','M468 230l-30 22 12 22-34 16M450 274l22 14','M250 490l14-36-18-16 22-30M264 454l30 6','M400 480l-20-34 16-20-22-24','M318 132l8 34-18 16 10 26']
def boss(n,defs,body,face,charge,crack):
    put(n,'Boss',640,BPX,defs,body(0,0));put(n+'_face','Boss',640,BPX,defs,face);put(n+'_charge','Boss',640,BPX,defs,charge);put(n+'_cracks','Boss',640,BPX,defs,crack)
    for k in range(N):put(f'{n}_move_{k}','Boss',640,BPX,defs,body(k/N,1))
    put(n+'_full','Boss',640,BPX,defs,body(0,0)+face,False)
boss('neuron_core',ND,neuron,eye('ey',36,10,'g2')+lids,eye('ey2',44,5,'g2')+'<path d="M320 250v144M236 322h168" stroke="#ffe9a0" stroke-width="5" stroke-linecap="round" filter="url(#g2)"/>'+lids,cracks('#ff6a2a',NC))
SD=lg('p',(0,'#7dffe8'),(.5,'#1fb8ad'),(1,'#0a5560'))+lg('pb',(0,'#3f6670'),(1,'#142a33'))+rg('c',(0,'#fff',1),(.35,'#b6fff0',1),(.75,'#1fe3b8',1),(1,'#0a7a70',1))+rim('r','#2bffd0')+rim('rb','#3a5a78',2,4,.4)+glow('g',6)+glow('g1',3)
petal=lambda k,f,d='M128 22q28 20 23 56l-23 14-23-14q-5-36 23-56z':f'<g transform="rotate({k*60} 128 128)"><path d="{d}" fill="{f}" {S(5)}/><path d="M128 36v44" stroke="#eafffb" stroke-width="4" opacity=".55"/></g>'
put('synapse_node','Boss',256,256,SD,f'<g filter="url(#r)" stroke-linejoin="round">{"".join(petal(k,"url(#p)") for k in range(6))}<circle cx="128" cy="128" r="53" fill="#0b2a44" {S(5)}/><circle cx="128" cy="128" r="44" fill="none" stroke="#2bffd0" stroke-width="4" stroke-dasharray="20 7"/></g><polygon points="{poly(128,128,31,6,30)}" fill="url(#c)" filter="url(#g)"/><path d="M128 97l27 15-27 16-27-16z" fill="#fff" opacity=".5"/>')
spark=lambda pts,c='#6fd0ff':f'<g filter="url(#g1)" fill="none" stroke="{c}" stroke-width="4" stroke-linejoin="bevel">{"".join(f"<path d={chr(34)}{q}{chr(34)}/>" for q in pts)}</g>'
put('synapse_node_broken','Boss',256,256,SD,f'<g filter="url(#rb)" stroke-linejoin="round">{"".join(petal(k,"url(#pb)","M128 50l16-10 6 38-22 14-22-14 4-20z" if k%2 else "M128 34q20 18 20 44l-20 14-20-14z") for k in(0,1,3,4))}<circle cx="128" cy="128" r="52" fill="#101c2a" {S(5)}/><path d="M96 100l26 24-14 10 22 34M130 124l30-16M120 134l-28 14" stroke="#31506a" stroke-width="6" fill="none"/><polygon points="128,104 148,116 140,128 150,146 128,152 112,142 118,128 106,114" fill="#05090f" stroke="#31506a" stroke-width="4"/></g>'+spark(['M128 128l-18-22 10-6-14-20','M140 130l22 10-4 12 24 12','M122 140l-8 22 12 6-10 22']))
# ================= 加密勒索母體 =================
RD=lg('cl',(0,'#cf3450'),(1,'#470919'))+lg('sh',(0,'#ff6072'),(.45,'#b01a36'),(1,'#430616'))+lg('sh2',(0,'#8c1430'),(1,'#260310'))+lg('gd',(0,'#ffe99a'),(.5,'#f5b21f'),(1,'#a0600a'))+rg('in',(0,'#6a0d27',1),(.7,'#2a0411',1),(1,'#0f0108',1))+rg('ky',(0,'#fff',1),(.35,'#ffe79a',1),(1,'#ff9d1f',1))+rg('ky2',(0,'#fff',1),(.7,'#fff',1),(1,'#ffd24a',1))+rim('r','#ff3d5c',4,14)+glow('g',5)+glow('g2',11)
def link(x,y,a):return f'<g transform="translate({x:.1f} {y:.1f}) rotate({a:.1f})"><rect x="-19" y="-11" width="38" height="22" rx="11" fill="none" {S(15)}/><rect x="-19" y="-11" width="38" height="22" rx="11" fill="none" stroke="url(#gd)" stroke-width="7"/></g>'
def chain(x0,y0,cx,cy,x1,y1,n):
    q=[((1-t)**2*x0+2*t*(1-t)*cx+t*t*x1,(1-t)**2*y0+2*t*(1-t)*cy+t*t*y1) for t in [k/n for k in range(n+1)]]
    return ''.join(link((a+c)/2,(b+d)/2,math.degrees(math.atan2(d-b,c-a))) for (a,b),(c,d) in zip(q,q[1:]))
def claw(a,L):
    r=math.radians(a);ux,uy=math.cos(r),math.sin(r);nx,ny=-uy,ux;P=lambda d,o:f'{320+ux*d+nx*o:.0f} {320+uy*d+ny*o:.0f}'
    return f'<path d="M{P(140,36)}L{P(140+L*.5,30)}L{P(140+L,0)}L{P(140+L*.55,-10)}L{P(140,-34)}z" fill="url(#cl)" {S(6)}/><path d="M{P(150,14)}L{P(140+L*.82,3)}" stroke="#ff9aa8" stroke-width="5"/><path d="M{P(140+L*.42,30)}L{P(140+L*.42,-14)}" {S(5)}/>'
def ransom(p,m):
    w=sn(p)*m;v=sn(p,.25)*m
    bits=''.join(f'<rect x="-7" y="-9" width="{14 if k%3 else 6}" height="18" rx="3" fill="#ffcf4a" transform="translate({320+math.cos(a)*116:.1f} {320+math.sin(a)*116:.1f})"/>' for k,a in enumerate([i*TAU/18+p*m*TAU/6 for i in range(18)]))
    return f'''<g filter="url(#r)" stroke-linejoin="round">{chain(200,290,120,300+w*10,52,250,5)}{chain(440,290,520,300-w*10,588,250,5)}
 {''.join(claw(a+d*w*7,l) for a,l,d in [(48,132,1),(132,132,-1),(90,150,.6),(22,104,-1),(158,104,1)])}{chain(250,440,190+v*12,520,232+v*18,588,4)}{chain(390,440,450+v*12,520,408+v*18,588,4)}
 {G(0,-2-w*3,v*1.5,f'<path d="M236 152l-36-94 64 42 56-72 56 72 64-42-36 94z" fill="url(#gd)" {S(7)}/><path d="M252 136l-20-50 37 26zM388 136l20-50-37 26zM298 122l22-48 22 48z" fill="#a0600a"/><circle cx="320" cy="30" r="9" fill="#ff5a70" {S()}/><circle cx="201" cy="60" r="8" fill="#ff5a70" {S()}/><circle cx="439" cy="60" r="8" fill="#ff5a70" {S()}/><path d="M236 142h168" stroke="#fff3c0" stroke-width="6"/>',320,150)}
 <polygon points="{poly(320,320,190,8,22.5)}" fill="url(#sh2)" {S(8)}/><path d="M320 118l142 66 36 136-36 136-142 66-142-66-36-136 36-136z" fill="url(#sh)" {S(7)}/><path d="M320 118l142 66 36 136-36 136-142 66z" fill="#240210" opacity=".28"/>
 <path d="M320 118v60M462 184l-44 42M498 320h-58M462 456l-44-42M320 522v-60M178 456l44-42M142 320h58M178 184l44 42" {S(7)}/><path d="M190 196l130-60M156 316l32-112" fill="none" stroke="#ffc1c9" stroke-width="6" opacity=".8"/>
 {''.join(f'<circle cx="{320+168*math.cos(math.radians(t)):.0f}" cy="{320+168*math.sin(math.radians(t)):.0f}" r="8" fill="url(#gd)" {S(3)}/>' for t in range(22,382,45))}<circle cx="320" cy="320" r="139" fill="url(#in)" {S(7)}/></g>
 <g filter="url(#g)">{bits}</g><g transform="rotate({-p*m*58:.1f} 320 320)"><circle cx="320" cy="320" r="90" fill="none" stroke="#ff5a70" stroke-width="6" pathLength="360" stroke-dasharray="46 12" filter="url(#g)"/></g>'''
rb=f'<path d="M216 264l90 27-13 24-82-15z M424 264l-90 27 13 24 82-15z" fill="#ff6072" {S(6)} stroke-linejoin="round"/><path d="M226 271l68 20M414 271l-68 20" stroke="#ffc1c9" stroke-width="4"/>'
key=lambda g,k:f'<g transform="translate(320 322) scale({k}) translate(-320 -322)"><path d="M320 278a34 34 0 0 1 18 63l12 47h-60l12-47a34 34 0 0 1 18-63z" fill="url(#{g})" filter="url(#g2)"/><circle cx="320" cy="312" r="13" fill="#3a0505"/></g>'
RC=['M184 196l30 34-12 24 30 22M214 230l28-12','M470 250l-36 14 8 26-30 12','M260 500l6-40-22-16 16-28','M396 490l-14-38 20-18-18-28M382 452l-26 10','M322 126l-10 32 18 18-8 24']
boss('ransom_mother',RD,ransom,key('ky',1)+rb,'<g stroke="#ffe79a" stroke-width="6" stroke-linecap="round" filter="url(#g2)">'+''.join(f'<path transform="rotate({t} 320 322)" d="M320 252v-22"/>' for t in range(0,360,45))+'</g>'+key('ky2',1.15)+rb,cracks('#ffb02e',RC))
LD=lg('b',(0,'#ffe99a'),(.5,'#f0a81e'),(1,'#8a4c06'))+lg('bb',(0,'#8d7a55'),(1,'#33240f'))+lg('s',(0,'#f9fbff'),(.5,'#9dabcf'),(1,'#465074'))+rim('r','#ffd23f')+rim('rb','#7a6a4a',2,4,.4)+glow('g',6)+glow('g1',3)
def lock(b,f,sh):return f'<g filter="url(#{f})" stroke-linejoin="round">{sh}<path d="M58 108h140l14 16v74l-22 26H66l-22-26v-74z" fill="url(#{b})" {S(6)}/><path d="M150 108h48l14 16v74l-22 26h-56q30-50 16-116z" fill="#3d1f00" opacity=".3"/><path d="M70 122h116l10 12v58l-16 18H76l-16-18v-58z" fill="none" stroke="#fff3c0" stroke-width="4" opacity=".6"/><circle cx="128" cy="166" r="37" fill="#2c0413" {S(5)}/>'+''.join(f'<circle cx="{x}" cy="{y}" r="6" fill="#8a4c06" {S(2)}/>' for x in (74,182) for y in (134,200))
put('crypto_lock','Boss',256,256,LD,lock('b','r',f'<path d="M76 118V84a52 52 0 0 1 104 0v34h-26V84a26 26 0 0 0-52 0v34z" fill="url(#s)" {S(6)}/><path d="M86 104V84q2-30 30-38" stroke="#fff" stroke-width="5" fill="none" opacity=".8"/>')+f'<circle cx="128" cy="166" r="29" fill="none" stroke="#ff5a70" stroke-width="3" stroke-dasharray="9 6"/></g><path d="M128 142a14 14 0 0 1 8 25l6 23h-28l6-23a14 14 0 0 1 8-25z" fill="#ff4f66" filter="url(#g)"/>')
put('crypto_lock_broken','Boss',256,256,LD,lock('bb','rb',f'<g transform="rotate(-24 92 110) translate(-4 -6)"><path d="M76 118V84a52 52 0 0 1 104 0v10h-26V84a26 26 0 0 0-52 0v34z" fill="#5d6681" {S(6)}/></g>')+f'<path d="M128 108l-14 26 20 14-18 22 22 14-12 40M114 134l-34 8M138 184l40 6" stroke="{K}" stroke-width="7" fill="none"/><circle cx="128" cy="166" r="16" fill="#05090f"/></g>'+spark(['M126 160l-20-14 4-12-22-8','M136 172l20-4 2 14 24-2','M122 178l-10 16 14 8-6 18']))
# ================= 共用特效 =================
put('shadow','Combat',128,128,rg('s',(0,'#000',.62),(.55,'#000',.42),(1,'#000',0)),'<ellipse cx="64" cy="64" rx="62" ry="27" fill="url(#s)"/>')
put('muzzle_flash','Combat',128,128,rg('h',(0,'#c8feff',.95),(.35,'#25e6ff',.6),(1,'#25e6ff',0))+glow('g',3),'<ellipse cx="54" cy="64" rx="52" ry="40" fill="url(#h)"/><path d="M14 64l26-12 2-24 18 20 56 16-56 16-18 20-2-24z" fill="#fff" filter="url(#g)"/>')
with ThreadPoolExecutor(4) as ex:
    for r in ex.map(lambda j:subprocess.run(j,capture_output=True,text=True),JOBS):
        if r.returncode or r.stderr:print(r.args[-3],r.stderr[:200])
# 受擊閃白：身體＋臉的白色剪影
for sub,n in [('Player','player')]+[('Enemies',e) for e in('trojan_horse','packet_blocker','zombie_process','mitm_sniper')]+[('Boss',e) for e in('neuron_core','ransom_mother','synapse_node','crypto_lock')]:
    a=Image.open(f'{OUT}/{sub}/{n}.png').getchannel('A').point(lambda v:0 if v<150 else min(255,int((v-150)*2.4)))
    m=Image.new('RGBA',a.size,(255,255,255,0));m.putalpha(a);m.save(f'{OUT}/{sub}/{n}_flash.png')
print(len(JOBS),'張')
