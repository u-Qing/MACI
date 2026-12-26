# 黃金票證偽造者 美術包（第二版，只放擴充版）

第五關專屬菁英。以 GitHub 85c6f02 的 `art_source/gen4.py` 同一套設定重畫：256x256、170 像素／單位、線寬、漸層與光暈都相同。取代第一版。
沒有 Unity 程式碼，12/25 已匯入 Unity 並用在擴充版。解壓到專案根目錄，全部是新檔案。

- `Assets/_Project/Art/Game/Enemies/golden_ticket_forger*.png`
  - 主圖、`_move_0-5`、`_face`、`_charge`、`_flash`：命名和其他怪物相同，`CharacterInstaller.SetupEnemy` 可直接使用。
  - `_cast_0-3`（授權，0-2 蓄力 0.8 秒、3 蓋章）、`_shoot_0-2`（射票證，0 蓄力 0.5 秒）：現有 EnemyVisual 沒有播放專屬動作的功能，要另外寫；沒寫時用 move＋charge 也能運作。播放時疊 `_charge`。
- `Art/Game/Combat/`：`bullet_ticket`（朝右）、`ticket_mark`（隊友的授權標記）、`ticket_link`（金線，可左右重複），128x128。
- `Resources/Portraits/golden_ticket_forger.png` 頭像。
- 建議 `Size = 1.2f`，和其他菁英相同。受擊與倒下沿用現有的閃白與死亡收縮，不需要圖。
- 重新產圖：在 `art_source` 執行 `python3 gen11.py`（要有 `gen.py`、`gen3.py`、`gen4.py`）。
- 來源：第 14 組，過程中由 AI 協助製作（Claude）。
