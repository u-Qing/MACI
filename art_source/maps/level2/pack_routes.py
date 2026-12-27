import os,shutil,json,subprocess
from PIL import Image
O='/mnt/user-data/outputs/'
C={1:('高架橋','u/','高架橋_圖層與橋面.zip',4,4,'layers/','翻覆貨櫃場','cover/','一個破洞（右下，靠近 B-05）'),2:('資料核心','u2/','資料核心_圖層與場地.zip',4,4,'l2/','廢棄備援線','l2/cover/','沒有破洞'),3:('伺服器塔','u3/','伺服器塔_圖層與場地.zip',12,6,'l3/','維修豎井','l3/cover/','沒有破洞'),4:('奇點主機','u4/','奇點主機_圖層與場地.zip',6,6,'l4/','量子裂隙','l4/cover/','一個破洞；傳送點在格子 (41,15)')}
for n,(nm,u,z,ox,oy,lay,rt,cd,note) in C.items():
    d=f'l{n}/'; A=u+'Assets/_Project/'; M=open(d+f'level{n}_route_theme.txt').read().split('\n'); w,h=len(M[0])*2,(len(M)-1)*2; P=json.load(open(d+'covers_route.json')); a=Image.open(d+'level.png').convert('RGBA')
    v=(Image.open('views.png').crop((1280,0,2560,704)) if n==1 else Image.open(d+'views.png').crop((0,0,1280,704))); k=max(a.width/1280,a.height/704)*1.001; v=v.resize((round(1280*k),round(704*k)),Image.BILINEAR); x,y=(v.width-a.width)//2,(v.height-a.height)//2; o=Image.blend(v.crop((x,y,x+a.width,y+a.height)).convert('RGBA'),Image.new('RGBA',a.size,'#080812'),.4); o.alpha_composite(a)
    for X,Y,t,f in sorted(P,key=lambda p:p[1]): c=Image.open(f'{cd}{t}.png').convert('RGBA').resize((200,200),Image.LANCZOS); c=c.transpose(Image.FLIP_LEFT_RIGHT) if f else c; o.alpha_composite(c,(ox*100+X*200,oy*100+Y*200+13))
    o.convert('RGB').resize((round(a.width*.4),round(a.height*.4)),Image.LANCZOS).save(O+nm+'_整關地圖.png')
    shutil.copy(d+'level.png',A+f'Art/Game/Maps/level{n}_new/level.png'); shutil.copy(d+f'level{n}_route_theme.txt',A+'Data/Maps/'); old=A+f'Data/Maps/level{n}_theme.txt'; os.path.exists(old) and os.remove(old)
    s=u+f'art_source/route{n}/'; os.makedirs(s,exist_ok=True)
    for f in (d+'level.py',d+'anim.json',d+'covers_route.json',d+'demo_route.html',d+f'level{n}_route_theme.txt','routes_map.py','place_routes.py','demo_routes.py','pack_routes.py','lvkit.py','demo345.py'): shutil.copy(f,s)
    R=u+f'README_{nm}.md'; t=open(R).read().split('\n## 岔路（')[0]; open(R,'w').write(t.rstrip()+f'''

## 岔路（12/24 晚上加入，和上文不同時以本節為準）

- `level.png` 已包含岔路「{rt}」，尺寸改為 {a.width}×{a.height}，左邊多留 {ox} 單位、上面多留 {oy} 單位。{note}。
- 地圖檔改用 `level{n}_route_theme.txt`（取代 `level{n}_theme.txt`），{w}×{h} 單位；`ParallaxCity` 的 levelBounds 填 0, 0, {w}, {h}。符號：4 岔路地板、i 出生點、R 岔路門、T 傳送點，和擴充版 RouteBuilder 相同。
- 掩體共 {len(P)} 個（含岔路），種類在 `art_source/route{n}/covers_route.json`；動態座標與破洞用同資料夾的 `anim.json`。
- 岔路房間的位置取自 12/23「環境障礙物可行性」對話的 `routes.py`，**沒有和電腦上的擴充版地圖檔逐格比對**，合併前要核對。
- 岔路的門在圖上畫成打開的樣子（橘燈），關門要由遊戲的閘門物件蓋上去。
''')
    q=O+z; os.path.exists(q) and os.remove(q); subprocess.run(['zip','-qr',q,'.'],cwd=u,check=True); print(nm,a.size,(w,h),len(P),round(os.path.getsize(q)/1e6,1),'MB')
