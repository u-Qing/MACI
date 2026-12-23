import math,random,subprocess,os
exec(open('gen.py').read())  # 先執行 gen3.py（主選單背景會用到角色圖）
TAU=math.tau
orb('bullet_sniper','#fff3a0','#ffc21a',f'<circle cx="64" cy="64" r="35" fill="none" stroke="#5c3a00" stroke-width="4"/><path d="M64 48v32M48 64h32" stroke="#c97a00" stroke-width="5"/>')
# ---------- 場景 ----------
def raw(n,w,h,defs,body,sub='Level'):
    d=f'{OUT}/{sub}';os.makedirs(d,exist_ok=True)
    f=f'svg/{n}.svg';open(f,'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}"><defs>{defs}</defs>{body}</svg>')
    subprocess.run(['rsvg-convert',f,'-o',f'{d}/{n}.png'],check=True)
random.seed(3)
# 關卡 1：高架橋路面（4×4 單位，可無縫拼接）
b='<rect width="512" height="512" fill="#0d1020"/>'
for i in range(2):
    for j in range(2):
        c=['#11152a','#0f1326','#101428','#12162c'][i*2+j]
        b+=f'<rect x="{i*256+3}" y="{j*256+3}" width="250" height="250" rx="6" fill="{c}" stroke="#1c2344" stroke-width="2"/>'
        for x,y in((18,18),(238,18),(18,238),(238,238)): b+=f'<circle cx="{i*256+x}" cy="{j*256+y}" r="4" fill="#232b52"/>'
b+='<path d="M0 128h70l20 20h92l20-20h108l24-24h84l22 24h72" fill="none" stroke="#2a3a86" stroke-width="3" opacity=".75"/><path d="M128 256v60l22 22v70l-22 22v82M128 0v40l-20 20v96l20 20v80" fill="none" stroke="#4a2a80" stroke-width="3" opacity=".65"/>'
b+='<g fill="#3f5bd0" opacity=".8"><circle cx="182" cy="148" r="5"/><circle cx="334" cy="104" r="5"/><circle cx="150" cy="408" r="5"/></g><g fill="#171d3a">'+''.join(f'<path d="M{300+k*34} 330h18l-24 60h-18z"/>' for k in range(5))+'</g>'
raw('floor_l1',512,512,'',b)
# 關卡 2：資料中心高架地板
b='<rect width="512" height="512" fill="#061417"/>'
for i in range(4):
    for j in range(4):
        x,y=i*128,j*128
        b+=f'<rect x="{x+2}" y="{y+2}" width="124" height="124" rx="4" fill="{"#0a1d20" if (i+j)%2 else "#0b2023"}" stroke="#113438" stroke-width="2"/>'
        if (i*3+j)%4==1: b+=''.join(f'<rect x="{x+22+k*16}" y="{y+22}" width="7" height="84" rx="3" fill="#051012"/>' for k in range(6))
b+='<path d="M0 320h108l20-20h104l24 24h120l20-20h60l16 16h40" fill="none" stroke="#13695f" stroke-width="4" opacity=".7"/><path d="M320 0v92l20 20v120l-20 20v260" fill="none" stroke="#155a86" stroke-width="3" opacity=".6"/><g fill="#2be0b8" opacity=".7"><circle cx="128" cy="300" r="5"/><circle cx="340" cy="112" r="5"/><circle cx="256" cy="324" r="5"/></g>'
raw('floor_l2',512,512,'',b)
def wall(n,c1,c2,lite,gl):
    raw(n,128,128,lg('w',(0,c1),(1,c2))+glow('g',3),f'<rect width="128" height="128" fill="{K}"/><rect x="5" y="5" width="118" height="118" rx="10" fill="url(#w)"/><rect x="5" y="5" width="118" height="118" rx="10" fill="none" stroke="{lite}" stroke-width="3" opacity=".7"/><rect x="28" y="28" width="72" height="72" rx="8" fill="{K}" opacity=".55"/><rect x="42" y="42" width="44" height="44" rx="6" fill="{gl}" opacity=".7"/><rect x="50" y="50" width="28" height="28" rx="4" fill="#fff" opacity=".22"/>{"".join(f"<circle cx={chr(34)}{x}{chr(34)} cy={chr(34)}{y}{chr(34)} r={chr(34)}4{chr(34)} fill={chr(34)}{lite}{chr(34)}/>" for x in (17,111) for y in (17,111))}')
wall('wall_l1','#4a2f96','#241556','#a986ff','#9a4dff')
wall('wall_l2','#12695f','#07332f','#5cf0cf','#1fe0b0')
raw('doorway',256,256,'','<rect width="256" height="256" fill="#12162a"/>'+''.join(f'<path d="M{k*64-64} 256L{k*64+64} 0h26L{k*64-38} 256z" fill="#1b2140"/>' for k in range(6))+'<path d="M0 3h256M0 253h256" stroke="#3a4a9a" stroke-width="5"/>')
# 閘門：白灰色，顏色由 Gate 的開／關色決定
raw('gate',128,512,glow('g',6)+lg('p',(0,'#fff'),(1,'#9aa'),v=False),'<rect x="52" y="0" width="24" height="512" fill="#fff" opacity=".35"/>'+''.join(f'<rect x="20" y="{y}" width="88" height="16" rx="8" fill="#fff" filter="url(#g)"/>' for y in range(56,480,48))+'<path d="M8 0h112v34l-18 14H26L8 34z M8 512h112v-34l-18-14H26L8 478z" fill="url(#p)" stroke="#444" stroke-width="4"/><path d="M40 16h48M40 496h48" stroke="#333" stroke-width="8"/>')
random.seed(5)
led=''
for r in range(8):
    y=26+r*42
    led+=f'<rect x="20" y="{y}" width="152" height="34" rx="4" fill="#0b1830" stroke="#24406e" stroke-width="2"/>'+''.join(f'<rect x="{30+k*9}" y="{y+9}" width="5" height="16" fill="#16294c"/>' for k in range(8))+''.join(f'<circle cx="{118+k*15}" cy="{y+17}" r="4.5" fill="{random.choice(["#39ffb0","#39ffb0","#2fb4ff","#ffc53d","#1a2f55"])}" filter="url(#g)"/>' for k in range(4))
raw('server_rack',192,384,glow('g',2.5)+lg('w',(0,'#3a6ad0'),(1,'#14275c')),f'<rect x="2" y="2" width="188" height="380" rx="12" fill="{K}"/><rect x="6" y="6" width="180" height="372" rx="10" fill="url(#w)" stroke="#6ea4ff" stroke-width="3"/><rect x="14" y="18" width="164" height="346" rx="6" fill="#060d1e"/>{led}')
# ---------- 介面（九宮格） ----------
def ui(n,s,defs,body): raw(n,s,s,defs,body,'UI')
ch=lambda a,b,c:f'M{a+c} {a}H{b}V{b-c}L{b-c} {b}H{a}V{a+c}z'
ui('ui_button',128,lg('b',(0,'#1c6f9e'),(.5,'#114a74'),(1,'#0a2c4c'))+glow('g',3),f'<path d="{ch(8,120,22)}" fill="url(#b)" stroke="#2fe0ff" stroke-width="4" filter="url(#g)"/><path d="{ch(17,111,17)}" fill="none" stroke="#9ff3ff" stroke-width="1.5" opacity=".45"/><path d="M8 52V30L30 8H52M120 76V98L98 120H76" fill="none" stroke="#c9fbff" stroke-width="6"/>')
ui('ui_frame',128,glow('g',2.5),'<g fill="none" filter="url(#g)"><rect x="6" y="6" width="116" height="116" stroke="#2c86c8" stroke-width="2.5"/><path d="M6 36V6H36M92 6H122V36M122 92V122H92M36 122H6V92" stroke="#5cf0ff" stroke-width="6"/></g>')

# ---------- 主選單背景（2560×1080，16:9 時裁掉左右） ----------
random.seed(11)
def inner(n):
    t=open(f'svg/{n}.svg').read();a=t.index('<defs>')+6;b=t.index('</defs>');d=t[a:b];body=t[b+7:t.rindex('</svg>')]
    import re
    ids=re.findall(r'id="([^"]+)"',d)
    for q in set(ids):
        d=d.replace(f'id="{q}"',f'id="{n}_{q}"')
        d=d.replace(f'url(#{q})',f'url(#{n}_{q})');body=body.replace(f'url(#{q})',f'url(#{n}_{q})')
    return d,body
def city(base,hmin,hmax,wmin,wmax,fill,win,p):
    o='';x=-20
    while x<2580:
        w=random.randint(wmin,wmax);h=random.randint(hmin,hmax);o+=f'<rect x="{x}" y="{base-h}" width="{w}" height="{h}" fill="{fill}"/>'
        if random.random()<.35:o+=f'<rect x="{x+w//2-2}" y="{base-h-46}" width="4" height="46" fill="{fill}"/><circle cx="{x+w//2}" cy="{base-h-46}" r="4" fill="#ff4f7a"/>'
        for yy in range(base-h+16,base-10,22):
            for xx in range(x+10,x+w-12,18):
                if random.random()<p:o+=f'<rect x="{xx}" y="{yy}" width="8" height="11" fill="{random.choice(win)}" opacity="{random.uniform(.35,.95):.2f}"/>'
        x+=w+random.randint(-6,10)
    return o
grid=''.join(f'<path d="M{1280+k*46} 742L{1280+k*300} 1080"/>' for k in range(-28,29))+''.join(f'<path d="M0 {742+338*(i/13)**1.9:.1f}H2560"/>' for i in range(14))
common=lg('sky',(0,'#05030f'),(.45,'#1a0b3a'),(.7,'#5a1666'),(.8,'#0a0620'))+lg('gnd',(0,'#1b0a3c'),(1,'#05030f'))+rg('sun',(0,'#ff5fc0',.95),(.5,'#b02bd8',.5),(1,'#5a1666',0))+rg('dk',(0,'#04030c',.86),(.6,'#04030c',.6),(1,'#04030c',0))+glow('g',3)
back='<rect width="2560" height="1080" fill="url(#sky)"/>'+''.join(f'<circle cx="{random.randint(0,2560)}" cy="{random.randint(0,420)}" r="{random.choice([1,1,1.6,2.2])}" fill="#cfe6ff" opacity="{random.uniform(.2,.8):.2f}"/>' for _ in range(170))+'<circle cx="1280" cy="640" r="520" fill="url(#sun)"/>'+city(742,160,430,70,150,'#150a33',['#7a3cff','#ff4fa8'],.10)+city(742,70,270,60,130,'#0a0620',['#25e6ff','#ffd23f','#ff5fb0'],.16)+'<rect y="742" width="2560" height="338" fill="url(#gnd)"/><g stroke="#c43cff" stroke-width="2.5" opacity=".7" filter="url(#g)">'+grid+'</g><path d="M0 742H2560" stroke="#ff8fe0" stroke-width="4" filter="url(#g)"/>'
dark='<ellipse cx="1280" cy="520" rx="760" ry="520" fill="url(#dk)"/>'
d1,b1=inner('player_full');d2,b2=inner('neuron_core_full');d3,b3=inner('packet_blocker_full');d4,b4=inner('trojan_horse_full');d5,b5=inner('zombie_process_full')
put=lambda b,x,y,k:f'<g transform="translate({x} {y}) scale({k})">{b}</g>'
raw('bg_menu',2560,1080,common+d1+d2+d3+d4+d5,back+dark+put(b2,1770,150,.72)+put(b3,1660,660,.85)+put(b4,1945,735,1.0)+put(b5,1810,800,.95)+put(b1,400,480,2.1),'UI')
raw('bg_select',2560,1080,common,back+'<rect width="2560" height="1080" fill="#04030c" opacity=".62"/>','UI')
