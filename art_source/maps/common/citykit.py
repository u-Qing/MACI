"""第 3–5 關背景共用：載入第 1 關透視引擎、換色、輸出圖層。"""
import types,json,os,math,random
from PIL import Image
def load(rep={}):
    s=open('/home/claude/art/city2.py').read()
    for a,b in rep.items(): s=s.replace(a,b)
    c=types.ModuleType('ck'); exec(compile(s,'ck','exec'),c.__dict__); return c
def fog(c,st):
    def f(y):
        y=max(0,min(1407,y))
        for (a,p),(b,q) in zip(st,st[1:]):
            if y<=b: return c.mix(p,q,(y-a)/(b-a))
    c.fogc=f
def box(c,n,s,xi,z0,z1,bot,top,xo,cu,cv,pal,ps,lit=.2,cap='#000'):
    """有底的漂浮／落地方塊：側牆 W、正面 T（含底面或頂面）"""
    w=c.G(z0); c.mega(w,lambda u,y,o:(s*(xi-o),y,z1-u),z1-z0,bot,top,cu,cv,ps,lit)
    g=c.G(z0); c.mega(g,lambda u,y,o:(s*(xi+u),y,z0-o),xo-xi,bot,top,cu,cv,pal,lit*.8)
    if bot>0: g.poly([(s*xi,bot,z0),(s*xo,bot,z0),(s*xo,bot,z1),(s*xi,bot,z1)],pal[2],line=4)
    if top<0: g.poly([(s*xi,top,z0),(s*xo,top,z0),(s*xo,top,z1),(s*xi,top,z1)],pal[1],line=4)
    return (n+'_w','W',s*xi,[w]),(n+'_f','T',z0,[g])
def out(c,d,sky,defs,mist,extra=()):
    b,sd=sky; D=sd+defs; c.DEFS=f'<radialGradient id="mist"><stop offset="0" stop-color="{mist[0]}" stop-opacity=".6"/><stop offset="1" stop-color="{mist[1]}" stop-opacity="0"/></radialGradient>'
    os.makedirs(d+'/layers',exist_ok=True); [os.remove(d+'/layers/'+f) for f in os.listdir(d+'/layers')]
    os.chdir(d); L=[dict(n='sky',k='S',p=0,im=c.png('t',c.wsvg(b,D)),x=-c.MX,y=-c.MY)]
    for n,k,p,b,g in c.LAY:
        a=c.png('t',c.wsvg(b,D)); a=c.bake(a,c.png('t2',c.wsvg(g,D))) if g else a
        bb=a.split()[3].point(lambda v:255 if v>3 else 0).getbbox()
        if bb: L.append(dict(n=n,k=k,p=p,im=a.crop(bb),x=bb[0]-c.MX,y=bb[1]-c.MY))
    js=[]
    for i,l in enumerate(L): f=f'{i:02d}_{l["n"]}.png'; l['im'].save('layers/'+f); js.append(dict(file=f,kind=l['k'],par=l['p'],x=l['x'],y=l['y'],w=l['im'].width,h=l['im'].height))
    json.dump(js,open('layers/layers.json','w'),indent=0); o=Image.new('RGB',(2560,704)); [o.paste(c.view(L,*v).convert('RGB').resize((1280,704)),(1280*i,0)) for i,v in enumerate(((0,0),(3.5,.4)))]; o.save('views.png'); print(d,len(L),'層')
def tag(c,X,Y,w,h,q,t,dep,bg='#0b1020',ed='#5a63a4'):
    g=c.G(dep); g.raw(f'<rect x="{X}" y="{Y}" width="{w}" height="{h}" fill="{bg}" stroke="#070812" stroke-width="9"/><rect x="{X+8}" y="{Y+8}" width="{w-16}" height="7" fill="{ed}"/>'); g.raw(f'<text x="{X+w/2}" y="{Y+h*.74}" font-family="Noto Sans CJK TC" font-weight="900" font-size="{h*.6}" text-anchor="middle" fill="{q}">{t}</text>',True); g.done()
arc=lambda x0,x1,z0,z1,n=16,b=0:[(x0+(x1-x0)*t+b*math.sin(math.pi*t),z0+(z1-z0)*t) for t in [i/n for i in range(n+1)]]
