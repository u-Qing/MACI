"""特效圖共用的畫法（粗黑外框、代表色發光邊、硬邊陰影、數據方塊）。gen_enemyfx.py 使用。需要 rsvg-convert。"""
import json, math, os, random, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
K = '#0a0f22'; TAU = math.tau; META = {}; JOBS = []
rd = random.Random(7)
def pt(cx, cy, r, a): a = math.radians(a); return cx + r * math.cos(a), cy + r * math.sin(a)
def poly(cx, cy, r, n, rot=0): return ' '.join('%.1f,%.1f' % pt(cx, cy, r, rot + 360 * k / n) for k in range(n))
def star(cx, cy, r1, r2, n, rot=0, jit=0): return ' '.join('%.1f,%.1f' % pt(cx, cy, (r1 if k % 2 == 0 else r2) * (1 + rd.uniform(-jit, jit)), rot + 180 * k / n) for k in range(n * 2))
def lg(i, *st, v=True): return f'<linearGradient id="{i}" x1="0" y1="0" x2="{0 if v else 1}" y2="{1 if v else 0}">' + ''.join(f'<stop offset="{o}" stop-color="{c}"/>' for o, c in st) + '</linearGradient>'
def rg(i, *st): return f'<radialGradient id="{i}">' + ''.join(f'<stop offset="{o}" stop-color="{c}" stop-opacity="{a}"/>' for o, c, a in st) + '</radialGradient>'
def rgu(i, cx, cy, r, *st): return f'<radialGradient id="{i}" gradientUnits="userSpaceOnUse" cx="{cx}" cy="{cy}" r="{r}">' + ''.join(f'<stop offset="{o}" stop-color="{c}" stop-opacity="{a}"/>' for o, c, a in st) + '</radialGradient>'
def rim(i, c, d=2.5, b=7, op=.75): return f'<filter id="{i}" x="-20%" y="-20%" width="140%" height="140%"><feMorphology in="SourceAlpha" operator="dilate" radius="{d}" result="m"/><feFlood flood-color="{c}"/><feComposite in2="m" operator="in" result="o"/><feGaussianBlur in="o" stdDeviation="{b}" result="h"/><feComponentTransfer in="h" result="h2"><feFuncA type="linear" slope="{op}"/></feComponentTransfer><feMerge><feMergeNode in="h2"/><feMergeNode in="o"/><feMergeNode in="SourceGraphic"/></feMerge></filter>'
def glow(i, b=4): return f'<filter id="{i}" filterUnits="userSpaceOnUse" x="-1100" y="-1100" width="2600" height="2600"><feGaussianBlur stdDeviation="{b}" result="h"/><feMerge><feMergeNode in="h"/><feMergeNode in="h"/><feMergeNode in="SourceGraphic"/></feMerge></filter>'
F = lambda b, g='g': f'<g filter="url(#{g})">{b}</g>'
S = lambda w=5: f'stroke="{K}" stroke-width="{w}" stroke-linejoin="round"'
def put(name, w, h, units, defs, body, scale=1, pivot=(.5, .5), rotate=False, tint=False, frames=None):
    """units：這張圖的寬在遊戲裡是幾單位。"""
    s = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{int(w*scale)}" height="{int(h*scale)}"><defs>{defs}</defs>{body}</svg>'; JOBS.append((name, s, int(w * scale), int(h * scale)))
    base = name.rsplit('_', 1)[0] if frames else name
    META[base] = dict(units=[units, round(units * h / w, 3)], ppu=round(w * scale / units, 2), pivot=list(pivot), frames=frames or 1, rotate=rotate, tint=tint)
def frames(name, n, fn, w, h, units, **k):
    for i in range(n): d, b = fn((i + .5) / n, i); put(f'{name}_{i}', w, h, units, d, b, frames=n, **k)
def arc(cx, cy, r, a0, a1): x0, y0 = pt(cx, cy, r, a0); x1, y1 = pt(cx, cy, r, a1); return f'M{x0:.1f} {y0:.1f}A{r:.1f} {r:.1f} 0 {int(abs(a1-a0)>180)} {int(a1>a0)} {x1:.1f} {y1:.1f}'
def sector(cx, cy, r0, r1, a0, a1):
    x0, y0 = pt(cx, cy, r1, a0); x1, y1 = pt(cx, cy, r1, a1); x2, y2 = pt(cx, cy, r0, a1); x3, y3 = pt(cx, cy, r0, a0); b = int(abs(a1 - a0) > 180)
    return f'M{x0:.1f} {y0:.1f}A{r1:.1f} {r1:.1f} 0 {b} 1 {x1:.1f} {y1:.1f}L{x2:.1f} {y2:.1f}' + (f'A{r0:.1f} {r0:.1f} 0 {b} 0 {x3:.1f} {y3:.1f}' if r0 > .5 else '') + 'Z'
def bolt(x0, y0, x1, y1, n=6, amp=14):
    nx, ny = -(y1 - y0), x1 - x0; L = math.hypot(nx, ny) or 1
    return 'M' + 'L'.join(f'{x0+(x1-x0)*i/n+nx/L*o:.1f} {y0+(y1-y0)*i/n+ny/L*o:.1f}' for i in range(n + 1) for o in [rd.uniform(-amp, amp) if 0 < i < n else 0])
def zap(d, c, w=6): return f'<path d="{d}" fill="none" stroke="{K}" stroke-width="{w+7}" stroke-linejoin="round" stroke-linecap="round"/>' + F(f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"/>') + f'<path d="{d}" fill="none" stroke="#fff" stroke-width="{w*.45:.1f}" stroke-linejoin="round" stroke-linecap="round"/>'
def bits(cx, cy, r0, r1, n, cols, s=(8, 18), a0=0, a1=360, op=1.):
    """邊緣的數據方塊。"""
    o = ''
    for _ in range(n): x, y = pt(cx, cy, rd.uniform(r0, r1), rd.uniform(a0, a1)); z = rd.uniform(*s); o += f'<rect x="{x-z/2:.1f}" y="{y-z/2:.1f}" width="{z:.1f}" height="{z:.1f}" fill="{rd.choice(cols)}" stroke="{K}" stroke-width="2.5" opacity="{op:.2f}"/>'
    return o
def ringburst(cx, cy, R0, R1, p, c, c2, spikes=14, w=34):
    """爆開的一格：前期亮、實心，後期變細、碎成方塊。"""
    r = R0 + (R1 - R0) * (1 - (1 - p) ** 2.2); ww = w * (1 - p) ** .7 + 4; o = ''
    if p < .45: o += f'<polygon points="{star(cx, cy, r*1.0, r*.62, spikes, rd.uniform(0,20), .1)}" fill="{c2}" {S(6)}/><polygon points="{star(cx, cy, r*.72, r*.46, spikes, 8, .1)}" fill="{c}"/><circle cx="{cx}" cy="{cy}" r="{r*.4:.1f}" fill="#fff"/>'
    o += f'<circle cx="{cx}" cy="{cy}" r="{r:.1f}" fill="none" stroke="{K}" stroke-width="{ww+8:.1f}"/>' + F(f'<circle cx="{cx}" cy="{cy}" r="{r:.1f}" fill="none" stroke="{c}" stroke-width="{ww:.1f}"/>') + f'<circle cx="{cx}" cy="{cy}" r="{r+ww*.16:.1f}" fill="none" stroke="#fff" stroke-width="{ww*.32:.1f}" opacity="{1-p*.6:.2f}"/>'
    return o + bits(cx, cy, r * .75, min(R1 * 1.06, r * 1.12), int(6 + 16 * p), [c, c2, '#fff'], (7, 20 - 8 * p))
def orb(name, c1, c2, dark, inner, units=.9, tail=''): put(name, 128, 128, units, rg('h', (0, c2, .95), (.45, c2, .55), (1, c2, 0)) + rg('c', (0, '#fff', 1), (.45, '#fff', 1), (.8, c1, 1), (1, c2, 1)) + glow('g', 3), f'{tail}<circle cx="64" cy="64" r="62" fill="url(#h)"/><circle cx="64" cy="64" r="34" fill="url(#c)"/><circle cx="64" cy="64" r="35" fill="none" stroke="{dark}" stroke-width="4.5"/>{inner}')

def finish(out, manifest):
    os.makedirs(out, exist_ok=True); tmp = os.path.abspath(os.path.join(out, '..', '_svg')); os.makedirs(tmp, exist_ok=True)
    def one(j):
        n, s, w, h = j; f = f'{tmp}/{n}.svg'; open(f, 'w').write(s); r = subprocess.run(['rsvg-convert', '-w', str(w), '-h', str(h), f, '-o', f'{out}/{n}.png'], capture_output=True, text=True)
        if r.returncode: print(n, r.stderr[:300])
    with ThreadPoolExecutor(8) as ex: list(ex.map(one, JOBS))
    json.dump(META, open(f'{out}/{manifest}', 'w'), ensure_ascii=False, indent=1); print(len(JOBS), '張圖、', len(META), '種特效 →', out)
