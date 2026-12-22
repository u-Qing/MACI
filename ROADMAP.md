# 怪物討伐：賽博入侵 — 實作排程（GitHub 執行計畫）

第14組　羅雨涵（411580300）｜對應 PEP v2.0、SRS v5.8、SDD v2.10、STD v1.9、STR v0.6｜排程版本：2026-12-18（GitHub 改為 u-Qing/MACI；12-09 繳交日改為 12/31；初版 12-03）

## 12/22 更新（與下文不同時以本節為準）

- 進度記在 Google 試算表「賽博入侵 實作進度（T01–T30）」。
- 保留 T26：驗收 T01–T21 並標記 v0.9 後，套用 `cyber-invasion_M4-P3.zip`（取代舊的 M4、P2 兩包）。

| 日期 | 目標 |
|---|---|
| 12/22 | T01–T09 |
| 12/23 | 口頭報告日；有空做 T10–T12 |
| 12/24 | T13–T18 |
| 12/25 | T19–T21、建置並標記 v0.9 |
| 12/26 | T26 在新分支 `t26-m4p3` 套用 M4–P3，合併 12/21 的修改 |
| 12/27 | T26 驗收 P2、補跑 T22／T23、T24 |
| 12/28 | T25 效能量測、T27 回歸與 STR 定稿 |
| 12/29 | T28 文件同步、T29 v1.0 Release |
| 12/30 | T30 Demo 錄影、最終檢查 |
| 12/31 | 最終繳交（Closes #5） |

## 0. 前提與假設

- **週次：** 以輔大 115-1 開學日 2026-09-14 為 W1，12/03 是 W12。
- **繳交日：** 2026-12-09 由 1/10 提前為 **12/31**。MVP（全部 P1）在 **12/18** 完成，12/19–12/24 測試與修正，12/25–12/31 交付。
- **範圍：** 只保證 P1（關卡 1–2）。P2 只剩 12/24 一天可選（T26 只做一項，有落後就改成補進度），P3 不排。
- **工作量：** 每天約 2–3 小時。12/16（自主學習專題書面繳交）、12/23（口頭報告）為緩衝日，不排新功能；12/30 為最終檢查。
- **再落後時：** 先取消 T26（在 #5 清單勾選並註明「不做」），再用 12/30 補進度。
- **GitHub（12/18 起）：** repo 改為 **`u-Qing/MACI`**，issue 依週次：#1 W1–W4、#2 W5–W6、#3 W7–W9、#4 W10–W12、#5 W13–W17。實作期間（12/07 起）全部屬於 **#5**；T01–T30 是 #5 內文的待辦清單（`docs/MACI_Issue5_checklist.md`），每日排程依清單勾選判斷進度。原本的 `u-Qing/cyber-invasion` 與 `setup_github_plan.sh` 不再使用。
- **主線：** 以本排程與 §3 架構約定為準；12/03 的 P1 實作包（claude/P1實作說明.md）只作參考。
- **12/18 狀態：** 排程 12/13–12/17 每天都有執行，但一直讀不到舊的 `u-Qing/cyber-invasion`；12/18 改用 MACI。MACI 目前公開 API 讀不到（可能是 Private），排程要讀到 #5 的勾選，repo 需設為 Public。程式包已到 **M0–M3**（T01–T21，§7），全部尚未驗收、提交。接下來不再寫新功能，先套用程式包並依序驗收：T01–T15（關卡 1 全流程）→ T16–T21（存檔、技能、選單、關卡 2、Boss 血條）→ 建置 v0.9，M3 截止仍為 12/18。

## 1. 里程碑

| 里程碑 | 週次 | 截止 | 完成條件 |
|---|---|---|---|
| M0–M2 套用程式包 | W13 | 12/11（已延後） | MACI #5 貼上 T01–T30 清單；T01–T15 驗收通過並勾選；關卡 1 從進場、波次、Boss 到結算與重試全流程可玩 |
| M3 MVP 完成 | W14 | 12/18 | 關卡 1–2、技能樹、存檔、選單、Credits 完成；Windows Build v0.9（程式 12/13 ✔，待驗收） |
| M4 測試與修正 | W15 | 12/24 | STD 的 P1 案例跑完一輪並修正；效能與穩定性有紀錄；（可選）P2 一項 |
| M5 交付 | W15–W16 | 12/31 | 回歸測試、STR 定稿、文件同步、v1.0 Release、Demo |

## 2. 每日排程

所有任務都屬於 MACI #5（W13–W17），以 T 代碼記在 #5 的待辦清單。「補 X」指 §6 規格補充的條目。T01–T21 已包含在程式包（§7，標〔包〕），只剩驗收；12/12–12/18 的日期改作為驗收進度的目標。

| 日期 | 週 | T 代碼 | 任務 | 需求 | 驗收（STD） |
|---|---|---|---|---|---|
| 12/04–12/09 | W12–W13 | — | 規格補充 A–L、程式包 M0–M1（12/06）、M0–M2（12/07） | — | — |
| 12/10 四 | W13 | T01–T09 | A1 套用程式包：放進 MACI、#5 貼清單、Unity 設定、驗收 T01–T09 | NFR-7、§4.7、§4.5、FR-2、FR-8、§4.2 | TC-REP-01（部分）、LIC-01（清單）、STB-02、MOV、AIM、DOD、FSM、HIT-01、PAU、UI-01（HUD） |
| 12/11 五 | W13 | T10–T15 | A2 驗收 T10–T15：怪物、Sector／閘門、Boss、結算、關卡 1 全流程 | FR-4.1、4.2、4.7、4.8、FR-1、FR-5 | TC-HIT-02、LVL-01–04、BRK-01–04、06、07、RNK-01–06、RES-01–03、06、ENM-01 |
| 12/12 六 | W13 | T16 | 〔包〕SaveSystem JSON 讀寫、暫存檔取代、預設存檔、存檔時機 | FR-6.1、6.5 | TC-SAV-01 |
| 12/13 日 | W13 | T17 | 〔包〕SkillSystem、SkillNodeData、6 個 P1 技能資料；週回顧（程式包 M0–M3 交付） | FR-3.1、3.2 | TC-SKL-01、02 |
| 12/14 一 | W14 | T18 | 〔包〕Q/E/R 主動技能效果與被動加成 | FR-2.4、3.1 | TC-SKL-USE、TC-RNK-07、TC-HIT-03 |
| 12/15 二 | W14 | T19 | 〔包〕MainMenu、LevelSelect、技能樹畫面、關卡解鎖（補 K）、Credits 簡易版（補 J） | §4.6、FR-1.9、NFR-5 | TC-UI-02、04、TC-LVL-05 |
| 12/16 三 | W14 | — | 緩衝（自主學習專題書面繳交） | — | — |
| 12/17 四 | W14 | T20 | 〔包〕關卡 2：殭屍行程、中間人狙擊手、加密勒索母體（招式依補 E） | FR-1.1、4.1 | TC-ENM-01 |
| 12/18 五 | W14 | T21 | 〔包〕HUD v2（技能列、Boss 血條）＋ Windows Build v0.9（M3） | §4.2、NFR-7 | TC-UI-01、TC-REP-01 |
| 12/19 六 | W14 | T22 | STD P1 第一輪（上）：角色、狀態機、戰鬥、Boss | — | TC-MOV／AIM／DOD／FSM／HIT-01–03／BRK（含 07）／ENM |
| 12/20 日 | W14 | T23 | STD P1 第一輪（下）：關卡、評級、技能、存檔、暫停、介面；週回顧 | — | TC-LVL／RNK／SKL／RES（含 06）／SAV-01／PAU／UI-01、02、04 |
| 12/21 一 | W15 | T24 | 修正第一輪缺陷（Critical、Major 優先） | — | 失敗案例重測 |
| 12/22 二 | W15 | T25 | DebugTools 加 F1 效能監看；效能與穩定性量測 | NFR-1–4、6 | TC-PERF-01–03、TC-STB-01、TC-MOV-02 |
| 12/23 三 | W15 | — | 緩衝（自主學習專題口頭報告） | — | — |
| 12/24 四 | W15 | T26 | 可選：沒有落後才做 P2 一項（設定畫面優先）；有落後就補進度（M4） | FR-7、4.3、6.2–6.4、3.5 | 依所選項目 |
| 12/25 五 | W15 | T27 | 回歸測試與 STR 定稿 | STD §1.5 | P1 100%、P2 ≥ 90% |
| 12/26 六 | W15 | T28 | 文件同步：SRS／SDD／STD、README、素材清單 | NFR-5、7 | TC-LIC-01 |
| 12/27 日 | W15 | T29 | v1.0 Windows Build 與 GitHub Release；週回顧 | NFR-7 | TC-REP-01 |
| 12/28 一 | W16 | T30 | Demo 影片／簡報 | — | — |
| 12/29 二 | W16 | T30 | Demo 影片／簡報（續） | — | — |
| 12/30 三 | W16 | — | 緩衝：最終檢查 | — | — |
| 12/31 四 | W16 | — | 最終繳交 | — | — |

## 3. 程式架構約定

每天的程式碼都依這份約定撰寫，類別之間才接得起來。

**資料夾與組件**

```
Assets/_Project/
  Scripts/CyberInvasion.asmdef   執行期組件（參照 Unity.TextMeshPro、UnityEngine.UI），Scripts 底下的新檔自動屬於它
    Core/      IState、StateMachine、InputHandler、GameStateManager、ErrorLogger、ObjectPool、PoolRegistry、Bootstrap、DebugTools、GameLayers、UnityCompat、SceneLoader
    Player/    PlayerController、PlayerStates、CameraFollow、Crosshair
    Combat/    IDamageable＋IDamageAbsorber、CombatSystem、Projectile、Hitbox、BurstEffect
    Enemies/   EnemyBase、EnemyBehaviour、Behaviours/（Chase、KeepDistance、RangedShoot）
    Boss/      BossController、BodyPart、BossAttackRunner＋BossAttackMath
    Level/     LevelManager、Sector、Gate、SpawnPlanner、CorePickup、LevelResult、LevelProgression
    Systems/   RankSystem、ResourceSystem＋CoreWallet、SaveSystem、SkillSystem＋SkillRules、（AudioManager）
      Save/    MiniJson、SaveSerializer、SaveFileStore（不需要 Newtonsoft）
    Skills/    PlayerSkillController、ShieldAbsorber、RingEffect、SkillCooldown＋ShieldMeter
    UI/        HUD、PauseMenu、ResultUI、BossHealthBar、MainMenuUI、CreditsUI、LevelSelectUI＋LevelCardView、SkillTreeUI＋SkillNodeView
    Data/      PlayerStats、EnemyData、BossAttackData、BossPhaseData、BodyPartData、LevelData、LevelCatalog、SaveData、SkillNodeData、SkillDatabase、CreditsData（ScriptableObject 一個類別一個檔案）
    Debug/     TrainingTarget、TestTurret（只在 Sandbox 測試場景使用）
  Editor/      CyberInvasion.EditorTools.asmdef：ProjectSetup（選單 1）、TestSceneBuilder（選單 2，Sandbox）、Level1Builder（選單 3）、M3Builder（選單 4、工具/刪除存檔）、BuildTool（選單 5 v0.9、6 v1.0）
  Tests/EditMode/  CyberInvasion.Tests.asmdef（參照 CyberInvasion）
  Data/（Enemies、Boss、Levels、Skills）  Prefabs/  Scenes/（MainMenu、LevelSelect、Level1、Level2、Sandbox）  Art/  Audio/  Fonts/  Settings/
  Resources/_Systems.prefab、SkillDatabase.asset、LevelCatalog.asset
```

**規則**

- 全部類別使用 `namespace CyberInvasion`。
- 輸入使用舊版 Input Manager（Active Input Handling = Both）。
- 跨場景系統（InputHandler、GameStateManager、DebugTools、SaveSystem、ResourceSystem、SkillSystem、RankSystem、SceneLoader，之後的 AudioManager）掛在 `Resources/_Systems.prefab`，由 `Bootstrap` 在 BeforeSceneLoad 生成並 `DontDestroyOnLoad`，各自提供 `Instance`。新系統加到 prefab 上，並在 Bootstrap 的 EnsureComponent 清單補一行（舊 prefab 少元件時自動補上）。
- 位移、冷卻、計時一律用 `Time.deltaTime`；暫停選單用 Unscaled Time。
- 數值全部從 ScriptableObject 讀取，預設值依 SRS §3；SO 執行期不寫回（技能解鎖狀態存在 SaveData）。
- 訂閱靜態事件（例如 `CombatSystem.PlayerDamaged`）的元件要在 OnEnable 訂閱、OnDisable 取消。
- 尚未實作的系統用 null 檢查呼叫，不先寫假類別。
- 修改既有檔案時，先讀 GitHub 上的目前版本再改。

**核心介面**

```csharp
public interface IState { void Enter(); void Tick(float deltaTime); void Exit(); }

public class StateMachine {
    public IState Current { get; }  public IState Previous { get; }
    public event Action<IState, IState> StateChanged;
    public void ChangeState(IState next);   // 先 Exit 舊狀態再 Enter 新狀態；Enter 中再切換會排隊
    public void Tick(float deltaTime);
}

public interface IDamageable { bool IsAlive { get; } int TakeDamage(int amount); }  // 回傳實際扣血
public interface IDamageAbsorber { int Absorb(int amount); }                         // 回傳吸收後剩餘
// 可受傷的角色另提供：event Action<int,int> OnHpChanged（目前, 最大）；event Action OnDied
// BossController 另提供：event Action<BodyPart> OnPartBroken
```

**主要類別的公開成員**

| 類別（任務） | 公開成員 |
|---|---|
| InputHandler（T03 ✔） | `Instance`、`Vector2 Move`、`Vector2 AimWorld`、`bool FireHeld`、`bool DodgePressed`、`bool SkillQ／SkillE／SkillR`、`bool PausePressed`、`bool InputEnabled` |
| DebugTools（T03 ✔） | `Instance`、`Enabled`、`Show(string)`；F9 例外、F2 幀率、F10 999 傷害、F3 核心 +50、F4 所有技能可用、方向移動量測；F1 效能監看於 T25 加入 |
| ErrorLogger（T03 ✔） | `Initialize()`、`LogPath`、`Write(path, type, message, stack)`、`RotateIfNeeded(path, maxBytes)` |
| ObjectPool&lt;T&gt;（T05 ✔） | `ObjectPool(T prefab, int prewarm = 50, Transform parent = null)`、`T Get()`、`void Release(T item)`、`CountAll`、`CountInactive` |
| Projectile（T05 ✔） | `Launch(Vector2 position, Vector2 direction, float speed, int damage, float lifetime, Transform owner, Action<Projectile> release)`、`Despawn()`；命中對象由子彈 prefab 的圖層決定（PlayerBullet／EnemyBullet） |
| CombatSystem（T07 ✔） | `static int ApplyDamage(IDamageable target, int amount)`：回傳實際扣血；`static event Action<int> PlayerDamaged`（玩家實際扣血時，護盾吸收不算）；`static event Action<IDamageable,int> DamageApplied` |
| Hitbox（T07 ✔） | 接觸傷害：`Damage`、`TargetLayers`（預設 Player） |
| PlayerController（T04–T07 ✔） | `Instance`、`Stats`、`BodyRenderer`、`Hp`、`MaxHp`、`MaxHpBonus`、`IsAlive`、`IsInvincible`、`IsDodgeInvincible`、`IsHitInvincible`、`DodgeReady`、`AimDirection`、`StateName`、`OnHpChanged`、`OnDied`、`DamageMultiplier`、`FireRateMultiplier`、`PickupRangeMultiplier`、`SetMaxHpBonus(int)`、`Heal(int)`、`Teleport(Vector2)`、`RefreshAbsorbers()` |
| GameStateManager（T08 ✔） | `Instance`、`enum GameState { MainMenu, LevelSelect, SkillTree, Gameplay, Pause, GameOver, Victory, Settings, Credits }`、`State`、`IsPaused`、`event Action<GameState> OnStateChanged`、`SetState()`（Pause／GameOver／Victory 時 timeScale 0，只有 Gameplay 開放輸入）、`Pause()`、`Resume()`、`StateForScene(name)` |
| HUD（T09 ✔） | `Instance`、`Bind(PlayerController)`、`SetCores(int)`、`SetCores(held, run)`、`SetSkillCooldown(int slot, float ratio)`、`SetSkillLabel(int slot, string)` |
| PauseMenu（T08 ✔） | 繼續、重新開始（重載目前場景）、返回關卡選擇（載入 LevelSelect） |
| PoolRegistry（T11 ✔） | `Prewarm(prefab, count)`、`Get(prefab, out release, prewarm)`、`FireProjectile(prefab, position, direction, speed, damage, lifetime, owner)`；換場景自動清空 |
| EnemyBase（T10 ✔） | `Data`、`Hp`、`MaxHp`、`IsAlive`、`IsActive`、`StateName`、`Position`、`Target`、`OnHpChanged`、`OnDied(EnemyBase)`、`SetDesiredVelocity(Vector2)`、`Kill()`；狀態 Spawn／Active／Hurt／Die，硬直冷卻 1.0 秒 |
| EnemyBehaviour（T10 ✔） | 抽象元件：`Owner`、`Data`、`TickBehaviour(float)`、`TryGetToTarget(out Vector2)`；現有 Chase、KeepDistance、RangedShoot（`BulletPrefab`） |
| BossController（T13 ✔） | `Current`、`Data`、`Hp`、`MaxHp`、`IsAlive`、`IsActivated`、`StateName`、`PartsBroken`、`TotalParts`、`Parts`、`PhaseIndex`、`CurrentAttackId`、`IsAttackBlocked(id)`、`Activate()`、`OnHpChanged`、`OnDied`、`OnPartBroken(BodyPart)`；狀態 Dormant／Active／Stagger／Dead |
| BodyPart（T13 ✔） | `Data`、`Boss`、`Hp`、`MaxHp`、`IsBroken`、`BlockedAttack`、`OnHpChanged`；命中時部位與總 HP 同扣 |
| Sector、Gate、LevelManager（T12–T15 ✔） | Sector：`Index`、`State`、`Type`、`CurrentWave`、`WaveCount`、`AliveCount`、`Activated`、`Cleared`、`Activate()`、`ForceClear()`；Gate：`Open()`、`Close()`、`SetOpen(bool)`；LevelManager：`Instance`、`Level`、`Boss`、`CurrentSector`、`Ended`、`LastResult`、`LevelEnded(LevelResult)` |
| RankSystem（T14 ✔） | `Instance`、`enum Rank { C, B, A, S }`（值 0–3）、`IsRunning`、`ElapsedSeconds`、`DamageTaken`、`PartsBroken`、`StartTimer()`、`StopTimer()`、`RecordPlayerDamage(int)`（已訂閱 CombatSystem.PlayerDamaged）、`RecordPartBroken()`、`Rank Evaluate(LevelData, int maxHp, int totalParts)`、`static Calculate(...)` |
| ResourceSystem（T14 ✔） | `Instance`、`EnergyCores`、`RunCores`、`CoresChanged(held, run)`、`AddRunCores(int)`、`int CommitRun(LevelData, bool firstClear)`、`DiscardRun()`（換場景自動丟棄）、`bool Spend(int)`、`GrantCores(int)`（除錯）；持有數存在 SaveData.playerData.energyCores |
| SaveSystem（T16 ✔） | `Instance`、`SaveData Data`、`Directory`、`SavePath`、`LastReadResult`、`LastSaveSucceeded`、`Load()`、`Save()`、`ResetSave()`、`event SaveFailed(string)`、`event Saved`；存檔時機：結算、技能解鎖、（設定，T26）、離開遊戲。寫 save.tmp 再取代 save.json；損壞時另存 save_corrupt.json 並用預設資料 |
| SaveData（T14 ✔） | `HasCleared(id)`、`TryGetBestRank(id, out Rank)`、`RecordClear(id, rank, seconds)`、`progress.levelsCleared`、`playerData.{energyCores, cyberChips, unlockedSkills, bestRank, bestTimeSec}`、`settings.{masterVolume, bloomEnabled}`；JSON 由 `SaveSerializer.ToJson／FromJson` |
| SceneLoader（T15 ✔） | `Instance`、`IsLoading`、`static Load(name)`、`static ReloadCurrent()`；有載入畫面 |
| ResultUI（T14 ✔） | 訂閱 LevelManager.LevelEnded；重試、返回關卡選擇 |
| SkillSystem（T17 ✔） | `Instance`、`Nodes`、`GetNode(id)`、`GetState(id)`、`bool IsUnlocked(id)`、`int GetLevel(id)`、`UnlockCheck CheckUnlock(id)`、`bool TryUnlock(id[, out UnlockCheck])`、`Reload()`、`event SkillsChanged`；技能清單 `Resources/SkillDatabase`；`SkillRules.CanUnlock(node, isUnlocked, cores)` |
| PlayerSkillController（T18 ✔） | 掛在 Player：`TryCast(slot)`、`ApplyPassives()`、`CooldownRemaining(slot)`、`OverloadActive`、`DebugUnlockAll`；ShieldAbsorber（`Activate(amount, duration)`、`Active`、`Remaining`） |
| LevelProgression、LevelCatalog（T19 ✔） | `LevelCatalog.Load()`（Resources）；`LevelProgression.Playable(all)`、`IsUnlocked(all, level, hasCleared／SaveData)`、`Next(all, level)` |
| 選單 UI（T19 ✔） | MainMenuUI（開始、製作群、離開）、CreditsUI（`Open`、`Close`，讀 CreditsData）、LevelSelectUI（`Refresh`、`Play(level)`）、SkillTreeUI（`Open`、`Close`、`Unlock(node)`） |
| BossHealthBar（T21 ✔） | 在 UI_Gameplay／HUD 底下；輪詢 `BossController.Current`，顯示名稱、總 HP（殘影）、部位破壞數、硬直 |

**Physics2D 圖層**（選單 1 自動設定）

| 圖層 | 編號 | 會碰撞 |
|---|---|---|
| Player | 6 | Enemy、EnemyBullet、Environment、Pickup、Trigger |
| Enemy | 7 | Player、PlayerBullet、Environment、Enemy |
| PlayerBullet | 8 | Enemy、Environment |
| EnemyBullet | 9 | Player、Environment |
| Environment | 10 | Player、Enemy、PlayerBullet、EnemyBullet |
| Pickup | 11 | Player |
| Trigger | 12 | Player（Sector 觸發區） |

子彈彼此不碰撞；怪物不被自己的彈幕阻擋；觸發區不影響子彈與怪物（SRS §4.7）。

## 4. 工作流程

- **一個 T 代碼一組 commit。** commit 訊息標出需求編號、T 代碼並引用 #5，例如：`feat(FR-6.1): JSON 存檔 (T16, Refs #5)`；推上去後在 #5 的清單勾選該項。**不要寫 `Closes #5`**，只有 12/31 最終繳交的 commit 才關閉 #5。
- **完成定義：** 程式可編譯、Play Mode 無紅字、該任務列出的 STD 案例手動跑過一次、commit 已推上 MACI、#5 清單已勾選。
- **每週日（12/13、12/20、12/27）：** 對照里程碑檢查進度；落後兩個以上任務時，用下一個緩衝日補，仍不夠就取消 12/24 的 T26。
- **測試紀錄：** STD 案例結果寫進 STR（軟體測試報告），缺陷另開 issue 並加 `bug` 標籤，修好時 `Closes #該缺陷`。

## 5. Claude 每日排程

每天 07:49（台北時間）會收到當天的實作包或驗收指引。12/31 後排程會自動停用。它會讀取 MACI 的 issue：

- 用未登入的公開 GitHub API 讀 `u-Qing/MACI` 的 #5 內文，依 T01–T30 清單的勾選判斷進度；repo 必須是 **Public**。讀不到（Private 或其他錯誤）時改依日期表，並在開頭列出 A1（T01–T09）／A2（T10–T15）／M3（T16–T21）三段，讓使用者自己從未完成的段落接續；不重給 T01–T21 的程式。
- #5 還沒貼清單時，提醒貼上 `docs/MACI_Issue5_checklist.md`，當天依日期表。
- 最早未勾選的是 T01–T21：只給該任務的驗收與除錯指引（程式已在 M0–M3 程式包）。
- 日期表上當天的任務已勾選（超前）：改給編號最小的未勾選任務。
- 落後兩個以上任務時，先給最早未完成的那個。
- 緩衝日有落後就補進度，沒有落後只給 30–60 分鐘的小任務（補單元測試或整理）；12/30 給最終檢查清單；12/31 提醒最終 commit 寫 `Closes #5`。
- 12/24 沒有落後才做 T26；12/25 起 T26 仍未勾選時提醒勾選並註明「不做」。
- 修改既有檔案前，先從 GitHub 讀取目前版本（Private 時改請使用者貼上檔案內容）。

## 6. 規格補充（2026-12-06 定案）

實作前缺漏檢查的結論，已寫進 SRS v5.2、SDD v2.2、STD v1.2，每日排程也已同步。

| 補充 | 內容 | 規格位置 | 任務 | 驗收 |
|---|---|---|---|---|
| A 圖層 | 新增 Trigger(12)；Environment 改為明確列出；觸發區只偵測玩家 | SDD §3.2、§3.5；SRS §4.7 | T02（選單 1 已設定） | — |
| B 除錯鍵 | F9 例外、F2 幀率 30／60／144／不限、F10 999 傷害、F1 效能與輸入延遲記錄到 perf_log.csv | SDD §3.17 | T03、T06、T07、T25 | STB-02、MOV-02、FSM-02、PERF-01、03 |
| C 瞄準 | 攝影機 `[DefaultExecutionOrder(-100)]` 在 Update 移動，瞄準在其後計算；靜止與移動中都測 | SDD §3.2 | T04 | AIM-01 |
| D 受擊無敵 | 傷害全被護盾吸收也進入 0.5 秒無敵；護盾吸收不算評級受傷 | SRS §4.5；SDD §3.2 | T07、T18 | HIT-03、RNK-07 |
| E Boss 招式 | 3 招（瞄準連射不可封鎖；扇形由部位 1、環狀由部位 2 封鎖），蓄力 0.4–0.6 秒、間隔 1.8 秒；關卡 2 子彈數增加 | SRS FR-4.2；SDD §3.3 | T13、T20 | BRK-07 |
| F 生成防重疊 | OverlapCircle 之外再比對本波已決定的位置 | SDD §3.5 | T12 | LVL-03 |
| G 通關與暫停 | 結算前自動收取場上核心；Victory／GameOver 時 timeScale 0；暫停選單三按鈕 | SRS FR-3.4；SDD §3.11、§3.16 | T08（按鈕 ✔）、T14 | RES-06 |
| H 中文字型 | Noto Sans TC（SIL OFL 1.1）做 Dynamic TMP Font Asset 並列入 Credits | SDD §3.13 | T09、T19 | — |
| I 存檔骨架 | T14 先建 SaveData＋SaveSystem 骨架，T16 補 JSON 讀寫（✔） | — | T14、T16 | SAV-01 |
| J Credits | 簡易版改為 P1（NFR-5 驗收需要）；設定畫面仍為 P2 | SRS §4.6；SDD §3.13 | T19 | UI-04、LIC-01 |
| K 第五關解鎖 | 只做 P1 時遊戲中驗證關卡 1→2，第五關解鎖以單元測試驗證 | STD TC-LVL-05 | T19 | LVL-05 |
| L 核心掉落 | P1 只測普通怪與 Boss 的核心數 | STD TC-RES-01 | T14 | RES-01 |

## 7. 程式包

最新為 **`cyber-invasion_M0-M3.zip`（2026-12-18 版，T01–T21；12/18 只改 GitHub 說明與新增 `docs/MACI_Issue5_checklist.md`）**：解壓到 Unity 專案根目錄，依 README 的 11 個步驟操作。各選單都只補缺少的東西，不覆蓋；想重建就刪掉再執行。

- **選單 1 專案設定**：資料夾、Force Text、1920×1080、Active Input Handling = Both、圖層 6–12、碰撞矩陣、Sorting Layers、五個場景（MainMenu、LevelSelect、Level1、Level2、Sandbox；攝影機、Global Light 2D，關卡加 Bloom＋Vignette）、Build Settings、`_Systems.prefab`（輸入、狀態、除錯、存檔、資源、技能、評級、場景載入）。
- **選單 2 Sandbox**：PlayerStats、Player／子彈／UI prefab，場地、測試靶、接觸傷害假人、測試砲台、準星、EventSystem。
- **選單 3 關卡 1**：特洛伊木馬（HP 30／接觸 8）、阻斷封包獸（HP 20／彈幕 5）、神經元核心（HP 1500，兩部位各 200）、測試怪 HP 150；Level1 四個區域（遭遇戰 6 → 封鎖戰 7＋8 → 遭遇戰 8 → Boss）、閘門、觸發區、生成點、LevelManager、結算畫面。
- **選單 4 M3 內容**：6 個技能資產＋`Resources/SkillDatabase`（Q 衝擊波 半徑 3／30 傷害／冷卻 5／10 核心、E 電磁護盾 吸收 30／3 秒／冷卻 8／15、R 過載 攻速 ×1.5／5 秒／冷卻 15／20、裝甲強化 HP+20／10、能量加速 攻擊 +20%／15、磁吸模組 拾取 ×2／10）；Player 加技能元件與護盾光圈；UI_Gameplay 加 Boss 血條；`Resources/LevelCatalog`；Credits 資產；MainMenu（開始、製作群、離開）、LevelSelect（關卡卡片、技能樹）；關卡 2「資料核心」（數值依 SRS §3 參數表）：殭屍行程（HP 30／接觸 8）、中間人狙擊手（HP 20／彈幕 5，子彈速度 13、射程 15、保持 8–12 距離）、加密勒索母體（HP 1500，左右加密鎖各 200；連射 5、扇形 6、環狀 16，傷害 16–18；核心 20），四個區域（遭遇戰 6 → 封鎖戰 7＋7＋9 → 遭遇戰 8 → Boss），伺服器機櫃掩體，T 240／360／520，首次通關 10 核心。Credits 逐項列出素材名稱、作者、來源、授權（TC-UI-04）。另有「工具／刪除存檔」「工具／開啟存檔資料夾」。
- **12/17 修正**（與 STD v1.2、SRS §3 比對後）：關卡 2 數值改回 SRS §3；Credits 補作者與來源；所有 Canvas 改以高度縮放（21:9 不裁切，選單 4 會修正已建的 UI prefab）；TESTS_M3 補 TC-HIT-03、TC-RNK-07、TC-LIC-01、TC-REP-01。
- **選單 5 建置 v0.9**（Development）、**選單 6 建置 v1.0**（T29）：Windows x64，輸出 `Builds/CyberInvasion_v0.9/`，排除 Sandbox。
- **驗收**：`docs/TESTS_M0_M1.md`、`docs/TESTS_M2.md`、`docs/TESTS_M3.md`，EditMode 單元測試共 62 個（M3 新增 23 個）。
- **後續任務注意**：T22–T23 依 TESTS 文件跑 STD 第一輪並記錄 STR；T25 在 DebugTools 加 F1（perf_log.csv）；T26 設定畫面改 `SaveSystem.Data.settings` 後呼叫 `Save()`、GameState.Settings；P2 的技能等級用 `unlockedSkills` 的等級值與 `SkillNodeData.levelChipCosts`，備份與版本升級在 `SaveFileStore`；第 3–5 關只要新增 LevelData 並加進 LevelCatalog。程式包尚未在 Unity 中編譯驗證，第一次開啟若有編譯錯誤，貼 Console 訊息給 Claude 修正。
