"""四名角色的槍、近戰武器、子彈、揮擊與技能特效、技能圖示。
用法：python3 gear.py <輸出資料夾>。槍與近戰武器 256×256 朝右；子彈 256×128 朝右；特效 512×512；圖示 256×256。"""
import math,os,sys
import heroes as H
import human_heroes as B
K=H.K;S=H.S;lg=H.lg;rg=H.rg;glow=H.glow;rim=H.rim
OUT=sys.argv[1] if len(sys.argv)>1 else 'out'
C={'agent':('#3debff','#e6ffff','#0a4c86'),'phantom':('#c79bff','#f0e4ff','#4a2a9a'),'breaker':('#ff9a3c','#fff0d0','#9a3408'),'hunter':('#ff5a78','#ffe4ea','#8a1238')}
D={k:v['d'] for k,v in B.BASE.items()}
def save(path,body,defs='',w=256,h=256):
    import subprocess
    p=os.path.join(OUT,path);os.makedirs(os.path.dirname(p),exist_ok=True)
    r=subprocess.run(['rsvg-convert','-o',p],input=f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}"><defs>{defs}</defs>{body}</svg>'.encode(),capture_output=True)
    if r.returncode or r.stderr:raise SystemExit(path+' '+r.stderr.decode()[:300])
def base(h):
    c=C[h];d=D[h]
    return lg('m',(0,'#5a6076'),(.45,'#2c3142'),(1,'#12151f'))+lg('m2',(0,'#8a92aa'),(1,'#3a4054'))+lg('e',(0,c[1]),(.5,c[0]),(1,c[2]))+lg('eh',(0,c[0],.1),(1,c[1]),v=False)+lg('dt',(0,d[1],.95),(1,d[2],.9))+lg('st',(0,'#ffffff'),(.5,'#c4cbdc'),(1,'#7a839c'))+rim('r',c[0],2.5,6)+glow('g',5)+f'<pattern id="gr" width="11" height="11" patternUnits="userSpaceOnUse"><path d="M0 1h11M1 0v11" stroke="{d[0]}" stroke-width="1.8" opacity=".6"/></pattern>'
W=lambda b:f'<g filter="url(#r)" stroke-linejoin="round" stroke-linecap="round">{b}</g>'
# ---------------- 槍 ----------------
GUN={
'agent':f'<path d="M30 104h86l12 12h84v10H128l-10 22H92l-8 30H56l6-30H36l-10-12v-22z" fill="url(#m)" {S(6)}/><path d="M128 112h92v8h-92zM128 134h84v8h-88z" fill="url(#m2)" {S(5)}/><path d="M44 118h60" stroke="{C["agent"][0]}" stroke-width="8"/><path d="M134 127h88" stroke="{C["agent"][0]}" stroke-width="9" filter="url(#g)"/><path d="M58 96l14-8 14 8v14l-14 7-14-7z" fill="{C["agent"][0]}" {S(4)}/><path d="M58 96l14 6 14-6M72 102v14" stroke="#e6ffff" stroke-width="2.6" fill="none"/>',
'phantom':f'<path d="M56 86h78l10 10h54v14h-56l-8 10h-34l-8 24H68l6-24H58l-10-12V96z" fill="url(#m)" {S(5.5)}/><path d="M66 132h70l10 9h48v13h-50l-8 9h-32l-6 18H76l4-18H66l-9-11v-10z" fill="url(#m)" {S(5.5)}/><path d="M150 103h50M148 148h48" stroke="{C["phantom"][0]}" stroke-width="7" filter="url(#g)"/><path d="M70 98h50M78 143h48" stroke="{D["phantom"][1]}" stroke-width="6"/><path d="M134 86l12-13 5 21z" fill="{D["phantom"][1]}" {S(4)}/>',
'breaker':f'<path d="M20 112l34-12h64v56H76l-10 28H36l6-32-22-8z" fill="url(#m)" {S(6)}/><path d="M112 88h96l14 9v66l-14 9h-96z" fill="url(#m2)" {S(6)}/><path d="M128 88v84M150 88v84" stroke="{K}" stroke-width="5"/><path d="M166 102h50v14h-50zM166 124h50v14h-50zM166 146h50v14h-50z" fill="{C["breaker"][0]}" {S(4)}/><path d="M46 122h54" stroke="{C["breaker"][0]}" stroke-width="8"/><path d="M124 178h52" {S(16)}/><path d="M124 178h52" stroke="#5a4438" stroke-width="7"/>',
'hunter':f'<path d="M12 116l36-10h62v32H76l-8 28H46l4-26-38 6z" fill="url(#m)" {S(5.5)}/><path d="M104 110h138v16H104z" fill="url(#m2)" {S(5)}/><path d="M218 103h26v30h-26z" fill="url(#m)" {S(5)}/><path d="M66 78h72v18H66z" fill="url(#m)" {S(5)}/><path d="M80 96v12M124 96v12" {S(8)}/><circle cx="138" cy="87" r="11" fill="{C["hunter"][0]}" {S(4)}/><circle cx="138" cy="87" r="4.4" fill="#fff"/><path d="M110 118h104" stroke="{C["hunter"][0]}" stroke-width="5" filter="url(#g)"/><path d="M52 122h46" stroke="{C["hunter"][0]}" stroke-width="7"/><path d="M168 128l-10 30M176 128l8 30" {S(7)}/>'}
# ---------------- 近戰武器：都取自設計稿 ----------------
def cube(x,y,k):
    a=C['agent'];return f'<g transform="translate({x} {y}) scale({k})"><path d="M-44-26L0-46 44-26V24L0 48-44 24z" fill="url(#dt)" {S(7/k)}/><path d="M-44-26L0-8 44-26M0-8V48" stroke="{a[1]}" stroke-width="{4/k}" fill="none"/><path d="M-34-10l24 10v30l-24-11z" fill="#06203c" stroke="{a[1]}" stroke-width="2"/><path d="M-22-28L0-36l20 8L0-20z" fill="#e6ffff" opacity=".7"/></g>'
MELEE={
'agent':f'<path d="M18 128h128" {S(17)}/><path d="M18 128h128" stroke="{D["agent"][1]}" stroke-width="7"/><path d="M30 118v20M50 118v20M70 118v20" stroke="{D["agent"][0]}" stroke-width="4"/>'+cube(184,126,1.18)+''.join(f'<rect x="{x}" y="{y}" width="{k}" height="{k}" fill="{D["agent"][1]}" stroke="#e6ffff" stroke-width="2"/>' for x,y,k in((112,74,12),(128,176,10),(96,166,8),(140,56,8))),
'phantom':f'<path d="M18 106L118 100 152 92Q170 58 204 46L226 50V172L196 178 148 166 104 160 18 150z" fill="url(#dt)" {S(6.5)}/><path d="M18 106L118 100 152 92Q170 58 204 46L226 50V172L196 178 148 166 104 160 18 150z" fill="url(#gr)"/><path d="M18 106L118 100 152 92Q170 58 204 46L226 50V172L196 178 148 166 104 160 18 150z" fill="none" stroke="{D["phantom"][0]}" stroke-width="4"/><path d="M222 46l16 4v124l-16 2z" fill="{C["phantom"][0]}" {S(5)}/><path d="M158 100l40 22-4 48M176 72l30 14" stroke="{C["phantom"][0]}" stroke-width="7" fill="none"/><path d="M118 102l-4 56" stroke="{D["phantom"][0]}" stroke-width="5"/>'+''.join(f'<rect x="{x}" y="{y}" width="{k}" height="{k}" fill="{C["phantom"][0]}" stroke="#fff" stroke-width="2"/>' for x,y,k in((10,74,10),(28,166,12),(52,72,8),(6,140,8))),
'breaker':f'<g transform="translate(10 6.4) scale(.95)"><path d="M66 92h146l38 36-38 36H66z" fill="url(#dt)" {S(6.5)}/><path d="M66 92h146l38 36-38 36H66z" fill="url(#gr)"/><path d="M66 92h146l38 36-38 36H66z" fill="none" stroke="{D["breaker"][0]}" stroke-width="3.6"/><path d="M72 108h134l20 20-20 20H72z" fill="url(#m)" {S(4)}/><path d="M80 128h124" stroke="{C["breaker"][0]}" stroke-width="7" filter="url(#g)"/><path d="M48 74h22q10 54 0 108H48q-9-54 0-108z" fill="url(#m)" {S(6)}/><path d="M59 90v76" stroke="{C["breaker"][0]}" stroke-width="6"/><path d="M8 117h38v22H8z" fill="url(#m2)" {S(5)}/><path d="M18 118v20M30 118v20" stroke="{K}" stroke-width="4"/></g>',
'hunter':''.join(f'<g transform="rotate({a} 40 {y})"><path d="M66 {y-12}h118q36 4 58 22-38 4-62 2H66z" fill="url(#st)" {S(5.5)}/><path d="M76 {y-4}h112" stroke="{C["hunter"][0]}" stroke-width="5" filter="url(#g)"/><path d="M58 {y-21}h12v42H58z" fill="url(#m2)" {S(5)}/><path d="M14 {y-9}h46v18H14z" fill="url(#m)" {S(5)}/><circle cx="37" cy="{y}" r="5" fill="{C["hunter"][0]}"/></g>' for a,y in((-17,108),(17,148)))}
# ---------------- 子彈 ----------------
def bolt(c,d,body):return f'<path d="{d}" fill="url(#t)" filter="url(#g)"/>'+body
BUL={
'agent_bullet':('agent','M14 64Q130 26 196 34Q240 42 240 64Q240 86 196 94Q130 102 14 64z','<path d="M70 64Q150 46 196 48Q224 52 224 64Q224 76 196 80Q150 82 70 64z" fill="#f4ffff"/>'),
'agent_sync':('agent','M4 64Q90 14 170 18L236 64 170 110Q90 114 4 64z','<g transform="translate(176 64) scale(.98)"><path d="M-40-22L0-42 40-22V22L0 44-40 22z" fill="#22d8ff" stroke="#fff" stroke-width="5"/><path d="M-40-22L0-6 40-22M0-6V44" stroke="#fff" stroke-width="5" fill="none"/></g>'),
'phantom_bullet':('phantom','M10 64Q140 40 210 46L250 64 210 82Q140 88 10 64z','<path d="M96 64L206 52 238 64 206 76z" fill="#fff"/><path d="M120 44l22 14M120 84l22-14" stroke="#2ee0d8" stroke-width="7" stroke-linecap="round"/>'),
'breaker_bullet':('breaker','M30 64Q110 20 178 24L232 44 244 64 232 84 178 104Q110 108 30 64z','<path d="M128 36l70 2 32 26-32 26-70 2 20-28z" fill="#fff4dc"/><path d="M150 48l40 2 20 14-20 14-40 2 12-16z" fill="#ff9a3c"/>'),
'hunter_bullet':('hunter','M4 64Q150 50 220 54L254 64 220 74Q150 78 4 64z','<path d="M80 64L216 58 248 64 216 70z" fill="#fff"/>'),
'hunter_aimed':('hunter','M0 64Q120 18 190 26L254 64 190 102Q120 110 0 64z','<path d="M60 64L200 50 250 64 200 78z" fill="#fff"/><path d="M150 26l26 22M150 102l26-22M112 32l20 18M112 96l20-18" stroke="#ffd0d8" stroke-width="7" stroke-linecap="round"/>')}
# ---------------- 特效 ----------------
def arc(h,a0,a1,r0,r1,n=3):
    """朝右的揮擊弧：外緣亮、起點淡。"""
    p=lambda r,a:f'{256+r*math.cos(math.radians(a)):.1f} {256+r*math.sin(math.radians(a)):.1f}';o=''
    seg=14
    for i in range(seg):
        x0=a0+(a1-a0)*i/seg;x1=a0+(a1-a0)*(i+1.06)/seg;k=(i+1)/seg;ri=r1-(r1-r0)*(k**.7)
        ri2=r1-(r1-r0)*(((i+2)/seg)**.7) if i<seg-1 else r1-(r1-r0)*.55
        o+=f'<path d="M{p(r1,x0)}A{r1} {r1} 0 0 1 {p(r1,x1)}L{p(max(ri2,r0),x1)}L{p(ri,x0)}z" fill="{C[h][0]}" opacity="{.08+.62*k:.2f}"/>'
    edge=f'M{p(r1,a0+(a1-a0)*.25)}A{r1} {r1} 0 {int((a1-a0)*.75>180)} 1 {p(r1,a1)}'
    return f'<g filter="url(#g)">{o}<path d="{edge}" stroke="{C[h][1]}" stroke-width="9" fill="none" stroke-linecap="round"/></g>'+''.join(f'<path d="M{p(r1-22-j*26,a0+(a1-a0)*(.5+.1*j))}A{r1-22-j*26} {r1-22-j*26} 0 {int((a1-a0)*(.5-.1*j)>180)} 1 {p(r1-22-j*26,a1-3)}" stroke="#fff" stroke-width="{4-j}" fill="none" opacity=".6" stroke-linecap="round"/>' for j in range(n))
sq=lambda h,l:''.join(f'<rect x="{x}" y="{y}" width="{k}" height="{k}" fill="{D[h][1]}" stroke="{D[h][0]}" stroke-width="2.6" opacity="{o}"/>' for x,y,k,o in l)
hexa=lambda x,y,r:' '.join(f'{x+r*math.cos(math.radians(60*k+30)):.1f},{y+r*math.sin(math.radians(60*k+30)):.1f}' for k in range(6))
def fx():
    a,p,b,h='agent','phantom','breaker','hunter';F={}
    F['agent_melee_swing']=(a,arc(a,-50,50,70,190)+sq(a,[(420,150,20,.9),(436,210,14,.8),(430,330,18,.8),(392,96,14,.7)]))
    F['agent_melee_slam']=(a,f'<g filter="url(#g)"><circle cx="256" cy="256" r="196" fill="{C[a][0]}" opacity=".16"/><circle cx="256" cy="256" r="196" fill="none" stroke="{C[a][0]}" stroke-width="12"/><path d="M256 96l40 90 96-30-52 84 90 40-98 14 20 98-78-62-62 78-2-98-100 8 74-64-68-72 98 14z" fill="{C[a][1]}" opacity=".75"/></g>'+cube(256,256,1.5))
    F['phantom_melee_swing']=(p,arc(p,-40,40,60,170)+f'<path d="M330 214h92M318 256h122M330 298h92" stroke="{D[p][1]}" stroke-width="9" opacity=".85" stroke-linecap="round"/>'+sq(p,[(424,190,18,.9),(440,250,14,.8),(420,310,16,.8)]))
    F['phantom_melee_spin']=(p,arc(p,-170,170,100,190))
    F['breaker_melee_swing']=(b,arc(b,-70,70,90,236,4)+sq(b,[(470,160,22,.9),(486,240,16,.8),(462,330,22,.8),(410,80,16,.7),(400,420,16,.7)]))
    F['hunter_melee_swing']=(h,f'<g transform="translate(0 -26)">{arc(h,-46,26,80,184,2)}</g><g transform="translate(0 26) translate(0 512) scale(1 -1)">{arc(h,-46,26,80,184,2)}</g>')
    F['agent_override']=(a,f'<g filter="url(#g)"><polygon points="{hexa(256,256,236)}" fill="{C[a][0]}" fill-opacity=".12" stroke="{C[a][0]}" stroke-width="10"/></g>'+''.join(f'<polygon points="{hexa(256+x*74+(y%2)*37,256+y*64,40)}" fill="none" stroke="{C[a][0]}" stroke-width="3" opacity=".38"/>' for y in range(-2,3) for x in range(-2,3) if math.hypot(x*74+(y%2)*37,y*64)<175)+f'<circle cx="256" cy="256" r="150" fill="none" stroke="{C[a][1]}" stroke-width="5" stroke-dasharray="40 26"/>'+cube(256,256,1.0))
    F['phantom_backdoor']=(p,f'<g filter="url(#g)"><ellipse cx="256" cy="430" rx="110" ry="30" fill="{C[p][0]}" opacity=".35"/><path d="M168 430V120q0-40 40-40h96q40 0 40 40v310z" fill="{C[p][2]}" fill-opacity=".55" stroke="{C[p][0]}" stroke-width="12"/></g><path d="M196 430V136q0-26 24-26h72q24 0 24 26v294z" fill="{D[p][1]}" opacity=".25"/><path d="M196 200h120M196 270h120M196 340h120" stroke="{D[p][1]}" stroke-width="4" opacity=".6"/><circle cx="296" cy="276" r="10" fill="#fff"/>'+sq(p,[(130,110,22,.9),(364,150,18,.8),(376,330,24,.8),(120,340,18,.7),(350,70,14,.7)]))
    F['phantom_blade']=(p,f'<g filter="url(#g)"><path d="M60 256L300 176 468 256 300 336z" fill="url(#dt)" stroke="{C[p][1]}" stroke-width="9"/></g><path d="M140 256L300 214 420 256 300 298z" fill="#fff" opacity=".85"/>')
    F['breaker_charge']=(b,f'<g filter="url(#g)"><path d="M40 150Q240 170 330 96L486 256 330 416Q240 342 40 362 170 256 40 150z" fill="url(#dt)" stroke="{C[b][1]}" stroke-width="9"/></g><path d="M330 150L430 256 330 362 356 256z" fill="#fff" opacity=".85"/><path d="M70 200h150M50 256h190M70 312h150" stroke="{C[b][1]}" stroke-width="8" opacity=".7" stroke-linecap="round"/>')
    F['breaker_door']=(b,f'<g filter="url(#g)"><path d="M196 60h120v392H196z" fill="url(#dt)" stroke="{C[b][0]}" stroke-width="12"/></g><path d="M196 60h120v392H196z" fill="url(#gr)"/><path d="M214 80h84v104h-84zM214 204h84v104h-84zM214 328h84v104h-84z" fill="#2a1a10" fill-opacity=".55" stroke="{C[b][1]}" stroke-width="5"/><path d="M228 160l56-60M228 284l56-60M228 408l56-60" stroke="{C[b][0]}" stroke-width="12"/>')
    F['breaker_crack']=(b,f'<g filter="url(#g)"><path d="M256 256L150 210 96 236 40 190M256 256L214 150 246 92 210 30M256 256L340 170 404 178 470 110M256 256L360 290 398 350 480 350M256 256L240 372 178 414 184 486M256 256L320 380 300 440" stroke="{C[b][0]}" stroke-width="17" fill="none" stroke-linejoin="round"/></g><path d="M256 256L150 210 96 236M256 256L214 150 246 92M256 256L340 170 404 178M256 256L360 290 398 350M256 256L240 372 178 414" stroke="#fff4dc" stroke-width="6" fill="none"/>')
    F['hunter_lock']=(h,f'<g filter="url(#g)" fill="none" stroke="{C[h][0]}" stroke-width="14"><circle cx="256" cy="256" r="150" stroke-dasharray="150 86" stroke-dashoffset="-43"/><path d="M256 40v90M256 382v90M40 256h90M382 256h90"/></g><circle cx="256" cy="256" r="100" fill="none" stroke="{C[h][1]}" stroke-width="5" stroke-dasharray="14 12"/><path d="M256 236v40M236 256h40" stroke="#fff" stroke-width="8"/>')
    F['hunter_mark']=(h,f'<g filter="url(#g)"><path d="M256 130L382 256 256 382 130 256z" fill="{C[h][2]}" fill-opacity=".5" stroke="{C[h][0]}" stroke-width="18"/></g><path d="M206 232h100M206 262h70M206 292h86" stroke="#fff" stroke-width="13" stroke-linecap="round"/>')
    for n,(k,x) in F.items():save(f'Fx/{n}.png',x,base(k)+glow('g',9),512,512)
# ---------------- 技能圖示（線條 L、填色 F）----------------
L='fill="none" stroke="#fff" stroke-width="11" stroke-linecap="round" stroke-linejoin="round"';F='fill="#fff"'
P=lambda d:f'<path d="{d}" {L}/>';Q=lambda d:f'<path d="{d}" {F}/>';O=lambda x,y,r:f'<circle cx="{x}" cy="{y}" r="{r}" {L}/>';o=lambda x,y,r:f'<circle cx="{x}" cy="{y}" r="{r}" {F}/>'
plus=lambda x,y,r:P(f'M{x-r} {y}h{2*r}M{x} {y-r}v{2*r}')
box=lambda x,y,k:f'<g transform="translate({x} {y}) scale({k})">'+P('M-40-22L0-42 40-22V22L0 44-40 22zM-40-22L0-4 40-22M0-4V44')+'</g>'
shield='M128 62l56 20v40c0 38-24 62-56 76-32-14-56-38-56-76V82z';heart='M128 194C78 160 64 130 68 106 74 78 108 74 128 104 148 74 182 78 188 106 192 130 178 160 128 194z'
boot='M92 66h44v64l50 26q14 8 12 28H92z';foot='M96 60l44 10-8 66 56 24q12 8 8 22l-96-2-14-24z'
bul=lambda x,y,k=1,r=-90:f'<g transform="translate({x} {y}) rotate({r}) scale({k})"><path d="M-34-14h36c20 0 32 8 32 14s-12 14-32 14h-36z" {F}/><path d="M-22-14v28" stroke="#0a1228" stroke-width="6"/></g>'
knife='M72 184l16-16M84 156l16 16M96 160L176 76q12-6 14 6 2 14-6 22l-76 68z'
sword='M66 190l22-22M76 152l28 28M92 160L176 72l18-6-6 18-84 88z'
clock=O(128,132,56)+P('M128 104v30l20 12M112 58h32')
ICON={
'agent_gun':bul(128,128,1.7,0)+P('M50 100h34M40 128h34M50 156h34'),'agent_melee':box(152,108,1.05)+P('M60 196l44-44'),
'agent_override':f'<polygon points="{hexa(128,128,78)}" {L}/>'+box(128,128,.72),
'agent_pulse':o(128,128,14)+O(128,128,40)+O(128,128,70),'agent_pulse2':o(128,128,14)+O(128,128,42)+f'<circle cx="128" cy="128" r="72" {L} stroke-dasharray="26 20"/>',
'agent_shield':P(shield)+Q('M136 88l-34 48h22l-6 36 36-50h-22z'),'agent_shield2':P(shield)+plus(128,128,26),
'agent_overload':Q('M142 52L78 142h42l-12 64 70-96h-44z'),'agent_overload2':Q('M120 62L70 134h34l-8 52 56-78h-36z')+P('M168 96l20-20 20 20M168 140l20-20 20 20'),
'agent_armor':P('M84 72l26 12q18 10 36 0l26-12 24 30-20 24v64H80v-64l-20-24z')+plus(128,142,18),'agent_backup':P('M72 96h104v72H72zM184 118v28')+Q('M134 102l-26 34h18l-6 26 28-36h-18z'),
'agent_power':Q('M128 54l58 64h-34v34h-48v-34H70z')+P('M104 172h48M104 198h48'),'agent_sync':box(98,142,.72)+box(158,114,.72),
'agent_magnet':P('M80 78v52a48 48 0 0096 0V78h-30v52a18 18 0 01-36 0V78z')+P('M80 102h30M146 102h30'),'agent_harvest':P('M184 128a56 56 0 11-18-42M168 58v30h-30')+Q('M128 102l24 26-24 26-24-26z'),
'agent_boost':box(118,140,.95)+P('M176 98V62M160 78l16-18 16 18'),'agent_rebuild':P('M60 176q68 34 136 0M78 152q50 22 100 0')+box(128,100,.78),
'phantom_gun':bul(140,100,1.25,0)+bul(116,156,1.25,0),'phantom_melee':P(foot)+P('M170 84q26 10 32 36M176 58q36 12 46 48'),
'phantom_backdoor':P('M88 194V78q0-18 18-18h44q18 0 18 18v116M70 194h116')+o(148,132,8)+P('M52 128h54M88 110l18 18-18 18'),
'phantom_blades':''.join(f'<g transform="rotate({a} 70 128)">'+Q('M92 118l80-10 28 20-28 20-80-10z')+'</g>' for a in(-26,0,26)),'phantom_chain':Q('M60 106l56-8 20 14-20 14-56-8z')+Q('M124 146l56-8 20 14-20 14-56-8z')+P('M98 142q8 14 22 14M150 122q8-14 22-18'),
'phantom_phase':f'<circle cx="128" cy="86" r="24" {L} stroke-dasharray="14 14"/><path d="M78 190q0-62 50-62t50 62" {L} stroke-dasharray="16 15"/>','phantom_phase2':O(128,92,20)+P('M90 178q0-46 38-46t38 46')+P('M52 128q0-40 28-64M204 128q0-40-28-64M52 128q0 40 24 62M204 128q0 40-24 62'),
'phantom_copy':P('M72 96h76v90H72z')+P('M108 96V68h76v90h-34'),'phantom_copy2':P('M64 112h62v74H64z')+P('M94 112V88h62v74h-28')+P('M124 88V64h62v74h-28'),
'phantom_leg':P(foot)+P('M54 104h26M46 132h26M54 160h26'),'phantom_slide':P('M58 178h140M66 152q54 6 72-46l50 30')+o(150,80,16),
'phantom_timing':clock,'phantom_streak':P('M74 92l28 36-28 36M112 92l28 36-28 36M150 92l28 36-28 36'),
'phantom_scan':O(118,118,46)+P('M152 152l38 38M98 118h40M118 98v40'),'phantom_decrypt':P('M80 118h96v72H80zM100 118V92q0-28 28-28 24 0 28 22')+o(128,150,10),
'phantom_combo':P('M66 88l28 30-28 30M104 78l38 40-38 40M150 66l48 52-48 52'),'phantom_return':P('M190 88H98a34 34 0 000 74h84')+P('M160 58l32 30-32 30')+o(196,162,9),
'breaker_gun':''.join(bul(100,128,1.05,a).replace('translate(100 128)',f'translate({70+90*math.cos(math.radians(a)):.0f} {128+90*math.sin(math.radians(a)):.0f})') for a in(-40,-14,14,40)),'breaker_melee':P(sword.replace('M92 160L176 72l18-6-6 18-84 88z','M84 152L166 60l32-6-6 34-92 80z')),
'breaker_open':P('M128 60h54v136h-54M60 128h80M112 98l30 30-30 30')+P('M182 60l18 12v112l-18 12'),
'breaker_quake':P('M128 58v66M104 102l24 26 24-26')+P('M58 170h40l12-16 18 32 18-32 12 16h40'),'breaker_crack':P('M52 108h152')+P('M128 108l-14 26 24 18-18 24 12 22M80 108l-8 22 14 16M176 108l8 24-14 18'),
'breaker_door':P('M80 60h96v136H80zM80 106h96M80 150h96')+P('M96 98l22-30M138 98l22-30'),'breaker_reflect':P('M150 60v136')+P('M60 92h68M60 92l22-20M60 92l22 20M200 160h-26')+o(80,160,10),
'breaker_repair':P('M88 88a34 34 0 0144 42l54 54-18 18-54-54a34 34 0 01-42-44l22 20 18-18z'),'breaker_overtime':clock+plus(188,76,16),
'breaker_vest':P('M86 66l20 12h44l20-12 18 34-12 20v72H80v-72l-12-20z')+P('M128 78v112M96 128h20M140 128h20'),'breaker_rage':P(heart)+Q('M136 96l-26 34h18l-8 34 32-42h-20z'),
'breaker_shotgun':P('M52 116h100v28H52z')+P('M152 110h44v40h-44M76 144l-10 34h24l8-34'),'breaker_close':P('M56 128h54M88 104l24 24-24 24M200 128h-54M168 104l-24 24 24 24'),
'breaker_heavy':P('M76 190h104l-16-82H92z')+O(128,84,20),'breaker_demolish':P(shield)+P('M134 70l-16 40 24 16-20 30 10 34'),
'breaker_reach':P(sword)+P('M176 128l24 0M188 116v24'),'breaker_heavyslash':P('M62 176q80-6 118-110M88 190q74-16 108-88')+Q('M176 58l26-10-4 28z'),
'hunter_gun':bul(136,128,1.5,0)+P('M128 60v22M128 174v22M60 128h16'),'hunter_melee':P(knife)+f'<g transform="translate(256 0) scale(-1 1)">{P(knife)}</g>',
'hunter_lock':O(128,128,50)+P('M128 54v36M128 166v36M54 128h36M166 128h36')+o(128,128,10),
'hunter_pierce':bul(92,128,1.05,0)+P('M140 72v28M140 156v28M146 128h56M180 106l24 22-24 22'),'hunter_pierce2':bul(76,128,.9,0)+P('M118 78v28M118 150v28M154 78v28M154 150v28M122 128h84M186 108l20 20-20 20'),
'hunter_spin':P('M184 128a56 56 0 11-24-46')+Q('M150 58l40 14-26 32z')+Q('M116 118l24-14 4 26-20 16z'),'hunter_bleed':P('M128 58q44 56 44 88a44 44 0 01-88 0q0-32 44-88z')+P('M108 148q4 18 20 20'),
'hunter_trace':P('M80 60h70l28 28v106H80z')+P('M100 110h56M100 136h56M100 162h34'),'hunter_clear':P('M80 60h96v134H80z')+P('M102 128l18 20 36-42'),
'hunter_scope':P('M56 108h92v40H56zM148 98h44v60h-44')+P('M80 148v26M116 148v26'),'hunter_far':P('M56 188L190 74M150 70l42 2-2 42')+o(56,188,10)+P('M96 128l18 20'),
'hunter_breath':P('M56 104h86a20 20 0 10-20-22M56 132h118a22 22 0 11-22 24M56 160h60'),'hunter_still':O(128,82,20)+P('M128 104v50M96 124h64M104 194l24-40 24 40M60 194h136'),
'hunter_reconnect':P('M92 92L74 110a32 32 0 0046 46l12-12M164 164l18-18a32 32 0 00-46-46l-12 12M104 60v18M62 96h18M152 196v-18M194 160h-18'),'hunter_restore':P('M184 128a56 56 0 11-18-42M168 58v30h-30')+plus(128,128,20),
'hunter_whet':P(knife)+Q('M184 128l8 18 18 8-18 8-8 18-8-18-18-8 18-8z'),'hunter_execute':O(128,110,46)+P('M108 156v28h40v-28')+o(110,110,10)+o(146,110,10)+P('M66 66l124 124'),
}
ADV={'agent_pulse2','agent_shield2','agent_overload2','agent_backup','agent_sync','agent_harvest','agent_rebuild','phantom_chain','phantom_phase2','phantom_copy2','phantom_slide','phantom_streak','phantom_decrypt','phantom_return','breaker_crack','breaker_reflect','breaker_overtime','breaker_rage','breaker_close','breaker_demolish','breaker_heavyslash','hunter_pierce2','hunter_bleed','hunter_clear','hunter_far','hunter_still','hunter_restore','hunter_execute'}
def icons():
    hx=lambda r:' '.join(f'{128+r*math.sin(math.radians(60*k)):.1f},{128-r*math.cos(math.radians(60*k)):.1f}' for k in range(6))
    for n,b in ICON.items():
        h=n.split('_')[0];c=C[h];special=n in('agent_override','phantom_backdoor','breaker_open','hunter_lock')
        d=lg('p',(0,c[2],1),(1,'#0a1228'))+glow('g',6)+lg('q',(0,c[0],.75),(1,c[2],.9));t=b.replace('#0a1228','@').replace('#fff',c[0]).replace('@','#0a1228')
        fr=f'<polygon points="{hx(121)}" fill="#070b18"/><polygon points="{hx(113)}" fill="url(#{"q" if special else "p"})" stroke="{"#fff" if special else c[0]}" stroke-width="{8 if special else 7}"/>'+(f'<polygon points="{hx(100)}" fill="none" stroke="{c[0]}" stroke-width="2.4" opacity=".6"/>')
        if n in ADV:fr+=''.join(f'<path d="M{128+x-9} 213l9-8 9 8" fill="none" stroke="{c[1]}" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/>' for x in(-14,14))
        save(f'SkillIcons/{n}.png',fr+f'<g transform="translate(128 {122 if n in ADV else 128}) scale(.8) translate(-128 -128)"><g filter="url(#g)" opacity=".7">{t}</g>{b}</g>',d)
def main():
    for h in C:
        save(f'Characters/{h}/gun.png',W(GUN[h]),base(h));save(f'Characters/{h}/melee.png',W(MELEE[h]),base(h))
    for n,(h,d,b) in BUL.items():
        c=C[h];save(f'Characters/{h}/{n.split("_")[1]}.png',f'<path d="{d}" fill="url(#t)" filter="url(#g)"/>{b}',lg('t',(0,c[2],0),(.55,c[0],.8),(1,c[0]),v=False)+glow('g',8),256,128)
    fx();icons()
if __name__=='__main__':main()
