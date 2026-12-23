"""補齊 SRS §4.4 的 24 種怪物：特化、菁英與關卡 3–5（分層＋動畫影格）。畫法與 gen3.py 相同。"""
src3=open('gen3.py').read()
exec(src3[:src3.index("# ================= 玩家")])
def _block(start,end):
    i=src3.index(start);return src3[i:src3.index(end,i)]
BPX=640
exec(_block('cracks=lambda','NC='));exec(_block('def boss(',"boss('neuron_core'"));exec(_block('spark=lambda','put('))
hl=lambda d,w=5,o=.8,c='#fff':f'<path d="{d}" stroke="{c}" stroke-width="{w}" stroke-linecap="round" fill="none" opacity="{o}"/>'
P=lambda d,f,w=5,x='':f'<path d="{d}" fill="{f}" {S(w)} {x}/>'
R_=lambda b:f'<g filter="url(#r)" stroke-linejoin="round">{b}</g>'
F_=lambda b,g='g':f'<g filter="url(#{g})">{b}</g>'
L_=lambda d,c,w=4,x='':f'<path d="{d}" stroke="{c}" stroke-width="{w}" fill="none" {x}/>'
mirror=lambda b:b+f'<g transform="translate(256 0) scale(-1 1)">{b}</g>'
def fitted(k,n,sub,size,px,defs,body,face,charge):
    w=lambda b:f'<g transform="translate({size/2*(1-k):.2f} {size/2*(1-k):.2f}) scale({k})">{b}</g>'
    character(n,sub,size,px,defs,lambda p,a:w(body(p,a)),w(face),w(charge))
# ================= 1 釣魚包（特化）：信封＋釣鉤＋螃蟹腳 =================
D=lg('b',(0,'#f2fbff'),(.5,'#a9d6f2'),(1,'#3f7ba8'))+lg('f',(0,'#ffffff'),(1,'#79b7de'))+lg('s',(0,'#ff8a8a'),(1,'#c01f3f'))+lg('m',(0,'#b9c6e6'),(1,'#46527c'))+rim('r','#45d0ff')+glow('g',4)+glow('g2',8)
def phishing(p,a):
    b=-abs(sn(p))*4*a;sw=sn(p,.2)*7*a
    def lg_(s,o,x):
        u=max(0,sn(p+o))*10*a;return f'<path d="M{128+s*x} 188l{s*22} {14-u:.1f} {s*4} {26+u*.4:.1f}" fill="none" {S(13)}/><path d="M{128+s*x} 188l{s*22} {14-u:.1f} {s*4} {26+u*.4:.1f}" fill="none" stroke="url(#m)" stroke-width="6"/>'
    legs=''.join(lg_(s,o,x) for s,o,x in((-1,0,44),(1,.5,44),(-1,.5,20),(1,0,20),(-1,.25,62),(1,.75,62)))
    rod=f'<path d="M128 92C128 40 150 20 {178+sw:.1f} 24" fill="none" {S(12)}/><path d="M128 92C128 40 150 20 {178+sw:.1f} 24" fill="none" stroke="url(#m)" stroke-width="5"/><path d="M{178+sw:.1f} 24V46" stroke="#e8f6ff" stroke-width="3"/><path d="M{178+sw:.1f} 44v14q0 14-13 14-11 0-11-11l7 5" fill="none" {S(9)}/><path d="M{178+sw:.1f} 44v14q0 14-13 14-11 0-11-11l7 5" fill="none" stroke="#f4f8ff" stroke-width="4"/>'+F_(f'<circle cx="{178+sw:.1f}" cy="44" r="8" fill="#ffe14a"/>')
    body=P('M40 92h176q8 0 8 8v90q0 10-10 10H42q-10 0-10-10v-90q0-8 8-8z','url(#b)',6)+P('M36 96l92 70 92-70-6-6H42z','url(#f)',5)+L_('M36 196l62-54M220 196l-62-54','#3f7ba8',4)+P('M104 136a24 24 0 1 0 48 0 24 24 0 1 0-48 0z','url(#s)',5)+L_('M140 136a12 12 0 1 1-4-9v12q1 8 8 6 5-3 4-12','#fff',4.5)+hl('M52 104l20 15')+f'<rect x="50" y="176" width="40" height="10" rx="3" fill="#5f9cc4"/><rect x="166" y="176" width="40" height="10" rx="3" fill="#5f9cc4"/>'
    return R_(legs+G(0,b,sn(p)*2*a,rod+body))
eyes=lambda c,k:F_(f'<circle cx="76" cy="132" r="{12*k:.0f}" fill="{c}"/><circle cx="180" cy="132" r="{12*k:.0f}" fill="{c}"/>')+f'<circle cx="78" cy="134" r="5" fill="{K}"/><circle cx="178" cy="134" r="5" fill="{K}"/>'
fitted(0.96,'phishing_packet','Enemies',256,256,D,phishing,eyes('#eaffff',1)+L_('M108 182q20 10 40 0','#0a0f22',5),eyes('#ff5a6a',1.25)+f'<path d="M92 174h72l-9 22h-54z" fill="{K}"/><path d="M96 175l8 12 8-12 8 12 8-12 8 12 8-12 8 12 8-12z" fill="#fff"/>')
# ================= 2 過擬合幻影（菁英）：刀臂幽靈，身上是穿過每個點的曲線 =================
D=lg('b',(0,'#ffffff'),(.4,'#c9cdea'),(1,'#4a4477'))+lg('b2',(0,'#8f88c4'),(1,'#2a2350'))+lg('bl',(0,'#ffd0e4'),(.5,'#ff4d8d'),(1,'#8c1048'))+rim('r','#ff4d8d')+glow('g',4)+glow('g2',8)
def phantom(p,a):
    f=sn(p)*a;b=sn(p)*4*a
    arm=lambda s,o:f'<g transform="translate(128 0) scale({s} 1) rotate({(8+sn(p,o)*9)*(.4+.6*a):.1f} 50 120)"><path d="M44 112q34-8 44 16l28 62-24-18-2 22-40-50z" fill="url(#bl)" {S(5)}/><path d="M66 126l34 46" stroke="#fff" stroke-width="4" opacity=".8"/></g>'
    hem=' '.join(f'{x},{y+sn(p,i*.2)*7*a:.1f}' for i,(x,y) in enumerate([(70,180),(62,222),(86,204),(100,240),(118,210),(134,244),(150,208),(170,236),(176,202),(194,220),(186,180)]))
    body=f'<polygon points="{hem} 186,170 70,170" fill="url(#b2)" {S(5)}/>'+P('M128 92q52 6 62 92-30 22-62 22t-62-22q10-86 62-92z','url(#b)')+P('M128 92q52 6 62 92-30 22-62 22 30-40 30-70 0-26-30-44z','#2a2350',0,'opacity=".35"')
    pts=[(84,178),(96,140),(108,184),(120,132),(134,176),(146,138),(160,182),(172,150)]
    curve=F_(L_('M'+'L'.join(f'{x} {y}' for x,y in pts),'#ff2f7a',5,'stroke-linejoin="round"'))+''.join(f'<circle cx="{x}" cy="{y}" r="5.5" fill="#fff" stroke="#8c1048" stroke-width="2.5"/>' for x,y in pts)
    head=P('M128 14l22 26q32 14 30 56-6 32-52 36-46-4-52-36-2-42 30-56z','url(#b)',6)+P('M128 14l22 26q32 14 30 56-6 32-52 36 26-20 28-50 0-40-28-68z','#2a2350',0,'opacity=".35"')+P('M82 70l46 18 46-18v34l-24 18h-44l-24-18z',K,3)+hl('M92 58q8-12 20-16')+L_('M128 24v34','#8f88c4',5)
    return R_(G(0,b,f*2,arm(1,0)+arm(-1,.3)+body)+G(0,b-1,f*1.5,curve+head,128,130))
slash=lambda c,k:F_(f'<path d="M90 {84-4*k:.0f}l30 {12+4*k:.0f}-6 10-22-6z M166 {84-4*k:.0f}l-30 {12+4*k:.0f} 6 10 22-6z" fill="{c}"/>')
fitted(0.93,'overfit_phantom','Enemies',256,256,D,phantom,slash('#ff7ab0',1),slash('#fff36a',2.2)+F_(L_('M108 114h40','#fff36a',4)))
# ================= 3 防火牆穿透者（特化）：磚牆重甲 =================
D=lg('b',(0,'#ff9a52'),(.5,'#c9481c'),(1,'#5c170c'))+lg('s',(0,'#8793bd'),(1,'#2a3154'))+lg('h',(0,'#dfe6f8'),(.5,'#8996bf'),(1,'#353e66'))+lg('fl',(0,'#fff3a0'),(.5,'#ffa52a'),(1,'#f0441c'))+rim('r','#ff7a2a')+glow('g',4)+glow('g2',8)
def firewall(p,a):
    b=-abs(sn(p))*4*a;f=sn(p)*a
    leg_=lambda x,o:f'<g transform="translate({math.cos(TAU*(p+o))*4*a:.1f} {-max(0,sn(p+o))*8*a:.1f})">'+P(f'M{x-15} 190h30v18h-30z','#353e66')+P(f'M{x-19} 206h38l4 22h-46z','url(#s)')+L_(f'M{x-17} 218h36','#ffa52a',4)+'</g>'
    brick=''.join(f'<rect x="{x}" y="{y}" width="30" height="15" rx="2" fill="{c}" stroke="{K}" stroke-width="3"/>' for r,y in enumerate((112,128,144,160,176)) for x,c in zip(range(66-(r%2)*15,190,31),('#e0622c','#c9481c','#f07a3a','#b03c18','#d8562a')) if 50<x<176)
    torso=f'<clipPath id="t"><path d="M64 110h128l8 70-22 18H78l-22-18z"/></clipPath>'+P('M64 110h128l8 70-22 18H78l-22-18z','#5c170c',6)+f'<g clip-path="url(#t)">{brick}</g>'+P('M64 110h128l8 70-22 18H78l-22-18z','none',6)+P('M104 138h48l6 30-30 18-30-18z','url(#s)',4)+F_('<path d="M128 146q14 10 10 24-4 8-10 8t-10-8q-2-10 6-14 4-4 4-10z" fill="url(#fl)"/>')
    sh=lambda s,o:f'<g transform="translate(128 {sn(p,o)*4*a:.1f}) scale({s} 1)">'+P('M58 104q44-18 60 18l4 40-26 18-30-14z','url(#b)')+L_('M70 118l42 8M68 136l46 6M72 152l36 8M92 112l-4 22M100 140l-6 22','#5c170c',3.5)+P('M74 168h38l4 22q-20 12-42 0z','url(#s)',4)+hl('M74 108q18-6 30 4',4)+'</g>'
    flame=F_(f'<path d="M92 46q-4-24 10-34 0 14 12 18 0-18 14-26 2 18 14 24 10-6 8-18 18 14 14 36z" fill="url(#fl)" transform="rotate({f*3:.1f} 128 46)"/>')
    head=flame+P('M82 60q0-22 46-22t46 22v38l-18 20h-56l-18-20z','url(#h)',6)+P('M128 38q46 0 46 22v38l-18 20h-28z','#353e66',0,'opacity=".4"')+P('M90 70h76l-6 24H96z',K,3)+L_('M108 106h40M114 112h28','#353e66',4)+hl('M94 52q10-6 20-7',5)+P('M120 40h16v18h-16z','#c9481c',3)
    return R_(leg_(102,0)+leg_(154,.5)+G(0,b,f*1.4,sh(1,0)+sh(-1,.3)+torso+G(0,0,f,head,128,120)))
vis=lambda c,k:F_(f'<path d="M98 {80-2*k:.0f}h60l-3 {8+3*k:.0f}h-54z" fill="{c}"/>')+f'<path d="M104 82h14" stroke="#fff" stroke-width="3"/>'
fitted(0.92,'firewall_stalker','Enemies',256,256,D,firewall,vis('#4fd8ff',1),vis('#ff3b2a',1.6)+F_('<path d="M128 146q14 10 10 24-4 8-10 8t-10-8q-2-10 6-14 4-4 4-10z" fill="#fff"/>','g2'))
# 能量盾（由 FrontShield 旋轉；圖的右方是正面）
put('shield_front','Combat',256,256,lg('s',(0,'#ff8a3a'),(1,'#ffe28a'),v=False)+glow('g',5),F_('<path d="M120 22Q226 60 226 128T120 234L132 200Q190 168 190 128T132 56z" fill="url(#s)" opacity=".5"/><path d="M120 22Q226 60 226 128T120 234" fill="none" stroke="#fff0b8" stroke-width="8"/><path d="M132 56Q190 88 190 128T132 200" fill="none" stroke="#ff8a3a" stroke-width="4"/>')+''.join(f'<polygon points="{poly(208-abs(k)*abs(k)*7,128+k*38,15,6,0)}" fill="none" stroke="#fff6d8" stroke-width="3" opacity=".8"/>' for k in(-2,-1,0,1,2)))
put('shield_ring','Combat',512,512,rg('h',(0,'#6bf0ff',0),(.78,'#6bf0ff',.04),(.93,'#8a7bff',.35),(1,'#6bf0ff',.1))+glow('g',6),'<circle cx="256" cy="256" r="236" fill="url(#h)"/>'+F_('<circle cx="256" cy="256" r="228" fill="none" stroke="#c8fbff" stroke-width="7"/>')+''.join(f'<polygon points="{poly(256+206*math.cos(math.radians(t)),256+206*math.sin(math.radians(t)),20,6,t)}" fill="none" stroke="#c9b8ff" stroke-width="3.5" opacity=".8"/>' for t in range(0,360,20)))
# ================= 4 無限迴圈死鎖（菁英）：∞ 身體＋鎖心＋鎖鏈 =================
D=lg('a',(0,'#9cc0ff'),(.5,'#3a66e0'),(1,'#14235f'))+lg('b',(0,'#d7dcf2'),(.5,'#8a93bd'),(1,'#363d66'))+lg('l',(0,'#ffe99a'),(.5,'#f0a81e'),(1,'#8a4c06'))+rim('r','#4f8cff')+glow('g',4)+glow('g2',9)
def deadlock(p,a):
    b=sn(p)*4*a;f=sn(p)*a
    loop='M128 120C96 76 26 74 26 124s70 50 102 4C160 78 230 74 230 124s-70 48-102 4z'
    beads=''.join(f'<circle cx="{128+math.sin(t)*94:.1f}" cy="{122+math.sin(t)*math.cos(t)*62:.1f}" r="7" fill="#e9f3ff"/>' for t in [TAU*(p*a/3+i/3) for i in range(3)])
    ch=lambda s,o:''.join(f'<g transform="translate({128+s*(58+k*9+sn(p,o+k*.1)*4*a):.1f} {176+k*17}) rotate({90+s*sn(p,o)*10*a+k*s*7:.1f})"><rect x="-13" y="-8" width="26" height="16" rx="8" fill="none" {S(11)}/><rect x="-13" y="-8" width="26" height="16" rx="8" fill="none" stroke="url(#b)" stroke-width="5"/></g>' for k in range(4))
    body=L_(loop,K,44)+L_(loop,'url(#a)',34)+L_(loop,'#bcd5ff',4,'opacity=".55" stroke-dasharray="20 14"')+F_(beads)
    lock=P('M98 118V92a30 30 0 0 1 60 0v26h-16V92a14 14 0 0 0-28 0v26z','url(#b)')+P('M78 112h100l10 12v62l-16 18H84l-16-18v-62z','url(#l)',6)+P('M128 112h50l10 12v62l-16 18h-44z','#6b3a04',0,'opacity=".3"')+L_('M84 122h88l6 8v50l-12 14H90l-12-14v-50z','#fff3c0',3.5,'opacity=".6"')+P('M92 138h72v40H92z',K,3)+hl('M86 128l10-8',5)
    return R_(ch(-1,0)+ch(1,.4)+G(0,b,f*2.5,body+lock,128,130))
DL=lambda c,d:F_(''.join(f'<path d="{q}" stroke="{c}" stroke-width="6" fill="none" stroke-linecap="square"/>' for q in d))
fitted(0.94,'deadlock_stalker','Enemies',256,256,D,deadlock,DL('#7fd0ff',('M102 148h14v12h-14z','M140 148h14v12h-14z','M116 171h24')),DL('#ff4a5a',('M100 146l18 8-18 8','M156 146l-18 8 18 8','M108 172h40'))+F_('<path d="M128 120C96 76 26 74 26 124s70 50 102 4C160 78 230 74 230 124s-70 48-102 4z" fill="none" stroke="#ff6a7a" stroke-width="4"/>','g2'))
# ================= 5 野蠻指標錯誤（近戰，自爆）：裂開的游標 =================
D=lg('b',(0,'#ff8a9a'),(.45,'#d81e48'),(1,'#4c0520'))+lg('w',(0,'#ffffff'),(1,'#c3c9e8'))+lg('m',(0,'#6a7398'),(1,'#22284a'))+rim('r','#ff3b5c')+glow('g',4)+glow('g2',9)
def nullptr(p,a):
    b=-abs(sn(p))*7*a;f=sn(p)*a;gl=(3+sn(p,.3)*4)*a
    lg_=lambda s,o:f'<path d="M{128+s*18} 186l{s*(14+sn(p+o)*8*a):.1f} 20 {s*10} 22" fill="none" {S(14)}/><path d="M{128+s*18} 186l{s*(14+sn(p+o)*8*a):.1f} 20 {s*10} 22" fill="none" stroke="url(#m)" stroke-width="7"/>'
    cur='M76 22l112 96-50 6 30 58-32 16-30-60-34 36z'
    ghost=lambda dx,c:f'<path transform="translate({dx:.1f} 0)" d="{cur}" fill="{c}" opacity=".45"/>'
    sp=lambda s:P(f'M{128+s*34} 148l{s*40} {-6+sn(p)*8*a*s:.1f}-{"" if s<0 else ""}{6 if s>0 else 6} 20-{22 if s>0 else -22} 10z','url(#b)',4)
    body=ghost(-9-gl,'#25e6ff')+ghost(9+gl,'#ffe14a')+P(cur,'url(#b)',7)+P('M188 118l-50 6 30 58-32 16-30-60z','#2a0212',0,'opacity=".35"')+hl('M86 44v70',6)+P('M120 66l-16 24 18 8-14 26',"none",5)+L_('M120 66l-16 24 18 8-14 26','#ffd0da',2.5)+f'<rect x="{150+gl:.0f}" y="60" width="26" height="8" fill="#ff5a74"/><rect x="{178-gl:.0f}" y="76" width="14" height="6" fill="#25e6ff"/><rect x="{40-gl:.0f}" y="120" width="22" height="8" fill="#ff5a74"/><rect x="{56+gl:.0f}" y="138" width="12" height="6" fill="#ffe14a"/>'
    return R_(lg_(-1,0)+lg_(1,.5)+G(0,b,f*4,body,128,200))
ne=lambda c,k:F_(f'<circle cx="104" cy="112" r="{11*k:.0f}" fill="{c}"/><circle cx="140" cy="106" r="{11*k:.0f}" fill="{c}"/>')+f'<path d="M98 108l12 8M134 102l12 8" stroke="{K}" stroke-width="4"/>'
character('null_pointer','Enemies',256,256,D,nullptr,ne('#fff',1)+L_('M108 136l10-5 8 6 10-7',K,5),ne('#fff36a',1.35)+f'<circle cx="124" cy="140" r="11" fill="{K}"/>'+F_('<circle cx="124" cy="140" r="5" fill="#fff36a"/>','g2'))
# ================= 6 雜湊干擾器（遠程，雙生彈）：雙頭 # 幽靈 =================
D=lg('b',(0,'#c2c4ff'),(.5,'#6a5cf0'),(1,'#20166e'))+lg('b2',(0,'#8dfcff'),(.5,'#2aa8e0'),(1,'#0f3a78'))+rim('r','#7a7bff')+glow('g',4)+glow('g2',9)
def hashs(p,a):
    f=sn(p)*a;b=sn(p)*4*a;sp=(1+sn(p,.25))*3*a
    tail=lambda x,g,o:f'<path d="M{x-34} 150q34 12 68 0l-4 {50+sn(p,o)*6*a:.1f}-14-16-12 {32+sn(p,o+.2)*6*a:.1f}-14-30-14 {18+sn(p,o+.4)*5*a:.1f}z" fill="url(#{g})" {S(5)}/>'
    def hd(x,g,s):
        h=f'M{x-22} 42h17v22h14V42h17v22h20v18h-20v16h20v18h-20v22h-17v-22h-14v22h-17v-22h-20V98h20V82h-20V64h20z'
        return f'<g transform="rotate({s*(5+f*2):.1f} {x} 150)">'+tail(x,g,.1+s*.2)+P(h,f'url(#{g})',6)+f'<rect x="{x-7}" y="80" width="18" height="20" fill="{K}"/>'+hl(f'M{x-32} 72h12M{x-14} 50v10',4)+P(f'M{x-36} 118q38-14 76 0l-4 34q-34 14-68 0z',f'url(#{g})',5)+P(f'M{x-26} 122q28-8 56 0l-4 20q-24 8-48 0z',K,3)+'</g>'
    link=F_(L_(f'M100 {178+b:.0f}q28 22 56 0M96 60q32-24 64 0','#e6f0ff',4,'stroke-dasharray="8 6"'))
    return f'<g transform="translate(-2 4)">'+R_(G(-sp,b,0,hd(84,'b2',-1))+G(sp,-b,0,hd(168,'b',1)))+link+'</g>'
he=lambda c,k:'<g transform="translate(-2 4)">'+F_(''.join(f'<rect x="{x-5*k:.0f}" y="{128-3*k:.0f}" width="{10*k:.0f}" height="{6*k+2:.0f}" rx="2" fill="{q}"/>' for x,q in((72,c[0]),(96,c[0]),(158,c[1]),(182,c[1]))))+'</g>'
fitted(0.96,'hash_specter','Enemies',256,256,D,hashs,he(('#8dfcff','#e0c8ff'),1),he(('#fff','#fff'),1.7)+F_('<circle cx="126" cy="96" r="12" fill="#fff"/><circle cx="126" cy="96" r="20" fill="none" stroke="#b6a8ff" stroke-width="4"/>','g2'))
# ================= 7 位址轉換幽靈（特化，分身換位）：路由器帽＋面具 =================
D=lg('b',(0,'#eafff6'),(.45,'#7ee8c0'),(1,'#166a5a'))+lg('h',(0,'#58618c'),(1,'#1c2140'))+lg('mk',(0,'#ffffff'),(1,'#cfd8ec'))+rim('r','#3dffb0')+glow('g',4)+glow('g2',8)
def nat(p,a):
    f=sn(p)*a;b=sn(p)*5*a
    hem=' '.join(f'{x},{y+sn(p,i*.18)*8*a:.1f}' for i,(x,y) in enumerate([(62,180),(52,226),(80,206),(96,240),(116,212),(132,244),(150,212),(170,238),(182,206),(204,226),(194,180)]))
    body=f'<path d="M128 66c50 0 66 40 66 114H62C62 106 78 66 128 66z" fill="url(#b)" {S(6)}/><polygon points="{hem}" fill="url(#b)" {S(5)}/><path d="M66 176h124v12H64z" fill="#7ee8c0"/>'+P('M128 66c50 0 66 40 66 114l-6 44-18-10z','#0a4a44',0,'opacity=".3"')
    tag=f'<g transform="rotate({-6+f*5:.1f} 128 176)">'+P('M86 168h84v26H86z','url(#mk)',4)+''.join(f'<rect x="{94+i*18}" y="176" width="{10}" height="10" fill="{c}"/>' for i,c in enumerate(('#166a5a','#ff5a8a','#166a5a','#3d8bff')))+'</g>'
    arm=lambda s,o:f'<g transform="translate(128 {sn(p,o)*6*a:.1f}) scale({s} 1)">'+P('M56 124q34 0 44 22-2 14-18 14-6-14-28-14z','url(#b)')+P('M78 {0}h32v30q-16 14-32 0z'.format(128),'url(#mk)' if s>0 else '#ffb8d0',4)+f'<circle cx="88" cy="140" r="3.5" fill="{K}"/><circle cx="101" cy="140" r="3.5" fill="{K}"/><path d="M88 150q6 4 13 0" stroke="{K}" stroke-width="3" fill="none"/></g>'
    hat=P('M58 62h140l12 22H46z','url(#h)',6)+L_('M74 62L60 20M128 62V14M182 62l14-42',K,10)+L_(f'M74 62L{60+f*4:.0f} 20M128 62L{128+f*3:.0f} 14M182 62l{14+f*4:.0f}-42','#8f9ac8',5)+F_(''.join(f'<circle cx="{x}" cy="73" r="4" fill="{c}"/>' for x,c in((84,'#3dffb0'),(102,'#3dffb0'),(120,'#ffd84a'),(138,'#3dffb0'))))+hl('M66 68h10',3)
    return R_(G(0,b,f*2,arm(1,.1)+arm(-1,.4)+body+tag+hat))
fitted(0.94,'nat_phantom','Enemies',256,256,D,nat,f'<ellipse cx="106" cy="118" rx="12" ry="16" fill="{K}"/><ellipse cx="150" cy="118" rx="12" ry="16" fill="{K}"/>'+F_('<circle cx="108" cy="115" r="5" fill="#b8ffe2"/><circle cx="152" cy="115" r="5" fill="#b8ffe2"/>')+L_('M118 148q10 6 20 0',K,5),f'<ellipse cx="106" cy="118" rx="16" ry="19" fill="{K}"/><ellipse cx="150" cy="118" rx="16" ry="19" fill="{K}"/>'+F_(L_('M98 112h16l-5-5M114 124H98l5 5M142 112h16l-5-5M158 124h-16l5 5','#ff6aa8',4)))
# ================= 8 Root 幽靈（菁英，逾時升級）：兜帽駭客＋# 皇冠 =================
D=lg('b',(0,'#3d4a3a'),(.5,'#1c2a22'),(1,'#080d0c'))+lg('e',(0,'#eaff9a'),(.5,'#a8e02a'),(1,'#3f6a08'))+lg('g_',(0,'#fff0a8'),(.5,'#ffc72e'),(1,'#9a5c04'))+lg('m',(0,'#8b97a8'),(1,'#2c3444'))+rim('r','#c8ff3d')+glow('g',4)+glow('g2',9)
def rootg(p,a):
    f=sn(p)*a;b=sn(p)*4*a
    hem=' '.join(f'{x},{y+sn(p,i*.16)*7*a:.1f}' for i,(x,y) in enumerate([(56,184),(50,232),(76,212),(94,242),(112,214),(128,246),(146,214),(164,242),(182,212),(206,232),(200,184)]))
    body=f'<polygon points="{hem}" fill="url(#b)" {S(5)}/>'+P('M128 110q60 6 74 78-34 20-74 20t-74-20q14-72 74-78z','url(#b)',6)+''.join(L_(q,'#7fb81e',3,'opacity=".8"') for q in('M74 160v30M88 150v44','M182 160v30M168 150v44'))
    kb=P('M72 176h112l10 22H62z','url(#m)',5)+''.join(f'<rect x="{80+i*13-r*2}" y="{181+r*8}" width="9" height="5" rx="1" fill="#c8ff3d" opacity="{.5+.5*((i*3+r+int(p*6))%3==0)}"/>' for i in range(8) for r in range(2))
    hand=lambda s,o:f'<g transform="translate(128 {sn(p,o)*6*a:.1f}) scale({s} 1)">'+P('M60 164q18-8 24 8l-8 14-18-2z','url(#e)',4)+'</g>'
    hood=P('M128 30q62 18 64 86-12 34-64 38-52-4-64-38 2-68 64-86z','url(#b)',6)+P('M128 54q40 12 42 58-8 28-42 32-34-4-42-32 2-46 42-58z','#040705',4)+hl('M78 92q8-28 30-42',5,.35)+L_('M70 124q4 12 14 18M186 124q-4 12-14 18','#a8e02a',4)
    crown=G(0,0,f*2,P('M84 44l-8-32 26 16 26-24 26 24 26-16-8 32z','url(#g_)',5)+L_('M88 38h80','#fff6cf',4)+''.join(f'<circle cx="{x}" cy="{y}" r="5" fill="#ff5a6a" {S(2)}/>' for x,y in((76,12),(128,4),(180,12))),128,44)
    return f'<g transform="translate(0 2)">'+R_(G(0,b,f*1.5,body+G(0,f*1.2,0,hood+crown)+kb+hand(1,0)+hand(-1,.5)))+'</g>'
fitted(0.92,'root_ghost','Enemies',256,256,D,rootg,'<g transform="translate(0 2)">'+F_('<path d="M108 88l-6 34M124 88l-6 34M98 98h30M96 112h30" stroke="#c8ff3d" stroke-width="5" fill="none"/><rect x="138" y="112" width="20" height="8" fill="#c8ff3d"/>')+'</g>','<g transform="translate(0 2)">'+F_('<path d="M96 92l26 12-26 8zM160 92l-26 12 26 8z" fill="#ff3b3b"/><path d="M100 128h56" stroke="#ff8a3b" stroke-width="6"/>','g2')+'</g>')
# ================= 9 零日突擊兵（近戰，隱形突刺）：沒有補丁的黑色忍者無人機 =================
D=lg('b',(0,'#4a5070'),(.5,'#1d2138'),(1,'#080a14'))+lg('bl',(0,'#fff'),(.4,'#ffb0a0'),(1,'#d81e1e'))+lg('w',(0,'#6a7398'),(1,'#191d33'))+rim('r','#ff2d2d')+glow('g',4)+glow('g2',9)
def zeroday(p,a):
    f=sn(p)*a;b=sn(p)*3*a;fl=sn(p*2)*8*a
    wing=lambda s:f'<g transform="translate(128 0) scale({s} 1) rotate({fl*.5:.1f} 30 110)">'+P('M34 96l70-40-14 34 22-4-34 34 12 2-50 12z','url(#w)')+L_('M42 100l50-30M46 110l40-12','#ff5a5a',3)+'</g>'
    blade=lambda s,o:f'<g transform="translate(128 {sn(p,o)*5*a:.1f}) scale({s} 1)">'+P('M40 130l26 12-4 14-24-8z','url(#b)')+P('M58 146l18-8 22 66-30-34z','url(#bl)',4)+'</g>'
    body=P('M128 78l46 34-10 62-36 46-36-46-10-62z','url(#b)',6)+P('M128 78l46 34-10 62-36 46z','#000',0,'opacity=".3"')+F_(L_('M104 134l24 18 24-18M110 160l18 14 18-14','#ff3b3b',4.5))+L_('M128 176v36','#4a5070',5)
    jet=F_(f'<path d="M118 212l10 {26+fl:.0f} 10-{26+fl:.0f}z" fill="#ff8a5a"/>')
    head=P('M128 26l44 24 6 38-50 34-50-34 6-38z','url(#b)',6)+P('M128 26l-10 26 10 10 10-10z','url(#bl)',4)+hl('M90 56l24-14',5,.5)+P('M88 70l40 12 40-12-4 24-36 16-36-16z',K,3)
    return R_(G(0,b,f*2,wing(1)+wing(-1)+blade(1,0)+blade(-1,.5)+jet+body+G(0,f,0,head)))
zf=lambda c,k:F_(f'<ellipse cx="128" cy="92" rx="{11*k:.0f}" ry="{9*k:.0f}" fill="none" stroke="{c}" stroke-width="5"/><path d="M{128-7*k:.0f} {92+7*k:.0f}l{14*k:.0f}-{14*k:.0f}" stroke="{c}" stroke-width="4"/>')
fitted(.96,'zero_day','Enemies',256,256,D,zeroday,zf('#ff4a4a',1),zf('#fff',1.25)+F_('<path d="M88 72l40 12 40-12" stroke="#ff4a4a" stroke-width="5" fill="none"/>','g2'))
# ================= 10 對抗性擾動狙擊手（遠程）：被雜訊騙過的貓熊 =================
import random as _r
_r.seed(7);NOISE=[(_r.uniform(62,194),_r.uniform(36,134),_r.choice(('#ff5aa8','#4affd0','#ffe14a','#6a8bff')),_r.uniform(4,8)) for _ in range(34)]
D=lg('w',(0,'#ffffff'),(.6,'#dfe4f4'),(1,'#8d97b8'))+lg('k',(0,'#454b66'),(1,'#10121f'))+lg('gn',(0,'#c9d4f2'),(.5,'#6a78a8'),(1,'#242c4c'))+lg('n',(0,'#ff5aa8'),(.5,'#ffe14a'),(1,'#4affd0'),v=False)+rim('r','#ff9df0')+glow('g',4)+glow('g2',9)
def panda(p,a):
    b=-abs(sn(p))*4*a;f=sn(p)*a
    leg_=lambda x,o:f'<g transform="translate({math.cos(TAU*(p+o))*4*a:.1f} {-max(0,sn(p+o))*8*a:.1f})"><ellipse cx="{x}" cy="216" rx="24" ry="18" fill="url(#k)" {S(5)}/><ellipse cx="{x}" cy="221" rx="10" ry="7" fill="#6a7398"/></g>'
    body=P('M128 128q58 0 60 48-4 36-60 38-56-2-60-38 2-48 60-48z','url(#w)',6)+P('M70 160q-4-26 22-32l72 0q26 6 22 32-30-14-58-14t-58 14z','url(#k)',4)+P('M106 172h44l8 22-30 12-30-12z','url(#gn)',4)+F_(L_('M112 186h8l4-8 6 14 5-10 3 4h8','#4affd0',3))
    gun=f'<g transform="translate(0 {sn(p,.3)*3*a:.1f})">'+P('M58 150l60 12 12-4 92-10v14l-92 10-14 12-62-12z','url(#gn)')+P('M150 138h34v12l-34 4z','url(#k)',4)+F_('<rect x="212" y="147" width="14" height="15" fill="url(#n)"/>')+'</g>'
    ear=lambda x:f'<circle cx="{x}" cy="40" r="20" fill="url(#k)" {S(5)}/><circle cx="{x}" cy="42" r="9" fill="#6a7398"/>'
    head=ear(74)+ear(182)+P('M128 24q64 2 66 60-4 46-66 48-62-2-66-48 2-58 66-60z','url(#w)',6)+P('M128 24q64 2 66 60-4 46-66 48 34-18 34-54 0-34-34-54z','#545c7c',0,'opacity=".25"')+P('M76 74q18-20 38-2-2 28-24 32-18-4-14-30z M180 74q-18-20-38-2 2 28 24 32 18-4 14-30z','url(#k)',0)+P('M120 100h16l-8 9z',K,0)+L_('M128 108v6M116 118q6 4 12-4 6 8 12 4',K,4)+f'<g opacity=".9">'+''.join(f'<rect x="{x+f*2*((i%3)-1):.0f}" y="{y:.0f}" width="{w:.0f}" height="4" fill="{c}"/>' for i,(x,y,c,w) in enumerate(NOISE))+'</g>'
    hand=f'<circle cx="92" cy="{162+sn(p,.3)*3*a:.0f}" r="14" fill="url(#k)" {S(5)}/><circle cx="150" cy="{164+sn(p,.3)*3*a:.0f}" r="13" fill="url(#k)" {S(5)}/>'
    return R_(leg_(98,0)+leg_(158,.5)+G(0,b,0,body+G(0,f,f*1.5,head,128,130)+gun+hand))
pe=lambda c,k:F_(f'<circle cx="96" cy="84" r="{7*k:.0f}" fill="{c}"/><circle cx="160" cy="84" r="{7*k:.0f}" fill="{c}"/>')
character('adversarial_sniper','Enemies',256,256,D,panda,pe('#fff',1),pe('#4affd0',1.5)+F_('<circle cx="222" cy="154" r="13" fill="#fff"/><circle cx="222" cy="154" r="22" fill="none" stroke="url(#n)" stroke-width="5"/>','g2'))
# ================= 11 邏輯炸彈引爆者（特化，倒數）：定時晶體 =================
D=lg('c',(0,'#fff0a0'),(.4,'#ff9a2a'),(1,'#8a2408'))+lg('c2',(0,'#ffd27a'),(1,'#c9501a'))+lg('m',(0,'#8f9ac8'),(1,'#282e4c'))+rim('r','#ffb020')+glow('g',4)+glow('g2',10)
def bomb(p,a):
    b=sn(p)*4*a;f=sn(p)*a
    lg_=lambda s,x,o:f'<path d="M{128+s*x} 186l{s*20} {18-max(0,sn(p+o))*10*a:.1f} {s*2} 26" fill="none" {S(14)}/><path d="M{128+s*x} 186l{s*20} {18-max(0,sn(p+o))*10*a:.1f} {s*2} 26" fill="none" stroke="url(#m)" stroke-width="7"/>'
    shard=lambda x,y,h,r,g='c2':f'<g transform="rotate({r} {x} {y})">'+P(f'M{x} {y-h}l18 {h*.35:.0f}-4 {h*.65:.0f}h-28l-4-{h*.65:.0f}z',f'url(#{g})',5)+L_(f'M{x} {y-h+8}v{h-12:.0f}','#fff6cf',3,'opacity=".6"')+'</g>'
    cr=shard(82,170,86,-34)+shard(174,170,86,34)+shard(60,178,52,-58)+shard(196,178,52,58)+P('M128 22l46 48 8 74-30 44h-48l-30-44 8-74z','url(#c)',6)+P('M128 22l46 48 8 74-30 44h-24z','#5c1404',0,'opacity=".3"')+L_('M128 22l-12 56-34-8M116 78l12 66M128 22l20 60 26-12M148 82l-8 62','#fff0c0',3.5,'opacity=".6"')+hl('M100 64l16-22',6)
    base=P('M70 182h116l12 20-18 16H76l-18-16z','url(#m)',5)+''.join(f'<rect x="{78+i*17}" y="194" width="10" height="10" rx="2" fill="{c}"/>' for i,c in enumerate(('#ff4a3b','#ffd84a','#ff4a3b','#ffd84a','#ff4a3b','#ffd84a')))
    wire=L_(f'M86 186q-8-30 16-38M170 186q10-30-16-38',K,10)+L_('M86 186q-8-30 16-38','#4ad0ff',5)+L_('M170 186q10-30-16-38','#ff4a6a',5)
    return R_(lg_(-1,44,0)+lg_(1,44,.5)+lg_(-1,18,.5)+lg_(1,18,0)+G(0,b,f*2,cr+base+wire+P('M88 100h80v44H88z',K,5)))
dg=lambda t,c:F_(f'<text x="128" y="135" font-family="DejaVu Sans Mono,monospace" font-weight="bold" font-size="33" text-anchor="middle" fill="{c}">{t}</text>')
character('logic_bomb','Enemies',256,256,D,bomb,dg('0:05','#ffe14a'),dg('0:01','#ff3b2a')+F_('<rect x="86" y="98" width="84" height="48" fill="none" stroke="#ff3b2a" stroke-width="5"/>','g2'))
# ================= 12 APT 幽靈特工（菁英）：風衣、紳士帽、單眼追蹤器 =================
D=lg('b',(0,'#4c5f9e'),(.5,'#1f2a56'),(1,'#080c20'))+lg('h',(0,'#3a4a80'),(1,'#0e1430'))+lg('s',(0,'#e6ecff'),(1,'#8f9cc8'))+rg('e',(0,'#fff',1),(.3,'#b0c4ff',1),(.7,'#4a6bff',1),(1,'#141f6a',1))+rim('r','#5a7bff')+glow('g',4)+glow('g2',9)
def apt(p,a):
    f=sn(p)*a;b=sn(p)*3*a
    hem=' '.join(f'{x},{y+sn(p,i*.17)*8*a:.1f}' for i,(x,y) in enumerate([(62,180),(44,236),(74,216),(92,246),(112,216),(128,240),(144,216),(164,246),(182,216),(212,236),(194,180)]))
    coat=f'<polygon points="{hem}" fill="#141c40" {S(5)}/>'+P('M92 116h72l34 70q-30 18-70 18t-70-18z','url(#b)',6)+P('M128 116h36l34 70q-30 18-70 18z','#000',0,'opacity=".3"')+P('M92 116l36 44 36-44 10 22-30 10 8 14-24 20-24-20 8-14-30-10z','url(#h)',4)+P('M122 140h12l6 34-12 14-12-14z','#ff5a7a',3)+L_('M78 176q50 18 100 0','#6f86d8',4)
    arm=lambda s,o:f'<g transform="translate(128 {sn(p,o)*4*a:.1f}) scale({s} 1)">'+P('M34 122q30 0 40 34l8 30-24 8-26-40z','url(#b)')+P('M58 188l26-8 8 14-12 12-18-4z','url(#s)',4)+'</g>'
    case=f'<g transform="translate({sn(p,.1)*3*a:.1f} {sn(p,.1)*4*a:.1f})">'+P('M196 206h44v30h-44z','url(#h)',4)+L_('M208 206v-8h20v8','#6f86d8',4)+F_('<circle cx="218" cy="221" r="4" fill="#ff4a6a"/>')+'</g>'
    head=P('M88 74h80v30q-8 26-40 28-32-2-40-28z',K,5)+P('M40 72q88-26 176 0l-10 14q-78-20-156 0z','url(#h)',5)+P('M84 64q-2-40 18-44 26 10 52 0 20 4 18 44-44-12-88 0z','url(#h)',6)+P('M84 64q44-14 88 0l1-12q-45-12-90 0z','#ff5a7a',3)+hl('M98 30q-6 8-6 20',5,.5)
    return R_(G(0,b,f*1.5,arm(1,0)+arm(-1,.4)+case+coat+G(0,f,0,head)))
character('apt_stalker','Enemies',256,256,D,apt,F_('<circle cx="128" cy="100" r="17" fill="url(#e)"/>')+f'<circle cx="128" cy="100" r="7" fill="{K}"/><circle cx="134" cy="94" r="4" fill="#fff"/>',F_('<circle cx="128" cy="100" r="20" fill="#ff5a7a"/><circle cx="128" cy="100" r="10" fill="#fff"/><path d="M128 68v64M96 100h64" stroke="#ffb0c0" stroke-width="4"/>','g2'))
# ================= 13 自我複製蠕蟲（近戰，分裂）=================
D=lg('b',(0,'#f2ffb0'),(.45,'#9ee02a'),(1,'#2f6410'))+lg('b2',(0,'#c8f25a'),(1,'#417a14'))+lg('m',(0,'#ffffff'),(1,'#8d97b8'))+rim('r','#b6ff2e')+glow('g',4)+glow('g2',8)
def worm(p,a):
    seg=[(206,176,20),(184,200,25),(152,206,29),(118,194,32),(100,160,36)];o='';pts=[]
    for i,(x,y,r) in enumerate(seg):
        pts.append((x+math.cos(TAU*(p+i*.17))*3*a,y+sn(p,i*.17)*9*a,r))
    usb=lambda x,y:f'<g transform="translate({x:.1f} {y:.1f}) rotate({-38+sn(p)*10*a:.1f})">'+P('M6-11h24v22H6z','url(#m)',4)+f'<rect x="14" y="-6" width="10" height="4" fill="{K}"/><rect x="14" y="2" width="10" height="4" fill="{K}"/></g>'
    o+=usb(pts[0][0]+10,pts[0][1]-10)
    for i,(x,y,r) in enumerate(pts):
        o+=f'<path d="M{x-8:.1f} {y+r-6:.1f}l-5 14M{x+8:.1f} {y+r-6:.1f}l5 14" {S(8)}/><circle cx="{x:.1f}" cy="{y:.1f}" r="{r}" fill="url(#{"b2" if i%2 else "b"})" {S(5)}/><circle cx="{x-r*.3:.1f}" cy="{y-r*.35:.1f}" r="{r*.25:.1f}" fill="#fff" opacity=".6"/><text x="{x+r*.1:.1f}" y="{y+r*.55:.1f}" font-family="DejaVu Sans Mono" font-weight="bold" font-size="{r*.8:.0f}" fill="#2f6410" text-anchor="middle">{i%2}</text>'
    hx=sn(p,.8)*5*a;hy=sn(p,.85)*6*a
    head=P('M70 46l-18-26M122 44l16-28',"none",9)+L_('M70 46l-18-26M122 44l16-28','#9ee02a',4)+F_('<circle cx="51" cy="18" r="8" fill="#ff5ad0"/><circle cx="139" cy="14" r="8" fill="#ff5ad0"/>')+f'<circle cx="96" cy="90" r="56" fill="url(#b)" {S(6)}/>'+P('M96 34a56 56 0 0 1 0 112q26-24 26-56t-26-56z','#1d4408',0,'opacity=".25"')+hl('M58 72q8-20 26-26',6)+f'<ellipse cx="74" cy="84" rx="17" ry="20" fill="{K}"/><ellipse cx="118" cy="84" rx="17" ry="20" fill="{K}"/>'+P('M64 116q32 20 64 0-4 22-32 22t-32-22z',K,3)+'<path d="M72 120l7 9 7-7 10 10 10-10 7 7 7-9" fill="#fff"/>'
    return R_(o+G(hx,hy,hx*.6,head,96,90))
character('replicating_worm','Enemies',256,256,D,worm,F_('<circle cx="76" cy="86" r="8" fill="#ff5ad0"/><circle cx="116" cy="86" r="8" fill="#ff5ad0"/>')+'<circle cx="79" cy="82" r="3" fill="#fff"/><circle cx="119" cy="82" r="3" fill="#fff"/>',F_('<circle cx="75" cy="85" r="12" fill="#ffe14a"/><circle cx="117" cy="85" r="12" fill="#ffe14a"/>','g2')+f'<path d="M69 85h12M111 85h12M117 79v12M75 79v12" stroke="{K}" stroke-width="3.5"/>')
# ================= 14 自主防衛巡弋者（遠程，點名雷射）=================
D=lg('b',(0,'#ffffff'),(.45,'#b7c6e4'),(1,'#455478'))+lg('d',(0,'#4c5c88'),(1,'#161d38'))+rg('e',(0,'#fff',1),(.3,'#b8f4ff',1),(.7,'#18b8ff',1),(1,'#063a78',1))+lg('j',(0,'#bff4ff'),(1,'#18b8ff00'))+rim('r','#3dd8ff')+glow('g',4)+glow('g2',10)
def sentinel(p,a):
    f=sn(p)*a;b=sn(p)*5*a;fl=abs(sn(p*1,.1))*10*a
    wing=lambda s,o:f'<g transform="translate(128 {sn(p,o)*4*a:.1f}) scale({s} 1)">'+P('M58 92l54-26 10 22-8 62-22 20-34-24z','url(#b)')+P('M78 100l28-14 4 12-6 36-14 10-12-10z','url(#d)',4)+L_('M86 108l16-8M86 120l16-6M86 132l12-4','#3dd8ff',4)+F_(f'<path d="M80 168l10 {22+fl:.0f} 10-{26+fl:.0f}z" fill="#8ff0ff"/>')+'</g>'
    body=P('M96 48h64l26 30v58l-30 42h-56l-30-42V78z','url(#b)',6)+P('M128 48h32l26 30v58l-30 42h-28z','#1c2747',0,'opacity=".25"')+P('M106 178h44l-8 26h-28z','url(#d)',5)+F_(f'<path d="M116 204l12 {20+fl:.0f} 12-{20+fl:.0f}z" fill="#8ff0ff"/>')+P('M112 48l6-24h20l6 24z','url(#d)',5)+F_('<circle cx="128" cy="34" r="6" fill="#ff4a5a"/>')+f'<circle cx="128" cy="108" r="40" fill="url(#d)" {S(6)}/><circle cx="128" cy="108" r="31" fill="{K}"/>'+hl('M86 84l14-18',6)+L_('M100 158h56','#455478',5)
    return R_(G(0,b,f*2,wing(1,.1)+wing(-1,.4)+body))
fitted(.95,'sentinel','Enemies',256,256,D,sentinel,F_('<circle cx="128" cy="108" r="23" fill="url(#e)"/>')+'<circle cx="137" cy="99" r="6" fill="#fff"/><path d="M128 90v36M110 108h36" stroke="#063a78" stroke-width="3"/>',F_('<circle cx="128" cy="108" r="27" fill="#ff3b4a"/><circle cx="128" cy="108" r="14" fill="#fff"/><path d="M76 108h104" stroke="#ff9aa4" stroke-width="5"/>','g2'))
# ================= 15 核心垃圾回收器（特化，殘留危害區）=================
D=lg('b',(0,'#8fa88a'),(.5,'#4a6652'),(1,'#18261f'))+lg('y',(0,'#ffe37a'),(.5,'#f0a01e'),(1,'#8a4c06'))+lg('m',(0,'#a8b4c8'),(1,'#333d52'))+rim('r','#ff9a3d')+glow('g',4)+glow('g2',8)
def gcol(p,a):
    f=sn(p)*a;b=-abs(sn(p))*3*a
    tr=P('M54 200h148q16 0 16 16t-16 16H54q-16 0-16-16t16-16z','#22283c',6)+''.join(f'<circle cx="{62+i*33}" cy="216" r="10" fill="url(#m)" {S(4)}/><path d="M{62+i*33} 216l{9*math.cos(TAU*p*a+i):.1f} {9*math.sin(TAU*p*a+i):.1f}" stroke="{K}" stroke-width="3"/>' for i in range(5))
    junk=P('M78 74l10-30 24 4 2 26z','#6a8bff',4)+P('M120 76l-4-40 22-6 8 44z','#ff5a7a',4)+P('M146 76l10-30 22 10-6 22z','#dfe6f4',4)+f'<rect x="92" y="52" width="10" height="6" fill="#fff"/><text x="131" y="62" font-family="DejaVu Sans Mono" font-size="17" font-weight="bold" fill="#fff" text-anchor="middle">&lt;/&gt;</text>'
    body=P('M62 84h132l-10 116H72z','url(#b)',6)+P('M128 84h66l-10 116h-56z','#08120c',0,'opacity=".28"')+P('M54 70h148v20H54z','url(#y)',5)+f'<clipPath id="t"><path d="M54 70h148v20H54z"/></clipPath><g clip-path="url(#t)">'+''.join(f'<path d="M{x} 94l16-28h12l-16 28z" fill="{K}"/>' for x in range(44,210,32))+'</g>'+P('M84 106h88v36H84z',K,4)+P('M92 156h72l-6 30H98z','#0b100d',4)+''.join(f'<path d="M{98+i*13} 158l5 12 6-12z" fill="#ffc46a"/>' for i in range(5))
    arm=lambda s,o:f'<g transform="translate(128 0) scale({s} 1) rotate({sn(p,o)*9*a:.1f} 66 112)">'+L_('M66 112q36 2 36 40',K,17)+L_('M66 112q36 2 36 40','url(#m)',9)+P('M88 150h28l8 28-14-4-6-12-6 12-16 2z','url(#y)',4)+'</g>'
    return R_(tr+G(0,b,f*1.2,arm(1,0)+arm(-1,.4)+junk+body))
ge=lambda c,k:F_(f'<rect x="{104-9*k:.0f}" y="{124-9*k:.0f}" width="{18*k:.0f}" height="{18*k:.0f}" fill="{c}"/><rect x="{152-9*k:.0f}" y="{124-9*k:.0f}" width="{18*k:.0f}" height="{18*k:.0f}" fill="{c}"/>')
fitted(.94,'garbage_collector','Enemies',256,256,D,gcol,ge('#ffb84a',.8),ge('#ff4a2a',1.2)+F_('<path d="M98 160h60l-5 22h-50z" fill="#ff7a2a"/>','g2'))
# ================= Boss 3 拜占庭崩解體：三張互相矛盾的臉＋將軍節點環 =================
D=lg('s',(0,'#f0dcff'),(.45,'#9a5ae0'),(1,'#2c0f66'))+lg('s2',(0,'#7a4ad0'),(1,'#1c0a48'))+lg('gd',(0,'#fff2b0'),(.5,'#e8b12e'),(1,'#7a4606'))+rg('in',(0,'#4a1a8a',1),(.7,'#1c0a40',1),(1,'#0a0418',1))+rim('r','#c86bff',4,14)+glow('g',5)+glow('g2',11)
def helm(x,y,k,r,tone):
    return f'<g transform="translate({x:.1f} {y:.1f}) rotate({r:.1f}) scale({k})">'+P('M0-78q46 4 52 56l-8 60-44 34-44-34-8-60q6-52 52-56z',f'url(#{tone})',7)+P('M-10-118h20l8 50H-18z','url(#gd)',5)+P('M-18-104q-34-10-40 22 24-12 40 4zM18-104q34-10 40 22-24-12-40 4z','#ff5a9a',4)+P('M0-60q34 4 38 40l-6 44-32 26-32-26-6-44q4-36 38-40z','#0a0418',4)+L_('M0-60v34','#e8b12e',9)+L_('M-44-26q44-18 88 0','#fff2b0',5,'opacity=".7"')+'</g>'
def byz(p,m):
    w=sn(p)*m;nodes=[];o=''
    for k in range(7):
        t=math.radians(k*360/7-90)+p*TAU/7*m;nodes.append((320+252*math.cos(t),320+236*math.sin(t),k))
    for i,(x,y,k) in enumerate(nodes):
        for j in(2,3):
            x2,y2,_=nodes[(i+j)%7];o+=f'<path d="M{x:.0f} {y:.0f}L{x2:.0f} {y2:.0f}" stroke="{"#ff4a6a" if (i*j)%3==1 else "#b88aff"}" stroke-width="4" opacity=".75" stroke-dasharray="{"12 9" if (i*j)%3==1 else "0"}"/>'
    net=F_(o)
    nd=''.join(f'<g transform="translate({x:.1f} {y:.1f})"><polygon points="{poly(0,0,34,6,30)}" fill="url(#s2)" {S(6)}/><circle r="17" fill="{"#ff4a6a" if k in(2,5) else "#ffd84a"}" {S(4)}/><path d="{"M-7-7l14 14M7-7l-14 14" if k in(2,5) else "M-8 0l6 7 11-13"}" stroke="{K}" stroke-width="5" fill="none"/></g>' for x,y,k in nodes)
    core=f'<polygon points="{poly(320,320,172,6,0)}" fill="url(#s2)" {S(9)}/><polygon points="{poly(320,320,146,6,0)}" fill="url(#in)" stroke="#c86bff" stroke-width="5"/>'+''.join(f'<path d="M{320+150*math.cos(math.radians(t)):.0f} {320+150*math.sin(math.radians(t)):.0f}L{320+176*math.cos(math.radians(t)):.0f} {320+176*math.sin(math.radians(t)):.0f}" stroke="#e8b12e" stroke-width="12"/>' for t in range(0,360,60))
    sh=lambda s:f'<g transform="translate(320 {320+sn(p,.2 if s>0 else .6)*6*m:.1f}) scale({s} 1)">'+P('M118-70q80-20 96 40l-30 70-70 10z','url(#s)',7)+P('M130-50q50-12 66 20','none',0)+L_('M130-50q50-12 66 20M126-20q44-8 60 14','#f0dcff',5,'opacity=".7"')+P('M176 40l34 70-46-20-14-44z','url(#gd)',6)+'</g>'
    return net+R_(nd+sh(1)+sh(-1)+core+helm(212,318+w*5,.92,-16+w*3,'s2')+helm(428,318-w*5,.92,16-w*3,'s2')+helm(320,322-abs(w)*4,1.18,w*1.5,'s'))
def be(c,c2,k):
    o=''
    for x,y,q,cc in((212,306,.95,c2),(428,306,.95,c2),(320,304,1.3,c)):
        for d in(1,-1):
            pts=[(x+d*7*q,y+6*q),(x+d*31*q,y-9*q*k),(x+d*30*q,y+9*q*k),(x+d*12*q,y+15*q)]
            o+='<polygon points="'+' '.join(f'{a:.0f},{b:.0f}' for a,b in pts)+f'" fill="{cc}"/>'
    return F_(o,'g2')
boss('byzantine_core',D,byz,be('#ffd84a','#ff6a9a',1),be('#fff','#ffd84a',1.7)+F_(L_('M280 352q40 26 80 0','#ffd84a',7),'g2'),cracks('#ff4a8a',['M320 170l-14 46 26 20-18 40','M210 250l22 34-16 22 24 26','M436 250l-24 30 20 24-26 30','M250 440l34-26-8-30 30-20','M400 452l-30-30 12-26-26-22']))
D2=lg('p',(0,'#fff2b0'),(.5,'#e8b12e'),(1,'#7a4606'))+lg('pb',(0,'#6f6584'),(1,'#241c38'))+rg('c',(0,'#fff',1),(.4,'#f0c8ff',1),(.8,'#b04aff',1),(1,'#4a1a8a',1))+rim('r','#ffcf4a')+rim('rb','#5a4a78',2,4,.4)+glow('g',6)+glow('g1',3)
chip=lambda f,fr,x:f'<g filter="url(#{fr})" stroke-linejoin="round">'+''.join(f'<path d="M{128+90*math.cos(math.radians(t)):.0f} {128+90*math.sin(math.radians(t)):.0f}L{128+110*math.cos(math.radians(t)):.0f} {128+110*math.sin(math.radians(t)):.0f}" {S(18)}/><path d="M{128+90*math.cos(math.radians(t)):.0f} {128+90*math.sin(math.radians(t)):.0f}L{128+108*math.cos(math.radians(t)):.0f} {128+108*math.sin(math.radians(t)):.0f}" stroke="{"#e8b12e" if f=="p" else "#5a5070"}" stroke-width="9"/>' for t in range(15,375,30))+f'<polygon points="{poly(128,128,92,6,0)}" fill="url(#{f})" {S(7)}/><polygon points="{poly(128,128,70,6,0)}" fill="#1c0a40" {S(5)}/>{x}</g>'
put('consensus_chip','Boss',256,256,D2,chip('p','r','')+''.join(f'<path d="M128 128L{128+52*math.cos(math.radians(t)):.0f} {128+52*math.sin(math.radians(t)):.0f}" stroke="#d8a8ff" stroke-width="5"/><circle cx="{128+52*math.cos(math.radians(t)):.0f}" cy="{128+52*math.sin(math.radians(t)):.0f}" r="9" fill="#ffd84a" {S(3)}/>' for t in range(30,390,60))+F_('<circle cx="128" cy="128" r="25" fill="url(#c)"/>'))
put('consensus_chip_broken','Boss',256,256,D2,chip('pb','rb',L_('M70 90l40 30-10 22 40 12-8 34M186 84l-36 26',K,9))+spark(['M128 128l-20-16 8-10-18-18','M138 134l22 6-2 14 26 8','M120 146l-12 20 14 8-8 20'],'#e0a8ff'))
# ================= Boss 4 後量子奇點母體：黑洞＋晶格軌道 =================
D=rg('bh',(0,'#000',1),(.62,'#05020f',1),(.74,'#3a1a9a',1),(.86,'#8a7bff',1),(1,'#6bf0ff',1))+lg('a',(0,'#d8fbff'),(.45,'#4ab0e8'),(1,'#123a78'))+lg('a2',(0,'#c8b8ff'),(.5,'#6a4ad8'),(1,'#1c1058'))+rg('q',(0,'#fff',1),(.5,'#b0f6ff',1),(1,'#1f9ad8',1))+rim('r','#6bf0ff',4,14)+glow('g',5)+glow('g2',12)
def quantum(p,m):
    w=sn(p)*m;o='';fr=''
    for i,(rx,ry,rot,c) in enumerate(((268,92,24,'a'),(268,92,-24,'a2'),(262,84,90,'a'))):
        o+=f'<g transform="rotate({rot+w*3} 320 320)"><ellipse cx="320" cy="320" rx="{rx}" ry="{ry}" fill="none" {S(24)}/><ellipse cx="320" cy="320" rx="{rx}" ry="{ry}" fill="none" stroke="url(#{c})" stroke-width="13"/></g>'
        for h in(0,.5):
            t=TAU*(p*m/2+h+i*.16);x=rx*math.cos(t);y=ry*math.sin(t);a0=math.radians(rot+w*3);X=320+x*math.cos(a0)-y*math.sin(a0);Y=320+x*math.sin(a0)+y*math.cos(a0)
            fr+=f'<g transform="translate({X:.1f} {Y:.1f})"><circle r="24" fill="url(#q)" {S(5)}/><ellipse rx="24" ry="8" fill="none" stroke="#123a78" stroke-width="3"/><path d="M0 12v-26l-6 8M0-14l6 8" stroke="#ff5ad0" stroke-width="4.5" fill="none"/></g>'
    sp=''.join(P(f'M{320+math.cos(t-.12)*168:.0f} {320+math.sin(t-.12)*168:.0f}L{320+math.cos(t)*(236+(k%2)*26+sn(p,k*.13)*10*m):.0f} {320+math.sin(t)*(236+(k%2)*26+sn(p,k*.13)*10*m):.0f}L{320+math.cos(t+.12)*168:.0f} {320+math.sin(t+.12)*168:.0f}z','url(#a2)' if k%2 else 'url(#a)',6) for k,t in enumerate([i*TAU/12+p*m*TAU/12 for i in range(12)]))
    ring=f'<circle cx="320" cy="320" r="182" fill="url(#bh)" {S(8)}/>'+''.join(f'<path d="M{320+156*math.cos(t):.0f} {320+156*math.sin(t):.0f}A156 156 0 0 1 {320+156*math.cos(t+.5):.0f} {320+156*math.sin(t+.5):.0f}" stroke="#e6fdff" stroke-width="5" fill="none" opacity=".8"/>' for t in [k*TAU/5+p*m*TAU/5 for k in range(5)])
    lat=F_(''.join(f'<circle cx="{320+(i+j*.5)*30:.0f}" cy="{320+j*26:.0f}" r="3.5" fill="#8a7bff"/>' for i in range(-4,5) for j in range(-4,5) if 70<math.hypot((i+j*.5)*30,j*26)<112))
    return R_(sp+o+ring+fr)+lat
qe=lambda c,r,pw:F_(f'<circle cx="320" cy="320" r="{r}" fill="none" stroke="{c}" stroke-width="10"/><path d="M{320-r-22} 320Q320 {320-r-16} {320+r+22} 320 320 {320+r+16} {320-r-22} 320z" fill="none" stroke="{c}" stroke-width="7"/><circle cx="320" cy="320" r="{pw}" fill="#fff"/>','g2')
boss('quantum_mother',D,quantum,qe('#6bf0ff',34,13),qe('#ff5ad0',44,22)+F_(L_('M320 236v168M236 320h168','#ffd0f4',5),'g2'),cracks('#ff5ad0',['M320 150l10 44-22 16 18 34','M170 270l44 22-6 24 36 14','M468 280l-40 20 10 24-34 18','M230 470l28-34-12-24 30-24','M412 470l-24-38 18-18-26-26']))
D2=lg('p',(0,'#e6fdff'),(.5,'#4ab0e8'),(1,'#0f2f6a'))+lg('pb',(0,'#5a6a88'),(1,'#1a2238'))+rg('c',(0,'#fff',1),(.4,'#ffc8f2',1),(.8,'#ff5ad0',1),(1,'#7a1a78',1))+rim('r','#6bf0ff')+rim('rb','#3a5a78',2,4,.4)+glow('g',6)+glow('g1',3)
mat=lambda f,fr,ok:f'<g filter="url(#{fr})" stroke-linejoin="round">'+P('M128 20l94 54v108l-94 54-94-54V74z',f'url(#{f})',7)+P('M128 50l68 39v78l-68 39-68-39V89z','#0a1030',5)+L_('M128 50v156M60 89l136 78M196 89L60 167','#4ab0e8' if ok else '#33425c',4)+'</g>'
put('quantum_matrix','Boss',256,256,D2,mat('p','r',1)+F_(''.join(f'<circle cx="{x}" cy="{y}" r="8" fill="#b0f6ff"/>' for x,y in((128,50),(196,89),(196,167),(128,206),(60,167),(60,89)))+'<circle cx="128" cy="128" r="27" fill="url(#c)"/>'))
put('quantum_matrix_broken','Boss',256,256,D2,mat('pb','rb',0)+L_('M128 20l-12 50 26 26-30 34 24 30-16 70M40 120l50 12M216 110l-46 20',K,9)+spark(['M128 128l-22-12 8-14-24-8','M136 138l24 2-2 14 24 12','M118 144l-14 20 16 6-10 22'],'#8ff4ff'))
# ================= 最終 Boss Root Genesis Behemoth：根目錄樹＋王冠＋巨眼 =================
D=lg('w',(0,'#ffffff'),(.45,'#f0dfb8'),(1,'#8a6428'))+lg('gd',(0,'#fff6c0'),(.45,'#ffc72e'),(1,'#8a4a04'))+lg('rd',(0,'#ff7a6a'),(.5,'#c01f2e'),(1,'#4a0612'))+lg('rt',(0,'#ffd27a'),(1,'#7a2a0a'))+rg('in',(0,'#7a1020',1),(.7,'#2a040c',1),(1,'#0d0105',1))+rg('ey',(0,'#fff',1),(.25,'#fff2b0',1),(.6,'#ffb01f',1),(1,'#a8200f',1))+rg('ey2',(0,'#fff',1),(.5,'#fff',1),(.8,'#ff8a6a',1),(1,'#ff1f3a',1))+rim('r','#ffd84a',4,14)+glow('g',5)+glow('g2',12)
def root_(a,L,w0,amp,o,p,m):
    pts=[];a0=math.radians(a)
    for k in range(11):
        t=k/10;r=150+L*t;off=amp*math.sin(t*math.pi*1.3+TAU*(p*m+o))*t;pts.append((320+r*math.cos(a0)-off*math.sin(a0),330+r*math.sin(a0)+off*math.cos(a0),w0*(1-t)**.7+4))
    l=[];q=[]
    for k,(x,y,ww) in enumerate(pts):
        x2,y2,_=pts[min(k+1,10)];x1,y1,_=pts[max(k-1,0)];d=math.hypot(x2-x1,y2-y1);nx,ny=-(y2-y1)/d,(x2-x1)/d
        l.append(f'{x+nx*ww:.1f},{y+ny*ww:.1f}');q.append(f'{x-nx*ww:.1f},{y-ny*ww:.1f}')
    ex,ey_,_=pts[-1]
    return f'<polygon points="{" ".join(l+q[::-1])}" fill="url(#rt)" {S(6)}/><path d="M{"L".join(f"{x:.0f} {y:.0f}" for x,y,_ in pts[1:])}" stroke="#fff2b0" stroke-width="3.5" fill="none" opacity=".7"/><rect x="{ex-15:.0f}" y="{ey_-13:.0f}" width="30" height="26" rx="4" fill="url(#gd)" {S(5)}/><path d="M{ex-15:.0f} {ey_-13:.0f}h12l4 5h14" {S(4)} fill="none"/>'
def genesis(p,m):
    w=sn(p)*m
    roots=''.join(root_(*t,p,m) for t in((35,138,20,18,.1),(62,130,20,-16,.4),(90,136,22,18,.7),(118,130,20,16,.2),(145,138,20,-18,.55),(8,128,18,14,.8),(172,128,18,-14,.3)))
    wing=lambda s:f'<g transform="translate(320 {320+sn(p,.2)*5*m:.1f}) scale({s} 1) rotate({w*2.5:.1f})">'+''.join(P(f'M130 {-40-k*26}Q{220+k*10} {-120-k*30} {286-k*14} {-70-k*52}Q{240} {-60-k*30} {150} {-4-k*22}z','url(#gd)' if k%2 else 'url(#w)',6) for k in(2,1,0))+'</g>'
    crown=G(0,-abs(w)*4,w*1.5,P('M204 168l-34-118 72 54 38-90 40 62 40-62 38 90 72-54-34 118z','url(#gd)',8)+P('M320 76l40-62 38 90 72-54-34 118H320z','#6a3000',0,'opacity=".3"')+L_('M212 150h216','#fff6c0',8)+''.join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="#ff4a5a" {S(4)}/>' for x,y,r in((170,50,12),(280,20,11),(360,20,11),(470,50,12),(320,122,17)))+'<path d="M312 112l12 8-10 14" stroke="#fff" stroke-width="3" fill="none"/>',320,160)
    body=f'<polygon points="{poly(320,326,186,10,18)}" fill="url(#rd)" {S(9)}/>'+''.join(P(f'M{320+190*math.cos(math.radians(t-13)):.0f} {326+190*math.sin(math.radians(t-13)):.0f}L{320+190*math.cos(math.radians(t+13)):.0f} {326+190*math.sin(math.radians(t+13)):.0f}L{320+146*math.cos(math.radians(t+13)):.0f} {326+146*math.sin(math.radians(t+13)):.0f}L{320+146*math.cos(math.radians(t-13)):.0f} {326+146*math.sin(math.radians(t-13)):.0f}z','url(#w)',6) for t in range(18,378,36))+f'<circle cx="320" cy="326" r="140" fill="url(#in)" {S(8)}/>'
    tree=F_('<g stroke="#ffb84a" stroke-width="4" fill="none" opacity=".85">'+''.join(f'<path d="M{320+s*60} {326+y*18}h{s*28}l{s*14} {d}h{s*18}"/>' for s in(1,-1) for y,d in((-2,-24),(-1,-8),(1,8),(2,24)))+'</g>'+''.join(f'<circle cx="{320+s*122}" cy="{326+y*18+d}" r="{6+2*m*sn(p,y*.2):.1f}" fill="#fff2b0"/>' for s in(1,-1) for y,d in((-2,-24),(-1,-8),(1,8),(2,24))))
    return R_(wing(1)+wing(-1)+roots+body+crown)+tree+'<path d="M226 326Q320 214 414 326 320 438 226 326z" fill="#0d0105" stroke="#ffd84a" stroke-width="8"/>'
re_=lambda g,r,c,s:F_(f'<circle cx="320" cy="326" r="{r}" fill="url(#{g})"/>','g2')+f'<text x="320" y="{326+r*.42:.0f}" font-family="DejaVu Sans Mono" font-weight="bold" font-size="{r*1.25:.0f}" text-anchor="middle" fill="{c}">{s}</text><circle cx="{320+r*.4:.0f}" cy="{326-r*.5:.0f}" r="7" fill="#fff"/>'
boss('root_genesis',D,genesis,re_('ey',46,'#4a0612','#'),re_('ey2',54,'#7a0010','#')+F_(L_('M226 326Q320 214 414 326 320 438 226 326z','#ff3b4a',6),'g2'),cracks('#ff2f4a',['M320 160l-16 40 28 18-20 34','M176 270l42 26-10 24 38 18','M470 270l-44 22 12 26-36 18','M240 480l24-40-18-20 28-28','M406 486l-22-44 22-18-28-26']))
D2=lg('p',(0,'#fff6c0'),(.5,'#ffc72e'),(1,'#8a4a04'))+lg('pb',(0,'#7a6a58'),(1,'#2c2018'))+rg('c',(0,'#fff',1),(.35,'#ffd0b0',1),(.75,'#ff3b4a',1),(1,'#6a0a14',1))+rim('r','#ffd84a')+rim('rb','#6a5a4a',2,4,.4)+glow('g',6)+glow('g1',3)
sov=lambda f,fr,ok:f'<g filter="url(#{fr})" stroke-linejoin="round">'+''.join(f'<g transform="rotate({t} 128 128)">'+P('M112 30h32v30h-32z','#8a4a04' if ok else '#3c3026',5)+L_('M120 26v26M136 26v26','#fff2b0' if ok else '#5a4c40',5)+'</g>' for t in range(0,360,45))+P('M66 52h124l14 14v124l-14 14H66l-14-14V66z',f'url(#{f})',7)+P('M80 72h96l8 8v96l-8 8H80l-8-8V80z','#2a040c',5)+'</g>'
put('sovereign_chip','Boss',256,256,D2,sov('p','r',1)+F_('<circle cx="128" cy="128" r="35" fill="url(#c)"/>')+f'<path d="M112 108l-6 40M130 108l-6 40M102 120h34M100 136h34" stroke="#4a0612" stroke-width="6" fill="none"/><rect x="138" y="142" width="18" height="6" fill="#fff"/>')
put('sovereign_chip_broken','Boss',256,256,D2,sov('pb','rb',0)+L_('M56 70l48 44-16 22 46 18-10 54M200 90l-50 22M150 200l-12-36',K,9)+spark(['M126 126l-20-16 6-12-22-10','M138 132l22 6-4 14 26 8','M118 144l-10 22 16 6-8 22'],'#ffb04a'))
# ================= 陷阱與區域特效 =================
put('trap_login','Combat',256,256,lg('b',(0,'#16324e'),(1,'#0a1426'))+glow('g',4),F_('<rect x="30" y="50" width="196" height="156" rx="12" fill="none" stroke="#45d0ff" stroke-width="5"/>')+'<rect x="30" y="50" width="196" height="156" rx="12" fill="url(#b)" opacity=".88"/><path d="M30 62q0-12 12-12h172q12 0 12 12v16H30z" fill="#45d0ff"/><circle cx="46" cy="64" r="5" fill="#ff5a6a"/><circle cx="62" cy="64" r="5" fill="#ffd84a"/><circle cx="78" cy="64" r="5" fill="#5aff9a"/><circle cx="128" cy="102" r="14" fill="#8fb4d0"/><path d="M104 134q24-24 48 0z" fill="#8fb4d0"/><rect x="60" y="142" width="136" height="18" rx="4" fill="#e6f4ff"/><path d="M70 151h6M82 151h6M94 151h6M106 151h6M118 151h6" stroke="#16324e" stroke-width="6" stroke-linecap="round"/><rect x="86" y="170" width="84" height="22" rx="6" fill="#ff5a6a"/><path d="M104 181h48" stroke="#fff" stroke-width="5"/>')
put('zone_glitch','Combat',256,256,rg('h',(0,'#fff',.42),(.7,'#fff',.3),(1,'#fff',0)),'<circle cx="128" cy="128" r="122" fill="url(#h)"/><circle cx="128" cy="128" r="104" fill="none" stroke="#fff" stroke-width="4" stroke-dasharray="22 12" opacity=".8"/>'+''.join(f'<rect x="{128+r*math.cos(t):.0f}" y="{128+r*math.sin(t):.0f}" width="{14+k%3*8}" height="7" fill="#fff" opacity=".{5+k%4}"/>' for k,(r,t) in enumerate([(30+(k*37)%66,k*1.9) for k in range(16)])))
put('bind_chain','Combat',256,256,lg('gd',(0,'#e9f3ff'),(.5,'#7fb0ff'),(1,'#2a4aa8'))+glow('g',4),F_('<ellipse cx="128" cy="128" rx="104" ry="62" fill="none" stroke="#4f8cff" stroke-width="4" opacity=".8"/>')+''.join(f'<g transform="translate({128+104*math.cos(t):.1f} {128+62*math.sin(t):.1f}) rotate({math.degrees(math.atan2(62*math.cos(t),-104*math.sin(t))):.1f})"><rect x="-19" y="-10" width="38" height="20" rx="10" fill="none" {S(13)}/><rect x="-19" y="-10" width="38" height="20" rx="10" fill="none" stroke="url(#gd)" stroke-width="6"/></g>' for t in [k*TAU/14 for k in range(14)]))
for c_,n_ in(('twin','bullet_hash'),('noise','bullet_noise')):
    a1,b1=('#8dfcff','#7a5cff') if c_=='twin' else('#ff9df0','#4affd0')
    put(n_,'Combat',128,128,rg('h',(0,b1,.95),(.45,b1,.5),(1,b1,0))+rg('c',(0,'#fff',1),(.45,'#fff',1),(.8,a1,1),(1,b1,1)),f'<circle cx="64" cy="64" r="64" fill="url(#h)"/><circle cx="64" cy="64" r="33" fill="url(#c)"/>'+('<path d="M56 46l-4 36M74 46l-4 36M46 56h36M44 72h36" stroke="#2a1a8a" stroke-width="5"/>' if c_=='twin' else '<path d="M46 60h10v-8h10v18h10v-12h8" stroke="#8a1a78" stroke-width="5" fill="none"/>'))
ENEMIES4=['phishing_packet','overfit_phantom','firewall_stalker','deadlock_stalker','null_pointer','hash_specter','nat_phantom','root_ghost','zero_day','adversarial_sniper','logic_bomb','apt_stalker','replicating_worm','sentinel','garbage_collector']
BOSS4=['byzantine_core','quantum_mother','root_genesis','consensus_chip','quantum_matrix','sovereign_chip']
if __name__=='__main__':
    with ThreadPoolExecutor(4) as ex:
        for r in ex.map(lambda j:subprocess.run(j,capture_output=True,text=True),JOBS):
            if r.returncode or r.stderr:print(r.args[-3],r.stderr[:200])
    for sub,n in [('Enemies',e) for e in ENEMIES4]+[('Boss',e) for e in BOSS4]:
        a=Image.open(f'{OUT}/{sub}/{n}.png').getchannel('A').point(lambda v:0 if v<150 else min(255,int((v-150)*2.4)))
        m=Image.new('RGBA',a.size,(255,255,255,0));m.putalpha(a);m.save(f'{OUT}/{sub}/{n}_flash.png')
    print(len(JOBS),'張')
