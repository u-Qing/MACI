"""《怪物討伐：賽博入侵》擴充版：四名角色的專屬音效。全部由數學波形合成，沒有使用任何取樣素材。
用法：python3 audio_source/synth_heroes.py [輸出資料夾]
每個音效用自己的亂數種子，改其中一個不會影響其他的。有音高的聲音只用 A、C、D、E、G，和戰鬥曲（E 小調）、Boss 曲（D 小調）都不衝突。
"""
import os, sys, wave, zlib
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Resources/HeroSfx')
rng = np.random.default_rng(0)
hz = lambda m: 440 * 2 ** ((m - 69) / 12)
T = lambda d: np.arange(int(round(d * SR))) / SR
A2, D3, E3, A3, D4, E4, G4, A4, D5, E5, G5, A5, D6, E6, A6 = 45, 50, 52, 57, 62, 64, 67, 69, 74, 76, 79, 81, 86, 88, 93

# ---------------- 基本工具 ----------------
def filt(x, kind, f, o=2):
    return sosfilt(butter(o, np.clip(np.asarray(f, float) / (SR / 2), 1e-4, .99), kind, output='sos'), x)
def noise(d): return rng.standard_normal(len(T(d)))
def ph(f): return 2 * np.pi * np.cumsum(f) / SR                       # 頻率曲線 → 相位
def glide(a, b, d, k=6.): t = T(d); return b + (a - b) * np.exp(-k * t)  # 指數滑音
def line(d, *pts): return np.interp(T(d), [p[0] for p in pts], [p[1] for p in pts])
def soft_sq(p, k=3.): return np.tanh(k * np.sin(p)) / np.tanh(k)      # 圓角方波，比 sign 少雜音
def bump(d, c, w): t = T(d); return np.exp(-((t - c) / w) ** 2)       # 揮動的音量弧線
def atk(d, a): return np.clip(T(d) / a, 0, 1)
def mix(*parts):
    """(開始秒數, 波形) 疊在一起。每段頭尾都淡入淡出，避免突然開始或結束的喀聲。"""
    o = np.zeros(max(int(t * SR) + len(x) for t, x in parts))
    for t, x in parts:
        i = int(t * SR); x = np.array(x, float); n = max(int(.25 * len(x)), 1)
        x[-n:] *= .5 + .5 * np.cos(np.linspace(0, np.pi, n)); x[:20] *= np.linspace(0, 1, 20); o[i:i + len(x)] += x
    return o
def verb(x, d=.5, w=.2, band=(300, 7000)):
    n = int(d * SR); ir = filt(rng.standard_normal(n), 'band', band) * np.exp(-np.arange(n) / SR * 5 / d)
    ir /= np.sqrt((ir ** 2).sum()); y = np.concatenate([x, np.zeros(n - 1)]); return y + w * fftconvolve(x, ir)[:len(y)]
def sweepband(x, fc, q=1.6):
    """中心頻率會移動的帶通（TPT 狀態變數濾波器，高頻也準確），串兩級讓高頻不刺耳。揮動聲用。"""
    g = np.tan(np.pi * np.clip(fc, 40, 9000) / SR); k = 1 / q; a1 = 1 / (1 + g * (g + k))
    for _ in range(2):
        y = np.zeros_like(x); s1 = s2 = 0.
        for i in range(len(x)):
            v1 = a1[i] * (s1 + g[i] * (x[i] - s2)); v2 = s2 + g[i] * v1; s1 = 2 * v1 - s1; s2 = 2 * v2 - s2; y[i] = v1 * k
        x = y
    return x * 2.2
def whoosh(d, c, w, f0, f1, q=1.4):
    """揮動：頻率先升後降，最高點在 c 秒。"""
    return sweepband(noise(d), f0 + (f1 - f0) * bump(d, c, w * 1.15), q) * bump(d, c, w)
def metal(d, fs, k, g=None):
    """金屬聲：不成倍數的泛音，越高消失越快。"""
    t = T(d); g = g or [1 / (i + 1) ** .6 for i in range(len(fs))]
    return sum(a * np.sin(2 * np.pi * f * t + i) * np.exp(-t * k * (1 + .35 * i)) for i, (f, a) in enumerate(zip(fs, g)))
def bell(m, d=.35, k=9.):
    t = T(d); f = hz(m); return (np.sin(2 * np.pi * f * t) + .35 * np.sin(4 * np.pi * f * t) + .12 * np.sin(6 * np.pi * f * t)) * np.exp(-t * k)
def thud(d, f0, f1, k, drive=1.8, sweep=14):
    """低音撞擊，加上中頻讓筆電喇叭也聽得到。"""
    t = T(d); p = ph(glide(f0, f1, d, sweep)); return np.tanh(drive * np.sin(p)) * np.exp(-t * k) + .22 * np.sin(4 * p) * np.exp(-t * k * 1.8)
def crush(x, hold, bits=5):
    """降低取樣率與位元數：幻影的故障感。"""
    i = (np.arange(len(x)) // hold) * hold; s = 2 ** (bits - 1); m = np.abs(x).max() + 1e-9; return np.round(x[i] / m * s) / s * m
def grit(d, k, band): t = T(d); return filt(noise(d), 'band', band) * np.exp(-t * k)

# ---------------- 特務：乾淨、方正、像系統確認音 ----------------
def cube(m, d=.09, k=38): t = T(d); return soft_sq(2 * np.pi * hz(m) * t, 2.2) * np.exp(-t * k)   # 方塊的「嗶」
def agent_shot():
    d = .14; t = T(d); p = ph(glide(1700, 440, d, 30))
    return (.8 * np.sin(p) + .35 * soft_sq(p / 2, 2)) * np.exp(-t * 27) + .22 * filt(noise(d), 'high', 4500) * np.exp(-t * 90)
def agent_shot_sync():
    d = .3; t = T(d); p = ph(glide(2100, 330, d, 20))
    x = (.8 * np.sin(p) + .5 * soft_sq(p / 2, 2.4)) * np.exp(-t * 14) + .3 * filt(noise(d), 'high', 4000) * np.exp(-t * 60)
    return mix((0, x), (.012, .42 * bell(A5, .28, 13)), (.03, .32 * bell(E6, .26, 14)))
def agent_melee():
    d = .3; return mix((0, whoosh(d, .1, .05, 350, 1700) * 1.3), (.09, .5 * thud(.16, 240, 95, 24)), (.085, .28 * cube(A4, .1, 34)), (.1, .2 * cube(E5, .08, 44)))
def agent_melee_finish():
    x = mix((0, whoosh(.34, .13, .065, 300, 1500) * 1.1), (.15, 1.0 * thud(.5, 210, 48, 8.5, 2.2)), (.15, .55 * grit(.3, 17, [400, 4200])),
            (.17, .24 * cube(A4, .1, 30)), (.215, .2 * cube(E5, .1, 30)), (.26, .16 * cube(A5, .1, 30)))
    return verb(x, .35, .18)
def agent_takeover():                                                  # 丟出方塊 → 落地鎖定 → 展開接管場
    d = 1.0; t = T(d); op = np.clip(t / .22, 0, 1)
    field = sum(g * np.sin(2 * np.pi * hz(m) * t * (1 + det)) for m, g, det in ((A3, .8, 0), (E4, .7, .0015), (A4, .6, -.0012), (E5, .28, .001)))
    field = field * op * np.exp(-np.clip(t - .3, 0, 9) * 4.2) * (1 + .25 * np.sin(2 * np.pi * 9 * t))
    rise = sweepband(noise(.42), np.linspace(400, 4200, len(T(.42))), 2.5) * bump(.42, .26, .11)
    x = mix((0, .3 * np.sin(ph(line(.17, (0, 500), (.17, 1250)))) * bump(.17, .08, .05)), (.17, .85 * thud(.3, 260, 70, 13)),
            (.17, .3 * cube(A4)), (.225, .3 * cube(D5)), (.28, .32 * cube(E5)), (.2, .5 * rise), (.27, .42 * field))
    return verb(x, .6, .25)
def agent_pulse():                                                     # Q 衝擊波
    d = .7; t = T(d); w = whoosh(d, .1, .13, 500, 3000, 1.1)
    return verb(mix((0, thud(d, 260, 46, 6, 1.9, 9)), (0, .6 * w), (.0, .3 * np.sin(ph(glide(1320, 220, d, 9))) * np.exp(-t * 10))), .5, .22)
def agent_shield():                                                    # E 電磁護盾
    d = .8; t = T(d); up = 1 + .06 * (1 - np.exp(-t * 16)) - .06
    x = sum(g * np.sin(ph(hz(m) * up * np.ones_like(t))) for m, g in ((A3, 1), (E4, .7), (A4, .5), (D5, .28)))
    x = x * (1 + .3 * np.sin(2 * np.pi * 15 * t)) * atk(d, .035) * np.exp(-t * 4.4)
    return verb(mix((0, .55 * x), (0, .28 * filt(noise(.12), 'band', [1800, 7000]) * np.exp(-T(.12) * 34)), (.02, .22 * bell(E6, .35, 10))), .5, .28)
def agent_overload():                                                  # R 過載
    d = .62; t = T(d); f = 110 * 2 ** (2 * np.clip(t / .4, 0, 1) ** 1.2); p = ph(f); e = atk(d, .02) * np.exp(-np.clip(t - .4, 0, 9) * 15)
    x = filt((soft_sq(p, 2.4) * .6 + np.sin(2 * p) * .7 + .25 * soft_sq(4 * p, 2)) * e, 'low', 5600)
    clicks = [(.05 * i + .0, .16 * cube(A5, .035, 95)) for i in range(8)]
    return verb(mix((0, x), (.4, .5 * bell(A5, .4, 9)), (.4, .35 * bell(E6, .4, 10)), *clicks), .4, .2)

# ---------------- 幻影：輕、快、會跳針 ----------------
def pew(f0, f1, d, k, wob=0.): t = T(d); return np.sin(ph(glide(f0, f1, d, k) * (1 + wob * np.sin(2 * np.pi * 70 * t))))
def phantom_shot():                                                    # 兩發細光束，帶一點電流的沙沙聲
    d = .115; t = T(d)
    def one(r):
        p = ph(glide(2700 * r, 520 * r, d, 30)); z = np.sin(p + 2.6 * np.exp(-t * 30) * np.sin(1.51 * p))            # 調頻：比純音更像電流
        return z * np.exp(-t * 30) + .4 * np.sin(p / 2) * np.exp(-t * 24) + .3 * filt(noise(d), 'band', [2500, 9000]) * np.exp(-t * 75)
    return mix((0, one(1.)), (.026, .9 * one(1.17)))
def phantom_melee():
    d = .2; return mix((0, whoosh(d, .065, .033, 900, 3800, 1.3) * 1.2), (.05, .3 * crush(pew(1500, 500, .09, 20) * np.exp(-T(.09) * 32), 9)), (.06, .35 * thud(.09, 300, 130, 36)))
def phantom_melee_finish():
    d = .42; return verb(mix((0, whoosh(.2, .07, .035, 800, 3200)), (.1, 1.15 * whoosh(.3, .1, .05, 900, 4600)), (.05, .3 * crush(pew(700, 2300, .22, -4) * bump(.22, .13, .06), 8)),
                             (.2, .7 * thud(.2, 320, 90, 19)), (.2, .3 * grit(.1, 32, [1500, 7000]))), .25, .16)
def phantom_backdoor():                                                # 短倒吸 → 消失 → 在另一邊出現。按下就瞬移，所以消失聲要在 0.1 秒內
    d = .1; t = T(d); suck = (sweepband(noise(d), np.linspace(700, 5200, len(t)), 2) * .9 + .5 * np.sin(ph(line(d, (0, 420), (d, 1700))))) * (t / d) ** 1.6
    pop = pew(1900, 260, .16, 24) * np.exp(-T(.16) * 26)
    st = crush(pew(2600, 1300, .045, 20) * np.exp(-T(.045) * 30), 12)
    x = mix((0, suck), (.085, .9 * pop), (.085, .45 * thud(.14, 260, 90, 24)), (.16, .5 * st), (.205, .4 * st), (.25, .3 * st), (.295, .2 * st), (.12, .22 * bell(D6, .4, 9)))
    return verb(x, .45, .28)
def phantom_blades():                                                  # Q 三枚飛刃，一枚比一枚高
    def blade(m): d = .2; t = T(d); return whoosh(d, .05, .032, 1500, 5200, 2) * .9 + .34 * np.sin(ph(hz(m) * (1 + .5 * np.exp(-t * 30)))) * np.exp(-t * 17) * (1 + .5 * np.sin(2 * np.pi * 42 * t))
    return verb(mix((0, blade(A5)), (.075, blade(D6)), (.15, blade(E6))), .3, .22)
def phantom_phase():                                                   # E 相位閃：梳狀濾波造成的穿透感
    d = .75; t = T(d); n = filt(noise(d), 'band', [300, 8500]) + .5 * sum(np.sin(2 * np.pi * hz(m) * t) for m in (A3, E4, D5))
    dl = (2.2 + 5.5 * (t / d) ** .7 * (1 + .12 * np.sin(2 * np.pi * 5 * t))) * SR / 1000; i = np.arange(len(t)) - dl
    y = n + .85 * np.interp(i, np.arange(len(t)), n, left=0)
    y = y * np.clip(t / .05, 0, 1) * np.exp(-t * 4.6)
    return verb(mix((0, .6 * y), (0, .45 * np.sin(ph(line(.3, (0, 1500), (.3, 380)))) * np.exp(-T(.3) * 11))), .4, .24)
def phantom_copy():                                                    # R 複製貼上：同一聲「嗶嗶」重複三次，一次比一次像複製品
    def unit(c): d = .085; t = T(d); y = (soft_sq(2 * np.pi * hz(A4) * t, 1.6) * (t < .036) + soft_sq(2 * np.pi * hz(E5) * t, 1.6) * (t >= .042)) * np.exp(-((t % .042)) * 24); return crush(y, c, 5) if c > 1 else y
    d = .5; t = T(d); split = sum(np.sin(2 * np.pi * hz(A4) * r * t) for r in (1, 1.012, .988)) * np.exp(-t * 8) * atk(d, .01)
    return verb(mix((0, .75 * unit(1)), (.12, .65 * unit(5)), (.24, .6 * unit(11)), (.34, .22 * split), (.34, .4 * whoosh(.3, .07, .05, 900, 4200))), .35, .22)

# ---------------- 破壁者：重、厚、鐵和火 ----------------
IRON = (173, 291, 437, 618, 911, 1270)
def breaker_shot():
    d = .34; t = T(d); blast = np.tanh(2.6 * filt(noise(d), 'band', [180, 5200]) * np.exp(-t * 21))
    pel = [(rng.uniform(0, .014), .16 * pew(f, f * .25, .1, 26) * np.exp(-T(.1) * 34)) for f in (1300, 1550, 1800, 2100, 2450)]
    return mix((0, .75 * blast), (0, .95 * thud(d, 210, 52, 13, 2.2, 22)), (.13, .12 * metal(.07, (1900, 2830), 60)), *pel)
def heavy(d, c, w, lo=1.0):
    """大劍：低沉的風聲加上全息火焰的嗡嗡聲。"""
    t = T(d); hum = np.tanh(1.8 * (np.sin(ph(82 + 60 * bump(d, c, w))) + .6 * np.sin(ph(164 + 124 * bump(d, c, w))))) * (1 + .45 * np.sin(2 * np.pi * 31 * t))
    return whoosh(d, c, w, 160, 950, 1.1) * 1.35 + .42 * lo * hum * bump(d, c, w * 1.15) + .16 * filt(noise(d), 'band', [2500, 7000]) * bump(d, c, w * .8)
def breaker_melee(): return verb(mix((0, heavy(.55, .2, .1)), (.21, .1 * metal(.4, IRON, 9))), .3, .14)
def breaker_melee_finish():
    x = mix((0, 1.05 * heavy(.6, .23, .11, 1.2)), (.3, 1.25 * thud(.6, 190, 40, 6.5, 2.4, 11)), (.3, .6 * np.tanh(2 * grit(.4, 11, [250, 3600]))), (.3, .3 * metal(.7, IRON, 6)))
    return verb(x, .45, .18)
def breaker_opendoor():                                                # 衝刺 0.3 秒 → 撞開
    d = .36; t = T(d); eng = np.tanh(2.4 * (np.sin(ph(line(d, (0, 62), (d, 175)))) + .5 * np.sin(ph(line(d, (0, 125), (d, 352)))))) * (t / d) ** .8
    rush = sweepband(noise(d), np.linspace(220, 1900, len(t)), 1.2) * (t / d) ** 1.4
    x = mix((0, .55 * eng), (0, 1.0 * rush), (.35, 1.35 * thud(.75, 230, 38, 5.2, 2.6, 11)), (.35, .8 * np.tanh(2.4 * grit(.5, 10, [220, 4600]))), (.355, .42 * metal(.9, IRON, 5)), (.47, .28 * grit(.3, 14, [900, 5200])))
    return verb(x, .55, .2)
def rubble(d, n, band=(500, 3800)):
    o = np.zeros(len(T(d)) + SR // 5)
    for _ in range(n):
        i = int(rng.uniform(0, 1) ** 1.6 * (len(o) - SR // 8)); k = grit(.05, rng.uniform(60, 140), band) * rng.uniform(.2, 1) * (1 - i / len(o)); o[i:i + len(k)] += k
    return o
def breaker_quake():                                                   # Q 震地
    d = 1.0; t = T(d); rumble = np.tanh(2 * filt(noise(d), 'low', 170) * 3) * np.exp(-t * 4) * (1 + .5 * np.sin(2 * np.pi * 17 * t))
    return verb(mix((0, 1.3 * thud(d, 170, 34, 4.2, 2.6, 8)), (.0, .55 * grit(.35, 14, [250, 2600])), (.03, .7 * rumble), (.1, .55 * rubble(.6, 34))), .5, .18)
def breaker_door():                                                    # E 防火門：落下 → 鎖上 → 火牆啟動
    d = .7; t = T(d); hum = np.tanh(1.4 * (np.sin(2 * np.pi * hz(A2) * t) + .6 * np.sin(2 * np.pi * hz(E3) * t) + .4 * np.sin(2 * np.pi * hz(A3) * t))) * atk(d, .08) * np.exp(-t * 4.5)
    slide = sweepband(noise(.13), np.linspace(1600, 420, len(T(.13))), 1.6) * (T(.13) / .13) ** .7
    return verb(mix((0, .7 * slide), (.12, 1.15 * thud(.5, 185, 52, 9.5, 2.3)), (.12, .5 * metal(.8, IRON, 5.5)), (.12, .45 * grit(.16, 26, [600, 5000])), (.25, .22 * metal(.12, (1480, 2210, 3170), 38)), (.2, .36 * hum), (.2, .16 * filt(noise(d), 'band', [900, 4200]) * np.exp(-t * 5))), .4, .18)
def breaker_repair():                                                  # R 搶修模式：扳手三下 → 電源接通
    ratchet = lambda: mix(*[(.017 * i, (.5 + .13 * i) * mix((0, metal(.05, (1250, 1980, 2870), 75)), (0, .5 * grit(.03, 130, [1500, 7000])))) for i in range(4)])
    d = .6; t = T(d); f = hz(A2) * 2 ** (1.0 * np.clip(t / .22, 0, 1)); on = np.tanh(1.7 * (np.sin(ph(f)) + .5 * np.sin(ph(2 * f)) + .25 * np.sin(ph(3 * f)))) * atk(d, .03) * np.exp(-np.clip(t - .2, 0, 9) * 6.5)
    return verb(mix((0, .42 * ratchet()), (.13, .46 * ratchet()), (.26, .5 * ratchet()), (.38, .7 * thud(.2, 220, 85, 17)), (.38, .6 * on), (.58, .28 * bell(E4, .5, 7)), (.58, .24 * bell(A4, .5, 7))), .4, .18)

# ---------------- 獵手：精準、冷、訊號與刀 ----------------
STEEL = (2350, 3710, 5230, 6890)
def crack(d, k=30): t = T(d); return np.tanh(3 * filt(noise(d), 'band', [2400, 11000]) * np.exp(-t * k * 2.6)) + .22 * filt(noise(d), 'band', [1600, 5200]) * np.exp(-t * k * .6)
def rail(d, f0, f1, k, dec): t = T(d); p = ph(glide(f0, f1, d, k)); return (np.sin(p) + .45 * np.sin(2.76 * p) * np.exp(-t * dec)) * np.exp(-t * dec)   # 電磁軌道的尖銳滑音
def hunter_shot():
    return mix((0, .7 * crack(.2, 34)), (0, .85 * rail(.34, 3400, 420, 17, 13)), (0, .28 * thud(.12, 330, 140, 30)), (.02, .1 * metal(.3, STEEL, 12)))
def hunter_shot_aimed():
    x = mix((0, .85 * crack(.3, 24)), (0, .9 * rail(.6, 4300, 300, 10, 7)), (0, .6 * thud(.35, 300, 75, 13, 2.2)), (.015, .26 * bell(A5, .6, 6)), (.02, .13 * metal(.5, STEEL, 7)))
    return verb(x, .55, .26)
def slash(c, w, hi, ring):
    d = c + w * 3 + .12; return mix((0, whoosh(d, c, w, 1700, hi, 1.8) * 1.25), (c, ring * metal(.24, STEEL, 17)))
def hunter_melee(): return mix((0, slash(.045, .024, 5600, .13)), (.085, 1.1 * slash(.045, .024, 6400, .16)))
def hunter_lockon():                                                   # 越來越快的嗶聲 → 鎖定
    tick = lambda m, d=.035: np.sin(2 * np.pi * hz(m) * T(d)) * np.exp(-T(d) * 60)
    at = (0, .065, .115, .15); lock = soft_sq(2 * np.pi * hz(A5) * T(.05), 1.4)
    x = mix(*[(a, .55 * tick(E6)) for a in at], (.185, .55 * lock * np.exp(-T(.05) * 20)), (.235, .6 * (bell(A5, .5, 8) + .6 * bell(E6, .5, 9))), (.185, .4 * thud(.12, 300, 120, 28)), (.18, .25 * grit(.04, 90, [2000, 8000])))
    return verb(x, .4, .22)
def hunter_pierce():                                                   # Q 穿甲彈：拉槍機、上膛、充能，下一發才開火
    bolt = lambda f, g: g * mix((0, metal(.09, (f, f * 1.57, f * 2.31, f * 3.1), 42)), (0, .8 * grit(.05, 80, [900, 7000])), (0, .7 * thud(.07, 330, 150, 42)))
    d = .42; t = T(d); ch = np.sin(ph(line(d, (0, 330), (d, 1320)))) + .35 * np.sin(ph(line(d, (0, 660), (d, 2640))))
    return verb(mix((0, bolt(820, .7)), (.11, bolt(1080, .85)), (.17, .42 * ch * (t / d) ** .8 * np.exp(-np.clip(t - .36, 0, 9) * 60)), (.55, .45 * bell(E6, .3, 13))), .3, .16)
def hunter_spin():                                                     # E 迴旋刀：一圈四次掠過
    parts = [(.0 + .062 * i, (1 - .13 * i) * (whoosh(.2, .055, .03, 1500, 5200 - 500 * i, 1.8) * 1.2)) for i in range(4)]
    return verb(mix(*parts, (.05, .2 * metal(.42, STEEL, 9)), (.2, .4 * whoosh(.35, .12, .08, 400, 1500))), .3, .2)
def hunter_trace():                                                    # R 日誌追蹤：聲納、回波、資料捲動
    d = .55; t = T(d); ping = (np.sin(2 * np.pi * hz(E5) * t) + .3 * np.sin(2 * np.pi * hz(E6) * t)) * np.exp(-t * 13) * atk(d, .004)
    ticks = [(.12 + .034 * i, .13 * np.sin(2 * np.pi * hz(m) * T(.022)) * np.exp(-T(.022) * 110)) for i, m in enumerate((A6, E6, A6, D6, E6, A6, D6, A6, E6, A6, D6, E6))]
    return verb(mix((0, .8 * ping), (.3, .42 * ping), (.6, .2 * ping), (0, .3 * thud(.16, 240, 110, 20)), *ticks), .5, .22)

# ---------------- 輸出 ----------------
# id: (函式, 目標響度, 最長秒數)。響度是 K 加權、最大 100 ms；基準為原有音效：射擊 -18.9、閃避 -15.1、護盾 -15.5、衝擊波 -9.9。
SOUNDS = {
    'agent_shot': (agent_shot, -18.9, .14), 'agent_shot_sync': (agent_shot_sync, -15.8, .32),
    'agent_melee': (agent_melee, -15.0, .32), 'agent_melee_finish': (agent_melee_finish, -12.0, .75),
    'agent_takeover': (agent_takeover, -12.2, 1.45), 'agent_pulse': (agent_pulse, -11.0, 1.1), 'agent_shield': (agent_shield, -14.2, 1.1), 'agent_overload': (agent_overload, -13.2, .95),
    'phantom_shot': (phantom_shot, -18.9, .14), 'phantom_melee': (phantom_melee, -16.2, .2), 'phantom_melee_finish': (phantom_melee_finish, -13.6, .5),
    'phantom_backdoor': (phantom_backdoor, -12.8, .8), 'phantom_blades': (phantom_blades, -13.6, .6), 'phantom_phase': (phantom_phase, -14.0, .95), 'phantom_copy': (phantom_copy, -13.8, .85),
    'breaker_shot': (breaker_shot, -14.2, .34), 'breaker_melee': (breaker_melee, -13.2, .7), 'breaker_melee_finish': (breaker_melee_finish, -10.6, 1.1),
    'breaker_opendoor': (breaker_opendoor, -9.6, 1.4), 'breaker_quake': (breaker_quake, -9.8, 1.3), 'breaker_door': (breaker_door, -11.2, 1.1), 'breaker_repair': (breaker_repair, -13.0, 1.2),
    'hunter_shot': (hunter_shot, -15.0, .36), 'hunter_shot_aimed': (hunter_shot_aimed, -11.6, .85), 'hunter_melee': (hunter_melee, -15.4, .36),
    'hunter_lockon': (hunter_lockon, -13.4, .85), 'hunter_pierce': (hunter_pierce, -13.6, .9), 'hunter_spin': (hunter_spin, -13.0, .7), 'hunter_trace': (hunter_trace, -13.8, 1.35),
}
def _k():
    from math import tan, pi
    K = tan(pi * 1681.974450955533 / SR); Q = .7071752369554196; Vh = 10 ** (3.999843853973347 / 20); Vb = Vh ** .4996667741545416; a = 1 + K / Q + K * K
    s1 = [(Vh + Vb * K / Q + K * K) / a, 2 * (K * K - Vh) / a, (Vh - Vb * K / Q + K * K) / a, 1, 2 * (K * K - 1) / a, (1 - K / Q + K * K) / a]
    K = tan(pi * 38.13547087602444 / SR); Q = .5003270373238773; a = 1 + K / Q + K * K
    return np.array([s1, [1, -2, 1, 1, 2 * (K * K - 1) / a, (1 - K / Q + K * K) / a]])
KW = _k()
def loudness(x):
    y = sosfilt(KW, np.concatenate([x, np.zeros(SR // 4)])); n = SR // 10; c = np.cumsum(np.concatenate([[0], y * y])); return -.691 + 10 * np.log10(((c[n:] - c[:-n]) / n).max() + 1e-12)
def finish(x, target, limit):
    x = filt(np.asarray(x, float), 'high', 30); x = x[:int(limit * SR)]
    f = min(int(.25 * len(x)), int(.12 * SR)); x[-f:] *= .5 + .5 * np.cos(np.linspace(0, np.pi, f)); x[:16] *= np.linspace(0, 1, 16)
    for _ in range(6):                                                 # 對到目標響度；峰值超過 0.85 就柔性壓縮
        x = x * 10 ** ((target - loudness(x)) / 20); p = np.abs(x).max()
        if p <= .85: break
        x = np.tanh(x * 1.15 / .85) * .85 / np.tanh(1.15 * max(p / .85, 1)) if p > .86 else x * .85 / p
    p = np.abs(x).max(); return x * min(1, .85 / p)
def main():
    global rng
    os.makedirs(OUT, exist_ok=True)
    for name, (fn, target, limit) in SOUNDS.items():
        rng = np.random.default_rng(zlib.crc32(name.encode())); y = finish(fn(), target, limit)
        with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
    print(len(SOUNDS), '個音效 →', os.path.abspath(OUT))
if __name__ == '__main__': main()
