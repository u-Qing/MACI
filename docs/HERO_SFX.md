# 角色專屬音效（擴充版，2026-12-24）

四名角色共 29 個音效，對應 `claude/角色技能設計.md`。**只放擴充版，v1.0 不要放。** 這一包只有音檔、合成程式與本文件，沒有 Unity 程式碼；程式接上之前，放進專案也不會有任何變化。

放法：解壓到專案根目錄。檔案都是新的，不會取代原有音效。格式同原有音效：WAV、44.1 kHz、單聲道、16-bit。

## 檔案（Assets/_Project/Resources/HeroSfx/）

Q、E、R 的檔名就是技能 id，可以用 `Resources.Load<AudioClip>("HeroSfx/" + 技能id)` 直接讀，不用加進 `Sfx` 列舉。「重點時間」是撞擊或確認聲出現的秒數，動畫與判定要對到這一刻。

| 檔名 | 什麼時候播 | 長度 | 重點時間 |
|---|---|---|---|
| `agent_shot.wav` | 特務 左鍵，每發 | 0.14 秒 | — |
| `agent_shot_sync.wav` | 特務 同步彈，取代該發的 agent_shot | 0.30 秒 | — |
| `agent_melee.wav` | 特務 右鍵第 1、2 下 | 0.30 秒 | 0.10 |
| `agent_melee_finish.wav` | 特務 右鍵第 3 下（砸地） | 0.75 秒 | 0.15 |
| `agent_takeover.wav` | 特務 F 權限接管 | 1.45 秒 | 落地 0.17、展開 0.5 |
| `agent_pulse.wav` | 特務 Q 衝擊波 | 1.10 秒 | 0 |
| `agent_shield.wav` | 特務 E 電磁護盾 | 1.10 秒 | 0 |
| `agent_overload.wav` | 特務 R 過載 | 0.95 秒 | 0.40 |
| `phantom_shot.wav` | 幻影 左鍵，一次兩發播一次 | 0.14 秒 | — |
| `phantom_melee.wav` | 幻影 右鍵第 1、2 下 | 0.20 秒 | 0.06 |
| `phantom_melee_finish.wav` | 幻影 右鍵第 3 下（迴旋） | 0.50 秒 | 0.20 |
| `phantom_backdoor.wav` | 幻影 F 後門；換回去時再播一次 | 0.80 秒 | 0.09 |
| `phantom_blades.wav` | 幻影 Q 殘影飛刃 | 0.60 秒 | 0.05、0.13、0.20 各一枚 |
| `phantom_phase.wav` | 幻影 E 相位閃 | 0.95 秒 | 0 |
| `phantom_copy.wav` | 幻影 R 複製貼上 | 0.85 秒 | 分身出現 0.34 |
| `breaker_shot.wav` | 破壁者 左鍵，一次五顆播一次 | 0.34 秒 | — |
| `breaker_melee.wav` | 破壁者 右鍵第 1 下 | 0.70 秒 | 0.20 |
| `breaker_melee_finish.wav` | 破壁者 右鍵第 2 下 | 1.10 秒 | 0.30 |
| `breaker_opendoor.wav` | 破壁者 F 開門 | 1.40 秒 | 撞擊 0.35 |
| `breaker_quake.wav` | 破壁者 Q 震地 | 1.30 秒 | 0 |
| `breaker_door.wav` | 破壁者 E 防火門 | 1.10 秒 | 落地 0.12 |
| `breaker_repair.wav` | 破壁者 R 搶修模式 | 1.20 秒 | 接通 0.38 |
| `hunter_shot.wav` | 獵手 左鍵，每發 | 0.34 秒 | — |
| `hunter_shot_aimed.wav` | 獵手 瞄準彈，取代該發的 hunter_shot | 0.85 秒 | — |
| `hunter_melee.wav` | 獵手 右鍵 | 0.36 秒 | 0.05、0.13 各一刀 |
| `hunter_lockon.wav` | 獵手 F 鎖定 | 0.85 秒 | 鎖定 0.24 |
| `hunter_pierce.wav` | 獵手 Q 穿甲彈（上膛；射出時播 hunter_shot_aimed） | 0.90 秒 | 完成 0.55 |
| `hunter_spin.wav` | 獵手 E 迴旋刀 | 0.70 秒 | 0.06 |
| `hunter_trace.wav` | 獵手 R 日誌追蹤 | 1.35 秒 | 0 |

設計文件原本列 20 個（近戰 4、專屬技能 4、Q／E／R 12）。另外多做 9 個：每人一種射擊聲（4）、同步彈與瞄準彈（2）、連擊最後一下（3，獵手沒有分段所以不用）。不想用的話，不接就好。

## 接程式時要注意

以下依 GitHub 上的 `before-n1`（85c6f02）寫的；n1–n8 改過 `AudioManager` 的話，以電腦上的版本為準。

1. **射擊聲會重複：** 子彈 prefab 上的 `SfxOnSpawn` 會播原本的 `Sfx.Shoot`。角色用自己的射擊聲時要關掉它，否則兩個疊在一起。幻影一次兩發、破壁者一次五顆，都只播**一次**（音檔裡已經包含每一發）。
2. **Q／E／R 會重複：** `AudioManager.HandleCast` 固定播 Shockwave／Shield／Overload，要改成依角色與技能 id 播；找不到音檔時再用原本的。
3. **近戰在揮出時播，** 不是打中時。打中的聲音仍由 `CombatSystem.DamageApplied` 播 `Sfx.Hit`。揮擊被閃避中斷時要停掉。
4. **音量：** 用和 `AudioManager.Play` 相同的算式（`sfxVolume × Gain(SfxVolume) × Gain(MasterVolume)`），不用逐個調整。
5. **音高：** 射擊與近戰每次隨機 0.94–1.06（和 `Sfx.Shoot` 相同），技能不要變。
6. 近戰速度加快（連環踢 +20%）時不用改音高，下一下直接播即可。

## 檢查結果（在程式外量測，沒有在 Unity 裡聽過）

- 響度對齊原有音效：特務、幻影射擊和 `sfx_shoot` 相同（-18.9）；射速越慢的槍越大聲；最大的「開門」-9.6，和原本的衝擊波（-9.9）相當。
- 配上 Boss 曲，把射擊、命中與技能一起播，四名角色的峰值都沒有超過 1（未乘主音量）。
- 有音高的聲音以 A、C、D、E、G 為主，避免和戰鬥曲、Boss 曲衝突。
- 音色好不好聽、連續聽會不會膩，要由人試聽決定。

## 修改

改 `audio_source/synth_heroes.py` 裡同名的函式，再執行 `python3 audio_source/synth_heroes.py`（需要 numpy、scipy）。每個音效有自己的亂數種子，改一個不影響其他；同一份程式每次產生的檔案都相同。

## 素材清單（併入 docs/ASSETS.md 與 Credits）

| 檔案 | 用途 | 來源 | 授權 |
|---|---|---|---|
| Resources/HeroSfx（29） | 四名角色的射擊、近戰、技能音效 | 第 14 組，以 Claude（AI）編寫程式合成，沒有取樣素材；`audio_source/synth_heroes.py` | 自製 |
