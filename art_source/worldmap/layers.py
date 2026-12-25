# 用法：python3 layers.py 輸出資料夾　（需要 playwright 與 Chrome）
import sys,json,os,io
from PIL import Image
from playwright.sync_api import sync_playwright
out=sys.argv[1];os.makedirs(out,exist_ok=True);H=os.path.dirname(os.path.abspath(__file__))
with sync_playwright() as p:
    b=p.chromium.launch(executable_path='/usr/bin/google-chrome');pg=b.new_page(viewport={'width':2400,'height':1440})
    pg.set_content('<body style="margin:0;background:transparent"><div id=r></div>');pg.add_script_tag(content=open(H+'/map.js').read()+';window.G={LAYERS,FIX,L,DEFS}')
    rects={}
    def shot(n,x,y,w,h):
        pg.evaluate("([n,x,y,w,h])=>{r.innerHTML=`<svg xmlns='http://www.w3.org/2000/svg' style='display:block' width='${w}' height='${h}' viewBox='${x} ${y} ${w} ${h}' font-family=\"'Noto Sans CJK TC'\">${G.DEFS}${G.LAYERS[n]()}</svg>`}",[n,x,y,w,h])
        return Image.open(io.BytesIO(pg.screenshot(omit_background=True,clip=dict(x=0,y=0,width=w,height=h)))).convert('RGBA')
    for n in pg.evaluate('Object.keys(G.LAYERS)'):
        f=pg.evaluate('n=>G.FIX[n]||null',n)
        if f: x,y,w,h=f;im=shot(n,*f)
        else:
            boxes=[]
            for ox in(-840,1000):
                im=shot(n,ox,-20,2400,1440);bb=im.getbbox()
                if bb:boxes.append((bb[0]+ox,bb[1]-20,bb[2]+ox,bb[3]-20))
            x=min(q[0] for q in boxes)-2;y=min(q[1] for q in boxes)-2;x2=max(q[2] for q in boxes)+2;y2=max(q[3] for q in boxes)+2
            w=-(-(x2-x)//4)*4;h=-(-(y2-y)//4)*4;im=shot(n,x,y,w,h)
        if n.startswith('base'):im=im.convert('RGB')
        im.save(f'{out}/{n}.png');rects[n]=[x,y,w,h]
    json.dump(dict(rects=rects,levels=pg.evaluate("G.L.map(l=>({c:l.c,p:l.p,z:l.z.map(z=>[z[0],z[1]]),lock:l.lock}))")),open(H+'/layers.json','w'))
    b.close()
print({k:v for k,v in rects.items()})
