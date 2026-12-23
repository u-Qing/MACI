from PIL import Image,ImageDraw,ImageFont
O='../Assets/_Project/Art/Game/'
F=lambda s,b=0:ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-%s.ttc'%('Bold' if b else 'Regular'),s,index=3)
L=[('1 高架橋','#b07aff',[('trojan_horse','特洛伊木馬','近戰：成群衝撞'),('packet_blocker','阻斷封包獸','遠程：直線彈幕'),('phishing_packet','釣魚包','特化：假登入陷阱'),('overfit_phantom','過擬合幻影','菁英：分身＋三連衝'),('neuron_core','神經元核心','Boss')]),
('2 資料核心','#3dffd8',[('zombie_process','殭屍行程','近戰：數量壓制'),('mitm_sniper','中間人狙擊手','遠程：遠距快彈'),('firewall_stalker','防火牆穿透者','特化：正面擋彈'),('deadlock_stalker','無限迴圈死鎖','菁英：束縛光束'),('ransom_mother','加密勒索母體','Boss')]),
('3 伺服器塔','#ff6ad8',[('null_pointer','野蠻指標錯誤','近戰：貼身自爆'),('hash_specter','雜湊干擾器','遠程：交叉雙彈'),('nat_phantom','位址轉換幽靈','特化：分身＋換位'),('root_ghost','Root 幽靈','菁英：逾時升級'),('byzantine_core','拜占庭崩解體','Boss：假分身')]),
('4 奇點主機','#7fe0ff',[('zero_day','零日突擊兵','近戰：隱形突刺'),('adversarial_sniper','對抗性擾動狙擊手','遠程：干擾技能冷卻'),('logic_bomb','邏輯炸彈引爆者','特化：倒數引爆'),('apt_stalker','APT 幽靈特工','菁英：隱形＋磁場'),('quantum_mother','後量子奇點母體','Boss：量子護盾')]),
('5 終局核心','#ffd84a',[('replicating_worm','自我複製蠕蟲','近戰：自我複製'),('sentinel','自主防衛巡弋者','遠程：點名雷射'),('garbage_collector','核心垃圾回收器','特化：殘留危害區'),None,('root_genesis','Root Genesis Behemoth','最終 Boss：召喚雜兵')])]
W,H,c=1600,1500,250
S=Image.new('RGB',(W,90+5*285),(16,20,36));d=ImageDraw.Draw(S);d.text((30,20),'怪物圖鑑：SRS §4.4 的 24 種',font=F(40,1),fill='#ffffff')
for j,(t,col,ms) in enumerate(L):
    y=90+j*285;d.rectangle((0,y,W,y+278),fill=(22,27,48));d.text((24,y+100),'第 '+t[0]+' 關',font=F(30,1),fill=col);d.text((24,y+142),t[2:],font=F(26),fill='#c8d0e8')
    for i,m in enumerate(ms):
        x=220+i*275
        if m is None:d.text((x+18,y+95),'菁英位置：',font=F(22),fill='#8a93ae');d.text((x+18,y+125),'守關者（前四關',font=F(22),fill='#8a93ae');d.text((x+18,y+155),'Boss 隨機登場）',font=F(22),fill='#8a93ae');continue
        b='Boss' if i==4 else 'Enemies';a=Image.open(O+f'{b}/{m[0]}.png').convert('RGBA');a=Image.alpha_composite(a,Image.open(O+f'{b}/{m[0]}_face.png').convert('RGBA'));a=a.resize((190,190),Image.LANCZOS);S.paste(a,(x+32,y+6),a)
        for k,(s,f,fc) in enumerate(((m[1],F(22,1),'#ffffff'),(m[2],F(19),col))):d.text((x+127-d.textlength(s,font=f)/2,y+200+k*32),s,font=f,fill=fc)
S.save('../docs/preview_24monsters.png')
# 五關地圖總覽
S=Image.new('RGB',(2000,1480),(12,14,26));d=ImageDraw.Draw(S)
box={1:(20,60,960,420),2:(1000,60,980,420),3:(20,560,470,900),4:(510,560,740,560),5:(1270,560,710,560)}
nm=['高架橋','資料核心','伺服器塔','奇點主機','終局核心']
for n,(x,y,w,h) in box.items():
    m=Image.open(f'map{n}.png');k=min(w/m.width,h/m.height);m=m.resize((int(m.width*k),int(m.height*k)),Image.LANCZOS);S.paste(m,(x+(w-m.width)//2,y+(h-m.height)//2));d.text((x+4,y-46 if n<3 else y-50),f'關卡 {n}　{nm[n-1]}',font=F(30,1),fill='#ffffff')
d.text((520,1180),'每關 4 區：遭遇戰 → 封鎖戰（關閘門）→ 遭遇戰 → Boss',font=F(26),fill='#c8d0e8');d.text((520,1220),'第五關前三區各有一隻隨機守關者，最後是最終 Boss',font=F(26),fill='#c8d0e8');d.text((520,1260),'圖上的怪物只示意生成點，實際波次見 docs/TESTS_P2.md、TESTS_P3.md',font=F(26),fill='#8a93ae')
S.save('../docs/preview_5maps.png')
