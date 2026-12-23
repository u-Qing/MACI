"""介面美術：標題、面板、按鈕、圖示、鍵帽、HUD、評級徽章、主選單角色、怪物頭像、遊戲圖示。先執行 gen3、gen4（需要 *_full.svg）。"""
import math,os,random,re,subprocess
src=open('gen.py').read();exec(src.split("# ---------- 玩家 ----------")[0])
UI=R+'/Art/Game/UI';RU=R+'/Resources/UI';RP=R+'/Resources/Portraits'
for p in(UI,RU,RP):os.makedirs(p,exist_ok=True)
CY,MG,GD,VI,GN='#3debff','#ff3d8b','#ffd24a','#b98cff','#57ff9a'
def out(n,w,h,defs,body,d=UI,pw=None):
    f=f'svg/{n}.svg';open(f,'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="0 0 {w} {h}" width="{w}" height="{h}"><defs>{defs}</defs>{body}</svg>')
    subprocess.run(['rsvg-convert','-w',str(pw or w),'-h',str(round((pw or w)*h/w)),f,'-o',f'{d}/{n}.png'],check=True)
def cut(a,b,c,w=None):  # 左上、右下切角
    w=w or b;return f'M{a+c} {a}H{w}V{b-c}L{w-c} {b}H{a}V{a+c}z'
# ---------- 面板（白色，顏色在 Unity 裡決定；九宮格邊框 40） ----------
out('ui_panel',128,128,'',f'<path d="{cut(4,124,26)}" fill="#fff"/>',RU)
out('ui_panel_line',128,128,glow('g',2),f'<g fill="none" stroke="#fff" filter="url(#g)"><path d="{cut(5,123,26)}" stroke-width="2.5" opacity=".75"/><path d="M5 60V31L31 5H60M123 68V97L97 123H68" stroke-width="6"/></g>',RU)
out('ui_fade',256,16,'<linearGradient id="f"><stop offset="0" stop-color="#fff"/><stop offset=".35" stop-color="#fff" stop-opacity=".86"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>','<rect width="256" height="16" fill="url(#f)"/>')
out('ui_header',512,96,'<linearGradient id="f"><stop offset="0" stop-color="#fff" stop-opacity=".95"/><stop offset=".55" stop-color="#fff" stop-opacity=".5"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>','<path d="M0 0H512L470 96H0z" fill="url(#f)"/><path d="M0 93H480" stroke="url(#f)" stroke-width="6"/>')
def btn(n,c,hi,edge):
    out(n,128,128,lg('b',*c)+glow('g',3),f'<path d="{cut(8,120,24)}" fill="url(#b)" stroke="{edge}" stroke-width="3.5" filter="url(#g)"/><path d="M13 34L34 13H115V46H13z" fill="#fff" opacity="{hi}"/><path d="M8 62V32L32 8H62M120 66V96L96 120H66" fill="none" stroke="#fff" stroke-width="5" opacity=".85"/>')
btn('ui_button',((0,'#17507c'),(1,'#0b2244')),.07,'#2fc8f5')
btn('ui_button_main',((0,'#ff5a9c'),(1,'#a3136a')),.16,'#ff9cc8')
# ---------- 標題 ----------
random.seed(4)
T='怪物討伐';font="font-family='Noto Sans CJK TC' font-weight='900'"
txt=lambda dx,dy,fill,ex='':f'<text x="{60+dx}" y="{292+dy}" {font} font-size="268" letter-spacing="-6" fill="{fill}" {ex}>{T}</text>'
bands=[];y=30
while y<340:
    h=random.choice([16,26,38,54]);bands.append((y,h,random.choice([0,0,0,0,9,-11,16,-7])));y+=h
clips=''.join(f'<clipPath id="c{i}"><rect x="-80" y="{a}" width="1500" height="{h+.6}"/></clipPath>' for i,(a,h,_) in enumerate(bands))
sl=lambda fill,dx0,dy,ex='':''.join(f'<g clip-path="url(#c{i})">{txt(dx+dx0,dy,fill,ex)}</g>' for i,(a,h,dx) in enumerate(bands))
logo=f'''<g transform="skewX(-7) translate(40 0)">
<g opacity=".95" filter="url(#big)">{txt(0,0,'#12c9ff')}</g>
{sl('#05081a',0,0,'stroke="#05081a" stroke-width="30" stroke-linejoin="round"')}
{sl('#ff2f86',-9,5)}{sl('#19dfff',9,-4)}{sl('url(#tx)',0,0)}
<g clip-path="url(#half)" opacity=".22">{txt(0,0,'#fff')}</g>
<rect x="40" y="350" width="1060" height="5" fill="{CY}"/><rect x="1116" y="350" width="44" height="5" fill="{CY}"/><rect x="1174" y="350" width="16" height="5" fill="{CY}"/>
<path d="M40 382H520L488 462H40z" fill="{MG}"/><text x="72" y="444" {font} font-size="64" letter-spacing="22" fill="#14040c">賽博入侵</text>
<text x="548" y="442" font-family="Chakra Petch, Noto Sans CJK TC" font-weight="700" font-size="58" letter-spacing="9" fill="#dff8ff">CYBER INVASION</text></g>'''
out('title_logo',1320,500,clips+lg('tx',(0,'#ffffff'),(.45,'#d9f8ff'),(.52,'#62dcff'),(1,'#1d8fe0'))+'<filter id="big" x="-20%" y="-40%" width="140%" height="180%"><feGaussianBlur stdDeviation="20"/></filter><clipPath id="half"><rect x="0" y="60" width="1400" height="126"/></clipPath>'+glow('g',5),logo)
# ---------- 圖示（白色線條） ----------
def ic(n,b,w=10):out('ic_'+n,128,128,'',f'<g fill="none" stroke="#fff" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round">{b}</g>')
F='fill="#fff" stroke="none"'
ic('play',f'<path d="M40 24L102 64 40 104z" fill="#fff"/>')
ic('gear','<circle cx="64" cy="64" r="17"/><circle cx="64" cy="64" r="36"/>'+''.join(f'<path transform="rotate({a} 64 64)" d="M64 26V14" stroke-width="17" stroke-linecap="butt"/>' for a in range(0,360,45)))
ic('people','<circle cx="50" cy="44" r="18"/><path d="M18 106q0-34 32-34t32 34M84 30a17 17 0 0 1 0 31M94 74q20 6 20 32"/>')
ic('exit','<path d="M74 20H26V108H74M54 64H112M92 42L114 64 92 86"/>')
ic('back','<path d="M52 28L18 62 52 96M22 62H84q26 0 26 24t-26 22"/>')
ic('tree','<circle cx="64" cy="26" r="13"/><circle cx="28" cy="100" r="13"/><circle cx="64" cy="100" r="13"/><circle cx="100" cy="100" r="13"/><path d="M64 40V86M28 86V64H100V86"/>')
ic('lock',f'<rect x="26" y="56" width="76" height="52" rx="8" fill="#fff"/><path d="M42 54V40a22 22 0 0 1 44 0V54"/><path d="M64 74V90" stroke="#1a2036"/>')
ic('clock','<circle cx="64" cy="64" r="46"/><path d="M64 36V66L84 78"/>')
ic('heart',f'<path d="M64 106Q16 74 16 46a24 24 0 0 1 48-8 24 24 0 0 1 48 8q0 28-48 60z" fill="#fff"/>')
ic('part','<path d="M64 14L108 39V89L64 114 20 89V39z"/><path d="M70 16L54 48 78 66 56 112" stroke-width="8"/>')
ic('retry','<path d="M104 50A44 44 0 1 0 108 72"/><path d="M110 20V52H78"/>')
ic('home','<path d="M16 62L64 20 112 62M30 54V106H98V54M54 106V78H74V106"/>')
ic('volume',f'<path d="M18 48H40L66 24V104L40 80H18z" fill="#fff"/><path d="M84 46q12 18 0 36M98 32q22 32 0 64"/>')
ic('sun','<circle cx="64" cy="64" r="20" fill="#fff"/>'+''.join(f'<path transform="rotate({a} 64 64)" d="M64 28V12"/>' for a in range(0,360,45)))
ic('keyboard','<rect x="10" y="32" width="108" height="64" rx="10"/><path d="M28 52h2M46 52h2M64 52h2M82 52h2M100 52h2M28 66h2M100 66h2M44 80H84" stroke-width="9"/>')
ic('skull','<path d="M28 84V58a36 36 0 0 1 72 0V84L88 90V108H40V90z"/><circle cx="50" cy="62" r="7" fill="#fff"/><circle cx="78" cy="62" r="7" fill="#fff"/><path d="M56 108V94M72 108V94" stroke-width="8"/>')
ic('map','<path d="M16 32L48 20 80 32 112 20V96L80 108 48 96 16 108zM48 20V96M80 32V108"/>',8)
ic('dash','<path d="M20 44H58M10 64H52M20 84H58M66 30L104 64 66 98"/>')
out('ic_core',128,128,lg('y',(0,'#fff6b0'),(.5,'#ffd21f'),(1,'#e07a00'))+rim('r','#ffe14a',2,4),'<g filter="url(#r)"><rect x="26" y="26" width="76" height="76" rx="12" fill="url(#y)" stroke="#4a2600" stroke-width="5"/><rect x="44" y="44" width="40" height="40" rx="6" fill="#4a2600"/></g><rect x="51" y="51" width="26" height="26" rx="4" fill="#fffbe0"/>')
out('ic_chip',128,128,lg('y',(0,'#e9d8ff'),(.5,'#a56bff'),(1,'#5b23c8'))+rim('r','#c9a0ff',2,4),'<g filter="url(#r)">'+''.join(f'<path d="M{p} 20V108M20 {p}H108" stroke="#cdb3ff" stroke-width="7"/>' for p in(48,64,80))+'<rect x="32" y="32" width="64" height="64" rx="9" fill="url(#y)" stroke="#230a55" stroke-width="5"/></g><path d="M64 46L80 64 64 82 48 64z" fill="#fff"/>')
# ---------- 鍵帽與滑鼠 ----------
out('key_cap',96,96,lg('k',(0,'#f3f8ff'),(1,'#b9c7e4')),'<rect x="6" y="6" width="84" height="84" rx="14" fill="#5e6f9c"/><rect x="6" y="6" width="84" height="74" rx="14" fill="url(#k)"/><rect x="12" y="11" width="72" height="30" rx="9" fill="#fff" opacity=".55"/>')
mouse=lambda n,l,ex:out(n,96,96,'',f'<rect x="24" y="8" width="48" height="76" rx="24" fill="#dfe8f8" stroke="#5e6f9c" stroke-width="5"/>{l}<path d="M48 10V40M26 42H70" stroke="#5e6f9c" stroke-width="5"/>{ex}')
mouse('key_mouse','','<path d="M48 88V95M8 46H1M88 46h7M48 4V0" stroke="#dfe8f8" stroke-width="6"/>')
mouse('key_mouse_left',f'<path d="M26 41V32Q27 12 46 10V41z" fill="{MG}"/>','')
# ---------- HUD ----------
def inner(n):
    t=open(f'svg/{n}.svg').read();a=t.index('<defs>')+6;b=t.index('</defs>');d=t[a:b];body=t[b+7:t.rindex('</svg>')]
    s=float(re.search(r'viewBox="0 0 (\d+)',t)[1])
    for q in set(re.findall(r'id="([^"]+)"',d)):
        d=d.replace(f'id="{q}"',f'id="{n}_{q}"').replace(f'url(#{q})',f'url(#{n}_{q})');body=body.replace(f'url(#{q})',f'url(#{n}_{q})')
    return d,body,s
pd,pb,ps=inner('player_full')
hexp=lambda r,c=128:poly(c,c,r,6,30)
out('hud_avatar',256,256,pd+lg('bg',(0,'#1d6fa8'),(1,'#0a1634'))+f'<clipPath id="hx"><polygon points="{hexp(104)}"/></clipPath>'+glow('g',4),f'<polygon points="{hexp(118)}" fill="#070b18" stroke="{CY}" stroke-width="7" filter="url(#g)"/><polygon points="{hexp(104)}" fill="url(#bg)"/><g clip-path="url(#hx)"><g transform="translate(128 206) scale({330/ps:.4f}) translate({-ps/2} {-ps/2})">{pb}</g></g><polygon points="{hexp(104)}" fill="none" stroke="#9ff3ff" stroke-width="3" opacity=".5"/>')
out('hud_fill',512,32,lg('h',(0,'#ffffff'),(.5,'#d8d8d8'),(.52,'#b4b4b4'),(1,'#8c8c8c')),'<rect width="512" height="32" fill="url(#h)"/>'+''.join(f'<path d="M{x} 0h5L{x-7} 32h-5z" fill="#000" opacity=".28"/>' for x in range(51,512,51)))
out('hud_slot',192,192,lg('s',(0,'#16284e'),(1,'#080e20'))+glow('g',3),f'<path d="{cut(10,182,30)}" fill="url(#s)" stroke="#3a78b8" stroke-width="5"/><path d="{cut(20,172,24)}" fill="none" stroke="#6fd8ff" stroke-width="2" opacity=".35"/>')
out('hud_slot_ready',192,192,glow('g',6),f'<path d="{cut(10,182,30)}" fill="none" stroke="#fff" stroke-width="7" filter="url(#g)"/>')
out('hud_slot_mask',192,192,'',f'<path d="{cut(12,180,29)}" fill="#fff"/>')
out('hud_vignette',512,288,'<radialGradient id="v" cx=".5" cy=".5" r=".72"><stop offset=".62" stop-color="#fff" stop-opacity="0"/><stop offset="1" stop-color="#fff" stop-opacity="1"/></radialGradient>','<rect width="512" height="288" fill="url(#v)"/>')
out('hud_pip',96,96,glow('g',3),f'<path d="M48 10L81 29V67L48 86 15 67V29z" fill="#fff" stroke="#fff" stroke-width="4" filter="url(#g)"/>')
out('hud_pip_broken',96,96,'',f'<path d="M48 10L81 29V67L48 86 15 67V29z" fill="none" stroke="#fff" stroke-width="6"/><path d="M53 12L40 38 58 52 42 84" fill="none" stroke="#fff" stroke-width="6"/>')
# ---------- 評級徽章、載入圖示 ----------
out('rank_badge',512,512,glow('g',9)+'<radialGradient id="r"><stop offset="0" stop-color="#fff" stop-opacity=".3"/><stop offset="1" stop-color="#fff" stop-opacity=".05"/></radialGradient>',f'<polygon points="{poly(256,256,206,6,30)}" fill="url(#r)" stroke="#fff" stroke-width="12" filter="url(#g)"/><polygon points="{poly(256,256,178,6,30)}" fill="none" stroke="#fff" stroke-width="3" opacity=".6"/>'+''.join(f'<path transform="rotate({a} 256 256)" d="M256 20l16 22-16 14-16-14z" fill="#fff"/>' for a in range(30,390,60))+''.join(f'<path transform="rotate({a} 256 256)" d="M206 44h100" stroke="#fff" stroke-width="4" opacity=".55"/>' for a in range(0,360,60)))
out('ui_spinner',256,256,glow('g',4),f'<g fill="none" filter="url(#g)"><circle cx="128" cy="128" r="100" stroke="#fff" stroke-width="5" opacity=".25"/><path d="M128 28A100 100 0 0 1 228 128" stroke="#fff" stroke-width="13"/><path d="M128 228A100 100 0 0 1 28 128" stroke="#fff" stroke-width="13" opacity=".55"/><path d="M128 66A62 62 0 0 0 66 128" stroke="#fff" stroke-width="8"/><path d="M128 190A62 62 0 0 0 190 128" stroke="#fff" stroke-width="8" opacity=".6"/></g>')
# ---------- 主選單角色、頭像 ----------
def portrait(n,dst,name,px):subprocess.run(['rsvg-convert','-w',str(px),'-h',str(px),f'svg/{n}_full.svg','-o',f'{dst}/{name}.png'],check=True)
for n,px in(('player',900),('root_genesis',1100),('trojan_horse',420),('zombie_process',420),('packet_blocker',420)):portrait(n,UI,'cast_'+n,px)
ids=[f[4:-9] if 0 else f[:-9] for f in os.listdir('svg') if f.endswith('_full.svg') and f!='player_full.svg']
for n in ids:portrait(n,RP,n,256)
print('頭像',len(ids))
# ---------- 主選單背景（角色改為獨立圖層，太陽移到右側） ----------
g2=open('gen2.py').read();i=g2.index('random.seed(11)');j=g2.index("d1,b1=inner(");code=g2[i:j]
k=code.index('def inner');k2=code.index('def city');code=code[:k]+code[k2:]
code=code.replace('<circle cx="1280" cy="640" r="520"','<circle cx="1700" cy="610" r="560"').replace('M{1280+k*46} 742L{1280+k*300} 1080','M{1600+k*46} 742L{1600+k*300} 1080')
code=code.replace('range(-28,29)','range(-38,24)');code=code[:code.index("dark='")]
exec(code);out('bg_menu',2560,1080,common,back)
# ---------- 遊戲圖示 ----------
bd,bb,bs=inner('neuron_core_full')
out('app_icon',512,512,bd+pd+lg('a',(0,'#2a1060'),(.6,'#7a1a78'),(1,'#0a0620'))+glow('g',8)+'<clipPath id="q"><rect x="16" y="16" width="480" height="480" rx="96"/></clipPath>',f'<g clip-path="url(#q)"><rect width="512" height="512" fill="url(#a)"/><circle cx="256" cy="230" r="190" fill="#ff5fc0" opacity=".28"/><g transform="translate(256 178) scale({440/bs:.4f}) translate({-bs/2} {-bs/2})" opacity=".92">{bb}</g><g transform="translate(256 392) scale({400/ps:.4f}) translate({-ps/2} {-ps/2})">{pb}</g></g><rect x="16" y="16" width="480" height="480" rx="96" fill="none" stroke="{CY}" stroke-width="14" filter="url(#g)"/>')
