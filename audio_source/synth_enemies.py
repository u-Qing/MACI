"""《怪物討伐：賽博入侵》擴充版：怪物與 Boss 的攻擊音效。全部由數學波形合成，沒有使用任何取樣素材。
用法：python3 audio_source/synth_enemies.py [輸出資料夾]（同資料夾要有 synth_heroes.py，共用工具）
和角色音效分開的方法：角色乾淨、偏高、和諧；怪物低、沙啞、不和諧（增四度），一聽就知道是敵人。
"""
import os, sys, wave, zlib
import numpy as np
import synth_heroes as H
from synth_heroes import (SR, T, filt, ph, glide, line, soft_sq, bump, atk, mix, verb, sweepband, whoosh, metal, bell,
                          thud, crush, grit, pew, rubble, finish, A5, E5)
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Resources/EnemySfx')
noise = lambda d: H.noise(d)
TRI = 2 ** .5                                                          # 增四度

def growl(f, d, rough=33., fm=1.4):
    """沙啞的低吼：調頻加上快速抖動。f 可以是數字或頻率曲線。"""
    t = T(d); p = ph(np.ones(len(t)) * f); return np.tanh(1.8 * np.sin(p + fm * np.sin(.5 * p)) + .7 * np.sin(TRI * p)) * (1 - .45 * (.5 + .5 * np.sin(2 * np.pi * rough * t)))
def roar(d, f0, peak):
    """咆哮：不穩定的鋸齒波加上兩個會移動的共鳴（像張嘴再閉上）。"""
    t = T(d); jit = np.interp(t, np.linspace(0, d, int(d * 45) + 2), H.rng.uniform(.9, 1.1, int(d * 45) + 2)); f = f0 * (1 + .55 * bump(d, peak, d * .3)) * jit; p = ph(f) / (2 * np.pi)
    src = 2 * (p % 1) - 1 + .8 * (2 * ((p * TRI * .5) % 1) - 1) + .7 * noise(d); m = bump(d, peak, d * .38)
    return np.tanh(1.6 * (sweepband(src, 320 + 520 * m, 2.6) + .8 * sweepband(src, 900 + 1100 * m, 3) + .35 * filt(src, 'low', 260)))

# ---------------- 小怪：射擊與衝刺 ----------------
def enemy_shoot():                                                     # 玩家的槍都往下滑音，敵人往上，混戰時才分得出來
    d = .15; t = T(d); p = ph(line(d, (0, 210), (.05, 330), (d, 700))); x = (soft_sq(p, 2.6) + .7 * np.sin(TRI * p) + .3 * np.sin(4.02 * p)) * atk(d, .004) * np.exp(-t * 21)
    return filt(crush(x, 5, 5), 'low', 4200) + .22 * grit(d, 70, [1200, 5000])
def enemy_snipe():
    d = .3; t = T(d); p = ph(glide(1500, 110, d, 19)); x = filt((soft_sq(p, 2.6) * .8 + .5 * np.sin(TRI * p)) * np.exp(-t * 12), 'low', 4200)
    return mix((0, x), (0, .55 * np.tanh(3 * grit(.14, 48, [700, 4200]))), (0, .5 * thud(.16, 190, 62, 22)))
def enemy_windup():                                                    # 0.4 秒：撲擊、衝刺前的蓄力
    d = .4; t = T(d); r = t / d; return filt(growl(95 + 190 * r ** 1.6, d, 18 + 26 * r), 'low', 2600) * r ** 1.3 + .3 * sweepband(noise(d), 300 + 1500 * r, 2) * r ** 2
def enemy_lunge():                                                     # 短促的咆哮往前撲
    d = .34; t = T(d); return mix((0, .5 * whoosh(d, .07, .045, 300, 1300, 1.2)), (0, 1.0 * filt(growl(glide(420, 105, d, 9), d, 46, 2.2), 'low', 3200) * atk(d, .012) * np.exp(-t * 9)), (.02, .3 * thud(.14, 210, 80, 24)))
# ---------------- 小怪：雷射與束縛 ----------------
def enemy_beam_charge():                                               # 0.9 秒：前 0.6 秒瞄準，最後 0.3 秒鎖定（線變亮）
    d = .9; t = T(d); r = np.clip(t / .6, 0, 1); f = 260 * 2 ** (1.35 * r); trem = 1 - .5 * (.5 + .5 * np.sin(ph(6 + 16 * r)))
    aim = (np.sin(ph(f)) + .6 * np.sin(ph(f * TRI)) + .3 * soft_sq(ph(f * .5), 2)) * trem * (.25 + .75 * r) * np.where(t < .6, 1, np.exp(-(t - .6) * 14))
    beep = lambda: soft_sq(2 * np.pi * 1480 * T(.034), 1.5) * np.exp(-T(.034) * 28)
    return mix((0, .6 * aim), *[(.6 + .06 * i, .62 * beep()) for i in range(5)], (.6, .22 * growl(150, .3, 50) * (T(.3) / .3)))
def enemy_beam_fire():                                                 # 光束持續 0.25 秒
    d = .42; t = T(d); e = np.where(t < .2, 1, np.exp(-(t - .2) * 17)); p = ph(glide(880, 620, d, 6))
    x = (np.tanh(2.2 * (np.sin(p) + .7 * np.sin(p * TRI) + .8 * np.sin(p / 8))) * .7 + .4 * filt(noise(d), 'band', [1500, 6500])) * e
    return mix((0, filt(x, 'low', 6500)), (0, .7 * thud(.25, 260, 70, 14)))
def enemy_bind():                                                      # 玩家被束縛：鎖鏈三響後鎖緊
    lk = lambda f, g: g * mix((0, metal(.12, (f, f * 1.47, f * 2.09, f * 2.96), 32)), (0, .6 * grit(.04, 90, [1200, 6000])))
    d = .4; t = T(d); hum = growl(110, d, 60, 1) * np.exp(-t * 7)
    return verb(mix((0, lk(720, .6)), (.06, lk(840, .7)), (.12, lk(980, .8)), (.19, 1.0 * lk(560, 1)), (.19, .7 * thud(.2, 240, 85, 18)), (.19, .4 * hum)), .3, .16)
# ---------------- 小怪：陷阱、危害區、爆炸 ----------------
def enemy_trap():                                                      # 假登入介面：先是像通知的叮咚，0.6 秒生效時變調
    d = .22; t = T(d); sour = filt(crush(soft_sq(2 * np.pi * 233 * t, 2) + soft_sq(2 * np.pi * 233 * TRI * t, 2), 7, 5), 'low', 2800) * np.exp(-t * 11)
    return mix((0, .55 * bell(A5, .3, 11)), (.14, .55 * bell(E5, .45, 9)), (.58, .55 * sour))
def enemy_zone():                                                      # 追蹤磁場：往下沉，冒出雜訊泡
    d = .6; t = T(d); sink = np.sin(ph(glide(420, 62, d, 7)) + 1.2 * np.sin(2 * np.pi * 23 * t)) * np.exp(-t * 4.5)
    bub = [(.08 + .07 * i + H.rng.uniform(0, .03), .3 * (1 - .1 * i) * crush(pew(260 + 90 * (i % 3), 720, .06, -18) * bump(.06, .03, .016), 5)) for i in range(6)]
    return verb(mix((0, .85 * sink), (0, .3 * sweepband(noise(d), glide(1800, 240, d, 6), 2) * np.exp(-t * 5)), *bub), .35, .2)
def enemy_fuse():                                                      # 1.2 秒：嗶聲越來越快、越來越高，結束就爆炸
    o, at = [], 0.
    while at < 1.17:
        r = at / 1.2; d = .036; o += [(at, (.5 + .5 * r) * filt(soft_sq(2 * np.pi * (760 + 620 * r) * T(d), 3) + .6 * soft_sq(2 * np.pi * (760 + 620 * r) * TRI * T(d), 2), 'low', 6000) * np.exp(-T(d) * 18)),
                                         (at, (.35 + .4 * r) * thud(.07, 260, 120, 40)), (at, .3 * r * grit(.02, 160, [2500, 9000]))]; at += .2 - .155 * r
    return mix(*o, (0, .4 * growl(np.linspace(80, 230, len(T(1.2))), 1.2, 24) * (T(1.2) / 1.2) ** 2))
def enemy_bomb_tick():                                                 # 邏輯炸彈每秒一下：低沉的「叩」，和按鈕聲分開
    d = .09; t = T(d); return .9 * thud(d, 330, 150, 34) + .5 * soft_sq(2 * np.pi * 466 * t, 2) * np.exp(-t * 55) + .35 * np.sin(2 * np.pi * 466 * TRI * t) * np.exp(-t * 70) + .3 * grit(d, 200, [2000, 7000])
def enemy_explode():                                                   # 低爆加上數位碎裂；和部位破壞的金屬聲不同
    d = .8; t = T(d); body = np.tanh(2.6 * filt(noise(d), 'low', 1500) * np.exp(-t * 6.5)); bits = crush(filt(noise(.5), 'band', [500, 5200]), 17, 3) * np.exp(-T(.5) * 7)
    zap = crush(pew(2600, 90, .3, 11, .2) * np.exp(-T(.3) * 9), 10, 4)
    return verb(mix((0, .95 * thud(d, 165, 36, 5.4, 2.6, 10)), (0, .7 * body), (0, .5 * zap), (.03, .55 * bits), (.12, .3 * rubble(.4, 16, (400, 3000)))), .5, .2)
# ---------------- 小怪：隱形、換位、提權、分裂 ----------------
def enemy_reveal():                                                    # 倒吸一下，然後刺耳地現身
    d = .11; r = T(d) / d; e = .34; t = T(e); sting = sum(g * np.sin(2 * np.pi * f * t) for f, g in ((740, 1), (740 * TRI, .8), (785, .6))) * np.exp(-t * 11)
    return verb(mix((0, .8 * sweepband(noise(d), 500 + 3000 * r, 2) * r ** 2), (.1, .42 * sting), (.1, .7 * whoosh(.24, .04, .035, 700, 2600)), (.1, .35 * growl(150, .2, 47) * np.exp(-T(.2) * 13))), .3, .2)
def enemy_blink():
    a = crush(pew(280, 1500, .1, -14) * bump(.1, .06, .035), 9); b = crush(pew(1300, 240, .13, 20) * np.exp(-T(.13) * 20), 11)
    return verb(mix((0, .7 * a), (.1, .8 * b), (.1, .3 * filt(noise(.1), 'band', [800, 3800]) * np.exp(-T(.1) * 36)), (.17, .3 * b)), .25, .18)
def enemy_escalate():                                                  # 三段往上，然後吼
    st = lambda f, g: g * growl(f, .13, 40) * np.exp(-T(.13) * 9)
    return verb(mix((0, st(110, .5)), (.12, st(147, .6)), (.24, st(208, .7)), (.38, .95 * roar(.6, 150, .13) * np.exp(-T(.6) * 4)), (.38, .8 * thud(.4, 200, 52, 9)), (.38, .16 * soft_sq(ph(line(.5, (0, 1180), (.5, 830))), 2) * np.exp(-T(.5) * 6))), .4, .2)
def enemy_split():                                                     # 濕黏的拉扯，啵的一聲變兩隻
    pop = lambda r: np.sin(ph(line(.09, (0, 170 * r), (.09, 640 * r)))) * np.exp(-T(.09) * 24); d = .2; t = T(d)
    return mix((0, .5 * filt(growl(glide(120, 200, d, -6), d, 29), 'low', 1500) * (t / d)), (.17, .9 * pop(1)), (.245, .7 * pop(1.32)), (.17, .3 * crush(grit(.1, 30, [600, 3200]), 6)))

# ---------------- Boss ----------------
def boss_charge():                                                     # 最長 0.6 秒：吸氣般往上，尾端最大
    d = .6; t = T(d); r = t / d; f = 52 * 2 ** (1.4 * r); x = np.tanh(2 * (np.sin(ph(f)) + .7 * np.sin(ph(2 * f)) + .5 * np.sin(ph(3 * f * TRI / 1.5)))) * (.5 + .5 * np.sin(ph(9 + 24 * r)) ** 2)
    return .8 * x * r ** 1.2 + .6 * sweepband(noise(d), 260 + 2000 * r ** 2, 2.2) * r ** 2
def boss_shot():                                                       # 連射，每 0.2–0.28 秒一發
    d = .22; t = T(d); p = ph(glide(520, 82, d, 20)); return filt((soft_sq(p, 3) + .6 * np.sin(TRI * p)) * np.exp(-t * 16), 'low', 3000) + .55 * thud(d, 170, 58, 18) + .3 * grit(d, 55, [500, 3200])
def boss_spread():                                                     # 扇形，每 0.4 秒一輪
    d = .38; fan = [(.006 * i, .3 * filt(soft_sq(ph(glide(470 + 95 * i, 95 + 16 * i, .2, 17)), 2.4) * np.exp(-T(.2) * 14), 'low', 3400)) for i in range(5)]
    return mix((0, .85 * thud(d, 190, 54, 12)), (0, .7 * whoosh(d, .07, .06, 350, 2000, 1.1)), *fan)
def boss_radial():                                                     # 環狀，每 0.45 秒一輪
    d = .6; t = T(d); ring = np.sin(ph(glide(1150, 190, d, 6))) + .7 * np.sin(ph(glide(1150 * TRI, 190 * TRI, d, 6)))
    return verb(mix((0, 1.1 * thud(d, 200, 44, 8.5, 2.3)), (0, .26 * ring * np.exp(-t * 8)), (0, .7 * sweepband(noise(d), glide(3000, 300, d, 6), 1.4) * np.exp(-t * 7))), .3, .16)
def boss_spiral():                                                     # 螺旋，每 0.13 秒一輪，所以又短又輕；往上滑，像水滴
    d = .11; t = T(d); p = ph(line(d, (0, 150), (d, 520))); return filt((np.sin(p) + .6 * np.sin(TRI * p) + .35 * soft_sq(p, 3)) * atk(d, .003) * np.exp(-t * 30), 'low', 2600) + .18 * grit(d, 60, [600, 2400])
def boss_phase2():                                                     # HP 低於一半：重擊 → 咆哮 → 警報般的尾音
    d = 1.5; t = T(d); tail = np.tanh(1.5 * (np.sin(ph(196 + 14 * np.sin(2 * np.pi * 5.5 * t))) + .8 * np.sin(ph(277 + 20 * np.sin(2 * np.pi * 5.5 * t))))) * bump(d, .75, .4)
    return verb(mix((0, 1.25 * thud(.9, 150, 32, 4.2, 2.8, 9)), (0, .55 * np.tanh(2 * grit(.4, 12, [250, 3200]))), (.06, 1.15 * roar(d, 92, .42) * bump(d, .45, .42)), (0, .16 * tail)), .7, .24)
def boss_summon():                                                     # 傳送門打開，三聲沉重的落地
    d = .9; t = T(d); r = t / d; gate = (np.sin(ph(70 + 150 * r)) + .7 * np.sin(ph((70 + 150 * r) * TRI))) * (.55 + .45 * np.sin(ph(7 + 18 * r))) * bump(d, .42, .3)
    land = lambda f: .85 * thud(.3, 210 * f, 58 * f, 13, 2.2); bub = [(.1 + .06 * i, .2 * crush(pew(300, 900, .05, -16) * bump(.05, .025, .013), 7)) for i in range(7)]
    return verb(mix((0, .75 * np.tanh(1.5 * gate)), (0, .5 * sweepband(noise(d), 300 + 1900 * r, 2.4) * bump(d, .4, .22)), *bub, (.56, land(1)), (.69, land(.87)), (.82, land(1.1))), .45, .2)

# id: (函式, 目標響度, 最長秒數)。越常出現的越小聲；警告比一般射擊大聲。
SOUNDS = {
    'enemy_shoot': (enemy_shoot, -20.5, .15), 'enemy_snipe': (enemy_snipe, -17.0, .32), 'enemy_windup': (enemy_windup, -18.5, .4), 'enemy_lunge': (enemy_lunge, -17.0, .34),
    'enemy_beam_charge': (enemy_beam_charge, -16.5, .9), 'enemy_beam_fire': (enemy_beam_fire, -14.0, .42), 'enemy_bind': (enemy_bind, -14.0, .7),
    'enemy_trap': (enemy_trap, -17.5, .8), 'enemy_zone': (enemy_zone, -16.0, .8), 'enemy_fuse': (enemy_fuse, -14.0, 1.2), 'enemy_bomb_tick': (enemy_bomb_tick, -19.5, .09), 'enemy_explode': (enemy_explode, -10.8, 1.1),
    'enemy_reveal': (enemy_reveal, -15.5, .55), 'enemy_blink': (enemy_blink, -17.0, .45), 'enemy_escalate': (enemy_escalate, -12.0, 1.2), 'enemy_split': (enemy_split, -17.0, .36),
    'boss_charge': (boss_charge, -14.5, .6), 'boss_shot': (boss_shot, -15.5, .22), 'boss_spread': (boss_spread, -13.8, .38), 'boss_radial': (boss_radial, -12.5, .75), 'boss_spiral': (boss_spiral, -18.8, .11),
    'boss_phase2': (boss_phase2, -9.6, 2.0), 'boss_summon': (boss_summon, -11.0, 1.4),
}
# 蓄力音效的結尾就是發射的那一刻，不能淡出太早：這些只留 12 毫秒淡出。
TIGHT = {'enemy_windup', 'enemy_beam_charge', 'enemy_fuse', 'boss_charge'}
def tight(x, target, limit):
    x = filt(np.asarray(x, float), 'high', 30)[:int(limit * SR)]; n = int(.012 * SR); x[-n:] *= np.linspace(1, 0, n); x[:16] *= np.linspace(0, 1, 16)
    for _ in range(4):
        x = x * 10 ** ((target - H.loudness(x)) / 20); p = np.abs(x).max()
        if p <= .85: break
        x = np.tanh(x / .85) * .85
    return x * min(1, .85 / np.abs(x).max())
def main():
    os.makedirs(OUT, exist_ok=True)
    for name, (fn, target, limit) in SOUNDS.items():
        H.rng = np.random.default_rng(zlib.crc32(name.encode())); y = (tight if name in TIGHT else finish)(fn(), target, limit)
        with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
    print(len(SOUNDS), '個音效 →', os.path.abspath(OUT))
if __name__ == '__main__': main()
