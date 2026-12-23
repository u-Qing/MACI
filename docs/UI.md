# 介面內容與驗收

對應 STD v2.0，結果記在 STR。版面由選單 7 依 `Editor/UIBuilder.cs` 產生；實際畫面見 README 的截圖，或執行「工具 → 介面截圖」。

## 各畫面

| 畫面 | 內容 | 需求 |
|---|---|---|
| 主選單 | 標題圖、開始／資料庫／設定／製作群／離開、目前進度、操作提示；角色會緩慢飄動 | SRS §4.6 |
| 關卡選擇 | 左側 5 張關卡卡片（地圖、最佳紀錄、評級、鎖頭）；右側預覽地圖、Boss、怪物、評級時間與「進入關卡」 | FR-1.9、§4.6 |
| 技能樹 | 6 欄 2 排；外框顏色：金＝滿級、綠＝已解鎖、青＝可解鎖、灰＝條件不足 | FR-3.1–3.5 |
| 資料庫 | 怪物圖鑑、成就、劇情三頁 | FR-9.6–9.8 |
| 劇情 | 開場 4 頁、結局 3 頁；下一頁、略過 | FR-9.6 |
| 設定 | 主音量、音樂、音效、Bloom、畫面震動、全螢幕、固定鍵位一覽、清除進度 | FR-7.3、7.4、9.2、9.11、9.14 |
| 製作群 | 可捲動的素材與授權清單 | NFR-5 |
| 戰鬥 HUD | 血條（50% 以下黃、25% 以下紅）、核心、晶片；閃避與 Q／E／R 的冷卻秒數；Boss 血條、部位圖示、第二階段刻度；小地圖 | §4.2 |
| 暫停 | 關卡、區域、時間；繼續、重新開始、返回關卡選擇；主音量、音樂、音效 | FR-8、9.13 |
| 技能提示 | 有技能可以解鎖或升級時，關卡選擇的按鈕變成金色並顯示數量 | FR-9.15 |
| 關卡提示 | 開場字卡、區域提示、Boss 警告、教學、成就 | FR-9.5、9.6、9.8 |
| 結算 | 評級徽章與 5 列結果（時間、傷害比、部位、核心、晶片）；重試、返回、下一關 | FR-5、FR-9.10 |
| 載入 | 進度條與隨機提示 | FR-1.5 |
| 提示列、遊戲圖示 | 畫面上方的短暫訊息；`.exe` 的圖示 | — |

## 驗收

| 項目 | 步驟 | 預期結果 |
|---|---|---|
| TC-UI-01 | Game 視窗分別設 1920×1080 與 2560×1080，逐一開啟上面的畫面 | 文字與按鈕都在畫面內，沒有重疊或變形 |
| TC-UI-02 | 關卡選擇 → 技能樹，解鎖一個技能 | 外框由青色變綠色，核心數減少 |
| 關卡預覽 | 滑鼠移到各張卡片；再移到鎖定的關卡 | 右側內容跟著換；鎖定的關卡只有剪影，不能進入 |
| 進入關卡 | 點卡片，或選好後按「進入關卡」 | 都會進入該關 |
| HUD | 受傷到 50%、30%、25% 以下；閃避；放技能 | 血條在 50%、25% 變色，30% 時邊緣出現紅色暈影；閃避與技能格顯示冷卻，恢復時外框亮一下 |
| Boss 血條 | 破壞一個部位；打到 50% 以下 | 部位圖示變成橘色裂開的外框；白色刻度消失 |
| 暫停 | 戰鬥中按 Esc | 顯示關卡、區域與時間；三條音量拉桿立刻生效，和設定畫面的數值一致 |
| TC-UI-03 | 通關 | 掃描線與亮帶在結果表格底下移動，評級字彈出並發光 |
| 載入 | 連續進出關卡 | 每次提示不同，畫面不凍結 |
| 單元測試 | Test Runner：UITests 7 個 | 全部通過 |

## 改版面
所有座標都在 `Editor/UIBuilder.cs` 名稱結尾是 `Layout` 的方法，以 1920×1080 為準。改完重跑選單 7。關卡提示與成就提示在執行中建立，座標在 `Scripts/UI/LevelOverlayUI.cs` 與 `Scripts/Progress/ProgressTracker.cs`。**不要直接在場景或 prefab 裡移動**，下次執行選單 7 會被蓋掉。

## 程式

| 檔案 | 說明 |
|---|---|
| Editor/UIBuilder.cs | 排版、換圖、接欄位；由選單 7 最後呼叫 |
| Scripts/UI/LevelPreviewUI.cs、LevelCardHover.cs | 關卡預覽 |
| Scripts/UI/HudExtras.cs、BossBarExtras.cs | 血條變色、暈影、冷卻秒數；Boss 部位圖示與刻度 |
| Scripts/UI/LoadingSkin.cs | 載入畫面的外觀與提示；不改 `SceneLoader` |
| Scripts/UI/PauseInfo.cs、MenuProgress.cs | 暫停資訊、主選單進度 |
| Scripts/UI/ButtonHover.cs、UIFloat.cs | 按鈕放大、角色飄動 |
| Scripts/UI/DatabaseUI.cs、StoryUI.cs、LevelOverlayUI.cs、UiKit.cs | 資料庫、劇情、關卡提示；驗收見 `TESTS_FEEL.md` |
| Scripts/UI/VolumePanel.cs、ResetProgressUI.cs、SkillHints.cs、SkillButtonHint.cs | 暫停選單音量、清除進度、可強化技能提示；驗收見 `TESTS_FEEL.md` |
| 修改：ResultUI、ResultFx、SkillNodeView、LevelMapThumb、NoticeUI、PlayerSkillController | 結果表格、外框顏色、鎖頭、提示列外框、技能名稱 |
