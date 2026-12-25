# Boss 專屬普攻與技能音效（擴充版，2026-12-24）

共 36 個，對應 `claude/Boss技能設計.md`（使用者 12/24 晚上定案）。**只放擴充版，v1.0 不要放。** 只有音檔、合成程式與本文件，沒有 Unity 程式碼；Boss 技能的程式寫好、接上之前不會有聲音。

放法：解壓到專案根目錄，全部是新檔案。格式同原有音效：WAV、44.1 kHz、單聲道、16-bit。`audio_source/` 的 `synth_heroes.py`、`synth_enemies.py` 和前兩包相同，重複解壓沒有影響。**要先裝 `n10_enemy_sfx.zip`**，因為會沿用其中的 `boss_charge`、`boss_shot`、`enemy_beam_charge`、`enemy_fuse`、`enemy_bomb_tick`。

## 檔案（Assets/_Project/Resources/BossSfx/）

「重點時間」是動作發生的秒數。寫「結尾」的音效要對齊結尾：實際預告時間比音檔短時，從 `音檔長度 − 預告時間` 開始播；比較長時，晚一點再播。

### 共用

| 檔名 | 什麼時候播 | 長度 | 重點時間 |
|---|---|---|---|
| `boss_ground_warn.wav` | 近身攻擊、根系穿刺、梯度下降落點的 0.7 秒地面預告 | 0.70 秒 | 結尾 = 生效 |
| `boss_skill_title.wav` | 大技能名稱出現 | 1.40 秒 | 0 |
| `boss_break_ok.wav` | 破解成功、Boss 硬直（標「硬直」的破解） | 1.20 秒 | 0 |

### 1 神經元核心

| 檔名 | 什麼時候播 | 長度 | 重點時間 |
|---|---|---|---|
| `neuro_wave.wav` | 普攻 腦波彈，每組一次（間隔 0.18 秒） | 0.17 秒 | 0 |
| `neuro_sweep.wav` | 普攻 樹突橫掃 | 0.60 秒 | 掃到 0.08 |
| `neuro_synapse.wav` | 小技 連環突觸，每個圈放電時 | 0.42 秒 | 0 |
| `neuro_descent.wav` | 小技 梯度下降，每次滑行開始時 | 0.95 秒 | 停下衝擊 0.35 |
| `neuro_pulse_out.wav` | 大技 反向傳播，第一趟（1.2 秒） | 1.35 秒 | 0 |
| `neuro_pulse_back.wav` | 大技 反向傳播，原路跑回來 | 1.35 秒 | 0 |

### 2 加密勒索母體

| 檔名 | 什麼時候播 | 長度 | 重點時間 |
|---|---|---|---|
| `ransom_block.wav` | 普攻 區塊彈，每塊一次 | 0.30 秒 | 0 |
| `ransom_chain.wav` | 普攻 鎖鏈甩擊，每甩一次 | 0.42 秒 | 打到 0.13 |
| `ransom_lockcover.wav` | 小技 加密掩體，出現鎖頭時（多個掩體只播一次） | 1.50 秒 | 炸開 0.90 |
| `ransom_wall.wav` | 小技 橫向擴散，子彈牆出發時 | 1.60 秒 | 0 |
| `ransom_wave.wav` | 大技 勒索加密，波開始擴散 | 1.50 秒 | 0 |
| `ransom_locked.wav` | 大技 玩家被波掃到、技能被鎖 | 0.75 秒 | 0 |
| `ransom_unlock.wav` | 大技 金鑰打破、技能解鎖 | 1.00 秒 | 0 |

### 3 拜占庭崩解體

| 檔名 | 什麼時候播 | 長度 | 重點時間 |
|---|---|---|---|
| `byz_delay.wav` | 普攻 延遲彈，射出 | 0.34 秒 | 0 |
| `byz_delay_go.wav` | 普攻 延遲彈，停住的子彈重新射出（一批一次，不要每顆都播） | 0.42 秒 | 射出 0.12 |
| `byz_ring.wav` | 普攻 崩解環生效 | 0.80 秒 | 0 |
| `byz_forge.wav` | 小技 偽造訊息，每輪一次（三個身體合播一次） | 0.50 秒 | 0 |
| `byz_fork.wav` | 小技 分叉鏈發射；蓄力沿用 enemy_beam_charge | 0.65 秒 | 分叉 0.10 |
| `byz_vote.wav` | 大技 共識投票，舉牌 | 1.20 秒 | 0、0.27、0.54 |
| `byz_bomb.wav` | 大技 共識投票，轟炸 | 1.50 秒 | 0 |

### 4 後量子奇點母體

| 檔名 | 什麼時候播 | 長度 | 重點時間 |
|---|---|---|---|
| `quantum_curve.wav` | 普攻 引力彎彈，每輪一次 | 0.60 秒 | 0 |
| `quantum_push.wav` | 普攻 斥力場生效 | 0.95 秒 | 0 |
| `quantum_superpose.wav` | 小技 疊加態，圓出現時 | 1.80 秒 | 決定結果 1.10 |
| `quantum_portal.wav` | 小技 糾纏彈，傳送門出現；之後的子彈沿用 boss_shot | 0.70 秒 | 結尾 = 開火 |
| `quantum_hole.wav` | 大技 事件視界，黑洞出現 | 4.00 秒 | 結尾 4.0 = 爆開 |
| `quantum_burst.wav` | 大技 事件視界，爆開 | 1.30 秒 | 0 |

### 5 Root Genesis

| 檔名 | 什麼時候播 | 長度 | 重點時間 |
|---|---|---|---|
| `root_spikes.wav` | 普攻 根系穿刺，七根合播一次（第二階段三個方向也只播一次） | 1.00 秒 | 每 0.10 秒一根 |
| `root_slam.wav` | 普攻 巨臂重擊，每砸一半一次 | 1.10 秒 | 0 |
| `root_kill.wav` | 小技 kill -9，框停住時 | 0.95 秒 | 打擊 0.40 |
| `root_fork.wav` | 小技 fork 炸彈，射出 | 0.50 秒 | 0 |
| `root_split.wav` | 小技 fork 炸彈，每次分裂 | 0.13 秒 | 0 |
| `root_type.wav` | 大技 rm -rf /，打指令 | 1.49 秒 | Enter 1.12 |
| `root_delete.wav` | 大技 rm -rf /，地板被刪除 | 1.70 秒 | 墜落 0.48 |

## 接程式時要注意

1. **Boss 進入硬直、死亡，或玩家死亡、換場景時，要停掉正在播的技能音效**，尤其是 `quantum_hole`（4 秒）、`ransom_lockcover`、`quantum_superpose`、`ransom_wall`。所以技能要記住自己用的 AudioSource。
2. **沿用的音效：** 子彈類普攻的蓄力 `boss_charge`；共識投票倒數最後 1.2 秒 `enemy_fuse`；勒索加密的 8 秒倒數每秒 `enemy_bomb_tick`；連射、扇形、環狀、螺旋維持 `n10_enemy_sfx.zip` 的音效。
3. **共識投票的第三聲不同，只代表「有一個不一樣」**，不代表是哪一個投錯。
4. **不要隨機改音高：** 有預告或倒數的音效，時間會跑掉。只有 `neuro_wave`、`root_split` 可以隨機 0.94–1.06。
5. **音量** 用和 `AudioManager.Play` 相同的算式。最擠的一刻（刪除地板、重擊、部位破壞重疊）在主音量 100% 時會短暫超過 1（約 1.35），預設主音量 80% 下不會。
6. 總複習借用前四隻的大技能時，用該技能原本的音效。

## 檢查結果（在程式外量測，沒有在 Unity 裡聽過）

- 五隻 Boss 音色分開：電流、鎖鏈、不同步的三重聲、玻璃與低頻、鍵盤與大地。
- 唯一和諧往上的是 `boss_break_ok` 與 `ransom_unlock`，都是給玩家的好消息。
- 模擬三場最擠的 Boss 戰，Boss 與玩家的聲音加起來同時最多 5 個，現有 12 個聲道夠用。
- 音色好不好聽，要由人試聽決定。

## 修改

改 `audio_source/synth_bosses.py` 裡同名的函式，再執行 `python3 audio_source/synth_bosses.py`（需要 numpy、scipy）。每個音效有自己的亂數種子，改一個不影響其他。

## 素材清單（併入 docs/ASSETS.md 與 Credits）

| 檔案 | 用途 | 來源 | 授權 |
|---|---|---|---|
| Resources/BossSfx（36） | Boss 專屬普攻與技能音效 | 第 14 組，以 Claude（AI）編寫程式合成，沒有取樣素材；`audio_source/synth_bosses.py` | 自製 |
