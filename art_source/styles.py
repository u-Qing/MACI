"""同一組角色的不同小圖畫法，供挑選。
A 現在的正面 Q 版、B 側身 Q 版、C 修長三頭身、D 正上方俯視、E 像素。"""
import math,sys
import heroes as H
import human_heroes as B
import gear as W
import acts as A
from PIL import Image,ImageDraw,ImageFilter
K,S,G=H.K,H.S,H.G
rad=math.radians
seg=A.seg;mix=A.mix;cross=A.cross
line=lambda *a:B.line(*a)

# ---------------- 側身的頭：瀏海、臉往右移，近側耳機往前，遠側藏在後面 ----------------
def turned(h,t):
    """回傳轉過 t 格的頭髮資料。"""
    q=B.HAIR[h];bell=lambda x:max(0,1-((x-128)/74)**2)
    low=[(round(x+t*bell(x)*1.25,1),y) for x,y in q['low']]
    top=[(round(x+t*.35*bell(x),1),y) for x,y in q['top']]
    back=[(round(x-t*.55,1),y) for x,y in q['back']]
    return dict(c=q['c'],top=top,low=low,back=back)
def head(h,t,w,mood,face=True):
    old=B.HAIR[h];B.HAIR[h]=turned(h,t) if t else old
    try:
        s=B.head(h,w)
        if t:
            # 臉的底：整片往右
            s=s.replace(B.skin(),f'<g transform="translate({t*.62:.1f} 0)">{B.skin()}</g>')
            if h=='agent':
                s=s.replace('<path d="M138 10L150',f'<path transform="translate({t*.9:.1f} 0)" d="M138 10L150').replace('<path d="M158 30L166',f'<path transform="translate({t*.7:.1f} 0)" d="M158 30L166')
                cup=f'<rect x="50" y="74" width="19" height="42" rx="9" fill="url(#wh)" {S()}/><circle cx="59" cy="95" r="6.5" fill="{B.P["a"]}" {S(2.6)}/>'
                far=B.flip(cup);s=s.replace(far,'').replace(cup,'')
                s+=f'<g transform="translate({t*.95:.1f} -3) scale(1.1) translate(-5 -8)">{cup}</g>'
            if h=='phantom':
                cup=f'<rect x="46" y="74" width="20" height="42" rx="10" fill="#2a2540" {S()}/><circle cx="56" cy="95" r="9" fill="{B.P["t"]}" {S(2.6)}/><circle cx="56" cy="95" r="4.6" fill="{B.P["a"]}"/>'
                s=s.replace(B.flip(cup),'').replace(cup,'')
                s+=f'<g transform="translate({t*1.0:.1f} -3) scale(1.1) translate(-4 -8)">{cup}</g>'
            if h=='breaker':
                s=s.replace('<path d="M116 4L132',f'<path transform="translate({t*.8:.1f} 0)" d="M116 4L132').replace('<path d="M126 30L138',f'<path transform="translate({t*.8:.1f} 0)" d="M126 30L138')
        f=A.face(h,mood) if face else ''
        if t and f:f=f'<g transform="translate({128+t*1.15:.1f} 0) scale({1-t*.006:.3f} 1) translate(-128 0)">{f}</g>'
        return s+f
    finally:B.HAIR[h]=old
def defs(h,t=0):
    old=B.HAIR[h];B.HAIR[h]=turned(h,t) if t else old
    try:return A.defs(h)
    finally:B.HAIR[h]=old

# ---------------- 長腿（修長版）：大腿、小腿兩節，鞋子朝右 ----------------
def leg2(h,s,foot,rot=0,bend=1,l=(43,43)):
    P=B.P;c=P['c'];hx,hy=(115,196) if s<0 else (141,196);fx,fy=foot
    d=max(1,math.hypot(fx-hx,fy-hy));l1,l2=l
    if d>l1+l2-1:q=d/(l1+l2-1);l1*=q;l2*=q
    t=math.atan2(fy-hy,fx-hx)-math.acos(max(-1,min(1,(l1*l1+d*d-l2*l2)/(2*l1*d))))*bend
    a,k,f=(hx,hy),(hx+l1*math.cos(t),hy+l1*math.sin(t)),(fx,fy)
    shoe=lambda fill,sole,x='':f'<g transform="translate({fx:.1f} {fy:.1f}) rotate({rot})"><path d="M-13-11h21q3 9 14 11 6 3 5 12h-39q-3-12-1-23z" fill="{fill}" {S(4)}/><path d="M-13 9h39" stroke="{sole}" stroke-width="5"/>{x}</g>'
    dt=h=='phantom' and s<0;o=''
    if dt:
        if B.BARE:return seg([a,k],27,K)+seg([a,k],19,'#1b1826')
        o=seg([a,k],27,K)+seg([a,k],19,'#1b1826')+seg([k,f],24,K)+seg([k,f],18,P['d'][2],.95)+seg([k,f],18,P['d'][1],.6)+seg([k,f],18,'url(#grid)')+seg([k,f],3,P['d'][0],.8)
        return o+shoe('url(#dat)',P['d'][0])+B.cubes([(fx-26,fy-20,6,.9),(fx-30,fy-2,5,.7),(fx-20,fy-40,4,.6)])
    w=27 if h=='breaker' else 25;pant={'agent':'#2b303c','phantom':'#1b1826','breaker':'#2a2324','hunter':c[1]}[h]
    o=seg([a,k,f],w,K)+seg([a,k,f],w-8,pant)+seg([a,k],6,c[0],.6)
    if h=='agent':return o+seg([mix(a,k,.35),mix(a,k,.95)],3.4,P['a'])+shoe('#39404f','#eef4ff',f'<path d="M-9-3h16" stroke="#8a94a8" stroke-width="4"/><rect x="2" y="-9" width="9" height="8" rx="2" fill="{P["a"]}"/>')
    if h=='phantom':return o+seg([mix(a,k,.4),k,mix(k,f,.8)],3,P['t'])+shoe('#2c2838',P['t'],f'<path d="M-9-3h16" stroke="{P["a"]}" stroke-width="3.4"/>')
    if h=='breaker':
        m=mix(a,k,.75);return o+f'<rect x="{m[0]-8:.1f}" y="{m[1]-7:.1f}" width="16" height="14" rx="3" fill="#3c3434" {S(3)}/>'+shoe('#231c1c','#6a4a30',f'<path d="M-9-3h16" stroke="{P["a"]}" stroke-width="3.4"/>')
    return o+seg([mix(k,f,.05),f],w-6,'#26222c')+seg([mix(k,f,.12),mix(k,f,.85)],11,'url(#arm)')+f'<circle cx="{k[0]:.1f}" cy="{k[1]:.1f}" r="8" fill="url(#arm)" {S(3)}/>'+shoe('#26222c','#5a2030')

# ---------------- 組合：turn 側轉、tall 修長 ----------------
SH0={-1:(75,148),1:(181,148)}
HEAD=None # 最近一次 pose 的頭部變換（2×3 矩陣），臉的圖層要跟著它
def rotm(dx,dy,r,cx=128,cy=128):
    c,s=math.cos(rad(r)),math.sin(rad(r));return (c,-s,cx+dx-c*cx+s*cy,s,c,cy+dy-s*cx-c*cy)
def mul(a,b):return (a[0]*b[0]+a[1]*b[3],a[0]*b[1]+a[1]*b[4],a[0]*b[2]+a[1]*b[5]+a[2],a[3]*b[0]+a[4]*b[3],a[3]*b[1]+a[4]*b[4],a[3]*b[2]+a[4]*b[5]+a[5])
def limb(h,s,hand,sh,bend,kind,scale=1):
    """沿用 acts.limb，肩膀位置可以改。"""
    dx,dy=sh[0]-SH0[s][0],sh[1]-SH0[s][1]
    return f'<g transform="translate({dx} {dy})">{A.limb(h,s,(hand[0]-dx,hand[1]-dy),bend,kind)}</g>'
def pose(h,L,R,mood='normal',turn=0,tall=False,lean=0,down=0,x=0,y=0,rot=0,feet=None,legs=((0,0,0),(0,0,0)),hd=(0,0,0),bare=False,sway=0,
         kL='fist',kR='fist',bL=None,bR=None,oL='front',oR='back',back='',mid='',front='',face=True,rim='r',mini=False,run=None,ground='',rc=(128,190)):
    B.BARE=bare;t=turn;rp,ra=run or (0,0);bob=-abs(H.sn(rp))*4*ra;near=(97,150) if tall and t else (88,148) if tall else (90,149) if t else SH0[-1];far=(161,148) if tall and t else (168,148) if tall else (170,147) if t else SH0[1]
    bw=.76 if tall and t else .82 if tall else .87 if t else 1
    al='' if L is None else limb(h,-1,L,near,bL if bL is not None else 1,kL)
    ar='' if R is None else limb(h,1,R,far,bR if bR is not None else -1,kR)
    at=lambda n:(ar if oR==n else '')+(al if oL==n else '')
    bx=128+t*.3
    bod=f'<g transform="translate({bx:.1f} 0) scale({bw} 1) translate(-128 0)">{B.body(h,rp,ra)}{B.collar(h)}</g>'
    hair=B.behind(h,rp if ra else .25*sway,ra if ra else 1 if sway else 0);z=.76 if tall else 1.17 if mini else 1
    if tall:
        f=feet or ((112,282),(146,282));lg=leg2(h,1,*(f[1] if len(f[1])>2 or isinstance(f[1][0],tuple) else (f[1],)))+leg2(h,-1,*(f[0] if len(f[0])>2 or isinstance(f[0][0],tuple) else (f[0],)))
        if h=='hunter':lg=f'<path d="M96 178L{80-sway*6:.0f} 250l18-8 8 14 14-20 18 22 12-20 12 12 {8+sway*2:.0f}-14-6-58z" fill="url(#cl)" {S()}/><path d="M88 246l16-60M164 238l-10-52" stroke="{B.P["a"]}" stroke-width="3" fill="none"/>'+lg
        gy=290
    else:
        lx=(113,143) if t else (109,147);q=legs
        lg=G(q[1][0],q[1][1],q[1][2],B.leg(h,lx[1],1,rp,ra),lx[1],188)+G(q[0][0],q[0][1],q[0][2],B.leg(h,lx[0],-1,rp,ra),lx[0],188)
        gy=236
    if down and not tall:lg=f'<g transform="translate(0 {236*down/60:.2f}) scale(1 {1-down/60:.3f})">{lg}</g>'
    hh=G(hd[0],hd[1],hd[2],f'<g transform="translate(128 134) scale({z}) translate(-128 -134)">{head(h,t,sway,mood,face)}{dots(h,t,mood) if mini else ''}</g>',128,130)
    bh=f'<g transform="translate({128-t*.5:.1f} 134) scale({z}) translate(-128 -134)">{hair}</g>'
    sm=(lambda q:f'<g transform="translate(128 140) scale(.92 .8) translate(-128 -140)">{q}</g>') if mini else (lambda q:q)
    if mini:
        up=bh+hh_low(h,t,sm(lg+back+at('back')+bod+at('mid')+mid),hh)+sm(at('front')+front);k=.9*(1.05 if h=='breaker' else 1)
        B.BARE=False
        return f'<g transform="translate(128 236) scale({k:.3f} .9) translate(-128 -217)"><g filter="url(#{rim})" stroke-linejoin="round">{up}</g></g>'
    up=bh+back+at('back')+bod+at('mid')+mid+hh+at('front')+front
    up=G(0,down+bob,lean,up,128,206)
    global HEAD;HEAD=mul(rotm(x,y,rot,*rc),mul(rotm(0,down+bob,lean,128,206),rotm(*hd,128,130)))
    k=(.905 if tall else .95)*(1.05 if h=='breaker' else 1);ky=.905 if tall else .95
    g=f'<g filter="url(#{rim})" stroke-linejoin="round">{ground}{G(x,y,rot,lg+up,*rc)}</g>';B.BARE=False
    return f'<g transform="translate(128 236) scale({k:.3f} {ky}) translate(-128 {-gy})">{g}</g>'
def render(h,svg,t=0,big=True):
    lo,n=A.BOX if big else (0,256)
    return H.render(f'<defs>{defs(h,t)}</defs>{svg}',f'{lo} {lo} {n} {n}',n)

# ---------------- D 正上方俯視（朝右） ----------------
def topgun(h,x,y,k=1):
    c=W.C[h];m=f'fill="url(#m)" {S(5)}'
    g={'agent':f'<path d="M0-9h44v18H0z" {m}/><path d="M44-7h44v5H44zM44 2h44v5H44z" fill="url(#m2)" {S(4)}/><path d="M46 0h42" stroke="{c[0]}" stroke-width="4"/><path d="M8 0h26" stroke="{c[0]}" stroke-width="5"/>',
    'phantom':f'<path d="M4-17h40v11H4zM4 6h40v11H4z" {m}/><path d="M44-14h32v5H44zM44 9h32v5H44z" fill="url(#m2)" {S(4)}/><path d="M10-11h28M10 12h28" stroke="{c[0]}" stroke-width="4"/>',
    'breaker':f'<path d="M0-11h28v22H0z" {m}/><path d="M28-18h50l8 7v22l-8 7H28z" fill="url(#m2)" {S(5)}/><path d="M52-11h32M52 0h32M52 11h32" stroke="{c[0]}" stroke-width="6"/><path d="M38-18v36" stroke="{K}" stroke-width="4"/>',
    'hunter':f'<path d="M-8-8h46v16H-8z" {m}/><path d="M38-5h78V5H38z" fill="url(#m2)" {S(4)}/><path d="M108-8h16V8h-16z" {m}/><path d="M6-15h34v8H6z" fill="url(#m)" {S(4)}/><circle cx="40" cy="-11" r="5" fill="{c[0]}"/><path d="M44 0h60" stroke="{c[0]}" stroke-width="3.4"/>'}[h]
    return f'<g transform="translate({x} {y}) scale({k})">{g}</g>'
def spikes(n,r0,r1,j=0,cx=0,cy=0,a0=0,a1=360,wob=(0,)):
    o=[]
    for i in range(n*2):
        a=rad(a0+(a1-a0)*i/(n*2)+j);r=(r1+wob[(i//2)%len(wob)]) if i%2 else r0;o.append((round(cx+r*math.cos(a),1),round(cy+r*math.sin(a),1)))
    return o
def top(h,mode='idle'):
    """朝右的俯視圖。mode：idle 端槍、melee 揮近戰。"""
    P=B.P;c=P['c'];q=B.HAIR[h]['c'];o=''
    shoes={'agent':'#39404f','phantom':'#2c2838','breaker':'#231c1c','hunter':'#8a1f32'}[h]
    bx={'idle':0,'melee':6,'reach':5,'thrust':12}[mode]
    foot=lambda x,y,d=0:(f'<path d="M{x-16} {y-10}h26q12 10 0 20h-26z" fill="{shoes}" {S(4)}/>' if not d else B.data(f'M{x-16} {y-10}h26q12 10 0 20h-26z',h,2.6))
    o+=foot(150,102,0)+foot(118,156,h=='phantom')
    sword=f'<g transform="rotate({{}} 128 128)">{{}}</g>'
    # 背後
    if h=='hunter':
        m='M118 100C86 84 56 92 26 78C40 96 44 104 40 112C24 114 12 120 4 132C22 130 34 136 38 146C28 154 22 164 22 180C40 162 82 172 120 156z'
        o+=f'<path d="{m}" fill="url(#tail)" stroke="{K}" stroke-width="8"/><path d="{m}" fill="url(#tail)"/><path d="{m}" fill="url(#gridf)"/><path d="M104 112C76 104 52 108 34 106M104 128C72 124 40 128 18 131M104 144C78 146 50 154 32 168" fill="none" stroke="url(#tline)" stroke-width="3" opacity=".9"/>'+B.cubes([(14,96,7,.9),(8,150,6,.8),(34,184,6,.8)])
    if h=='breaker' and mode=='idle':
        d=P['d'];o+=f'<g transform="translate(92 128) rotate(68) scale(.62) translate(-128 -128)">{W.MELEE["breaker"]}</g>'
    # 肩膀與身體（從上方看是橫的橢圓）
    o+=f'<path d="M100 66q38-16 54 6 14 24 14 56t-14 56q-16 22-54 6-18-26-18-62t18-62z" fill="url(#cl)" {S(5)}/>'
    o+={'agent':line('M112 86q-12 20-12 42t12 42',4)+line('M146 92q8 18 8 36t-8 36',4),'phantom':line('M150 92q8 18 8 36t-8 36',4)+f'<path d="M152 112l12 16-12 16z" fill="#fff" {S(3)}/><path d="M156 124h12v8h-12z" fill="{P["t"]}"/>','breaker':line('M146 90q8 18 8 38t-8 38',4.6)+f'<path d="M152 110l14 18-14 18z" fill="#f2f0f2" {S(3)}/><path d="M156 123h14v10h-14z" fill="{P["t"]}"/>','hunter':line('M108 84l12 18-12 14M108 172l12-18-12-14',4)+line('M148 92q8 18 8 36t-8 36',3.6)}[h]
    # 手臂：上面是左手（數據化在下面，和側面圖同一側的手）
    def arm(pts,s):
        dt=h=='breaker' and s>0;e=pts[-1];r=seg(pts,31,K)
        if dt:r+=seg(pts,23,P['d'][2],.95)+seg(pts,23,P['d'][1],.6)+seg(pts,23,'url(#grid)')+seg(pts,3,P['d'][0],.8)
        else:
            r+=seg(pts,23,c[1])+seg(pts,9,c[0],.65)
            if h=='breaker':r+=seg([pts[1],e],20,B.SKIN[0])
            else:r+=cross(pts[1],e,.7,20,4,P['a'])
        hd=h=='agent' and s>0 or dt
        return r+(f'<circle cx="{e[0]}" cy="{e[1]}" r="13" fill="url(#dat)" stroke="{K}" stroke-width="7"/><circle cx="{e[0]}" cy="{e[1]}" r="13" fill="url(#dat)" stroke="{P["d"][0]}" stroke-width="3"/><circle cx="{e[0]}" cy="{e[1]}" r="12" fill="url(#grid)"/>' if hd else f'<circle cx="{e[0]}" cy="{e[1]}" r="12" fill="{"#1c1922" if h=="hunter" else "url(#sk)"}" {S(4.4)}/>')
    if mode=='idle':
        g=(178,136);o+=topgun(h,g[0],g[1],1)+arm([(128,70),(170,84),(198,122)],-1)+arm([(128,186),(164,178),(190,146)],1)
    elif mode=='reach':o+=arm([(130,72),(158,66),(150,40)],-1)+arm([(130,184),(170,176),(208,146)],1)
    elif mode=='thrust':o+=f'<g transform="translate(150 128) scale(.74) translate(-24 -128)">{W.MELEE["breaker"]}</g>'+arm([(130,72),(170,86),(186,116)],-1)+arm([(130,184),(160,176),(176,142)],1)
    else:
        M={'agent':f'<g transform="translate(176 150) rotate(-34) scale(.56) translate(-60 -128)">{W.MELEE["agent"]}</g>','breaker':f'<g transform="translate(172 152) rotate(-30) scale(.72) translate(-24 -128)">{W.MELEE["breaker"]}</g>',
           'hunter':A.knife(196,104,-24,.6)+A.knife(196,160,24,.6),'phantom':''}[h]
        if h=='phantom':
            leg=[(134,150),(176,146),(222,138)];o+=seg(leg,34,K)+seg(leg[:2],25,'#1b1826')+seg(leg[1:],25,P['d'][2],.95)+seg(leg[1:],25,P['d'][1],.6)+seg(leg[1:],25,'url(#grid)')+seg(leg[1:],3,P['d'][0])+B.data('M218 124h16q14 14 0 28h-16z',h,3)+B.cubes([(240,112,8,.9),(250,132,6,.8),(236,164,7,.8)])
            o+=arm([(130,78),(118,58),(142,46)],-1)+arm([(130,178),(112,198),(134,212)],1)
        elif h=='hunter':o+=M+arm([(130,70),(168,78),(198,102)],-1)+arm([(130,186),(168,182),(198,160)],1)
        else:o+=M+arm([(130,70),(172,84),(196,124)],-1)+arm([(130,186),(164,186),(184,152)],1)
    # 頭（從上方看：髮束從髮旋往外、往後梳，前面露出一點額頭與鼻尖）
    cx,cy=128+bx,128
    o+=f'<path d="M{cx+30} {cy-20}q22 4 22 20 0 16-22 20z" fill="url(#sk)" {S(4)}/><path d="M{cx+48} {cy-4}q7 4 0 8" fill="url(#sk)" {S(3)}/>'
    # 半徑隨角度改變：前面（右）短、後面（左）長；髮尾偏向後方
    R={'agent':(46,57,68),'phantom':(46,54,58),'breaker':(44,64,74),'hunter':(46,55,56)}[h];N={'agent':12,'phantom':11,'breaker':11,'hunter':10}[h]
    pts=[]
    for i in range(N):
        a0=360*i/N+8;m=(a0+180/N)%360;back=(1-math.cos(rad(m)))/2;tip=R[1]+(R[2]-R[1])*back+(3 if i%2 else -3);side=1 if m<180 else -1
        v=a0;pts.append((round(cx+R[0]*math.cos(rad(v)),1),round(cy+R[0]*math.sin(rad(v)),1)))
        w=m+side*(16 if h!='breaker' else 10);pts.append((round(cx+tip*math.cos(rad(w)),1),round(cy+tip*math.sin(rad(w)),1)))
    hairp=B.curve(pts,.12)
    gid='<radialGradient id="ht" cx=".56" cy=".36" r=".7"><stop offset="0" stop-color="%s"/><stop offset=".5" stop-color="%s"/><stop offset="1" stop-color="%s"/></radialGradient>'%q
    o+=f'<defs>{gid}<clipPath id="tc"><path d="{hairp}"/></clipPath></defs><path d="{hairp}" fill="url(#ht)" {S(5)}/><g clip-path="url(#tc)">'
    ox,oy=cx-14,cy+4
    if h=='agent':o+=f'<path d="M{ox+4} {oy-4}Q{cx+26} {cy-26} {cx+66} {cy-24}L{cx+66} {cy-8}Q{cx+26} {cy-12} {ox+4} {oy-4}z M{ox+8} {oy}Q{cx+30} {cy-6} {cx+66} {cy+2}L{cx+66} {cy+10}Q{cx+30} {cy+4} {ox+8} {oy}z" fill="{P["a"]}"/>'
    if h=='breaker':o+=f'<path d="M{ox} {oy-4}Q{cx+24} {cy-20} {cx+72} {cy-14}L{cx+72} {cy+10}Q{cx+24} {cy+2} {ox} {oy+3}z" fill="#ff9a2e"/><path d="M{ox+10} {oy-4}Q{cx+30} {cy-10} {cx+60} {cy-3}" stroke="#ffd08a" stroke-width="4" fill="none"/>'
    for sd in(-1,1):
        for i,(x0,ang) in enumerate(((30,38),(20,62),(8,86),(-3,110),(-12,136),(-18,160))):
            ex,ey=cx+42*math.cos(rad(ang)),cy+sd*42*math.sin(rad(ang));sx,sy=cx+x0,cy+sd*3+2
            o+=f'<path d="M{sx:.1f} {sy:.1f}Q{(sx+ex)/2+9:.1f} {(sy+ey)/2+sd*5:.1f} {ex-5:.1f} {ey:.1f}" fill="none" stroke="{q[2]}" stroke-width="{3 if i%2 else 2.2}" stroke-linecap="round" opacity=".85"/>'
    if h not in('agent','breaker'):o+=f'<path d="M{cx+44} {cy+1}Q{cx+14} {cy-3} {cx-20} {cy+3}" fill="none" stroke="{q[2]}" stroke-width="3.6" stroke-linecap="round"/>'
    o+=f'<path d="M{cx-26} {cy-26}Q{cx+2} {cy-44} {cx+26} {cy-24}" stroke="{q[0]}" stroke-width="10" fill="none" opacity=".75" stroke-linecap="round"/><path d="M{cx-14} {cy-33}q14-6 26-1" stroke="#fff" stroke-width="4" fill="none" opacity=".45" stroke-linecap="round"/></g>'
    if h in('agent','phantom'):
        bc='#eef2fa' if h=='agent' else P['t'];e=54;o+=f'<path d="M{cx} {cy-e}Q{cx-10} {cy} {cx} {cy+e}" fill="none" {S(13)}/><path d="M{cx} {cy-e}Q{cx-10} {cy} {cx} {cy+e}" fill="none" stroke="{bc}" stroke-width="6"/>'
        for s in(-1,1):o+=f'<rect x="{cx-15}" y="{cy+s*57-9}" width="32" height="18" rx="8" fill="{"url(#wh)" if h=="agent" else "#2a2540"}" {S(4)}/><path d="M{cx-7} {cy+s*61}h16" stroke="{P["a"]}" stroke-width="5" stroke-linecap="round"/>'
        if h=='phantom':
            for s in(-1,1):o+=f'<path d="M{cx-20} {cy+s*18}L{cx+18} {cy+s*24} {cx+2} {cy+s*54}z" fill="#1c1830" {S(4.4)}/><path d="M{cx-9} {cy+s*24}L{cx+9} {cy+s*27} {cx+1} {cy+s*42}z" fill="{P["t"]}"/>'
    if h=='agent' and mode=='idle':o+=A.cube(66,200,.36)+B.cubes([(42,178,7,.9),(92,214,6,.8)])
    if h=='phantom' and mode=='idle':o+=A.panel(56,58,50,36,-6)
    if h=='hunter' and mode=='idle':o+=''
    return f'<g transform="translate({118 if h=="hunter" else 128} 128) scale({.84 if h=="hunter" else .95}) translate(-128 -128)" filter="url(#r)" stroke-linejoin="round">{o}</g>'

# ---------------- E 像素：從側身版縮成 64 格再整理 ----------------
EYE={'agent':((24,200,236),(24,200,236)),'phantom':((224,60,236),(30,214,200)),'breaker':((176,104,40),(255,166,40)),'hunter':((245,50,78),(245,50,78))}
def pixel(h,svgpose,n=72,colors=26,eyes=None,mouth=None,closed=False,seam=1):
    """svgpose：不含臉的姿勢（rim='flat'）。eyes：兩眼在 256 座標的位置。"""
    import cv2,numpy as np
    im=H.render(f'<defs>{defs(h,16)}<filter id="flat"><feOffset dx="0" dy="0"/></filter></defs>{svgpose}','-32 -32 320 320',n*8)
    a=np.asarray(im).astype(np.float32);al=a[...,3:]/255;pm=a[...,:3]*al
    pm=cv2.resize(pm,(n,n),interpolation=cv2.INTER_AREA);aa=cv2.resize(al,(n,n),interpolation=cv2.INTER_AREA)
    m=aa>.5;rgb=pm/np.maximum(aa[...,None],1e-3)
    # 增加對比與飽和，再歸到少量顏色
    g=rgb.mean(2,keepdims=True);rgb=np.clip((rgb-g)*1.22+g*1.06+4,0,255)
    px=rgb[m].astype(np.float32);cv2.setRNGSeed(3)
    _,lab,cen=cv2.kmeans(px,colors,None,(3,40,.5),4,cv2.KMEANS_PP_CENTERS)
    out=np.zeros((n,n,4),np.uint8);q=cen[lab.ravel()];out[m]=np.c_[q,np.full(len(q),255)].astype(np.uint8)
    P=B.P;hexc=lambda s:tuple(int(s[i:i+2],16) for i in(1,3,5))
    to=lambda x,y:(int(round((x+32)/320*n)),int(round((y+32)/320*n)))
    def put(x,y,c):
        if 0<=x<n and 0<=y<n:out[y,x]=(*c,255)
    if eyes:
        for i,(ex,ey) in enumerate(eyes):
            x,y=to(ex,ey);c=EYE[h][i];w=3 if i==0 else 2
            for d in range(w):put(x+d,y-2,(18,14,30))
            put(x-1 if i==0 else x+w,y-2 if h!='hunter' else y-3,(18,14,30))
            if closed:continue
            put(x,y-1,(255,255,255))
            for d in range(1,w):put(x+d,y-1,c)
            for d in range(w-1):put(x+d+(0 if i else 1),y,c)
            put(x+w-1,y,tuple(v//2 for v in c));put(x+(0 if i else 0),y,(255,255,255) if i==0 else c)
            for d in range(w):put(x+d,y+1,tuple(int(v*.75) for v in c) if d else (255,240,230))
    if mouth:
        x,y=to(mouth[0],mouth[1])
        for r,row in enumerate(mouth[2]):
            for d,ch in enumerate(row):
                if ch!='.':put(x+d,y+r,{'d':(120,40,48),'w':(255,255,255),'r':(224,96,100)}[ch])
    # 深色外框＋一格發光邊
    m=out[...,3]>0;k=np.array([[0,1,0],[1,1,1],[0,1,0]],np.uint8)
    d1=cv2.dilate(m.astype(np.uint8),k)>0;d2=cv2.dilate(d1.astype(np.uint8),k)>0
    out[d1&~m]=(10,12,28,255);out[d2&~d1]=(*hexc(P['ring'][0]),255)
    return Image.fromarray(out,'RGBA')

# ---------------- 三種示範動作：待機、近戰、專屬技能 ----------------
def hammer(x,y,a,k=.6):return f'<g transform="translate({x} {y}) rotate({a}) scale({k}) translate(-52 -128)">{W.MELEE["agent"]}</g>'
def kick(hip,knee,ankle,w=30):
    """幻影數據化的腿踢出去。"""
    P=B.P;t=math.degrees(math.atan2(ankle[1]-knee[1],ankle[0]-knee[0]))
    o=seg([hip,knee],w,K)+seg([hip,knee],w-8,'#1b1826')+seg([mix(hip,knee,.2),mix(hip,knee,.9)],3,P['t'])
    o+=seg([knee,ankle],w,K)+seg([knee,ankle],w-7,P['d'][2],.95)+seg([knee,ankle],w-7,P['d'][1],.6)+seg([knee,ankle],w-7,'url(#grid)')+seg([knee,ankle],3,P['d'][0],.8)
    o+=f'<g transform="translate({ankle[0]} {ankle[1]}) rotate({t})">{B.data("M-4-15h13q9-12 14-12 8 1 8 14v24q-1 7-8 7H-4z","phantom",3)}</g>'
    return o
def swoosh(x,y,r,a0,a1,c,w=13):
    p=lambda q,a:f'{x+q*math.cos(rad(a)):.1f} {y+q*math.sin(rad(a)):.1f}'
    f=1 if a1>a0 else 0
    return f'<path d="M{p(r,a0)}A{r} {r} 0 0 {f} {p(r,a1)}A{r-w} {r-w} 0 0 {1-f} {p(r-w*.2,a0)}z" fill="{c}" opacity=".85" filter="url(#g)"/><path d="M{p(r-2,a0+(a1-a0)*.35)}A{r-2} {r-2} 0 0 {f} {p(r-2,a1)}" fill="none" stroke="#fff" stroke-width="3" opacity=".9" stroke-linecap="round"/>'
IDLE={'agent':((70,204),(178,196)),'phantom':((72,204),(178,196)),'breaker':((66,204),(182,198)),'hunter':((66,202),(184,196))}
def act(h,mode,turn=16,tall=False,face=True,rim='r'):
    kw=dict(turn=turn,tall=tall,face=face,rim=rim);a=B.P['a'];d=B.P['d'];yy=-0 if not tall else 4
    stand=((112,281),(146,281));wide=((88,281),(172,281))
    if mode=='idle':
        L,R=IDLE[h]
        if tall:L,R=(86,212),(172,208)
        bk=''
        fr=''
        if h=='agent':fr=A.cube(L[0]-8,L[1]-40,.36,-6)+B.cubes([(L[0]-30,L[1]-14,5,.9),(L[0]+10,L[1]-18,4,.8)])
        if h=='phantom':fr=A.panel(218 if not tall else 206,150,46,36,-9)+B.cubes([(196,122,5,.9),(238,176,4,.7)],a)
        return pose(h,L,R,'normal',feet=stand,front=fr,oR='back',kL='open' if h=='agent' else 'fist',bL=1,bR=-1,**kw)
    if mode=='melee':
        lg=((-12,0,10),(12,0,-8))
        if h=='agent':return pose(h,(150,170+yy),(168,164+yy),'attack',lean=12,feet=wide,legs=lg,bare=True,bL=1,oR='mid',front='',mid='',back='',**{**kw}).replace('</g></g></g>','</g></g></g>',1) if False else pose(h,(140,176+yy),(166,170+yy),'attack',lean=11,feet=wide,legs=lg,bare=True,oR='mid',oL='front',mid=swoosh(160,150,96,-78,14,B.P['d'][1],20)+hammer(140,177+yy,-12,.62),**kw)
        if h=='phantom':
            hip,kn,an=((132,200),(168,188),(212,172)) if not tall else ((124,202),(166,186),(214,166))
            return pose(h,(96,196),(196,128),'attack',lean=-10,feet=((112,281),(134,281)),legs=((0,0,0),(-8,0,0)),bare=True,kR='open',bR=-1,front=kick(hip,kn,an,30 if not tall else 27)+swoosh(140,200,112,-46,4,a,16)+B.cubes([(238,150,8,.9),(250,178,6,.8),(226,196,7,.8)]),**kw)
        if h=='breaker':return pose(h,(146,172+yy),(166,160+yy),'attack',lean=12,feet=wide,legs=lg,bare=True,oR='mid',mid=swoosh(150,150,124,-70,16,a,24)+A.blade(150,170+yy,-8,.6),**kw)
        return pose(h,(158,178+yy),(196,146+yy),'attack',lean=14,feet=wide,legs=lg,bare=True,oR='back',bR=-1,back=A.knife(200,142+yy,-28,.5),front=A.knife(166,180+yy,20,.5)+limb(h,-1,(158,178+yy),(97,150) if tall else (90,149) if turn else SH0[-1],1,'fist') if False else A.knife(168,181+yy,22,.5)+swoosh(170,164,74,-56,46,a,12),**kw)
    # 專屬技能
    if h=='agent':return pose(h,(196,140+yy),(104,196),'focus',lean=8,feet=wide,legs=((-10,0,8),(10,0,-6)),bare=True,kL='open',bL=1,oR='back',front=B.line(f'M206 {128+yy}Q222 {108+yy} 238 {98+yy}',5,d[1],.7)+A.cube(248,92+yy,.52,14)+A.hexa(248,92+yy,46,d[1],.16,3)+B.cubes([(214,142+yy,7,.9),(226,120+yy,6,.8),(262,140+yy,6,.8),(284-8,60,6,.7)]),**kw)
    if h=='phantom':
        me=pose(h,(150,142 if not tall else 146),(178,206),'wink',lean=4,feet=stand,kL='point',bL=1,**kw)
        gh=lambda dx,o:f'<g transform="translate({dx} 0)" opacity="{o}">{pose(h,(72,204),(178,196),"normal",feet=stand,**kw)}</g>'
        return gh(-62,.2)+gh(-34,.42)+f'<path d="M58 40V236M58 40h34M58 236h34" stroke="{B.P["t"]}" stroke-width="5" fill="none" filter="url(#g)" opacity=".9"/>'+B.cubes([(66,70,9,.9),(74,130,7,.8),(64,186,8,.9),(84,52,6,.7)])+f'<g transform="translate(22 0)">{me}</g>'
    if h=='breaker':return pose(h,(138,176+yy),(168,168+yy),'attack',lean=20,feet=((76,268),(178,278)),legs=((-18,-6,30),(14,0,-12)),bare=True,oR='mid',mid=A.blade(150,172+yy,2,.62),front=''.join(B.line(f'M{x} {y}h{l}',5,a,.75) for x,y,l in((14,120,40),(-2,160,52),(18,200,36))),**kw)
    return pose(h,(204,146+yy),(172,110 if not tall else 112),'aim',lean=4,feet=wide,legs=((-8,0,6),(8,0,-4)),bare=False,kL='point',bL=1,oR='back',front=A.reticle(252,132+yy,26)+B.line(f'M222 {142+yy}h8',4),**kw)

def topact(h,mode):
    P=B.P
    if mode!='skill':return top(h,mode)
    if h=='agent':return top(h,'reach')+f'<g filter="url(#g)">{A.hexa(238,128,40,P["d"][1],.18,3)}</g>'+A.cube(238,128,.5)
    if h=='phantom':return f'<g transform="translate(-58 0)" opacity=".22">{top(h,"idle")}</g><g transform="translate(-28 0)" opacity=".42">{top(h,"idle")}</g><g transform="translate(18 0)">{top(h,"idle")}</g>'
    if h=='breaker':return top(h,'thrust')+''.join(B.line(f'M{x} {y}h{l}',6,P['a'],.75) for x,y,l in((-10,92,44),(-24,128,46),(-10,164,44)))
    return top(h,'idle')+A.reticle(256,86,24)

def hh_low(h,t,body,hh):return body+hh
def dots(h,t,mood):
    """迷你版的臉：大顆的直橢圓眼睛、小嘴、腮紅。"""
    c=A.eyes(h);o='';br=A.brow[h]
    for x,q in((106+t*1.1,c[0]),(151+t*1.0,c[1])):
        lid=6 if h=='agent' else 0
        o+=f'<ellipse cx="{x}" cy="100" rx="8.6" ry="12.5" fill="{q[1]}" stroke="{K}" stroke-width="3.6"/><path d="M{x-8} 97q8-13 16 0-8-4-16 0z" fill="{q[2]}"/><ellipse cx="{x}" cy="106" rx="5" ry="4.6" fill="{q[0]}"/><circle cx="{x-3}" cy="95" r="3.4" fill="#fff"/>'
        if lid:o+=f'<path d="M{x-10} 86h20v8q-10-4-20 0z" fill="{B.SKIN[0]}"/><path d="M{x-11} 95q11-5 22 0" stroke="{K}" stroke-width="4.6" fill="none" stroke-linecap="round"/>'
    if h in('breaker','hunter'):o+=f'<path d="M{94+t} 80l22 8M{163+t} 80l-22 8" stroke="{br}" stroke-width="5" stroke-linecap="round" fill="none"/>'
    m={'agent':'M124 121h9','phantom':'M118 117q10 11 21 0','breaker':'M120 122q8-5 17 0','hunter':'M121 119q8 5 16-1'}[h]
    o+=f'<path transform="translate({t*1.05} 0)" d="{m}" stroke="#7a2e30" stroke-width="3.6" fill="none" stroke-linecap="round"/>'
    if h=='phantom':o+=f'<path transform="translate({t*1.05} 0)" d="M130 121l3 5 3-6z" fill="#fff" stroke="#7a2e30" stroke-width="1.6"/>'
    return o+f'<ellipse cx="{94+t}" cy="113" rx="7" ry="3.6" fill="#ff8a8a" opacity=".5"/><ellipse cx="{162+t}" cy="113" rx="7" ry="3.6" fill="#ff8a8a" opacity=".5"/>'

# ---------------- G 日漫細線：線條變細、改成深色調，亮邊縮小 ----------------
INK={'agent':'#1b2550','phantom':'#2a1748','breaker':'#2e1a14','hunter':'#3a0e20'}
def thin(h,svg,k=.58):
    import re
    s=re.sub(r'stroke-width="([\d.]+)"',lambda m:f'stroke-width="{max(1.2,float(m[1])*k):.2f}"' if float(m[1])<14 else m[0],svg)
    return s.replace(K,INK[h])
def thinrender(h,svg,t):
    d=defs(h,t)+H.rim('rt',B.P['ring'][0],1.3,5,.55)
    return H.render(f'<defs>{d.replace(K,INK[h])}</defs>{thin(h,svg).replace("url(#r)","url(#rt)")}','-32 -32 320 320',640).resize((320,320),Image.LANCZOS)
MOUTH={'agent':['dd'],'phantom':['ddd'],'breaker':['dd'],'hunter':['ddd']}
def version(v,h):
    """一名角色某個版本的待機圖（320×320，中心是角色中心）。"""
    B.P=dict(B.BASE[h])
    if v=='A':
        im=Image.new('RGBA',(320,320));f=B.figure(h,0,0)+B.layer(B.face(h),h);i=H.render(f'<defs>{B.defs(h)}</defs>{f}');im.paste(i,(32,32));return im
    if v=='B':return render(h,act(h,'idle',16),16)
    if v=='C':return render(h,act(h,'idle',14,True),14)
    if v=='D':return render(h,top(h),0)
    if v=='E':return pixel(h,pose(h,(72,196),(176,184),turn=16,face=False,rim='flat'),72,26,eyes=((114,104),(163,104)),mouth=(140,129,MOUTH[h])).resize((320,320),Image.NEAREST)
    if v=='F':return render(h,pose(h,(66,196),(182,190),turn=12,face=False,mini=True,bL=1,bR=-1,kL='open' if h=='agent' else 'fist',front=A.cube(50,150,.4,-6)+B.cubes([(28,176,6,.9)]) if h=='agent' else ''),12)
    if v=='G':return thinrender(h,act(h,'idle',14,True),14)
