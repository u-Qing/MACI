"""動作總表（每人一張）與動畫預覽（四人同時）。用法：python3 preview.py <總圖資料夾> <輸出資料夾>"""
import sys,os,subprocess
ROOT,OUT=sys.argv[1],sys.argv[2];sys.argv=['x','/tmp/o']
import frames as F,human_heroes as B
import math
from PIL import Image,ImageDraw,ImageFont
ft=lambda z,w='Bold':ImageFont.truetype(next(p for p in ('/usr/share/fonts/opentype/noto/NotoSansCJK-%s.ttc'%w,'/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc') if os.path.exists(p)),z,index=3)
CELL=384;IDX={};n=0
for a,k,_ in F.TABLE:IDX[a]=(n,k);n+=k
SH={(h,s):Image.open(f'{ROOT}/Characters/{h}/acts_{s}.png').convert('RGBA') for h in B.BASE for s in('front','side')}
GUN={h:Image.open(next(p for p in(f'{ROOT}/Characters/{h}/gun.png',f'out/Characters/{h}/gun.png') if os.path.exists(p))).convert('RGBA').resize((128,128),Image.LANCZOS) for h in B.BASE}
def cell(h,act,i,side):
    j=IDX[act][0]+i;x,y=j%10*CELL,j//10*CELL;return SH[h,side].crop((x,y,x+CELL,y+CELL))
def gun(h,ang,rec):
    a=math.radians(ang);c=Image.new('RGBA',(CELL,CELL));c.paste(GUN[h],(int(191-rec+50*max(0,-math.sin(a))),128));c=c.rotate(-ang,Image.BICUBIC,center=(192,192));d=Image.new('RGBA',c.size);d.paste(c,(0,int(18*abs(math.cos(a)))));return d
FACE={(t,n):l for t,n,l in F.facetable()}
def look(aim,side):
    """五官看向準星的位移（像素），和 PlayerVisual 的 FrontLook、SideLook 相同。"""
    gx,gy=(.4,1.6) if side else (1.6,1.3);return aim[0]*.04*gx*150,-aim[1]*.03*gy*150
def withface(b,h,act,i,side,mood,aim):
    dx,dy,r=FACE[16 if side=='side' else 0,act][i];lx,ly=look(aim,side=='side')
    b.alpha_composite(cell(h,'face',mood,side).rotate(-r,Image.BICUBIC,center=(192,192),translate=(dx+lx,dy+ly)))
ANG=lambda act,side:(0 if act in('shoot','run','special') else (-45 if side=='side' else -90) if act.endswith('up') else (45 if side=='side' else 90)) if act in F.FACELESS and act not in('idle','move') else None
CACHE={}
def full(h,act,i,side):
    """加上臉與槍，和遊戲畫面相同。"""
    k=(h,act,i,side)
    if k in CACHE:return CACHE[k]
    b=cell(h,act,i,side)
    if act in F.FACELESS:
        ang=ANG(act,side);o=Image.new('RGBA',b.size)
        g=None if ang is None else gun(h,ang,(16 if i==0 else 5) if act in('shoot','special','shoot_up','shoot_down') else 0)
        if g and ang<-20:o.alpha_composite(g)
        o.alpha_composite(b);q=math.radians(ang or 0);withface(o,h,act,i,side,0 if ang is None else 2,(math.cos(q) if ang is not None or side=='side' else 0,-math.sin(q)))
        if g and ang>=-20:o.alpha_composite(g)
        b=o
    CACHE[k]=b;return b
NM={'agent':'特務','phantom':'幻影','breaker':'破壁者','hunter':'獵手'}
SK={'agent':('方塊鎚 第一段','方塊鎚 第二段','方塊鎚 砸地','權限接管','衝擊波','電磁護盾','過載'),'phantom':('相位踢 第一段','相位踢 第二段','相位踢 旋轉踢','後門','殘影飛刃','相位閃','複製貼上'),
'breaker':('大劍 第一段','大劍 第二段','蓄力斬','開門','震地','防火門','搶修模式'),'hunter':('雙刀 第一式','雙刀 第二式','雙刀 突刺','鎖定','穿甲彈','迴旋刀','日誌追蹤')}
ROWS=[('待機','idle'),('走路','move'),('開槍','shoot'),('往上開槍','shoot_up'),('往下開槍','shoot_down'),('邊走邊開槍','run'),('特別射擊','special'),('閃避','dodge'),('受擊','hurt'),('倒下','down'),(0,'melee_0'),(1,'melee_1'),(2,'melee_2'),('蓄力','charge'),('往上近戰','melee_up'),(3,'skill_f'),(4,'skill_q'),(5,'skill_e'),(6,'skill_r'),('過關','win')]
KEY={'skill_f':'F ','skill_q':'Q ','skill_e':'E ','skill_r':'R '}
def label(h,r):return KEY.get(r[1],'')+(SK[h][r[0]] if isinstance(r[0],int) else r[0])
def table(h):
    col=B.BASE[h]['ring'][0];s=150;lw=0;rows=[r for r in ROWS if r[1]!='charge' or h=='breaker'];rh=s+34;W=20+8*s+40;H_=96+len(rows)*rh+16
    o=Image.new('RGB',(W,H_),(18,28,38));d=ImageDraw.Draw(o)
    d.text((24,46),NM[h],font=ft(44),fill=col,anchor='lm');d.text((20+2*s+60,48),'A 正面',font=ft(28),fill=(236,244,250),anchor='mm');d.text((40+6*s,48),'B 側身',font=ft(28),fill=(236,244,250),anchor='mm')
    for r,q in enumerate(rows):
        y=92+r*rh;act=q[1];k=IDX[act][1]
        for c,side in enumerate(('front','side')):
            x=16+c*(4*s+12);d.rounded_rectangle((x,y,x+4*s,y+rh-8),12,fill=(27,43,55) if r%2 else (23,37,48))
            fr=[0,1,3,4] if k==6 else list(range(k));off=(4-len(fr))*s//2
            for i,f in enumerate(fr):
                m=full(h,act,f,side).resize((s+24,s+24),Image.LANCZOS);o.paste(m,(x+off+i*s-12,y+12),m)
        t=label(h,q);w=d.textlength(t,font=ft(23));d.rounded_rectangle((26,y+4,26+w+20,y+36),8,fill=(12,20,30));d.text((36,y+20),t,font=ft(23),fill=col,anchor='lm')
    o.save(f'{OUT}/動作總表_{NM[h]}.png')
def aimed(h,deg,k,armed,walk):
    """準星在 deg 度（0 右、90 上）時，遊戲會顯示的樣子：方向、翻轉、動作、五官、槍。"""
    a=math.radians(deg);ax,ay=math.cos(a),math.sin(a);side='side' if abs(ax)>.5 else 'front';fl=ax<0
    el=(1 if ay>.4 else -1 if ay<-.4 else 0) if side=='side' else (1 if ay>0 else -1)
    if armed:act=('run' if walk else 'shoot')+{1:'_up',-1:'_down',0:''}[el]
    else:act='move' if walk else 'idle'
    i=int(k*.5)%6 if walk else (int(k*.2)%4 if act=='idle' else 1)
    b=Image.new('RGBA',(CELL,CELL));g=gun(h,-math.degrees(math.asin(ay)),0) if armed else None
    if g and ay>.35:b.alpha_composite(g)
    b.alpha_composite(cell(h,act,i,side));withface(b,h,act,i,side,2 if armed else 1 if k%70<3 else 0,(abs(ax),ay))
    if g and ay<=.35:b.alpha_composite(g)
    return b.transpose(Image.FLIP_LEFT_RIGHT) if fl else b
def aimfilm():
    """準星繞著角色轉，看五官與身體怎麼跟著動。"""
    fps=20;S=400;W=2*S;top=84;H_=top+2*S+10
    p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H_}','-r',str(fps),'-i','-','-c:v','libx264','-pix_fmt','yuv420p','-crf','19','-movflags','+faststart',f'{OUT}/五官跟著準星.mp4'],stdin=subprocess.PIPE)
    n=100;P3=(('站著看準星',False,False),('走路',False,True),('邊走邊開槍',True,True))
    for t,ar,wk in P3:
        for k in range(n):
            deg=k/n*360;o=Image.new('RGB',(W,H_),(18,28,38));d=ImageDraw.Draw(o);d.text((W//2,42),t,font=ft(42),fill=(240,248,255),anchor='mm')
            for c,h in enumerate(B.BASE):
                x,y=c%2*S,top+c//2*S;d.rounded_rectangle((x+8,y+4,x+S-8,y+S-6),16,fill=(25,41,53));m=aimed(h,deg,k,ar,wk).resize((S,S),Image.LANCZOS);o.paste(m,(x,y),m)
                q=math.radians(deg);cx,cy=x+S//2+162*math.cos(q),y+S//2-162*math.sin(q);col=B.BASE[h]['ring'][0]
                d.ellipse((cx-13,cy-13,cx+13,cy+13),outline=col,width=3);d.line((cx-20,cy,cx-7,cy),fill='white',width=3);d.line((cx+7,cy,cx+20,cy),fill='white',width=3);d.line((cx,cy-20,cx,cy-7),fill='white',width=3);d.line((cx,cy+7,cx,cy+20),fill='white',width=3)
            p.stdin.write(o.tobytes())
    p.stdin.close();p.wait()
def film():
    """上排 A、下排 B，四人同時做同一個動作。"""
    fps=20;S=300;W=4*S;top=92;H_=top+2*(S+34)+18
    seq=[]
    def play(act,frames,dur,times):
        for _ in range(times):
            for f in frames:seq.append((act,f,round(dur*fps)))
    six=list(range(6))
    play('idle',range(4),.2,2);play('move',six,.1,3);play('shoot',(0,1),.12,6);play('shoot_up',(0,1),.12,5);play('shoot_down',(0,1),.12,5);play('run',six,.1,3);play('special',(0,1),.2,4)
    for a in('dodge',):play(a,range(4),.1,3)
    play('hurt',(0,1),.2,3)
    for a in('melee_0','melee_1','melee_2','melee_up'):
        for _ in range(3):seq+=[(a,0,4),(a,1,3),(a,2,3),(a,3,4)]
    for a in('skill_f','skill_q','skill_e','skill_r'):
        for _ in range(3):seq+=[(a,0,5),(a,1,5),(a,2,6),(a,3,5)]
    play('down',range(4),.15,1);seq.append(('down',3,14));play('win',range(4),.2,1);seq.append(('win',3,20))
    p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H_}','-r',str(fps),'-i','-','-c:v','libx264','-pix_fmt','yuv420p','-crf','20','-movflags','+faststart',f'{OUT}/四人動作預覽.mp4'],stdin=subprocess.PIPE)
    T={r[1]:r for r in ROWS}
    for act,f,k in seq:
        o=Image.new('RGB',(W,H_),(18,28,38));d=ImageDraw.Draw(o);q=T[act];com=q[0] if not isinstance(q[0],int) else {'melee_0':'近戰 第一段','melee_1':'近戰 第二段','melee_2':'近戰 最後一段','skill_f':'專屬技能 F','skill_q':'技能 Q','skill_e':'技能 E','skill_r':'技能 R'}[act]
        d.text((W//2,46),com,font=ft(46),fill=(240,248,255),anchor='mm')
        for r,side in enumerate(('front','side')):
            y=top+r*(S+34);d.rounded_rectangle((10,y,W-10,y+S+26),16,fill=(25,41,53));d.text((24,y+22),'A 正面' if r==0 else 'B 側身',font=ft(22),fill=(150,176,194),anchor='lm')
            for c,h in enumerate(B.BASE):
                m=full(h,act,f,side).resize((S+40,S+40),Image.LANCZOS);o.paste(m,(c*S-20,y-10),m)
                if isinstance(q[0],int):d.text((c*S+S//2,y+S+6),SK[h][q[0]],font=ft(24),fill=B.BASE[h]['ring'][0],anchor='mm')
        b=o.tobytes()
        for _ in range(k):p.stdin.write(b)
    p.stdin.close();p.wait();print('frames',sum(k for *_,k in seq),'sec',sum(k for *_,k in seq)/fps)
os.makedirs(OUT,exist_ok=True)
for h in B.BASE:table(h)
film();aimfilm()
