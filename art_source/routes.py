"""在既有地圖加上岔路房間：4 = 岔路地板、i = 生成點、R = 岔路閘門、T = 傳送點。原本的格子除了被打通的牆，完全不變。"""
import sys
from collections import deque
R={
1:dict(rooms=[(28,13,14,6)],doors=[(27,14,'v'),(37,12,'h')],covers=[(31,15),(35,14),(35,17),(39,16)],spawns=[(30,13),(33,18),(37,18),(40,13),(41,17),(33,13)]),
2:dict(rooms=[(27,2,13,8)],doors=[(26,5,'v'),(33,10,'h')],covers=[(30,4),(30,8),(35,4),(36,7)],spawns=[(28,2),(32,2),(38,3),(39,8),(33,6),(29,9)]),
3:dict(rooms=[(18,14,10,10),(19,4,6,10)],doors=[(17,22,'v'),(18,6,'v')],covers=[(21,17),(24,20),(21,21),(21,9)],spawns=[(19,15),(26,15),(26,22),(22,23),(24,17),(23,11),(20,12)]),
4:dict(rooms=[(32,10,11,10)],doors=[(31,14,'v')],covers=[(35,12),(35,17),(39,12),(39,17)],spawns=[(33,10),(37,10),(42,11),(42,18),(37,19),(33,19)],portal=(41,15)),
}
def add(n,rows):
    r=R[n];W=max(max(len(x) for x in rows),max(x+w for x,y,w,h in r['rooms'])+1);H=max(len(rows),max(y+h for x,y,w,h in r['rooms'])+1)
    old=[list(x.ljust(W,'.')) for x in rows]+[['.']*W for _ in range(H-len(rows))];g=[x[:] for x in old]
    for x,y,w,h in r['rooms']:
        for j in range(y-1,y+h+1):
            for i in range(x-1,x+w+1):
                if g[j][i]=='.':g[j][i]='#'
    for x,y,w,h in r['rooms']:
        for j in range(y,y+h):
            for i in range(x,x+w):
                assert old[j][i]=='.' or (n==3 and old[j][i]=='#' and False),(n,i,j,old[j][i]);g[j][i]='4'
    for x,y,o in r['doors']:
        for d in (0,1):
            i,j=(x,y+d) if o=='v' else (x+d,y);assert g[j][i]=='#',(n,i,j,g[j][i]);g[j][i]='R'
            a,b=(g[j][i-1],g[j][i+1]) if o=='v' else (g[j-1][i],g[j+1][i]);s={a,b}
            assert '4' in s and len(s)==2 and s&set('1b3'),(n,'door',i,j,a,b)
    for k,c in (('covers','X'),('spawns','i')):
        for i,j in r[k]:assert g[j][i]=='4',(n,k,i,j,g[j][i]);g[j][i]=c
    if 'portal' in r:i,j=r['portal'];assert g[j][i]=='4';g[j][i]='T'
    m=[''.join(x).rstrip() if 0 else ''.join(x) for x in g]
    # 檢查：岔路內全部連通、掩體不擋門、地板不外露
    f=lambda i,j:m[j][i] not in '.#X'
    s=next((i,j) for j in range(H) for i in range(W) if m[j][i]=='P');seen={s};q=deque([s])
    while q:
        i,j=q.popleft()
        for p in((i+1,j),(i-1,j),(i,j+1),(i,j-1)):
            if f(*p) and p not in seen:seen.add(p);q.append(p)
    assert len(seen)==sum(f(i,j) for j in range(H) for i in range(W)),n
    for j in range(H):
        for i in range(W):
            if f(i,j):assert all(m[b][a]!='.' for a in(i-1,i,i+1) for b in(j-1,j,j+1)),(n,i,j)
            if m[j][i]=='X':assert all(m[b][a] not in 'GR' for a in(i-1,i,i+1) for b in(j-1,j,j+1)),(n,'擋門',i,j)
    for j,row in enumerate(rows):
        for i,c in enumerate(row):
            if c!=m[j][i]:assert (c,m[j][i]) in {('.','#'),('.','4'),('.','i'),('.','X'),('.','T'),('#','R')},(n,i,j,c,m[j][i])
    return m
if __name__=='__main__':
    src,dst=sys.argv[1:3]
    for n in R:
        m=add(n,open(f'{src}/level{n}.txt').read().split());open(f'{dst}/level{n}.txt','w',newline='\n').write('\n'.join(m)+'\n');print('\n'.join(m),n)
