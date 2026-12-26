# n15：關卡選擇改成世界地圖（只放擴充版）

12/24–12/26 已在 Unity 6000.7.1f1 編譯並測試，結果見 STR 附錄 A。 `docs/worldmap/` 的圖是用同一份座標畫出來的預覽，不是實機截圖。

## 內容

- 全部是新檔案，不取代任何既有檔案，不用執行選單。需要 n1–n8（用到 ChallengeUI、HeroPicker、RankColor），不能裝在 v1.0。
- `Scripts/UI/WorldMapUI.cs`：進入 LevelSelect 場景時自動加上。
- `Scripts/UI/WorldMapLayout.cs`：座標表與計算，由 `art_source/worldmap/gen_cs.py` 產生。
- `Resources/WorldMap/`：37 張圖與匯入設定。
- 原本的卡片清單只是隱藏，解鎖規則、關卡預覽、威脅等級與自動測試照常使用。

## 安裝

1. 切到 `expansion`，解壓到專案根目錄，等編譯與匯入完成，Console 沒有紅字。
2. EditMode 多 5 個測試（WorldMapTests），全部通過。

要退回原本的清單：刪掉 `Resources/WorldMap`、`WorldMapUI.cs`、`WorldMapLayout.cs`、`WorldMapTests.cs`，或在進入畫面前設 `WorldMapUI.Enabled = false`。

## 手動檢查

| # | 步驟 | 預期 |
|---|---|---|
| 1 | 新存檔進入關卡選擇 | 全圖；第 1 關亮，白點沿路線流動；第 2–5 關變暗上鎖；右下「已淨化 0／5」 |
| 2 | 點第 1 關（建築或名牌） | 地圖放大，右邊出現預覽與威脅等級，左下按鈕移回原位 |
| 3 | 按「進入關卡」或 Enter | 進入第 1 關 |
| 4 | 通關後返回關卡選擇 | 約 0.7 秒後第 1 關路線變青打勾、根系變暗，第 2 關亮起 |
| 5 | 點鎖住的關卡 | 可以放大看剪影，按鈕是「尚未解鎖」 |
| 6 | 放大時按「看全圖」或滑鼠右鍵 | 回到全圖；ESC 仍是回主選單 |
| 7 | 全圖時用方向鍵與 Enter | 依關卡順序切換，Enter 放大 |
| 8 | 打開技能樹、角色、任務、規則、每日挑戰、競技場 | 視窗蓋在地圖上面，不能點到後面 |
| 9 | 1920×1080、2560×1080、1920×1200 | 沒有空白邊，按鈕不擋到終局核心 |

再跑一次 `UiCapture`，第 03、13、18 張會拍到全圖。
