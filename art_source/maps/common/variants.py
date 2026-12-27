"""掩體變化款：換色，以及被神經電纜接管的版本。"""
from PIL import Image
import subprocess,random
from covers import K,l,N,glow,rim
op=lambda n:Image.open(f'cover/{n}.png').convert('RGBA')
def hue(n,out,lo,hi,d,ks=1.0,kv=1.0):
    """只換 lo–hi 度之間、不是霓虹光的顏色。"""
    import numpy as np
    a=op(n); al=a.split()[3]; m=np.asarray(a.convert('RGB').convert('HSV')).astype('f4').copy(); h=m[...,0]*360/255
    k=(h>=lo)&(h<=hi)&(m[...,1]<195); m[...,0][k]=((h[k]+d)%360)*255/360; m[...,1][k]*=ks; m[...,2][k]*=kv
    r=Image.fromarray(np.clip(m,0,255).astype('u1'),'HSV').convert('RGB'); r.putalpha(al); r.save(f'cover/{out}.png')
hue('car','car_teal',235,300,-82,.95); hue('car','car_red',235,300,92,1.05,.95); hue('container','container_rust',186,218,-178,1.0,.95); hue('container','container_violet',186,218,60,.85)
def neural(n,out,paths,nodes):
    b=''.join(l(p,K,26)+l(p,'#6a3aa0',17)+l(p,'#c48af0',4) for p in paths)+N(''.join(f'<circle cx="{x}" cy="{y}" r="17" fill="#ff5fb0" stroke="{K}" stroke-width="7"/><circle cx="{x}" cy="{y}" r="6" fill="#ffe0f4"/>' for x,y in nodes))
    open('t.svg','w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512" width="512" height="512"><defs>{rim("r","#c45fc0",3,8,.5)}{glow("g",6)}</defs><g filter="url(#r)">{b}</g></svg>')
    subprocess.run(['rsvg-convert','t.svg','-o','t.png'],check=True); a=op(n); a.alpha_composite(Image.open('t.png').convert('RGBA')); a.save(f'cover/{out}.png')
neural('car','car_neural',['M40 440Q70 330 130 250T300 130','M300 130Q400 190 430 300T480 440','M130 250Q220 300 330 340T430 300'],[(130,250),(300,130),(430,300),(330,340)])
neural('container_violet','container_neural',['M30 450Q40 330 110 250T230 110','M230 110Q350 150 380 280T490 440','M110 250Q220 330 300 350T380 280','M300 350Q300 410 250 450'],[(110,250),(230,110),(380,280),(300,350)])
N_=['car_teal','car_red','container_rust','container_violet','car_neural','container_neural']; o=Image.new('RGBA',(1536,1024),'#1c2036')
for i,n in enumerate(N_): o.alpha_composite(op(n),(i%3*512,i//3*512))
o.convert('RGB').resize((1080,720)).save('/tmp/v.png')
