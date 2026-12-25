const L=[
 {n:'高架橋',c:'#C79BFF',cam:[0,470,1000,562],lab:[60,590],lock:[560,690],z:[[130,880,'匝道入口'],[390,810,'收費站封鎖'],[580,740,'斷裂橋面'],[790,740,'神經元核心','Boss']],p:'M-840 880H330L450 740H880',
  t:'城市通往園區的高架道路，從左邊的市區進來，一路在大樓之間爬升。',x:'高架道路的盡頭就是資料核心的西側大門，打倒 Boss 後大門打開。'},
 {n:'資料核心',c:'#3DFFD8',cam:[730,440,900,506],lab:[1130,470],lock:[1160,800],z:[[935,740,'外部節點'],[1190,740,'資料交換區'],[1260,850,'加密通道'],[1410,860,'加密勒索母體','Boss']],p:'M880 740H1260V860H1540',
  t:'園區正中央的主機房，所有資料在這裡交換。',x:'東側機房和伺服器塔底層相連，走過一小段連通道就到。'},
 {n:'伺服器塔',c:'#FF5AD0',cam:[1190,300,1160,652],lab:[1890,610],lock:[1700,620],z:[[1700,860,'底層機房'],[1700,700,'冷卻樓層'],[1700,540,'權限閘道'],[1700,390,'拜占庭崩解體','Boss']],p:'M1540 860H1700V330',
  t:'緊貼資料核心的散熱塔，從一樓一路打到塔頂。',x:'塔頂有升降光束，直接送上停在正上方的奇點主機。'},
 {n:'奇點主機',c:'#8FF0FF',cam:[930,0,1200,675],lab:[1230,218],lock:[1640,185],z:[[1800,255,'外環通道'],[1960,200,'量子艙室'],[1640,140,'潛伏走廊'],[1290,140,'後量子奇點母體','Boss']],p:'M1700 330V255H1960V140H1225',
  t:'懸在塔頂上空的主機平台。路線往左折回，黑洞剛好在資料核心正上方。',x:'黑洞崩解後打開引力井，垂直貫穿資料核心，落到地底。'},
 {n:'終局核心',c:'#FFC72E',cam:[740,850,1048,590],lab:[1750,1130],lock:[1260,1180],z:[[1080,1275,'權限外環'],[1130,1150,'記憶體迴廊'],[1370,1150,'根目錄前廳'],[1460,1280,'Root Genesis Behemoth','Boss']],p:'M1080 1300V1150H1460V1290',
  t:'園區地底的根目錄。它的根系早就伸進前面每一棟建築，入侵就是從這裡往上長的。',x:'打倒 Root Genesis Behemoth 後，整座園區的紅色根系全部熄滅。'}];
const K='#0a0614',RED='#ff3b55',OK='#35e6ff';
let seed=1;const R=()=>(seed=(seed*16807)%2147483647)/2147483647,rr=(a,b)=>a+R()*(b-a);
const rect=(x,y,w,h,f,e='')=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${f}" ${e}/>`;
const path=(d,f,s,w=5,e='')=>`<path d="${d}" fill="${f||'none'}" stroke="${s||'none'}" stroke-width="${w}" stroke-linejoin="round" ${e}/>`;
const circ=(x,y,r,f,e='')=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${f}" ${e}/>`;
const txt=(x,y,s,t,f,e='')=>`<text x="${x}" y="${y}" font-size="${s}" fill="${f}" font-weight="900" ${e}>${t}</text>`;
const O=`stroke="${K}" stroke-width="5" stroke-linejoin="round"`;
const neon=(d,c,w=4)=>path(d,0,c,w*4,'opacity=".18"')+path(d,0,c,w)+path(d,0,'#fff',w*.35,'opacity=".8"');
function tower(x,y,w,b,c,win){ // 遠景大樓
 let s=rect(x,y,w,b-y,c[0],O)+rect(x+w*.62,y+3,w*.38-3,b-y,c[1])+rect(x+4,y+3,5,b-y,c[2]);
 if(R()<.5)s+=rect(x+w*.3,y-34,8,34,c[1],O)+circ(x+w*.3+4,y-38,5,RED);
 for(let j=y+22;j<b-14;j+=24)for(let i=x+18;i<x+w-16;i+=20)if(R()<.42)s+=rect(i,j,11,9,win[R()*win.length|0],`opacity="${i>x+w*.62?.4:.85}"`);
 return s}
function sky(){seed=77;
 let s=rect(-800,0,4800,960,'url(#sky)');
 for(let i=0;i<110;i++)s+=circ(rr(0,2560),rr(0,520),rr(1,3),'#fff',`opacity="${rr(.3,.9)}"`);
 s+=circ(2230,330,250,'#ffb4a8','opacity=".12"')+circ(2230,330,180,'#ffd9c2')+path('M2310 168A180 180 0 0 1 2130 480A180 180 0 0 0 2310 168','#f0a5a8')+circ(2170,290,24,'#f2bcb0')+circ(2245,390,16,'#f2bcb0')+circ(2255,250,12,'#f2bcb0');
 for(const[x,y,w]of[[80,190,420],[520,320,300],[1960,470,520],[2300,170,300]])s+=`<g fill="#6a3f8f" opacity=".6">${rect(x,y,w,20,'#6a3f8f','rx="10"')+rect(x+50,y-18,w*.55,20,'#6a3f8f','rx="10"')+rect(x-40,y+18,w*.7,16,'#6a3f8f','rx="8"')}</g>`;
 for(let x=-20;x<2560;x+=rr(62,100))s+=rect(x,rr(500,680),rr(70,120),460,R()<.5?'#51306f':'#482a68');
 seed=501;for(const[a,b,n]of[[-800,0,34],[2560,4000,62]])for(let i=0;i<n;i++)s+=circ(rr(a,b),rr(0,520),rr(1,3),'#fff',`opacity="${rr(.3,.9)}"`);for(const[a,b]of[[-800,-10],[2540,4000]])for(let x=a;x<b;x+=rr(62,100))s+=rect(x,rr(500,680),rr(70,120),460,R()<.5?'#51306f':'#482a68');return s}
function city(){seed=2024;let s='';
 const A=['#33204f','#24163c','#7a4fa6'],B=['#2b2050','#1d1539','#5a62c4'],W=['#ffd36b','#ff8bd8','#7ae9ff','#ffe9b8'];
 const spec=[[-20,430,130],[130,560,100],[250,350,140],[415,520,95],[540,410,130],[700,540,110],[1895,520,120],[2040,640,110],[2165,560,130],[2320,460,120],[2460,590,130]];
 spec.forEach((q,i)=>s+=tower(q[0],q[1],q[2],935,i%2?A:B,W));
 {const k=seed;seed=909;for(const[a,b]of[[-800,-130],[2600,4000]])for(let x=a,i=0;x<b;i++){const w=rr(95,140);s+=tower(x,rr(430,650),w,935,i%2?A:B,W);x+=w+rr(8,36)}seed=k}const sign=(x,y,t,c)=>rect(x,y,46,t.length*42+18,K,`stroke="${c}" stroke-width="4" rx="4"`)+[...t].map((h,i)=>txt(x+23,y+42+i*42,32,h,c,'text-anchor="middle"')).join('');
 s+=sign(282,380,'入侵中',RED)+sign(568,440,'封鎖','#FF9A3C')+sign(2350,500,'核心區','#7ae9ff');
 // 空中車流
 for(let i=0;i<9;i++){const x=rr(0,700),y=rr(330,520);s+=rect(x,y,34,7,'#7ae9ff','rx="3" opacity=".8"')+rect(x-50,y+2,48,3,'#7ae9ff','opacity=".35"')}
 for(let i=0;i<8;i++){const x=rr(1950,2500),y=rr(480,640);s+=rect(x,y,34,7,'#ff8bd8','rx="3" opacity=".8"')+rect(x+36,y+2,48,3,'#ff8bd8','opacity=".35"')}
 return s}
function ground(){seed=9;
 let s=rect(-810,930,4820,510,'#1a1030')+rect(-810,930,4820,30,'#3a2760',O)+rect(-810,934,4820,6,'#7f5bb8');
 for(const[y,c]of[[1040,'#160d29'],[1180,'#120a22'],[1320,'#0d0719']]){let d=`M-800 ${y}`;for(let x=0;x<=2560;x+=128)d+=`L${x} ${(y+rr(-26,26)).toFixed(0)}`;s+=path(d+`L4000 ${y}V1440H-800Z`,c)}
 for(let i=0;i<46;i++){const x=rr(0,2480),y=rr(985,1400);if(x>720&&x<1830)continue;const w=rr(40,110);s+=rect(x,y,w,26,'#2a1c48',O)+rect(x+8,y+9,w*.4,6,['#7ae9ff','#C79BFF','#ff8bd8'][i%3],'opacity=".55"')}
 for(let i=0;i<14;i++){const x=rr(0,2560);if(x>720&&x<1830)continue;s+=path(`M${x} 960V${rr(1000,1200)}h${rr(-120,120)}V1440`,0,'#2f2052',7)}
 seed=77;for(let i=0;i<34;i++){const x=i<11?rr(-800,-120):rr(2580,3900),y=rr(985,1400),w=rr(40,110);s+=rect(x,y,w,26,'#2a1c48',O)+rect(x+8,y+9,w*.4,6,['#7ae9ff','#C79BFF','#ff8bd8'][i%3],'opacity=".55"')}
 return s}
const draw=[
()=>{seed=5;let s='';
 for(const[x,y]of[[-780,905],[-640,905],[-500,905],[-360,905],[-220,905],[-80,905],[60,905],[200,905],[330,890],[475,770],[640,770],[790,770]])s+=rect(x-15,y,30,932-y,'#4a3866',O)+rect(x+2,y+2,10,928-y,'#2c1f45')+rect(x-32,y,64,18,'#5c4780',O);
 const seg=['M-840 880H330L450 740H545','M630 740H880'];
 for(const d of seg)s+=`<g transform="translate(0 22)">${path(d,0,K,52)+path(d,0,'#2c1f45',42)}</g>`+path(d,0,K,52)+path(d,0,'#584878',42)+path(d,0,'#6d5b92',30)+path(d,0,'#ffe9b8',4,'stroke-dasharray="22 20" opacity=".75"');
 s+=neon('M-840 858H322L440 718H540','#C79BFF',3)+neon('M634 718H880','#C79BFF',3);
 // 斷裂處
 s+=path('M545 716L562 730L548 742L566 758L548 786','none',K,7)+path('M630 716L612 732L628 746L610 764L630 786','none',K,7);
 for(let i=0;i<16;i++){const a=rr(6,17);s+=rect(rr(552,612),rr(705,890),a,a,i%3?'#C79BFF':'#2FD8FF',`stroke="${K}" stroke-width="2"`)}
 // 廢車、收費站、路燈
 const car=(x,y,c)=>path(`M${x} ${y}v-16l12-4 8-14h26l12 14 12 4v16z`,c,K,4)+path(`M${x+20} ${y-20}l6-10h18l8 10z`,'#bfe9ff',K,3)+circ(x+16,y,7,K)+circ(x+54,y,7,K);
 s+=car(166,868,'#FF9A3C')+car(255,872,'#6f7bd6')+car(668,730,'#ff5a78');
 s+=`<g>${path('M340 838V742H470V702','none',K,16)+path('M340 838V742H470','none','#FF9A3C',8)}${rect(352,722,106,34,'#2c1f45',O)}${txt(405,747,24,'STOP',RED,'text-anchor="middle"')}</g>`;
 for(const x of[70,300])s+=path(`M${x} 856V790h26`,0,K,10)+path(`M${x} 856V790h26`,0,'#8d7bb5',4)+circ(x+28,792,7,'#fff2c0')+path(`M${x+28} 796l-34 62h68z`,'#fff2c0',0,0,'opacity=".16"');
 return s},
()=>{seed=12;let s=rect(860,560,620,372,'#14506a',O)+rect(1300,563,177,366,'#0d3850')+rect(864,563,8,366,'#5ff5e0');
 s+=path('M900 560L940 512H1400L1440 560Z','#1b6680',K)+path('M1300 560V512H1400L1440 560Z','#0f435c',K)+rect(1180,470,14,42,'#1b6680',O)+rect(1330,452,14,60,'#1b6680',O)+circ(1337,448,7,RED);
 // 剖面
 s+=rect(886,586,568,326,'#072231',O);
 for(let x=900;x<1440;x+=46){if(x>1000&&x<1150)continue;for(const y of[600,780]){if(y==780&&x>1200)continue;const h=y==600?112:122;s+=rect(x,y,34,h,'#0e4257',`stroke="${K}" stroke-width="4"`)+rect(x+22,y+3,10,h-6,'#0a3042');for(let j=y+12;j<y+h-8;j+=15)s+=rect(x+6,j,rr(6,18),5,R()<.25?RED:'#3DFFD8')}}
 s+=rect(886,752,568,12,'#2a88a0',O)+rect(1210,876,244,12,'#2a88a0',O)+rect(1226,764,68,112,'#072231');
 // 引力井與核心球
 s+=rect(1040,586,80,326,'#0b3a50',O)+circ(1080,655,118,'#3DFFD8','opacity=".12"')+circ(1080,655,72,'#16b8b0',O)+path('M1108 589A72 72 0 0 1 1040 715A86 86 0 0 0 1108 589','#0b7f8a')+circ(1056,630,15,'#d9fff8');
 s+=`<g fill="none" stroke="#9ffff0" stroke-width="5"><ellipse cx="1080" cy="655" rx="112" ry="26" transform="rotate(-18 1080 655)"/><ellipse cx="1080" cy="655" rx="112" ry="22" transform="rotate(28 1080 655)" stroke="#4AA8FF"/></g>`;
 s+=rect(850,692,34,74,'#1b6680',O)+neon('M867 700V758','#3DFFD8',4)+rect(1474,820,74,76,'#1b6680',O)+rect(1480,836,64,44,'#072231')+neon('M900 560H1440','#3DFFD8',3);
 return s},
()=>{seed=31;let s=path('M1540 932L1562 380H1838L1860 932Z','#6b2470',K)+path('M1770 932V380H1838L1860 932Z','#43164f')+path('M1546 928L1567 384','none','#ff9be6',6);
 s+=path('M1590 380L1620 336H1780L1810 380Z','#82308a',K)+path('M1756 380V336H1780L1810 380Z','#4d1a58');
 s+=rect(1656,392,88,520,'#260a30',O);
 for(const y of[470,620,780])s+=rect(1548,y,304,16,'#94409c',O);
 const fan=(x,y,r)=>{let g=circ(x,y,r,'#2b0c36',O)+circ(x,y,r-7,'none','stroke="#FF5AD0" stroke-width="3"');for(let a=0;a<360;a+=60)g+=path(`M${x} ${y}q${r*.5} ${-r*.35} ${r*.72} ${r*.08}q${-r*.3} ${r*.28} ${-r*.72} ${-r*.08}`,'#b657b8',K,3,`transform="rotate(${a} ${x} ${y})"`);return g+circ(x,y,r*.18,'#C8FF3D',`stroke="${K}" stroke-width="3"`)};
 for(const y of[428,545,700,855]){const r=y<450?32:40;s+=fan(1610,y,r)+fan(1794,y,r)}
 for(let y=400;y<900;y+=26)s+=rect(1664,y,72,4,'#5b2466');
 s+=neon('M1562 380H1838','#C8FF3D',3)+neon('M1656 905V395M1744 905V395','#FF5AD0',3);
 for(const x of[1870,1892])s+=path(`M${x-14} 930V600h-24`,0,K,16)+path(`M${x-14} 930V600h-24`,0,'#94409c',8);
 return s},
()=>{seed=40;let s='';
 const deck=(x,y,w)=>path(`M${x} ${y}h${w}l-26 34H${x+26}Z`,'#2c4f9e',K)+path(`M${x+w*.6} ${y}h${w*.4}l-26 34H${x+w*.6}Z`,'#1b3270')+rect(x,y-10,w,14,'#5f8fe0',O);
 s+=rect(1925,140,70,120,'#1b3270',O)+rect(1935,150,22,100,'#2c4f9e');
 s+=deck(1640,278,430)+deck(1215,163,850);
 const pod=(x,b,h,c)=>path(`M${x} ${b}v${-h}q0 -22 22 -22t22 22v${h}z`,'#2c4f9e',K)+path(`M${x+9} ${b-10}v${-h+14}q0 -14 13 -14t13 14v${h-14}z`,c,K,3)+rect(x+14,b-h+4,5,h-22,'#fff','opacity=".7"');
 for(const x of[1740,1855])s+=pod(x,268,28,'#8FF0FF');
 for(const x of[1390,1480,1560,1720,1800])s+=pod(x,153,46,x%3?'#8FF0FF':'#C08AFF');
 for(const[x,y]of[[1890,152],[2025,152],[2030,268]])s+=path(`M${x} ${y}l-12 -34 14 -40 14 40 -8 34z`,'#C08AFF',K,4)+path(`M${x+2} ${y-74}l14 40 -8 34h-6z`,'#7d4fd0');
 for(const x of[1300,1500,1760,2000])s+=path(`M${x-14} ${x>1700?312:197}h28l-9 22h-10z`,'#8FF0FF',K,3);
 s+=neon('M1215 160H2065','#8FF0FF',3)+neon('M1640 275H2070','#8FF0FF',3);
 // 黑洞
 s+=circ(1080,150,130,'#C08AFF','opacity=".16"')+`<g transform="rotate(-14 1080 150)"><ellipse cx="1080" cy="150" rx="146" ry="36" fill="#7d4fd0" stroke="${K}" stroke-width="5"/><ellipse cx="1080" cy="150" rx="122" ry="25" fill="#8FF0FF"/><ellipse cx="1080" cy="150" rx="96" ry="16" fill="#fff"/></g>`+circ(1080,150,64,'#05020c','stroke="#fff" stroke-width="5"')+path('M940 186Q1080 214 1220 116L1214 134Q1085 236 948 200Z','#8FF0FF',K,3);
 for(let i=0;i<14;i++){const a=rr(5,14);s+=rect(rr(930,1230),rr(30,270),a,a,'#8FF0FF',`stroke="${K}" stroke-width="2" opacity=".9"`)}
 return s},
()=>{seed=55;let s=path('M790 1210Q790 1000 1040 985L1560 985Q1800 1010 1790 1220Q1780 1420 1560 1425L1010 1425Q800 1410 790 1210Z','#3d0d1b',K,9)+path('M830 1200Q840 1030 1060 1018L1540 1018Q1750 1040 1748 1210V1330H838Z','#5c1420');
 s+=path('M806 1330Q900 1312 1000 1330T1200 1330T1400 1330T1600 1330T1776 1328Q1750 1420 1560 1422H1010Q830 1410 806 1330Z','#ff5a2a',K)+path('M850 1362q60 -14 120 0t120 0t120 0t120 0t120 0t120 0t100 0','none','#ffc72e',9)+path('M930 1394q60 -12 120 0t120 0t120 0t120 0t120 0','none','#ffe08a',6);
 // 根系樹
 s+=path('M1235 1330Q1262 1230 1232 1130Q1180 1050 1080 1000M1290 1330Q1262 1220 1292 1120Q1350 1050 1480 1000M1262 1330Q1258 1180 1262 1000M1240 1160Q1120 1090 900 1060M1290 1150Q1420 1080 1680 1062','none',K,34,'stroke-linecap="round"')+path('M1235 1330Q1262 1230 1232 1130Q1180 1050 1080 1000M1290 1330Q1262 1220 1292 1120Q1350 1050 1480 1000M1262 1330Q1258 1180 1262 1000M1240 1160Q1120 1090 900 1060M1290 1150Q1420 1080 1680 1062','none','#c8892a',23,'stroke-linecap="round"')+path('M1230 1330Q1254 1230 1226 1134Q1176 1056 1076 1008M1284 1330Q1256 1220 1286 1124','none','#ffe08a',5);
 // 平台、階梯、神殿
 const plat=(x,y,w)=>rect(x,y,w,18,'#ffc72e',O)+rect(x+6,y+18,w-12,16,'#8d3b1c',O);
 s+=plat(1010,1318,150)+rect(1062,1168,36,150,'#8d3b1c',O)+plat(1040,1166,470)+rect(1442,1184,36,60,'#8d3b1c',O);
 for(let y=1186;y<1316;y+=18)s+=rect(1066,y,28,5,'#ffc72e');
 s+=path('M1345 1222L1460 1172L1590 1222Z','#ffc72e',K)+path('M1460 1172L1590 1222H1500Z','#c8892a')+rect(1352,1222,230,16,'#ffe08a',O)+rect(1362,1238,210,82,'#2a0710');
 for(const x of[1366,1406,1506,1546])s+=rect(x,1238,22,82,'#ffc72e',O)+rect(x+13,1240,7,78,'#c8892a');
 s+=plat(1335,1318,262)+path('M1444 1204q16 -20 32 0q-16 20 -32 0z',RED,K,3)+circ(1460,1204,5,'#fff');
 for(const x of[1025,1140,1610])s+=x<1600?path(`M${x-9} 1318h18l5 -16h-28z`,'#c8892a',K,3)+path(`M${x} 1272q18 18 6 30h-14q-10 -12 8 -30z`,'#ff7a2a',K,3):'';
 for(const x of[870,930,1650,1700])s+=path(`M${x-20} 1345l6 -${70+x%50}l28 -8 8 ${78+x%50}z`,'#2a0710',K)+path(`M${x-12} 1340l6 -60`,0,'#ff5a2a',4);
 return s}];
// 鎖定時的外框（剪影）
const sil=[path('M-840 880H330L450 740H880',0,'#1b1230',56),path('M860 560H900L940 512H1400L1440 560H1480V932H860Z','#0b0a1c'),path('M1540 932L1562 380L1620 336H1780L1838 380L1860 932Z','#0b0a1c'),path('M1215 153H2065L2039 197H1995V268H2070L2044 312H1666L1640 268H1925V197H1241Z','#0b0a1c'),path('M790 1210Q790 1000 1040 985L1560 985Q1800 1010 1790 1220Q1780 1420 1560 1425L1010 1425Q800 1410 790 1210Z','#0b0614')];
// 根系：由終局核心伸進每一關
const veins=['M900 1040Q700 1010 560 975T200 965M560 975Q520 940 475 900V800M330 968V900M700 1005Q640 950 640 800','M1080 990Q1060 950 960 930V890M1220 990Q1260 940 1400 925V895','M1480 990Q1600 985 1660 940Q1590 900 1580 800T1590 640T1580 500M1620 965Q1800 960 1830 880T1826 640','M1830 640Q1850 480 1810 360Q1760 330 1790 300M2040 290Q2080 230 2030 185',''];
function buildMap(cur,{labels=true,vb='0 0 2560 1440'}={}){ // cur=1..5 目前關卡，6=全通關
 let s=`<svg xmlns="http://www.w3.org/2000/svg" viewBox="${vb}" preserveAspectRatio="xMidYMid slice" font-family="'Noto Sans TC','Noto Sans CJK TC',sans-serif" role="img" aria-label="世界大地圖"><defs><linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#160b33"/><stop offset=".45" stop-color="#54246f"/><stop offset=".8" stop-color="#c14a7c"/><stop offset="1" stop-color="#ff9a5c"/></linearGradient><linearGradient id="beam" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#8FF0FF" stop-opacity="0"/><stop offset=".5" stop-color="#dffbff" stop-opacity=".9"/><stop offset="1" stop-color="#8FF0FF" stop-opacity="0"/></linearGradient></defs>`;
 s+=sky()+city()+ground();
 if(cur>=5)s+=rect(1052,200,56,330,'url(#beam)');
 if(cur>=4)s+=rect(1672,268,56,80,'url(#beam)');
 [4,0,1,2,3].forEach(i=>{const lock=i+1>cur;s+=`<g class="lv" data-i="${i}">${lock?sil[i]:''}<g ${lock?`opacity="${i==3?.4:.3}"`:''}>${draw[i]()}</g></g>`});
 if(cur>=5)s+=rect(1052,586,56,714,'url(#beam)');
 veins.forEach((d,i)=>{if(!d)return;const ok=i+1<cur,c=ok?OK:RED;s+=path(d,0,K,13,'stroke-linecap="round" opacity=".8"')+(ok?'':path(d,0,c,18,'opacity=".2" stroke-linecap="round"'))+path(d,0,ok?'#3f7fa0':c,6,'stroke-linecap="round"')});
 L.forEach((l,i)=>{if(i+1>cur)return;const now=i+1==cur,c=now?'#fff':OK;
  s+=path(l.p,0,K,17,'stroke-linecap="round"')+path(l.p,0,now?l.c:OK,9,'stroke-linecap="round"')+(now?path(l.p,0,'#fff',9,'stroke-dasharray="16 28" class="flow"'):'');
  l.z.forEach((z,j)=>{const b=j==3,r=b?25:17;s+=b?path(`M${z[0]} ${z[1]-r-5}L${z[0]+r+5} ${z[1]}L${z[0]} ${z[1]+r+5}L${z[0]-r-5} ${z[1]}Z`,now?RED:OK,K,6):circ(z[0],z[1],r,now?l.c:OK,`stroke="${K}" stroke-width="6"`);
   s+=now?(b?path(`M${z[0]-12} ${z[1]-9}l5 7h14l5 -7v14l-7 8h-10l-7 -8z`,'#fff'):labels?txt(z[0],z[1]+8,22,j+1,K,'text-anchor="middle"'):''):path(`M${z[0]-8} ${z[1]}l6 7 11 -13`,0,K,5)});
  if(now){const z=l.z[0];s+=circ(z[0],z[1],24,'none','stroke="#fff" stroke-width="6" class="pulse"')+path(`M${z[0]} ${z[1]-24}l-20 -34h12v-26h16v26h12z`,'#fff',K,5)}});
 L.forEach((l,i)=>{const lock=i+1>cur,ok=i+1<cur;
  if(lock){const[x,y]=l.lock;s+=circ(x,y,42,'#140c28','stroke="#8d7bb5" stroke-width="5"')+path(`M${x-12} ${y-4}v-10a12 12 0 0 1 24 0v10`,0,'#d8ccf2',6)+rect(x-19,y-5,38,28,'#d8ccf2','rx="4"')}
  if(labels){const[x,y]=l.lab,w=lock?210:94+l.n.length*40;const c=lock?'#8d7bb5':ok?OK:l.c;
   s+=`<g class="lv" data-i="${i}">`+path(`M${x} ${y}h${w}l18 18v54h${-w}l-18 -18z`,'#120a24',c,5)+path(`M${x} ${y}h72v72h-54l-18 -18z`,c)+txt(x+37,y+52,44,i+1,'#120a24','text-anchor="middle"')+txt(x+88,y+50,40,lock?'未解鎖':l.n,lock?'#b9aed6':'#fff')+`</g>`}});
 return s+'</svg>'}

const DEFS='<defs><linearGradient id="sky" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="0" y2="960"><stop offset="0" stop-color="#160b33"/><stop offset=".45" stop-color="#54246f"/><stop offset=".8" stop-color="#c14a7c"/><stop offset="1" stop-color="#ff9a5c"/></linearGradient><linearGradient id="beam" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#8FF0FF" stop-opacity="0"/><stop offset=".5" stop-color="#dffbff" stop-opacity=".9"/><stop offset="1" stop-color="#8FF0FF" stop-opacity="0"/></linearGradient></defs>';
const mark=(z,j,now,c)=>{const b=j==3,r=b?25:17;return (b?path(`M${z[0]} ${z[1]-r-5}L${z[0]+r+5} ${z[1]}L${z[0]} ${z[1]+r+5}L${z[0]-r-5} ${z[1]}Z`,now?RED:OK,K,6):circ(z[0],z[1],r,now?c:OK,`stroke="${K}" stroke-width="6"`))+(now?(b?path(`M${z[0]-12} ${z[1]-9}l5 7h14l5 -7v14l-7 8h-10l-7 -8z`,'#fff'):txt(z[0],z[1]+8,22,j+1,K,'text-anchor="middle"')):path(`M${z[0]-8} ${z[1]}l6 7 11 -13`,0,K,5))};
const LAYERS={};
LAYERS.base_l=()=>sky()+city()+ground();LAYERS.base_r=LAYERS.base_l;
L.forEach((l,i)=>{const n=i+1;
 LAYERS['lv'+n+'_on']=()=>draw[i]();
 LAYERS['lv'+n+'_off']=()=>sil[i]+`<g opacity="${i==3?.4:.3}">${draw[i]()}</g>`;
 LAYERS['line'+n]=()=>path(l.p,0,K,17,'stroke-linecap="round"')+path(l.p,0,'#fff',9,'stroke-linecap="round"');
 LAYERS['now'+n]=()=>l.z.map((z,j)=>mark(z,j,true,l.c)).join('');
 LAYERS['done'+n]=()=>l.z.map((z,j)=>mark(z,j,false,l.c)).join('');
 if(veins[i])LAYERS['vein'+n]=()=>path(veins[i],0,K,13,'stroke-linecap="round" opacity=".8"')+path(veins[i],0,'#fff',6,'stroke-linecap="round"');});
LAYERS.beam=()=>rect(0,0,56,16,'url(#beam)');
LAYERS.lock=()=>circ(48,48,42,'#140c28','stroke="#8d7bb5" stroke-width="5"')+path('M36 44v-10a12 12 0 0 1 24 0v10',0,'#d8ccf2',6)+rect(29,43,38,28,'#d8ccf2','rx="4"');
LAYERS.arrow=()=>path('M30 64l-22 -30h12v-26h20v26h12z','#fff',K,5);
LAYERS.ring=()=>circ(48,48,34,'none','stroke="#fff" stroke-width="7"');
LAYERS.plate=()=>path('M4 4h336l16 16v52h-334l-18 -18z','#120a24','#fff',5)+path('M4 4h72v68h-54l-18 -18z','#fff');
LAYERS.dot=()=>rect(0,0,16,16,'#fff','rx="4"');
const FIX={base_l:[-800,0,2400,1440],base_r:[1600,0,2400,1440],beam:[0,0,56,16],lock:[0,0,96,96],arrow:[0,0,60,72],ring:[0,0,96,96],plate:[0,0,360,76],dot:[0,0,16,16]};
