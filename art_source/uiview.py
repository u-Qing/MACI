"""讀取 Editor/UIBuilder.cs 的版面方法，畫出每個畫面的預覽。數字直接來自 C#，不另外抄一份。
用法：python3 uiview.py            → docs/preview_ui_*.png（16:9）
      python3 uiview.py wide       → 21:9 檢查圖"""
import re,sys,os
from PIL import Image,ImageDraw,ImageFont,ImageChops
P='../Assets/_Project/'
SRC=open(P+'Editor/UIBuilder.cs',encoding='utf8').read()
for f in('LevelOverlayUI','../Progress/ProgressTracker'):SRC+=re.sub(r'UiKit\.','',open(P+f'Scripts/UI/{f}.cs',encoding='utf8').read())
UI=P+'Art/Game/UI/';RES=P+'Resources/'
FR='/usr/share/fonts/opentype/noto/NotoSansCJK-%s.ttc'
# ---------- C# 版面方法 → Python ----------
def methods():
    out={}
    for m in re.finditer(r'private static void (\w+(?:Layout|Row)|Slot)\(([^)]*)\)\s*\{',SRC):
        d=0;i=m.end()-1
        for j in range(i,len(SRC)):
            d+=SRC[j]=='{';d-=SRC[j]=='}'
            if d==0:break
        out[m[1]]=([a.split()[-1] for a in m[2].split(',')],SRC[i+1:j])
    return out
def expr(s):
    s=re.sub(r'(?<![\w"#])(-?\d+(?:\.\d+)?)f\b',r'\1',s)
    return re.sub(r'("(?:[^"\\]|\\.)*")(?=\s*\+)',r'S(\1)',s).replace('.transform','')
class S(str):  # C# 的字串加數字
    def __add__(s,o):return S(str(s)+str(o))
def compile_layouts(env):
    for n,(args,body) in methods().items():
        body=re.sub(r'//[^\n]*','',body);code=[];ind=1
        tok=re.compile(r'\s*(for \([^)]*\)|[{}]|[^{};]+(?:\{[^{}]*\})?[^{};]*;)')
        for st in tok.findall(body):
            st=re.sub(r'[ \n\r\t]+',' ',st).strip(' ')
            f=re.match(r'for \(int (\w+) = 0; \1 < (\d+); \1\+\+\)',st)
            if f:code.append('    '*ind+f'for {f[1]} in range({f[2]}):');continue
            if st=='{':ind+=1;continue
            if st=='}':ind-=1;continue
            st=st.rstrip(';').strip()
            st=re.sub(r'^(?:Transform|var) (\w+) = \(Transform\)',r'\1 = ',st)
            a=re.match(r'string\[\] (\w+) = \{(.*)\}$',st)
            if a:code.append('    '*ind+f'{a[1]}=[{a[2]}]');continue
            if 'SetAsFirstSibling' in st:code.append('    '*ind+st.split('.')[0]+'.first()');continue
            st=re.sub(r'^(?:Transform|var|Image|TMP_Text) (\w+ = )',r'\1',st)
            code.append('    '*ind+expr(st))
        exec(f'def {n}({",".join(args)}):\n'+('\n'.join(code) or '    pass'),env)
# ---------- 節點樹 ----------
class N:
    def __init__(s,p,name):s.p,s.name,s.kids,s.kind,s.off=p,name,[],None,False;s.rect=None;p and p.kids.append(s)
    def find(s,path):
        for k in path.split('/'):
            s=next((c for c in s.kids if c.name==k),None)
            if s is None:return None
        return s
    def last(s):s.p.kids.remove(s);s.p.kids.append(s)
    def first(s):s.p.kids.remove(s);s.p.kids.insert(0,s)
    def world(s):
        if s.p is None:return s.rect
        x,y,w,h=s.p.world()
        if s.rect is None:return x,y,w,h
        (ax,ay),px,py,rw,rh=s.rect
        return x+ax*w+px-ax*rw, y+(1-ay)*h-py-(1-ay)*rh, rw, rh
    @property
    def transform(s):return s
const=dict(re.findall(r'private const string (\w+) = "(#\w+)"',SRC))
anchors={k:(float(a),float(b)) for k,a,b in re.findall(r'Vector2 (\w\w) = new Vector2\(([\d.]+)f, ([\d.]+)f\)',SRC)}
def child(p,n):return p.find(n) or N(p,n)
def Node(p,n,a,x,y,w,h):
    c=child(p,n);c.rect=(a,x,y,w,h);c.last();return c
At=Node
def Full(p,n):c=child(p,n);c.rect=None;c.last();return c
def Hide(p,n):
    c=p.find(n)
    if c:c.off=True
def Need(p,n):
    for k in n.split('/'):p=child(p,k)
    return p
def Pic(p,n,s,a,x,y,w,h,c):
    o=Node(p,n,a,x,y,w,h);o.kind='pic';o.sprite=s or getattr(o,'sprite','');o.color=c;return o
def Line(p,w,h,c):o=Full(p,'Line');o.kind,o.sprite,o.color,o.ref='slice','ui_panel_line',c,(w,h);return o
def Panel(p,n,a,x,y,w,h,f,l):
    o=Node(p,n,a,x,y,w,h);o.kind,o.sprite,o.color,o.ref='slice','ui_panel',f,(w,h);Line(o,w,h,l);return o
def Txt(p,n,t,s,a,x,y,w,h,st,c):o=Node(p,n,a,x,y,w,h);o.kind,o.text,o.size,o.style,o.color='text',t,s,st,c;return o
def Btn(p,n,l,ic,a,x,y,w,h,s,size):
    o=Node(p,n,a,x,y,w,h);o.kind,o.sprite,o.color,o.ref='slice',s,'#FFFFFFFF',(w,h)
    if ic:Pic(o,'Icon',ic,anchors['ML'],h*.36,0,h*.46,h*.46,'#FFFFFFFF')
    t=child(o,'Text');t.kind,t.text,t.size,t.style,t.color='text',l,size,'L' if ic else 'C','#FFFFFFFF'
    L=h*1.06 if ic else 12;t.rect=(anchors['ML'],L,0,w-L-12,h);return o
def KeyHeight(w):return 36 if w<44 else 44 if w<50 else 52
def KeyWidth(k):return 78 if len(k)>1 else 36
def Key(p,n,l,a,x,y,w):
    o=Pic(p,n,'key_cap',a,x,y,w,KeyHeight(w),'#FFFFFFFF');o.kind='slice';o.mult=1.8
    Txt(o,'Text',l,min(24,w*.24) if len(l)>2 else KeyHeight(w)*.46,anchors['MC'],0,3,w,KeyHeight(w),'CB','#1B2747FF')
def SlotIcon(s,ic):
    if ic:Pic(s,'Icon',ic,anchors['MC'],0,0,62,62,const['Cyan'])
    elif s.find('Icon'):Node(s,'Icon',anchors['MC'],0,0,88,88)
def Mask(s,n):o=Pic(s,n,'hud_slot_mask',anchors['MC'],0,0,112,112,'#02040CC7');o.kind='mask';o.fill=0
env=dict(globals());env.update(const);env.update(anchors)
compile_layouts(env)
# ---------- 繪圖 ----------
_c={}
def im(s):
    if s not in _c:
        f=s if os.path.isabs(s) else RES+'Story/'+s+'.jpg' if s.startswith('story_') else (RES+'UI/' if os.path.exists(RES+'UI/'+s+'.png') else UI)+s+'.png';_c[s]=Image.open(f).convert('RGBA')
    return _c[s]
def rgba(h):return tuple(int(h[i:i+2],16) for i in(1,3,5,7))
def tint(m,h):
    c=rgba(h)
    if c==(255,)*4:return m
    return Image.merge('RGBA',[ch.point(lambda v,k=k:v*k//255) for ch,k in zip(m.split(),c)])
def nine(s,w,h,mult=None):
    m=im(s);B=30 if s=='key_cap' else 60;mu=mult or max(1,120/min(w,h));b=B/mu;S=m.width
    w,h=round(w),round(h);b=min(b,w/2,h/2);o=Image.new('RGBA',(w,h));xs=[0,B,S-B,S];X=[0,round(b),w-round(b),w];Y=[0,round(b),h-round(b),h]
    for i in range(3):
        for j in range(3):
            if X[i+1]>X[i] and Y[j+1]>Y[j]:o.paste(m.resize((X[i+1]-X[i],Y[j+1]-Y[j]),Image.LANCZOS,(xs[i],xs[j],xs[i+1],xs[j+1])),(X[i],Y[j]))
    return o
def put(S,m,x,y):
    x,y=round(x),round(y);T=Image.new('RGBA',S.size);T.paste(m,(x,y));S.alpha_composite(T)
warn=[]
def text(S,o,x,y,w,h):
    t=re.sub(r'<[^>]+>','',o.text)
    if not t:return
    bold='Bold' if len(o.style)>1 else 'Regular';sz=o.size
    while True:
        f=ImageFont.truetype(FR%bold,max(8,round(sz)),index=3);lines=[]
        for para in t.split('\n'):
            cur=''
            for ch in para:
                if f.getlength(cur+ch)>w+1 and cur and h>=sz*2.2:lines.append(cur);cur=ch
                else:cur+=ch
            lines.append(cur)
        need=max(f.getlength(l) for l in lines)
        if need<=w+2 or sz<9:break
        if sz==o.size:warn.append((o.p.name+'/'+o.name,t[:20],round(need),round(w)))
        sz-=1
    small=getattr(o,'small',0);L=sz*1.32;d=ImageDraw.Draw(S);H=L*len(lines);top=y if o.style[0] in'TP' else y+(h-H)/2
    layer=Image.new('RGBA',S.size);d=ImageDraw.Draw(layer)
    for i,l in enumerate(lines):
        if small and i:f=ImageFont.truetype(FR%bold,round(sz*small),index=3)
        lw=f.getlength(l);X=x if o.style[0] in'LP' else x+w-lw if o.style[0]=='R' else x+(w-lw)/2
        d.text((X,top+L*i+L/2),l,font=f,fill=rgba(o.color),anchor='lm')
    S.alpha_composite(layer)
def draw(S,o):
    if o.off:return
    x,y,w,h=o.world();k=o.kind
    if k in('pic','slice','mask','fill') and rgba(o.color)[3]>0:
        if k=='slice':put(S,tint(nine(o.sprite,w,h,getattr(o,'mult',None)),o.color),x,y)
        elif k=='mask':
            if o.fill>0:
                m=tint(im(o.sprite).resize((round(w),round(h)),Image.LANCZOS),o.color);p=Image.new('L',m.size);ImageDraw.Draw(p).pieslice([-200,-200,m.width+200,m.height+200],-90-360*o.fill,-90,fill=255)
                m.putalpha(ImageChops.multiply(m.getchannel('A'),p));put(S,m,x,y)
        elif not o.sprite:put(S,Image.new('RGBA',(max(1,round(min(w,S.width*3))),max(1,round(h))),rgba(o.color)),x,y)
        else:
            m=im(o.sprite);W,H=w,h
            if getattr(o,'aspect',0):r=min(w/m.width,h/m.height);W,H=m.width*r,m.height*r
            m=tint(m.resize((max(1,round(W)),max(1,round(H))),Image.LANCZOS),o.color)
            if getattr(o,'fill',1)<1:m=m.crop((0,0,max(1,round(W*o.fill)),round(H)))
            put(S,m,x+(w-W)/2,y+(h-H)/2)
    elif k=='text':text(S,o,x,y,w,h)
    for c in o.kids:draw(S,c)
def root(W):r=N(None,'ui');r.rect=(0,0,W,1080);return r
def back(W,f,c='#FFFFFFFF'):
    m=im(f);S=m.crop(((m.width-W)//2,0,(m.width+W)//2,1080)) if W<m.width else m.copy();return tint(S,c)
def pic(p,path,s,**k):o=Need(p,path);o.sprite=s;o.kind='pic';o.color=k.pop('color',getattr(o,'color','#FFFFFFFF'));[setattr(o,a,b) for a,b in k.items()];return o
def clone(o,p,name):
    n=N(p,name);n.__dict__.update({k:v for k,v in o.__dict__.items() if k not in('p','kids','name')});n.kids=[]
    for c in o.kids:clone(c,n,c.name)
    return n
E=env;PO=lambda i:RES+f'Portraits/{i}.png'
# ---------- 各畫面（範例內容） ----------
def main(W):
    S=back(W,'bg_menu');u=root(W);E['MainMenuLayout'](u);draw(S,u);return S
def slider(u,n,v):
    o=u.find(n);o.kind,o.sprite,o.color='pic','','#08101FFF';w,h=o.rect[3]-16,o.rect[4]
    a=pic(o,'F','',color='#33F2FFFF');a.rect=(anchors['ML'],8,0,w*v,h-16);b=pic(o,'H','',color='#EAF8FFFF');b.rect=(anchors['ML'],min(w-2,w*v),0,18,h+18)
def toggle(u,n,on):
    t=u.find(n);t.kind,t.sprite,t.color='pic','','#08101FFF'
    if on:c=pic(t,'C','',color='#33F2FFFF');c.rect=(anchors['MC'],0,0,28,28)
    c=pic(t,'F','ui_frame',color='#FFFFFFFF');c.rect=None
def settings(W):
    S=back(W,'bg_select','#99999FFF');u=root(W);E['SettingsLayout'](u)
    for n,v in(('Volume',.8),('Music',.7),('Sfx',1)):slider(u,n,v);u.find(n+'Text').text=f'{v*100:.0f}%'
    for n,v in(('Bloom',1),('Shake',1),('Fullscreen',0)):toggle(u,n,v)
    draw(S,u);return S
BE=[re.findall(r'"((?:[^"\\]|\\.)*)"',x) for x in re.findall(r'new BestiaryEntry\((.*?)\)[,\n]',open(P+'Scripts/Progress/Bestiary.cs',encoding='utf8').read(),re.S)]
LVN=[int(x) for x in re.findall(r'new BestiaryEntry\("\w+", "[^"]+", (\d)',open(P+'Scripts/Progress/Bestiary.cs',encoding='utf8').read())]
AC=re.findall(r'new Achievement\([^,]+, "([^"]+)", "([^"]+)", (\d+)\)',open(P+'Scripts/Progress/Achievements.cs',encoding='utf8').read())
def database(W,page=0,known=14,pick=3):
    S=Image.new('RGBA',(W,1080),(5,8,26,255));u=root(W);E['DatabaseLayout'](u);names=('Beasts','Achievements','StoryList')
    for k,n in enumerate(names):
        E[('BeastLayout','AchievementLayout','StoryListLayout')[k]](u.find(n));u.find(n).off=k!=page
        if k!=page:u.find(('TabBeasts','TabAchievements','TabStory')[k]).color='#7886A3FF'
    u.find('Count').text=(f'已收錄 {known} / 24',f'已解鎖 5 / 12','')[page];b=u.find('Beasts')
    for i,e in enumerate(BE):
        c=b.find(f"Cell{LVN[i]-1}{['近戰','遠程','特化','菁英','Boss'].index(e[2])}");c.color='#FFFFFFFF' if i==pick else '#6E7A99FF';pic(c,'Face',PO(e[0]),color='#FFFFFFFF' if i<known else '#0D1429FF')
    e=BE[pick];d=b.find('Detail');pic(d,'Face',PO(e[0]))
    for k,v in dict(Name=e[1],Kind=f'第 {LVN[pick]} 關　{e[2]}',Stats='HP 150　　擊敗 3 次',Ability=e[3],Counter=e[4]).items():d.find(k).text=v
    for i,(n,t,g) in enumerate(AC):
        o=u.find(f'Achievements/Item{i}');o.find('Name').text=n;o.find('Text').text=t;on=i in(0,1,2,4,6);o.find('Icon').color='#FFD24AFF' if on else '#5C698CFF';o.find('Name').color='#FFD24AFF' if on else '#BFCCE6FF'
        o.find('Progress').text='已解鎖' if on else '未解鎖' if g=='1' else f'{dict({"100":62,"500":62,"24":14,"12":7,"5":1}).get(g,0)} / {g}'
    u.find('StoryList/EndingCard/Image').color='#0D1429FF';u.find('StoryList/EndingCard/Play').color='#6B7085BF'
    draw(S,u);return S
def story(W,n='open_3',t='賽博入侵',b='怪物從高架橋一路佔領到伺服器塔。\n牠們每一隻，都是一種真實的資安攻擊。',p='3 / 4'):
    S=Image.new('RGBA',(W,1080),(0,0,0,255));u=root(W);E['StoryLayout'](u);u.find('Picture').sprite='story_'+n;u.find('Title').text=t;u.find('Body').text=b;u.find('Page').text=p;draw(S,u);return S
def overlay(W,show=('TitleCard','Toast','Hint'),toast=True):
    S=hud(W) if 'Warning' not in show else game(W);u=root(W);E['OverlayLayout'](u)
    for c in u.kids:c.off=c.name not in show
    draw(S,u)
    if toast:u=root(W);E['ToastLayout'](u);draw(S,u)
    return S
def credits(W):
    S=back(W,'bg_select','#66666FFF');u=root(W);E['CreditsLayout'](u);v=u.find('Viewport');t=N(v,'C');t.kind,t.style,t.color,t.size='text','T','#EAF4FFFF',30
    t.text='製作\n第 14 組　羅雨涵\n\n圖片、介面\n第 14 組，以 Claude（AI）協助繪製\n\n音樂、音效\n第 14 組，以 Claude（AI）編寫程式合成\n\n字型\nNoto Sans TC　Google　SIL OFL 1.1';draw(S,u);return S
LV=[('1','高架橋','A','最佳時間 03:12　評級門檻 S ≤ 03:00'),('2','資料核心','S','最佳時間 03:52　評級門檻 S ≤ 04:00'),('3','伺服器塔','-','尚未通關　評級門檻 S ≤ 05:00'),('4','奇點主機','','通關前一關後解鎖'),('5','終局核心','','通關前一關後解鎖')]
RC={'S':'#FFD933FF','A':'#33F2FFFF','-':'#B3B8CCFF','':'#808599FF'}
def select(W):
    S=back(W,'bg_select');u=root(W);E['LevelSelectLayout'](u);card=u.find('List/CardTemplate');lst=u.find('List')
    for i,(n,nm,rk,dt) in enumerate(LV):
        c=clone(card,lst,'Card'+n);c.rect=(anchors['TC'],0,-i*151,860,136);lock=rk=='';c.kind,c.sprite,c.ref='slice','ui_panel',(860,136);c.color='#141417E6' if lock else '#0F1F3DF2'
        c.find('Title').text=f'第 {n} 關　{nm}';c.find('Detail').text=dt;r=c.find('Rank');r.text=rk;r.color=RC[rk];c.find('Lock').off=not lock
        m=pic(c,'MapThumb',RES+f'LevelMaps/level{n}.png',aspect=1,color='#595966FF' if lock else '#FFFFFFFF');env['Line'](c,860,136,'#FFD24AFF' if n=='3' else '#73809E59' if lock else '#3DEBFF73')
    card.off=True;p=u.find('Preview');pic(p,'Map',RES+'LevelMaps/level3.png',aspect=1);pic(p,'Boss',PO('byzantine_core'))
    for k,v in dict(BossName='拜占庭崩解體',Title='第 3 關　伺服器塔',Record='尚未通關',Sectors='機房底層 → 冷卻樓層 → 權限閘道 → Boss',TimeS='05:00 內',TimeA='07:00 內',TimeB='10:00 內').items():p.find(k).text=v
    for i,(a,b) in enumerate((('null_pointer','野蠻指標錯誤'),('hash_specter','雜湊干擾器'),('nat_phantom','位址轉換幽靈'),('root_ghost','Root 幽靈'))):pic(p,f'Mobs/Mob{i}',PO(a));p.find(f'Mobs/MobName{i}').text=b
    draw(S,u);return S
SK=[('skill_shockwave','衝擊波','主動 Q　Lv2/3','周圍傷害 38\n下一級：傷害 45','升級 4 晶片',2),('skill_shield','電磁護盾','主動 E　Lv1/3','3 秒內吸收 30 點傷害\n下一級：冷卻 7.2 秒','升級 2 晶片',2),('skill_overload','過載','主動 R','5 秒內攻擊速度 ×1.5','花費 20 核心',1),('skill_armor','裝甲強化','被動　Lv3/3','最大 HP +40','已滿級',3),('skill_power','能量加速','被動','攻擊力 +20%','花費 15 核心',1),('skill_magnet','磁吸模組','被動','核心的吸附範圍 ×2','花費 10 核心',1),
('skill_aftershock','餘震','被動','衝擊波半徑 +1.5','花費 40 核心',1),('skill_barrier','強化護盾','被動','護盾多吸收 20 點','花費 40 核心',1),('skill_overclock','超頻核心','被動','過載多 2 秒','需先解鎖「過載」',0),('skill_nanites','奈米修復','被動　Lv1/3','每擊敗一隻回復 2 HP\n下一級：回復 3 HP','升級 2 晶片',2),('skill_rapid','高速彈匣','被動','射速 +15%','需先解鎖「能量加速」',0),('skill_light','輕量化','被動','移動速度 +10%','需先解鎖「磁吸模組」',0)]
def tree(W):
    S=back(W,'bg_select','#99999FFF');u=root(W);E['SkillTreeLayout'](u);g=u.find('Grid');t=g.find('NodeTemplate')
    for i,(f,n,k,d,s,st) in enumerate(SK):
        c=clone(t,g,f);c.rect=(anchors['TL'],10+(i%6)*296,-(i//6)*370,280,336);c.kind,c.sprite,c.color='slice','ui_panel','#0F3833F2' if st>1 else '#0F1A33F2'
        pic(c,'Icon',RES+f'SkillIcons/{f}.png');c.find('Name').text=n+'\n'+k;c.find('Name').small=.68;c.find('Description').text=d;x=c.find('Status');x.text=s;x.color={0:'#FF8A8AFF',3:'#7CFF9AFF'}.get(st,'#FFFFFFFF')
        b=c.find('Unlock');b.off=st==3;b.find('Text').text='升級' if st==2 else '解鎖'
        if st==0:b.color='#6B7085BF'
        env['Line'](c,280,336,['#7385AD80','#3DEBFFFF','#57FF99D9','#FFD24AFF'][st])
    t.off=True;draw(S,u);return S
def game(W):
    f='prev_l2.png';m=Image.open(f).convert('RGBA');S=Image.new('RGBA',(W,1080),(5,5,12,255))
    S.paste(m.resize((1920,1080)),((W-1920)//2,0));return S
def hud(W):
    S=game(W);u=root(W);Need(u,'HpBar/Fill');
    for a in 'QER':Need(u,f'SkillBar/Slot{a}/Icon')
    E['HudLayout'](u);f=pic(u,'HpBar/Fill','hud_fill',color='#FFD14AFF',fill=.46);f.rect=(anchors['MC'],0,0,386,28);env['Line'](u.find('HpBar'),392,34,const['Cyan']);Txt(u.find('HpBar'),'HpText','46 / 100',24,anchors['MC'],0,0,392,34,'CB','#FFFFFFFF')
    for a,i,fl,s in(('Q','shockwave',0,''),('E','shield',.55,'4'),('R','overload',.12,'1.8')):
        o=u.find(f'SkillBar/Slot{a}');pic(o,'Icon',RES+f'SkillIcons/skill_{i}.png',color='#FFFFFFFF');o.find('Cooldown').fill=fl;o.find('Seconds').text=s
    u.find('SkillBar/SlotDodge/Ready').color='#9EFAFFCC'
    b=u.find('BossBar/Back');b.kind,b.sprite,b.color='pic','','#000000B3'
    for n,c,fl in(('Trail','#FFFFFFD9',.71),('Fill','#FF3373FF',.64)):o=pic(b,n,'hud_fill',color=c,fill=fl);o.rect=(anchors['MC'],0,0,724,28);o.first()
    b.find('Fill').first();b.find('Trail').first()
    nd=u.find('Minimap/Nodes')
    for i in range(3):x=pic(nd,f'L{i}','',color='#4DFF99FF' if i==0 else '#66708FFF');x.rect=(anchors['MC'],(i-1)*62,0,32,5)
    for i,c in enumerate(('#4DFF99FF','#60F0FFFF','#66708FFF','#B33950FF')):x=pic(nd,f'N{i}','',color=c);x.rect=(anchors['MC'],(i-1.5)*62,0,24,24)
    draw(S,u);return S
def pause(W):
    S=game(W);S.alpha_composite(Image.new('RGBA',S.size,(0,0,5,191)));u=root(W);E['PauseLayout'](u)
    for n,v in(('Master',.8),('Music',.7),('Sfx',1)):slider(u.find('Volume'),n,v);u.find('Volume/'+n+'Text').text=f'{v*100:.0f}%'
    draw(S,u);return S
def result(W,win=True):
    S=game(W);S.alpha_composite(Image.new('RGBA',S.size,(0,0,8,217)));u=root(W);E['ResultLayout'](u)
    if not win:
        for k,v,c in(('Title','任務失敗',None),('Rank','—','#9999B3FF'),('Detail','沒有評級，可以從關卡開頭重試',None)):
            o=u.find(k);o.text=v;o.color=c or o.color
        u.find('Next').off=True;u.find('Tip').text='提示：封鎖戰清光後會出現修復包，HP 不夠時先撿再前進。'
        for k,x in(('Retry',-240),('LevelSelect',240)):q=u.find(k).rect;u.find(k).rect=(q[0],x,*q[2:])
        u.find('Badge').color='#9999B3FF'
        for i,(a,b) in enumerate((('02:07',''),('100%','HP 歸零'),('1 / 2',''),('0','這一場撿到的不保留'),('0','這一場得到的不保留'))):u.find(f'Rows/RowValue{i}').text=a;u.find(f'Rows/RowNote{i}').text=b
    draw(S,u);return S
def loading(W):
    S=back(W,'bg_select','#BFBFCCFF');u=root(W);MC=anchors['MC'];Pic(u,'S','ui_spinner',MC,0,90,170,170,'#FF3D8CFF');b=Pic(u,'B','',MC,0,-60,900,26,'#050D1FE6');f=Pic(b,'F','hud_fill',anchors['ML'],0,0,900,26,'#3DEBFFFF');f.fill=.62
    o=Node(b,'L',MC,0,0,908,34);o.kind,o.sprite,o.color,o.mult='slice','ui_panel_line','#3DEBFFCC',4.6
    Txt(u,'T','載入中… 62%',32,MC,0,-112,900,50,'C','#FFFFFFFF');Txt(u,'P','提示：防火牆穿透者只擋正面，繞到背後或用衝擊波。',30,MC,0,-330,1500,60,'C','#FFD24AFF');draw(S,u);return S
ALL=[('main',main),('beasts',database),('achievements',lambda W:database(W,1)),('stories',lambda W:database(W,2)),('story',story),('story2',lambda W:story(W,'end_3','登出','離開之前，你在最後一行留下註解：\n「漏洞已修補。記得更新。」','3 / 3')),('title',overlay),('warning',lambda W:overlay(W,('Warning',),False)),('select',select),('tree',tree),('settings',settings),('credits',credits),('hud',hud),('pause',pause),('result',result),('fail',lambda W:result(W,False)),('loading',loading)]
if __name__=='__main__':
    only=[a for a in sys.argv[1:] if a!='wide']
    W=2520 if 'wide' in sys.argv else 1920;D='../docs/ui/';os.makedirs(D,exist_ok=True)
    for n,f in ALL:
        if only and n not in only:continue
        warn.clear();f(W).convert('RGB').save(D+('w_' if W>1920 else '')+n+'.png')
        for x in dict.fromkeys(warn):print(n,'文字超寬',x)
