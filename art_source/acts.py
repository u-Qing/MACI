"""四名角色的動作圖：待機、走路、閃避、受擊、倒下、過關，近戰各段與 F／Q／E／R。
骨架沿用 human_heroes.py，手臂改成兩節，手的位置由每一格指定；全部面向右邊，往左時由遊戲左右翻轉。
畫布 320×320（待機與走路 256×256），中心都是角色中心，所以換圖時不會跳動。
用法：python3 acts.py <輸出資料夾> [--no-suits] [角色…]（需要 rsvg-convert、Pillow）。"""
import math,os,re,sys
import heroes as H
import human_heroes as B
import gear as W
K,S,G=H.K,H.S,H.G
BOX=(-32,320)
rad=math.radians

# ================= 手臂（兩節） =================
def ik(s,h,hand,bend):
    """肩膀 → 手肘 → 手；太遠時手臂稍微拉長。"""
    sx,sy=(75,148) if s<0 else (181,148);hx,hy=hand;d=max(1,math.hypot(hx-sx,hy-sy));l1,l2=33,31
    if d>l1+l2-2:q=d/(l1+l2-2);l1*=q;l2*=q
    if d<14:d=14
    a=math.acos(max(-1,min(1,(l1*l1+d*d-l2*l2)/(2*l1*d))));t=math.atan2(hy-sy,hx-sx)+a*bend
    return (sx,sy),(sx+l1*math.cos(t),sy+l1*math.sin(t)),(hx,hy)
def seg(pts,w,c,o=1):return f'<path d="M'+'L'.join(f'{x:.1f} {y:.1f}' for x,y in pts)+f'" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round" opacity="{o}"/>'
mix=lambda a,b,t:(a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t)
def cross(a,b,t,w,sw,c):
    """手臂上的橫紋（袖口、護腕）。"""
    x,y=mix(a,b,t);n=math.atan2(b[1]-a[1],b[0]-a[0])+math.pi/2;dx,dy=math.cos(n)*w/2,math.sin(n)*w/2
    return f'<path d="M{x-dx:.1f} {y-dy:.1f}L{x+dx:.1f} {y+dy:.1f}" stroke="{c}" stroke-width="{sw}" stroke-linecap="round"/>'
def fist(h,s,e,p,kind,dt):
    """手掌：fist 握拳、open 張開、point 食指。dt 是數據化的手。"""
    x,y=p;t=math.atan2(p[1]-e[1],p[0]-e[0]);P=B.P
    fill='url(#dat)' if dt else '#1c1922' if h=='hunter' else 'url(#sk)';edge=P['d'][0] if dt else K
    fingers={'open':(-42,-15,12,38),'point':(0,),'fist':()}[kind];o=''
    for f in fingers:
        q=t+rad(f);l=21 if kind=='point' else 17
        o+=seg([(x,y),(x+l*math.cos(q),y+l*math.sin(q))],9.5,K)
    o+=f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{11.5 if dt else 10.5}" fill="{K if dt else fill}" {S(4)}/>'
    for f in fingers:
        q=t+rad(f);l=21 if kind=='point' else 17
        o+=seg([(x,y),(x+l*math.cos(q),y+l*math.sin(q))],5.4,P['d'][1] if dt else '#34303c' if h=='hunter' else B.SKIN[0])
    if dt:o+=f'<circle cx="{x:.1f}" cy="{y:.1f}" r="10" fill="url(#dat)" stroke="{edge}" stroke-width="2.6"/><circle cx="{x:.1f}" cy="{y:.1f}" r="10" fill="url(#grid)"/>'
    elif fingers:o+=f'<circle cx="{x:.1f}" cy="{y:.1f}" r="8" fill="{fill}"/>'
    return o
def limb(h,s,hand,bend=None,kind='fist'):
    P=B.P;a,e,p=ik(s,h,hand,(1 if s<0 else -1) if bend is None else bend);c=P['c']
    wrist=mix(p,e,.28);dt=h=='agent' and s<0 or h=='breaker' and s<0
    o=seg([a,e,wrist],29,K)
    if h=='breaker' and s<0:
        o+=seg([a,e,p],21,P['d'][2],.95)+seg([a,e,p],21,P['d'][1],.55)+seg([a,e,p],21,'url(#grid)')
        o+=seg([a,e,p],3,P['d'][0],.75)+cross(a,e,.95,20,2.6,P['d'][0])
    elif h=='breaker':
        o+=seg([e,wrist],19,B.SKIN[1])+seg([e,wrist],12,B.SKIN[0])+seg([a,e],29,K)+seg([a,e],21,c[1])+seg([a,e],8,c[0],.6)+cross(a,e,1,21,4,P['a'])
    else:
        o+=seg([a,e,wrist],21,c[1])+seg([a,e],8,c[0],.7)
        if h=='agent':
            if s>0:o+=seg([mix(e,wrist,.05),mix(e,wrist,.6)],14,'#5a6274')
            o+=cross(e,wrist,.92,18,4,P['a'])
        elif h=='phantom':o+=cross(a,e,.62,19,7,'#5a5274')+cross(e,wrist,.92,18,4,P['a'])
        else:o+=seg([mix(a,e,.25),e,mix(e,wrist,.9)],3.4,P['a'])+f'<circle cx="{e[0]:.1f}" cy="{e[1]:.1f}" r="6.5" fill="#6a6878" {S(2.6)}/>'
    return o+fist(h,s,e,p,kind,dt)

# ================= 表情 =================
def eyes(h):
    c={'agent':[('#a8ffff','#18c8ec','#064a78')]*2,'phantom':[('#ffb0f4','#d02ae0','#5a0a78'),('#b8fff0','#12c0b4','#04605e')],'breaker':[('#e8b06a','#9a5a20','#3a1c08'),('#fff6c8','#ff9a1e','#c84a00')],'hunter':[('#ffb0b0','#f02a48','#6a0418')]*2}[h];return c
brow={'agent':'#151a38','phantom':'#38206c','breaker':'#2a180f','hunter':'#74122c'}
def face(h,mood):
    ln=lambda d,w=3.2,c='#7a2e30':f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'
    c=eyes(h);sl=5 if h=='hunter' else 3 if h!='agent' else 1
    shout='<path d="M115 116q13-5 26 0 1 16-13 17-14-1-13-17z" fill="#5a1420" stroke="#4a1018" stroke-width="3"/><path d="M118 117q10-3 20 0l-1 4h-18z" fill="#fff"/><path d="M121 130q7-5 14 0" stroke="#e8686a" stroke-width="4" stroke-linecap="round" fill="none"/>'
    angry=ln('M90 82l24 8M166 82l-24 8',4.6,brow[h])
    if mood=='normal':return B.face(h)
    if mood=='closed':return B.face(h,True)
    if mood=='blink':
        m={'agent':ln('M122 124h11'),'phantom':'<path d="M114 120q14 7 30-6-3 15-16 16-9 0-14-10z" fill="#fff" stroke="#7a2e30" stroke-width="2.8" stroke-linejoin="round"/>','breaker':ln('M118 125q10-4 20 0',3.4),'hunter':ln('M120 124q8 2 16-2')}[h]
        return ln('M93 101q11 6 22 0M141 101q11 6 22 0',4.8,K)+m
    if mood=='attack':return angry+B.eye(104,c[0],2,sl,1 if h=='breaker' else 0)+B.eye(152,c[1],2,sl,1)+shout
    if mood=='focus':return angry+B.eye(104,c[0],2,sl)+B.eye(152,c[1],2,sl)+ln('M119 125q9-3 18 0')
    if mood=='power':return angry+B.eye(104,c[0],0,sl,1)+B.eye(152,c[1],0,sl,1)+ln('M118 123q10 5 20 0')+''.join(f'<path d="M{x} 96q{8*s} -6 {20*s} -20" stroke="{B.P["a"]}" stroke-width="3.6" fill="none" opacity=".85" stroke-linecap="round"/>' for x,s in((90,-1),(166,1)))
    if mood=='smile':return ln('M92 85q11-6 21-1M164 85q-11-6-21-1',4.2,brow[h])+B.eye(104,c[0],0,2)+B.eye(152,c[1],0,2)+'<path d="M113 117q15 6 30 0-2 14-15 15-13-1-15-15z" fill="#fff" stroke="#7a2e30" stroke-width="2.8" stroke-linejoin="round"/>'
    if mood=='happy':return ln('M92 102q12-13 23 0M141 102q12-13 23 0',4.8,K)+'<path d="M113 116q15 6 30 0-2 15-15 16-13-1-15-16z" fill="#5a1420" stroke="#4a1018" stroke-width="3" stroke-linejoin="round"/><path d="M121 129q7-5 14 0" stroke="#e8686a" stroke-width="4" stroke-linecap="round" fill="none"/>'
    if mood=='calm':return ln('M92 100q12-9 23 0M141 100q12-9 23 0',4.6,K)+ln('M120 122q8 5 16 0')
    if mood=='wink':return B.eye(104,c[0],2,sl)+ln('M141 101q12-10 23-1',5,K)+'<path d="M114 119q14 8 30-6-3 16-16 17-9 0-14-11z" fill="#fff" stroke="#7a2e30" stroke-width="2.8" stroke-linejoin="round"/>'
    if mood=='aim':return ln('M88 84l24 6M166 80l-24 8',4.6,brow[h])+ln('M93 101q11 5 22 0',5,K)+B.eye(152,c[1],2,sl,1)+ln('M120 125h15')
    if mood=='hurt':return ln('M94 90l18 9-18 8M162 90l-18 9 18 8',5,K)+'<path d="M116 119q6-5 12 0 6 5 12 0 1 11-12 12-13-1-12-12z" fill="#fff" stroke="#7a2e30" stroke-width="2.8" stroke-linejoin="round"/>'
    if mood=='grit':return angry+B.eye(104,c[0],2,sl)+B.eye(152,c[1],2,sl,1)+'<path d="M114 118h28l-2 11h-24z" fill="#fff" stroke="#7a2e30" stroke-width="2.8" stroke-linejoin="round"/><path d="M121 118v11M128 118v11M135 118v11" stroke="#7a2e30" stroke-width="1.8"/>'
    raise KeyError(mood)

# ================= 道具（座標與角色相同） =================
cubes=B.cubes
def cube(x,y,k,r=0):return f'<g transform="rotate({r} {x} {y})">{W.cube(x,y,k)}</g>'
def blade(x,y,a,k=1):
    """破壁者的大劍：(x,y) 是握把中心，a 是劍尖的方向。"""
    return f'<g transform="translate({x} {y}) rotate({a}) scale({k}) translate(-34 -128)">{W.MELEE["breaker"]}</g>'
def knife(x,y,a,k=.5):
    c=W.C['hunter'];y0=0
    return f'<g transform="translate({x} {y}) rotate({a}) scale({k})"><path d="M28-12h118q36 4 58 22-38 4-62 2H28z" fill="url(#st)" {S(8)}/><path d="M38-4h112" stroke="{B.P["a"]}" stroke-width="7"/><path d="M20-21h12v42H20z" fill="url(#m2)" {S(7)}/><path d="M-24-9h46v18h-46z" fill="url(#m)" {S(7)}/></g>'
def rifle(x,y,a,k=.55):return f'<g transform="translate({x} {y}) rotate({a}) scale({k}) translate(-62 -122)">{W.GUN["hunter"]}</g>'
def hexa(x,y,r,c,o=.22,w=4,sx=1):
    p=' '.join(f'{x+sx*r*math.cos(rad(60*k+30)):.1f},{y+r*math.sin(rad(60*k+30)):.1f}' for k in range(6))
    q=' '.join(f'{x+sx*r*.72*math.cos(rad(60*k+30)):.1f},{y+r*.72*math.sin(rad(60*k+30)):.1f}' for k in range(6))
    return f'<g filter="url(#g)"><polygon points="{p}" fill="{c}" fill-opacity="{o}" stroke="{c}" stroke-width="{w}"/><polygon points="{q}" fill="none" stroke="#fff" stroke-width="{w*.5}" opacity=".7"/></g>'
def rays(x,y,r0,r1,l,c,w=4,o=.9):return ''.join(f'<path d="M{x+r0*math.cos(rad(t)):.1f} {y+r0*math.sin(rad(t)):.1f}L{x+r1*math.cos(rad(t)):.1f} {y+r1*math.sin(rad(t)):.1f}" stroke="{c}" stroke-width="{w}" stroke-linecap="round" opacity="{o}"/>' for t in l)
def ring(x,y,rx,ry,c,w=4,o=.9):return f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="none" stroke="{c}" stroke-width="{w}" opacity="{o}" filter="url(#g)"/>'
def panel(x,y,w,h,sk=0,rows=3):
    c=B.P['d'];return f'<g transform="translate({x} {y}) skewY({sk})"><rect x="{-w/2}" y="{-h/2}" width="{w}" height="{h}" rx="4" fill="url(#pan)" stroke="{K}" stroke-width="5"/><rect x="{-w/2}" y="{-h/2}" width="{w}" height="{h}" rx="4" fill="none" stroke="{c[1]}" stroke-width="2.6"/>'+''.join(f'<path d="M{-w/2+7} {-h/2+9+i*(h-14)/rows}h{(w-14)*(.9,.55,.75,.4)[i%4]}" stroke="{c[0]}" stroke-width="3" stroke-linecap="round"/>' for i in range(rows))+'</g>'
def reticle(x,y,r):
    c=B.P['a'];return f'<g filter="url(#g)"><circle cx="{x}" cy="{y}" r="{r}" fill="none" stroke="{c}" stroke-width="4"/><circle cx="{x}" cy="{y}" r="{r*.22}" fill="#fff"/></g>'+''.join(f'<path d="M{x+r*.7*math.cos(rad(t)):.1f} {y+r*.7*math.sin(rad(t)):.1f}L{x+r*1.4*math.cos(rad(t)):.1f} {y+r*1.4*math.sin(rad(t)):.1f}" stroke="#fff" stroke-width="3.6" stroke-linecap="round"/>' for t in(0,90,180,270))

# ================= 姿勢 =================
def backhead(h):
    """背面的頭：整片頭髮。"""
    q=B.HAIR[h];bot=[(192,118),(178,136),(160,128),(144,142),(128,130),(112,142),(96,128),(78,136),(64,118)]
    d=B.curve(q['top']+bot,.13);return f'<path d="{d}" fill="url(#hair)" {S(4.6)}/><path d="M96 40Q84 80 92 122M128 24Q124 80 130 126M162 40Q174 80 164 122" fill="none" stroke="{q["c"][2]}" stroke-width="3" stroke-linecap="round"/>'
def torso_back(h):
    return f'<path d="M84 134q44-12 88 0l8 58q-52 14-104 0z" fill="url(#cl)" {S()}/>'+B.line('M128 140v48',3.4)+B.line('M80 186q48 12 96 0',3.6)
def pose(h,L=None,R=None,mood='normal',lean=0,down=0,x=0,y=0,rot=0,legL=(0,0,0),legR=(0,0,0),head=(0,0,0),bare=False,sway=0,
         back='',mid='',front='',ground='',kL='fist',kR='fist',bL=None,bR=None,order='mid',sx=1,backview=False,faceless=False,op=1,p=0,a=0,rim='r'):
    """L、R：左右手的位置（None＝不畫，由武器圖層負責）。lean：上半身傾斜；down：蹲下幾格；order：手畫在臉的前面（top）或後面（mid）、身體後面（low）。"""
    B.BARE=bare;w=sway
    hold=lambda s,q,k,b:'' if q is None else limb(h,s,q,b,k)
    oL,oR=(order,order) if isinstance(order,str) else order
    al,ar=hold(-1,L,kL,bL),hold(1,R,kR,bR)
    at=lambda n:(al if oL==n else '')+(ar if oR==n else '')
    lg=lambda q,s:G(q[0],q[1],q[2],B.leg(h,109 if s<0 else 147,s,p,a),109 if s<0 else 147,188)
    legs=lg(legL,-1)+lg(legR,1)
    if down:legs=f'<g transform="translate(0 {236*down/60:.2f}) scale(1 {1-down/60:.3f})">{legs}</g>'
    hair=B.behind(h,p if a else .25*w,1 if a or w else 0)
    if backview:
        up=at('low')+torso_back(h)+at('mid')+G(head[0],head[1],head[2],backhead(h),128,130)+hair.split('</g>')[-1]*0+at('top')
        up=up+hair if h=='hunter' else hair+up
    else:
        f='' if faceless else face(h,mood)
        up=hair+back+at('low')+B.body(h,p,a)+B.collar(h)+at('mid')+mid+G(head[0],head[1],head[2],B.head(h,w)+f,128,130)+at('top')+front
    up=G(0,down,lean,up,128,206)
    z=1.05 if h=='breaker' else 1
    g=f'<g filter="url(#{rim})" stroke-linejoin="round">{G(x,y,rot,f"{ground}{legs}{up}",128,190)}</g>'
    B.BARE=False
    return f'<g transform="translate(128 236) scale({z*.95*sx:.3f} .95) translate(-128 -236)" opacity="{op}">{g}</g>'
def defs(h):
    d=re.sub(r'<(linearGradient|filter|pattern|radialGradient) id="(r|g)".*?</\1>','',W.base(h))
    return B.defs(h)+d
def render(h,svg,big=True):
    lo,n=BOX if big else (0,256)
    return H.render(f'<defs>{defs(h)}</defs>{svg}',f'{lo} {lo} {n} {n}',n)
