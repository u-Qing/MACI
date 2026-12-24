# ================= 玩家 =================
PD=lg('coat',(0,'#3c5ca4'),(.55,'#22356e'),(1,'#111a38'))+lg('hel',(0,'#f4faff'),(.5,'#9db6da'),(1,'#42557c'))+lg('vis',(0,'#c8feff'),(.45,'#19d9ff'),(1,'#0a5cc0'))+lg('sc',(0,'#ff6cb8'),(1,'#a8156b'))+lg('boot',(0,'#33457c'),(1,'#141c3c'))+lg('sh',(0,'#000'),(1,'#000'),v=False).replace('stop-color="#000"/>','stop-color="#060a1c" stop-opacity="0"/>',1).replace('stop-color="#000"/>','stop-color="#060a1c" stop-opacity=".55"/>',1)+rim('r','#25e6ff')+glow('g',4)
def leg(x,s,p,a):
    q=p+(0 if s<0 else .5);up=max(0,sn(q))*9*a;dx=math.cos(TAU*q)*4*a
    return f'<g transform="translate({dx:.1f} {-up:.1f})"><path d="M{x-14} 188h28v16h-28z" fill="#1b2547" {S()}/><path d="M{x-16} 202h32l3 26q0 6-6 6h-{"27"}q-6 0-6-6z" fill="url(#boot)" {S()}/><path d="M{x-12} 203h24l-3 10h-18z" fill="#8fa9cf" {S(3)}/><path d="M{x-15} 225h32" stroke="#25e6ff" stroke-width="5"/></g>'
def parm(s,p,a):
    d=sn(p+(0 if s<0 else .5))*7*a;r=sn(p+(0 if s<0 else .5))*5*a*s
    b=f'<path d="M72 138q-22 8-24 34l2 18h24l8-30z" fill="url(#coat)" {S()}/><path d="M48 172h27l-1 20q-13 8-24 0z" fill="#8fa9cf" {S()}/><path d="M51 180h21" stroke="#25e6ff" stroke-width="4"/><circle cx="61" cy="200" r="10" fill="#2a3a6c" {S()}/>'
    if s>0:b=f'<g transform="translate(256 0) scale(-1 1)">{b}</g>'
    return G(0,d,r,b,128+s*56,140)
def player(p,a,arms=True):
    bob=-abs(sn(p))*4*a;w=sn(p)*a;sway=sn(p,.2)*5*a
    back=f'<path d="M94 112h68l8 70h-84z" fill="#1a2650" {S()}/><path d="M172 118l22 {22+sway:.0f}-9 5 {16+sway:.0f} 16-12 3 {8+sway*1.6:.0f} 15-38-24z" fill="url(#sc)" {S(3.5)}/>'
    body=f'''<path d="M80 130h96l{14+w*2:.1f} 78-32 5-30-18-30 18-32-5z" fill="url(#coat)" {S()}/>
 <path d="M128 130h48l{14+w*2:.1f} 78-32 5-30-18z" fill="#060a1c" opacity=".28"/>
 <path d="M128 148v46M100 148l-9 60M156 148l9 60" stroke="#25e6ff" stroke-width="3.5" fill="none"/>
 <path d="M104 152h16v14h-16z M136 152h16v14h-16z" fill="#2c437f" {S(3)}/><path d="M107 159h10" stroke="#ff5fb0" stroke-width="3"/><path d="M139 159h10" stroke="#25e6ff" stroke-width="3"/>
 <path d="M92 180h72" {S(11)}/><path d="M94 180h68" stroke="#5a6ea4" stroke-width="5"/><rect x="116" y="171" width="24" height="18" rx="4" fill="#ffd84a" {S(3)}/><path d="M122 180h12" stroke="#a36c00" stroke-width="4"/><rect x="146" y="176" width="13" height="17" rx="3" fill="#33457c" {S(3)}/>'''
    pads=f'<path d="M50 150q6-28 38-24l4 24q-20 14-42 0z M206 150q-6-28-38-24l-4 24q20 14 42 0z" fill="url(#hel)" {S()}/><path d="M59 143q8-10 24-9M197 143q-8-10-24-9" stroke="#fff" stroke-width="4" fill="none" opacity=".8"/><path d="M62 151l10-7M194 151l-10-7" stroke="#ff5fb0" stroke-width="4"/>'
    scarf=f'<path d="M82 124q46 24 92 0l5 18q-51 26-102 0z" fill="url(#sc)" {S()}/><path d="M92 137q36 14 72 0" stroke="#ffb0d8" stroke-width="3" fill="none" opacity=".8"/>'
    head=f'''<path d="M70 84q0-60 58-60t58 60v18q-4 34-58 36-54-2-58-36z" fill="url(#hel)" {S(5)}/>
 <path d="M128 24q58 0 58 60v18q-4 34-58 36 34-20 36-60 2-36-36-54z" fill="#1b2a55" opacity=".35"/>
 <path d="M121 25h14l5 36h-24z" fill="#34508c" {S(3)}/><path d="M86 52q10-16 26-20" stroke="#fff" stroke-width="6" stroke-linecap="round" fill="none" opacity=".9"/>
 <path d="M76 70q52-18 104 0l-4 38q-20 14-38 10l-10-8-10 8q-18 4-38-10z" fill="{K}"/><path d="M80 73q48-15 96 0" stroke="#42557c" stroke-width="3" fill="none"/>
 <path d="M104 124h14M138 124h14" stroke="#42557c" stroke-width="4"/>
 <rect x="58" y="72" width="20" height="40" rx="8" fill="#34508c" {S()}/><rect x="178" y="72" width="20" height="40" rx="8" fill="#34508c" {S()}/><path d="M64 82v20M192 82v20" stroke="#25e6ff" stroke-width="4"/>
 <path d="M188 72l{9+sway*.5:.1f}-38" {S(8)}/><path d="M188 72l{9+sway*.5:.1f}-38" stroke="#9db6da" stroke-width="3.5"/><circle cx="{197+sway*.5:.1f}" cy="33" r="6" fill="#ff5fb0" {S(2.5)}/>'''
    return f'<g filter="url(#r)" stroke-linejoin="round">{leg(109,-1,p,a)}{leg(147,1,p,a)}'+G(0,bob,0,back+(parm(-1,p,a)+parm(1,p,a) if arms else '')+body+pads+scarf+G(0,-abs(sn(p,.06))*1.5*a,w*1.6,head,128,130))+'</g>'
def visor(c='url(#vis)'):
    return f'<path d="M90 78q38-11 76 0l-3 24q-12 8-25 5l-10-9-10 9q-13 3-25-5z" fill="{c}" filter="url(#g)"/><path d="M96 81q14-5 30-5l-11 11-17 4z" fill="#fff" opacity=".8"/><path d="M94 93h68" stroke="#fff" stroke-width="1.5" opacity=".35"/>'
