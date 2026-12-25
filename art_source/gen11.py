"""黃金票證偽造者（第五關專屬菁英，只放擴充版）。畫法、線寬、光暈與 gen4.py 相同。在 art_source 執行，圖檔直接寫進專案。"""
_s4=open('gen4.py').read()
exec(_s4[:_s4.index('# ================= 1 ')])
JOBS.clear()
ID='golden_ticket_forger'
D=lg('b',(0,'#f0586a'),(.45,'#9c1c36'),(1,'#33081a'))+lg('b2',(0,'#7a1730'),(1,'#23060f'))+lg('y',(0,'#fff0a8'),(.5,'#ffc72e'),(1,'#9a5c04'))+lg('m',(0,'#a8b4c8'),(1,'#333d52'))+lg('s',(0,'#ff8a8a'),(1,'#c01f3f'))+lg('w',(0,'#ffffff'),(1,'#ffd24a'))+rim('r','#ffcf3a')+glow('g',4)+glow('g2',9)
key=lambda x,y,k=1,c='#5c2c02':f'<g transform="translate({x} {y}) scale({k})"><circle cx="0" cy="-7" r="6" fill="none" stroke="{c}" stroke-width="4.5"/><path d="M0 -1v15M0 7h6M0 13h6" stroke="{c}" stroke-width="4.5" fill="none"/></g>'
def ticket(x,y,k=1,r=0,f='url(#y)'):
    return f'<g transform="translate({x:.1f} {y:.1f}) rotate({r:.1f}) scale({k})">'+P('M-17-26h34v18a8 8 0 0 0 0 16v18h-34v-18a8 8 0 0 0 0-16z',f,4.5/k)+key(0,-2,1)+'</g>'
def forger(p,a,up=0,la=0,lit=0,held=1,lean=0,tilt=0):
    f=sn(p)*a;b=sn(p)*4*a
    st='url(#w)' if lit else 'url(#y)'
    hem=' '.join(f'{x},{y+sn(p,i*.17)*7*a:.1f}' for i,(x,y) in enumerate([(56,190),(40,236),(66,222),(84,246),(102,224),(118,248),(134,224),(152,246),(170,222),(196,236),(180,190)]))
    robe=f'<polygon points="{hem}" fill="url(#b2)" {S(5)}/>'+P('M118 112q50 6 68 88-30 20-68 20t-68-20q18-82 68-88z','url(#b)',6)+P('M118 112q50 6 68 88-30 20-68 20z','#23060f',0,'opacity=".35"')+L_('M64 194q54 26 108 0','#ffc72e',4.5)
    stole=P('M96 128h44l5 82-27 18-27-18z',K,4)+P('M101 134h34l4 72-21 14-21-14z',st,0)+key(118,170,1.7)+L_('M106 200h24','#5c2c02',4)
    larm=f'<g transform="rotate({la+sn(p)*4*a:.1f} 78 138)">'+P('M84 128q-36 4-46 44l32 14q8-18 26-24z','url(#b)')+P('M36 170l36 16-6 12-34-14z','url(#y)',4)+P('M40 190q10-10 20 0l-2 14-16 0z','url(#m)',4)+(ticket(38,206,.95,-12-la) if held else '')+'</g>'
    hy=172-up
    q=f'M148 144Q182 142 206 {hy+2}'
    rarm=L_(q,K,38,'stroke-linecap="round"')+L_(q,'#861a34',28,'stroke-linecap="round"')+L_(f'M150 135Q182 133 200 {hy-5}','#d8566a',4,'stroke-linecap="round" opacity=".7"')
    staff=f'<g transform="translate(214 {-up+sn(p,.25)*3*a:.1f}) rotate({tilt} 0 172)">'+L_('M0 92v148',K,16)+L_('M0 92v148','url(#m)' if 0 else '#ffc72e',7)+P('M-12 62h24l-3-22a9 9 0 0 0-18 0z','url(#s)',5)+P('M-14 60h28l12 24h-52z',st,5)+P('M-29 84h58v15h-58z','url(#s)',5)+L_('M-20 88h26','#ffd0d0',3,'opacity=".8"')+P('M-12 164h24v20h-24z','url(#m)',4)+'</g>'
    spark=F_(''.join(L_(q,'#fff6c0',5,'stroke-linecap="round"') for q in(f'M178 {112-up}l-10 10',f'M214 {112-up}v13',f'M247 {112-up}l5 6'))) if lit else ''
    collar=P('M66 140q10-26 52-26t52 26l-18 18q-34-16-68 0z',st,5)+P('M118 114q42 0 52 26l-18 18q-16-8-34-8z','#7a4200',0,'opacity=".35"')+hl('M80 132q10-8 24-10',4,.8)
    hood=P('M118 10l50 52-8 62q-16 18-42 20-26-2-42-20l-8-62z','url(#b)',6)+P('M118 10l50 52-8 62q-16 18-42 20 26-24 26-60 0-36-26-74z','#23060f',0,'opacity=".4"')+L_('M118 20L78 64l6 54M118 20l40 44-6 54','#ffc72e',5)+P('M118 60q36 6 34 46-6 22-34 28-28-6-34-28-2-40 34-46z',K,4)+P('M118 28l9 12-9 13-9-13z','url(#w)' if lit else 'url(#s)',3.5)+hl('M82 52l18-20',5,.5)
    fly=ticket(30,92+sn(p,.3)*6*a,.72,-22+sn(p)*8*a)
    return f'<g transform="translate(6 0)">'+R_(G(0,b,f*1.5+lean,fly+rarm+robe+stole+larm+staff+collar+G(0,f*1.2,0,hood),118,140))+spark+'</g>'
eye=lambda c,k,h='#fff':'<g transform="translate(6 0)">'+F_(f'<path d="M{104-10*k:.0f} {94-5*k:.0f}l{20*k:.0f} {9*k:.0f}-{5*k:.0f} {6*k:.0f}-{13*k:.0f}-{3*k:.0f}z M{132+10*k:.0f} {94-5*k:.0f}l-{20*k:.0f} {9*k:.0f} {5*k:.0f} {6*k:.0f} {13*k:.0f}-{3*k:.0f}z" fill="{c}"/>',)+'</g>'
FIT=.93;W=lambda b:f'<g transform="translate({128*(1-FIT):.2f} {128*(1-FIT):.2f}) scale({FIT})">{b}</g>'
fitted(FIT,ID,'Enemies',256,256,D,forger,eye('#ffe14a',1),eye('#ff3b3b',1.3))
# 專屬動作（選用；沒接時照其他怪物用 move＋charge 也能運作）
CAST=[dict(up=-4,la=0,lean=0),dict(up=12,la=8,lean=-2),dict(up=25,la=18,lit=1,lean=-2),dict(up=-8,la=16,lit=1,lean=2)]
SHOOT=[dict(la=-16,lean=-4,lit=1),dict(la=46,lean=5,held=0),dict(la=20,lean=2,held=0)]
for i,k in enumerate(CAST):put(f'{ID}_cast_{i}','Enemies',256,256,D,W(forger(i*.12,.5,**k)))
for i,k in enumerate(SHOOT):put(f'{ID}_shoot_{i}','Enemies',256,256,D,W(forger(i*.15,.5,**k)))
D2=D.replace('x="-20%" y="-20%" width="140%" height="140%"','x="-60%" y="-60%" width="220%" height="220%"')
put('bullet_ticket','Combat',128,128,D2,R_('<g transform="rotate(90 70 64)">'+ticket(70,64,1.15)+'</g>')+F_(L_('M12 52h16M6 64h20M12 76h16','#ff5a6a',5,'stroke-linecap="round"')))
put('ticket_mark','Combat',128,128,D2,R_(ticket(64,64,1.2))+F_(L_('M28 42l-10-6M28 86l-10 6M100 42l10-6M100 86l10 6','#fff6c0',5,'stroke-linecap="round"')))
put('ticket_link','Combat',128,128,'','<path d="M0 64h128" stroke="#ffc72e" stroke-width="18" opacity=".28"/><path d="M0 64h128" stroke="#fff0a8" stroke-width="6"/>'+''.join(f'<path d="M{x} 52l12 12-12 12z" fill="#ffc72e"/>' for x in(26,90)))
if __name__=='__main__':
    for j in JOBS:subprocess.run(j,check=True)
    os.makedirs(R+'/Resources/Portraits',exist_ok=True)
    subprocess.run(['rsvg-convert','-w','256','-h','256',f'svg/{ID}_full.svg','-o',f'{R}/Resources/Portraits/{ID}.png'],check=True)
    q=f'{OUT}/Enemies/{ID}'
    a=Image.open(q+'.png').getchannel('A').point(lambda v:0 if v<150 else min(255,int((v-150)*2.4)))
    m=Image.new('RGBA',a.size,(255,255,255,0));m.putalpha(a);m.save(q+'_flash.png')
