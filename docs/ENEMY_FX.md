# 小怪、精英怪與菁英詞綴特效圖（擴充版，2026-12-24）

51 種特效、148 張 PNG。**只放擴充版，v1.0 不要放。** 只有圖片、產生程式與本文件，沒有 Unity 程式碼；接上之前，遊戲畫面不會有任何變化。

放法：解壓到專案根目錄，全部是新檔案。**要先裝 `n13_boss_fx_v2.zip`**，因為地面預告沿用其中的 `tele_circle` 與 `tele_lane`。

## 匯入設定

- 圖在 `Assets/_Project/Resources/EnemyFx/`，同資料夾的 `enemyfx.json` 有每種圖的 `ppu`、`pivot`、`units`、`frames`、`rotate`、`tint`。照 `ppu` 與 `pivot` 匯入，縮放 1 就是設計的大小。
- Texture Type：Sprite；Mesh Type：Full Rect；Filter：Bilinear；不產生 Mip Maps；Max Size 1024。
- `rotate` 為 true 的圖朝右（0 度），轉到瞄準或移動方向。其他圖不要旋轉。
- `tint` 為 true 的圖是白色，用 SpriteRenderer.color 染成該怪物的代表色。
- 多張的命名是 `名稱_0`、`名稱_1`…。寫「循環」的重複播放，其他播一次就關掉。
- 光束類（`beam_aim`、`beam_lock`、`deadlock_beam`、`rootghost_beam`、`sentinel_beam`、`nat_link`）用 Draw Mode：Tiled，只改寬度，左右可以無縫重複。
- 從物件池拿，不要每次 Instantiate；同一種特效同時最多 12 個，和現有 `RingBurst` 相同。

## 共用（可染色）

| 檔名 | 影格 | 用在 | 取代 |
|---|---|---|---|
| `enemy_spawn` | 4，共 0.4 秒 | 每波怪物登場，軸心在腳下；第 0.2 秒開始顯示怪物 | — |
| `enemy_death` | 4，共 0.34 秒 | 一般小怪倒下 | `EnemyBase` 的 `BurstEffect` |
| `elite_death` | 5，共 0.5 秒 | 精英怪倒下 | 同上 |
| `enemy_muzzle` | 3，共 0.16 秒 | 遠程怪開火（`RangedShootBehaviour.Fire`），軸心在槍口 | — |
| `sniper_glint` | 3，共 0.42 秒 | 中間人、對抗性擾動狙擊手開火前 0.4 秒的閃光 | — |
| `decoy_pop` | 4，共 0.4 秒 | 分身消失（過擬合幻影、位址轉換幽靈、拜占庭）；倒著播就是分身出現 | `Decoy` 的兩個 `RingBurst` |
| `beam_aim` | 1 | 光束瞄準中 | `BeamBehaviour` Windup 的線 |
| `beam_lock` | 1 | 光束鎖定，最後 0.3 秒 | 同上 |
| `beam_flash` | 3，共 0.2 秒 | 光束兩端；也可不染色、縮放 0.75，疊在 `enemy_death` 上當白色閃光（精英 1.1） | — |

建議代表色：特洛伊木馬 `#FFA24A`、阻斷封包獸 `#C08AFF`（開火用 `#FF7AD0` 配合子彈）、殭屍行程 `#8DFF66`、中間人 `#FFD24A`、雜湊干擾器 `#8A9CFF`、對抗性擾動 `#FF9AE8`、過擬合幻影 `#FF8AB8`、死鎖 `#8AC0FF`、位址轉換幽靈 `#5AFFB4`、野蠻指標錯誤 `#FF4A6E`、Root 幽靈 `#C8FF3C`（提權後 `#FF6A5A`）、零日突擊兵 `#FF4A4A`、邏輯炸彈 `#FFB03C`、APT `#7A9CFF`、蠕蟲 `#B8FF3A`、巡弋者 `#6AE4FF`、垃圾回收器 `#FF9A3C`、釣魚包 `#4ACBFF`、防火牆 `#FF8A3C`。

## 第 1 關

| 檔名 | 影格 | 用在 |
|---|---|---|
| `trojan_lunge` | 3，共 0.42 秒 | 特洛伊木馬撲擊的拖尾，跟著怪物移動，畫在怪物下面 |
| `phishing_drop` | 4，共 0.6 秒 | 釣魚包放陷阱：魚鉤放下假登入畫面，播完換成原有的 `trap_login` |
| `phishing_bite` | 4，共 0.4 秒 | 踩到陷阱 |
| `debuff_reverse` | 1 | 操作反向的 1.5 秒內，顯示在玩家頭上 1.25 單位 |
| `overfit_dash` | 3，共 0.5 秒 | 過擬合幻影（菁英）衝刺拖尾；蓄力時用 `tele_lane`（長 5.5、寬 0.9） |

## 第 2 關

| 檔名 | 影格 | 用在 |
|---|---|---|
| `zombie_lunge` | 3，共 0.42 秒 | 殭屍行程撲擊的拖尾 |
| `firewall_break` | 4，共 0.42 秒 | 正面盾耐久歸零，朝盾的方向 |
| `firewall_restore` | 3，共 0.4 秒 | 盾恢復前 0.4 秒，播完換成原有的 `shield_front` |
| `firewall_dash` | 3，共 0.36 秒 | 防火牆穿透者突刺；蓄力時用 `tele_lane`（長 2.6、寬 0.8） |
| `deadlock_beam` | 1 | 無限迴圈死鎖（菁英）的鎖鏈光束，0.25 秒 |
| `deadlock_bind` | 4，共 0.4 秒 | 玩家被束縛的瞬間，之後接原有的 `bind_chain` |
| `deadlock_break` | 4，共 0.4 秒 | 掙脫或束縛結束 |

## 第 3 關

| 檔名 | 影格 | 用在 |
|---|---|---|
| `null_fuse` | 1 | 野蠻指標錯誤倒數 0.55 秒，疊在 `tele_circle`（縮放 1.9）上閃爍 |
| `null_explode` | 4，共 0.4 秒 | 自爆，半徑 1.9 |
| `nat_link` | 1 | 位址轉換幽靈換位前 0.6 秒，連到要交換的對象 |
| `nat_blink` | 4，共 0.36 秒 | 換位時兩端各播一次；中間 0.08 秒兩隻都先隱藏 |
| `rootghost_dial`、`rootghost_dial_tick` | 1 | Root 幽靈（菁英）腳邊的 12 秒倒數：底圈一張；每過 1 秒多亮一格，每格轉 30 度。最後 3 格染 `#FF8A6A` |
| `rootghost_escalate` | 5，共 0.6 秒 | 提權的瞬間，半徑 2.5 |
| `rootghost_aura` | 4，循環，每秒 9 張 | 提權後畫在怪物後面，軸心在腳下 |
| `rootghost_beam` | 1 | 提權後的雷射，0.25 秒 |

## 第 4 關

| 檔名 | 影格 | 用在 |
|---|---|---|
| `zeroday_reveal` | 4，共 0.36 秒 | 零日突擊兵現身 |
| `zeroday_dash` | 3，共 0.42 秒 | 零日突擊兵突刺；蓄力時用 `tele_lane`（長 4.5、寬 0.8） |
| `noise_hit` | 3，共 0.36 秒 | 被對抗性擾動狙擊手打中 |
| `slot_jam` | 1 | 介面：冷卻被加長的 1.5 秒內，蓋在 Q、E、R 技能格上，輕微抖動 |
| `bomb_zone`、`bomb_zone_tick` | 1 | 邏輯炸彈的範圍，半徑 5.5；每過 1 秒多亮一格，共 9 格，每格轉 40 度。最後 1.2 秒再疊 `tele_circle` 閃爍 |
| `bomb_explode` | 5，共 0.6 秒 | 邏輯炸彈爆炸 |
| `apt_zone`、`apt_zone_ring` | 1 | APT（菁英）的追蹤磁場，取代 `zone_glitch`。眼睛不轉，外圈每秒轉 50 度；生效前 0.5 秒半透明 |
| `apt_reveal` | 4，共 0.36 秒 | APT 被打中現形 |

## 第 5 關

| 檔名 | 影格 | 用在 |
|---|---|---|
| `worm_split` | 4 | 自我複製蠕蟲：第 0、1 張在分裂前 0.35 秒，第 2、3 張在小蠕蟲出現後 0.25 秒 |
| `sentinel_beam` | 1 | 自主防衛巡弋者的雷射，0.25 秒 |
| `garbage_zone` | 1 | 垃圾回收器留下的危害區，取代 `zone_glitch`，最後 0.5 秒淡出 |
| `forger_grant` | 4，共 0.44 秒 | 黃金票證偽造者（菁英）：隊友收到票證，播完接 `n11` 的授權標記 |
| `forger_shatter` | 4，共 0.44 秒 | 本體倒下或票證到期 |

## 菁英詞綴

三種光圈的顏色與形狀都不同，不只靠顏色分辨。畫在怪物腳下、影子上面，位置在中心往下 0.5 × Size。

| 檔名 | 影格 | 用在 |
|---|---|---|
| `affix_speed` | 4，循環，每秒 10 張 | 加速：青色、箭頭 |
| `affix_speed_trail` | 3 | 加速的怪物移動時的拖尾 |
| `affix_shield` | 4，循環，每秒 8 張 | 護盾：藍色、六角形 |
| `affix_shield_break` | 4，共 0.4 秒 | 護盾打完，光圈同時消失 |
| `affix_burst` | 4，循環，每秒 8 張 | 爆裂：橘色、尖刺 |
| `affix_explode` | 4，共 0.4 秒 | 倒下 0.8 秒後爆炸，半徑 1.8；這 0.8 秒用 `tele_circle` 預告 |

光圈的 4 張是「一格往下一格移動的四分之一」，循環時看起來是持續轉動，不要用旋轉來做。

## 接程式時要注意

1. **只換外觀，判定不變。** 半徑、寬度、時間都照 GitHub `before-n1`（85c6f02）的數值畫；n1–n9 改過的話，以電腦上的數值縮放。
2. **隱形的怪物：** 零日突擊兵、APT 隱形時不要顯示登場、光圈或拖尾，否則位置會洩漏。
3. **釣魚包的 `debuff_reverse`、`slot_jam` 要在效果結束、死亡、過關、換場景時關掉。**
4. **怪物在蓄力中倒下時，** 瞄準線、範圍圈、倒數圈要一起關掉。
5. **圖層（由下往上）：** 危害區與範圍圈 → 地面預告 → 詞綴光圈 → 影子 → 拖尾 → 怪物 → 命中與爆炸 → 子彈 → 介面。

## 檢查結果（沒有在 Unity 裡看過）

- 51 種都在預覽頁用過，配上怪物原圖、照遊戲的範圍與時間播放，每種看過 1–5 個畫面。
- 同一支程式重跑一次，148 張完全相同。
- 混戰時夠不夠清楚、會不會太花，要由人試玩決定。

## 還沒做

子彈打中怪物的命中火花（屬於主角的特效）、雜湊干擾器的子彈交叉點提示、守關者登場。

## 修改

改 `art_source/gen_enemyfx.py` 裡同名的那一段，再執行 `python3 art_source/gen_enemyfx.py`（需要 `rsvg-convert`，同資料夾要有 `fxkit.py`）。

## 素材清單（併入 docs/ASSETS.md 與 Credits）

| 檔案 | 用途 | 來源 | 授權 |
|---|---|---|---|
| Resources/EnemyFx（148） | 小怪、精英怪與菁英詞綴特效 | 第 14 組，以 Claude（AI）編寫程式繪製，沒有外部素材；`art_source/gen_enemyfx.py` | 自製 |
