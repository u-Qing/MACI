"""擴充版：小怪、精英怪與菁英詞綴的特效。畫法見 fxkit.py。
用法：python3 gen_enemyfx.py [輸出資料夾]，預設 ../Assets/_Project/Resources/EnemyFx
有方向的圖一律朝右（0 度）。大小、軸心、影格寫在 enemyfx.json；用在哪裡見 docs/ENEMY_FX.md。"""
from fxkit import *
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Resources/EnemyFx')
W, G1, G2 = '#ffffff', '#c9c9d8', '#8c8ca4'                      # 可染色的圖只用白與灰
line = lambda d, c, w=6, o=1: f'<g opacity="{o:.2f}"><path d="{d}" fill="none" stroke="{K}" stroke-width="{w+7}" stroke-linecap="round" stroke-linejoin="round"/><path d="{d}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/></g>'
shape = lambda pts, c, w=5, o=1: f'<polygon points="{pts}" fill="{c}" {S(w)} opacity="{o:.2f}"/>'
at = lambda x, y, b, r=0, s=1: f'<g transform="translate({x:.1f} {y:.1f}) rotate({r:.0f}) scale({s:.3f})">{b}</g>'
def fly(cx, cy, r0, r1, p, n, item, a0=0, a1=360, spin=120):
    """n 個碎塊往外飛；item(k) 回傳以原點為中心的圖。"""
    o = ''
    for k in range(n):
        a = a0 + (a1 - a0) * (k + .5) / n + rd.uniform(-8, 8); x, y = pt(cx, cy, r0 + (r1 - r0) * (1 - (1 - p) ** 1.8) * rd.uniform(.8, 1.05), a); o += at(x, y, item(k), a + spin * p * (1 if k % 2 else -1), max(.25, 1 - p * .55))
    return o

# ================= 共用 =================
def death(p, i): return glow('g', 5), ringburst(128, 128, 40, 104, p, W, G1, 11, 26) + bits(128, 128, 30 + 60 * p, 60 + 60 * p, 9, [W, G1, G2], (12, 24 - 10 * p))
frames('enemy_death', 4, death, 256, 256, 2.2, tint=True)
def edeath(p, i):
    ray = ''.join(at(192, 192, f'<path d="M0 -{17*(1-p)+4:.1f}L{160+20*p:.0f} 0L0 {17*(1-p)+4:.1f}z" fill="#fff" stroke="{K}" stroke-width="2.5"/>', a) for a in range(20, 380, 45)) if p < .7 else ''
    return glow('g', 6), ray + ringburst(192, 192, 56, 166, p, W, G1, 14, 34) + F(f'<circle cx="192" cy="192" r="{70+100*p:.0f}" fill="none" stroke="#fff" stroke-width="5" stroke-dasharray="26 18" opacity="{1-p*.6:.2f}"/>') + fly(192, 192, 40, 170, p, 9, lambda k: shape('-14,-12 12,-16 17,9 -9,15', (W, G1, G2)[k % 3], 5))
frames('elite_death', 5, edeath, 384, 384, 3.6, tint=True)
def spawn(p, i):
    w = 62 * (1 - p) + 8; o = F(f'<ellipse cx="128" cy="206" rx="{100-40*p:.0f}" ry="{30-12*p:.0f}" fill="#fff" fill-opacity=".18" stroke="#fff" stroke-width="6"/>')
    o += f'<rect x="{128-w:.0f}" y="8" width="{2*w:.0f}" height="198" fill="#fff" opacity="{.5*(1-p)+.08:.2f}"/>' + F(f'<path d="M{128-w:.0f} 8V206M{128+w:.0f} 8V206" stroke="#fff" stroke-width="5"/>')
    return glow('g', 5), o + ''.join(f'<rect x="{128+rd.uniform(-w,w)-z/2:.0f}" y="{rd.uniform(20,190):.0f}" width="{z:.0f}" height="{z:.0f}" fill="{rd.choice([W,G1])}" stroke="{K}" stroke-width="3"/>' for z in [rd.uniform(9, 20) for _ in range(6 + 3 * i)])
frames('enemy_spawn', 4, spawn, 256, 256, 2, pivot=(.5, .2), tint=True)
def glint(p, i): r = (54, 104, 70)[i]; return glow('g', 6), F(f'<circle cx="128" cy="128" r="{(112, 74, 40)[i]}" fill="none" stroke="#fff" stroke-width="{(5, 7, 5)[i]}" stroke-dasharray="{(30, 22, 12)[i]} 14"/>') + f'<polygon points="{star(128,128,r,r*.24,4,0)}" fill="#fff" stroke="{K}" stroke-width="3" stroke-linejoin="round"/>' + F(f'<polygon points="{star(128,128,r*.5,r*.12,4,45)}" fill="#fff"/><circle cx="128" cy="128" r="{(10, 20, 13)[i]}" fill="#fff"/>')
frames('sniper_glint', 3, glint, 256, 256, 1.7, tint=True)
def muz(p, i):
    L = (88, 118, 70)[i]; k = (1, 1, .55)[i]; t = lambda a, l, w: f'<path transform="rotate({a} 26 64)" d="M20 64Q{26+l*.3:.0f} {64-w:.0f} {26+l:.0f} 64Q{26+l*.3:.0f} {64+w:.0f} 20 64z" fill="#fff" stroke="{K}" stroke-width="3" stroke-linejoin="round"/>'
    return glow('g', 4), F(t(-34, L * .5, 13 * k) + t(34, L * .5, 13 * k) + t(0, L, 24 * k)) + f'<circle cx="28" cy="64" r="{11*k:.0f}" fill="#fff"/>'
frames('enemy_muzzle', 3, muz, 160, 128, 1.1, pivot=(.16, .5), rotate=True, tint=True)
def decoy(p, i):
    o = F(f'<ellipse cx="128" cy="128" rx="{74+20*p:.0f}" ry="{86+16*p:.0f}" fill="#fff" fill-opacity="{.22*(1-p):.2f}" stroke="#fff" stroke-width="{7-4*p:.1f}" stroke-dasharray="{30-20*p:.0f} {12+14*p:.0f}"/>')
    for k in range(5): y = 62 + 33 * k; sh = (-1) ** k * (6 + 26 * p); o += f'<rect x="{80+sh-20*p:.0f}" y="{y}" width="{96-50*p:.0f}" height="{9-5*p:.1f}" fill="#fff" opacity="{.75-.6*p:.2f}"/>'
    return glow('g', 4), o + bits(128, 128, 40, 104, 6 + 4 * i, [W, G1, G2], (8, 18 - 6 * p))
frames('decoy_pop', 4, decoy, 256, 256, 2, tint=True)
put('beam_aim', 512, 64, 4, glow('g', 3), F('<path d="M8 32H504" stroke="#fff" stroke-width="5" stroke-dasharray="26 38" stroke-linecap="round"/>') + ''.join(f'<circle cx="{x}" cy="32" r="4" fill="#fff" opacity=".7"/>' for x in range(54, 512, 64)), pivot=(0, .5), rotate=True, tint=True)
put('beam_lock', 512, 64, 4, glow('g', 4), f'<path d="M0 32H512" stroke="{K}" stroke-width="18"/>' + F('<path d="M0 32H512" stroke="#fff" stroke-width="8"/>') + ''.join(f'<path d="M{x} 10l18 22-18 22" fill="none" stroke="{K}" stroke-width="13" stroke-linejoin="round"/><path d="M{x} 10l18 22-18 22" fill="none" stroke="#fff" stroke-width="6" stroke-linejoin="round" stroke-linecap="round"/>' for x in range(56, 512, 128)), pivot=(0, .5), rotate=True, tint=True)
def bflash(p, i): r = (66, 96, 80)[i]; return glow('g', 6), F(f'<circle cx="128" cy="128" r="{r*.62:.0f}" fill="none" stroke="#fff" stroke-width="{10-7*p:.0f}"/>') + f'<polygon points="{star(128,128,r,r*.4,9,i*13,.12)}" fill="{G1}" {S(6)}/><polygon points="{star(128,128,r*.66,r*.3,9,i*13+20,.1)}" fill="#fff"/>' + bits(128, 128, r * .8, 116, 5 + 3 * i, [W, G1], (7, 15))
frames('beam_flash', 3, bflash, 256, 256, 1.6, tint=True)

# ================= 衝刺拖尾（頭在右邊，軸心 = 怪物中心） =================
def dash(name, A, B, extra, units=3.4, tail=1):
    def f(p, i):
        x0 = 26 + 190 * p * tail; h = 58 * (1 - .55 * p); o = f'<path d="M{x0:.0f} 80Q230 {80-h*.55:.0f} 318 {80-h:.0f}A{h*.8:.0f} {h:.0f} 0 0 1 318 {80+h:.0f}Q230 {80+h*.55:.0f} {x0:.0f} 80z" fill="url(#t)" opacity="{1-p*.45:.2f}"/>'
        for y, a in ((80 - h * .8, 0), (80, 26), (80 + h * .8, 10)): o += line(f'M{x0+a+40*p:.0f} {80+(y-80)*.4:.0f}Q220 {80+(y-80)*.7:.0f} 312 {y:.0f}', (A if a else W), 5 * (1 - p) + 2, 1 - p * .5)
        return lg('t', (0, B), (1, A), v=False).replace('stop-color="' + B + '"', f'stop-color="{B}" stop-opacity="0"') + glow('g', 4), o + extra(p, i)
    frames(name, 3, f, 384, 160, units, pivot=(.82, .5), rotate=True)
puff = lambda x, y, r, c, c2: f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r+5:.0f}" fill="{K}"/><circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.0f}" fill="{c}"/><circle cx="{x-r*.2:.0f}" cy="{y-r*.25:.0f}" r="{r*.6:.0f}" fill="{c2}"/>'
dash('trojan_lunge', '#ffa24a', '#c8440a', lambda p, i: ''.join(puff(x - 40 * p, y, r * (1 - p * .4), '#8a4a22', '#d98a4a') for x, y, r in ((92, 130, 14), (138, 130, 17), (196, 132, 13), (120, 34, 10))) + ''.join(shape(star(x, y, 14 * (1 - p * .5), 5, 4, 45 * p), '#ffe08a', 4) for x, y in ((236, 126), (170, 40), (262, 34))))
dash('zombie_lunge', '#8dff66', '#1f8a2a', lambda p, i: ''.join(f'<rect x="{x-30*p:.0f}" y="{y}" width="{w*(1-p*.5):.0f}" height="11" fill="{c}" stroke="{K}" stroke-width="3.5"/>' for x, y, w, c in ((70, 32, 60, '#8dff66'), (150, 22, 34, '#d8ffc8'), (96, 122, 74, '#3fd24a'), (200, 134, 44, '#8dff66'), (40, 76, 40, '#3fd24a'))))
def flames(p, i): return ''.join(f'<path d="M{x} {80+s*30}q-{34*(1-p*.4):.0f} {s*4} -{62*(1-p*.4):.0f} {s*30} q34 -{6} 40 -{s*8} q10 {s*6} 22 -{s*4}z" fill="{c}" {S(5)}/>' for x, s, c in ((290, -1, '#ff6a2a'), (230, 1, '#ff6a2a'), (180, -1, '#ffc23c'), (296, 1, '#ffc23c')))
dash('firewall_dash', '#ffb03c', '#d2320a', flames, 2.8)
dash('zeroday_dash', '#ff4a4a', '#6a0010', lambda p, i: ''.join(shape(f'{318-20*p:.0f},{80+s*66} {120+60*p:.0f},{80+s*(34+8*p):.0f} {40+110*p:.0f},{80+s*52} {150+50*p:.0f},{80+s*52}', c, 5, 1 - p * .4) for s, c in ((-1, '#14121e'), (1, '#14121e'))) + F(''.join(f'<path d="M{318-20*p:.0f} {80+s*66}L{40+110*p:.0f} {80+s*52}" stroke="#ff5a5a" stroke-width="4"/>' for s in (-1, 1))), 3.6)
def fit(p, i):
    q = [(40 + 34 * k + 60 * p * (1 - k / 8), 80 + (26 if k % 2 else -26) * (1 - p * .3)) for k in range(9)]
    return line('M' + 'L'.join('%.0f %.0f' % z for z in q), '#ff9ac0', 5, 1 - p * .4) + ''.join(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="8" fill="#fff" {S(4)}/>' for x, y in q[::2]) + ''.join(at(x - 30 * p, y, f'<path d="M0 0q22 -14 44 0q-22 12 -44 0z" fill="#ff4f8f" {S(4)}/>', r + 60 * p) for x, y, r in ((90, 40, 200), (170, 136, 160), (60, 128, 190)))
dash('overfit_dash', '#ff5f9c', '#7a1050', fit, 4)
dash('affix_speed_trail', '#5af0ff', '#0a6aa8', lambda p, i: ''.join(line(f'M{x-20*p:.0f} 46l34 34-34 34', '#d8fbff', 7, 1 - p * .5) for x in (70, 130, 190)), 2.6)

# ================= 1 釣魚包 =================
def window(x, y, w, h, body='#0e2a44', bar='#4acbff', btn='#ff4a5e', r=0): return at(x, y, f'<rect x="{-w/2:.0f}" y="{-h/2:.0f}" width="{w:.0f}" height="{h:.0f}" rx="9" fill="{body}" {S(6)}/><path d="M{-w/2:.0f} {-h/2+h*.24:.0f}V{-h/2+9:.0f}q0 -9 9 -9H{w/2-9:.0f}q9 0 9 9V{-h/2+h*.24:.0f}z" fill="{bar}"/><circle cx="0" cy="{-h*.06:.0f}" r="{h*.1:.0f}" fill="#9ab8cc"/><rect x="{-w*.32:.0f}" y="{h*.1:.0f}" width="{w*.64:.0f}" height="{h*.1:.0f}" rx="3" fill="#eaf6ff"/><rect x="{-w*.2:.0f}" y="{h*.27:.0f}" width="{w*.4:.0f}" height="{h*.12:.0f}" rx="4" fill="{btn}"/>', r)
hook = lambda x, y, s=1: at(x, y, f'<path d="M0 -150V-10a26 26 0 0 1 -52 0l0 -8" fill="none" stroke="{K}" stroke-width="22" stroke-linecap="round"/><path d="M0 -150V-10a26 26 0 0 1 -52 0l0 -8" fill="none" stroke="#c8e8ff" stroke-width="10" stroke-linecap="round"/><path d="M-66 -8l14 -24 14 20z" fill="#c8e8ff" {S(4)}/><circle cx="0" cy="-64" r="11" fill="#ffd84a" {S(4)}/>', 0, s)
def drop(p, i):
    sh = f'<ellipse cx="128" cy="210" rx="{40+48*p:.0f}" ry="{12+8*p:.0f}" fill="{K}" opacity=".5"/>'
    if i == 3: return glow('g', 6), F(f'<rect x="26" y="44" width="204" height="168" rx="18" fill="none" stroke="#ff4a5e" stroke-width="9"/>') + window(128, 128, 176, 138) + shape(star(128, 128, 0.1, 0.1, 4), W)
    s = (.34, .62, .88)[i]; y = (52, 92, 120)[i]; return glow('g', 5), sh + window(128, y + 26, 176 * s, 138 * s, r=(-16, 9, -4)[i]) + hook(146, y - 24 * s, .8)
frames('phishing_drop', 4, drop, 256, 256, 2)
def bite(p, i):
    A, B = '#4acbff', '#ff4a5e'; o = ringburst(128, 128, 48, 104, p, B, A, 10, 20)
    o += fly(128, 128, 20, 108, p, 7, lambda k: shape(('-20,-14 18,-20 12,16', '-16,-18 20,-6 -4,20', '-18,-8 14,-16 20,14 -12,16')[k % 3], ('#0e2a44', A, '#eaf6ff')[k % 3], 5))
    return glow('g', 5), o + (hook(150, 150 - 60 * p, .95) if i < 3 else '')
frames('phishing_bite', 4, bite, 256, 256, 2.2)
put('debuff_reverse', 128, 128, .9, glow('g', 4) + rim('r', '#ff4a5e', 2, 6), f'<g filter="url(#r)"><path d="M14 44L46 16V32H112V56H46V72z" fill="#ff5a6e" {S(6)}/><path d="M114 86L82 58V74H16V98H82V114z" fill="#4acbff" {S(6)}/></g>')

# ================= 2 防火牆穿透者 =================
hexes = [(r, a) for r, n in ((98, 7), (72, 5)) for a in [(-58 + 116 * k / (n - 1)) for k in range(n)]]
def fwbreak(p, i):
    o = F(f'<path d="{arc(128,128,100+16*p,-62,62)}" fill="none" stroke="#ffe0a0" stroke-width="{16*(1-p)+2:.0f}" stroke-dasharray="{44-26*p:.0f} {4+22*p:.0f}"/>')
    for r, a in hexes: x, y = pt(128, 128, r + 34 * p * rd.uniform(.5, 1.2), a + rd.uniform(-6, 6) * p); o += shape(poly(x, y, 17 * (1 - p * .5), 6, 60 * p + a), rd.choice(['#ff8a3c', '#ffc23c', '#ffe9b0']), 5, 1 - p * .35)
    if i < 2: x, y = pt(128, 128, 94, 0); o += shape(star(x, y, 44 - 12 * i, 18, 8, 10), '#fff', 5)
    return glow('g', 5), o
frames('firewall_break', 4, fwbreak, 272, 256, 2.7, rotate=True)
def fwres(p, i):
    n = (4, 8, 12)[i]; o = ''
    for r, a in sorted(hexes, key=lambda z: abs(z[1]))[:n]: x, y = pt(128, 128, r, a); o += shape(poly(x, y, 16, 6, a), '#ff9a4a', 5) + f'<polygon points="{poly(x, y, 9, 6, a)}" fill="#ffe9b0"/>'
    m = 20 + 21 * i; return glow('g', 5), F(f'<path d="{arc(128,128,114,-m,m)}" fill="none" stroke="#ffd070" stroke-width="7" stroke-linecap="round"/>') + o
frames('firewall_restore', 3, fwres, 272, 256, 2.7, rotate=True)

# ================= 2 無限迴圈死鎖（菁英） =================
A, B = '#8ac0ff', '#2f6bff'
link = lambda x, c, c2, w=52, y=64: f'<rect x="{x-w/2}" y="{y-17}" width="{w}" height="34" rx="17" fill="none" stroke="{K}" stroke-width="19"/><rect x="{x-w/2}" y="{y-17}" width="{w}" height="34" rx="17" fill="none" stroke="{c}" stroke-width="9.5"/>'
flat = lambda x, c, y=64: f'<path d="M{x-23} {y}H{x+23}" stroke="{K}" stroke-width="22" stroke-linecap="round"/><path d="M{x-23} {y}H{x+23}" stroke="{c}" stroke-width="12" stroke-linecap="round"/>'
put('deadlock_beam', 512, 128, 4, glow('g', 7), F(f'<path d="M-20 64H532" stroke="{B}" stroke-width="30" opacity=".55"/>') + ''.join(link(x, '#dcecff', B) for x in range(0, 520, 64)) + ''.join(flat(x, B) for x in range(32, 520, 64)), pivot=(0, .5), rotate=True)
def loops(s, o=1): return f'<g opacity="{o:.2f}">' + line(f'M128 128C{128-70*s:.0f} {128-86*s:.0f} {128-140*s:.0f} {128-30*s:.0f} {128-100*s:.0f} {128+26*s:.0f}C{128-66*s:.0f} {128+60*s:.0f} {128-30*s:.0f} {128+30*s:.0f} 128 128C{128+30*s:.0f} {128-30*s:.0f} {128+66*s:.0f} {128-60*s:.0f} {128+100*s:.0f} {128-26*s:.0f}C{128+140*s:.0f} {128+30*s:.0f} {128+70*s:.0f} {128+86*s:.0f} 128 128z', '#8ac0ff', 12) + '</g>'
def bindhit(p, i):
    if i < 2: return glow('g', 6), F(f'<circle cx="128" cy="128" r="{(108, 84)[i]}" fill="none" stroke="{B}" stroke-width="8" stroke-dasharray="26 12"/>') + loops((.98, .8)[i]) + (shape(star(128, 128, 36, 14, 8), W) if i else '')
    s = (92, 108)[i - 2]; return glow('g', 6), ''.join(at(*pt(128, 128, s, a), f'<rect x="-20" y="-11" width="40" height="22" rx="11" fill="none" stroke="{K}" stroke-width="15"/><rect x="-20" y="-11" width="40" height="22" rx="11" fill="none" stroke="{W if k % 2 else A}" stroke-width="7"/>', a + 90, 1 - .25 * (i - 2)) for k, a in enumerate(range(0, 360, 36))) + F(f'<circle cx="128" cy="128" r="{(60, 88)[i-2]}" fill="none" stroke="{A}" stroke-width="{(12, 5)[i-2]}"/>')
frames('deadlock_bind', 4, bindhit, 256, 256, 2.1)
frames('deadlock_break', 4, lambda p, i: (glow('g', 5), F(f'<circle cx="128" cy="128" r="{44+62*p:.0f}" fill="none" stroke="#ffffff" stroke-width="{12*(1-p)+2:.0f}"/>') + fly(128, 128, 50, 102, p, 10, lambda k: (f'<path d="M-18 -9H4a10 10 0 0 1 10 8M10 9H-18a9 9 0 0 1 0 -18" fill="none" stroke="{K}" stroke-width="14" stroke-linecap="round"/><path d="M-18 -9H4a10 10 0 0 1 10 8M10 9H-18a9 9 0 0 1 0 -18" fill="none" stroke="{(A, B, W)[k % 3]}" stroke-width="6.5" stroke-linecap="round"/>'), spin=160) + bits(128, 128, 50, 110, 4 + 3 * i, [A, B, W], (7, 14))), 256, 256, 2.1)

# ================= 3 野蠻指標錯誤 =================
cursor = lambda c, c2: f'<path d="M-14 -24L20 10 4 12 12 30 2 34 -6 16 -16 26z" fill="{c}" {S(5)}/><path d="M-14 -24L-16 26 -6 16z" fill="{c2}"/>'
A, B = '#ff4a6e', '#7a0a2a'
put('null_fuse', 256, 256, 3.8, glow('g', 5), F(f'<circle cx="128" cy="128" r="56" fill="none" stroke="{A}" stroke-width="12"/><path d="M80 176L176 80" stroke="{A}" stroke-width="12" stroke-linecap="round"/>') + ''.join(at(*pt(128, 128, 100, a), f'<path d="M12 -9L-8 0 12 9z" fill="#ffd0da" {S(4)}/>', a) for a in range(0, 360, 45)))
frames('null_explode', 4, lambda p, i: (glow('g', 6), ringburst(192, 192, 80, 174, p, A, B, 13, 34) + (F('<path d="M96 288L288 96" stroke="#fff" stroke-width="12" stroke-linecap="round"/>') if i < 2 else '') + fly(192, 192, 50, 170, p, 8, lambda k: cursor((A, '#ffd0da')[k % 2], B))), 384, 384, 4.2)

# ================= 3 位址轉換幽靈 =================
A, B = '#5affb4', '#0a7a56'
def blink(p, i):
    rx = (26, 58, 40, 10)[i]; ry = (96, 100, 104, 108)[i]; o = F(f'<ellipse cx="128" cy="128" rx="{rx}" ry="{ry}" fill="{B}" fill-opacity="{(.8, .7, .45, .2)[i]}" stroke="{A}" stroke-width="{(12, 10, 8, 6)[i]}"/>') + f'<ellipse cx="128" cy="128" rx="{rx*.55:.0f}" ry="{ry*.72:.0f}" fill="none" stroke="#fff" stroke-width="4" stroke-dasharray="16 10"/>'
    d = 40 + 44 * p; ar = lambda s: at(128 + s * d, 128 - s * 30, f'<path d="M-26 -10H6V-24L30 0 6 24V10H-26z" fill="{A if s > 0 else W}" {S(5)}/>', 0 if s > 0 else 180, 1 - p * .35)
    return glow('g', 5), o + ar(1) + ar(-1) + bits(128, 128, 60, 112, 5 + 3 * i, [A, B, W], (8, 17))
frames('nat_blink', 4, blink, 256, 256, 2.3)
put('nat_link', 512, 64, 4, glow('g', 4), F(f'<path d="M10 32H512" stroke="{A}" stroke-width="5" stroke-dasharray="18 46" stroke-linecap="round"/>') + ''.join(f'<path d="M{x} 14l22 18-22 18z" fill="{A}" {S(4)}/>' for x in range(44, 512, 128)) + ''.join(f'<path d="M{x+22} 14l-22 18 22 18z" fill="#fff" {S(4)}/>' for x in range(108, 512, 128)), pivot=(0, .5), rotate=True)

# ================= 3 Root 幽靈（菁英） =================
A, B, C = '#c8ff3c', '#4a7a0a', '#ff4a3c'
seg = lambda cx, r0, r1, a0, a1: sector(cx, cx, r0, r1, a0, a1)
put('rootghost_dial', 256, 256, 2.1, '', ''.join(f'<path d="{seg(128, 100, 118, -90+30*k+3, -60+30*k-3)}" fill="{K}" fill-opacity=".55" stroke="{B}" stroke-width="3"/>' for k in range(12)))
put('rootghost_dial_tick', 256, 256, 2.1, glow('g', 4), F(f'<path d="{seg(128, 100, 118, -87, -63)}" fill="{A}"/>') + f'<path d="{seg(128, 100, 118, -87, -63)}" fill="none" {S(4)}/>')
crown = lambda x, y, s, r=0: at(x, y, f'<path d="M-44 26L-52 -20 -24 2 0 -36 24 2 52 -20 44 26z" fill="#ffd24a" {S(7)}/><path d="M-44 26L-42 12H42L44 26z" fill="#b87a10"/><circle cx="0" cy="-36" r="8" fill="{C}" {S(4)}/><circle cx="-52" cy="-20" r="7" fill="{C}" {S(4)}/><circle cx="52" cy="-20" r="7" fill="{C}" {S(4)}/>', r, s)
hashm = lambda c: f'<path d="M-9 -20L-14 20M13 -20L8 20M-22 -8H20M-24 9H18" fill="none" stroke="{K}" stroke-width="13" stroke-linecap="round"/><path d="M-9 -20L-14 20M13 -20L8 20M-22 -8H20M-24 9H18" fill="none" stroke="{c}" stroke-width="6" stroke-linecap="round"/>'
def esc(p, i):
    o = ringburst(256, 256, 90, 236, p, C if i else A, '#7a0a10' if i else B, 16, 44) + fly(256, 256, 70, 226, p, 8, lambda k: hashm((A, '#ff8a7a')[k % 2]), spin=40)
    return glow('g', 7), o + crown(256, 256 - 60 * p, (1.0, 1.5, 1.7, 1.6, 1.4)[i])
frames('rootghost_escalate', 5, esc, 512, 512, 5.4)
def aura(p, i):
    def tongue(hs, c, dx=0):
        n = len(hs); w = 176 / n; d = f'M{40+dx} 226'
        for k, h in enumerate(hs): x = 40 + dx + w * k; d += f'C{x-6:.0f} {226-h*.55:.0f} {x+w*.75:.0f} {226-h*.6:.0f} {x+w*.45:.0f} {226-h:.0f}C{x+w*1.15:.0f} {226-h*.7:.0f} {x+w*1.1:.0f} {226-h*.4:.0f} {x+w:.0f} {(196 if k < n-1 else 226)}'
        return d + 'Q128 268 %d 226z' % (40 + dx)
    v = lambda *a: [h * (1 + .16 * math.sin(i * math.pi / 2 + k * 1.9)) for k, h in enumerate(a)]
    return glow('g', 6), F(f'<path d="{tongue(v(96, 150, 192, 160, 104), C)}" fill="{C}" {S(6)}/>') + f'<path d="{tongue(v(60, 100, 134, 104, 62), C, 4)}" fill="#ff9a3c"/><path d="{tongue(v(30, 56, 78, 52, 30), C, 4)}" fill="#ffe08a"/>' + bits(128, 110, 56, 108, 5, [C, A], (7, 13), 205, 335)
frames('rootghost_aura', 4, aura, 256, 256, 2.6, pivot=(.5, .2))
put('rootghost_beam', 512, 128, 4, glow('g', 8), f'<path d="M0 64H512" stroke="{K}" stroke-width="70"/>' + F(f'<path d="M0 64H512" stroke="{C}" stroke-width="56"/>') + '<path d="M0 64H512" stroke="#ffb09a" stroke-width="30"/><path d="M0 64H512" stroke="#fff" stroke-width="14"/>' + ''.join(at(x, 64, hashm(A), 0, .95) for x in range(64, 512, 128)), pivot=(0, .5), rotate=True)

# ================= 4 零日突擊兵、對抗性擾動狙擊手、邏輯炸彈引爆者、APT 幽靈特工（菁英） =================
def rip(p, i):
    w = (10, 46, 34, 12)[i]; h = (80, 108, 112, 100)[i]; q = [(128 + (w if k % 2 else w * .45), 128 - h + 2 * h * k / 8) for k in range(1, 8)]; q2 = [(128 - (w * .45 if k % 2 else w), 128 + h - 2 * h * k / 8) for k in range(1, 8)]
    pts = ' '.join('%.0f,%.0f' % z for z in [(128, 128 - h)] + q + [(128, 128 + h)] + q2); return glow('g', 6), F(f'<polygon points="{pts}" fill="#12040a" stroke="#ff4040" stroke-width="9" stroke-linejoin="round"/>') + (F('<path d="M36 44L220 212" stroke="#fff" stroke-width="7" stroke-linecap="round"/>') if i == 1 else '') + fly(128, 128, 30, 112, p, 7, lambda k: shape('-16,-5 18,0 -16,5', ('#ff4040', '#14121e', '#ffb0b0')[k % 3], 4), spin=30)
frames('zeroday_reveal', 4, rip, 256, 256, 2.2)
A, B = '#ff8ae0', '#3ce8c8'
wave = 'M-58 0H-38V-22H-14V20H10V-20H34V0H58'
frames('noise_hit', 3, lambda p, i: (glow('g', 5), F(f'<circle cx="128" cy="128" r="{50+50*p:.0f}" fill="none" stroke="{B}" stroke-width="{12*(1-p)+3:.0f}" stroke-dasharray="{40-16*i} 12"/>') + at(128, 128 - 12, line(wave, A, 9), 0, 1.1 + .4 * p) + at(128 + 10 * i, 128 + 26, line(wave, B, 6, .9), 0, .8 + .5 * p) + ''.join(f'<rect x="{rd.uniform(20,190):.0f}" y="{rd.uniform(30,216):.0f}" width="{rd.uniform(20,56):.0f}" height="8" fill="{rd.choice([A,B,W])}" stroke="{K}" stroke-width="3"/>' for _ in range(5 + 2 * i))), 256, 256, 1.7)
put('slot_jam', 128, 128, 1, '<clipPath id="c"><rect x="8" y="8" width="112" height="112" rx="14"/></clipPath>' + glow('g', 3), f'<g clip-path="url(#c)"><rect width="128" height="128" fill="#1a0a24" opacity=".72"/>' + ''.join(f'<rect x="{rd.uniform(-20,100):.0f}" y="{y}" width="{rd.uniform(24,90):.0f}" height="{rd.choice([4,6,8])}" fill="{rd.choice([A,B,W])}" opacity="{rd.uniform(.35,.85):.2f}"/>' for y in range(10, 120, 11)) + f'</g>' + at(64, 64, line(wave, A, 8), 0, .86) + f'<rect x="8" y="8" width="112" height="112" rx="14" fill="none" stroke="{A}" stroke-width="5"/>')
A, B, C = '#ffb03c', '#a8500a', '#fff0b8'
put('bomb_zone', 512, 512, 11, glow('g', 4) + rgu('h', 256, 256, 250, (0, A, .02), (.8, A, .06), (1, A, .24)), '<circle cx="256" cy="256" r="246" fill="url(#h)"/>' + F(f'<circle cx="256" cy="256" r="246" fill="none" stroke="{A}" stroke-width="6"/>') + ''.join(f'<path d="{sector(256,256,216,232,-90+40*k+2,-50+40*k-2)}" fill="{K}" fill-opacity=".5" stroke="{B}" stroke-width="2.5"/>' for k in range(9)) + ''.join(at(*pt(256, 256, 190, a), f'<path d="M-9 -8L9 0-9 8z" fill="{A}" opacity=".75"/>', a) for a in range(0, 360, 30)), scale=2)
put('bomb_zone_tick', 512, 512, 11, glow('g', 4), F(f'<path d="{sector(256,256,216,232,-88,-52)}" fill="{A}"/>'), scale=2)
crystal = lambda k: shape('0,-30 13,-8 9,24 -9,24 -13,-8', (A, C, '#ff8a2a')[k % 3], 5) + f'<path d="M0 -30L13 -8 9 24 0 24z" fill="{B}" opacity=".45"/>'
def boom(p, i):
    o = ''; c = 320
    if i == 0: o = shape(star(c, c, 210, 96, 12, 4, .1), A, 10) + f'<polygon points="{star(c,c,150,80,12,14,.1)}" fill="{C}"/><circle cx="{c}" cy="{c}" r="78" fill="#fff"/>'
    elif i == 1: o = shape(star(c, c, 282, 156, 16, 2, .1), '#e8501a', 10) + f'<polygon points="{star(c,c,226,130,16,12,.1)}" fill="{A}"/><polygon points="{star(c,c,170,104,14,0,.08)}" fill="{C}"/><circle cx="{c}" cy="{c}" r="88" fill="#fff"/>'
    elif i == 2 or i == 3:
        q = [(*pt(c, c, rd.uniform(176, 214) + 30 * (i - 2), a + rd.uniform(-6, 6)), rd.uniform(32, 78) * (1 - .4 * (i - 2))) for a in range(0, 360, 20)]
        o = ''.join(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r+9:.0f}" fill="{K}"/>' for x, y, r in q) + ''.join(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{r:.0f}" fill="{("#7a2a0a", "#2a1a18")[i-2]}"/>' for x, y, r in q) + ''.join(f'<circle cx="{x-r*.12:.0f}" cy="{y-r*.2:.0f}" r="{r*.72:.0f}" fill="{("#e8701a", "#8a4a26")[i-2]}"/>' for x, y, r in q) + ''.join(f'<path d="{arc(x-r*.1, y-r*.16, r*.52, 190, 285)}" fill="none" stroke="{C}" stroke-width="8" stroke-linecap="round"/>' for x, y, r in q[::3])
    if i in (2, 3): o = f'<circle cx="{c}" cy="{c}" r="{(230, 236)[i-2]}" fill="url(#core)" opacity="{(1, .5)[i-2]}"/>' + o
    R = (200, 262, 286, 296, 300)[i]; w = (34, 30, 20, 12, 6)[i]; o = f'<circle cx="{c}" cy="{c}" r="{R}" fill="none" stroke="{K}" stroke-width="{w+10}"/>' + F(f'<circle cx="{c}" cy="{c}" r="{R}" fill="none" stroke="{C}" stroke-width="{w}"/>') + o
    return glow('g', 8) + rg('core', (0, C, .95), (.35, A, .85), (.8, '#e8501a', .6), (1, '#e8501a', 0)), o + fly(c, c, 90, 262, p, 12, crystal, spin=90)
frames('bomb_explode', 5, boom, 640, 640, 11.6)
A, B = '#6a8cff', '#1c2a8a'
eye = lambda s, o=1: f'<g transform="scale({s:.2f})"><path d="M-64 0Q0 {-58*o:.0f} 64 0Q0 {58*o:.0f} -64 0z" fill="#0c1238" stroke="{K}" stroke-width="13" stroke-linejoin="round"/><path d="M-64 0Q0 {-58*o:.0f} 64 0Q0 {58*o:.0f} -64 0z" fill="#101a5a" stroke="{A}" stroke-width="6" stroke-linejoin="round"/>' + (f'<circle r="{20*min(1,o+.2):.0f}" fill="{A}"/><circle r="{9*min(1,o+.2):.0f}" fill="#fff"/>' if o > .25 else '') + '</g>'
put('apt_zone', 256, 256, 2.6, glow('g', 4) + rgu('h', 128, 128, 116, (0, B, .3), (.7, B, .45), (1, A, .5)), '<circle cx="128" cy="128" r="112" fill="url(#h)"/>' + F(f'<circle cx="128" cy="128" r="112" fill="none" stroke="{A}" stroke-width="4" opacity=".7"/>') + at(128, 128, eye(.92)))
put('apt_zone_ring', 256, 256, 2.6, glow('g', 4), F(f'<circle cx="128" cy="128" r="112" fill="none" stroke="{A}" stroke-width="8" stroke-dasharray="50 38"/>') + ''.join(at(*pt(128, 128, 92, a), f'<path d="M10 -9L-10 0 10 9z" fill="#c8d4ff" {S(4)}/>', a) for a in range(0, 360, 90)))
frames('apt_reveal', 4, lambda p, i: (glow('g', 6), F(f'<circle cx="128" cy="128" r="{60+48*p:.0f}" fill="{B}" fill-opacity="{.5*(1-p):.2f}" stroke="{A}" stroke-width="{10-7*p:.0f}" stroke-dasharray="{60-30*p:.0f} 14"/>') + at(128, 128, eye(1.2 + .15 * i, (.16, .7, 1, .45)[i])) + fly(128, 128, 60, 112, p, 8, lambda k: f'<path d="M-14 -10L12 -4 -4 2 10 12 -16 9z" fill="{(B, "#0c1238", A)[k % 3]}" {S(4)}/>', spin=40)), 256, 256, 2.5)

# ================= 5 自我複製蠕蟲、自主防衛巡弋者、核心垃圾回收器、黃金票證偽造者（菁英） =================
A, B = '#b8ff3a', '#3f7a0a'
def digit(d, c=W): return f'<text x="0" y="13" font-family="monospace" font-weight="700" font-size="38" text-anchor="middle" fill="{c}" stroke="{K}" stroke-width="8" paint-order="stroke">{d}</text>'
def split(p, i):
    if i < 2:
        g = 0 if i == 0 else 34; o = ''.join(f'<ellipse cx="{128+s*g}" cy="128" rx="{(70, 52)[i]}" ry="{(58, 54)[i]}" fill="{B}" {S(8)}/>' for s in (-1, 1)) + ''.join(f'<ellipse cx="{128+s*g-6}" cy="120" rx="{(56, 40)[i]}" ry="{(44, 41)[i]}" fill="{A}"/>' for s in (-1, 1)) + ''.join(at(128 + s * (24, 38)[i], 128, digit(d)) for s, d in ((-1, 0), (1, 1))) + f'<ellipse cx="{128-g-22}" cy="98" rx="14" ry="8" fill="#fff" opacity=".8"/>'
        return glow('g', 5), o
    return glow('g', 5), F(f'<circle cx="128" cy="128" r="{(82, 106)[i-2]}" fill="none" stroke="{A}" stroke-width="{(12, 5)[i-2]}"/>') + (shape(star(128, 128, 62, 34, 9, 8, .1), A, 6) if i == 2 else '') + fly(128, 128, 40, 104, p, 8, lambda k: f'<path d="M0 -14q16 14 0 24q-16 -10 0 -24z" fill="{(A, B)[k % 2]}" {S(4)}/>') + ''.join(at(*pt(128, 128, 50 + 50 * p, a), digit(k % 2, A), 0, .7) for k, a in enumerate((30, 150, 270)))
frames('worm_split', 4, split, 256, 256, 2.1)
A, B = '#6ae4ff', '#0a7ac8'
put('sentinel_beam', 512, 64, 4, glow('g', 6), f'<path d="M0 32H512" stroke="{K}" stroke-width="32"/>' + F(f'<path d="M0 32H512" stroke="{B}" stroke-width="24"/>') + f'<path d="M0 32H512" stroke="{A}" stroke-width="15"/><path d="M0 32H512" stroke="#fff" stroke-width="7"/>' + ''.join(f'<ellipse cx="{x}" cy="32" rx="7" ry="21" fill="none" stroke="{K}" stroke-width="9"/><ellipse cx="{x}" cy="32" rx="7" ry="21" fill="none" stroke="#fff" stroke-width="4"/>' for x in range(64, 512, 128)), pivot=(0, .5), rotate=True)
A, B = '#ff9a3c', '#5a3410'
chip = lambda c: f'<rect x="-17" y="-12" width="34" height="24" rx="3" fill="{c}" {S(4)}/>' + ''.join(f'<path d="M{x} -12v-7M{x} 12v7" stroke="{c}" stroke-width="4"/>' for x in (-10, 0, 10))
put('garbage_zone', 256, 256, 2.15, glow('g', 4) + rgu('h', 128, 128, 116, (0, '#2a1a08', .85), (.75, '#3a2208', .75), (1, A, .35)), f'<path d="M128 18C176 12 226 46 236 100C246 160 214 220 158 236C104 248 40 222 22 162C8 104 60 26 128 18z" fill="url(#h)"/>' + F(f'<path d="M128 18C176 12 226 46 236 100C246 160 214 220 158 236C104 248 40 222 22 162C8 104 60 26 128 18z" fill="none" stroke="{A}" stroke-width="7" stroke-dasharray="28 14"/>') + at(92, 92, chip('#c8d85a'), -20) + at(166, 104, chip(A), 28) + at(118, 168, chip('#8aa0b8'), 8, 1.1) + at(186, 172, shape('-13,-10 12,-14 9,12 -12,9', '#c8d85a', 4), 10) + at(62, 148, shape('-11,-8 10,-12 12,10', A, 4), 30) + '<ellipse cx="150" cy="66" rx="16" ry="6" fill="#fff" opacity=".25"/>')
A, B, C = '#ffd24a', '#a86a00', '#d8342a'
seal = lambda s, o=1: f'<g transform="scale({s:.2f})" opacity="{o:.2f}"><polygon points="{star(0,0,58,48,14)}" fill="{C}" {S(7)}/><circle r="37" fill="#ff6a5a"/><circle r="37" fill="none" stroke="#7a0a10" stroke-width="5"/><path d="M-22 15L-26 -11 -12 1 0 -20 12 1 26 -11 22 15z" fill="#fff0b8" {S(4)}/></g>'
def grant(p, i): return glow('g', 6), (F(f'<circle cx="128" cy="128" r="{(110, 70, 92, 108)[i]}" fill="none" stroke="{A}" stroke-width="{(5, 14, 9, 4)[i]}"/>')) + (''.join(at(128, 128, f'<path d="M66 -5L{104} 0L66 5z" fill="{A}" {S(4)}/>', a) for a in range(0, 360, 45)) if i in (1, 2) else '') + at(128, 128, seal((1.7, 1.05, 1.0, .9)[i], (.45, 1, 1, .6)[i]), (-22, 0, 0, 0)[i])
frames('forger_grant', 4, grant, 256, 256, 2)
frames('forger_shatter', 4, lambda p, i: (glow('g', 5), F(f'<circle cx="128" cy="128" r="{40+64*p:.0f}" fill="none" stroke="{A}" stroke-width="{12*(1-p)+2:.0f}"/>') + fly(128, 128, 24, 106, p, 8, lambda k: f'<path d="M-24 -13H14L20 -5 13 2 19 13H-24a7 7 0 0 0 0 -12z" fill="{(A, "#fff0b8")[k % 2]}" {S(5)}/><path d="M-12 -4H6M-12 5H2" stroke="{B}" stroke-width="4"/>') + (at(128, 128, seal(.8)) + line('M128 74L118 112 138 130 122 182', W, 5) if i == 0 else '')), 256, 256, 2)

# ================= 菁英詞綴：腳下的光圈（形狀也不同，不只靠顏色分辨） =================
def ell(r, a): a = math.radians(a); return 128 + r * math.cos(a), 72 + r * .5 * math.sin(a)
def ring3(c, c2, item, n):
    def f(p, i):
        o = f'<ellipse cx="128" cy="72" rx="100" ry="50" fill="{c}" opacity=".16"/><ellipse cx="128" cy="72" rx="100" ry="50" fill="none" stroke="{K}" stroke-width="13"/>' + F(f'<ellipse cx="128" cy="72" rx="100" ry="50" fill="none" stroke="{c}" stroke-width="6"/>')
        for k in range(n): x, y = ell(100, 360 / n * (k + i / 4)); o += at(x, y, item, math.degrees(math.atan2(.5 * math.cos(math.radians(360 / n * (k + i / 4))), -math.sin(math.radians(360 / n * (k + i / 4))))))
        return glow('g', 5), o
    return f
frames('affix_speed', 4, ring3('#4af0ff', '#0a6aa8', f'<path d="M-14 -13L2 0-14 13H0L16 0 0 -13z" fill="#e0fcff" {S(4)}/>', 6), 256, 144, 2, pivot=(.5, .5))
frames('affix_shield', 4, ring3('#4a86ff', '#12308a', shape(poly(0, 0, 15, 6), '#cfe0ff', 4) + f'<polygon points="{poly(0,0,7,6)}" fill="#4a86ff"/>', 8), 256, 144, 2, pivot=(.5, .5))
frames('affix_burst', 4, ring3('#ff8a2a', '#8a2a0a', shape('-9,8 0,-17 9,8', '#ffe08a', 4), 9), 256, 144, 2, pivot=(.5, .5))
A, B = '#8ab4ff', '#2f5ad8'
frames('affix_shield_break', 4, lambda p, i: (glow('g', 5), F(f'<circle cx="128" cy="128" r="{76+30*p:.0f}" fill="{B}" fill-opacity="{.3*(1-p):.2f}" stroke="{A}" stroke-width="{12*(1-p)+2:.0f}" stroke-dasharray="{60-40*p:.0f} {6+18*p:.0f}"/>') + fly(128, 128, 66, 112, p, 11, lambda k: shape(poly(0, 0, 16, 6), (A, W, B)[k % 3], 4))), 256, 256, 2)
frames('affix_explode', 4, lambda p, i: (glow('g', 6), ringburst(192, 192, 78, 174, p, '#ffa03c', '#c83a0a', 13, 34) + fly(192, 192, 60, 168, p, 9, lambda k: f'<path d="M0 -24q18 18 8 34q-8 10 -16 0q-10 -16 8 -34z" fill="{("#ffe08a", "#ff6a2a")[k % 2]}" {S(5)}/>')), 384, 384, 4)
if __name__ == '__main__': finish(OUT, 'enemyfx.json')
