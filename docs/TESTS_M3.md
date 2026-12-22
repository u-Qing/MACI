# M3 驗收（T16–T21）

對應 STD v1.2。先依序執行過選單 1–3，再執行選單 **CyberInvasion/4 建立 M3 內容（T16–T21）**。
之後從 **MainMenu** 場景按 Play（開始遊戲 → 關卡選擇 → 技能樹／關卡）。

除錯鍵（開發版）：**F3** 持有核心 +50 並存檔、**F4** 切換「所有技能可用」（只影響目前關卡，不改存檔）。
存檔位置：選單 **CyberInvasion/工具/開啟存檔資料夾**（Windows 是 `%USERPROFILE%\AppData\LocalLow\<公司>\<產品>\save.json`）。
要從頭測：**CyberInvasion/工具/刪除存檔**。

## 0. 單元測試

Window > General > Test Runner > EditMode > Run All。新增 **M3Tests**（23 個）：

- 存檔：來回轉換保留所有欄位、欄位名稱與 SRS §6 相同、缺欄位用預設值、負數與錯誤型別被修正、損壞 JSON 丟出例外、寫入不留 save.tmp、覆寫、沒有存檔、損壞存檔另存為 save_corrupt.json 並回到預設
- 技能規則：核心足夠／不足、已解鎖、前置節點（TC-SKL-04 的規則）、找不到技能、核心不足時不扣除
- 護盾吸收 30 與 3 秒到期、冷卻比例倒數（暫停時不倒數）
- 關卡解鎖：只列已實作關卡並排序、通關第 2 關就解鎖第 5 關（TC-LVL-05）、依存檔判斷
- 製作群文字

## 1. 案例

| 案例 | 任務 | 操作 | 預期結果 |
|---|---|---|---|
| TC-SAV-01 結算 | T16 | 通關關卡 1，開啟存檔資料夾的 save.json | 有 `saveVersion`、`progress.levelsCleared`、`playerData.energyCores／unlockedSkills／bestRank／bestTimeSec`、`settings`；`bestRank.level1` 為這次評級 |
| TC-SAV-01 解鎖技能 | T16、T17 | 技能樹解鎖一個技能後看 save.json | `unlockedSkills` 多一筆（值 1），`energyCores` 已扣除 |
| TC-SAV-01 離開遊戲 | T16 | 主選單按「離開遊戲」（或直接停止 Play） | Console「[Save] 已存檔」；save.json 修改時間更新 |
| TC-SAV-01 設定 | T26 | 設定畫面是 P2（T26）；做之前 STR 這一項記「N/A（設定畫面未實作）」，其餘三個時機照測 | — |
| （損壞存檔） | T16 | 把 save.json 改成亂碼後 Play | 不崩潰；Console 紅字「存檔損壞……已另存為 save_corrupt.json」；以預設資料開始 |
| TC-SKL-01 | T17、T19 | 核心不足 15 時在技能樹解鎖「電磁護盾」；按 F3 補核心後再解鎖 | 不足：按鈕不能按、顯示「核心不足（需要 15）」、核心不變；足夠：扣 15、顯示「已解鎖」 |
| TC-SKL-02 | T16、T17 | 解鎖後停止 Play 再重新 Play（建置版：關閉再開） | 技能樹仍顯示已解鎖；關卡中可用 |
| TC-SKL-USE | T18 | 解鎖 Q／E／R 後進入關卡依序按 | Q：青色光圈擴散，半徑 3 內敵人各扣 30（Boss 只扣一次）；E：藍色光圈 3 秒，吸收 30 傷害（快消失時閃爍）；R：機體粉色閃爍 5 秒、射速 ×1.5；冷卻 5／8／15 秒，技能列遮罩逆時針倒數 |
| TC-HIT-03 | T18 | 解鎖電磁護盾後，在關卡 1 第一區按 E，站著讓特洛伊木馬（接觸 8）貼身 1.5 秒 | Console 的「護盾吸收 8」約每 0.5 秒一次、1.5 秒內最多 3 次；HP 不減；角色閃爍（受擊無敵） |
| TC-RNK-07 | T18 | 承上，護盾吸收滿 30 後通關（或看左下除錯列的 Dmg） | 被吸收的傷害不計入 Dmg；結算的傷害比只算實際扣血 |
| （未解鎖技能） | T18 | 未解鎖時按 Q | 技能列顯示灰色「未解鎖」，沒有效果；Console 提示 |
| （被動技能） | T18 | 解鎖裝甲強化、能量加速、磁吸模組後進關卡 | HP 上限 120；子彈傷害 ×1.2（打 HurtDummy 看扣血）；核心從約兩倍距離就被吸過來 |
| TC-UI-02 | T19 | 關卡選擇按「技能樹」，解鎖一個技能，按「返回」或 ESC | 可解鎖並扣除核心；關閉後回到關卡選擇，核心數同步更新 |
| TC-UI-04（主選單、製作群） | T19 | MainMenu 依序按「製作群」、ESC、「開始遊戲」 | 製作群逐項列出素材名稱、作者、來源、授權（含 Noto Sans TC）並自動往上捲（滾輪可手動）；ESC 返回；開始遊戲出現載入畫面並進入關卡選擇 |
| TC-LIC-01 | T19、T28 | 對照製作群與 docs/ASSETS.md | 每項素材都有來源與授權；兩邊項目一致（之後加素材要同時改 `Data/Credits.asset` 與 ASSETS.md） |
| （關卡選擇） | T19 | 刪除存檔後進入關卡選擇；通關關卡 1 後再回來 | 一開始只有關卡 1 可點、關卡 2 顯示「鎖」；通關後關卡 2 解鎖，關卡 1 顯示最佳評級與時間；未實作的關卡 3–5 不出現 |
| TC-LVL-05 | T19 | EditMode `Progression_SkipsUnimplementedLevels` | 通過（第五關簡化版在 M4 實作後再做一次手動測試） |
| TC-ENM-01（關卡 2） | T20 | 走完關卡 2 | 近戰：殭屍行程（綠色方塊）；遠程：中間人狙擊手（黃色圓，射程遠、子彈快，可躲在藍色機櫃後）；Boss：加密勒索母體（紅色菱形＋兩個黃色加密鎖） |
| TC-LVL-01（關卡 2） | T20 | 進入第二區「資料交換區」 | 兩道閘門關閉；3 波依序出現，全清後開門 |
| TC-BRK-01–07（關卡 2） | T20 | 同 M2 的 Boss 測試，對象換成加密勒索母體 | 左加密鎖破壞後不再出 aimed_spread，右加密鎖破壞後不再出 radial_burst |
| （Boss 血條） | T21 | 進入 Boss 區 | 畫面上方出現 Boss 名稱與血條、部位破壞數；扣血時有白色殘影；硬直時顯示「硬直」；Boss 死亡後淡出 |
| TC-UI-01 | T21 | Game 視窗切 1920×1080、2560×1080（21:9）看 HUD、技能樹、製作群、結算 | 不變形、不被裁切（所有 Canvas 以高度縮放，21:9 時左右變寬） |
| （建置 v0.9） | T21 | 選單 **CyberInvasion/5 建置 Windows v0.9** | 產生 `Builds/CyberInvasion_v0.9/CyberInvasion.exe`；從主選單開始可以玩完關卡 1、2；關閉再開後進度保留 |
| TC-REP-01 | T21 | push 後，在另一個資料夾 `git clone` 全新的 repo，用 Unity 開啟，再執行選單 5 | 不必重跑選單 1–4 就能建置並執行（場景、prefab、資產都有提交）；`git log` 的訊息都標了需求編號 |

## 2. 建置 v0.9 與標記

1. Unity Hub → Installs → 你的 Unity 版本 → Add modules → 勾 **Windows Build Support (Mono)**。
2. 選單 **CyberInvasion/5**。它會設定產品名稱「怪物討伐：賽博入侵」、版本 0.9.0、1920×1080 全螢幕視窗，排除 Sandbox，用 Development Build 輸出。
3. 把整個 `Builds/CyberInvasion_v0.9` 資料夾壓成 zip（不要只拿 exe），換一台電腦或同學電腦測試能啟動、能存檔。
4. 驗收通過後提交並標記（repo 為 `u-Qing/MACI`；在進度試算表把 T16–T21 改成「完成」）：

```bash
git add -A
git commit -m "feat(M3): JSON 存檔、技能系統、主選單／關卡選擇／技能樹／製作群、關卡 2、Boss 血條" \
  -m "T16–T21 驗收通過 (Refs #5)"
git tag -a v0.9 -m "M3 MVP：關卡 1、2 可玩，存檔與技能"
git push origin main --tags
```

zip 可以上傳到 GitHub Releases（Releases → Draft a new release → 選 v0.9 → 拖入 zip）。

## 3. STR 紀錄表

| 案例 | 版本（commit） | 日期 | 結果 | 缺陷編號 |
|---|---|---|---|---|
| TC-SAV-01 | | | | |
| TC-SKL-01 | | | | |
| TC-SKL-02 | | | | |
| TC-SKL-USE | | | | |
| TC-HIT-03 | | | | |
| TC-RNK-07 | | | | |
| TC-UI-01 | | | | |
| TC-UI-02 | | | | |
| TC-UI-04 | | | | |
| TC-LIC-01 | | | | |
| TC-LVL-05 | | | | |
| TC-ENM-01（關卡 2） | | | | |
| TC-LVL-01（關卡 2） | | | | |
| TC-BRK-01–07（關卡 2） | | | | |
| 建置 v0.9 | | | | |
| TC-REP-01 | | | | |
