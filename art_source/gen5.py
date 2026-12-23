"""五關主題地磚（256 px = 2×2 單位）：floor_0–2、door、wall、wall_front、void、cover（256×320，高 2.5 單位）。輸出 Art/Game/Maps/levelN/。"""
import math,random,subprocess,os
exec(open('gen.py').read().split("# ---------- 玩家 ----------")[0])
JOBS=[]
def raw(n,lv,w,h,defs,body):
    d=f'{OUT}/Maps/level{lv}';os.makedirs(d,exist_ok=True);os.makedirs('svg',exist_ok=True)
    f=f'svg/l{lv}_{n}.svg';open(f,'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}"><defs>{defs}</defs>{body}</svg>')
    JOBS.append(['rsvg-convert',f,'-o',f'{d}/{n}.png'])
rect=lambda x,y,w,h,f,r=0,x2='':f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{f}" {x2}/>'
ln=lambda d,c,w=4,o=1,x='':f'<path d="{d}" stroke="{c}" stroke-width="{w}" fill="none" opacity="{o}" {x}/>'
dots=lambda pts,r,f,o=1:''.join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{f}" opacity="{o}"/>' for x,y in pts)
C4=((20,20),(236,20),(20,236),(236,236))
# 主題色：地板底、地板亮、縫線、線路、牆頂、牆頂亮、牆面、發光、點綴
T={1:('#141a30','#1a2140','#0c1022','#3f56b8','#3a2a78','#8f6cff','#221550','#b07aff','#ff9a3c'),
   2:('#0a2226','#0f2d32','#061417','#1a9a88','#0f5a58','#3df0cc','#0a3336','#3dffd8','#4aa8ff'),
   3:('#231433','#2d1a42','#150b21','#a03ad0','#5a2470','#ff6ad8','#36123f','#ff5ad0','#c8ff3d'),
   4:('#0d1633','#121d44','#070c1f','#3a7ae0','#1f3f8c','#7fe0ff','#101f55','#8ff0ff','#c08aff'),
   5:('#2a1014','#36161a','#17070a','#c8862a','#7a2a1a','#ffd84a','#451208','#ffc72e','#ff4a4a')}
random.seed(5)
for lv,(c0,c1,seam,wire,wt,wl,wf,gl,ac) in T.items():
    G=glow('g',4)
    base=rect(0,0,256,256,seam)
    # ---- 地板 ----
    if lv==1:   # 柏油路面
        tex=''.join(rect(random.randrange(4,248),random.randrange(4,248),3,3,'#fff',1,f'opacity=".0{random.randrange(3,9)}"') for _ in range(70))
        p=base+rect(1,1,254,254,c0,4)+tex
        f=[p+ln('M0 128h256',c1,3,.6),p+ln('M28 128h84M144 128h84','#e8ecff',10,.28),p+rect(52,70,152,116,c1,10)+ln('M66 84h124M66 102h124M66 120h124M66 138h124M66 156h124M66 172h124',seam,7)+rect(52,70,152,116,'none',10,f'stroke="{wire}" stroke-width="4" opacity=".7"')]
    elif lv==2: # 高架地板
        p=base+rect(3,3,122,122,c0,6)+rect(131,3,122,122,c1,6)+rect(3,131,122,122,c1,6)+rect(131,131,122,122,c0,6)
        f=[p,p+''.join(rect(152+k*14,24,6,80,seam,3) for k in range(6)),p+ln('M0 64h70l24 24v100l20 20h142',wire,5,.7)+dots(((94,130),(190,208)),8,gl,.9)]
    elif lv==3: # 金屬格柵
        p=base+rect(3,3,250,250,c0,8)+ln('M3 128h250M128 3v250',seam,5)+dots(C4,6,c1)
        f=[p,p+rect(20,20,216,216,seam,8)+''.join(ln(f'M{28+k*26} 28v200',c1,11) for k in range(9)),p+ln('M128 0v60l36 36v64l-36 36v60',wire,6,.65)+rect(112,112,32,32,wire,5,'opacity=".5"')+rect(120,120,16,16,gl,3)]
    elif lv==4: # 六角晶格
        hx=''.join(f'<polygon points="{poly(x,y,41,6,30)}" fill="{c1 if (i+j)%3==0 else c0}" stroke="{seam}" stroke-width="5"/>' for j,y in enumerate(range(0,321,64)) for i,x in enumerate(range(-37 if j%2 else 0,300,74)))
        p=base+hx
        f=[p,p+f'<polygon points="{poly(111,128,41,6,30)}" fill="{wire}" opacity=".28"/><polygon points="{poly(111,128,30,6,30)}" fill="none" stroke="{gl}" stroke-width="4" opacity=".7"/>',p+dots([(random.randrange(16,240),random.randrange(16,240)) for _ in range(14)],3,gl,.7)]
    else:       # 紅金電路大理石
        p=base+rect(3,3,250,250,c0,4)+f'<path d="M128 8l120 120-120 120L8 128z" fill="{c1}" stroke="{seam}" stroke-width="4"/>'
        f=[p,p+ln('M128 60l68 68-68 68-68-68z',wire,6,.75)+dots(((128,128),),12,gl,.8),p+ln('M0 128h72l24-24h64l24 24h72M128 0v72M128 256v-72',wire,5,.6)+dots(((96,104),(160,104),(128,72),(128,184)),7,gl,.8)]
    for k,b in enumerate(f):raw(f'floor_{k}',lv,256,256,G,b)
    raw('door',lv,256,256,G,base+rect(2,2,252,252,c1,4)+''.join(f'<path d="M{k*64-64} 256L{k*64+64} 0h30L{k*64-34} 256z" fill="{ac}" opacity=".2"/>' for k in range(6))+rect(2,2,252,252,'none',4,f'stroke="{ac}" stroke-width="6" opacity=".55"'))
    # ---- 牆：頂面與正面（南邊是地板時用 wall_front）----
    W=lg('w',(0,wl),(.12,wt),(1,wf))+lg('v',(0,wt),(1,wf))+G
    mot={1:ln('M-10 70l80-80M30 130L150 10M90 150L230 10M150 170L270 50M210 190l60-60',ac,14,.5)+rect(0,176,256,18,wl,0,'opacity=".55"'),
         2:''.join(rect(22+k*36,30,22,150,wf,5)+rect(27+k*36,40+(k*53)%90,12,26,gl,3,'opacity=".8"') for k in range(6)),
         3:''.join(rect(30,34+k*30,196,14,wf,6) for k in range(5))+dots(((18,24),(238,24),(18,192),(238,192)),6,wl),
         4:f'<path d="M40 196L88 40l40 156zM120 196l46-176 50 176z" fill="{wl}" opacity=".35"/><path d="M88 40l14 156M166 20l10 176" stroke="{gl}" stroke-width="5" opacity=".7"/>',
         5:rect(28,24,44,170,wl,8,'opacity=".75"')+rect(184,24,44,170,wl,8,'opacity=".75"')+ln('M96 180V84l32-40 32 40v96',gl,6,.7)+dots(((128,118),),15,ac)}[lv]
    raw('wall',lv,256,256,W,rect(0,0,256,256,K)+rect(2,2,252,252,'url(#v)',6)+rect(26,26,204,204,wf,10,f'stroke="{wl}" stroke-width="4" opacity=".9"')+f'<g opacity=".32" transform="translate(44 44) scale(.66)">{mot}</g>'+dots(C4,6,wl,.7))
    raw('wall_front',lv,256,256,W,rect(0,0,256,256,K)+rect(2,2,252,86,'url(#v)',6)+ln('M8 10h240',wl,6,.8)+rect(2,88,252,166,wf,0)+f'<g transform="translate(0 90) scale(1 .78)"><clipPath id="c"><rect x="2" y="0" width="252" height="210"/></clipPath><g clip-path="url(#c)">{mot}</g></g>'+f'<g filter="url(#g)">{rect(6,84,244,8,gl,4)}</g>'+rect(2,238,252,16,K,0,'opacity=".6"'))
    # ---- 關卡外 ----
    if lv==1:v=''.join(rect(x,y,w,h,'#0c1230')+''.join(rect(x+6+(i%3)*12,y+8+(i//3)*16,5,7,random.choice(('#ffd27a','#6aa8ff','#16204a','#16204a'))) for i in range(9) if y+14+(i//3)*16<y+h and x+12+(i%3)*12<x+w) for x,y,w,h in((8,20,50,96),(70,60,46,70),(130,16,54,110),(198,44,48,80),(20,140,60,100),(96,150,48,90),(160,146,70,96)))
    elif lv==2:v=''.join(f'<text x="{x}" y="{y}" font-family="DejaVu Sans Mono" font-size="20" fill="#12554c" opacity="{random.uniform(.3,.9):.1f}">{random.choice("01")}</text>' for x in range(10,250,30) for y in range(24,256,28) if random.random()<.7)
    elif lv==3:v=ln('M40 0v256M128 0v256M216 0v256','#2a1238',12)+ln('M0 60h256M0 190h256','#2a1238',8)+dots(((40,60),(128,190),(216,60)),7,'#7a2a98')
    elif lv==4:v=dots([(random.randrange(4,252),random.randrange(4,252)) for _ in range(26)],2,'#cfe6ff',.8)+dots([(random.randrange(4,252),random.randrange(4,252)) for _ in range(8)],4,'#8a7bff',.6)
    else:v=ln('M0 64h256M0 192h256M64 0v256M192 0v256','#4a1410',4)+ln('M0 128h256M128 0v256','#8a2a12',3,.7)+dots(((128,128),),6,'#ff7a2a')
    raw('void',lv,256,256,G,rect(0,0,256,256,('#070a1a','#030c0e','#0e0617','#04081a','#120406')[lv-1])+v)
    # ---- 掩體 ----
    top=f'<path d="M10 70L40 14h176l30 56z" fill="{wt}" stroke="{K}" stroke-width="6" stroke-linejoin="round"/>';sh='<ellipse cx="128" cy="300" rx="122" ry="18" fill="#000" opacity=".45"/>'
    led=lambda n:''.join(rect(40+(k%6)*30,112+(k//6)*44,18,8,random.choice((gl,ac,'#16404a')),2) for k in range(n))
    bod=f'<rect x="10" y="68" width="236" height="232" rx="8" fill="url(#v)" stroke="{K}" stroke-width="6"/>'
    if lv==1:o='<path d="M24 180l20-70 34-26h100l34 26 20 70v96H24z" fill="#8f2f4a" stroke="#0a0f22" stroke-width="7" stroke-linejoin="round"/><path d="M24 180h208v96H24z" fill="#5c1a34"/><path d="M60 174l14-52 18-14h72l18 14 14 52z" fill="#0c1428" stroke="#0a0f22" stroke-width="5"/><path d="M76 166l10-38 12-10h30l-18 48z" fill="#7fb8ff" opacity=".45"/><path d="M150 118l-20 30 24 10-14 18" stroke="#cfe4ff" stroke-width="3" fill="none"/>'+f'<rect x="34" y="196" width="40" height="22" rx="6" fill="#ffe9a0" stroke="#0a0f22" stroke-width="4"/><rect x="182" y="196" width="40" height="22" rx="6" fill="#3a2430" stroke="#0a0f22" stroke-width="4"/><rect x="88" y="200" width="80" height="26" rx="4" fill="#140a14"/><rect x="18" y="236" width="220" height="22" rx="6" fill="#b8c2de" stroke="#0a0f22" stroke-width="5"/><rect x="34" y="268" width="36" height="30" rx="6" fill="#10141f"/><rect x="186" y="268" width="36" height="30" rx="6" fill="#10141f"/>'+f'<g filter="url(#g)"><path d="M100 92q-10-30 16-46-2 16 8 20 2-30 22-44-2 26 14 38 8 16-4 32z" fill="{ac}"/><path d="M118 92q-4-16 12-26 2 14 10 16 2 6-2 10z" fill="#ffe9a0"/></g>'
    elif lv==2:o=top+bod+''.join(rect(26,86+k*44,204,36,'#04181b',5,f'stroke="{wl}" stroke-width="2"') for k in range(4))+f'<g filter="url(#g)">{led(22)}</g>'+rect(26,264,204,24,'#04181b',4)+''.join(rect(34+k*20,270,10,12,wt,2) for k in range(10))
    elif lv==3:o=top+bod+f'<circle cx="128" cy="182" r="82" fill="#140820" stroke="{wl}" stroke-width="6"/>'+''.join(f'<path transform="rotate({k*60} 128 182)" d="M128 182q36-20 26-66-28-4-38 22z" fill="{wl}" opacity=".75" stroke="{K}" stroke-width="4"/>' for k in range(6))+f'<circle cx="128" cy="182" r="18" fill="{ac}" stroke="{K}" stroke-width="5"/>'+dots(((28,88),(228,88),(28,282),(228,282)),8,wl)
    elif lv==4:o=f'<ellipse cx="128" cy="276" rx="100" ry="28" fill="{wt}" stroke="{K}" stroke-width="6"/><path d="M50 270V90q0-64 78-64t78 64v180q-78 34-156 0z" fill="{gl}" opacity=".22"/><path d="M50 270V90q0-64 78-64t78 64v180" fill="none" stroke="{gl}" stroke-width="7"/><g filter="url(#g)"><polygon points="{poly(128,170,46,6,30)}" fill="{ac}"/><polygon points="{poly(128,170,24,6,30)}" fill="#fff"/></g>'+ln('M72 100q4-44 44-52','#fff',8,.7,'stroke-linecap="round"')+f'<ellipse cx="128" cy="34" rx="40" ry="14" fill="{wt}" stroke="{K}" stroke-width="5"/>'
    else:o=f'<path d="M36 296h184l-18-34H54z" fill="{wt}" stroke="{K}" stroke-width="6"/><path d="M66 264V70h124v194z" fill="url(#p)" stroke="{K}" stroke-width="7"/><path d="M40 72l14-44h148l14 44z" fill="{wl}" stroke="{K}" stroke-width="6" stroke-linejoin="round"/>'+''.join(ln(f'M{88+k*27} 84v168','#7a3a08',7,.6) for k in range(4))+f'<g filter="url(#g)"><polygon points="{poly(128,166,34,4,0)}" fill="{ac}"/><polygon points="{poly(128,166,15,4,0)}" fill="#fff"/></g>'
    raw('cover',lv,256,320,W+lg('p',(0,'#ffe99a'),(.4,'#e8a52a'),(1,'#8a4a08'),v=False),sh+o)
from concurrent.futures import ThreadPoolExecutor
with ThreadPoolExecutor(4) as ex:
    for r in ex.map(lambda j:subprocess.run(j,capture_output=True,text=True),JOBS):
        if r.returncode or r.stderr:print(r.args,r.stderr[:200])
print(len(JOBS),'張')
