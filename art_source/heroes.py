"""三個新角色的分層圖：沿用玩家的骨架，換配色、頭盔、肩甲與面罩。輸出 Resources/Characters/{id}/。"""
import io,math,os,subprocess,sys
from PIL import Image
K='#0a0f22';TAU=math.tau
def _st(s):return ''.join(f'<stop offset="{x[0]}" stop-color="{x[1]}" stop-opacity="{x[2] if len(x)>2 else 1}"/>' for x in s)
lg=lambda i,*s,v=True:f'<linearGradient id="{i}" x1="0" y1="0" x2="{0 if v else 1}" y2="{1 if v else 0}">{_st(s)}</linearGradient>'
rg=lambda i,*s:f'<radialGradient id="{i}">{_st(s)}</radialGradient>'
def rim(i,c,d=2.5,b=7,op=.75):
    """和原本的特務相同：一圈實線亮邊，外面再加光暈，在深色地板上才看得清楚。"""
    return f'<filter id="{i}" x="-20%" y="-20%" width="140%" height="140%"><feMorphology in="SourceAlpha" operator="dilate" radius="{d}" result="m"/><feFlood flood-color="{c}"/><feComposite in2="m" operator="in" result="o"/><feGaussianBlur in="o" stdDeviation="{b}" result="h"/><feComponentTransfer in="h" result="h2"><feFuncA type="linear" slope="{op}"/></feComponentTransfer><feMerge><feMergeNode in="h2"/><feMergeNode in="o"/><feMergeNode in="SourceGraphic"/></feMerge></filter>'
glow=lambda i,d:f'<filter id="{i}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="{d}" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>'
sn=lambda p,o=0.:math.sin(TAU*(p+o))
G=lambda x,y,r,b,cx=128,cy=128:f'<g transform="translate({x:.2f} {y:.2f}) rotate({r:.2f} {cx} {cy})">{b}</g>'
S=lambda w=4:f'stroke="{K}" stroke-width="{w}"'
exec(open('player_src.py').read())
HERO={
'agent':dict(map={},extra='',back='',visor=('#c8feff','#19d9ff','#0a5cc0')),
'phantom':dict(map={'#3c5ca4':'#6a4aa8','#22356e':'#38235f','#111a38':'#190e30','#f4faff':'#e9dcff','#9db6da':'#9a7fd0','#42557c':'#4a3576','#ff6cb8':'#5af2e0','#a8156b':'#0f7f86','#ffb0d8':'#c8fff6','#ff5fb0':'#5af2e0','#25e6ff':'#c79bff','#1b2a55':'#2a1850','#34508c':'#4b2f86','#8fa9cf':'#a893d8','#33457c':'#46307a','#141c3c':'#1c1034','#1b2547':'#261644','#2c437f':'#4b2f86','#1a2650':'#2a1850','#2a3a6c':'#5a3f92','#5a6ea4':'#8a70c0'},
  extra=f'<path d="M80 60L62 14l36 24z M176 60l18-46-36 24z" fill="#6a4aa8" {S()}/><path d="M80 48l-9-22 18 13zM176 48l9-22-18 13z" fill="#c79bff"/>',back='',visor=('#ffe9ff','#c77bff','#5a1cc0')),
'breaker':dict(map={'#3c5ca4':'#a8603a','#22356e':'#6e3320','#111a38':'#34140c','#f4faff':'#ffe6c4','#9db6da':'#d59a5a','#42557c':'#7a4420','#ff6cb8':'#ffcf4a','#a8156b':'#a8640a','#ffb0d8':'#fff0b0','#ff5fb0':'#ffcf4a','#25e6ff':'#ff8a3c','#1b2a55':'#4a2010','#34508c':'#8c4a28','#8fa9cf':'#d8b08c','#33457c':'#6b3a24','#141c3c':'#2c120a','#1b2547':'#3c1c10','#2c437f':'#7a4424','#1a2650':'#40200f','#2a3a6c':'#8a4c2a','#5a6ea4':'#c08a5a'},
  extra=f'<path d="M108 34h40l-6-22h-28z" fill="#ffcf4a" {S()}/><path d="M34 158q-2-46 46-40l6 34q-26 18-52 6z M222 158q2-46-46-40l-6 34q26 18 52 6z" fill="#d59a5a" {S(5)}/><path d="M44 138q12-12 30-10M212 138q-12-12-30-10" stroke="#fff0d0" stroke-width="5" fill="none"/><circle cx="58" cy="146" r="6" fill="#7a4420" {S(3)}/><circle cx="198" cy="146" r="6" fill="#7a4420" {S(3)}/>',back='',visor=('#fff3c0','#ff9a2e','#c03a0a'),wide=1.08),
'hunter':dict(map={'#3c5ca4':'#4a8a5a','#22356e':'#245238','#111a38':'#0c2418','#f4faff':'#e4ffe0','#9db6da':'#86b488','#42557c':'#365a40','#ff6cb8':'#d8f04a','#a8156b':'#6e8a10','#ffb0d8':'#f6ffc0','#ff5fb0':'#d8f04a','#25e6ff':'#7dffa0','#1b2a55':'#16402a','#34508c':'#2f6a44','#8fa9cf':'#9cc8a4','#33457c':'#2c5a3c','#141c3c':'#0e2417','#1b2547':'#143020','#2c437f':'#2f6a44','#1a2650':'#16402a','#2a3a6c':'#34704a','#5a6ea4':'#8ab890'},
  extra=f'<path d="M66 92q-2-74 62-78 64 4 62 78-10-40-62-42-52 2-62 42z" fill="#2f6a44" {S(5)}/><path d="M80 52q18-24 48-26" stroke="#c0ffd0" stroke-width="5" fill="none" opacity=".7" stroke-linecap="round"/>',back='',visor=('#f4ffd0','#9dff3c','#2a8a10'),scope=1),
}
def recolor(t,m):
    for a,b in m.items():t=t.replace(a,'@'+b[1:])
    return t.replace('@','#')
def render(svg,box='0 0 256 256',px=256):
    doc=f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{box}" width="{px}" height="{px}">{svg}</svg>'
    r=subprocess.run(['rsvg-convert'],input=doc.encode(),capture_output=True)
    if r.returncode or r.stderr:raise SystemExit(r.stderr.decode()[:300])
    return Image.open(io.BytesIO(r.stdout)).convert('RGBA')
def fit(defs,x,margin=5):
    """姿勢圖超出 256×256 時移回來，放不下才縮小，角、肩甲與天線才不會被切掉。"""
    a=render(f'<defs>{defs}</defs>{x}','-128 -128 512 512',512).getchannel('A').point(lambda v:255 if v>150 else 0)
    x0,y0,x1,y1=(v-128 for v in a.getbbox());k=min(1,(256-2*margin)/max(x1-x0,y1-y0))
    cx,cy=(x0+x1)/2,(y0+y1)/2;w,h=(x1-x0)*k/2,(y1-y0)*k/2
    nx=min(max(cx,margin+w),256-margin-w);ny=min(max(cy,margin+h),256-margin-h)
    return f'<g transform="translate({nx:.2f} {ny:.2f}) scale({k:.4f}) translate({-cx:.2f} {-cy:.2f})">{x}</g>'
def draw(h,out):
    H=HERO[h]
    defs=recolor(PD,H['map'])+rim('r2','#54607f',2,3,.4)
    def b(p,a,arms=True):
        t=recolor(player(p,a,arms),H['map']);e=G(0,-abs(sn(p))*4*a,0,H['extra']);i=t.rindex('</g>')
        t=t[:i]+e+'</g>';w=H.get('wide',1)
        return f'<g transform="translate({128*(1-w):.1f} 0) scale({w} 1)">{t}</g>' if w!=1 else t
    v=H['visor'];vis=lg('nv',(0,v[0]),(.45,v[1]),(1,v[2]))
    face=visor('url(#nv)')
    if H.get('scope'):face+=f'<circle cx="150" cy="90" r="17" fill="{K}"/><circle cx="150" cy="90" r="12" fill="{v[1]}" filter="url(#g)"/><circle cx="150" cy="90" r="5" fill="#fff"/>'
    n='player';j={n:b(0,0),n+'_face':face,**{f'{n}_move_{k}':b(k/6,1) for k in range(6)},
      n+'_dodge':f'<g opacity=".28">{G(-26,6,12,b(0,0,False))}</g><g opacity=".5">{G(-13,3,12,b(0,0,False))}</g>'+G(6,0,14,b(.2,1)+face),
      n+'_down':G(0,26,78,b(0,0).replace('url(#r)','url(#r2)')+'<path d="M96 84h64" stroke="#44537a" stroke-width="9" stroke-linecap="round"/>',128,140),'portrait':b(0,0)+face}
    for k in ('player_dodge','player_down'):j[k]=fit(defs+vis,j[k])
    os.makedirs(f'{out}/{h}',exist_ok=True)
    for k,x in j.items():
        render(f'<defs>{defs}{vis}</defs>{x}').save(f'{out}/{h}/{k}.png')
    # HUD 頭像：六角框內放大頭部
    hx=lambda r:' '.join(f'{128+r*math.cos(math.radians(90+60*k)):.1f},{128+r*math.sin(math.radians(90+60*k)):.1f}' for k in range(6))
    c=RING[h]
    svg=f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" width="256" height="256"><defs>{defs}{vis}{lg("abg",(0,c[1]),(1,"#0a1020"))}<clipPath id="hx"><polygon points="{hx(104)}"/></clipPath></defs><polygon points="{hx(118)}" fill="#070b18" stroke="{c[0]}" stroke-width="7"/><polygon points="{hx(104)}" fill="url(#abg)"/><g clip-path="url(#hx)"><g transform="translate(128 206) scale(1.29) translate(-128 -128)">{j["portrait"]}</g></g><polygon points="{hx(104)}" fill="none" stroke="{c[0]}" stroke-width="3" opacity=".5"/></svg>'
    subprocess.run(['rsvg-convert','-o',f'{out}/{h}/avatar.png'],input=svg.encode(),check=True)
RING={'agent':('#3debff','#1d6fa8'),'phantom':('#c79bff','#5a3a9a'),'breaker':('#ff9a3c','#9a4a20'),'hunter':('#7dffa0','#2a7a4a')}
if 0:pass
if __name__=='__main__':
    out=sys.argv[1]
    for h in HERO:draw(h,out)
    names=['portrait','player','player_move_1','player_move_4','avatar','player_down']
    o=Image.new('RGBA',(256*6,256*4),(20,26,48,255))
    for y,h in enumerate(HERO):
        for x,n in enumerate(names):o.alpha_composite(Image.open(f'{out}/{h}/{n}.png').convert('RGBA'),(x*256,y*256))
    o.convert('RGB').save('sheet.png')
