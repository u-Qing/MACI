"""《怪物討伐：賽博入侵》擴充版：五隻 Boss 的專屬普攻與技能音效。全部由數學波形合成，沒有使用任何取樣素材。
用法：python3 audio_source/synth_bosses.py [輸出資料夾]（同資料夾要有 synth_heroes.py、synth_enemies.py，共用工具）
音色：神經元核心＝電流；勒索母體＝鎖鏈與機械；拜占庭＝三個不同步的聲音；量子母體＝玻璃與低頻；Root Genesis＝鍵盤與大地。
"""
import os, sys, wave, zlib
import numpy as np
import synth_heroes as H
import synth_enemies as E
from synth_heroes import (SR, T, filt, ph, glide, line, soft_sq, bump, atk, mix, verb, sweepband, whoosh, metal, bell,
                          thud, crush, grit, pew, rubble, hz, finish, A2, D3, E3, A3, D4, E4, G4, A4, D5, E5, G5, A5, D6, E6)
from synth_enemies import growl, roar, TRI, tight
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Resources/BossSfx')
noise = lambda d: H.noise(d)
R = lambda a, b: H.rng.uniform(a, b)

# ---------------- 各 Boss 的音色 ----------------
def zap(d, k=9., f=118.):
    """電流：不規則開關的高頻雜訊，加上變壓器般的嗡聲。"""
    t = T(d); n = len(t); s = int(.0028 * SR); g = np.repeat(H.rng.random(n // s + 1) > .42, s)[:n].astype(float); g = filt(g, 'low', 900)
    return (.9 * filt(noise(d), 'band', [1300, 8200]) * g + .55 * soft_sq(ph(f * (1 + .25 * g)), 4) * (.4 + .6 * g)) * np.exp(-t * k)
def link(f, g=1.): return g * mix((0, metal(.13, (f, f * 1.47, f * 2.09, f * 2.96), 30)), (0, .6 * grit(.04, 90, [1200, 6000])))
def rattle(d, n, f0=900, f1=600): return mix(*[(d * i / n + R(0, .008), link(f0 + (f1 - f0) * i / n + R(-60, 60), R(.35, .7))) for i in range(n)])
def res(x, r): return np.interp(np.arange(0, len(x) - 1, r), np.arange(len(x)), x)
def three(x, gap=.03): return mix((0, x), (gap, .75 * res(x, 1.06)), (gap * 2.3, .6 * res(x, .945)))   # 拜占庭：三個身體不同步
def glass(d, fs, k, trem=0.):
    t = T(d); return sum(g * np.sin(2 * np.pi * f * t + i * 1.3) * np.exp(-t * k * (1 + .2 * i)) for i, (f, g) in enumerate(fs)) * (1 - trem * (.5 + .5 * np.sin(2 * np.pi * 11 * t)))
def key(heavy=False):
    """鍵盤敲擊。"""
    f = 1.6 if heavy else 1; return mix((0, .8 * grit(.02, 190 / f, [1800, 7500])), (0, .5 * f * thud(.05, 520 / f, 210 / f, 70 / f)), (.028, .3 * grit(.015, 260, [2500, 8000])))

# ---------------- 共用 ----------------
def boss_ground_warn():                                                # 0.7 秒：近身攻擊與根系穿刺的地面預告，結尾就是攻擊
    d = .7; t = T(d); r = t / d; p = ph(150 * 2 ** (1.3 * r ** 1.4)); x = (np.sin(p) + .6 * np.sin(TRI * p) + .3 * soft_sq(p, 2)) * (.45 + .55 * np.sin(ph(5 + 17 * r)) ** 2)
    beep = lambda f, g: g * filt(soft_sq(2 * np.pi * f * T(.07), 3) + .7 * soft_sq(2 * np.pi * f * TRI * T(.07), 2), 'low', 6000) * np.exp(-T(.07) * 14)      # 三聲往上的警示，混戰中也聽得到
    return mix((0, .6 * x * (.25 + .75 * r)), (0, .35 * sweepband(noise(d), 300 + 1700 * r ** 2, 2) * r), (0, beep(660, .55)), (.24, beep(784, .65)), (.48, beep(988, .8)))
def boss_skill_title():                                                # 大技能名稱出現
    d = 1.0; t = T(d); br = sum(g * np.tanh(1.6 * np.sin(ph(f * (1 - .012 * np.exp(-t * 9)) * np.ones(len(t))) + .8 * np.sin(ph(f * .5 * np.ones(len(t)))))) for f, g in ((hz(A2), 1), (hz(A2) * TRI, .7), (hz(A3), .5)))
    return verb(mix((0, .95 * filt(br, 'band', [160, 4200]) * atk(d, .015) * np.exp(-t * 3)), (0, .7 * thud(.7, 140, 42, 7, 2.5)), (0, .3 * grit(.2, 22, [500, 5000]))), .7, .25)
def boss_break_ok():                                                   # 破解成功、Boss 硬直：玩家的獎勵聲，唯一和諧往上的聲音
    crack = mix((0, .7 * metal(.4, (1210, 1930, 2870, 4100), 11)), (0, .8 * grit(.12, 30, [1200, 8000])), (0, .8 * thud(.3, 220, 60, 12)))
    return verb(mix((0, crack), (.07, .42 * bell(A4, .5, 7)), (.14, .42 * bell(E5, .5, 7)), (.21, .5 * bell(A5, .7, 5)), (.21, .3 * bell(E6, .6, 6))), .6, .25)

# ---------------- 1 神經元核心 ----------------
def neuro_wave():                                                      # 腦波彈，每組一次（間隔 0.18 秒）
    d = .17; t = T(d); p = ph(430 + 150 * np.sin(2 * np.pi * 13 * t)); return (np.sin(p) + .5 * np.sin(1.5 * p)) * atk(d, .004) * np.exp(-t * 17) + .3 * zap(d, 30)
def neuro_sweep():                                                     # 樹突橫掃
    d = .5; return verb(mix((0, 1.0 * whoosh(d, .1, .065, 300, 2100, 1.2)), (.03, .75 * zap(.42, 8, 95)), (.07, .6 * thud(.25, 230, 70, 15))), .25, .14)
def neuro_synapse():                                                   # 連環突觸：每個圈放電一次，尖而脆，不要像槍
    d = .34; t = T(d); arc = np.sin(ph(2100 + 900 * np.repeat(H.rng.random(len(t) // 330 + 1), 330)[:len(t)])) * np.exp(-t * 15)
    return verb(mix((0, 1.1 * zap(d, 11, 190)), (0, .5 * arc), (0, .5 * pew(4600, 900, .12, 26) * np.exp(-T(.12) * 24)), (0, .25 * thud(.1, 420, 180, 34))), .3, .2)
def neuro_descent():                                                   # 梯度下降：滑行 0.35 秒 → 停下衝擊
    d = .36; t = T(d); r = t / d; sl = (.7 * np.sin(ph(line(d, (0, 620), (d, 140)))) + .4 * soft_sq(ph(line(d, (0, 310), (d, 70))), 2)) * (.4 + .6 * r) + .7 * sweepband(noise(d), line(d, (0, 2200), (d, 450)), 1.6)
    return verb(mix((0, .6 * sl), (.35, 1.2 * thud(.5, 200, 44, 8, 2.4)), (.35, .5 * zap(.3, 14, 100)), (.35, .4 * grit(.15, 24, [400, 3500]))), .35, .16)
def pulse_run(notes, harsh):
    """電流沿線跑 1.2 秒：一串越來越密的電花。"""
    at = np.linspace(0, 1, len(notes)) ** .85 * 1.1; d = 1.2; t = T(d); hum = soft_sq(ph(np.interp(t, at, [hz(n) / 4 for n in notes])), 3)
    parts = [(a, (.45 + .4 * harsh) * mix((0, np.sin(ph(np.full(len(T(.11)), hz(n) * (TRI if harsh and i % 2 else 1)))) * np.exp(-T(.11) * 30)), (0, .55 * zap(.1, 30, 150)))) for i, (a, n) in enumerate(zip(at, notes))]
    return mix((0, .2 * (1 + harsh) * hum * bump(d, .6, .55)), *parts)
def neuro_pulse_out(): return verb(pulse_run((A4, D5, E5, G5, A5, D6, E6, A5 + 12), 0), .3, .18)
def neuro_pulse_back(): return verb(pulse_run((A5 + 12, E6, D6, A5, G5, E5, D5, A4), .8), .3, .18)

# ---------------- 2 加密勒索母體 ----------------
def ransom_block():                                                    # 區塊彈，每塊一次
    d = .3; t = T(d); return mix((0, .9 * thud(d, 240, 78, 15, 2.6)), (0, .5 * crush(soft_sq(ph(glide(420, 190, .16, 14)), 3) * np.exp(-T(.16) * 16), 14, 4)), (0, .5 * link(640, .8)), (.035, .4 * link(520, .7)))
def ransom_chain():                                                    # 鎖鏈甩擊，每甩一次
    return verb(mix((0, .55 * rattle(.12, 6, 760, 1180)), (0, 1.1 * whoosh(.3, .11, .05, 400, 2400, 1.3)), (.13, 1.0 * link(470)), (.13, .7 * thud(.2, 250, 80, 19)), (.15, .35 * rattle(.14, 5, 700, 480))), .25, .14)
def ransom_lockcover():                                                # 加密掩體：上鎖 → 0.9 秒後炸開
    lock = mix((0, link(880, .8)), (.07, link(620, 1.0))); bp = lambda f: filt(soft_sq(2 * np.pi * f * T(.05), 3), 'low', 5000) * np.exp(-T(.05) * 16)
    return verb(mix((0, lock), *[(.25 + .16 * i, (.28 + .07 * i) * bp(740 + 60 * i)) for i in range(4)], (.9, 1.1 * thud(.4, 230, 56, 10, 2.4)), (.9, .7 * np.tanh(2 * grit(.3, 14, [500, 5500]))), (.9, .5 * metal(.4, (610, 930, 1480, 2330), 11))), .35, .16)
def ransom_wall():                                                     # 橫向擴散：整排子彈壓過來
    d = 1.5; t = T(d); e = bump(d, .55, .5); x = np.tanh(1.6 * (np.sin(ph(74 + 30 * e)) + .7 * np.sin(ph((74 + 30 * e) * 1.5)) + .4 * soft_sq(ph(148 + 60 * e), 3))) * (.65 + .35 * np.sin(2 * np.pi * 21 * t))
    return verb(mix((0, .7 * x * e), (0, .8 * sweepband(noise(d), 400 + 1500 * e, 1.5) * e), (0, .7 * thud(.35, 200, 60, 11)), (.02, .35 * rattle(.8, 16, 900, 700))), .4, .16)
def ransom_wave():                                                     # 勒索加密：擴散的波
    d = 1.3; t = T(d); return verb(mix((0, 1.0 * thud(.6, 180, 42, 7, 2.4)), (0, .5 * (np.sin(ph(glide(900, 210, d, 2.4))) + .7 * np.sin(ph(glide(900 * TRI, 210 * TRI, d, 2.4)))) * np.exp(-t * 2.6) * (1 - .5 * (.5 + .5 * np.sin(2 * np.pi * 17 * t)))),
                                (0, .7 * sweepband(noise(d), glide(3400, 420, d, 2.6), 1.6) * np.exp(-t * 2.6))), .5, .2)
def ransom_locked():                                                   # 你的技能被鎖住：鎖上＋兩聲拒絕
    no = lambda f: filt(soft_sq(2 * np.pi * f * T(.13), 4) + .7 * soft_sq(2 * np.pi * f * 1.06 * T(.13), 4), 'low', 2600) * atk(.13, .004) * np.clip((.13 - T(.13)) / .03, 0, 1)
    return verb(mix((0, 1.0 * link(520)), (0, .8 * thud(.2, 260, 80, 17)), (.07, .8 * link(390)), (.2, .5 * no(233)), (.38, .5 * no(175))), .3, .14)
def ransom_unlock():                                                   # 金鑰打破，技能解鎖
    return verb(mix((0, .6 * metal(.3, (1480, 2210, 3390, 4700), 15)), (0, .5 * grit(.08, 45, [2500, 9000])), (.06, .6 * link(980, .7)), (.13, .5 * bell(D5, .4, 9)), (.2, .5 * bell(A5, .5, 8)), (.27, .55 * bell(D6, .6, 6))), .5, .22)

# ---------------- 3 拜占庭崩解體 ----------------
def byz_delay():                                                       # 延遲彈：射出
    d = .28; t = T(d); return three((np.sin(ph(glide(980, 420, d, 12))) + .5 * soft_sq(ph(glide(490, 210, d, 12)), 2)) * np.exp(-t * 15) + .4 * grit(d, 40, [900, 5000]), .02)
def byz_delay_go():                                                    # 停住的子彈重新瞄準、射出（放行在 0.12 秒）
    tick = lambda f: np.sin(2 * np.pi * f * T(.04)) * np.exp(-T(.04) * 60); d = .24; t = T(d)
    return mix((0, .5 * tick(1760)), (.06, .5 * tick(1865)), (.12, .9 * three((np.sin(ph(line(d, (0, 480), (d, 1500)))) + .5 * np.sin(ph(line(d, (0, 480 * TRI), (d, 1500 * TRI))))) * np.exp(-t * 15) + .6 * whoosh(d, .04, .035, 800, 3400), .018)))
def byz_ring():                                                        # 崩解環
    d = .55; t = T(d); return verb(mix((0, .95 * thud(d, 190, 50, 9.5, 2.4)), (0, .5 * three(glass(.4, ((523, 1), (740, .8), (1108, .6), (1567, .4)), 9), .035)), (0, .8 * sweepband(noise(d), 500 + 2600 * bump(d, .09, .1), 1.4) * np.exp(-t * 8)), (.08, .5 * rubble(.35, 18, (700, 4800)))), .35, .18)
def byz_forge():                                                       # 偽造訊息：三個身體同時開火，每輪一次
    d = .3; t = T(d); x = filt(soft_sq(ph(glide(560, 130, d, 15)), 2.6) * np.exp(-t * 13), 'low', 3600) + .4 * thud(d, 210, 80, 20); return verb(mix((0, x), (.045, .7 * res(x, 1.19)), (.1, .6 * res(x, .84))), .25, .16)
def byz_fork():                                                        # 分叉鏈發射：一條光束分成兩條，音高也分開
    d = .55; t = T(d); s = np.clip((t - .1) / .16, 0, 1); f = 520.; a = ph(f * 2 ** (.5 * s)); b = ph(f * 2 ** (-.5 * s)); e = np.where(t < .28, 1, np.exp(-(t - .28) * 14))
    x = np.tanh(1.8 * (np.sin(a) + np.sin(b) + .4 * np.sin(a / 4))) * .65 + .35 * filt(noise(d), 'band', [1600, 7000]); return verb(mix((0, x * e), (0, .6 * thud(.22, 260, 75, 16)), (.1, .35 * metal(.2, (1870, 2650, 3510), 22))), .25, .14)
def byz_vote():                                                        # 舉牌三次：兩聲相同，一聲不同
    g = lambda f: mix((0, .9 * thud(.16, 380, 150, 26, 2)), (0, .7 * glass(.45, ((f, 1), (f * 2.01, .4), (f * 2.99, .2)), 8)), (0, .3 * grit(.03, 110, [1500, 6000])))
    return verb(mix((0, g(440)), (.27, g(440)), (.54, g(440 * TRI))), .5, .22)
def byz_bomb():                                                        # 投票結果：整區轟炸
    b = lambda r: mix((0, 1.1 * thud(.6, 175 * r, 38 * r, 7, 2.6)), (0, .7 * np.tanh(2.2 * grit(.4, 11, [200, 4200])))); return verb(mix((0, b(1)), (.12, .8 * b(1.18)), (.26, .9 * b(.88)), (.15, .4 * rubble(.7, 30))), .6, .22)

# ---------------- 4 後量子奇點母體 ----------------
def quantum_curve():                                                   # 引力彎彈，每輪一次：音高像都卜勒一樣彎過去
    d = .5; t = T(d); f = 760 * 2 ** (-.9 * (1 / (1 + np.exp(-(t - .17) * 26)))); x = np.sin(ph(f)) + .5 * np.sin(ph(f * 2.003)) + .3 * np.sin(ph(f * 1.498))
    return verb(mix((0, .8 * x * atk(d, .012) * np.exp(-t * 6.5)), (0, .6 * sweepband(noise(d), f * 2.6, 3) * bump(d, .15, .12)), (0, .4 * thud(.18, 190, 66, 18))), .3, .2)
def quantum_push():                                                    # 斥力場：先收再推
    d = .7; t = T(d); return verb(mix((0, 1.25 * thud(d, 120, 30, 6, 2.6, 6)), (0, .9 * sweepband(noise(d), 180 + 1500 * np.clip(t / .16, 0, 1), 1.2) * np.exp(-t * 6)), (0, .3 * glass(.5, ((330, 1), (495, .7), (667, .4)), 6, .5))), .5, .22)
def quantum_superpose():                                               # 疊加態：兩個音來回不定，1.1 秒時塌縮成一個
    d = 1.12; t = T(d); w = .5 + .5 * np.sin(ph(6 + 16 * (t / d) ** 1.5)); a = glass(d, ((587, 1), (1176, .3)), .2); b = glass(d, ((831, 1), (1660, .3)), .2)
    x = (a * w + b * (1 - w)) * (.35 + .65 * t / d); e = .5
    return verb(mix((0, .5 * x), (1.1, 1.1 * thud(e, 230, 52, 9, 2.4)), (1.1, .5 * glass(e, ((587, 1), (1176, .5), (1765, .3)), 8)), (1.1, .6 * grit(.25, 16, [600, 6500]))), .45, .22)
def quantum_portal():                                                  # 糾纏彈：對面的傳送門打開 0.7 秒
    d = .7; t = T(d); r = t / d; x = np.sin(ph(210 * 2 ** (1.1 * r)) + 1.8 * np.sin(ph(np.full(len(t), 9.)))) + .6 * np.sin(ph(210 * 1.5 * 2 ** (1.1 * r)))
    return .6 * x * (.3 + .7 * r) + .5 * sweepband(noise(d), 500 + 2600 * r, 3) * r + .2 * glass(d, ((1318, 1), (1976, .6)), 1, .8) * r
def quantum_hole():                                                    # 事件視界：持續 4 秒，越來越低、越來越重
    d = 4.0; t = T(d); r = t / d; sh = sum(np.sin(ph(55 * 2 ** (((-t * .55 + i) % 4)))) * np.sin(np.pi * ((-t * .55 + i) % 4) / 4) ** 2 for i in range(4))   # 一直往下掉、永遠掉不完的音
    suck = sweepband(noise(d), 240 + 500 * (.5 + .5 * np.sin(2 * np.pi * (.9 + .9 * r) * t)), 2.2); e = np.clip(t / .35, 0, 1) * (.65 + .35 * r) * np.clip((d - t) / .06, 0, 1)
    return (np.tanh(1.3 * sh) * .8 + .75 * suck + .5 * np.sin(ph(41 + 8 * np.sin(2 * np.pi * .7 * t)))) * e
def quantum_burst():                                                   # 黑洞爆開
    d = .8; t = T(d); return verb(mix((0, 1.2 * thud(d, 210, 30, 5, 2.7, 9)), (0, .7 * sweepband(noise(d), glide(5200, 300, d, 6), 1.3) * np.exp(-t * 5.5)), (0, .4 * glass(.7, ((392, 1), (587, .8), (880, .6), (1318, .4)), 5)), (0, .3 * np.tanh(2 * grit(.3, 14, [300, 3500])))), .6, .24)

# ---------------- 5 Root Genesis Behemoth ----------------
def root_spikes():                                                     # 根系穿刺：七根，每 0.1 秒一根，越來越近
    one = lambda i: mix((0, (.6 + .06 * i) * thud(.18, 260 - 8 * i, 74, 19, 2.4)), (0, .5 * grit(.09, 36, [500, 4200])), (.004, .22 * metal(.1, (720 + 40 * i, 1130 + 60 * i, 1890), 36)))
    return verb(mix(*[(.1 * i, one(i)) for i in range(7)], (.05, .35 * rubble(.7, 22, (300, 2600)))), .3, .16)
def root_slam():                                                       # 巨臂重擊，每砸一半一次
    return verb(mix((0, 1.35 * thud(.8, 160, 32, 5.2, 2.8, 10)), (0, .7 * np.tanh(2.4 * grit(.4, 12, [180, 3400]))), (0, .35 * growl(70, .35, 27) * np.exp(-T(.35) * 8)), (.06, .45 * rubble(.5, 26, (300, 3000)))), .5, .18)
def root_kill():                                                       # kill -9：框鎖住 0.4 秒 → 打擊
    bp = lambda f: filt(soft_sq(2 * np.pi * f * T(.06), 3.4), 'low', 5200) * np.exp(-T(.06) * 12); d = .4; t = T(d)
    return verb(mix((0, .55 * bp(988)), (.1, .5 * bp(988)), (.2, .5 * bp(988)), (.3, .55 * bp(1397)), (0, .35 * growl(90 + 130 * t / d, d, 40) * (t / d)), (.4, 1.2 * thud(.45, 260, 46, 9, 2.6)), (.4, .8 * np.tanh(3 * grit(.18, 24, [700, 7000]))), (.4, .4 * pew(2600, 180, .2, 18) * np.exp(-T(.2) * 13))), .35, .16)
def root_fork():                                                       # fork 炸彈：射出慢速大子彈
    d = .5; t = T(d); return mix((0, .9 * thud(d, 170, 62, 9, 2.2)), (0, .5 * filt(growl(glide(300, 120, d, 8), d, 24, 2), 'low', 2200) * np.exp(-t * 6)), (.04, .3 * crush(pew(420, 840, .14, -8) * bump(.14, .06, .04), 8)))
def root_split():                                                      # 分裂一次：啵的一聲變兩聲
    pop = lambda r: np.sin(ph(line(.08, (0, 260 * r), (.08, 900 * r)))) * np.exp(-T(.08) * 26); return mix((0, .9 * pop(1)), (.05, .75 * pop(1.26)), (0, .4 * crush(grit(.09, 34, [900, 5000]), 7)), (0, .35 * thud(.1, 240, 110, 30)))
def root_type():                                                       # 打指令：rm -rf / 共 8 下，最後按 Enter
    at, p = 0., []
    for i in range(8): p.append((at, (.75 + R(-.12, .12)) * key())); at += R(.075, .125) + (.06 if i in (1, 5) else 0)
    return verb(mix(*p, (at + .12, 1.5 * key(True)), (at + .12, .35 * soft_sq(2 * np.pi * 440 * T(.12), 3) * np.exp(-T(.12) * 14))), .25, .1)
def root_delete():                                                     # 地板被刪除：由上往下一格格消失，再掉進低頻
    d = .5; seq = [(.07 * i, .42 * crush(filt(soft_sq(ph(glide(900 - 105 * i, 260, .1, 12)), 3), 'low', 5000) * np.exp(-T(.1) * 18), 6 + 2 * i, 4)) for i in range(7)]
    return verb(mix(*seq, (.1, .6 * sweepband(noise(.6), glide(4200, 160, .6, 4), 1.5) * np.exp(-T(.6) * 2.5)), (.48, 1.2 * thud(.8, 120, 27, 4.6, 2.6, 7)), (.48, .5 * np.tanh(2 * grit(.4, 12, [150, 2400])))), .55, .2)

# id: (函式, 目標響度, 最長秒數)
SOUNDS = {
    'boss_ground_warn': (boss_ground_warn, -14.5, .7), 'boss_skill_title': (boss_skill_title, -11.0, 1.4), 'boss_break_ok': (boss_break_ok, -11.5, 1.2),
    'neuro_wave': (neuro_wave, -17.5, .17), 'neuro_sweep': (neuro_sweep, -13.5, .6), 'neuro_synapse': (neuro_synapse, -14.0, .42), 'neuro_descent': (neuro_descent, -12.0, .95), 'neuro_pulse_out': (neuro_pulse_out, -14.5, 1.35), 'neuro_pulse_back': (neuro_pulse_back, -12.8, 1.35),
    'ransom_block': (ransom_block, -14.0, .34), 'ransom_chain': (ransom_chain, -13.2, .42), 'ransom_lockcover': (ransom_lockcover, -12.0, 1.5), 'ransom_wall': (ransom_wall, -12.5, 1.6), 'ransom_wave': (ransom_wave, -11.0, 1.5), 'ransom_locked': (ransom_locked, -12.0, .75), 'ransom_unlock': (ransom_unlock, -13.0, 1.0),
    'byz_delay': (byz_delay, -15.0, .36), 'byz_delay_go': (byz_delay_go, -14.5, .42), 'byz_ring': (byz_ring, -12.2, .8), 'byz_forge': (byz_forge, -14.0, .5), 'byz_fork': (byz_fork, -13.0, .65), 'byz_vote': (byz_vote, -13.5, 1.2), 'byz_bomb': (byz_bomb, -10.4, 1.5),
    'quantum_curve': (quantum_curve, -14.5, .6), 'quantum_push': (quantum_push, -11.5, .95), 'quantum_superpose': (quantum_superpose, -12.0, 1.8), 'quantum_portal': (quantum_portal, -15.0, .7), 'quantum_hole': (quantum_hole, -14.0, 4.0), 'quantum_burst': (quantum_burst, -10.0, 1.3),
    'root_spikes': (root_spikes, -11.8, 1.0), 'root_slam': (root_slam, -11.2, 1.1), 'root_kill': (root_kill, -11.8, .95), 'root_fork': (root_fork, -14.0, .5), 'root_split': (root_split, -16.5, .16), 'root_type': (root_type, -15.0, 1.5), 'root_delete': (root_delete, -10.4, 1.7),
}
TIGHT = {'boss_ground_warn', 'quantum_portal', 'quantum_hole'}           # 結尾就是攻擊的那一刻，只留很短的淡出
def main():
    os.makedirs(OUT, exist_ok=True)
    for name, (fn, target, limit) in SOUNDS.items():
        H.rng = np.random.default_rng(zlib.crc32(name.encode())); y = (tight if name in TIGHT else finish)(fn(), target, limit)
        with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
    print(len(SOUNDS), '個音效 →', os.path.abspath(OUT))
if __name__ == '__main__': main()
