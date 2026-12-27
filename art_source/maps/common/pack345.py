import os,shutil,json,subprocess
from PIL import Image
O='/mnt/user-data/outputs/'
C={2:('資料核心',84,46,4,4),3:('伺服器塔',38,74,12,6),4:('奇點主機',64,44,6,6),5:('終局核心',76,58,6,5)}
EX={3:'- 沒有破洞與玻璃地板（室內）。地板左、中、右三區對應 Boss 大技能「共識投票」。',4:'- 五個會掉落的破洞（紅橘邊，4-1～4-3 各一、4-4 兩個在右側角落），四片玻璃（藍框，安全）。4-4 的洞離中心遠，避免「事件視界」把人直接拉進去，仍要試玩。',5:'- 5-1～5-3 各一個會掉落的破洞與一片玻璃。**5-4 沒有破洞**：Boss 大技能 rm -rf / 本來就會刪地板。5-4 地板照 3×2 共 6 格分好（每格 14×14 單位）。'}
for n,(nm,w,h,ox,oy) in C.items():
    d=f'l{n}/'; a=Image.open(d+'level.png').convert('RGBA'); v=Image.open(d+'views.png').crop((0,0,1280,704)); k=max(a.width/1280,a.height/704)*1.001; v=v.resize((round(1280*k),round(704*k)),Image.BILINEAR); x=(v.width-a.width)//2; y=(v.height-a.height)//2; o=v.crop((x,y,x+a.width,y+a.height)).convert('RGBA'); o=Image.blend(o,Image.new('RGBA',o.size,'#080812'),.4); o.alpha_composite(a)
    for X,Y,t,f in sorted(json.load(open(d+'covers.json')),key=lambda p:p[1]):
        c=Image.open(d+f'cover/{t}.png').convert('RGBA').resize((200,200),Image.LANCZOS); c=c.transpose(Image.FLIP_LEFT_RIGHT) if f else c; o.alpha_composite(c,(ox*100+X*200,oy*100+Y*200+13))
    o.convert('RGB').resize((round(a.width*.4),round(a.height*.4)),Image.LANCZOS).save(O+nm+'_整關地圖.png')
    if n==2: continue
    shutil.copy(d+'cov.png',O+nm+'_掩體設計.png'); u=f'u{n}/'; shutil.rmtree(u,ignore_errors=True); A=u+'Assets/_Project/'
    for p in (f'Resources/City{n}/Layers',f'Art/Game/Maps/level{n}_new','Scripts/Visuals','Scripts/Level','Data/Maps'): os.makedirs(A+p)
    os.makedirs(u+f'art_source/l{n}')
    for f in os.listdir(d+'layers'): shutil.copy(d+'layers/'+f,A+f'Resources/City{n}/'+('' if f.endswith('json') else 'Layers/'))
    shutil.copy(d+'level.png',A+f'Art/Game/Maps/level{n}_new/'); [shutil.copy(d+'cover/'+f,A+f'Art/Game/Maps/level{n}_new/') for f in os.listdir(d+'cover')]; shutil.copy(d+f'level{n}_theme.txt',A+'Data/Maps/')
    shutil.copy('u/Assets/_Project/Scripts/Visuals/ParallaxCity.cs',A+'Scripts/Visuals/')
    if n>3: shutil.copy('u/Assets/_Project/Scripts/Level/PitZone.cs',A+'Scripts/Level/')
    for f in ('city.py','level.py','anim.json','covers.json','demo.html',f'level{n}_theme.txt'): shutil.copy(d+f,u+f'art_source/l{n}/')
    for f in ('citykit.py','lvkit.py','covers345.py','place345.py','demo345.py','pack345.py','city.py','city2.py','deck.py','covers.py','level2.py','pack.py','human.py','heroes_h.py'): shutil.copy(f,u+'art_source/')
    np=len(json.load(open(d+'covers.json'))); od={3:13,4:15,5:17}[n]; nl=len(json.load(open(d+'layers/layers.json')))
    open(u+f'README_{nm}.md','w').write(f'''# 第 {n} 關{nm}（擴充版）

還沒在 Unity 編譯或看過。等 n9 測過再放進 `expansion` 分支，不要放進 v1.0。

| 位置 | 內容 |
|---|---|
| Resources/City{n} | {nl} 層背景與 layers.json |
| Scripts/Visuals/ParallaxCity.cs | 五關共用同一支。Inspector 的 folder 填 `City{n}`，levelBounds 填 0, 0, {w}, {h} |
| Art/Game/Maps/level{n}_new | level.png：整張場地 {a.width}×{a.height}，100 px = 1 單位，左邊多留 {ox} 單位、上面多留 {oy} 單位；七種掩體，256 px = 1 單位 |
| Data/Maps/level{n}_theme.txt | 掩體新擺放（{od} → {np} 個），以原版 level{n}.txt（85c6f02）為底，不含擴充版改過的部分，裝之前要合併 |
| art_source | 產圖程式；`l{n}/covers.json` 是每格用哪張掩體（欄、列、種類、翻轉） |

{EX[n]}
- 動態效果只在 `l{n}/demo.html` 的 `fx()`，Unity 還沒寫；座標在 `anim.json`（100 = 1 單位，y 往下，`pits` 是破洞形狀）。
- `level.png` 放進 Unity 前要切塊。鏡頭靠近北側時往上移約 4 單位。
- 產圖程式內的路徑是 `/home/claude/art`，換地方要改。
''')
    z=O+f'{nm}_圖層與場地.zip'; os.path.exists(z) and os.remove(z); subprocess.run(['zip','-qr',z,'.'],cwd=u,check=True); os.makedirs(f'pub{n}',exist_ok=True); shutil.copy(O+nm+'_走動預覽.html',f'pub{n}/index.html'); print(nm,np,nl,a.size,round(os.path.getsize(z)/1e6,1),'MB')
