import math,os,subprocess
R=os.path.abspath('../Assets/_Project')
OUT=R+'/Art/Game'
def svg(n,sub,size,px,defs,body):
    d=f'{OUT}/{sub}' if not sub.startswith('RES') else R+'/Resources/SkillIcons'
    os.makedirs(d,exist_ok=True); os.makedirs('svg',exist_ok=True)
    s=f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {size} {size}" width="{px}" height="{px}"><defs>{defs}</defs>{body}</svg>'
    f=f'svg/{n}.svg'; open(f,'w').write(s)
    subprocess.run(['rsvg-convert','-w',str(px),'-h',str(px),f,'-o',f'{d}/{n}.png'],check=True)
def lg(i,*st,v=True):
    return f'<linearGradient id="{i}" x1="0" y1="0" x2="{0 if v else 1}" y2="{1 if v else 0}">'+''.join(f'<stop offset="{o}" stop-color="{c}"/>' for o,c in st)+'</linearGradient>'
def rg(i,*st,cx=.5,cy=.5,r=.5):
    return f'<radialGradient id="{i}" cx="{cx}" cy="{cy}" r="{r}">'+''.join(f'<stop offset="{o}" stop-color="{c}" stop-opacity="{a}"/>' for o,c,a in st)+'</radialGradient>'
def rim(i,c,d=2.5,b=7,op=.75):
    return f'''<filter id="{i}" x="-20%" y="-20%" width="140%" height="140%"><feMorphology in="SourceAlpha" operator="dilate" radius="{d}" result="m"/><feFlood flood-color="{c}"/><feComposite in2="m" operator="in" result="o"/><feGaussianBlur in="o" stdDeviation="{b}" result="h"/><feComponentTransfer in="h" result="h2"><feFuncA type="linear" slope="{op}"/></feComponentTransfer><feMerge><feMergeNode in="h2"/><feMergeNode in="o"/><feMergeNode in="SourceGraphic"/></feMerge></filter>'''
def glow(i,b=4): return f'<filter id="{i}" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="{b}" result="h"/><feMerge><feMergeNode in="h"/><feMergeNode in="h"/><feMergeNode in="SourceGraphic"/></feMerge></filter>'
def poly(cx,cy,r,n,rot=0): return ' '.join(f'{cx+r*math.cos(math.radians(rot+360*k/n)):.1f},{cy+r*math.sin(math.radians(rot+360*k/n)):.1f}' for k in range(n))
K='#0a0f22'
# ---------- 玩家 ----------
svg('gun','Player',256,256,lg('m',(0,'#3e5078'),(.5,'#dfeaff'),(1,'#3e5078'))+rim('r','#25e6ff',2,5)+glow('g',4),
 f'''<g filter="url(#r)" stroke-linejoin="round"><path d="M110 100h112l8 8v8H110z M110 156h112l8-8v-8H110z" fill="url(#m)" stroke="{K}" stroke-width="4"/>
 <path d="M22 112l18-14h74l14 12v36l-14 12H40l-18-14z" fill="#34508c" stroke="{K}" stroke-width="5"/><path d="M34 116l10-8h62l8 8v24l-8 8H44l-10-8z" fill="url(#m)"/><path d="M56 106v44M70 106v44" stroke="{K}" stroke-width="5"/></g>
 <rect x="108" y="122" width="108" height="12" rx="6" fill="#25e6ff" filter="url(#g)"/><circle cx="92" cy="128" r="9" fill="#ff5fb0" filter="url(#g)"/>''')
# ---------- 子彈、核心、準星 ----------
def orb(n,c1,c2,inner):
    svg(n,'Combat',128,128,rg('h',(0,c2,.95),(.45,c2,.55),(1,c2,0))+rg('c',(0,'#fff',1),(.45,'#fff',1),(.8,c1,1),(1,c2,1)),f'<circle cx="64" cy="64" r="64" fill="url(#h)"/><circle cx="64" cy="64" r="34" fill="url(#c)"/>{inner}')
orb('bullet_player','#8ffcff','#12c8ff','')
orb('bullet_enemy','#ffb0f0','#ff2fa8',f'<circle cx="64" cy="64" r="35" fill="none" stroke="#5a0840" stroke-width="4"/>')
orb('bullet_boss','#ffd98a','#ff6a1a',f'<circle cx="64" cy="64" r="35" fill="none" stroke="#5c1400" stroke-width="4"/><polygon points="{poly(64,64,17,4,0)}" fill="#ff6a1a"/>')
svg('energy_core','Combat',128,128,lg('y',(0,'#fff6b0'),(.5,'#ffd21f'),(1,'#e07a00'))+rim('r','#ffe14a',2,5)+glow('g',3),
 f'<g filter="url(#r)"><rect x="26" y="26" width="76" height="76" rx="12" fill="url(#y)" stroke="#4a2600" stroke-width="5"/><rect x="44" y="44" width="40" height="40" rx="6" fill="#4a2600"/></g><rect x="51" y="51" width="26" height="26" rx="4" fill="#fffbe0" filter="url(#g)"/>')
svg('crosshair','Combat',128,128,glow('g',2.5),
 f'<g filter="url(#g)" fill="none" stroke="#7ffbff" stroke-width="6" stroke-linecap="round">{"".join(f"<path transform=%srotate({a} 64 64)%s d=%sM64 14v20M84 24A45 45 0 0 1 104 44%s/>"%(chr(34),chr(34),chr(34),chr(34)) for a in (0,90,180,270))}</g><circle cx="64" cy="64" r="5" fill="#fff"/>')
# ---------- 技能圖示 ----------
def icon(n,c,d,g):
    svg(n,'RES',256,256,lg('bg',(0,d),(1,'#080c1e'))+lg('gl',(0,'#fff'),(1,c))+glow('g',5)+glow('g1',3),
    f'<polygon points="{poly(128,128,116,6,30)}" fill="url(#bg)" stroke="{c}" stroke-width="8" stroke-linejoin="round" filter="url(#g1)"/><polygon points="{poly(128,128,100,6,30)}" fill="none" stroke="{c}" stroke-width="2.5" opacity=".5"/><g filter="url(#g)" stroke-linejoin="round" stroke-linecap="round">{g}</g>')
bolt=lambda x,y,s,f:f'<path transform="translate({x} {y}) scale({s})" d="M10-46L-26 8H-3L-12 46 26-10H3z" fill="{f}"/>'
icon('skill_shockwave','#2fe0ff','#0d4a66','<circle cx="128" cy="128" r="17" fill="#fff"/>'+''.join(f'<path transform="rotate({a} 128 128)" d="M{128-r*.64:.1f} {128-r*.77:.1f}A{r} {r} 0 0 1 {128+r*.64:.1f} {128-r*.77:.1f}" fill="none" stroke="url(#gl)" stroke-width="{w}"/>' for r,w in ((36,9),(56,9),(76,8)) for a in (0,90,180,270)).replace('url(#gl)','#9ff3ff'))
icon('skill_shield','#4f8dff','#16307a','<path d="M128 58q28 20 58 20 2 78-58 118-60-40-58-118 30 0 58-20z" fill="#1c3fa8" stroke="url(#gl)" stroke-width="10"/>'+bolt(128,126,.95,'#e8f2ff'))
icon('skill_overload','#ff4f9a','#6a0f40',''.join(f'<path d="M{x} 182l-0-60 0 0" fill="none"/>' for x in ())+bolt(128,128,1.5,'url(#gl)')+'<path d="M58 118l14-16 14 16M58 146l14-16 14 16M170 118l14-16 14 16M170 146l14-16 14 16" fill="none" stroke="#ffc1da" stroke-width="9"/>')
icon('skill_armor','#4dffa0','#0c5236','<path d="M84 70l26 12q18 12 36 0l26-12 24 26-18 24v52q-22 20-50 22-28-2-50-22v-52L60 96z" fill="#0f7a4d" stroke="url(#gl)" stroke-width="9"/><path d="M128 118v48M104 142h48" stroke="#fff" stroke-width="13"/>')
icon('skill_power','#ffb02e','#6a3a06','<path d="M128 54l54 54h-28v30h-52v-30H74z" fill="url(#gl)"/><path d="M102 156h52M102 178h52M110 199h36" stroke="#ffd58a" stroke-width="11"/>')
icon('skill_magnet','#b57bff','#3f1680','<path d="M72 86v42a56 56 0 0 0 112 0V86h-34v42a22 22 0 0 1-44 0V86z" fill="#8a3df0" stroke="#f0e2ff" stroke-width="7"/><path d="M72 106h34V86H72zM150 106h34V86h-34z" fill="#fff"/><path d="M89 70V58M167 70V58M128 112l13 13-13 13-13-13z" stroke="#ffe14a" stroke-width="8" fill="#ffe14a"/>')
