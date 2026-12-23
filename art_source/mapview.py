"""把地圖檔＋地磚合成預覽，並輸出關卡選擇用的縮圖。"""
from PIL import Image,ImageEnhance
import sys
B='../Assets/_Project/';A=B+'Art/Game/'
MOBS={1:('trojan_horse','packet_blocker','phishing_packet','overfit_phantom'),2:('zombie_process','mitm_sniper','firewall_stalker','deadlock_stalker'),3:('null_pointer','hash_specter','nat_phantom','root_ghost'),4:('zero_day','adversarial_sniper','logic_bomb','apt_stalker'),5:('replicating_worm','sentinel','garbage_collector','garbage_collector')}
BOSS={1:'neuron_core',2:'ransom_mother',3:'byzantine_core',4:'quantum_mother',5:'root_genesis'}
def variant(i,j,n=0):
    if n==1:   # 高架橋：每 4 列一條連續車道線，其餘偶爾有排水孔
        return 1 if j%4==2 else (2 if ((i*73856093^j*19349663)&0x7fffffff)%100<6 else 0)
    h=(i*73856093^j*19349663)&0x7fffffff
    v=h%100
    return 1 if v<9 else 2 if v<17 else 0
def im(p,s):
    m=Image.open(p).convert('RGBA');return m.resize((s,round(m.height*s/m.width)),Image.LANCZOS)
def render(n,c,mobs=True,pad=0):
    m=open(B+f'Data/Maps/level{n}.txt').read().split('\n')[:-1];H,W=len(m),len(m[0]);t=lambda k:im(A+f'Maps/level{n}/{k}.png',c)
    T={k:t(k) for k in('floor_0','floor_1','floor_2','door','wall','wall_front','void','cover')}
    S=Image.new('RGBA',((W+2*pad)*c,(H+2*pad)*c));at=lambda i,j:m[j][i] if 0<=j<H and 0<=i<W else '.'
    ch=[]
    for j in range(-pad,H+pad):
        for i in range(-pad,W+pad):
            x=at(i,j);b=at(i,j+1);k='void' if x=='.' else ('wall_front' if b not in'#.' else 'wall') if x=='#' else 'door' if x=='G' else f'floor_{variant(i,j,n)}'
            S.paste(T[k],((i+pad)*c,(j+pad)*c))
            if x in'XPBabcdefg':ch.append((j,i,x))
    for k,(j,i,x) in enumerate(sorted(ch)):
        if x=='X':g=T['cover']
        elif not mobs:continue
        else:
            nm,d,s=('player','Player',.85) if x=='P' else (BOSS[n],'Boss',2.6) if x=='B' else (BOSS['efg'.index(x)+1+(x=='g')],'Boss',2.1) if x in'efg' else (MOBS[n][(0,1,0,2,0,1,3)[k%7]],'Enemies',.85)
            q=Image.open(A+f'{d}/{nm}.png').convert('RGBA');q=Image.alpha_composite(q,Image.open(A+f'{d}/{nm}_face.png').convert('RGBA'));s=int(c*s);g=q.resize((s,s),Image.LANCZOS)
        S.alpha_composite(g,(max(0,int((i+pad+.5)*c-g.width/2)),max(0,int((j+pad+1)*c-g.height+(g.height-c)/2*(x in'Befg')))))
    return S
pop=lambda m:ImageEnhance.Brightness(m).enhance(1.9)  # 縮圖很小，調亮才看得清楚
if __name__=='__main__':
    import os
    os.makedirs(B+'Resources/LevelMaps',exist_ok=True)
    for n in range(1,6):
        render(n,64 if n!=3 else 44).convert('RGB').save(f'map{n}.png')
        # 縮圖 480×270
        s=render(n,48,False,6).convert('RGB');W,H=s.size;r=480/270
        w,h=(W,int(W/r)) if W/H>r else (int(H*r),H)
        if n==3: # 直式地圖：整張縮小置中，兩側補背景
            f=render(n,48,False,10).convert('RGB');v=Image.open(A+'Maps/level3/void.png').convert('RGB').resize((48,48))
            g=Image.new('RGB',(int(f.height*r),f.height));[g.paste(v,(a*48,b*48)) for a in range(g.width//48+1) for b in range(g.height//48+1)]
            g.paste(f,((g.width//2-f.width//2)//48*48,0));pop(g.resize((480,270),Image.LANCZOS)).save(B+'Resources/LevelMaps/level3.png');continue
        h=min(h,H);w=int(h*r);w=min(w,W);h=int(w/r);box=((W-w)//2,(H-h)//2,(W-w)//2+w,(H-h)//2+h)
        pop(s.crop(box).resize((480,270),Image.LANCZOS)).save(B+f'Resources/LevelMaps/level{n}.png')
    th=[Image.open(B+f'Resources/LevelMaps/level{n}.png') for n in range(1,6)]
    o=Image.new('RGB',(480*3,540));[o.paste(x,(k%3*480,k//3*270)) for k,x in enumerate(th)];o.save('thumbs.png')
