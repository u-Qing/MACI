# 怪物討伐：賽博入侵（Cyber Invasion: Monster Hunt）

軟體工程概論專案｜第14組 羅雨涵（411580300）｜Unity 2D URP＋C#｜對應 SRS v5.9、SDD v2.12、STD v2.1

> **本分支是擴充版 v1.1**，新功能與測試結果見 [docs/RELEASE_NOTES_v1.1.md](docs/RELEASE_NOTES_v1.1.md)。正式驗收的 v1.0 在 `main` 分支。

2D 頂視角的賽博朋克動作 RPG。五個關卡、25 種由真實資安攻擊化身的怪物：清光封鎖戰、破壞 Boss 的部位、取得高能核心與賽博晶片強化技能，把被佔領的城市一關一關搶回來。

| 主選單 | 關卡選擇 |
|---|---|
| ![主選單](docs/images/menu.jpg) | ![關卡選擇](docs/images/levels.jpg) |
| **封鎖戰** | **Boss 戰** |
| ![封鎖戰](docs/images/battle.jpg) | ![Boss 戰](docs/images/boss.jpg) |

## 下載與執行

1. 把隨作業繳交的 `CyberInvasion_v1.1.zip` 解壓縮到任一資料夾；也可以依下方「開啟專案」自行建置。
2. 執行 `CyberInvasion.exe`（Windows 10／11 64 位元，不需安裝，也不需要網路）。

存檔在 `%USERPROFILE%\AppData\LocalLow\FJU SE Team14\怪物討伐：賽博入侵（擴充版）\save.json`，刪除遊戲資料夾不會影響進度。在 Unity 編輯器中執行時，存檔在 `Group14\Cyber Invasion`，兩邊互不影響。

## 操作

| 按鍵 | 功能 |
|---|---|
| WASD | 八向移動 |
| 滑鼠／左鍵按住 | 瞄準／連射（射速依角色） |
| 右鍵按住 | 近戰 |
| Space | 閃避（無敵 0.3 秒、冷卻依角色） |
| F | 專屬技能，不用解鎖 |
| Q／E／R | 目前角色的主動技能（在技能樹解鎖） |
| ESC | 暫停；選單中為返回 |

## 遊戲內容

| 項目 | 內容 |
|---|---|
| 關卡 | 高架橋、資料核心、伺服器塔、奇點主機、終局核心；第五關每次抽 3 隻守關者，組合不同 |
| 角色 | 特務、幻影、破壁者、獵手；各有遠攻、近戰、專屬技能與技能樹，後三名在通關關卡 1、2、3 後開放 |
| 怪物 | 20 種小怪（近戰、遠程、特化、菁英）與 5 隻 Boss；Boss 各有 2 個可破壞的部位，破壞後硬直並封鎖一種招式，HP 低於 50% 進入第二階段 |
| 評級 | SS／S／A／B／C，依時間、傷害比與破壞部位；失敗可從關卡開頭重試 |
| 成長 | 每名角色 14 個技能節點（高能核心解鎖）、技能升級（賽博晶片） |
| 其他 | 挑戰規則、每日挑戰、無盡模式、Boss 連戰、教學、劇情、怪物圖鑑、15 個成就、音量與畫面設定；存檔有備份與損壞復原 |

## 開啟專案

需要 **Unity 6000.7.1f1**（或同一版次之後的 6000.7）與 Windows Build Support。

1. `git clone https://github.com/u-Qing/MACI.git`，用 Unity Hub 開啟該資料夾。場景、prefab 與資料都已提交，不用再執行選單。
2. 開啟 `Assets/_Project/Scenes/MainMenu.unity`，按 Play。
3. 建置：選單 **CyberInvasion → 6. 建置 Windows 擴充版 v1.1**，輸出到 `Builds/CyberInvasion_v1.1/`。

選單 1–4 與 7 用來重新產生內容（只補缺少的東西，不覆蓋改過的數值），改了 `Data/Maps/*.txt` 或 `Editor/UIBuilder.cs` 的版面後要重跑選單 7。

## 測試

- **單元測試**：Window → General → Test Runner → EditMode → Run All，共 274 個。
- **自動測試工具**：選單 CyberInvasion → 工具，可以自動玩完五關、量測瞄準誤差、碰撞、存檔、怪物機制與每個畫面的版面，對照表見 [docs/AUTOTEST.md](docs/AUTOTEST.md)。
- **手動步驟**：`docs/TESTS_*.md`，編號與 STD 相同；結果記在 STR。
- **開發版按鍵**（v1.0 不作用）：F1 效能監看、F2 幀率、F3 核心 +50、F4 技能全開、F5 晶片 +10、F9 測試例外、F10 受到 999 傷害；Sandbox 場景按 Tab 開怪物測試場。

## 專案結構

```
Assets/_Project/
  Scripts/       執行期程式
    Core/        輸入、遊戲狀態、狀態機、物件池、場景載入、錯誤記錄、效能監看
    Player/  Combat/  Skills/        玩家、傷害與子彈、主動技能
    Enemies/  Boss/  Level/          怪物行為與能力、Boss 與部位、關卡區域與閘門
    Systems/     存檔、資源、技能樹、評級、音效
    Feel/  Progress/  Visuals/       打擊回饋、教學與成就、角色動畫
    UI/  Data/   介面、ScriptableObject 資料類別
    Debug/       測試工具（AutoTest 不會編進 v1.0）
  Editor/        選單 1–7、建置、介面與地圖產生器
  Data/          怪物、Boss、關卡、技能的數值；Maps/ 是文字地圖
  Tests/EditMode/  單元測試
docs/            測試步驟、自動測試、介面、素材授權、發佈說明
art_source/、audio_source/   圖片與聲音的產生程式
```

架構與類別說明見 SDD。

## 提交規則

- 實作期間的 commit 都引用 `Refs #5`，並標出需求與任務，例如 `feat(FR-6.1): JSON 存檔 (T16, Refs #5)`；修缺陷用 `fix(案例編號)`。只有最終繳交的 commit 寫 `Closes #5`。
- 進度記在 Google 試算表「[賽博入侵 實作進度（T01–T30）](https://docs.google.com/spreadsheets/d/1Cqt-3pX9JU6g1PhXCJf1zGosk8fSWFWrq1iGyy4_ETg/edit)」。

## 素材與授權

程式、圖片與音樂為第 14 組自製，過程中由 AI 協助製作（Claude；主選單背景與角色全身圖使用 PixAI、Gemini）；字型為 Noto Sans TC 與 Liberation Sans（SIL OFL 1.1）。完整清單見 [docs/ASSETS.md](docs/ASSETS.md) 與遊戲中的「製作群」。

## 常見問題

- **在編輯器點其他視窗就暫停**：這是 FR-8.2 的失焦自動暫停，按繼續即可。
- **想從頭測存檔**：選單 CyberInvasion → 工具 → 刪除存檔；「開啟存檔資料夾」可以直接看 `save.json`。
- **要調整數值**：改 `Data/` 裡的資產，不用改程式。
- **直接測 Boss**：把關卡場景 LevelManager 的 Debug Start Sector 改成 3，測完改回 0。
