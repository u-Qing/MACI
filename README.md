# 怪物討伐：賽博入侵（Cyber Invasion: Monster Hunt）

軟體工程概論專案｜第14組 羅雨涵（411580300）｜Unity 2D URP＋C#｜對應 SRS v5.8、SDD v2.10、STD v1.9｜期末 2026-12-31

## 目前進度

| 里程碑 | 任務 | 狀態 |
|---|---|---|
| M0 環境建置 | T01–T03 | 程式與編輯器工具完成（2026-12-06） |
| M1 角色與戰鬥 | T04–T09 | 程式完成（2026-12-06），待在 Unity 驗收 |
| M2 關卡 1 可玩 | T10–T15 | 程式完成（2026-12-07），待在 Unity 驗收 |
| M3 MVP v0.9 | T16–T21 | 程式完成（2026-12-13），待在 Unity 驗收與建置 v0.9 |
| M4 起 | T22–T30 | 依 ROADMAP.md 與每日實作排程進行（期末 2026-12-31） |

## 快速開始

1. **建專案**：Unity Hub → New project → **Universal 2D**（Unity 6 LTS 或 2022.3 LTS），名稱 `CyberInvasion`。建立後關閉 Unity。
2. **放入程式**：把這個資料夾的內容複製到專案根目錄（和 `Assets`、`ProjectSettings` 同一層）：`Assets/_Project`、`docs`、`README.md`、`ROADMAP.md`、`.gitignore`、`.gitattributes`。
3. **開啟專案**，等編譯完成。此時 Console 若出現「舊版 Input Manager 未啟用」是正常的，下一步會修正。
4. **選單 CyberInvasion → 1. 專案設定（T01–T02）**：建立資料夾、圖層 6–12 與碰撞矩陣、Sorting Layers、四個場景、Build Settings、Bloom＋Vignette、`Resources/_Systems.prefab`，並把 Active Input Handling 改為 Both。對話框要求重新啟動時，關閉並重開 Unity。
5. **TextMeshPro**：Window → TextMeshPro → Import TMP Essential Resources（Unity 6 第一次用到 TMP 時會自動跳出）。
6. **中文字型（規格補充 H）**，見下一節。
7. **選單 CyberInvasion → 2. 建立 M1 測試場景 Sandbox（T04–T09）**：測試靶、接觸傷害假人、測試砲台，按 Play 測 M1。
8. **選單 CyberInvasion → 3. 建立關卡 1（T10–T15）**：怪物、Boss、關卡 1「高架橋」、結算畫面，並在 Sandbox 放入 TC-HIT-02 測試怪。開啟 Level1 按 Play。
9. **選單 CyberInvasion → 4. 建立 M3 內容（T16–T21）**：技能資料、主選單與製作群、關卡選擇與技能樹、關卡 2「資料核心」、Boss 血條。之後從 **MainMenu** 場景按 Play。
10. 依 `docs/TESTS_M0_M1.md`、`docs/TESTS_M2.md`、`docs/TESTS_M3.md` 跑完驗收，再依「提交到 GitHub」一節提交。
11. **選單 CyberInvasion → 5. 建置 Windows v0.9**：輸出 `Builds/CyberInvasion_v0.9/`（需要 Windows Build Support 模組），見 `docs/TESTS_M3.md` §2。

### 中文字型

1. 到 https://fonts.google.com/noto/specimen/Noto+Sans+TC 下載，解壓縮後把 `static/NotoSansTC-Regular.ttf` 拖進 `Assets/_Project/Fonts`。
2. 在 Project 視窗對它按右鍵 → Create → TextMeshPro → Font Asset（Unity 6 是 Font Asset → SDF）。產生的字型資產預設就是 Dynamic，不用先烘焙字元。
3. Edit → Project Settings → TextMesh Pro → Settings，把它加到 **Fallback Font Assets**（也可以直接設成 Default Font Asset）。加到 Fallback 後，已經建好的 UI 也會顯示中文。

## 操作

| 按鍵 | 功能 |
|---|---|
| WASD | 八向移動 |
| 滑鼠 | 瞄準（準星） |
| 左鍵按住 | 射擊（每秒 4 發，可邊走邊射） |
| Space | 閃避（無敵 0.3 秒、冷卻 1.0 秒） |
| Q／E／R | 衝擊波／電磁護盾／過載（在技能樹用高能核心解鎖） |
| ESC | 暫停／繼續；選單中為返回 |

開發版除錯鍵（SDD §3.17，正式版不作用）：**F9** 觸發測試例外、**F2** 幀率 30→60→144→不限、**F10** 對玩家造成 999 傷害、**F3** 持有核心 +50、**F4** 所有技能可用（不改存檔）。同一方向按住 3 秒會自動回報位移（TC-MOV-01、02、03）。F1 效能監看於 T25 加入。左下除錯列另外顯示計時、受傷、核心、目前區域與波次、Boss 各部位 HP 與招式。

測 Boss 時，把 Level1 的 LevelManager → **Debug Start Sector** 改成 3，會直接從 Boss 區開始。

## 檔案與任務對照

```
Assets/_Project/
  Scripts/CyberInvasion.asmdef      執行期組件（參照 Unity.TextMeshPro、UnityEngine.UI）
  Scripts/Core/      IState、StateMachine（T03）　InputHandler（T03）　ErrorLogger（T03）
                     Bootstrap（T03）　DebugTools（T03 F9、T06 F2、T07 F10）
                     ObjectPool（T05）　PoolRegistry（T11 共用池）　GameStateManager（T08）
                     SceneLoader（T15）　GameLayers、UnityCompat
  Scripts/Combat/    IDamageable＋IDamageAbsorber、CombatSystem、Hitbox（T07）　Projectile（T05）　BurstEffect（T13）
  Scripts/Player/    PlayerController、PlayerStates（T04、T06、T07）　CameraFollow、Crosshair（T04）
  Scripts/Enemies/   EnemyBase、EnemyBehaviour（T10）　Behaviours/Chase（T10）、KeepDistance、RangedShoot（T11）
  Scripts/Boss/      BossController、BodyPart、BossAttackRunner＋BossAttackMath（T13）
  Scripts/Level/     LevelManager、Sector、Gate、SpawnPlanner（T12）　CorePickup（T10）　LevelResult（T14）
                     LevelProgression（T19 解鎖規則）
  Scripts/Systems/   RankSystem（T14）　ResourceSystem＋CoreWallet（T14）　SaveSystem（T16）
                     Save/MiniJson、SaveSerializer、SaveFileStore（T16）　SkillSystem、SkillRules（T17）
  Scripts/Skills/    PlayerSkillController、ShieldAbsorber、RingEffect、SkillCooldown＋ShieldMeter（T18）
  Scripts/Data/      PlayerStats（T04）　EnemyData（T10）　LevelData（T12）　LevelCatalog（T19）
                     BossAttackData、BossPhaseData、BodyPartData（T13）　SaveData（T14）
                     SkillNodeData、SkillDatabase（T17）　CreditsData（T19）
  Scripts/UI/        HUD（T09）　PauseMenu（T08）　ResultUI（T14）　BossHealthBar（T21）
                     MainMenuUI、CreditsUI、LevelSelectUI＋LevelCardView、SkillTreeUI＋SkillNodeView（T19）
  Scripts/Debug/     TrainingTarget、TestTurret（只在 Sandbox 使用）
  Editor/            ProjectSetup（選單 1）、TestSceneBuilder（選單 2）、Level1Builder（選單 3）
                     M3Builder（選單 4、工具/刪除存檔）、BuildTool（選單 5、6）、EditorKit
  Tests/EditMode/    M0–M1：StateMachine、ObjectPool、CombatSystem、GameLayers、ErrorLogger
                     M2：評級規則、核心帳本與存檔紀錄、生成候選點、Boss 招式
                     M3：存檔讀寫、技能規則、護盾與冷卻、關卡解鎖、製作群
docs/  ASSETS.md（素材授權）　TESTS_M0_M1.md、TESTS_M2.md、TESTS_M3.md（驗收步驟、建置與 STR 表）
```

給後續任務用的介面（也寫在 ROADMAP.md §3）：

- `CombatSystem.ApplyDamage(target, amount)` 回傳實際扣血；玩家實際扣血時觸發 `CombatSystem.PlayerDamaged(int)`，RankSystem 已訂閱。
- `PoolRegistry.FireProjectile(prefab, position, direction, speed, damage, lifetime, owner)`、`PoolRegistry.Get(prefab, out release)`：怪物彈幕、特效、拾取物共用池。
- `EnemyBase`（`Data`、`Hp`、`IsAlive`、`OnDied(EnemyBase)`、`SetDesiredVelocity`、`Kill()`）＋ `EnemyBehaviour`（覆寫 `TickBehaviour`）：T20 的新怪物組合現有行為或寫新行為。
- `BossController`（`Current`、`Hp`、`PartsBroken`、`TotalParts`、`Parts`、`OnPartBroken`、`OnDied`、`Activate()`）：T20 的 Boss 重用同一套元件，只換資料與招式資產；T21 的 Boss 血條讀這些成員。
- `LevelManager.Instance`（`Level`、`CurrentSector`、`LevelEnded`）、`LevelData`（`implemented`、`t1–t3`、`firstClearCores`）：T19 的關卡選擇讀 `Data/Levels/*.asset`。
- `RankSystem`、`ResourceSystem`（`EnergyCores`、`RunCores`、`AddRunCores`、`CommitRun`、`DiscardRun`、`Spend`、`GrantCores`）、`SaveSystem`（`Data`、`Load`、`Save`、`ResetSave`、`SaveFailed`、`Saved`；檔案在 persistentDataPath/save.json）、`SaveData`（`HasCleared`、`TryGetBestRank`、`RecordClear`）。T26 設定畫面改 `Data.settings` 後呼叫 `Save()`。
- `SkillSystem.Instance`（`Nodes`、`IsUnlocked(id)`、`GetLevel(id)`、`CheckUnlock(id)`、`TryUnlock(id, out reason)`、`SkillsChanged`）；P2 的技能等級／晶片沿用 `unlockedSkills` 的等級值與 `SkillNodeData.levelChipCosts`。
- `LevelCatalog.Load()`＋`LevelProgression`（`Playable`、`IsUnlocked`、`Next`）：第 3–5 關只要建 LevelData、加進 `Resources/LevelCatalog` 並勾 implemented。
- `SceneLoader.Load(name)`、`SceneLoader.ReloadCurrent()`：換場景一律用它（有載入畫面）。
- `PlayerController.Instance`：`Hp`、`MaxHp`、`IsAlive`、`IsInvincible`、`OnHpChanged`、`OnDied`、`DamageMultiplier`、`FireRateMultiplier`、`SetMaxHpBonus(int)`、`Heal(int)`。護盾（T18）實作 `IDamageAbsorber` 掛在玩家身上，再呼叫 `RefreshAbsorbers()`。
- `Projectile.Launch(position, direction, speed, damage, lifetime, owner, release)`：玩家與怪物彈幕共用，打到誰由子彈 prefab 的圖層決定。
- `Hitbox`：接觸傷害，怪物（T10）掛上並填 `contactDamage`。
- `HUD.Instance.SetCores(int)`、`SetSkillCooldown(slot, ratio)`、`SetSkillLabel(slot, text)`。
- 暫停選單三個按鈕（繼續、重新開始、返回關卡選擇）已完成；Victory、GameOver 時 `GameStateManager.SetState` 會把 timeScale 設為 0。
- `PlayerController.PickupRangeMultiplier`（T18 磁吸模組設 2）、`Teleport(Vector2)`。

## 提交到 GitHub

專案的 repo 是 **`u-Qing/MACI`**，issue 依週次分成 5 個：#1 W1–W4、#2 W5–W6、#3 W7–W9、#4 W10–W12、#5 W13–W17。實作期間（12/07 起）的 commit 都引用 **#5 MACI_Issue_W13~W17**。

1. 進度記在 Google 試算表「[賽博入侵 實作進度（T01–T30）](https://docs.google.com/spreadsheets/d/1Cqt-3pX9JU6g1PhXCJf1zGosk8fSWFWrq1iGyy4_ETg/edit)」：驗收通過一項，就把該列的「狀態」改成「完成」。每日排程讀這份表決定當天的內容，MACI 是不是 Private 都沒關係。
2. 第一次提交：

```bash
git clone https://github.com/u-Qing/MACI.git
# 把 Unity 專案（Assets、Packages、ProjectSettings、.gitignore 等）放進 MACI 資料夾：
# 放根目錄或子資料夾（例如 MACI/CyberInvasion）都可以，.gitignore 要和 Assets 在同一層
cd MACI
git add -A
git status        # 確認沒有 Library/、Temp/、Builds/ 被加入
git commit -m "feat(M0-M2): 專案設定、核心系統、玩家、暫停、HUD、怪物、關卡 1、Boss、評級、資源、結算、載入" \
  -m "T01–T15 驗收通過 (Refs #5)"
git push
```

- commit 一律寫 `Refs #5`，**不要寫 `Closes #5`**，否則整個 W13–W17 的 issue 會被關掉。12/31 最終繳交那個 commit 才寫 `Closes #5`。
- 單一任務的 commit 格式：`feat(FR-6.1): JSON 存檔 (T16, Refs #5)`；修缺陷：`fix(TC-SKL-01): 核心不足時不扣除 (T24, Refs #5)`。
- 缺陷可另開 issue 並加 `bug` 標籤，修好時用 `Closes #該缺陷編號`。

## 常見問題

- **Console 一直出現「舊版 Input Manager 未啟用」**：Edit → Project Settings → Player → Other Settings → Active Input Handling 改成 Both，重開 Unity。
- **畫面全黑、只看得到 UI**：場景少了 Global Light 2D。刪掉 Level1 裡的 Main Camera 後重跑選單 2，或手動加 Light 2D（Global）。
- **中文變方框**：還沒做「中文字型」一節。
- **在編輯器點其他視窗就暫停**：這是 FR-8.2 的失焦自動暫停。測試其他案例時若覺得干擾，可以開啟 `Resources/_Systems.prefab`，暫時取消 GameStateManager 的 Pause On Focus Lost，測 TC-PAU-02 前記得勾回來。
- **選單 1 在 Editor 組件編譯失敗**：專案不是 URP。請用 Universal 2D 範本建立專案。
- **想重建某個物件或 prefab**：刪掉它再執行選單 2 或 3；選單只補缺少的東西，不會覆蓋你改過的內容。關卡配置要重建，就刪掉 Level1 的 `Level1_Layout`。
- **想從頭測存檔**：選單 CyberInvasion → 工具 → 刪除存檔；工具 → 開啟存檔資料夾可以直接看 save.json。
- **技能按了沒反應**：還沒在技能樹解鎖（技能列顯示灰色「未解鎖」）。測試時可按 F3 補核心或 F4 暫時全開。
- **關卡選擇是空的**：還沒執行選單 4（它會建立 `Resources/LevelCatalog`）。
- **怪物或 Boss 的數值要調整**：改 `Data/Enemies`、`Data/Boss` 裡的資產；關卡波次在 `Data/Levels/Level1.asset`。
