"""第 3–5 關掩體擺放＋檢查（動線、閘門、出生點、破洞）"""
import json,os
from collections import deque,Counter
os.chdir('/home/claude/art')
PS={3:[(7,32,'battery',0),(11,32,'cooler_broken',0),(8,35,'battery',1),(15,32,'valve',0),
 (6,22,'cooler',0),(13,22,'valve',0),(10,23,'cooler_hot',0),(6,25,'valve',1),(13,25,'cooler',1),(9,26,'cooler_broken',1),
 (4,15,'battery',0),(8,14,'scanner',0),(11,14,'scanner',1),(9,16,'cooler_broken',0),(12,16,'scanner',0),
 (5,3,'general',0),(14,3,'general',0),(10,8,'general',0),(5,7,'cooler_hot',0),(15,7,'battery',0),(2,5,'valve',0),(17,5,'cooler',0)],
4:[(9,15,'crystal',0),(9,17,'pod_broken',0),(13,16,'monolith',0),
 (20,14,'pod',0),(28,14,'pod_violet',0),(24,16,'monolith',0),(20,18,'pod_broken',1),(28,18,'pod',1),(26,18,'crystal_violet',0),
 (22,5,'monolith',0),(27,5,'crystal_violet',1),(22,8,'pod_broken',0),(26,8,'monolith',1),
 (4,3,'anchor',0),(13,3,'anchor',0),(4,9,'crystal',0),(13,9,'crystal_violet',0),(10,4,'pod_violet',0),(10,8,'monolith',0)],
5:[(12,16,'pillar',0),(4,16,'brazier',0),(4,20,'pillar_broken',0),(11,20,'pillar',0),(9,16,'pillar_root',0),
 (3,5,'memory',0),(12,5,'memory',0),(3,10,'pillar_broken',0),(12,10,'memory',0),(6,7,'brazier',0),(10,7,'brazier',0),
 (18,5,'tablet',0),(21,5,'pillar_root',0),(27,5,'tablet',0),(18,10,'root',0),(21,9,'brazier',0),(26,10,'root',1),
 (19,17,'pillar',0),(26,16,'brazier',0),(33,17,'pillar_root',0),(19,24,'pillar_root',1),(26,25,'pillar',0),(33,24,'brazier',0),(22,20,'pillar_broken',0),(33,20,'pillar_broken',1)]}
def inp(p,x,y):
    c=False; j=len(p)-1
    for i in range(len(p)):
        if (p[i][1]>y)!=(p[j][1]>y) and x<(p[j][0]-p[i][0])*(y-p[i][1])/(p[j][1]-p[i][1])+p[i][0]: c=not c
        j=i
    return c
for n,P in PS.items():
    M=[list(l.rstrip('\n')) for l in open(f'/home/claude/repo/Assets/_Project/Data/Maps/level{n}.txt')]; W=max(map(len,M)); M=[r+['.']*(W-len(r)) for r in M]; cells=[(x,y) for y,r in enumerate(M) for x in range(W)]
    old=[c for c in cells if M[c[1]][c[0]]=='X']; zn=lambda x,y:next((M[y][x+d] for d in (1,-1,2,-2,3,-3) if 0<=x+d<W and M[y][x+d] in '0123'),'?')
    zo=Counter(zn(*c) for c in old)
    for x,y in old: M[y][x]=zn(x,y)
    print(f'== 第 {n} 關　壓到特殊格',[(x,y,M[y][x]) for x,y,_,_ in P if M[y][x] not in '0123']); zc=Counter(M[y][x] for x,y,_,_ in P)
    for x,y,_,_ in P: M[y][x]='X'
    pits=json.load(open(f'l{n}/anim.json')).get('pits',[]); hit=lambda x,y,m=.35:any(inp(p,(x*2+1+a)*100,(y*2+1.4+b)*100) for p in pits for a in (-m,0,m) for b in (-m,0,m))
    free=lambda x,y:M[y][x] not in '#.X'; s=next(c for c in cells if M[c[1]][c[0]]=='P'); q=deque([s]); seen={s}
    while q:
        x,y=q.popleft()
        for t in ((x+1,y),(x-1,y),(x,y+1),(x,y-1)):
            if free(*t) and t not in seen and not hit(*t): seen.add(t); q.append(t)
    near=lambda x,y:any(M[y+b][x+a]=='X' for a in (-1,0,1) for b in (-1,0,1) if y+b<len(M) and x+a<W)
    print('走不到',[c for c in cells if free(*c) and c not in seen and not hit(*c)],'閘門擋',[c for c in cells if M[c[1]][c[0]]=='G' and near(*c)],'出生點旁掩體',[(M[y][x],x,y) for x,y in cells if M[y][x] in 'abcBefg' and near(x,y)],'洞裡',[(M[y][x],x,y) for x,y in cells if M[y][x] in 'abcBefgPXG' and hit(x,y,.6)])
    print('原',sorted(zo.items()),sum(zo.values()),'新',sorted(zc.items()),len(P)); open(f'l{n}/level{n}_theme.txt','w').write('\n'.join(''.join(r) for r in M)+'\n'); json.dump(P,open(f'l{n}/covers.json','w'))
