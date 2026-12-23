"""守關者與第五關預覽圖（docs/preview_level5.png）。"""
from PIL import Image,ImageDraw,ImageFont
A='../Assets/_Project/Art/Game/';F=lambda s,b=0:ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-%s.ttc'%('Bold' if b else 'Regular'),s,index=3)
S=Image.new('RGB',(1600,1640),(16,18,32));d=ImageDraw.Draw(S);d.text((40,24),'第五關 終局核心（完整版）',font=F(44,1),fill='#ffffff')
d.text((40,88),'前三區清完雜兵後，各出現一隻守關者。每場從四隻抽三隻，不重複；上一場沒出現的，這一場一定會出現。',font=F(25),fill='#c8d0e8')
tint=(0.9,0.76,0.55);u=62
for k,(n,p,ppu,px,t,c) in enumerate((('neuron_core','synapse_node',396.2,1.8,'神經元核心','連射、扇形、環狀'),('ransom_mother','crypto_lock',313.5,2.1,'加密勒索母體','三種彈幕都較密'),('byzantine_core','consensus_chip',380,2.1,'拜占庭崩解體','假分身、螺旋彈幕'),('quantum_mother','quantum_matrix',380,2.1,'後量子奇點母體','整圈護盾、螺旋彈幕'))):
    x=40+k*385;d.rounded_rectangle((x,140,x+365,470),16,fill=(52,28,34));o=Image.new('RGBA',S.size);cx,cy=x+182,268
    z=lambda i,w:i.resize((int(w),int(w*i.height/i.width)),Image.LANCZOS)
    s=z(Image.open(A+'Combat/guardian_sigil.png').convert('RGBA'),5.12*u*.8);o.alpha_composite(s,(cx-s.width//2,int(cy+1.5*.8*u-s.height/2)))
    b=Image.open(A+f'Boss/{n}.png').convert('RGBA');r,g,bb,a=b.split();b=Image.merge('RGBA',[ch.point(lambda v,m=m:int(v*m)) for ch,m in zip((r,g,bb),tint)]+[a])
    b=Image.alpha_composite(b,Image.open(A+f'Boss/{n}_face.png').convert('RGBA'));b=z(b,b.width/ppu*2.6*.8*u);o.alpha_composite(b,(cx-b.width//2,cy-b.height//2))
    q=Image.open(A+f'Boss/{p}.png').convert('RGBA');q=z(q,q.width/187*.8*u)
    for sgn in(-1,1):o.alpha_composite(q,(int(cx+sgn*px*.8*u-q.width/2),int(cy-.4*.8*u-q.height/2)))
    S.paste(o,(0,0),o)
    for s,y,f,fc in((t,392,F(26,1),'#ffd45a'),(c,430,F(21),'#e8d8c8')):d.text((cx-d.textlength(s,font=f)/2,y),s,font=f,fill=fc)
m=Image.open('map5.png').convert('RGB');k=1520/m.width;m=m.resize((1520,int(m.height*k)),Image.LANCZOS).crop((0,70,1520,1140));S.paste(m,(40,490))
c=40*0+1520/38
for s,i,j in(('1 權限外環',1,21.3),('2 記憶體迴廊',4.5,10.1),('3 根目錄前廳',20,10.1),('4 最終 Boss',17,25.6)):
    f=F(28,1);w=d.textlength(s,font=f);X,Y=40+i*c,490-70+j*c;d.rounded_rectangle((X,Y,X+w+24,Y+44),10,fill=(10,10,20));d.text((X+12,Y+1),s,font=f,fill='#ffd45a')
d.text((40,1590),'守關者：HP 500、部位 80、單發傷害最多 12。圖上的守關者只是示意，實際每場隨機。',font=F(24),fill='#8a93ae')
S.save('../docs/preview_level5.png')
