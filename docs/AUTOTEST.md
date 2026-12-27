# 自動測試工具

STD 的案例大多可以由 Unity 編輯器裡的工具重跑，結果寫在 Console。工具只在編輯器與「自動測試版」編譯（`UNITY_EDITOR || CYBER_AUTOTEST`），v1.0 正式版不包含。

- 全部使用獨立的測試存檔（存檔資料夾底下的 `autotest/`），不會動到玩家自己的進度。
- 「自動遊玩」由 AutoPilot 代替鍵盤滑鼠：透過 `InputHandler.Source` 送出移動、瞄準、射擊、閃避與技能，走的是和玩家相同的程式，不使用除錯鍵。
- 實體按鍵、滑鼠與聽感不在自動測試範圍，至少手動玩過一次關卡 1 確認。

## 編輯器選單（CyberInvasion → 工具）

除了標明場景的，其餘都從 MainMenu 按 Play 後執行。

| 選單 | 案例 | 看 Console 的 |
|---|---|---|
| 自動遊玩五關 | TC-LVL-01、06–09、TC-ENM-01、TC-BRK-05、TC-AUD-02 | `[Auto]`、`[Rec]` |
| P1 回歸量測 | TC-MOV-01–03、TC-AIM-01、02、TC-DOD-01–03、TC-FSM-01–03、TC-HIT-01–03、TC-RES-01–03、06、TC-LVL-02、04、05、TC-SKL-01、02、TC-RNK-06、07、TC-PAU-01、02、TC-UI-02、04、TC-LIC-01、TC-STB-02；另檢查載入中按 ESC（BUG-017） | `[P1]` |
| 瞄準量測（Sandbox） | TC-AIM-01（實際滑鼠位置） | `[AimProbe]` |
| 技能量測（Level1） | TC-SKL-USE | `[SkillProbe]` |
| 生成量測（Level1） | TC-LVL-03 | `[SpawnProbe]` |
| Boss 部位量測、Boss 只打身體（Level1、Level2） | TC-BRK-01–04、06、07 | `[BossProbe]` |
| 碰撞規則量測（Level1） | TC-COL-01 | `[Collision]` |
| 存檔測試：備份／弄壞／還原（不用按 Play） | TC-SAV-01、03（存檔損壞） | `[SaveGuard]`、`[Save]` |
| P2 功能量測 | TC-SAV-01（變更設定）、TC-SAV-02–05、TC-SKL-03、04、TC-AUD-01、TC-UI-03 | `[P2]` |
| 怪物機制量測（Sandbox） | TC-ENM-02、03 | `[Enm]` |
| P3 功能量測 | TC-EXP-01–17、TC-LVL-10、TC-RES-05；另檢查第五關 Boss 戰的閘門、擊敗演出與結算按鈕（BUG-010–012） | `[P3]` |
| 重玩玩法量測 | TC-RUN-01–07 | `[Run]` |
| 角色專屬戰鬥量測 | TC-KIT-01–08 | `[Kit]` |
| 主題地圖量測 | TC-MAP-01–09（五關背景與場地、破洞掉落、怪物繞過斷橋） | `[Map]` |
| 介面截圖 | TC-UI-01（目前的 Game 視窗解析度） | `[UI]`，圖片在 `Logs/ui/` |

單元測試：Window → General → Test Runner → EditMode → Run All（281 個）。

## 自動測試版（TC-PERF、TC-STB、建置版回歸）

選單「工具 → 建置自動測試版」輸出 `Builds/CyberInvasion_v1.1_autotest/`：內容與開發版相同，另含 Sandbox 場景與量測工具，產品名稱多了「（測試）」，存檔與正式版分開。以命令列指定計畫：

```
CyberInvasion.exe -autotest "fresh back probe:P1 probe:P2 probe:P3 probe:Enm probe:Collision quit" -logFile regression.log
CyberInvasion.exe -autotest "fresh back level1 buy level2 buy level3 buy level4 buy level5 buy soak:1800 quit" -logFile soak.log
CyberInvasion.exe -autotest "keep back clean uncap perf soak:720:level5,level2,level3 perf quit" -logFile perf.log
```

| 指令 | 作用 |
|---|---|
| `fresh`／`keep` | 全新的測試存檔／沿用上一次的 |
| `levelN`、`levelN:body` | 玩到通關（`tries:N` 設定每關最多幾次）；`body` 只打 Boss 身體 |
| `buy` | 到技能樹把買得起的都買 |
| `soak:秒`、`soak:秒:level4,level5` | 連續遊玩指定的時間（可限定關卡），結束時印出例外數 |
| `probe:P1`、`P2`、`P3`、`Enm`、`Collision`、`Run`、`Hero`、`Polish`、`Kit`、`Map` | 執行上表的量測工具 |
| `extras` | 之後的關卡也啟用精準閃避、三選一強化（直接選第一項）、威脅等級，以及 n2 的隨機波次、第 3、4 關守關者、連殺、硬直加傷與成就晶片；沒有這個指令時全部關閉 |
| `kits` | 之後改用角色專屬戰鬥（FR-12）：自己的遠攻、近戰、專屬技能與技能樹；自動遊玩會用右鍵與 F，`buy` 買目前角色的技能。沒有這個指令時沿用共用的技能樹 |
| `hero:agent`、`phantom`、`breaker`、`hunter` | 之後的關卡使用這名角色，不受解鎖限制 |
| `threat:N` | 之後的關卡使用威脅等級 N（0–5），不受解鎖限制 |
| `perf` | 開始／停止 F1 效能監看（幀率、延遲、記憶體、GC 配置、Draw Call），結果寫入 `perf_log.csv` |
| `uncap` | 關閉垂直同步，量測最高幀率 |
| `back` | 把視窗放到最後面，不影響正在使用電腦的人 |
| `clean` | 隱藏左下角的除錯文字（錄影、截圖用；量 GC 時也要加，除錯文字每幀會配置字串） |
| `quit` | 做完後結束程式 |
