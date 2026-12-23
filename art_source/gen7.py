"""守關者腳下的封印（P3）：壓扁成橢圓，看起來貼在地上。"""
src=open('gen4.py').read();exec(src[:src.index('# ================= 1 釣魚包')])
c=256;ry=.5
pt=lambda r,t:(c+r*math.cos(math.radians(t)),128+r*ry*math.sin(math.radians(t)))
pl=lambda r,n,o:' '.join('%.1f,%.1f'%pt(r,o+360*k/n) for k in range(n))
el=lambda r,w,o=1,x='':f'<ellipse cx="{c}" cy="128" rx="{r}" ry="{r*ry}" fill="none" stroke="#ffd45a" stroke-width="{w}" opacity="{o}" {x}/>'
tick=''.join('<path d="M%.1f %.1fL%.1f %.1f" stroke="#fff2c0" stroke-width="%d"/>'%(*pt(206,t),*pt(222 if t%30 else 232,t),3 if t%30 else 6) for t in range(0,360,10))
node=''.join('<ellipse cx="%.1f" cy="%.1f" rx="13" ry="7.5" fill="#2a1a08" stroke="#ffe9a0" stroke-width="4"/>'%pt(168,t) for t in range(45,360,90))
b=f'<ellipse cx="{c}" cy="128" rx="226" ry="113" fill="url(#h)"/>'+F_(el(236,7)+el(200,3,.8)+f'<polygon points="{pl(168,4,45)}" fill="none" stroke="#ffb02e" stroke-width="6"/><polygon points="{pl(168,4,0)}" fill="none" stroke="#ffb02e" stroke-width="3" opacity=".7"/>')+el(120,3,.6,'stroke-dasharray="18 10"')+tick+node
defs=rg('h',(0,'#ffb02e',.32),(.7,'#ffb02e',.1),(1,'#ffb02e',.22))+glow('g',4)
open('svg/guardian_sigil.svg','w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 256" width="512" height="256"><defs>{defs}</defs>{b}</svg>')
import subprocess
subprocess.run(['rsvg-convert','-w','512','-h','256','svg/guardian_sigil.svg','-o',f'{OUT}/Combat/guardian_sigil.png'],check=True)
