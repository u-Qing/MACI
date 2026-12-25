# Boss 普通攻擊與技能特效圖（擴充版，2026-12-24）

65 種特效、97 張 PNG，對應 `claude/Boss技能設計.md` 的 10 種專屬普攻與 15 個技能。**只放擴充版，v1.0 不要放。** 只有圖片、產生程式與本文件，沒有 Unity 程式碼；Boss 技能的程式寫好、接上之前，遊戲裡看不到。

放法：解壓到專案根目錄，全部是新檔案。

**第二版（12/24 晚上，取代第一版）：** 修正 `neuro_link` 中間的亮線沒畫出來，以及幾張閃電圖的光暈被切掉。檔名與大小不變。

## 匯入設定

- 圖在 `Assets/_Project/Resources/BossFx/`。同資料夾的 `bossfx.json` 有每種圖的 `ppu`、`pivot`、`units`（寬、高幾單位）、`frames`、`rotate`、`tint`。匯入時照 `ppu` 與 `pivot` 設定，縮放 1 就是設計的大小。
- Texture Type：Sprite；Mesh Type：Full Rect；Filter：Bilinear；不產生 Mip Maps；Max Size 1024。
- 多張的命名是 `名稱_0`、`名稱_1`…，照順序播一次就關掉。
- **方向：** `rotate` 為 true 的圖都朝右（0 度），轉到瞄準方向即可。其他圖不要旋轉：上面有圖示，轉了會上下顛倒（鎖頭、投票牌、fork 炸彈、問號、勾勾）。
- 程式應該用 `BodyPartVisual`／`CircleMark` 那種從物件池拿的 SpriteRenderer，不要每次 Instantiate。

## 共用：地面預告（白色，程式染色）

全部 Boss 用同一種危險色 **`#FF5A4A`**，玩家只要記一種。圖上有黑邊，染色後在第五關的深紅地板上也看得到。顯示方式：外框一出現就是完整範圍，同一張圖再疊一層由小長到滿（表示剩多少時間），最後 25% 的時間閃爍。

| 檔名 | 用在 | 縮放 |
|---|---|---|
| `tele_circle` | 圓形範圍：連環突觸、斥力場、kill -9、勒索加密的起點 | 圖的半徑是 1 單位，縮放 = 半徑 |
| `tele_arc140` | 樹突橫掃（140 度） | 縮放 3.5 |
| `tele_quarter` | 巨臂重擊的其中一半 | 縮放 4.5；前方偏左那半直接用，另一半順時針轉 90 度 |
| `tele_half` | 180 度半圓，備用 | 縮放 = 半徑 |
| `tele_ring` | 崩解環，內外半徑約 0.49 : 1 | 縮放 4.5 |
| `tele_lane` | 直線：鎖鏈甩擊、根系穿刺、分叉鏈、橫向擴散、糾纏彈的連線 | 4 × 1 單位，軸心在左端，X 縮放 = 長度 ÷ 4 |

## 1 神經元核心

| 檔名 | 影格 | 用在 |
|---|---|---|
| `neuro_bullet_wave` | 1 | 腦波彈 |
| `neuro_sweep` | 4，共 0.32 秒 | 樹突橫掃。從一側掃到另一側；第二階段的第二下把 Flip Y 打開就會反方向掃 |
| `neuro_synapse_mark` | 1 | 連環突觸的圈，疊在 `tele_circle` 上，慢慢轉 |
| `neuro_synapse_hit` | 4，共 0.34 秒 | 連環突觸放電；節點被打爆也可用（縮放 0.7） |
| `neuro_descent_mark` | 1 | 梯度下降的落點 |
| `neuro_descent_hit` | 4，共 0.36 秒 | 停下時的衝擊 |
| `neuro_node`、`neuro_node_broken` | 1 | 反向傳播的節點、打掉後 |
| `neuro_link` | 1 | 節點之間的線，可用 Tiled 重複。預告 0.45 透明、通電後 1 |
| `neuro_pulse` | 1 | 沿線跑的電流頭，尾巴在後面；回程轉 180 度 |

## 2 加密勒索母體

| 檔名 | 影格 | 用在 |
|---|---|---|
| `ransom_bullet_block` | 1 | 區塊彈，每塊 3×3，間距 0.55 |
| `ransom_chain` | 1 | 鎖鏈甩擊，長 5.5，軸心在 Boss；X 縮放 0→1 用 0.08 秒，收回 0.16 秒 |
| `ransom_lock`、`ransom_lock_alert` | 1 | 掩體上鎖；最後 0.35 秒兩張交替閃 |
| `ransom_lock_burst` | 4，共 0.36 秒 | 鎖炸開；金鑰打破、技能解鎖也用 |
| `ransom_bullet_wall` | 1 | 加密掩體射出的子彈、橫向擴散的彈牆 |
| `ransom_wave` | 1 | 勒索加密的波。圖的半徑是 7 單位，縮放 = 目前半徑 ÷ 7 |
| `ransom_key`、`ransom_key_broken` | 1 | 金鑰、打破後 |
| `ransom_slot_lock` | 1 | 疊在被鎖住的技能格上（介面） |

## 3 拜占庭崩解體

| 檔名 | 影格 | 用在 |
|---|---|---|
| `byz_bullet` | 1 | 延遲彈、偽造訊息的真子彈（實心、有勾） |
| `byz_bullet_hold` | 1 | 延遲彈停住的 0.8 秒 |
| `byz_bullet_fake` | 1 | 偽造訊息的假子彈（半透明虛線、有叉）。**不要再調淡，也不要加碰撞** |
| `byz_ring` | 4，共 0.44 秒 | 崩解環 |
| `byz_beam` | 1 | 分叉鏈的光束，軸心在左端，可用 Tiled 重複 |
| `byz_beam_split` | 1 | 光束分叉的那一點 |
| `byz_vote_left`、`_mid`、`_right` | 1 | 投票牌：左＝藍色三角、中＝黃色方形、右＝粉紅圓形。場地下緣也放同樣三張小圖，讓玩家知道哪一區是哪一個 |
| `byz_zone` | 1 | 得兩票的區域，4 × 4 單位，用 Tiled 鋪滿 |
| `byz_bomb` | 4，共 0.5 秒 | 轟炸，一區放 5 個、相隔 0.07 秒，圖不要超出該區的邊界，以免看錯範圍 |

## 4 後量子奇點母體

| 檔名 | 影格 | 用在 |
|---|---|---|
| `quantum_bullet` | 1 | 引力彎彈、糾纏彈、事件視界爆開的子彈；尾巴朝後，每一幀轉向移動方向 |
| `quantum_push` | 4，共 0.4 秒 | 斥力場 |
| `quantum_super_wait`、`_safe`、`_blast` | 1 | 疊加態的半圓：未決定、安全、爆炸。半徑 5，軸心在圓心；部位破壞後縮放 0.7 |
| `quantum_icon_wait`、`quantum_icon_safe` | 1 | 半圓上的「？」與「✓」，獨立一張、不旋轉，放在離圓心 2.4 單位的地方 |
| `quantum_portal` | 1 | 傳送門，持續旋轉 |
| `quantum_hole` | 1 | 黑洞。漩渦半徑 3.5＝會吃掉子彈的範圍；黑色中心＝每秒 10 傷害的範圍（圖約 1.2，判定 1，對玩家有利） |
| `quantum_hole_rim` | 1 | 拉力範圍，半徑 7；第二階段縮放 9 ÷ 7 |
| `quantum_burst` | 4，共 0.44 秒 | 黑洞爆開 |

## 5 Root Genesis Behemoth

| 檔名 | 影格 | 用在 |
|---|---|---|
| `root_spike` | 3，共 0.5 秒 | 根系穿刺，一根一個，軸心在地面 |
| `root_slam` | 4，共 0.36 秒 | 巨臂重擊的一半，軸心在 Boss；另一半順時針轉 90 度。第二階段補的一圈用四個 |
| `root_kill_aim`、`root_kill_lock` | 1 | kill -9 的框：跟著玩家（黃）、停住（紅色叉叉） |
| `root_kill_hit` | 4，共 0.34 秒 | 打擊；fork 分裂、地板被刪除的瞬間也用 |
| `root_fork_l`、`_m`、`_s` | 1 | fork 炸彈：第 1 層大、第 2 層中、第 3 與第 4 層小（第 4 層縮放 0.85） |
| `root_terminal` | 1 | rm -rf / 的指令視窗，文字用 TMP 逐字打出 |
| `root_tile_warn`、`_deleted`、`_safe` | 1 | 地板三種狀態，14 × 14 單位，依實際格子大小縮放 |

## 大技能名稱條

`title_neuro`、`title_ransom`、`title_byz`、`title_quantum`、`title_root`：底圖，**沒有文字**，名稱用 TMP 疊上去。橫向展開 0.18 秒、停 1.1 秒、淡出 0.3 秒。

## 圖層順序（由下往上）

地板狀態（`root_tile_*`、`byz_zone`）→ 地面預告 → 落點與鎖定標記 → 角色影子 → 掩體與角色 → 命中特效 → 子彈 → 介面。子彈要在特效上面，才不會被爆炸蓋住。

## 檢查結果（沒有在 Unity 裡看過）

- 25 招都在五關各自的地板圖上，照設計的範圍、速度、時間播放過，每招看 2–6 個畫面；修過第三關紫色子彈看不清楚、第五關深紅地板上預告太暗、疊加態的「？」會上下顛倒三個問題。
- 同一支程式重跑一次，97 張完全相同。
- 全部載入約 63 MB 顯示記憶體（未壓縮）。建議只在 Boss 關載入該 Boss 的圖，離開時釋放。
- 好不好看、混戰時清不清楚，要由人試玩決定。

## 修改

改 `art_source/gen_bossfx.py` 裡同名的那一段，再執行 `python3 art_source/gen_bossfx.py`（需要 `rsvg-convert`）。

## 素材清單（併入 docs/ASSETS.md 與 Credits）

| 檔案 | 用途 | 來源 | 授權 |
|---|---|---|---|
| Resources/BossFx（97） | Boss 專屬普攻與技能特效 | 第 14 組，以 Claude（AI）編寫程式繪製，沒有外部素材；`art_source/gen_bossfx.py` | 自製 |
