"""主路線掩體＋岔路掩體，放在含岔路的地圖上，並檢查。"""
import json,os
from collections import deque
os.chdir('/home/claude/art'); from routes_map import add,COV
def inp(p,x,y):
    c=False; j=len(p)-1
    for i in range(len(p)):
        if (p[i][1]>y)!=(p[j][1]>y) and x<(p[j][0]-p[i][0])*(y-p[i][1])/(p[j][1]-p[i][1])+p[i][0]: c=not c
        j=i
    return c
MOVE={1:{(36,11):(34,11)},3:{(17,5):(16,4)}}   # 原本會擋住岔路的門
SRC={1:'covers.json',2:'l2/covers.json',3:'l3/covers.json',4:'l4/covers.json'}
for n in (1,2,3,4):
    M=[list(x) for x in add(n,[l.rstrip('\n') for l in open(f'/home/claude/repo/Assets/_Project/Data/Maps/level{n}.txt')])]; W=len(M[0]); cells=[(x,y) for y in range(len(M)) for x in range(W)]
    zn=lambda x,y:next((M[y][x+d] for d in (1,-1,2,-2,3,-3) if 0<=x+d<W and M[y][x+d] in '01234'),'?')
    for x,y in [c for c in cells if M[c[1]][c[0]]=='X']: M[y][x]=zn(x,y)
    P=[(*MOVE.get(n,{}).get((p[0],p[1]),(p[0],p[1])),p[2],p[3]) for p in json.load(open(SRC[n]))]+COV[n]; bad=[(x,y,M[y][x]) for x,y,_,_ in P if M[y][x] not in '01234']
    for x,y,_,_ in P: M[y][x]='X'
    pits=json.load(open(f'l{n}/anim.json')).get('pits',[]); plate=json.load(open(f'l{n}/anim.json')).get('plate'); hit=lambda x,y,m=.35:any(inp(p,(x*2+1+a)*100,(y*2+1.4+b)*100) for p in pits for a in (-m,0,m) for b in (-m,0,m)) and not (plate and plate[0]<(x*2+1)*100<plate[2] and plate[1]<(y*2+1)*100<plate[3])
    free=lambda x,y:M[y][x] not in '#.X'; s=next(c for c in cells if M[c[1]][c[0]]=='P'); q=deque([s]); seen={s}
    while q:
        x,y=q.popleft()
        for t in ((x+1,y),(x-1,y),(x,y+1),(x,y-1)):
            if free(*t) and t not in seen and not hit(*t): seen.add(t); q.append(t)
    near=lambda x,y:any(M[y+b][x+a]=='X' for a in (-1,0,1) for b in (-1,0,1) if 0<=y+b<len(M) and 0<=x+a<W); g=lambda ks,f:[(M[y][x],x,y) for x,y in cells if M[y][x] in ks and f(x,y)]
    print(n,'壓到',bad,'走不到',[c for c in cells if free(*c) and c not in seen and not hit(*c)],'門擋',g('GR',near),'出生點旁',g('abcBiT',near),'洞裡',g('abcBiTPXGR',lambda x,y:hit(x,y,.5)),'掩體',len(P))
    open(f'l{n}/level{n}_route_theme.txt','w').write('\n'.join(map(''.join,M))+'\n'); json.dump(P,open(f'l{n}/covers_route.json','w'))
