# 由各關 level.py 以 exec 載入；先設定 PAL（金屬換色）、Z、COL、BASE、BOX（左,上,寬,高）、holes、glass、DARK、OUTD
import sys,ast,re,os,json; os.chdir('/home/claude/art'); sys.path.insert(0,'/home/claude/art')
import numpy as np
SRC0='434a7a 7580c0 262b4a 30365a 3a4170 4a5186 8590d0 5a63a4 a6b0ea 3b4177 343b6a 6f7bc0 98a3e0 6a74ae 1a1d36 111327 171a30 1b1f38 232848 262b48 4a5384 2c3258 1c2038 0d1226 3a4168'.split()
_s=open('level2.py').read(); _l=_s.split('\n'); _need={'T','cub','slab','side','rail','LED','pylon','gate','HB','gp','glassd','holed'}; _c=[]
for n in ast.parse(_s).body:
    nm=n.name if isinstance(n,ast.FunctionDef) else n.targets[0].id if isinstance(n,ast.Assign) and isinstance(n.targets[0],ast.Name) else None
    if nm in _need: _c.append('\n'.join(_l[n.lineno-1:n.end_lineno]))
_c='\n'.join(_c)
for a,b in zip(SRC0,PAL.split()): _c=_c.replace('#'+a,'#'+b)
M_=dict(zip(SRC0,PAL.split())); m_=lambda k:'#'+M_[k]
und=flo=wal=gl=top=''; exec(_c); ANIM={}
C_=lambda x,y,r,f='none',e='':f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.0f}" fill="{f}" {e}/>'
RG=lambda x,y,r,c,w,o=1,da='':C_(x,y,r,'none',f'stroke="{c}" stroke-width="{w}" opacity="{o}"'+(f' stroke-dasharray="{da}"' if da else ''))
HX=lambda x,y,r:'M'+'L'.join(f'{x+r*math.cos(math.radians(60*k+30)):.0f} {y+r*math.sin(math.radians(60*k+30)):.0f}' for k in range(6))+'Z'
AT=lambda x,y,b,s=1,a=0:f'<g transform="translate({x} {y}) rotate({a}) scale({s})">{b}</g>'
MONO='DejaVu Sans Mono'
defs=''.join(f'<linearGradient id="f{i}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{a}"/><stop offset=".5" stop-color="{b}"/><stop offset="1" stop-color="{c}"/></linearGradient><radialGradient id="p{i}"><stop offset="0" stop-color="{COL[i]}" stop-opacity=".26"/><stop offset=".55" stop-color="{COL[i]}" stop-opacity=".09"/><stop offset="1" stop-color="{COL[i]}" stop-opacity="0"/></radialGradient>' for i,(a,b,c) in enumerate(BASE))
defs+=''.join(f'<clipPath id="z{i}"><rect x="{a}" y="{b}" width="{c-a}" height="{e-b}"/></clipPath>' for i,(a,b,c,e) in enumerate(Z))
defs+=f'<mask id="k" maskUnits="userSpaceOnUse" x="{BOX[0]}" y="{BOX[1]}" width="{BOX[2]}" height="{BOX[3]}"><rect x="{BOX[0]}" y="{BOX[1]}" width="{BOX[2]}" height="{BOX[3]}" fill="#fff"/>'+''.join(D(gp(*g),'#000') for g in glass)+''.join(f'<g transform="translate({x} {y}) scale({a} {b})">{D(HB,"#000")}</g>' for x,y,a,b in holes)+'</mask>'
defs+=f'<clipPath id="hc"><path d="{HB}"/></clipPath><mask id="hw"><rect x="-50" y="-50" width="520" height="320" fill="#fff"/><g transform="translate(6 36)">{D(HB,"#000")}</g></mask>'
def floor(i,kind='tile',n=200):
    x0,y0,x1,y1=Z[i]; hi,dk=mix(BASE[i][0],'#ffffff',.10),mix(BASE[i][2],'#000000',.45); d=R(x0,y0,x1-x0,y1-y0,f'url(#f{i})'); c=COL[i]
    if kind=='stone':
        for k,y in enumerate(range(y0,y1,150)):
            x=x0-(k%2)*130
            while x<x1:
                w=ch([200,260,320]); a=max(x,x0); b=min(x+w,x1); h=min(150,y1-y)
                if b-a>12: d+=R(a+4,y+4,b-a-8,h-8,ch([hi,BASE[i][0],dk,BASE[i][1]]),f'opacity="{U(.12,.4):.2f}"')+R(a+4,y+4,b-a-8,5,hi,'opacity=".5"')+R(a,y,5,h,dk)+R(a,y,b-a,5,dk)
                if rnd()<.12 and b-a>150: d+=crack(a+60,y+60,4)
                x+=w
    else:
        for x in range(x0,x1,n):
            for y in range(y0,y1,n):
                q=rnd(); w_,h_=min(n,x1-x),min(n,y1-y)
                if q<.22: d+=R(x+8,y+8,w_-16,h_-16,'#000',f'opacity="{U(.08,.2):.2f}"')
                elif q<.34: d+=R(x+8,y+8,w_-16,h_-16,'#fff',f'opacity="{U(.02,.045):.3f}"')
                elif q<.43 and kind=='tile': d+=''.join(R(x+34,y+36+k*24,n-68,9,dk)+R(x+34,y+45+k*24,n-68,2,hi) for k in range(6))
                elif q<.5 and kind=='crystal': d+=D(f'M{x+30} {y+n-40}L{x+n-60} {y+30}h34L{x+64} {y+n-40}z','#cfe8ff','opacity=".05"')
                d+=''.join(C_(x+a,y+b,4.5,dk) for a in (18,n-18) for b in (18,n-18))
            d+=R(x-3,y0,6,y1-y0,dk)+R(x+3,y0,2,y1-y0,hi,'opacity=".6"')
        for y in range(y0,y1,n): d+=R(x0,y-3,x1-x0,6,dk)+R(x0,y+3,x1-x0,2,hi,'opacity=".6"')
    for _ in range(int((x1-x0)*(y1-y0)/9e3)): d+=R(U(x0,x1),U(y0,y1),U(2,8),2,ch([hi,dk]),'opacity=".5"')
    d+=R(x0+26,y0+26,x1-x0-52,y1-y0-52,'none',f'stroke="{c}" stroke-width="7" opacity=".28"')
    for x,y,a,b in ((x0,y0,1,1),(x1,y0,-1,1),(x0,y1,1,-1),(x1,y1,-1,-1)): d+=L(f'M{x+a*50} {y+b*210}V{y+b*50}H{x+a*210}',c,16,.5)
    return d
def clip(i,s): return f'<g clip-path="url(#z{i})">{s}</g>'
def solid(x0,x1,y0,y1,c):
    global wal,gl
    wal+=R(x0,y0,x1-x0,y1-y0,m_('262b48'),S())+R(x0,y0,x1-x0,26,m_('4a5186'))+R(x0,y0,x1-x0,7,m_('8590d0'))+R(x0,y1-14,x1-x0,14,m_('111327'))
    for x in range(int(x0)+40,int(x1)-90,150): wal+=R(x,y0+44,100,y1-y0-76,m_('30365a'),S(5))+R(x+10,y0+52,80,6,m_('6a74ae'))
    gl+=R(x0,y1-20,x1-x0,6,c)
def stack(y,up,dn,gx,cu,cd):
    """上下兩區共用的 200px 橫牆；up/dn=(x0,x1)，gx=閘門左緣"""
    for a,b in ((up[0],gx),(gx+400,up[1])): slab(a,b,y,c=cu)
    for a,b in ((dn[0],gx),(gx+400,dn[1])): solid(a,b,y+40,y+200,cd)
def door(x,y0,y1,s,t,c1,c2,c3,fs=86):
    """側牆大門；s=1 在左牆、-1 在右牆"""
    global wal,gl
    x_=x if s>0 else x-40; wal+=D(f'M{x_-20} {y0}h260v{y1-y0}h-260z',mix(c1,'#000000',.6),S(14)); h=(y1-y0-120)/2
    for k in (0,1): wal+=D(f'M{x_+10} {y0+40+k*(h+40):.0f}h200v{h:.0f}h-200z',c1,S(10))
    for y in (y0-40,y1-24): wal+=D(f'M{x_-50} {y}h310v64h-310z',c2,S(12))+R(x_-40,y+6,290,14,mix(c2,'#ffffff',.5))
    p_=(y1-y0-80)/len(t); gl+=''.join(T(x_+110,y0+40+p_*(k+.5)+fs*.36,u,fs,c3) for k,u in enumerate(t))+R(x_+(226 if s>0 else -8),y0+40,10,y1-y0-80,c2)
gl0=''
def _low(f):   # 護欄與牆的光線放在招牌下面
    def g(*a,**k):
        global gl,gl0
        keep=gl; gl=''; f(*a,**k); gl0+=gl; gl=keep
    return g
rail,slab,side,solid=map(_low,(rail,slab,side,solid))
glow=lambda i,*q:''.join(f'<ellipse cx="{x}" cy="{y}" rx="{a}" ry="{b}" fill="url(#p{i})"/>' for x,y,a,b in q)
def finish(view='#30305a'):
    global flo,body
    flo+=''.join(f'<rect x="{a}" y="{b}" width="{c-a}" height="{e-b}" fill="#05050c" opacity="{o}"/>' for (a,b,c,e),o in zip(Z,DARK)); hs=''.join(holed(*h) for h in holes); gs=''.join(glassd(i,g) for i,g in enumerate(glass))
    body=und+f'<g mask="url(#k)">{flo}</g>'+gs+hs+wal+gl0+top+gl
    P_=lambda s:[[float(v) for v in q] for q in zip(*[iter(re.findall(r'-?\d+',s))]*2)]; ANIM['pits']=[[[x+u*a,y+v*b] for u,v in P_(HB)] for x,y,a,b in holes]; json.dump(ANIM,open(OUTD+'/anim.json','w'))
    f=lambda b:f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{BOX[0]} {BOX[1]} {BOX[2]} {BOX[3]}" width="{BOX[2]}" height="{BOX[3]}"><defs>{defs}</defs>{b}</svg>'
    n='lv'+OUTD; a=png(n,f(body)); g=png(n+'g',f(gl0+re.sub(r'(fill|stroke)="#[0-9a-fA-F]{6}"',r'\1="#000"',top)+gl)); q=Image.new('RGB',g.size); q.paste(g,mask=g.split()[3]); q=q.resize((BOX[2]//8,BOX[3]//8),Image.BILINEAR)
    h=np.maximum(np.asarray(q.filter(ImageFilter.GaussianBlur(1.6))).astype('f4')*.5,np.asarray(q.filter(ImageFilter.GaussianBlur(5))).astype('f4')*.9); m=h.max(2); h=h/np.maximum(m,1)[...,None]*255
    a.alpha_composite(Image.fromarray(np.dstack([h,np.minimum(m*.8,255)]).astype('u1')).resize(a.size,Image.BILINEAR)); a.save(OUTD+'/level.png')
    o=Image.new('RGBA',a.size,view); o.alpha_composite(a); o=o.convert('RGB'); o.resize((BOX[2]//4,BOX[3]//4),Image.LANCZOS).save(OUTD+'/level_view.png')
    print(OUTD,'地板亮度',[round(ImageStat.Stat(o.crop((z[0]-BOX[0],z[1]-BOX[1],z[2]-BOX[0],z[3]-BOX[1])).convert('L')).mean[0]) for z in Z])
