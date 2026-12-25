"""擴充版：五隻 Boss 的普通攻擊與技能特效（claude/Boss技能設計.md）。畫法與 gen.py、gen4.py 相同：粗黑外框、代表色發光邊、硬邊兩段陰影、邊緣碎成數據方塊。
用法（需要 rsvg-convert）：python3 gen_bossfx.py [輸出資料夾]，預設 ../Assets/_Project/Resources/BossFx
有方向的圖一律朝右（0 度）。每張圖的世界尺寸、軸心、影格數寫在 bossfx.json。"""
import json, math, os, random, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Resources/BossFx')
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

# ================= 共用：地面預告（白色，程式染色） =================
hatch = '<pattern id="p" width="26" height="26" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="11" height="26" fill="#fff" opacity=".42"/></pattern>'
def tele(name, d, edge, w=512, h=512, units=2, **k): put(name, w, h, units, hatch + glow('g', 5), f'<path d="{d}" fill="{K}" opacity=".38"/><path d="{d}" fill="#fff" opacity=".18"/><path d="{d}" fill="url(#p)"/><path d="{edge}" fill="none" stroke="{K}" stroke-width="19" stroke-linejoin="round" opacity=".85"/>' + F(f'<path d="{edge}" fill="none" stroke="#fff" stroke-width="7" stroke-linejoin="round"/>'), tint=True, **k)
circ = lambda r: f'M{256-r} 256a{r} {r} 0 1 0 {2*r} 0a{r} {r} 0 1 0 {-2*r} 0Z'
tele('tele_circle', circ(246), circ(244), units=2)
tele('tele_arc140', sector(256, 256, 0, 246, -70, 70), sector(256, 256, 0, 243, -70, 70), units=2, rotate=True)
tele('tele_half', sector(256, 256, 0, 246, -90, 90), sector(256, 256, 0, 243, -90, 90), units=2, rotate=True)
tele('tele_quarter', sector(256, 256, 0, 246, -90, 0), sector(256, 256, 0, 243, -90, 0), units=2, rotate=True)
tele('tele_ring', circ(246) + f'M{256-120} 256a120 120 0 1 1 240 0a120 120 0 1 1 -240 0Z', circ(243) + circ(122), units=2)
put('tele_lane', 512, 128, 4, hatch + glow('g', 4), f'<rect x="0" y="4" width="512" height="120" fill="{K}" opacity=".5"/><rect x="0" y="8" width="512" height="112" fill="#fff" opacity=".18"/>' + ''.join(f'<path d="M{x} 22l34 42-34 42h26l34-42-34-42z" fill="#fff" opacity="{.55+.2*(i%2)}"/>' for i, x in enumerate(range(24, 500, 82))) + F('<path d="M0 10H512M0 118H512" stroke="#fff" stroke-width="6"/>'), pivot=(0, .5), rotate=True, tint=True)

# ================= 1 神經元核心：藍、青、橘 =================
A, B, C = '#5fe0ff', '#2f6bff', '#ffb04a'
orb('neuro_bullet_wave', '#a8f2ff', B, '#0c1f66', f'<path d="M42 64q11-26 22 0t22 0" fill="none" stroke="#1440c8" stroke-width="8" stroke-linecap="round"/>')
def sweep(p, i):
    """一條樹突從 Boss 甩出來：根部先走、尖端落後，後面拖一片漸淡的掃過範圍。"""
    a1 = (-48, 0, 44, 70)[i]; a0 = (-70, -62, -30, 12)[i]; f = (1, 1, 1, .55)[i]; d = glow('g', 5) + rgu('w', 256, 256, 246, (.2, B, 0), (.62, B, .75), (1, A, .95)); o = ''
    n = 9; st = (a1 - a0) / n
    for k in range(n): o += f'<path d="{sector(256, 256, 60, 242, a0 + st * k - .12, a0 + st * (k + 1))}" fill="url(#w)" opacity="{(.08 + .8 * ((k + 1) / n) ** 1.6) * f:.2f}"/>'
    for r, w in ((238, 7), (188, 4)): o += F(f'<path d="{arc(256, 256, r, a0 + (a1 - a0) * .3, a1)}" fill="none" stroke="{A}" stroke-width="{w}" stroke-linecap="round" opacity="{f}"/>')
    q = [pt(256, 256, 26 + 197 * t, a1 + 26 * (1 - t) ** 1.5 + 7 * math.sin(t * 9)) for t in [k / 16 for k in range(17)]]
    limb = lambda g, c, extra='': ''.join(f'<path d="M{q[k][0]:.1f} {q[k][1]:.1f}L{q[k+1][0]:.1f} {q[k+1][1]:.1f}" stroke="{c}" stroke-width="{(27 - 1.1 * k) * g[0] + g[1]:.1f}" stroke-linecap="round" {extra}/>' for k in range(16))
    tw = ''
    for k, s in ((5, 1), (8, -1), (11, 1)): x, y = q[k]; b = math.degrees(math.atan2(q[k + 1][1] - y, q[k + 1][0] - x)) + 48 * s; e = pt(x, y, 34, b); tw += f'<path d="M{x:.0f} {y:.0f}L{e[0]:.0f} {e[1]:.0f}" stroke="{K}" stroke-width="17" stroke-linecap="round"/><path d="M{x:.0f} {y:.0f}L{e[0]:.0f} {e[1]:.0f}" stroke="#4f8dff" stroke-width="8" stroke-linecap="round"/><circle cx="{e[0]:.0f}" cy="{e[1]:.0f}" r="8" fill="{C}" {S(4)}/>'
    tx, ty = q[16]; o += tw + limb((1, 9), K) + F(limb((1, 0), '#2f6bff')) + limb((.34, 0), '#c8f6ff')
    return d, f'<g opacity="{1 if i < 3 else .7}">{o}</g>' + F(f'<polygon points="{star(tx, ty, 27 if i < 3 else 18, 11, 8, a1)}" fill="{C}" {S(5)}/>') + f'<circle cx="{tx:.0f}" cy="{ty:.0f}" r="9" fill="#fff"/>' + bits(256, 256, 170, 244, 4 + 4 * i, [A, B, '#1c3fa8'], (8, 17), a0 - 6 * i, a0 + 22)
frames('neuro_sweep', 4, sweep, 512, 512, 7.3, rotate=True)
put('neuro_synapse_mark', 256, 256, 2.9, glow('g', 4) + rg('h', (0, B, .5), (.75, B, .2), (1, B, 0)), '<circle cx="128" cy="128" r="124" fill="url(#h)"/>' + F(f'<circle cx="128" cy="128" r="112" fill="none" stroke="{A}" stroke-width="6" stroke-dasharray="30 14"/>') + ''.join(f'<g transform="rotate({a} 128 128)"><path d="M128 74q-7-22 2-40" stroke="{K}" stroke-width="13" fill="none" stroke-linecap="round"/><path d="M128 74q-7-22 2-40" stroke="{A}" stroke-width="6" fill="none" stroke-linecap="round"/><circle cx="130" cy="32" r="8" fill="{C}" {S(4)}/></g>' for a in range(0, 360, 60)) + f'<circle cx="128" cy="128" r="50" fill="{B}" {S(6)}/><circle cx="128" cy="128" r="29" fill="{A}"/>' + F('<circle cx="128" cy="128" r="14" fill="#fff"/>'))
def syn(p, i): return glow('g', 5), ringburst(128, 128, 54, 116, p, A, B, 9, 18) + ''.join(zap(bolt(*pt(128, 128, 16 + 50 * p, a), *pt(128, 128, 112, a + rd.uniform(-16, 16)), 4, 11), '#fff' if k % 3 else C, 5 * (1 - p) + 2) for k, a in enumerate(range(i * 17, 360 + i * 17, 60)))
frames('neuro_synapse_hit', 4, syn, 256, 256, 3.2)
put('neuro_descent_mark', 256, 256, 4.2, glow('g', 4), F(f'<circle cx="128" cy="128" r="118" fill="{B}" fill-opacity=".22" stroke="{A}" stroke-width="6"/>') + ''.join(f'<path d="M{128-w} {y}L128 {y+w*.62:.0f} {128+w} {y}v-20L128 {y+w*.62-20:.0f} {128-w} {y-20}z" fill="{c}" {S(5)}/>' for w, y, c in ((70, 70, B), (50, 118, A), (30, 158, '#fff'))) + F(f'<circle cx="128" cy="196" r="9" fill="{C}"/>'))
frames('neuro_descent_hit', 4, lambda p, i: (glow('g', 5), ringburst(192, 192, 80, 178, p, A, B, 12, 34) + ''.join(zap(bolt(*pt(192, 192, 60, a), *pt(192, 192, 176, a), 5, 10), A, 5 * (1 - p) + 1.5) for a in range(15 + i * 11, 375 + i * 11, 72))), 384, 384, 4.4)
def node(br):
    d = lg('b', (0, '#4f8dff'), (.5, '#1c3fa8'), (1, '#0a1a50')) + rim('r', A if not br else '#4a5a88') + glow('g', 5)
    hexa = f'<polygon points="{poly(128,128,72,6,30)}" fill="url(#b)" {S(7)}/><polygon points="{poly(128,128,72,6,30)}" fill="none" stroke="{A if not br else "#5a6a98"}" stroke-width="3" opacity=".7"/>'
    leg = ''.join(f'<g transform="rotate({a} 128 128)"><path d="M128 58V20" stroke="{K}" stroke-width="18" stroke-linecap="round"/><path d="M128 58V22" stroke="{"#4f8dff" if not br else "#46527c"}" stroke-width="8" stroke-linecap="round"/><circle cx="128" cy="20" r="10" fill="{C if not br else "#46527c"}" {S(4)}/></g>' for a in (range(0, 360, 60) if not br else (0, 120, 240, 300)))
    core = (f'<circle cx="128" cy="128" r="36" fill="{K}"/>' + F(f'<circle cx="128" cy="128" r="25" fill="{A}"/><circle cx="128" cy="128" r="11" fill="#fff"/>')) if not br else f'<circle cx="128" cy="128" r="36" fill="{K}"/><path d="M84 92l30 26-10 22 34 14 6 34M172 84l-26 30 18 16-12 30" fill="none" stroke="{K}" stroke-width="9"/><path d="M84 92l30 26-10 22 34 14 6 34" fill="none" stroke="{A}" stroke-width="2.5" opacity=".7"/>'
    return d, f'<g filter="url(#r)">{leg}{hexa}</g>{core}' + (bits(128, 128, 80, 112, 9, ['#1c3fa8', '#4f8dff', A], (9, 20)) if br else '')
for n, b in (('neuro_node', 0), ('neuro_node_broken', 1)): put(n, 256, 256, 1.5, *node(b))
put('neuro_link', 512, 64, 4, glow('g', 4), f'<path d="M0 32H512" stroke="{K}" stroke-width="20"/><path d="M0 32H512" stroke="{B}" stroke-width="11"/>' + F(f'<path d="M0 32H512" stroke="{A}" stroke-width="4" stroke-dasharray="26 38"/>'), pivot=(0, .5), rotate=True)
put('neuro_pulse', 256, 128, 1.6, glow('g', 6) + rgu('h', 176, 64, 74, (0, A, .9), (1, B, 0)), '<circle cx="176" cy="64" r="74" fill="url(#h)"/>' + ''.join(zap(bolt(170, 64, 14, 64 + o, 6, 13), A, 6) for o in (-26, 0, 26)) + f'<polygon points="{star(182,64,56,23,8,0)}" fill="{C}" {S(6)}/>' + F('<circle cx="182" cy="64" r="22" fill="#fff"/>'), pivot=(.7, .5), rotate=True)

# ================= 2 加密勒索母體：深紅、金 =================
A, B, C = '#ff4d6d', '#c0103c', '#ffc93c'
padlock = lambda x, y, s, body=C, open_=False: f'<g transform="translate({x} {y}) scale({s})"><path d="M-24 -6v-22a24 24 0 0 1 48 0{"" if open_ else "v22"}" fill="none" stroke="{K}" stroke-width="20"/><path d="M-24 -6v-22a24 24 0 0 1 48 0{"" if open_ else "v22"}" fill="none" stroke="#e9eefc" stroke-width="10"/><rect x="-38" y="-8" width="76" height="58" rx="9" fill="{body}" {S(7)}/><rect x="-38" y="24" width="76" height="26" rx="9" fill="{K}" opacity=".22"/><path d="M0 10a9 9 0 0 1 5 16l4 14h-18l4-14a9 9 0 0 1 5-16z" fill="{K}"/></g>'
sq = lambda c1, c2, ic: (rg('h', (0, c2, .9), (.5, c2, .45), (1, c2, 0)) + lg('b', (0, '#ffffff'), (.35, c1), (1, c2)), f'<circle cx="64" cy="64" r="62" fill="url(#h)"/><rect x="31" y="31" width="66" height="66" rx="10" fill="url(#b)" stroke="#4a0418" stroke-width="6"/>{ic}')
put('ransom_bullet_block', 128, 128, .8, *sq('#ff9db0', '#ff2f5a', '<path d="M50 50h12v12H50zM68 50h12v12H68zM50 68h12v12H50zM68 68h12v12H68z" fill="#4a0418"/>'))
put('ransom_bullet_wall', 128, 128, .9, *sq('#ffe28a', '#ff4a2a', padlock(64, 60, .52, '#fff3c4')))
def chainimg():
    d = lg('gd', (0, '#fff0b8'), (.5, C), (1, '#a86a00')) + rim('r', A, 2, 5) + glow('g', 4); o = ''
    for i, x in enumerate(range(34, 560, 44)): o += f'<rect x="{x-30}" y="{44 if i%2 else 34}" width="60" height="{40 if i%2 else 60}" rx="{20 if i%2 else 28}" fill="none" stroke="{K}" stroke-width="22"/><rect x="{x-30}" y="{44 if i%2 else 34}" width="60" height="{40 if i%2 else 60}" rx="{20 if i%2 else 28}" fill="none" stroke="url(#gd)" stroke-width="11"/>'
    hook = f'<path d="M566 64l40-44 92 44-92 44z" fill="{A}" {S(8)}/><path d="M566 64l40-44 92 44z" fill="#ff9db0" opacity=".55"/><path d="M604 64h54" stroke="#fff" stroke-width="7" stroke-linecap="round"/>'; return d, f'<g filter="url(#r)">{o}{hook}</g>'
put('ransom_chain', 704, 128, 5.5, *chainimg(), pivot=(0, .5), rotate=True)
def lockmark(al): c = '#ffffff' if al else A; return glow('g', 5) + rim('r', A if not al else '#fff', 3, 8), F(f'<polygon points="{poly(128,128,112,8,22.5)}" fill="{B}" fill-opacity="{.5 if al else .3}" stroke="{c}" stroke-width="8"/>') + ''.join(f'<path transform="rotate({a} 128 128)" d="M112 24h32l-16 18z" fill="{c}"/>' for a in (0, 90, 180, 270)) + f'<g filter="url(#r)">{padlock(128,122,1.25, C if not al else "#ff5a6a")}</g>'
put('ransom_lock', 256, 256, 2.2, *lockmark(0)); put('ransom_lock_alert', 256, 256, 2.2, *lockmark(1))
def lburst(p, i): return glow('g', 5), ringburst(192, 192, 70, 176, p, A, B, 10, 34) + ''.join(f'<g transform="rotate({a+i*13} 192 192) translate({192+60+110*p:.0f} 192) rotate({i*40+a})"><rect x="-19" y="-11" width="38" height="22" rx="11" fill="none" stroke="{K}" stroke-width="15"/><rect x="-19" y="-11" width="38" height="22" rx="11" fill="none" stroke="{C}" stroke-width="7"/></g>' for a in range(0, 360, 60))
frames('ransom_lock_burst', 4, lburst, 384, 384, 4)
put('ransom_wave', 1024, 1024, 14, glow('g', 6) + rg('h', (0, A, 0), (.84, A, .04), (.955, A, .4), (1, A, 0)), '<circle cx="512" cy="512" r="510" fill="url(#h)"/>' + ''.join(f'<g transform="rotate({k*7.5} 512 512)"><rect x="{512-(36 if k%2 else 30)}" y="{20 if k%2 else 25}" width="{72 if k%2 else 60}" height="{34 if k%2 else 24}" rx="{17 if k%2 else 12}" fill="none" stroke="{K}" stroke-width="17"/><rect x="{512-(36 if k%2 else 30)}" y="{20 if k%2 else 25}" width="{72 if k%2 else 60}" height="{34 if k%2 else 24}" rx="{17 if k%2 else 12}" fill="none" stroke="{C if k%2 else A}" stroke-width="8.5"/></g>' for k in range(48)) + F(f'<circle cx="512" cy="512" r="452" fill="none" stroke="{A}" stroke-width="5" stroke-dasharray="10 24"/>'))
def keyimg(br):
    d = lg('k', (0, '#fff6c8'), (.45, C), (1, '#b06c00')) + rim('r', '#fff0a0' if not br else '#6a5a3a', 3, 9) + glow('g', 5)
    head = f'<path d="M84 128m-58 0a58 58 0 1 0 116 0a58 58 0 1 0 -116 0M84 128m-25 0a25 25 0 1 1 50 0a25 25 0 1 1 -50 0" fill-rule="evenodd" fill="url(#k)" {S(7)}/>'; shaft = f'<path d="M138 112h96v32h-12v26h-20v-26h-14v18h-20v-18h-30z" fill="url(#k)" {S(7)}/>'
    if br: return d, f'<g filter="url(#r)"><g transform="rotate(-16 84 128) translate(-6 6)">{head}</g><g transform="rotate(20 190 130) translate(12 12)">{shaft}</g></g>' + bits(136, 128, 6, 60, 10, [C, '#fff6c8', A], (8, 18))
    return d, f'<g filter="url(#r)">{head}{shaft}</g>' + F('<path d="M46 100q12-20 34-22" fill="none" stroke="#fff" stroke-width="7" stroke-linecap="round"/>') + f'<circle cx="84" cy="128" r="12" fill="{A}" {S(4)}/>'
for n, b in (('ransom_key', 0), ('ransom_key_broken', 1)): put(n, 256, 256, 1.5, *keyimg(b))
put('ransom_slot_lock', 128, 128, 1, rim('r', A, 2, 5) + glow('g', 3), f'<rect x="6" y="6" width="116" height="116" rx="16" fill="#2a0412" opacity=".78"/><path d="M6 34L94 122M34 6L122 94M6 82L46 122M82 6L122 46" stroke="{A}" stroke-width="7" opacity=".35"/><g filter="url(#r)">{padlock(64,58,.86)}</g>')

# ================= 3 拜占庭崩解體：紫、金、桃 =================
A, B, C = '#c98bff', '#7a2be0', '#ffc23c'; X = '#ff5a9a'
hx = lambda f, s, w, r=30: f'<polygon points="{poly(64,64,r,6,30)}" fill="{f}" stroke="{s}" stroke-width="{w}" stroke-linejoin="round"/>'
put('byz_bullet', 128, 128, .95, rg('h', (0, B, .95), (.45, B, .55), (1, B, 0)) + lg('b', (0, '#ffffff'), (.6, A), (1, '#9a4dff')), '<circle cx="64" cy="64" r="62" fill="url(#h)"/>' + hx('none', '#f0dcff', 16, 37) + hx('url(#b)', '#2a0858', 6, 36) + '<path d="M50 65l10 10 19-22" fill="none" stroke="#2a0858" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>')
put('byz_bullet_fake', 128, 128, .95, glow('g', 2), f'<g opacity=".5">' + hx(A, '#fff', 0, 34).replace('fill="' + A + '"', f'fill="{A}" fill-opacity=".16"') + F(f'<polygon points="{poly(64,64,34,6,30)}" fill="none" stroke="{A}" stroke-width="4" stroke-dasharray="11 8"/>') + f'<path d="M53 53l22 22M75 53l-22 22" stroke="{A}" stroke-width="5" stroke-linecap="round"/></g>')
put('byz_bullet_hold', 128, 128, 1.1, rg('h', (0, C, .5), (1, C, 0)) + lg('b', (0, '#ffffff'), (.6, A), (1, '#9a4dff')) + glow('g', 3), '<circle cx="64" cy="64" r="60" fill="url(#h)"/>' + F(f'<circle cx="64" cy="64" r="50" fill="none" stroke="{C}" stroke-width="6" stroke-dasharray="58 20.5"/>') + hx('none', '#f0dcff', 14, 31) + hx('url(#b)', '#2a0858', 6, 30) + '<path d="M56 52v24M72 52v24" stroke="#2a0858" stroke-width="8" stroke-linecap="round"/>')
def bring(p, i):
    o = f'<path d="M256 14a242 242 0 1 0 .1 0zM256 138a118 118 0 1 1 -.1 0z" fill="{B}" fill-opacity="{.55*(1-p):.2f}" fill-rule="evenodd"/>'; n = 12
    for k in range(n):
        a = k * 360 / n + i * 6; r = 180 + 26 * p; x, y = pt(256, 256, r, a); s = (56 - 26 * p); o += f'<g transform="rotate({a+i*25*(1 if k%2 else -1):.0f} {x:.0f} {y:.0f})"><polygon points="{star(x,y,s,s*.55,4 if k%2 else 3,0,.12)}" fill="{(A,B,C)[k%3]}" {S(6)} opacity="{1-.45*p:.2f}"/></g>'
    for r, w in ((242, 11), (120, 8)): o += F(f'<circle cx="256" cy="256" r="{r-4}" fill="none" stroke="{A if r>200 else C}" stroke-width="{w*(1-.6*p):.1f}"/>')
    return glow('g', 5), o + bits(256, 256, 128, 236, 6 + 8 * i, [A, B, C, '#fff'], (8, 20))
frames('byz_ring', 4, bring, 512, 512, 9.4)
put('byz_beam', 512, 128, 4, glow('g', 7), f'<rect x="0" y="34" width="512" height="60" fill="{K}"/><rect x="0" y="40" width="512" height="48" fill="{B}"/>' + F(f'<rect x="0" y="47" width="512" height="34" fill="{A}"/>') + '<rect x="0" y="55" width="512" height="18" fill="#fff"/>' + ''.join(f'<polygon points="{poly(x,64,13,6,30)}" fill="{C}" {S(4)}/>' for x in range(64, 512, 128)), pivot=(0, .5), rotate=True)
put('byz_beam_split', 256, 256, 2, lg('b', (0, '#ffe9b0'), (1, C)) + rim('r', A, 3, 9) + glow('g', 6), f'<g filter="url(#r)"><polygon points="{poly(128,128,80,6,30)}" fill="{B}" {S(8)}/><polygon points="{poly(128,128,56,6,30)}" fill="url(#b)" {S(6)}/></g><path d="M84 128h38l46-34M122 128l46 34" fill="none" stroke="{K}" stroke-width="16" stroke-linejoin="round" stroke-linecap="round"/>' + F('<path d="M84 128h38l46-34M122 128l46 34" fill="none" stroke="#fff" stroke-width="7" stroke-linejoin="round" stroke-linecap="round"/>'), rotate=True)
for nm, c, dk, sh in (('left', '#3dd6ff', '#083a5c', '<path d="M128 84l50 84H78z"/>'), ('mid', '#ffd23c', '#5c3a00', '<rect x="84" y="86" width="88" height="82" rx="6"/>'), ('right', '#ff6aa8', '#5c0a34', '<circle cx="128" cy="128" r="47"/>')):
    put(f'byz_vote_{nm}', 256, 320, 1.6, lg('b', (0, '#ffffff'), (.25, c), (1, dk)) + rim('r', c, 3, 9) + glow('g', 4), f'<g filter="url(#r)"><rect x="116" y="196" width="24" height="112" rx="8" fill="#d9dff2" {S(7)}/><rect x="36" y="40" width="184" height="172" rx="22" fill="url(#b)" {S(8)}/></g><rect x="54" y="58" width="148" height="136" rx="12" fill="{K}" opacity=".82"/><g fill="{c}" stroke="#fff" stroke-width="7" stroke-linejoin="round">{sh}</g>', pivot=(.5, 0))
put('byz_zone', 256, 256, 4, '', f'<rect width="256" height="256" fill="{X}" opacity=".16"/>' + ''.join(f'<path d="M{x-26} {y-26}l52 52M{x+26} {y-26}l-52 52" stroke="{X}" stroke-width="12" stroke-linecap="round" opacity=".55"/>' for x, y in ((64, 64), (192, 192))) + f'<path d="M192 44v40M172 64h40M64 172v40M44 192h40" stroke="{C}" stroke-width="6" opacity=".45"/>')
def bomb(p, i):
    """被投中的區域：白閃 → 金色尖刺 → 紫色濃煙 → 只剩一圈與六角碎塊。"""
    o = ''; cx = 256
    if i == 0: o = f'<polygon points="{star(cx,cx,168,86,11,5,.14)}" fill="{X}" {S(9)}/><polygon points="{star(cx,cx,124,66,11,12,.12)}" fill="{C}"/><circle cx="256" cy="256" r="62" fill="#fff"/>'
    if i == 1: o = f'<polygon points="{star(cx,cx,212,118,14,3,.13)}" fill="{B}" {S(9)}/><polygon points="{star(cx,cx,172,98,14,10,.12)}" fill="{X}"/><polygon points="{star(cx,cx,132,78,12,0,.1)}" fill="{C}"/><circle cx="256" cy="256" r="72" fill="#fff"/>'
    if i == 2:
        puff = [(*pt(cx, cx, rd.uniform(112, 146), a + rd.uniform(-7, 7)), rd.uniform(34, 62)) for a in range(0, 360, 24)]
        o = ''.join(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r+8:.0f}" fill="{K}"/>' for x, y, r in puff) + ''.join(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.0f}" fill="#4a1a9c"/>' for x, y, r in puff) + ''.join(f'<circle cx="{x-r*.12:.0f}" cy="{y-r*.2:.0f}" r="{r*.72:.0f}" fill="{B}"/>' for x, y, r in puff) + ''.join(f'<path d="{arc(x-r*.1, y-r*.16, r*.52, 190, 285)}" fill="none" stroke="{A}" stroke-width="7" stroke-linecap="round"/>' for x, y, r in puff[::3]) + F(f'<circle cx="256" cy="256" r="84" fill="none" stroke="{X}" stroke-width="8" stroke-dasharray="40 26"/>')
    ring = 150 + 26 * i; w = (30, 24, 14, 7)[i]; o = f'<circle cx="256" cy="256" r="{ring+(0,30,20,8)[i]}" fill="none" stroke="{K}" stroke-width="{w+9}"/>' + F(f'<circle cx="256" cy="256" r="{ring+(0,30,20,8)[i]}" fill="none" stroke="{C}" stroke-width="{w}"/>') + o
    for k in range(4 + 3 * i): x, y = pt(cx, cx, rd.uniform(60 + 45 * i, 150 + 28 * i), 360 * k / (4 + 3 * i) + rd.uniform(-12, 12)); r = rd.uniform(13, 24) * (1 - .12 * i); c = (A, C, X)[k % 3]; t = rd.uniform(0, 60); o += f'<polygon points="{poly(x,y,r,6,t)}" fill="{c}" {S(5)}/><polygon points="{poly(x,y,r*.5,6,t)}" fill="{K}" opacity=".35"/>'
    return glow('g', 6), o + bits(256, 256, 120 + 20 * i, 244, 5 + 6 * i, [A, B, C, X], (9, 20))
frames('byz_bomb', 4, bomb, 512, 512, 6)

# ================= 4 後量子奇點母體：青、紫 =================
A, B, C = '#7df4ff', '#7a4dff', '#e6c8ff'
put('quantum_bullet', 192, 128, 1.35, rgu('h', 128, 64, 62, (0, B, .95), (.5, B, .5), (1, B, 0)) + rg('c', (0, '#fff', 1), (.4, '#fff', 1), (.8, A, 1), (1, B, 1)) + lg('t', (0, B), (1, A), v=False) + glow('g', 3), f'<path d="M4 88q60-52 122-50v52q-60-22-122-2z" fill="url(#t)" opacity=".75"/><circle cx="128" cy="64" r="62" fill="url(#h)"/><circle cx="128" cy="64" r="33" fill="url(#c)" stroke="#1a0a5c" stroke-width="4.5"/>' + F(f'<ellipse cx="128" cy="64" rx="52" ry="15" transform="rotate(-24 128 64)" fill="none" stroke="{C}" stroke-width="4"/>'), pivot=(.667, .5), rotate=True)
frames('quantum_push', 4, lambda p, i: (glow('g', 6) + rg('h', (0, B, 0), (.6, B, .1), (1, A, .5 * (1 - p))), f'<circle cx="256" cy="256" r="{90+150*p:.0f}" fill="url(#h)"/>' + ''.join(f'<circle cx="256" cy="256" r="{max(20,(60+185*(1-(1-p)**2))*q):.0f}" fill="none" stroke="{K}" stroke-width="{22*(1-p)*q+8:.0f}"/>' + F(f'<circle cx="256" cy="256" r="{max(20,(60+185*(1-(1-p)**2))*q):.0f}" fill="none" stroke="{c}" stroke-width="{16*(1-p)*q+4:.0f}"/>') for q, c in ((.55, B), (.78, C), (1, A))) + ''.join(f'<g transform="rotate({a} 256 256)"><path d="M{256+70+128*p:.0f} 228l34 28-34 28h20l34-28-34-28z" fill="#fff" {S(5)} opacity="{1-p*.7:.2f}"/></g>' for a in range(0, 360, 45))), 512, 512, 7.3)
def half(state):
    d = f'{rgu("h",0,256,250,(0,B,.15),(.7,B,.35),(1,A,.55))}' + glow('g', 5) + rg('b', (0, '#fff', 1), (.35, A, 1), (.75, B, 1), (1, '#2a0a7a', 1)); D = sector(0, 256, 0, 246, -90, 90)
    if state == 'wait': return d, f'<path d="{D}" fill="url(#h)"/>' + ''.join(f'<path d="{arc(0,256,r,-90,90)}" fill="none" stroke="{C if k%2 else A}" stroke-width="4" stroke-dasharray="{14+k*3} {12+k*2}" opacity=".7"/>' for k, r in enumerate(range(60, 236, 34))) + F(f'<path d="{D}" fill="none" stroke="{A}" stroke-width="7" stroke-dasharray="22 14"/>')
    if state == 'safe': return d, f'<path d="{D}" fill="{A}" opacity=".2"/>' + F(f'<path d="{D}" fill="none" stroke="#fff" stroke-width="9"/>')
    q = [pt(0, 256, (240 if k % 2 == 0 else 168) * rd.uniform(.9, 1.02), -90 + 180 * k / 18) for k in range(19)]; q2 = [pt(0, 256, (160 if k % 2 == 0 else 104), -90 + 180 * k / 14) for k in range(15)]
    return d, f'<path d="M0 16L' + 'L'.join('%.0f %.0f' % z for z in q) + f'L0 496z" fill="{B}" {S(8)}/><path d="M0 96L' + 'L'.join('%.0f %.0f' % z for z in q2) + f'L0 416z" fill="{A}"/><path d="{sector(0,256,0,80,-90,90)}" fill="#fff"/>' + bits(0, 256, 150, 244, 16, [A, B, C, '#fff'], (10, 24), -85, 85)
put('quantum_icon_wait', 128, 128, 1.6, glow('g', 5), f'<path d="M42 46a22 22 0 1 1 34 18q-12 8-12 22" fill="none" stroke="{K}" stroke-width="32" stroke-linecap="round"/><circle cx="64" cy="108" r="17" fill="{K}"/>' + F('<path d="M42 46a22 22 0 1 1 34 18q-12 8-12 22" fill="none" stroke="#fff" stroke-width="15" stroke-linecap="round"/><circle cx="64" cy="108" r="9.5" fill="#fff"/>'))
put('quantum_icon_safe', 128, 128, 1.6, glow('g', 5), f'<path d="M26 66l28 30 50-62" fill="none" stroke="{K}" stroke-width="32" stroke-linecap="round" stroke-linejoin="round"/>' + F('<path d="M26 66l28 30 50-62" fill="none" stroke="#fff" stroke-width="16" stroke-linecap="round" stroke-linejoin="round"/>'))
for s in ('wait', 'safe', 'blast'): put(f'quantum_super_{s}', 256, 512, 5, *half(s), pivot=(0, .5), rotate=True)
put('quantum_portal', 256, 256, 1.8, rg('h', (0, '#05020f', 1), (.45, '#12063a', 1), (.8, B, .9), (1, B, 0)) + rim('r', A, 2, 7) + glow('g', 5), '<circle cx="128" cy="128" r="112" fill="url(#h)"/>' + ''.join(f'<g transform="rotate({a} 128 128)">' + F(f'<path d="M128 26a102 102 0 0 1 82 42q-34-22-82-16z" fill="{A if k%2 else C}"/>') + '</g>' for k, a in enumerate(range(0, 360, 60))) + f'<circle cx="128" cy="128" r="58" fill="none" stroke="{C}" stroke-width="5" stroke-dasharray="20 12"/>' + F(f'<circle cx="128" cy="128" r="9" fill="#fff"/>'))
def spiral(k, r0, r1, turn, a0): return 'M' + 'L'.join('%.1f %.1f' % pt(384, 384, r0 + (r1 - r0) * t / 40, a0 + turn * t / 40) for t in range(41))
put('quantum_hole', 768, 768, 7.4, rg('h', (0, B, .0), (.3, B, .75), (.55, B, .35), (1, B, 0)) + glow('g', 7) + lg('d', (0, C), (1, B)), '<circle cx="384" cy="384" r="380" fill="url(#h)"/>' + ''.join(f'<path d="{spiral(k,120,372-(k%3)*34,-150,k*45)}" fill="none" stroke="{(A,C,B,"#fff")[k%4]}" stroke-width="{(16,9,20,5)[k%4]}" stroke-linecap="round" opacity="{(.8,.75,.7,.95)[k%4]}"/>' for k in range(8)) + F(f'<circle cx="384" cy="384" r="128" fill="none" stroke="{A}" stroke-width="16"/>') + F('<circle cx="384" cy="384" r="116" fill="none" stroke="#fff" stroke-width="7"/>') + '<circle cx="384" cy="384" r="112" fill="#04010c"/>' + bits(384, 384, 170, 350, 26, [A, B, C, '#fff'], (9, 22)))
put('quantum_hole_rim', 512, 512, 14, glow('g', 5), F(f'<circle cx="256" cy="256" r="246" fill="none" stroke="{A}" stroke-width="5" stroke-dasharray="4 18" stroke-linecap="round"/>') + ''.join(f'<g transform="rotate({a} 256 256)"><path d="M256 24l-13 24h26z" transform="rotate(180 256 36)" fill="{C}"/></g>' for a in range(0, 360, 30)), scale=2)
frames('quantum_burst', 4, lambda p, i: (glow('g', 7), ''.join(f'<path d="{sector(256,256,60+110*p,248,a+i*9,a+i*9+(16-3*i))}" fill="{(A,B,C)[k%3]}" {S(5)} opacity="{1-.5*p:.2f}"/>' for k, a in enumerate(range(0, 360, 30))) + ringburst(256, 256, 90, 236, p, A, B, 14, 44)), 512, 512, 8)

# ================= 5 Root Genesis：金、白、暗紅 =================
A, B, C = '#ffd23c', '#b06c00', '#ff3b30'
def spike(p, i):
    """彎曲的樹根尖刺，不是直的三角形。"""
    h = (.42, 1, .86)[i]; d = lg('b', (0, '#fffbe0'), (.4, A), (1, B)) + rim('r', C, 3, 8) + glow('g', 5); y = lambda v: 214 - (214 - v) * h
    def th(x, t, w, lean):
        X0, X1, tx, ty = x - w, x + w, x + lean, y(t); m = y((t + 214) / 2)
        out = f'M{X0} 214C{X0+w*.3-lean*.5:.0f} {m:.0f} {tx-lean*.9-4:.0f} {(ty+m)/2:.0f} {tx} {ty:.0f}C{tx-lean*.15+w*.5:.0f} {(ty+m)/2+8:.0f} {X1-lean*.35:.0f} {m:.0f} {X1} 214Z'
        sh = f'M{tx} {ty:.0f}C{tx-lean*.15+w*.5:.0f} {(ty+m)/2+8:.0f} {X1-lean*.35:.0f} {m:.0f} {X1} 214H{x+w*.1:.0f}C{x+w*.2-lean*.3:.0f} {m:.0f} {tx-lean*.4:.0f} {(ty+m)/2:.0f} {tx} {ty:.0f}Z'
        vein = ''.join(f'<path d="M{x-w*.55-lean*.25:.0f} {y(v):.0f}q{w*.5:.0f} -9 {w*.85:.0f} 2" stroke="{K}" stroke-width="4" fill="none" opacity=".55"/>' for v in ((180, 146) if t > 60 else (186, 152, 118)))
        return f'<path d="{out}" fill="url(#b)" {S(7)}/><path d="{sh}" fill="{B}" opacity=".65"/>{vein}'
    crack = f'<ellipse cx="128" cy="214" rx="104" ry="26" fill="{K}"/><ellipse cx="128" cy="214" rx="92" ry="19" fill="#5c0a10"/>' + F(f'<path d="M40 214l30-9 22 13 34-14 30 12 26-11 34 9" fill="none" stroke="{C}" stroke-width="6"/>')
    return d, crack + f'<g filter="url(#r)"><g transform="translate(254 0) scale(-1 1)">{th(186,116,18,26)}</g>{th(188,98,20,34)}{th(126,16,30,16)}</g>' + bits(128, 200, 60, 112, 4 + 4 * i, [A, B, '#5c0a10'], (9, 20), 180, 360)
frames('root_spike', 3, spike, 256, 256, 2.2, pivot=(.5, .18))
def slam(p, i):
    D = sector(0, 256, 0, 246, -90, 0); o = f'<path d="{D}" fill="{C}" fill-opacity="{.5*(1-p):.2f}"/>'
    for k, a in enumerate((-80, -62, -45, -28, -10)): z = bolt(*pt(0, 256, 24, a), *pt(0, 256, 238 * min(1, .55 + p), a + rd.uniform(-5, 5)), 6, 13); o += f'<path d="{z}" fill="none" stroke="{K}" stroke-width="{20-3*i}" stroke-linejoin="round"/>' + F(f'<path d="{z}" fill="none" stroke="{A if k%2 else C}" stroke-width="{10-2*i}" stroke-linejoin="round"/>')
    r = 90 + 152 * (1 - (1 - p) ** 2); o += f'<path d="{arc(0,256,r,-90,0)}" fill="none" stroke="{K}" stroke-width="{46*(1-p)+12:.0f}"/>' + F(f'<path d="{arc(0,256,r,-90,0)}" fill="none" stroke="{A}" stroke-width="{36*(1-p)+5:.0f}"/>') + f'<path d="{arc(0,256,r+4,-90,0)}" fill="none" stroke="#fff" stroke-width="{12*(1-p)+2:.0f}"/>'
    return glow('g', 6), o + bits(0, 256, 80, 246, 7 + 6 * i, [A, B, '#fff', '#5c0a10'], (10, 26), -88, -3)
frames('root_slam', 4, slam, 256, 256, 4.7, pivot=(0, 0), rotate=True)
def killf(lock):
    c = C if lock else A; br = ''.join(f'<g transform="rotate({a} 128 128)"><path d="M28 84V28H84" fill="none" stroke="{K}" stroke-width="24" stroke-linejoin="round" stroke-linecap="round"/>' + F(f'<path d="M28 84V28H84" fill="none" stroke="{c}" stroke-width="12" stroke-linejoin="round" stroke-linecap="round"/>') + '</g>' for a in (0, 90, 180, 270))
    return glow('g', 4) + rg('h', (0, C, .55), (1, C, .1)), (f'<circle cx="128" cy="128" r="112" fill="url(#h)"/>' if lock else '') + br + (F(f'<path d="M88 88l80 80M168 88l-80 80" stroke="#fff" stroke-width="16" stroke-linecap="round"/>') if lock else F(f'<path d="M128 100v56M100 128h56" stroke="{A}" stroke-width="8" stroke-linecap="round"/><circle cx="128" cy="128" r="52" fill="none" stroke="{A}" stroke-width="5" stroke-dasharray="16 11"/>'))
put('root_kill_aim', 256, 256, 3.4, *killf(0)); put('root_kill_lock', 256, 256, 3.4, *killf(1))
frames('root_kill_hit', 4, lambda p, i: (glow('g', 6), ringburst(192, 192, 80, 176, p, C, '#7a0c14', 8, 40) + ''.join(f'<g transform="rotate({a} 192 192)"><path d="M{192-12*(1-p):.0f} {192-178}L192 {192+178} {192+12*(1-p):.0f} {192-178}z" fill="#fff" {S(4)} opacity="{1-p*.8:.2f}"/></g>' for a in (45, 135))), 384, 384, 3.7)
for nm, u, n in (('l', 1.8, 8), ('m', 1.25, 4), ('s', .85, 2)):
    put(f'root_fork_{nm}', 256, 256, u, lg('b', (0, '#fff3b0'), (.45, A), (1, B)) + rim('r', C, 3, 9) + glow('g', 5) + rg('h', (0, C, .6), (1, C, 0)), '<circle cx="128" cy="128" r="126" fill="url(#h)"/><g filter="url(#r)">' + ''.join(f'<g transform="rotate({a*360/n:.0f} 128 128)"><path d="M114 58h28l-6-28h-16z" fill="{C}" {S(5)}/></g>' for a in range(n)) + f'<circle cx="128" cy="128" r="72" fill="url(#b)" {S(8)}/></g><path d="M128 200a72 72 0 0 0 66-100q-18 58-98 62 12 34 32 38z" fill="{B}" opacity=".55"/><rect x="80" y="100" width="96" height="58" rx="9" fill="{K}"/><g fill="none" stroke="{A}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round"><path d="M94 116l14 13-14 13M118 144h20"/></g><rect x="148" y="116" width="14" height="28" fill="{C}"/>')
grid = lambda c, o: ''.join(f'<path d="M{v} 0V512M0 {v}H512" stroke="{c}" stroke-width="3" opacity="{o}"/>' for v in range(64, 512, 64))
corner = lambda c, w=14: ''.join(f'<path transform="rotate({a} 256 256)" d="M16 96V16H96" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="square"/>' for a in (0, 90, 180, 270))
put('root_tile_warn', 512, 512, 14, glow('g', 5) + f'<pattern id="p" width="72" height="72" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="30" height="72" fill="{C}" opacity=".34"/></pattern>', f'<rect width="512" height="512" fill="{C}" opacity=".16"/><rect width="512" height="512" fill="url(#p)"/>' + F(f'<rect x="8" y="8" width="496" height="496" fill="none" stroke="{C}" stroke-width="8"/>' + corner('#fff', 10)))
random.seed(3)
def deleted():
    o = '<rect width="512" height="512" fill="#030208"/>' + grid(C, .28); r2 = random.Random(5)
    for _ in range(90): x, y = r2.randrange(0, 512, 32), r2.randrange(0, 512, 32); ed = min(x, y, 480 - x, 480 - y); o += f'<rect x="{x}" y="{y}" width="30" height="30" fill="{r2.choice(["#5c0a10","#2a1206",C,B])}" opacity="{.9 if ed<40 else .16:.2f}"/>'
    return glow('g', 5), o + F(f'<rect x="6" y="6" width="500" height="500" fill="none" stroke="{C}" stroke-width="9" stroke-dasharray="46 14 12 14"/>')
put('root_tile_deleted', 512, 512, 14, *deleted())
HC = ('#3debff', '#c79bff', '#ff9a3c', '#ff5a78')
put('root_tile_safe', 512, 512, 14, glow('g', 5), '<rect width="512" height="512" fill="#fff" opacity=".07"/>' + ''.join(f'<path transform="rotate({k*90} 256 256)" d="M14 150V14H150" fill="none" stroke="{K}" stroke-width="22"/>' + F(f'<path transform="rotate({k*90} 256 256)" d="M14 150V14H150" fill="none" stroke="{c}" stroke-width="12"/>') for k, c in enumerate(HC)) + f'<g opacity=".85"><path d="M256 176l74 26q0 92-74 130-74-38-74-130z" fill="{K}" opacity=".6"/>' + F('<path d="M256 176l74 26q0 92-74 130-74-38-74-130z" fill="none" stroke="#fff" stroke-width="9" stroke-linejoin="round"/><path d="M224 254l24 26 44-52" fill="none" stroke="#fff" stroke-width="13" stroke-linecap="round" stroke-linejoin="round"/>') + '</g>')
put('root_terminal', 768, 192, 8, lg('b', (0, '#1c1408'), (1, '#070408')) + rim('r', A, 2, 7), f'<g filter="url(#r)"><rect x="16" y="16" width="736" height="160" rx="16" fill="url(#b)" stroke="{A}" stroke-width="5"/><path d="M16 32q0-16 16-16h704q16 0 16 16v24H16z" fill="{A}"/></g><circle cx="42" cy="36" r="8" fill="{C}"/><circle cx="68" cy="36" r="8" fill="{K}" opacity=".5"/><circle cx="94" cy="36" r="8" fill="{K}" opacity=".5"/><path d="M48 100l24 18-24 18" fill="none" stroke="{A}" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>')

# ================= 大技能名稱條（文字由 TMP 顯示，圖上不放字） =================
for nm, a, b, deco in (('neuro', '#5fe0ff', '#1c3fa8', 6), ('ransom', '#ff4d6d', '#6a0a24', 4), ('byz', '#c98bff', '#3f1680', 6), ('quantum', '#7df4ff', '#2a0a7a', 24), ('root', '#ffd23c', '#5c0a10', 8)):
    put(f'title_{nm}', 1024, 192, 12, lg('b', (0, b), (1, '#070815')) + lg('f', (0, a), (1, b), v=False) + rim('r', a, 3, 9) + glow('g', 5), f'<g filter="url(#r)"><path d="M70 40H954l54 56-54 56H70L16 96z" fill="url(#b)" stroke="{a}" stroke-width="6" stroke-linejoin="round"/></g><path d="M80 52H944l42 44H38z" fill="#fff" opacity=".07"/>' + ''.join(f'<g transform="translate({x} 96)">' + F(f'<polygon points="{poly(0,0,30,deco,30)}" fill="{a}" stroke="{K}" stroke-width="5"/>') + f'<polygon points="{poly(0,0,15,deco,30)}" fill="{K}"/></g>' for x in (92, 932)) + ''.join(f'<rect x="{x}" y="{y}" width="{w}" height="7" fill="{a}" opacity=".7"/>' for x, y, w in ((150, 48, 90), (250, 48, 30), (784, 137, 90), (744, 137, 30))))

def main():
    os.makedirs(OUT, exist_ok=True); tmp = os.path.join(OUT, '..', '_svg'); tmp = os.path.abspath(tmp); os.makedirs(tmp, exist_ok=True)
    def one(j):
        n, s, w, h = j; f = f'{tmp}/{n}.svg'; open(f, 'w').write(s); r = subprocess.run(['rsvg-convert', '-w', str(w), '-h', str(h), f, '-o', f'{OUT}/{n}.png'], capture_output=True, text=True)
        if r.returncode: print(n, r.stderr[:200])
    with ThreadPoolExecutor(8) as ex: list(ex.map(one, JOBS))
    json.dump(META, open(f'{OUT}/bossfx.json', 'w'), ensure_ascii=False, indent=1); print(len(JOBS), '張圖、', len(META), '種特效 →', OUT)
if __name__ == '__main__': main()
