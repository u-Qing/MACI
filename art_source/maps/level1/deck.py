"""第 1 關橋面（取代 game.py 的佔位橋面）＋合成。100px = 1 單位。"""
from city import *
import sys
from PIL import ImageDraw,ImageStat
random.seed(8)
Y0=520; S=lambda w=6:f'stroke="{K}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"'
R=lambda x,y,w,h,c,e='':f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" fill="{c}" {e}/>'
D=lambda d,c,e='':f'<path d="{d}" fill="{c}" {e}/>'
L=lambda d,c,w=4,o=1:f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round" opacity="{o}"/>'
gx,gy,gw,gh=980,800,620,330
GP=f'M{gx+50} {gy} H{gx+gw} V{gy+gh-50} L{gx+gw-50} {gy+gh} H{gx} V{gy+50}Z'
hole='M1960 1105 L2010 1068 L2075 1080 L2110 1044 L2190 1066 L2240 1040 L2305 1062 L2330 1118 L2362 1150 L2312 1186 L2286 1244 L2212 1228 L2160 1250 L2098 1222 L2040 1258 L1996 1206 L1944 1180Z'
LAMP=((130,'#c79bff'),(830,'#2fd8ff'),(2120,'#ff9a3c'))
defs='<mask id="k"><rect width="2560" height="1408" fill="#fff"/><path d="%s" fill="#000"/><path d="%s" fill="#000"/></mask>'%(GP,hole)
defs+=f'<clipPath id="cg"><path d="{GP}"/></clipPath><clipPath id="ch"><path d="{hole}"/></clipPath><linearGradient id="dk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2b3052"/><stop offset=".4" stop-color="#232741"/><stop offset="1" stop-color="#1d2038"/></linearGradient>'
for i,(x,c) in enumerate(LAMP): defs+=f'<radialGradient id="p{i}"><stop offset="0" stop-color="{c}" stop-opacity=".34"/><stop offset=".55" stop-color="{c}" stop-opacity=".12"/><stop offset="1" stop-color="{c}" stop-opacity="0"/></radialGradient>'
d=R(0,Y0,W,H-Y0,'url(#dk)')
# 柏油紋理：硬邊補丁與細砂
for _ in range(16):
    x,y,w,h=U(-40,2500),U(640,1360),U(120,330),U(40,110); d+=D(f'M{x:.0f} {y:.0f}l{w:.0f} {U(-8,8):.0f} {U(-14,14):.0f} {h:.0f} {-w:.0f} {U(-8,8):.0f}z',ch(['#1c1f36','#282c4a','#20243e']),'opacity=".55"')
for _ in range(900): d+=R(U(0,W),U(640,1400),U(2,7),2,ch(['#343a5e','#151729']),f'opacity="{U(.3,.7):.2f}"')
# 北側：排水溝與裝甲邊板
d+=R(0,586,W,44,'#30365a')+R(0,586,W,5,'#4a5384')+R(0,626,W,5,K)
for x in range(0,W,160):
    d+=R(x,588,4,40,K)+''.join(f'<circle cx="{x+a}" cy="{b}" r="3.4" fill="{K}"/><circle cx="{x+a-1}" cy="{b-1}" r="1.5" fill="#6a74ae"/>' for a in (16,146) for b in (598,618))
for x in range(200,W,480):
    d+=R(x,594,150,26,'#0c0e1c',S(4))+''.join(R(x+8+i*14,596,7,22,'#3a4168') for i in range(10))
# 伸縮縫：交錯鋼齒
for x in (320,960,1610,2430):
    d+=R(x-13,630,30,H-630,'#0b0d19')+R(x-19,630,7,H-630,'#454d7c')+R(x+16,630,7,H-630,'#30365a')
    for y in range(640,H,38): d+=R(x-13,y,17,12,'#39406a')+R(x+1,y+19,16,12,'#39406a')
# 標線：磨損
def worn(x,y,w,h,c,o,n=5):
    s=R(x,y,w,h,c,f'opacity="{o}"')
    for _ in range(n): a=U(x,x+w-10); s+=D(f'M{a:.0f} {y-1}l{U(8,26):.0f} 0 {U(-12,6):.0f} {h+2} {-U(8,20):.0f} 0z','#22263f')
    return s
d+=worn(0,664,W,8,'#7f88bb',.5,40)
for x in range(60,W,330): d+=worn(x,948,170,15,'#8d96c8',.5)
d+=worn(0,1296,W,9,'#c97a3a',.55,40)+worn(0,1314,W,5,'#c97a3a',.4,30)
d+=f'<g opacity=".42" fill="#8d96c8">{D("M560 1106h150v-26l70 40-70 40v-26H560z","#8d96c8")}</g>'+R(610,1090,16,60,'#22263f')+R(690,1070,8,80,'#22263f')
d+=f'<text x="1720" y="1218" font-family="DejaVu Sans Mono" font-weight="bold" font-size="84" fill="#8d96c8" opacity=".30">H-01</text>'
for x in range(-20,W,64): d+=D(f'M{x} 1400l34-58h26l-34 58z','#c97a3a','opacity=".30"')
d+=R(0,1334,W,5,K)+R(0,1396,W,12,K)
# 煞車痕、裂縫、檢修蓋、補焊板
for o in (0,34): d+=L(f'M1660 {1250+o}Q1300 {1240+o} 860 {1190+o}T330 {1010+o}','#10121f',13,.6)
def crack(x,y,n=5):
    a=U(-.5,.5)+ch([0,math.pi]); X,Y=x,y; pts=[(X,Y)]; s=''
    for _ in range(n):
        t=a+U(-.65,.65); k=U(16,34); X+=k*math.cos(t); Y+=k*math.sin(t)*.7; pts.append((X,Y))
        if rnd()<.55: t2=a+ch([-1,1])*U(.7,1.2); s+=L(f'M{X:.0f} {Y:.0f}l{math.cos(t2)*22:.0f} {math.sin(t2)*16:.0f}','#0d0f1c',2.2)
    q='M'+'L'.join(f'{u:.0f} {v:.0f}' for u,v in pts); return L(q,'#0d0f1c',3.6)+s+f'<g transform="translate(0 2.5)">{L(q,"#4a5384",1.3,.7)}</g>'
for x,y in ((80,860),(720,720),(420,1250),(1420,700),(1850,690),(2380,900),(1700,1020),(860,1040),(2060,960),(2460,1240),(1240,1220)): d+=crack(x,y)
def hatch(x,y,w,h):
    s=D(f'M{x+12} {y}h{w-24}l12 12v{h-24}l-12 12h{-w+24}l-12-12v{-h+24}z','#2c3154',S(5))+L(f'M{x+14} {y+7}h{w-28}','#5a64a0',3)
    for i in range(int((w-30)/16)): s+=D(f'M{x+18+i*16} {y+h-14}l{h*.3:.0f} {-h+30} 5 0{-h*.3:.0f} {h-30}z'.replace('0-','0 -'),'#20243f')
    return s+''.join(f'<circle cx="{a}" cy="{b}" r="4" fill="{K}"/>' for a in (x+13,x+w-13) for b in (y+13,y+h-13))
d+=hatch(700,1160,130,84)+hatch(2230,690,150,70)+hatch(60,1180,100,76)
d+=D('M1660 700h120l10 60h-120z','#343a62',S(4))+L('M1664 705h110','#6a74ae',3)+''.join(f'<circle cx="{x}" cy="{y}" r="4" fill="{K}"/>' for x,y in ((1672,712),(1770,712),(1680,750),(1778,750)))
# 路燈光暈
for i,(x,c) in enumerate(LAMP): d+=f'<ellipse cx="{x}" cy="730" rx="400" ry="170" fill="url(#p{i})"/>'
# 水窪：硬邊倒影
def puddle(x,y,w,h,c,i):
    pts=[]; n=14
    for k in range(n):
        t=math.tau*k/n; q=U(.72,1.08)*(1-.22*math.cos(3*t+i)); pts.append((x+w*q*math.cos(t),y+h*q*math.sin(t)))
    mid=lambda a,b:((a[0]+b[0])/2,(a[1]+b[1])/2); m0=mid(pts[-1],pts[0]); q=f'M{m0[0]:.0f} {m0[1]:.0f}'
    for k in range(n): e=mid(pts[k],pts[(k+1)%n]); q+=f'Q{pts[k][0]:.0f} {pts[k][1]:.0f} {e[0]:.0f} {e[1]:.0f}'
    s=f'<clipPath id="u{i}"><path d="{q}z"/></clipPath>'+D(q+'z','#3a4a86','opacity=".38"')+f'<g clip-path="url(#u{i})">'
    for k in range(4): a=x-w*.75+k*w*.45+U(-10,10); v=U(w*.07,w*.17); s+=D(f'M{a:.0f} {y-h*1.2:.0f}h{v:.0f}l{U(-6,6):.0f} {h*U(1.2,2.2):.0f}h{-v:.0f}z',c if k%2==0 else '#7f9ee0',f'opacity="{U(.35,.55):.2f}"')
    for k in range(3): s+=R(x-w+U(0,30),y-h*.4+k*h*.45,w*U(.8,1.7),2.5,'#2a3158')
    return s+'</g>'+L(f'M{x-w*.55:.0f} {y-h*.62:.0f}Q{x-w*.3:.0f} {y-h*.8:.0f} {x-w*.02:.0f} {y-h*.74:.0f}','#b8ccf4',2.5,.6)
d+=puddle(150,790,150,40,'#c79bff',0)+puddle(700,850,130,34,'#2fd8ff',1)+puddle(2030,800,140,36,'#ff9a3c',2)+puddle(1420,1200,110,28,'#ff5a8a',3)
# 幻影的數據腳印：由實到虛
for i in range(9):
    t=i/8; x=430+i*66+U(-4,4); y=1010-i*30+(16 if i%2 else -16)
    if i<5: d+=f'<g transform="translate({x:.0f} {y:.0f}) rotate(64)" opacity="{.62-t*.35:.2f}"><path d="M-9 -20q9-8 18 0l3 20h-24z" fill="#8f6cd0"/><path d="M-10 6h20l-1 12q-9 6-18 0z" fill="#8f6cd0"/></g>'
    for _ in range(i+1): s=U(4,10); d+=R(x+U(-24,24)*(.4+t),y+U(-20,20)*(.4+t),s,s,ch(['#9a7ae0','#3fa8a8']),f'opacity="{U(.35,.7):.2f}"')
b=f'<g mask="url(#k)">{d}{R(0,560,W,900,"#05060f",'opacity=".36"')}</g>'
# 玻璃
b+=D(GP,'#0a1030',f'fill-opacity=".72" stroke="{K}" stroke-width="30"')+D(GP,'none','stroke="#39406a" stroke-width="20"')+D(GP,'none',f'stroke="{K}" stroke-width="7"')
b+='<g clip-path="url(#cg)">'
for i in range(10):
    for j in range(7):
        x,y=gx+i*76+(j%2)*38,gy+j*66; b+='<path d="M'+' L'.join(f'{x+44*math.cos(math.radians(60*k+30)):.0f} {y+44*math.sin(math.radians(60*k+30)):.0f}' for k in range(6))+'Z" fill="none" stroke="#7fb4e8" stroke-width="2.2" opacity=".20"/>'
b+=D(f'M{gx+70} {gy+gh}L{gx+330} {gy}h70L{gx+140} {gy+gh}Z','#cfe8ff','opacity=".09"')+D(f'M{gx+170} {gy+gh}L{gx+430} {gy}h16L{gx+186} {gy+gh}Z','#cfe8ff','opacity=".12"')
b+=L(f'M{gx+500} {gy+60}l-34 40 20 30-44 26M{gx+466} {gy+100}l-40-8M{gx+486} {gy+130}l36 14 10 40','#cfe8ff',2.5,.5)+R(gx,gy,gw,16,K,'opacity=".5"')+'</g>'
for x,y in ((1060,790),(1240,790),(1420,790),(1590,790),(1610,930),(1520,1140),(1340,1140),(1160,1140),(990,1140),(970,1000)): b+=f'<circle cx="{x}" cy="{y}" r="5" fill="{K}"/><circle cx="{x-1}" cy="{y-1}" r="2.4" fill="#8d98d8"/>'
# 破洞：看得到橋板厚度與鋼筋
defs+=f'<mask id="kw"><rect width="2560" height="1408" fill="#fff"/><g transform="translate(6 36)">{D(hole,"#000")}</g></mask>'
b+='<g clip-path="url(#ch)">'+D(hole,'#05070f','opacity=".45"')+'<g mask="url(#kw)">'+D(hole,'#2c3256')+f'<g transform="translate(4 14)">{D(hole,"none",'stroke="#444c7c" stroke-width="7"')}</g>'+''.join(L(f'M{x} 1030v240','#171a30',4) for x in range(1950,2370,34))+f'</g><g transform="translate(6 36)">{D(hole,"none",f'stroke="{K}" stroke-width="5"')}</g></g>'
for x,y,a in ((2010,1082,70),(2110,1062,96),(2240,1056,84),(2300,1190,-120),(2098,1206,-84),(2212,1214,-100),(1980,1190,-30)):
    A=math.radians(a); X,Y=x+58*math.cos(A),y+58*math.sin(A); q=f'M{x} {y}Q{(x+X)/2+10:.0f} {(y+Y)/2:.0f} {X:.0f} {Y:.0f}'; b+=L(q,K,11)+L(q,'#b0653a',5)
b+=D(hole,'none',f'stroke="{K}" stroke-width="7" stroke-linejoin="round"')+D(hole,'none','stroke="#6a74ae" stroke-width="2.5" transform="translate(0 4)" opacity=".7"')
gl=''
for y in range(1090,1230,34): gl+=f'<g clip-path="url(#ch)">{L(f"M1930 {y}H2380","#2a8fb4",2.5,.55)}</g>'
for x in range(1980,2350,46): gl+=f'<g clip-path="url(#ch)">{L(f"M{x} 1030V1260","#2a8fb4",2.5,.55)}</g>'
for i in range(30):
    x,y,s=U(1900,2420),U(1000,1300),U(6,20); b+=R(x,y,s,s,ch(['#4a5186','#30365a','#8f6cd0','#2a8fb4']),S(3))
# 護欄、路燈
b+=R(-10,Y0-14,W+20,46,'#434a7a',S())+R(-10,Y0-14,W+20,10,'#7580c0')+R(-10,Y0+32,W+20,34,'#171a30',S())
for x in range(-30,W,260): b+=D(f'M{x} {Y0+36}h120l-14 26h-92z','#262b48',S(3))+R(x+150,Y0+44,64,9,'#0b0d19')
for x in range(30,W,130): b+=R(x-6,Y0-20,30,18,'#30365a',S(5))+R(x,Y0-92,18,80,'#3b4177',S(5))+R(x+1,Y0-90,5,74,'#8590d0')
b+=R(-10,Y0-106,W+20,22,'#5a63a4',S(5))+R(-10,Y0-105,W+20,6,'#a6b0ea')+R(-10,Y0-56,W+20,11,'#3b4177',S(4))+R(-10,Y0-55,W+20,3,'#6a74ae')
for x in (420,1330,1980): b+=D(f'M{x} {Y0-98}h112v54h-112z','#1b1d34',S(5))+''.join(D(f'M{x+a} {Y0-46}l24-50h22l-24 50z','#c97a3a') for a in (4,48))
gl+=R(0,Y0+16,W,5,'#2a9fc0')
for x,c in LAMP:
    b+=D(f'M{x-34} {Y0+34}l8-34h52l8 34z','#30365a',S())+D(f'M{x-13} {Y0+4}L{x-8} {Y0-330}h16L{x+13} {Y0+4}Z','#343b6a',S())+R(x-8,Y0-320,5,310,'#6f7bc0')+D(f'M{x-96} {Y0-346}h192l-18 26h-156Z','#4a5186',S())+L(f'M{x-88} {Y0-340}h176','#98a3e0',4)+D(f'M{x-16} {Y0-210}h32v40h-32z','#262b48',S(5)); gl+=R(x-70,Y0-318,140,8,c)+R(x-7,Y0-200,14,6,c)
# 橋沿管線
b+=L(f'M-10 {Y0+74}Q300 {Y0+88} 640 {Y0+72}T1300 {Y0+76}T2570 {Y0+72}',K,12)+L(f'M-10 {Y0+74}Q300 {Y0+88} 640 {Y0+72}T1300 {Y0+76}T2570 {Y0+72}','#3f4778',5)
SHOT=''.join(f'<circle cx="{x}" cy="{y}" r="15" fill="#ff5a4a"/><circle cx="{x}" cy="{y}" r="7" fill="#ffe0c0"/>' for x,y in ((1600,1000),(1520,992),(1440,984)))+''.join(D(f'M{x-24} {y-4}l48 4-48 6z','#8ff0ff') for x,y in ((1350,1012),(1410,1036)))
A='/home/claude/repo/Assets/_Project/Art/Game/Enemies/'; img=lambda p:Image.open(p).convert('RGBA')
def spr(k,n):
    if k!='E': return img(f'{"hero" if k=="H" else "cover"}/{n}.png')
    a=img(A+n+'.png'); a.alpha_composite(img(A+n+'_face.png')); return a
def put(im,k,n,x,y):
    if k=='C': s=200; g=spr(k,n) if x!=2330 else spr(k,n).transpose(Image.FLIP_LEFT_RIGHT); g=g.resize((s,s),Image.LANCZOS); im.alpha_composite(g,(int(x-100),int(y-174))); return
    s=170; o=Image.new('RGBA',(120,40)); ImageDraw.Draw(o).ellipse((14,6,106,34),fill=(4,5,14,150)); im.alpha_composite(o,(x-60,y-20)); im.alpha_composite(spr(k,n).resize((s,s),Image.LANCZOS),(int(x-85),int(y-156)))
if __name__=='__main__':
    far=img('far.png'); far.alpha_composite(png('d_a',svg(b+gl,defs))); l=png('d_l',svg(gl,defs)); st=bloom(far,l,((8,.45),(30,.3))); st.save('deck_only.png')
    im=st.convert('RGBA')
    for t in sorted([('C','car',480,1130),('C','car',2330,960),('C','container',1770,930),('C','barrier',880,1290),('H','agent_walk',1240,1060),('E','trojan_horse',1740,1100),('E','packet_blocker',2130,900),('E','phishing_packet',830,800),('E','overfit_phantom',1130,745)],key=lambda t:t[3]): put(im,*t)
    s=png('d_s',svg(SHOT)); im.alpha_composite(s); bloom(im,s,((8,.6),(24,.4))).save('scene_new.png')
    print('地板平均亮度',[round(ImageStat.Stat(st.convert('L').crop(c)).mean[0]) for c in ((0,640,960,1330),(1620,640,2560,1330),(990,810,1590,1120))])
