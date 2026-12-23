"""五關地圖：房間、門、掩體、生成點 → Data/Maps/levelN.txt（1 字 = 2×2 單位）。同時檢查可通行與波次空間。"""
import os
from collections import deque
OUTM='../Assets/_Project/Data/Maps'
LEVELS={
1:dict(name='高架橋',rooms=[(1,10,12,7),(14,9,13,8),(16,1,12,7),(29,1,16,11)],doors=[(13,12,'v'),(20,8,'h'),(28,3,'v')],
   covers=[[(5,12),(5,15),(9,13)],[(17,11),(23,11),(17,14),(23,14)],[(19,3),(24,5)],[(33,3),(33,9),(41,3),(41,9)]],
   spawns=[[(10,11),(11,15),(8,11),(9,16)],[(15,9),(26,10),(15,16),(25,16),(20,16),(26,13)],[(26,2),(26,6),(22,2),(17,6),(22,6)],[]],player=(2,13),boss=(40,6)),
2:dict(name='資料核心',rooms=[(1,1,10,7),(12,1,14,9),(13,11,11,7),(25,11,16,11)],doors=[(11,4,'v'),(18,10,'h'),(24,14,'v')],
   covers=[[(5,3),(5,5)],[(15,3),(16,3),(15,7),(16,7),(21,3),(22,3),(21,7),(22,7)],[(16,13),(16,15),(20,14)],[(29,13),(29,19),(37,13),(37,19),(33,16)]],
   spawns=[[(8,2),(9,6),(8,4),(7,6)],[(13,1),(25,1),(13,9),(24,9),(24,5),(19,1),(19,5)],[(14,16),(22,12),(22,16),(18,17),(14,12)],[]],player=(2,4),boss=(37,16)),
3:dict(name='伺服器塔',rooms=[(4,29,12,7),(3,20,14,8),(4,12,12,7),(2,1,16,10)],doors=[(5,28,'h'),(13,19,'h'),(5,11,'h')],
   covers=[[(7,32),(12,32)],[(6,22),(6,25),(13,22),(13,25),(10,23)],[(8,14),(11,16)],[(5,3),(14,3),(5,8),(14,8)]],
   spawns=[[(5,30),(14,30),(9,30),(5,33)],[(4,21),(16,21),(4,26),(16,26),(10,20),(16,24)],[(5,13),(14,13),(5,17),(9,12),(7,17)],[]],player=(13,34),boss=(10,4)),
4:dict(name='奇點主機',rooms=[(5,13,11,7),(17,12,14,9),(19,3,12,8),(1,1,17,10)],doors=[(16,16,'v'),(25,11,'h'),(18,6,'v')],
   covers=[[(9,15),(9,17),(13,16)],[(20,14),(20,18),(24,16),(28,14),(28,18)],[(22,5),(27,5),(22,8)],[(4,3),(4,8),(14,3),(14,8)]],
   spawns=[[(14,13),(14,19),(12,14),(11,18)],[(18,12),(30,12),(18,20),(30,20),(24,20),(30,16),(24,13)],[(20,4),(29,9),(20,9),(24,3),(30,3)],[]],player=(6,16),boss=(6,6)),
5:dict(name='終局核心',rooms=[(1,14,13,9),(1,3,14,10),(16,3,14,10),(16,14,21,14)],doors=[(6,13,'h'),(15,7,'v'),(22,13,'h')],
   covers=[[(4,17),(4,20),(12,16),(12,21)],[(3,5),(12,5),(3,10),(12,10)],[(18,5),(27,5),(18,10),(27,10)],[(20,17),(33,17),(20,24),(33,24),(27,25)]],
   spawns=[[(13,14),(13,22),(8,14),(1,14),(10,22),(6,22)],[(1,3),(14,3),(1,12),(14,12),(8,3),(8,12)],[(29,3),(29,12),(17,3),(17,12),(23,3),(27,8)],[]],
   guards=[(8,18),(8,7),(23,7)],player=(2,18),boss=(29,21)),
}
def build(n):
    L=LEVELS[n];R=L['rooms'];W=max(x+w for x,y,w,h in R)+1;H=max(y+h for x,y,w,h in R)+1
    g=[['.']*W for _ in range(H)]
    for x,y,w,h in R:
        for j in range(y-1,y+h+1):
            for i in range(x-1,x+w+1):
                if g[j][i]=='.':g[j][i]='#'
    nt=L.get('neutral',0)
    for k,(x,y,w,h) in enumerate(R):
        for j in range(y,y+h):
            for i in range(x,x+w):
                assert g[j][i]=='#',(n,k,i,j,g[j][i]);g[j][i]='_' if k<nt else str(k-nt)
    for x,y,o in L['doors']:
        for d in(0,1):
            i,j=(x,y+d) if o=='v' else (x+d,y);assert g[j][i]=='#',(n,'door',i,j);g[j][i]='G'
            a,b=((g[j][i-1],g[j][i+1]) if o=='v' else (g[j-1][i],g[j+1][i]));assert a in'_0123' and b in'_0123' and a!=b,(n,'door side',x,y,a,b)
    def put(i,j,c,k):
        assert g[j][i] in'_0123',(n,c,i,j,g[j][i]);g[j][i]=c
    for k,cs in enumerate(L['covers']):
        for i,j in cs:put(i,j,'X',k)
    for k,cs in enumerate(L['spawns']):
        for i,j in cs:
            assert g[j][i]==str(k-nt),(n,'spawn',k,i,j,g[j][i]);g[j][i]='abcd'[k-nt]
    for k,(i,j) in enumerate(L.get('guards',[])):  # 守關者：周圍 2 格內不可有牆或掩體
        assert all(g[b][a] in'0123' for a in range(i-2,i+3) for b in range(j-2,j+3)),(n,'guard',k);put(i,j,'efgh'[k],k)
    i,j=L['player'];put(i,j,'P',0);i,j=L['boss'];put(i,j,'B',0)
    return [''.join(r) for r in g]
def check(n,m):
    H,W=len(m),len(m[0]);f=lambda i,j:m[j][i] not in'.#X'
    s=next((i,j) for j in range(H) for i in range(W) if m[j][i]=='P');seen={s:0};q=deque([s])
    while q:
        i,j=q.popleft()
        for a,b in((i+1,j),(i-1,j),(i,j+1),(i,j-1)):
            if f(a,b) and(a,b) not in seen:seen[a,b]=seen[i,j]+1;q.append((a,b))
    tot=sum(f(i,j) for j in range(H) for i in range(W));assert len(seen)==tot,(n,'不連通',len(seen),tot)
    for j in range(H):
        for i in range(W):
            if f(i,j):assert all(m[b][a]!='.' for a in(i-1,i,i+1) for b in(j-1,j,j+1)),(n,'地板外露',i,j)
            # 掩體不可貼著門，避免擋路
            if m[j][i]=='X':assert all(m[b][a]!='G' for a in(i-1,i,i+1) for b in(j-1,j,j+1)),(n,'掩體擋門',i,j)
    b=next((i,j) for j in range(H) for i in range(W) if m[j][i]=='B')
    print(f'關卡 {n}：{W}×{H} 格（{W*2}×{H*2} 單位）、可走 {tot} 格、起點到 Boss {seen[b]*2} 單位、掩體 {sum(r.count("X") for r in m)}')
if __name__=='__main__':
    os.makedirs(OUTM,exist_ok=True)
    for n in LEVELS:
        m=build(n);check(n,m);open(f'{OUTM}/level{n}.txt','w').write('\n'.join(m)+'\n')
    print(open(f'{OUTM}/level1.txt').read())
