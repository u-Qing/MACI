# 怪物與 Boss 攻擊音效（擴充版，2026-12-24）

共 23 個。**只放擴充版，v1.0 不要放。** 這一包只有音檔、合成程式與本文件，沒有 Unity 程式碼；程式接上之前，放進專案不會有任何變化。

放法：解壓到專案根目錄。音檔都是新檔案，不會取代原有音效。格式同原有音效：WAV、44.1 kHz、單聲道、16-bit。`audio_source/synth_heroes.py` 和 `n9_sfx.zip` 裡的相同，重複解壓沒有影響。

## 檔案（Assets/_Project/Resources/EnemySfx/）

「重點時間」是動作發生的秒數。類別與方法名稱依 GitHub 的 `before-n1`（85c6f02），n1–n8 改過的話以電腦上的版本為準。

| 檔名 | 什麼時候播 | 長度 | 重點時間 |
|---|---|---|---|
| `enemy_shoot.wav` | 遠程怪開火（`RangedShootBehaviour.Fire`，一次幾顆都只播一次）；狙擊手除外 | 0.15 秒 | — |
| `enemy_snipe.wav` | 中間人狙擊手、對抗性擾動狙擊手開火 | 0.30 秒 | — |
| `enemy_windup.wav` | `ChaseBehaviour` 撲擊蓄力、`DashBehaviour` 衝刺蓄力 | 0.40 秒 | 結尾 = 衝出 |
| `enemy_lunge.wav` | 撲擊或衝刺開始移動 | 0.34 秒 | 0 |
| `enemy_beam_charge.wav` | `BeamBehaviour` 進入 Windup | 0.90 秒 | 鎖定 0.60、發射 0.90 |
| `enemy_beam_fire.wav` | `BeamBehaviour` 進入 Firing | 0.42 秒 | 0 |
| `enemy_bind.wav` | 光束打中且效果是束縛（`TryHit` 的 `Bind`） | 0.70 秒 | 鎖緊 0.19 |
| `enemy_trap.wav` | 釣魚包放假登入介面 | 0.80 秒 | 生效 0.58 |
| `enemy_zone.wav` | APT 幽靈特工放追蹤磁場；**垃圾回收器的拖尾不要播**（每 0.9 秒一次太吵） | 0.80 秒 | 0 |
| `enemy_bomb_tick.wav` | 邏輯炸彈引爆前，每秒一下 | 0.09 秒 | 0 |
| `enemy_fuse.wav` | `ExplodeBehaviour` 點燃（`_lit`） | 1.20 秒 | 結尾 = 爆炸 |
| `enemy_explode.wav` | `ExplodeBehaviour.Explode`，取代 `Sfx.PartBreak` | 1.10 秒 | 0 |
| `enemy_reveal.wav` | `StealthBehaviour` 由隱形變現身的那一刻 | 0.55 秒 | 現身 0.10 |
| `enemy_blink.wav` | `BlinkSwapBehaviour` 換位，取代 `Sfx.Dodge` | 0.45 秒 | 出現 0.10 |
| `enemy_escalate.wav` | `EscalateBehaviour` 提權，取代 `Sfx.Overload` | 1.20 秒 | 咆哮 0.38 |
| `enemy_split.wav` | `SplitBehaviour` 生出小蠕蟲 | 0.33 秒 | 0.17 |
| `boss_charge.wav` | `BossAttackRunner.Begin`，所有招式共用 | 0.60 秒 | 結尾 = 發射 |
| `boss_shot.wav` | 連射 aimed_single，每輪一次 | 0.22 秒 | 0 |
| `boss_spread.wav` | 扇形 aimed_spread，每輪一次 | 0.38 秒 | 0 |
| `boss_radial.wav` | 環狀 radial_burst，每輪一次 | 0.75 秒 | 0 |
| `boss_spiral.wav` | 螺旋 spiral_storm，每輪一次 | 0.11 秒 | 0 |
| `boss_phase2.wav` | `BossController` 進入第二階段 | 2.00 秒 | 0 |
| `boss_summon.wav` | `BossSummon` 召喚雜兵 | 1.40 秒 | 落地 0.56、0.69、0.82 |

## 接程式時要注意

1. **蓄力音效要對齊結尾，不是開頭。** 蓄力時間 W 比音檔短時，從 `音檔長度 − W` 的位置開始播（`AudioSource.time`）；比音檔長時，等 `W − 音檔長度` 秒再播。
   - `enemy_beam_charge`（0.9）：死鎖 0.9 從頭播；Root 幽靈 0.8 從 0.1 開始；巡弋者 0.75 從 0.15 開始。這樣嗶聲剛好是最後 0.3 秒的鎖定。
   - `enemy_fuse`（1.2）：邏輯炸彈 1.2 從頭播；野蠻指標錯誤 0.55 從 0.65 開始。
   - `enemy_windup`（0.4）：撲擊、零日突擊兵 0.4 從頭播；過擬合幻影 0.45、防火牆穿透者 0.5 晚一點播。
   - `boss_charge`（0.6）：蓄力是隨機值，要用 Begin 實際拿到的秒數。
2. **怪物在蓄力中死亡、Boss 進入硬直時，要停掉蓄力音效**，否則會聽到沒有發射的倒數。所以蓄力要記住自己用的 AudioSource。
3. **取代三個借用的音效：** `ExplodeBehaviour` 的 PartBreak、`BlinkSwapBehaviour` 的 Dodge、`EscalateBehaviour` 的 Overload。
4. **最短間隔：** `AudioManager` 對同一音效有 0.05 秒間隔，`enemy_shoot` 建議加長到 0.08 秒，五隻同時開火才不會糊在一起。
5. **聲道數夠用：** 模擬五隻遠程、四隻近戰、一道光束加玩家連射，同時最多 7 個聲音，現有 12 個聲道不用增加。
6. **音量** 用和 `AudioManager.Play` 相同的算式。**音高：** `enemy_shoot`、`enemy_lunge`、`boss_shot` 隨機 0.94–1.06；有倒數或蓄力的不要變，時間會跑掉。
7. **每隻 Boss 不同（選做）：** 不用另做音檔，把 `boss_shot`、`boss_spread`、`boss_radial` 的音高設成第 1–5 關 1.08、1.04、1.0、0.94、0.88，守關者 1.15。

## 檢查結果（在程式外量測，沒有在 Unity 裡聽過）

- 一般開火和螺旋彈幕往上滑，玩家的槍往下滑，混戰時比較分得出來；`enemy_shoot` 和原本的 `sfx_hit`、`sfx_shoot` 也拉開了差距。
- 混戰模擬沒有爆音。Boss 戰最擠的一刻，峰值在主音量 100% 時約 1.12（只有 0.002% 的取樣點），預設主音量下不會超過 1。
- 音色好不好聽、連續聽會不會膩，要由人試聽決定。

## 還沒做

垃圾回收器拖尾、拜占庭分身、後量子護盾開啟、技能被干擾、守關者出現（n7 可能已經有，要核對）。

## 修改

改 `audio_source/synth_enemies.py` 裡同名的函式，再執行 `python3 audio_source/synth_enemies.py`（需要 numpy、scipy，同資料夾要有 `synth_heroes.py`）。每個音效有自己的亂數種子，改一個不影響其他。

## 素材清單（併入 docs/ASSETS.md 與 Credits）

| 檔案 | 用途 | 來源 | 授權 |
|---|---|---|---|
| Resources/EnemySfx（23） | 怪物與 Boss 的攻擊音效 | 第 14 組，以 Claude（AI）編寫程式合成，沒有取樣素材；`audio_source/synth_enemies.py` | 自製 |
