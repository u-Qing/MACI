"""n7 的圖片：外觀（配色、子彈）、按鈕與規則圖示、強化圖示、掩體痕跡。
用法：在 art_source 裡執行 python3 extras.py <Resources 資料夾>（需要 rsvg-convert）。"""
import colorsys,math,os,re,subprocess,sys
import heroes as H
OUT=sys.argv[1]
def save(path,svg):
    path=os.path.join(OUT,path);os.makedirs(os.path.dirname(path),exist_ok=True)
    r=subprocess.run(['rsvg-convert','-o',path],input=svg.encode(),capture_output=True)
    if r.returncode or r.stderr:raise SystemExit(path+' '+r.stderr.decode()[:300])
def doc(w,h,body,defs=''):return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}"><defs>{defs}</defs>{body}</svg>'

# ---------------- 角色配色：衣服、金屬、圍巾、燈光 ----------------
KEYS=['#3c5ca4','#22356e','#111a38','#f4faff','#9db6da','#42557c','#ff6cb8','#a8156b','#ffb0d8','#ff5fb0','#25e6ff','#1b2a55','#34508c','#8fa9cf','#33457c','#141c3c','#1b2547','#2c437f','#1a2650','#2a3a6c','#5a6ea4']
def pal(*c):return dict(zip(KEYS,c))
SUITS={
'crimson':(pal('#c43a4a','#7e1c30','#3a0c1a','#fff1f0','#e0a8a8','#7c4250','#ffd06a','#a8640a','#fff0c0','#ffd06a','#ff7a86','#551a28','#8c2f40','#dca4a8','#7c2a3a','#3c101c','#471420','#7f2638','#50141f','#6c2230','#a45a66'),('#fff0e0','#ff6a5c','#b01030'),.985),
'gold':(pal('#d8a02e','#94641a','#452a0a','#fffbe6','#f0d488','#8a6a30','#5ad2ff','#1a6a9c','#c8f0ff','#5ad2ff','#ffe27a','#5a3c10','#a87a24','#ecd49a','#8a6424','#3c2808','#4a320c','#8f6a20','#5a3e10','#7c5a1c','#b89450'),('#e8fbff','#3cc8ff','#0a5cb0'),.125),
'shadow':(pal('#3a3f56','#23273a','#10121e','#b8c0dc','#6a7290','#30364c','#ff4a5c','#8c1428','#ff9aa4','#ff4a5c','#ff5c6e','#171a28','#2c3146','#5c6480','#2a2f44','#12141f','#181b29','#2e3348','#1a1d2c','#262b3e','#4a5068'),('#ffd0d4','#ff3c50','#8c0a20'),None),
}
def shift(c,hue):
    r,g,b=(int(c[i:i+2],16)/255 for i in (1,3,5));h,s,v=colorsys.rgb_to_hsv(r,g,b)
    if hue is None:h,s,v=.63,min(s,1)*.35,v*.6
    elif s>.12:h,s,v=hue,min(1,max(s,.6)),min(1,v*1.25)
    return '#'+''.join(f'{round(x*255):02x}' for x in colorsys.hsv_to_rgb(h,s,v))
def suits():
    base={k:dict(v) for k,v in H.HERO.items()}
    for sid,(m,visor,hue) in SUITS.items():
        for h,o in base.items():
            H.HERO[h]={**o,'map':m,'visor':visor,'extra':re.sub(r'#[0-9a-f]{6}(?![0-9a-f])',lambda x:x[0] if x[0]==H.K else shift(x[0],hue),o['extra'])}
        for h in base:
            H.draw(h,os.path.join(OUT,'Cosmetics',sid));os.remove(os.path.join(OUT,'Cosmetics',sid,h,'avatar.png'))
    H.HERO.update(base)

# ---------------- 子彈（朝右，256×128）----------------
def bullets():
    for i,(a,b,c) in {'default':('#e8ffff','#3debff','#0a6cff'),'ember':('#fff4d0','#ff9a3c','#ff3c0a'),'leaf':('#f0ffe8','#5cffa0','#0aa850'),'violet':('#f6eaff','#b98cff','#6a1cff'),'rose':('#fff0fa','#ff6cb8','#e0107c'),'gold':('#fffff0','#ffd24a','#e08a00')}.items():
        d=H.glow('g',9)+H.lg('t',(0,c,0),(.55,b,.75),(1,b),v=False)+H.lg('c',(0,b,.2),(.5,a),(1,'#ffffff'),v=False)
        save(f'Cosmetics/bullet_{i}.png',doc(256,128,f'<path d="M14 64Q130 26 196 34Q240 42 240 64Q240 86 196 94Q130 102 14 64z" fill="url(#t)" filter="url(#g)"/><path d="M60 64Q150 44 196 46Q226 50 226 64Q226 78 196 82Q150 84 60 64z" fill="url(#c)"/>',d))

# ---------------- 單色圖示（128，程式裡上色）----------------
W='stroke="#fff" stroke-width="9" stroke-linecap="round" stroke-linejoin="round" fill="none"'
F='fill="#fff"'
heart='M64 106C20 78 14 54 18 40 24 20 50 16 64 38 78 16 104 20 110 40 114 54 108 78 64 106z'
UI={
'ex_mission':f'<path d="M36 24h-10v84h76V24h-10" {W}/><rect x="44" y="14" width="40" height="20" rx="6" {F}/><path d="M42 58l8 8 14-16M42 86l8 8 14-16M78 60h12M78 88h12" {W}/>',
'ex_rules':f'<path d="M20 34h88M20 64h88M20 94h88" {W}/><circle cx="44" cy="34" r="13" {F}/><circle cx="84" cy="64" r="13" {F}/><circle cx="54" cy="94" r="13" {F}/>',
'ex_daily':f'<rect x="18" y="26" width="92" height="84" rx="10" {W}/><path d="M18 50h92M42 14v22M86 14v22" {W}/><path d="M64 58l7 14 15 2-11 11 3 15-14-7-14 7 3-15-11-11 15-2z" {F}/>',
'ex_arena':f'<path d="M26 22l56 62M102 22L46 84" {W}/><path d="M70 96l24-24M58 96L34 72M88 90l14 16M40 90l-14 16" {W}/>',
'ex_easy':f'<path d="M64 14l42 14v30c0 28-18 46-42 56C40 104 22 86 22 58V28z" {W}/><path d="M64 84c-18-12-22-22-20-30 3-9 15-10 20 0 5-10 17-9 20 0 2 8-2 18-20 30z" {F}/>',
'ex_palette':f'<path d="M64 16c-30 0-50 21-50 48s20 48 46 48c12 0 12-8 9-15-4-9 2-16 12-16h12c12 0 21-8 21-20 0-26-22-45-50-45z" {W}/><circle cx="42" cy="50" r="8" {F}/><circle cx="66" cy="38" r="8" {F}/><circle cx="88" cy="52" r="8" {F}/><circle cx="38" cy="76" r="8" {F}/>',
'ex_endless':f'<path d="M64 64C52 44 42 38 32 38a26 26 0 000 52c10 0 20-6 32-26s22-26 32-26a26 26 0 010 52c-10 0-20-6-32-26z" {W}/>',
'ex_rush':f'<path d="M20 40l20 16 24-34 24 34 20-16-8 46H28z" {F}/><path d="M28 102h72" {W}/>',
'ex_rule_no_repair':f'<rect x="20" y="36" width="88" height="66" rx="10" {W}/><path d="M48 34V22h32v12M64 52v34M47 69h34" {W}/><path d="M18 112L110 16" {W}/>',
'ex_rule_fast_bullets':f'<path d="M58 28h26q24 10 24 0q0 0 0 0" fill="none"/><path d="M62 24h22c14 0 24 6 24 12s-10 12-24 12H62zM62 78h22c14 0 24 6 24 12s-10 12-24 12H62z" {F}/><path d="M16 36h32M28 63h52M16 90h32" {W}/>',
'ex_rule_no_perks':f'<rect x="16" y="30" width="28" height="68" rx="6" {W}/><rect x="50" y="22" width="28" height="84" rx="6" {W}/><rect x="84" y="30" width="28" height="68" rx="6" {W}/><path d="M14 112L114 16" {W}/>',
'ex_rule_fast_mobs':f'<path d="M50 44L42 16l22 18h16l22-18-8 28c10 10 12 24 8 36-6 18-20 26-30 26s-24-8-30-26c-4-12-2-26 8-36z" {F}/><path d="M56 62l12 8M88 62l-12 8" stroke="#0a1228" stroke-width="8" stroke-linecap="round"/><path d="M10 48h18M6 70h18M12 92h18" {W}/>',
'ex_rule_fragile':f'<path d="{heart}" {F}/><path d="M66 30l-12 22 18 12-14 20 6 18" stroke="#0a1228" stroke-width="8" fill="none" stroke-linejoin="round" stroke-linecap="round"/>',
}
# ---------------- 強化圖示（256，六角底板）----------------
A,S,T,K,R='#ff5c8a','#5cffa0','#ffd24a','#3debff','#c9a8ff'
P='stroke="#fff" stroke-width="13" stroke-linecap="round" stroke-linejoin="round" fill="none"'
def shell(x,y,s,r=0):return f'<g transform="translate({x} {y}) rotate({r}) scale({s})"><path d="M-34-15h36c22 0 36 9 36 15S24 15 2 15h-36z" fill="#fff"/><path d="M-22-15v30" stroke="#0a1228" stroke-width="6"/></g>'
PERK={
'heavy':(A,shell(132,128,2.05)),
'rapid':(A,shell(156,88,.95)+shell(176,128,.95)+shell(156,168,.95)+f'<path d="M62 88h44M50 128h64M62 168h44" {P}/>'),
'split':(A,shell(164,128,1)+shell(150,82,1,-24)+shell(150,174,1,24)+f'<circle cx="74" cy="128" r="17" fill="#fff"/>'),
'pierce':(A,f'<path d="M128 66v36M128 154v36" {P}/><ellipse cx="128" cy="128" rx="20" ry="64" {P}/><path d="M48 128h150M172 100l30 28-30 28" {P}/>'),
'glass':(A,f'<path d="M128 58l58 40-22 90H92L70 98z" {P}/><path d="M128 58l-10 46 28 22-24 26 10 36M118 104L70 98M146 126l40-28" stroke="#fff" stroke-width="8" fill="none" stroke-linejoin="round"/>'),
'armor':(S,f'<path d="M128 54l64 22v44c0 40-28 66-64 82-36-16-64-42-64-82V76z" {P}/><path d="M128 84l36 12v26c0 22-16 38-36 48-20-10-36-26-36-48V96z" fill="#fff"/>'),
'repair':(S,'<path d="M106 60h44v46h46v44h-46v46h-44v-46H60v-44h46z" fill="#fff"/>'),
'dash':(T,f'<path d="M96 66l56 62-56 62M142 66l56 62-56 62" {P}/><path d="M46 98h28M38 128h48M46 158h28" {P}/>'),
'counter':(T,f'<path d="M70 104a64 64 0 11-6 48" {P}/><path d="M56 74l12 34 34-10" {P}/><path d="M136 88l-26 46h30l-14 40" {P}/>'),
'cooldown':(K,f'<path d="M88 58h80M88 198h80M98 58c0 40 60 44 60 70s-60 30-60 70M158 58c0 40-60 44-60 70s60 30 60 70" {P}/><path d="M108 186c4-18 36-18 40 0z" fill="#fff"/>'),
'purge':(K,f'<circle cx="128" cy="128" r="22" fill="#fff"/><circle cx="128" cy="128" r="50" {P}/><path d="M128 44v20M128 192v20M44 128h20M192 128h20M69 69l14 14M173 173l14 14M187 69l-14 14M83 173l-14 14" {P}/>'),
'harvest':(R,f'<rect x="82" y="82" width="92" height="92" rx="12" {P}/><rect x="108" y="108" width="40" height="40" rx="6" fill="#fff"/><path d="M104 82V56M128 82V56M152 82V56M104 200v-26M128 200v-26M152 200v-26M56 104h26M56 128h26M56 152h26M174 104h26M174 128h26M174 152h26" stroke="#fff" stroke-width="10" stroke-linecap="round"/>'),
}
def icons():
    for n,b in UI.items():save(f'UI/{n}.png',doc(128,128,b))
    hx=lambda r:' '.join(f'{128+r*math.sin(math.radians(60*k)):.1f},{128-r*math.cos(math.radians(60*k)):.1f}' for k in range(6))
    for n,(c,b) in PERK.items():
        d=H.lg('p',(0,c,.55),(1,'#0a1228'))+H.glow('g',7)
        g=b.replace('#0a1228','@').replace('#fff',c).replace('@','#0a1228')
        save(f'PerkIcons/{n}.png',doc(256,256,f'<polygon points="{hx(122)}" fill="#070b18"/><polygon points="{hx(114)}" fill="url(#p)" stroke="{c}" stroke-width="7"/><g transform="translate(128 128) scale(.86) translate(-128 -128)"><g filter="url(#g)" opacity=".55">{g}</g>{b}</g>',d))
def mark():
    bolts=''.join(f'<circle cx="{x}" cy="{y}" r="8" fill="#0a0f1e" stroke="#6a7698" stroke-width="3"/>' for x in (34,222) for y in (34,170))
    save('Fx/cover_mark.png',doc(256,204,f'<rect x="12" y="12" width="232" height="180" rx="16" fill="#04070f" opacity=".45"/><rect x="16" y="16" width="224" height="172" rx="14" fill="none" stroke="#7f8cb0" stroke-width="4" stroke-dasharray="26 12" opacity=".55"/><g opacity=".7">{bolts}</g><path d="M70 60l34 22-12 26 40 34M186 58l-22 30 16 24" stroke="#04070f" stroke-width="6" fill="none" opacity=".6"/>'))
if __name__=='__main__':suits();bullets();icons();mark()
