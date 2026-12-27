"""把岔路房間加進原版地圖（定義取自「環境障礙物可行性」對話的 routes.py）：4 地板、i 出生點、R 岔路門、T 傳送點。"""
R={1:dict(rooms=[(28,13,14,6)],doors=[(27,14,'v'),(37,12,'h')],spawns=[(30,13),(33,18),(37,18),(40,13),(41,17),(33,13)]),
2:dict(rooms=[(27,2,13,8)],doors=[(26,5,'v'),(33,10,'h')],spawns=[(28,2),(32,2),(38,3),(39,8),(33,6),(29,9)]),
3:dict(rooms=[(18,14,10,10),(19,4,6,10)],doors=[(17,22,'v'),(18,6,'v')],spawns=[(19,15),(26,15),(26,22),(22,23),(24,17),(23,11),(20,12)]),
4:dict(rooms=[(32,10,11,10)],doors=[(31,14,'v')],spawns=[(33,10),(37,10),(42,11),(42,18),(37,19),(33,19)],portal=(41,15))}
COV={1:[(31,15,'container_rust',0),(34,15,'container',0),(36,16,'car_teal',0),(39,15,'container_violet',1),(31,17,'barrier',0)],
2:[(30,4,'rack_broken',0),(30,7,'crates',0),(35,4,'rack_broken',1),(36,7,'tank',0),(32,8,'rack',0)],
3:[(21,17,'cooler_broken',0),(24,20,'battery',0),(21,21,'valve',0),(21,9,'cooler_broken',1),(22,7,'battery',1)],
4:[(35,12,'crystal_violet',0),(35,17,'pod_broken',0),(39,12,'monolith',0),(39,17,'crystal',0)]}
def add(n,rows):
    r=R[n]; W=max(max(map(len,rows)),max(x+w for x,y,w,h in r['rooms'])+1); H=max(len(rows),max(y+h for x,y,w,h in r['rooms'])+1); M=[list(x.ljust(W,'.')) for x in rows]+[['.']*W for _ in range(H-len(rows))]
    for x,y,w,h in r['rooms']:
        for b in range(y,y+h):
            for a in range(x,x+w): assert M[b][a] in '.#',(n,a,b,M[b][a]); M[b][a]='4'
    for x,y,w,h in r['rooms']:
        for b in range(y-1,y+h+1):
            for a in range(x-1,x+w+1):
                if M[b][a]=='.': M[b][a]='#'
    for x,y,k in r['doors']:
        for i in (0,1): a,b=(x,y+i) if k=='v' else (x+i,y); assert M[b][a]=='#',(n,a,b,M[b][a]); M[b][a]='R'
    for x,y in r['spawns']: assert M[y][x]=='4'; M[y][x]='i'
    if 'portal' in r: x,y=r['portal']; M[y][x]='T'
    return [''.join(q) for q in M]
