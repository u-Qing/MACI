# 依 WorldMapUI.cs 與 layers.json 的座標畫出關卡選擇預覽（不是實機截圖）。在擴充版專案的 art_source 底下執行：python3 worldmap/preview.py
import sys,os,json,re
H=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,os.getcwd());sys.argv=sys.argv[:1]+['x']+sys.argv[1:]
import uiview as u
u.RES=os.path.abspath(u.RES)+'/'
from PIL import Image,ImageDraw,ImageFont
P=os.path.join(H,'../../Assets/_Project/');D=json.load(open(H+'/layers.json'));R=D['rects'];LV=D['levels']
lay=open(P+'Scripts/UI/WorldMapLayout.cs').read();ui=open(P+'Scripts/UI/WorldMapUI.cs').read()
nums=lambda k:[tuple(float(v) for v in re.findall(r'-?[\d.]+(?=f)',m)) for m in re.findall(k+r' = new \w+\(([^)]*)\)',lay)]
FOC,LAB,LOC,ENT=nums('Focus'),nums('Label'),nums('Lock'),nums('Entry')
OB={m[0]:(float(m[1]),float(m[2])) for m in re.findall(r'\{ "([\w/]+)", new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)',ui)}
OX,OY=1800,700;SZ=(6400,2900)
NM=['高架橋','資料核心','伺服器塔','奇點主機','終局核心']
def png(n):return Image.open(P+f'Resources/WorldMap/{n}.png').convert('RGBA')
def world(cur,ranks,only=0):
    S=Image.new('RGBA',SZ,u.rgba('#160B33FF'));S.paste(u.rgba('#0D0719FF'),(0,OY+1438,SZ[0],SZ[1]))
    def put(m,x,y,c='#FFFFFFFF'):S.alpha_composite(u.tint(m,c),(round(x+OX),round(y+OY)))
    L=lambda n,c='#FFFFFFFF':put(png(n),R[n][0],R[n][1],c)
    beam=lambda x,y,w,h:put(png('beam').resize((w,h)),x,y)
    L('base_l');L('base_r')
    if cur>=5:beam(1052,200,56,330)
    if cur>=4:beam(1672,268,56,80)
    for n in(5,1,2,3,4):L(f'lv{n}_'+('on' if n<=cur else 'off'))
    if cur>=5:beam(1052,586,56,714)
    for n in range(1,5):L(f'vein{n}','#3F7FA0FF' if n<cur else '#FF3B55FF')
    for n in range(1,6):
        if n<=cur:L(f'line{n}','#35E6FFFF' if n<cur else LV[n-1]['c'].upper()+'FF')
    if cur<6:
        pts=[tuple(map(float,q)) for q in re.findall(r'new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)',re.findall(r'Path = new\[\] \{(.*?)\}',lay)[cur-1])];d=0
        dot=png('dot').resize((10,10));k=30
        for a,b in zip(pts,pts[1:]):
            g=((b[0]-a[0])**2+(b[1]-a[1])**2)**.5
            while k<=g:put(dot,a[0]+(b[0]-a[0])*k/g-5,a[1]+(b[1]-a[1])*k/g-5);k+=60
            k-=g
    for n in range(1,6):
        if n<=cur:L(('now' if n==cur else 'done')+str(n))
    if cur<6:
        x,y=ENT[cur-1];r=png('ring');put(r,x-48,y-48);put(png('arrow'),x-30,y-62-36)
    d=ImageDraw.Draw(S)
    for n in range(1,6):
        if only and n!=only:continue
        lock=n>cur;x,y=LAB[n-1];c='#8D7BB5FF' if lock else '#35E6FFFF' if n<cur else LV[n-1]['c'].upper()+'FF'
        if lock:put(png('lock'),LOC[n-1][0]-48,LOC[n-1][1]-48)
        put(png('plate'),x,y,c);f=lambda s:ImageFont.truetype(u.FR%'Bold',s,index=3);cy=y+38+OY
        d.text((x+40+OX,cy),str(n),font=f(44),fill='#120A24',anchor='mm');d.text((x+90+OX,cy),'未解鎖' if lock else NM[n-1],font=f(38),fill='#B9AED6' if lock else 'white',anchor='lm')
        if n<cur:d.text((x+312+OX,cy),ranks[n-1],font=f(42),fill={'S':'#FFD933','A':'#4DFFE6','B':'#997FFF'}[ranks[n-1]],anchor='mm')
    return S
def screen(W,cur,focus,name,ranks='SASBA',H_=1080):
    M=world(cur,ranks,focus)
    if focus:
        x,y,w,h=FOC[focus-1];s=min(1.25,880/w,740/h);px=-450-s*(x+w/2-1280);py=18-s*(720-y-h/2)
    else:s,px,py=.66,100,-64
    # 畫面左上角對應的地圖座標
    mx=1280+(-W/2-px)/s;my=720-(H_/2-py)/s
    S=M.resize((W,H_),Image.LANCZOS,(mx+OX,my+OY,mx+OX+W/s,my+OY+H_/s))
    r=u.root(W);E=u.E;E['LevelSelectLayout'](r);A=u.anchors
    for n in('List',):r.find(n).off=True
    p=r.find('Preview');p.off=not focus
    move={k:(OB[k] if not focus else v) for k,v in dict(SkillTree=(-722,-410),Hero=(-420,-410),Back=(-148,-410)).items()}
    for k,w in(('SkillTree',316),('Back',256)):
        o=r.find(k);o.rect=(A['MC'],*move[k],w,78);t=o.find('Text')
        if t:t.size=28
    def btn(n,t,x,y,w,h,c,sz=24):
        b=u.Panel(r,n,A['MC'],x,y,w,h,'#0A1228F2',c);u.Txt(b,'T',t,sz,A['MC'],16,0,w-50,h-10,'CB','#EAF4FFFF');return b
    b=btn('HeroB','特務',*move['Hero'],268,78,'#3DEBFFFF',30)
    for i,(k,t,c) in enumerate((('Missions','任務','#5CFFA0FF'),('Rules','規則','#FFB37AFF'),('Daily','每日挑戰','#FFD24AFF'),('Arena','競技場','#FF5C8AFF'),('Easy','輕鬆','#9DFFC4FF'))):
        x,y=OB['Challenge/'+k] if not focus else (-798+174*i,-496);b=btn(k,t,x,y,164,62,c);ic={'Missions':'ex_mission','Rules':'ex_rules','Daily':'ex_daily','Arena':'ex_arena','Easy':'ex_easy'}[k];u.Pic(b,'I',ic,A['ML'],10,0,38,38,c)
    if focus:
        btn('Ov','看全圖',-130,366,220,60,'#3DEBFFFF',28);t=u.Panel(r,'Th',A['MC'],450,-464,860,78,'#0A1228F2','#FF5C8A80');u.Txt(t,'a','威脅等級',27,A['ML'],28,0,120,46,'LB','#FF8FB0FF');u.Txt(t,'b','通關這一關後，可以提高等級再挑戰',21,A['MC'],0,0,480,64,'L','#C6D4F0FF')
        u.pic(p,'Map',u.RES+'LevelMaps/level3.png',aspect=1);u.pic(p,'Boss',u.RES+'Portraits/byzantine_core.png')
        for k,v in dict(BossName='拜占庭崩解體',Title='第 3 關　伺服器塔',Record='尚未通關',Sectors='底層機房 → 冷卻樓層 → 權限閘道 → Boss',TimeS='05:00 內',TimeA='07:00 內',TimeB='10:00 內').items():p.find(k).text=v
        for i,(a,b) in enumerate((('null_pointer','野蠻指標錯誤'),('hash_specter','雜湊干擾器'),('nat_phantom','位址轉換幽靈'),('root_ghost','Root 幽靈'))):u.pic(p,f'Mobs/Mob{i}',u.RES+f'Portraits/{a}.png');p.find(f'Mobs/MobName{i}').text=b
    else:
        q=u.Panel(r,'St',A['MC'],705,-468,440,96,'#0A1228E6','#3DEBFF73');u.Txt(q,'a','全部淨化完成' if cur>5 else f'已淨化 {cur-1}／5',28,A['MC'],0,18,400,42,'CB','#EAF4FFFF');u.Txt(q,'b','點選關卡查看情報',22,A['MC'],0,-22,400,34,'C','#9DB0D6FF')
    r.rect=(0,(H_-1080)//2 if 0 else 0,W,H_);u.draw(S,r);S.convert('RGB').save(OUT+name+'.png')
OUT=H+'/../../docs/worldmap/';os.makedirs(OUT,exist_ok=True)
if __name__=='__main__':
    screen(1920,3,0,'1_全圖_進度第3關');screen(1920,3,3,'2_放大_第3關');screen(1920,1,0,'3_全圖_新遊戲');screen(1920,6,0,'4_全圖_全通關')
    if 'check' in sys.argv:
        global_=OUT;OUT='/tmp/wm_';[screen(1920,6,f,f'f{f}') for f in(1,2,4,5)];screen(2520,3,0,'wide0');screen(2520,6,4,'wide4');screen(1920,3,0,'tall',H_=1200)
