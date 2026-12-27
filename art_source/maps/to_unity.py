"""把 l1–l5 圖檔包轉成 Unity 用的切塊、掩體、背景層、地圖文字、theme.json 與縮圖。"""
import cv2 as _c,cv2,json,glob,os,sys,numpy as np
def wr(f,a): cv2.imwrite(f,a,[cv2.IMWRITE_PNG_COMPRESSION,6])
SRC,OUT='/home/claude/maps',sys.argv[1]; REPO='/tmp/chk/expansion/Assets/_Project'
MARG={1:(4,4),2:(4,4),3:(12,6),4:(6,6),5:(6,5)}; CH=2000; OV=4
P=OUT+'/Assets/_Project'
def clip(poly,axis,val,keep_less):
    out=[];n=len(poly)
    ins=lambda p:(p[axis]<=val) if keep_less else (p[axis]>=val)
    for i in range(n):
        a,b=poly[i],poly[(i+1)%n]
        if ins(a): out.append(a)
        if ins(a)!=ins(b):
            t=(val-a[axis])/(b[axis]-a[axis]); out.append([a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1])])
    return out
def m4(a): 
    h,w=a.shape[:2]; H,W=(h+3)//4*4,(w+3)//4*4
    return a if (H,W)==(h,w) else cv2.resize(a,(W,H),interpolation=cv2.INTER_CUBIC)
def over(dst,src,x,y):
    x,y=int(round(x)),int(round(y));h,w=src.shape[:2];x0,y0=max(0,x),max(0,y);x1,y1=min(dst.shape[1],x+w),min(dst.shape[0],y+h)
    if x1<=x0 or y1<=y0:return
    s=src[y0-y:y1-y,x0-x:x1-x].astype(np.float32);k=s[...,3:]/255
    dst[y0:y1,x0:x1]=(s[...,:3]*k+dst[y0:y1,x0:x1]*(1-k)).astype(np.uint8)
for n in range(1,6):
    L=f'{SRC}/l{n}'; art=f'{L}/Assets/_Project/Art/Game/Maps/level{n}_new'; T=f'{P}/Art/Game/Maps/level{n}/theme'; os.makedirs(T,exist_ok=True)
    mx,my=MARG[n]; im=cv2.imread(art+'/level.png',-1); H,W=im.shape[:2]; chunks=[]
    for y in range(0,H,CH):
        for x in range(0,W,CH):
            c=im[y:min(H,y+CH+OV),x:min(W,x+CH+OV)]
            if c[...,3].max()<4: continue
            c=c[:c.shape[0]//4*4,:c.shape[1]//4*4]; h,w=c.shape[:2]; f=f'floor_{x//CH}_{y//CH}.png'; wr(f'{T}/{f}',c)
            chunks.append(dict(file=f[:-4],x=round((x+w/2)/100-mx,3),y=round(my-(y+h/2)/100,3)))
    a=open(f'{REPO}/Data/Maps/level{n}.txt').read().rstrip('\n').split('\n'); b=open(glob.glob(f'{L}/Assets/_Project/Data/Maps/*.txt')[0]).read().rstrip('\n').split('\n')
    rows=[''.join(p if p in 'efgh' else q for p,q in zip(r,s)) for r,s in zip(a,b)]
    os.makedirs(f'{P}/Data/Maps',exist_ok=True); open(f'{P}/Data/Maps/level{n}.txt','w').write('\n'.join(rows)+'\n')
    cov=json.load(open(f'{L}/art_source/route{n}/covers_route.json' if n<5 else f'{L}/art_source/l5/covers.json'))
    for t in {c[2] for c in cov}|({'car'} if n==1 else set()): wr(f'{T}/cover_{t}.png',cv2.imread(f'{art}/{t}.png',-1))
    an=json.load(open(f'{L}/art_source/route{n}/anim.json' if n<5 else f'{L}/art_source/l5/anim.json')); pits=[]
    for p in an.get('pits',[]):
        if 'plate' in an and max(q[1] for q in p)-min(q[1] for q in p)>1000:
            pl=an['plate']; pits+=[clip(p,1,pl[1],True),clip(p,1,pl[3],False)]
        else: pits.append(p)
    flat=[dict(points=[round(v,3) for q in p for v in (q[0]/100,-q[1]/100)]) for p in pits]
    north=[]
    regs={**{str(i):str(i)+'abcd'[i]+'efgh'[i] for i in range(4)},'4':'4iT'}
    for k,s in regs.items():
        cells=[(x,y) for y,r in enumerate(rows) for x,c in enumerate(r) if c in s]
        if not cells: continue
        x0,x1=min(c[0] for c in cells),max(c[0] for c in cells); y0,y1=min(c[1] for c in cells),max(c[1] for c in cells)
        up=[y0<2 or rows[y0-2][x]=='.' for x in range(x0,x1+1) if rows[y0][x] in s]
        if sum(up)*2>len(up): north.append(dict(left=x0*2,right=x1*2+2,top=-y0*2,bottom=-y1*2-2))
    json.dump(dict(chunks=chunks,covers=[dict(x=c[0],y=c[1],type=c[2],flip=bool(c[3])) for c in cov],pits=flat,north=north),open(f'{P}/Data/Maps/level{n}_theme.json','w'),ensure_ascii=False,indent=1)
    C=f'{P}/Resources/City{n}'; os.makedirs(C+'/Layers',exist_ok=True); lay=json.load(open(f'{L}/Assets/_Project/Resources/City{n}/layers.json')); bg=np.zeros((1408,2560,3),np.uint8)
    for l in lay:
        i=cv2.imread(f"{L}/Assets/_Project/Resources/City{n}/Layers/{l['file']}",-1); wr(f"{C}/Layers/{l['file']}",m4(i))
        if i.shape[2]==3: i=cv2.cvtColor(i,cv2.COLOR_BGR2BGRA)
        over(bg,i,l['x'],l['y'])
    json.dump(lay,open(C+'/layers.json','w'))
    # 縮圖 480x270：暗化背景＋場地＋掩體
    full=im.copy(); base=np.zeros((H,W,3),np.uint8); sc=min(456/W,254/H); cv2.imwrite(f'/home/claude/work/bg{n}.jpg',bg)
    t=cv2.resize(cv2.GaussianBlur(cv2.resize(bg,(960,540)),(0,0),5),(1920,1080)).astype(np.float32)*.45; t=t.astype(np.uint8)
    s=sc*4; f=cv2.resize(im,(int(W*s),int(H*s)),interpolation=cv2.INTER_AREA); ox,oy=(1920-f.shape[1])//2,(1080-f.shape[0])//2; over(t,f,ox,oy)
    for c in sorted(cov,key=lambda c:c[1]):
        q=cv2.imread(f'{art}/{c[2]}.png',-1); q=q[:,::-1] if c[3] else q; z=int(200*s*1.15); over(t,cv2.resize(q,(z,z),interpolation=cv2.INTER_AREA),ox+((c[0]*2+1+mx)*100)*s-z/2,oy+((c[1]*2+1.13+my)*100)*s-z/2)
    os.makedirs(P+'/Resources/LevelMaps',exist_ok=True); wr(f'{P}/Resources/LevelMaps/level{n}.png',cv2.resize(t,(480,270),interpolation=cv2.INTER_AREA))
    print(n,len(chunks),len(cov),len(pits),north)
