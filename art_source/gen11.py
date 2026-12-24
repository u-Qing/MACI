"""環境與特效補圖（v1.0，12/24）：每關 2 種新掩體、閘門、4 種地面痕跡、2 種牆面設備；失控車輛；區域編號；火花、碎片、護盾光圈。"""
import math,random,subprocess,os
exec(open('gen5.py').read().split("random.seed(5)")[0])
random.seed(1224)
COM=f'{OUT}/Combat';LEV=f'{OUT}/Level'
def out(n,path,w,h,defs,body):
    f=f'svg/{n}.svg';open(f,'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}"><defs>{defs}</defs>{body}</svg>')
    JOBS.append(['rsvg-convert',f,'-o',path])
G=glow('g',4);SH='<ellipse cx="128" cy="300" rx="116" ry="17" fill="#000" opacity=".45"/>'
S=f'stroke="{K}" stroke-width="6" stroke-linejoin="round"'
gl_=lambda b:f'<g filter="url(#g)">{b}</g>'
P=lambda d,f,x='':f'<path d="{d}" fill="{f}" {x}/>'
# ---------- 掩體 ----------
C={}
c0,c1,seam,wire,wt,wl,wf,gl,ac=T[1]
C[1,1]=(lg('a',(0,'#33508f'),(1,'#16254f'))+lg('b',(0,'#4a6ab0'),(1,'#33508f')),
  P('M10 92L36 40h184l26 52z','url(#b)',S)+rect(10,90,236,206,'url(#a)',5,S)+''.join(rect(24+k*27,104,13,178,'#101c40',3,'opacity=".6"')+rect(24+k*27,104,3,178,'#6f92dc',1,'opacity=".5"') for k in range(8))
  +rect(10,168,236,46,'#101a38',0,S)+''.join(P(f'M{22+k*42} 214l20-46h18l-20 46z',ac,'opacity=".85"') for k in range(5))+gl_(rect(10,90,236,5,wl)))
C[1,2]=(lg('a',(0,'#6a7596'),(.5,'#46506e'),(1,'#262c42')),
  P('M22 296l16-64 12-76h156l12 76 16 64z','url(#a)',S)+P('M40 232h176l5 24H35z',ac)+''.join(P(f'M{44+k*46} 256l14-24h22l-14 24z',K,'opacity=".75"') for k in range(4))
  +rect(60,98,12,62,'#1a2140',3,S)+rect(184,98,12,62,'#1a2140',3,S)+rect(30,70,196,44,'#1a2140',8,S)+gl_(''.join(P(f'M{48+k*44} 78l16 14-16 14h14l16-14-16-14z',ac) for k in range(4)))
  +gl_('<circle cx="66" cy="54" r="12" fill="#ff6a5a"/><circle cx="190" cy="54" r="12" fill="#ff6a5a"/>'))
c0,c1,seam,wire,wt,wl,wf,gl,ac=T[2]
C[2,1]=(lg('a',(0,'#0a3a3c'),(.25,'#1d7a76'),(.5,'#2aa39a'),(1,'#07282a'),v=False)+lg('l',(0,'#bafff2'),(1,gl)),
  '<ellipse cx="128" cy="272" rx="106" ry="30" fill="#0f5a58" '+S+'/>'+P('M34 74v196q94 40 188 0V74z','url(#a)',S)+rect(70,104,116,146,'#04181b',14,S)
  +gl_(P('M76 170q26-14 52 0t52 0v66q0 8-8 8H84q-8 0-8-8z','url(#l)','opacity=".85"'))+''.join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="#eafffb" opacity=".8"/>' for x,y,r in((96,206,6),(120,190,4),(150,216,7),(162,186,4)))
  +f'<ellipse cx="128" cy="74" rx="94" ry="28" fill="#1d7a76" {S}/><ellipse cx="128" cy="70" rx="56" ry="15" fill="#0a2226" stroke="{gl}" stroke-width="5"/>'+ln('M34 128q94 36 188 0',wl,4,.35))
C[2,2]=(lg('a',(0,'#0f4a50'),(1,'#06262a'))+lg('h',(0,ac),(1,'#1a4aa0')),
  P('M40 296l18-74h140l18 74z','url(#a)',S)+P('M30 226l22-34h152l22 34z',wt,S)+rect(66,240,124,14,'#04181b',4)+gl_(''.join(rect(72+k*20,243,12,8,gl if k%3 else ac,2) for k in range(6)))
  +f'<path d="M52 192L34 44h188l-18 148z" fill="url(#h)" opacity=".28"/>'+gl_(f'<path d="M34 44h188l-14 116H48z" fill="none" stroke="{ac}" stroke-width="5"/>'+ln('M62 78h70M66 98h108M70 118h48','#cfe6ff',7,.85)+ln('M150 142l18-26 14 14 16-34',gl,6)))
c0,c1,seam,wire,wt,wl,wf,gl,ac=T[3]
C[3,1]=(lg('v',(0,wt),(1,wf)),
  rect(18,96,220,200,'url(#v)',10,S)+''.join(rect(32+k*68,64,56,218,'#1a0a26',12,S)+rect(46+k*68,50,28,18,'#a8a0c0',4,S)+gl_(''.join(rect(42+k*68,240-j*30,36,20,(ac if j<n else '#3a1c4a'),4) for j in range(5))) for k,n in enumerate((4,2,5)))
  +rect(18,272,220,24,wt,6,S)+ln('M60 48q30-30 68 0M128 48q34-30 68 0','#ff6ad8',7,.9))
C[3,2]=(lg('m',(0,'#7a5a96'),(.45,'#c9a8e6'),(1,'#3a1c4e'),v=False)+lg('v',(0,wt),(1,wf)),
  rect(94,30,68,266,'url(#m)',10,S)+rect(10,176,236,60,'url(#m)',12,S)+rect(80,52,96,26,wt,6,S)+rect(80,262,96,30,wt,6,S)+rect(14,166,24,80,wt,6,S)+rect(218,166,24,80,wt,6,S)
  +f'<circle cx="128" cy="152" r="62" fill="none" stroke="{K}" stroke-width="26"/><circle cx="128" cy="152" r="62" fill="none" stroke="{gl}" stroke-width="15"/>'+''.join(f'<path transform="rotate({k*60+30} 128 152)" d="M128 152v-56" stroke="{K}" stroke-width="16"/><path transform="rotate({k*60+30} 128 152)" d="M128 152v-56" stroke="{gl}" stroke-width="8"/>' for k in range(6))+f'<circle cx="128" cy="152" r="20" fill="{ac}" {S}/>')
c0,c1,seam,wire,wt,wl,wf,gl,ac=T[4]
cr=lambda x,w,t,b,h:P(f'M{x} {t}l{w} 44v{b-t-60}l-{w} 28-{w}-28V{t+44}z',h,S)+P(f'M{x} {t}l{w} 44v{b-t-60}l-{w} 28z','#0a1a50','opacity=".35"')+ln(f'M{x-w*.5} {t+54}v{b-t-110}','#fff',5,.6,'stroke-linecap="round"')
C[4,1]=(lg('a',(0,'#d8fbff'),(.4,'#6fc8ff'),(1,'#2a4ac0'))+lg('b',(0,'#ecd8ff'),(.4,'#a878ff'),(1,'#3a2aa0')),
  f'<ellipse cx="128" cy="280" rx="108" ry="26" fill="{wt}" {S}/>'+cr(64,34,122,284,'url(#b)')+cr(196,32,104,284,'url(#a)')+cr(130,42,24,302,'url(#a)'))
C[4,2]=(lg('a',(0,'#33489a'),(1,'#121b4a')),
  P('M52 296l12-244 64-34 64 34 12 244z','url(#a)',S)+P('M128 18l64 34 12 244h-76z','#060b26','opacity=".35"')+gl_(ln('M92 92h72M92 92l36 38 36-38M128 130v44M100 174h56M100 174v34h56v-34M112 236h32',ac,8))+ln('M64 52l64 26 64-26',gl,4,.7)+rect(36,276,184,22,wt,5,S))
c0,c1,seam,wire,wt,wl,wf,gl,ac=T[5]
PG=lg('p',(0,'#ffe99a'),(.4,'#e8a52a'),(1,'#8a4a08'),v=False)
C[5,1]=(PG,P('M36 296h184l-18-34H54z',wt,S)+P('M66 264V150l22-18 14 16 20-34 18 26 22-12 28 30v106z','url(#p)',S)+''.join(ln(f'M{88+k*27} 168v84','#7a3a08',7,.6) for k in range(4))+ln('M140 142l-14 34 20 22-12 40',K,5,.8)
  +P('M150 296l10-44 52-16 34 26-8 34z','url(#p)',S)+ln('M176 252l8 40M204 244l8 50','#7a3a08',6,.6)+P('M14 296l8-26 30-4 14 30z','#c8862a',S)+gl_(P('M92 200l10-10 10 10-10 10z',ac)))
C[5,2]=(PG+lg('f',(0,'#ff4a2a'),(.55,'#ff9a2a'),(1,'#ffe98a')),
  P('M62 296h132l-14-26H76z',wt,S)+P('M104 270l8-66h32l8 66z','url(#p)',S)+gl_(P('M74 150q-22-62 28-100-4 34 16 42 0-46 34-72-6 44 24 66 26 34 6 64z','url(#f)'))+P('M104 150q-10-34 16-54 2 20 18 26 14 12 10 28z','#fff2b0')
  +P('M36 142h184l-26 66H62z','url(#p)',S)+rect(28,132,200,22,wl,8,S)+gl_(P('M116 180l12-14 12 14-12 14z',ac)))
for (lv,k),(d,b) in C.items():raw(f'cover_{k}',lv,256,320,d+G,SH+b)
# ---------- 失控車輛：側面朝右的懸浮車 ----------
out('car_runaway',f'{LEV}/car_runaway.png',256,200,lg('a',(0,'#ffb04a'),(.5,'#e8702a'),(1,'#8a2e1a'))+lg('w',(0,'#bfe8ff'),(1,'#2a5a9a'))+lg('t',(0,'#25e6ff'),(1,'#25e6ff00'))+G,
  '<ellipse cx="128" cy="184" rx="112" ry="13" fill="#000" opacity=".45"/>'+gl_(P('M46 164h44l-8 14H54zM168 164h44l-8 14h-28z','#25e6ff'))
  +P('M14 116l10-28 44-10 34-42h70l34 42 34 12 6 26-4 30-18 12H30l-14-10z','url(#a)',S)+P('M82 78l26-32h26v32zM144 46h24l26 32h-50z','url(#w)','stroke="#0a0f22" stroke-width="5" stroke-linejoin="round"')
  +P('M18 126h226l-3 16H20z','#3a1420')+rect(40,146,52,20,'#1a2140',8,S)+rect(164,146,52,20,'#1a2140',8,S)+ln('M138 82v42M60 98h34','#7a2814',5)
  +gl_(rect(222,98,20,14,'#fff2b0',4)+rect(14,100,12,18,'#ff3a4a',3)+rect(116,26,30,10,'#ff3a4a',4))+P('M152 100l14 0-8 14h12l-24 26 7-19h-11z','#ffe98a','stroke="#0a0f22" stroke-width="3"'))
# ---------- 閘門（灰階，程式染成紅＝關、綠＝開）----------
def gate(lv,b):out(f'gate_{lv}',f'{LEV}/gate_{lv}.png',128,512,lg('m',(0,'#fff'),(1,'#9ab')) +glow('g',4),b+''.join(rect(6,y,116,42,'url(#m)',8,'stroke="#223" stroke-width="5"')+rect(38,y+17,52,8,'#223',3) for y in(2,468)))
gate(1,rect(50,40,28,432,'#cfd6e4',6,'stroke="#223" stroke-width="4"')+''.join(P(f'M50 {80+k*52}l28-24v24l-28 24z','#334') for k in range(8))+gl_(''.join(f'<circle cx="64" cy="{70+k*124}" r="9" fill="#fff"/>' for k in range(4))))
gate(2,rect(44,40,40,432,'#fff',0,'opacity=".25"')+gl_(''.join(f'<polygon points="{poly(64,76+k*45,24,6,0)}" fill="#fff" fill-opacity=".25" stroke="#fff" stroke-width="5"/>' for k in range(9))))
gate(3,gl_(''.join(rect(x,40,8,432,'#fff',4) for x in(36,60,84)))+''.join(rect(26,126+k*84,76,16,'#9ab',4,'stroke="#223" stroke-width="4"') for k in range(4)))
gate(4,gl_(ln('M64 40v432','#fff',8,.7))+''.join(P(f'M64 {44+k*48}l30 28-30 28-30-28z','#fff','opacity=".85" stroke="#223" stroke-width="4"')+P(f'M64 {44+k*48}l30 28-30 28z','#9ab') for k in range(9)))
gate(5,''.join(rect(x,40,14,432,'#e8ecf4',5,'stroke="#223" stroke-width="4"') for x in(28,86))+gl_(''.join(P(f'M64 {60+k*54}l22 26-22 26-22-26z','none','stroke="#fff" stroke-width="7"') for k in range(8))))
# ---------- 地面痕跡（不擋路；顏色暗，避免和子彈、危害區混在一起）----------
def dec(lv,k,b,o=.55):raw(f'decor_{k}',lv,256,256,G,f'<g opacity="{o}">{b}</g>')
chev=lambda c:''.join(P(f'M{40+k*60} 78h34l36 50-36 50H{40+k*60}l36-50z',c) for k in range(3))
crack=lambda c,w=6:ln('M20 60l46 24 18 44 52 6 22 50 62 34M84 128l-34 40M136 134l30-50 40-18M158 184l-10 48',c,w,1,'stroke-linejoin="round"')
c=T[1];dec(1,0,chev(c[3]),.45);dec(1,1,crack('#05070f',11)+crack(c[3],2));dec(1,2,ln('M10 90q70-40 120 6t120-8M6 112q74-40 122 8t122-8','#05070f',12)+ln('M22 176h210',c[3],2,.5),.6)
dec(1,3,''.join(rect(44+k*44+random.randrange(-5,6),(96 if k%2 else 138)+j*13,24-j*5,8,c[7],1,f'opacity="{.95-k*.18:.2f}"') for k in range(5) for j in range(3)),.6)
c=T[2];dec(2,0,''.join(ln(f'M0 {96+k*16}h70q30 0 30 30v0q0 30 30 30h126',('#061417',c[3],'#0f5a58')[k],9) for k in range(3)),.75)
dec(2,1,rect(56,56,144,144,c[2],10,f'stroke="{c[3]}" stroke-width="5"')+''.join(rect(76+(k%5)*22,78+(k//5)*28,12,12,c[7] if random.random()<.45 else c[4],2) for k in range(20)),.65)
dec(2,2,''.join(f'<text x="{30+x*34}" y="{64+y*40}" font-family="DejaVu Sans Mono" font-weight="bold" font-size="30" fill="{c[3]}">{random.choice("#$%@?0XF7")}</text>' for x in range(6) for y in range(5) if random.random()<.75),.6)
dec(2,3,ln('M128 20v60l-60 48v108M128 80l60 48v108',c[3],7)+dots(((128,20),(68,236),(188,236),(128,80)),12,c[7]),.55)
c=T[3];dec(3,0,rect(28,92,200,72,c[2],6)+''.join(P(f'M{34+k*38} 160l32-64h20l-32 64z',c[8],'opacity=".6"') for k in range(5)),.55)
dec(3,1,P('M40 140q-10-60 60-64 40-40 84 0 60 10 40 66-6 56-70 46-40 30-74-2-40-6-40-46z','#0a0612')+P('M70 132q0-36 40-36 30-22 52 2',"none",f'stroke="{c[3]}" stroke-width="6" stroke-linecap="round"'),.65)
dec(3,2,ln('M20 200q50-120 110-60t106-90M20 220q70-110 120-54t96-70M40 236q60-90 110-40t86-60','#c03a70',4),.6)
dec(3,3,rect(0,104,256,48,c[2])+ln('M0 116h256','#6a4a86',10)+ln('M0 138h256',c[4],8)+rect(52,96,26,64,c[4],5,f'stroke="{K}" stroke-width="4"')+rect(178,96,26,64,c[4],5,f'stroke="{K}" stroke-width="4"'),.75)
c=T[4];dec(4,0,ln('M36 128a92 40 0 1 0 184 0a92 40 0 1 0-184 0',c[3],5)+ln('M128 36a40 92 0 1 0 0 184a40 92 0 1 0 0-184',c[3],5)+dots(((206,108),(100,60)),9,c[7])+dots(((128,128),),14,c[8]),.55)
st=((30,70),(88,42),(120,104),(186,80),(226,146),(150,170),(92,214));dec(4,1,ln('M'+'L'.join(f'{x} {y}' for x,y in st),c[3],3)+dots(st,8,c[7]),.6)
dec(4,2,crack('#04081a',10)+crack(c[8],3),.7);dec(4,3,''.join(P(f'M{x} {y}l{w} {h}-{w} {h}-{w}-{h}z',c[3])+P(f'M{x} {y}l{w} {h}-{w} {h}z',c[4]) for x,y,w,h in((70,70,14,26),(150,48,10,20),(188,140,16,30),(96,168,12,22))),.75)
c=T[5];dec(5,0,ln('M128 14a114 114 0 0 1 114 114M128 48a80 80 0 0 1 80 80M128 82a46 46 0 0 1 46 46M14 128a114 114 0 0 0 114 114M48 128a80 80 0 0 0 80 80',c[3],8),.5)
dec(5,1,crack('#0c0304',14)+crack('#ff7a2a',4),.7);dec(5,2,''.join(rect(24+x*54,40+y*46,44,34,c[2],4,f'stroke="{c[3]}" stroke-width="3"')+f'<text x="{46+x*54}" y="{64+y*46}" text-anchor="middle" font-family="DejaVu Sans Mono" font-weight="bold" font-size="20" fill="{c[3]}">{random.choice("0123456789ABCDEF")}{random.choice("0123456789ABCDEF")}</text>' for x in range(4) for y in range(4) if random.random()<.8),.6)
dec(5,3,ln('M8 40q80 10 90 80t70 60 80 60M98 120q-40 20-60 90M128 164q40-20 90-90M168 180q10 30-6 66','#0e0506',17,1,'stroke-linecap="round"')+ln('M8 40q80 10 90 80t70 60 80 60M128 164q40-20 90-90','#7a2a1a',6,1,'stroke-linecap="round"'),.8)
# ---------- 牆面設備（貼在 wall_front 下半部；上半是牆頂，留空）----------
def wp(lv,k,b,d=''):raw(f'wallprop_{k}',lv,256,256,G+d,b)
box=lambda x,y,w,h,c,f='#060a18':rect(x,y,w,h,f,8,f'stroke="{K}" stroke-width="10"')+rect(x,y,w,h,f,8,f'stroke="{c}" stroke-width="5"')
c=T[1];wp(1,0,box(36,108,184,104,c[7])+gl_(ln('M60 188l26-52 26 52M69 170h34',c[8],8)+ln('M136 140h60M136 160h44M136 180h54','#6ae0ff',7)))
wp(1,1,box(46,112,164,92,c[8],'#1a0c10')+gl_(P('M128 122l40 70H88z','none',f'stroke="{c[8]}" stroke-width="8" stroke-linejoin="round"')+ln('M128 146v22M128 176v6',c[8],8)))
c=T[2];wp(2,0,box(30,106,196,110,c[7],'#02100f')+gl_(ln('M44 170h34l12-34 20 62 18-46 12 18h70',c[7],6)))
wp(2,1,box(76,104,104,114,c[8],'#04101c')+gl_(rect(102,154,52,44,c[8],6)+ln('M112 154v-16a16 16 0 0 1 32 0v16',c[8],8))+dots(((128,174),),7,'#04101c'))
c=T[3];wp(3,0,f'<circle cx="128" cy="164" r="58" fill="#0c0414" stroke="{K}" stroke-width="12"/><circle cx="128" cy="164" r="56" fill="none" stroke="{c[7]}" stroke-width="6"/>'+''.join(f'<path transform="rotate({k*72} 128 164)" d="M128 164q28-14 18-48-22-2-28 16z" fill="{c[5]}" opacity=".6"/>' for k in range(5))+f'<circle cx="128" cy="164" r="11" fill="{c[8]}"/>')
wp(3,1,box(40,112,176,96,c[8],'#0c0414')+gl_(''.join(rect(58+k*22,192-h,14,h,c[8] if h<56 else c[7],2) for k,h in enumerate((24,40,58,34,64,46,28)))))
c=T[4];wp(4,0,box(34,108,188,104,c[7],'#050a22')+gl_(ln('M50 160q16-40 32 0t32 0 32 0 32 0 26 0',c[8],6)+ln('M50 160q16 40 32 0t32 0 32 0 32 0 26 0',c[7],4,.7)))
wp(4,1,f'<circle cx="128" cy="162" r="52" fill="#050a22" stroke="{K}" stroke-width="12"/>'+gl_(f'<circle cx="128" cy="162" r="50" fill="none" stroke="{c[8]}" stroke-width="6"/><ellipse cx="128" cy="162" rx="34" ry="16" fill="none" stroke="{c[7]}" stroke-width="6"/><circle cx="128" cy="162" r="10" fill="{c[7]}"/>'))
c=T[5];wp(5,0,box(50,108,156,104,c[7],'#1c0706')+gl_(''.join(f'<circle cx="128" cy="160" r="{r}" fill="none" stroke="{c[7]}" stroke-width="5"/>' for r in(14,28,42))))
wp(5,1,box(38,112,180,96,c[8],'#1c0706')+gl_(ln('M58 140l22 20-22 20M94 182h40',c[7],8)+rect(146,164,20,20,c[7],2)))
# ---------- 區域編號（白色，程式染色）----------
for k in range(4):
    out(f'zone_{k+1}',f'{LEV}/zone_{k+1}.png',512,256,'',f'<text x="256" y="176" text-anchor="middle" font-family="DejaVu Sans Mono" font-weight="bold" font-size="150" fill="#fff">{"0%d"%(k+1) if k<3 else "CORE"}</text>'+rect(40,206,432,8,'#fff',4)+rect(40,40,432,8,'#fff',4)+''.join(rect(40+j*24,222,14,14,'#fff',2) for j in range(k+1)))
# ---------- 特效 ----------
out('fx_spark',f'{COM}/fx_spark.png',128,128,lg('a',(0,'#ffffff00'),(.6,'#fff'),(1,'#fff'),v=False)+'<filter id="b"><feGaussianBlur stdDeviation="3"/></filter>','<path d="M2 64Q80 34 118 52q10 12 0 24Q80 94 2 64z" fill="url(#a)" filter="url(#b)"/><path d="M20 64q60-14 92-7 8 7 0 14-32 7-92-7z" fill="#fff"/>')
out('fx_shard',f'{COM}/fx_shard.png',128,128,glow('g',4),gl_(P('M22 40l60-18 26 44-40 42-44-18z','#fff','opacity=".9"'))+P('M22 40l60-18-14 86-44-18z','#8a94b0','opacity=".55"')+rect(56,52,16,16,'#fff',2))
out('shield_bubble',f'{COM}/shield_bubble.png',256,256,rg('a',(0,'#fff',0),(.62,'#fff',.05),(.88,'#fff',.35),(.97,'#fff',.95),(1,'#fff',0))+glow('g',3),
  '<circle cx="128" cy="128" r="126" fill="url(#a)"/>'+f'<g opacity=".4">'+''.join(f'<polygon points="{poly(128+x*52+(26 if y%2 else 0),128+y*45,28,6,30)}" fill="none" stroke="#fff" stroke-width="3"/>' for x in(-2,-1,0,1,2) for y in(-2,-1,0,1,2) if math.hypot(x*52+(26 if y%2 else 0),y*45)<88)+'</g>'+ln('M52 72q26-38 66-42','#fff',9,.85,'stroke-linecap="round"'))
from concurrent.futures import ThreadPoolExecutor
with ThreadPoolExecutor(4) as ex:
    for r in ex.map(lambda j:subprocess.run(j,capture_output=True,text=True),JOBS):
        if r.returncode or r.stderr:print(r.args,r.stderr[:200])
print(len(JOBS),'張')
