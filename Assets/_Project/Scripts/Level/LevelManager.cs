using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡流程（SDD §3.5、§3.16）。每個關卡場景放一個。
    /// - 開始：丟棄上一次的拾取緩衝、開始計時（玩家可操作時）、預先建立彈幕與特效的物件池。
    /// - 玩家死亡：失敗、無評級、緩衝丟棄，defeatDelay 秒後 GameOver（FR-1.7、1.10）。
    /// - Boss 死亡：清掉剩下的怪物與彈幕、玩家不再受傷 → 收取場上核心 → 停止計時與評級 → 判斷首次通關
    ///   → 合併資源 → 更新最佳紀錄 → 存檔 → 擊敗演出 victoryDelay 秒（FR-9.4）→ Victory。
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class LevelManager : MonoBehaviour
    {
        [SerializeField] private LevelData level;
        [SerializeField] private BossController boss;
        [Tooltip("Boss 死亡到結算畫面之間的秒數（實際時間）。結果在演出前就已計算並存檔。")]
        [SerializeField, Min(0f)] private float victoryDelay = 1.8f;
        [Tooltip("玩家死亡到失敗畫面之間的秒數（實際時間），讓玩家看到自己是怎麼倒下的。")]
        [SerializeField, Min(0f)] private float defeatDelay = 0.9f;
        [Header("除錯")]
        [Tooltip("從第幾個 Sector 開始（0 = 正常開始）。前面的 Sector 視為已清除，玩家移到該 Sector 的入口。")]
        [SerializeField, Min(0)] private int debugStartSector;

        private const int FinalLevel = 5;

        // 各關上一場抽到的守關者；重試與重玩都會重新載入場景，所以要用靜態欄位記住。每關的抽選池不同，要分開記
        private static readonly Dictionary<string, int[]> LastGuardians = new Dictionary<string, int[]>();

        private readonly List<BossController> _guardianPool = new List<BossController>();
        private int[] _guardianBySector = new int[0];
        private Sector[] _sectors = new Sector[0];
        private PlayerController _player;
        private Action<Sector> _onSectorActivated;
        private PlannedWave[][] _plan;
        private Vector2 _bossSpot;

        public static LevelManager Instance { get; private set; }

        public LevelData Level
        {
            get { return level; }
        }

        public BossController Boss
        {
            get { return boss; }
        }

        public Sector CurrentSector { get; private set; }

        /// <summary>這一關的所有區域，依順序排列（小地圖用）。</summary>
        public IReadOnlyList<Sector> Sectors
        {
            get { return _sectors; }
        }

        public bool Ended { get; private set; }

        public LevelResult LastResult { get; private set; }

        /// <summary>關卡結束（勝利或失敗）時觸發，ResultUI 訂閱。</summary>
        public event Action<LevelResult> LevelEnded;

        private void Awake()
        {
            Instance = this;
            if (level == null)
            {
                Debug.LogWarning("LevelManager 沒有指定 LevelData。");
            }

            string id = level != null ? level.levelId : string.Empty;
            ArenaMode.Begin(id);
            if (ArenaMode.Active)
            {
                DailyChallenge.Cancel();
                RemoveBoss();
            }

            DailyChallenge.Begin(id);
            DailyPlan daily = DailyChallenge.Current;
            SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            EasyMode.Begin(data, daily == null && !ArenaMode.Active);
            bool plain = ArenaMode.Active || EasyMode.Active; // 沒有威脅等級與規則
            ThreatLevel.Begin(id, daily != null ? daily.Threat : plain ? 0 : (int?)null);
            RunRules.Begin(id, daily != null ? daily.Rules : plain ? RunRule.None : (RunRule?)null);
            CombatSystem.LastHit = default(DamageSource);

            _sectors = FindObjectsByType<Sector>(FindObjectsSortMode.None);
            Array.Sort(_sectors, (a, b) => a.Index.CompareTo(b.Index));
            _onSectorActivated = sector => CurrentSector = sector;
            foreach (Sector sector in _sectors)
            {
                sector.Activated += _onSectorActivated;
            }

            CoverShuffle.Apply(level, data, _sectors);
            _plan = WaveShuffle.Create(level, data, daily != null ? daily.Date : (int?)null);
            if (!ArenaMode.Active)
            {
                DrawGuardians();
            }
        }

        private void Start()
        {
            _player = PlayerController.Instance;
            if (_player != null)
            {
                _player.OnDied += HandlePlayerDied;
            }

            if (boss != null)
            {
                boss.OnDied += HandleBossDied;
                boss.OnPartBroken += HandlePartBroken;
            }

            PrewarmPools();
            if (ArenaMode.Active)
            {
                StartArena();
            }
            else
            {
                ApplyDebugStart();
            }

            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.DiscardRun();
            }

            if (RankSystem.Instance != null)
            {
                RankSystem.Instance.StartTimer();
            }
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.OnDied -= HandlePlayerDied;
            }

            if (boss != null)
            {
                boss.OnDied -= HandleBossDied;
                boss.OnPartBroken -= HandlePartBroken;
            }

            foreach (Sector sector in _sectors)
            {
                if (sector != null)
                {
                    sector.Activated -= _onSectorActivated;
                }
            }

            if (Instance == this)
            {
                Instance = null;
                ThreatLevel.End();
                RunRules.End();
                EasyMode.End();
                DailyChallenge.End();
                ArenaMode.End();
            }
        }

        // ---------------- 競技場（FR-10.14、10.15）----------------

        /// <summary>場景裡的 Boss 不上場，只留下牠的位置；這時牠的 Awake 還沒執行。</summary>
        private void RemoveBoss()
        {
            if (boss != null)
            {
                _bossSpot = boss.transform.position;
                boss.gameObject.SetActive(false);
                Destroy(boss.gameObject);
                boss = null;
            }
        }

        /// <summary>前面的區域視為已清除，玩家直接進入 Boss 區。</summary>
        private void StartArena()
        {
            Sector area = _sectors[_sectors.Length - 1];
            foreach (Sector sector in _sectors)
            {
                if (sector != area)
                {
                    sector.ForceClear();
                }
            }

            area.BeginArena(); // 最後才關門：前一區會先把共用的閘門打開
            CurrentSector = area;
            MovePlayerTo(area);
            gameObject.AddComponent<ArenaDirector>().Begin(area, _bossSpot);
        }

        /// <summary>Boss 連戰打完；時間與晶片已由 ArenaDirector 記錄。</summary>
        public void FinishArena()
        {
            if (Ended)
            {
                return;
            }

            Ended = true;
            if (_player != null)
            {
                _player.Invulnerable = true;
            }

            ClearHostiles();
            RankSystem rank = RankSystem.Instance;
            if (rank != null)
            {
                rank.StopTimer();
            }

            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.DiscardRun();
            }

            LastResult = new LevelResult
            {
                Victory = true,
                LevelId = level != null ? level.levelId : string.Empty,
                LevelName = level != null ? level.displayName : string.Empty,
                Seconds = rank != null ? rank.ElapsedSeconds : 0f,
                DamageTaken = rank != null ? rank.DamageTaken : 0,
                MaxHp = _player != null ? _player.MaxHp : 0,
                Tally = CurrentTally
            };
            ArenaDirector.Instance.Fill(LastResult);
            StartCoroutine(FinishVictory());
        }

        /// <summary>每次進場重新抽守關者，分配給各區（第五關 FR-1.3、TC-LVL-10；第 3、4 關 FR-10.8）。</summary>
        private void DrawGuardians()
        {
            if (level == null || level.guardianPool == null || (!IsFinal && !(Extras.MidGuardians && Extras.Active)))
            {
                return;
            }

            foreach (BossController prefab in level.guardianPool)
            {
                if (prefab != null)
                {
                    _guardianPool.Add(prefab);
                }
            }

            int count = GuardianRules.CountGuarded(level.sectors);
            if (count == 0 || _guardianPool.Count == 0)
            {
                return;
            }

            int[] drawn;
            if (DailyChallenge.Active)
            {
                drawn = GuardianRules.Draw(_guardianPool.Count, count, null, DailyChallenge.Random(1)); // 同一天每次都一樣
            }
            else
            {
                int[] previous;
                LastGuardians.TryGetValue(level.levelId, out previous);
                drawn = GuardianRules.Draw(_guardianPool.Count, count, previous, max => UnityEngine.Random.Range(0, max));
                LastGuardians[level.levelId] = drawn;
            }

            _guardianBySector = GuardianRules.Assign(level.sectors, drawn);

            var names = new List<string>();
            foreach (int index in drawn)
            {
                names.Add(_guardianPool[index].Data != null ? _guardianPool[index].Data.displayName : _guardianPool[index].name);
            }

            Debug.Log("[Level] 本場守關者：" + string.Join(" → ", names.ToArray()));
        }

        private bool IsFinal
        {
            get { return level != null && level.levelNumber >= FinalLevel; }
        }

        /// <summary>擊敗守關者時直接回血（第五關）。第 3、4 關改為照常掉修復包，兩者不會同時給。</summary>
        public bool GuardianHeals
        {
            get { return IsFinal; }
        }

        /// <summary>這一場某一波的內容；照 LevelData 出怪時回傳 null。</summary>
        public PlannedWave WaveFor(int sectorIndex, int waveIndex)
        {
            if (_plan == null || sectorIndex < 0 || sectorIndex >= _plan.Length || waveIndex < 0 || waveIndex >= _plan[sectorIndex].Length)
            {
                return null;
            }

            return _plan[sectorIndex][waveIndex];
        }

        /// <summary>岔路開門時加入：玩家走進去之後，CurrentSector 就是岔路。它不在 Sectors 清單裡。</summary>
        public void Track(Sector route)
        {
            route.Activated += _onSectorActivated;
        }

        /// <summary>這一區的守關者 prefab；沒有時回傳 null。</summary>
        public BossController GuardianFor(int sectorIndex)
        {
            if (sectorIndex < 0 || sectorIndex >= _guardianBySector.Length || _guardianBySector[sectorIndex] < 0)
            {
                return null;
            }

            return _guardianPool[_guardianBySector[sectorIndex]];
        }

        /// <summary>守關者登場：破壞牠的部位一樣得到晶片，但不計入評級。</summary>
        public void RegisterGuardian(BossController guardian)
        {
            guardian.OnPartBroken += HandlePartBroken;
        }

        /// <summary>破壞部位：每個 1 晶片，先進本次緩衝（FR-3.5、TC-RES-05）。</summary>
        private static void HandlePartBroken(BodyPart part)
        {
            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.AddRunChips(1);
            }
        }

        private void HandlePlayerDied()
        {
            if (Ended)
            {
                return;
            }

            Ended = true;
            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.DiscardRun();
            }

            Debug.Log("[Level] 失敗：玩家 HP 歸零，無評級，本次拾取的資源不保留");
            StartCoroutine(FinishDefeat());
        }

        /// <summary>
        /// 下一個影格才停止計時：致命的那一擊要等 CombatSystem 通知 RankSystem 之後，才會算進傷害（TC-EXP-17）。
        /// </summary>
        private IEnumerator FinishDefeat()
        {
            RankSystem rank = RankSystem.Instance;
            yield return null;
            if (rank != null)
            {
                rank.StopTimer();
            }

            yield return WaitInGameplay(defeatDelay);

            LastResult = new LevelResult
            {
                Victory = false,
                LevelId = level != null ? level.levelId : string.Empty,
                LevelName = level != null ? level.displayName : string.Empty,
                Seconds = rank != null ? rank.ElapsedSeconds : 0f,
                DamageTaken = rank != null ? rank.DamageTaken : 0,
                MaxHp = _player != null ? _player.MaxHp : 0,
                PartsBroken = boss != null ? boss.PartsBroken : 0,
                TotalParts = boss != null ? boss.TotalParts : 0,
                Easy = EasyMode.Active,
                KilledBy = CombatSystem.LastHit,
                Tally = CurrentTally
            };
            if (ArenaDirector.Instance != null)
            {
                ArenaDirector.Instance.Fill(LastResult);
            }

            Finish(GameState.GameOver);
        }

        private static RunTally CurrentTally
        {
            get { return RunStats.Instance != null ? RunStats.Instance.Tally : null; }
        }

        private void HandleBossDied()
        {
            if (Ended)
            {
                return;
            }

            Ended = true;
            if (_player != null)
            {
                _player.Invulnerable = true; // 勝負已定，擊敗演出期間不會再倒下
            }

            ClearHostiles();

            // 規格補充 G：先把場上沒撿的核心（含 Boss 掉落）收進緩衝
            int collected = CorePickup.CollectAll();

            RankSystem rank = RankSystem.Instance;
            if (rank != null)
            {
                rank.StopTimer();
            }

            int maxHp = _player != null ? _player.MaxHp : 100;
            int totalParts = boss != null ? boss.TotalParts : 0;
            Rank result = rank != null ? rank.Evaluate(level, maxHp, totalParts) : Rank.C;
            float seconds = rank != null ? rank.ElapsedSeconds : 0f;
            string levelId = level != null ? level.levelId : "level";

            // 依「更新前」的存檔判斷首次通關
            SaveSystem save = SaveSystem.Instance;
            bool firstClear = save == null || !save.Data.HasCleared(levelId);
            Rank previousRank = Rank.C;
            bool hadRank = save != null && save.Data.TryGetBestRank(levelId, out previousRank);
            int rankChips = ChipRules.RankChips(hadRank, previousRank, result);
            SaveData data = save != null ? save.Data : null;
            int extraChips = (DailyChallenge.Active ? DailyChallenge.RecordClear(data) : ThreatLevel.BonusChips + RunRules.RecordClear(data, levelId)) +
                             (_player != null ? _player.Modifiers.BonusChips : 0);
            List<MissionInfo> missions = MissionTracker.Complete(data, levelId);
            extraChips += missions.Count * Missions.RewardChips;

            ResourceSystem resources = ResourceSystem.Instance;
            int fromRun = resources != null ? resources.RunCores : 0;
            int bonus = firstClear && level != null ? level.firstClearCores : 0;
            int partChips = resources != null ? resources.RunChips : 0;
            if (resources != null)
            {
                resources.AddRunChips(rankChips + extraChips);
                resources.CommitRun(level, firstClear);
            }

            bool newBest = false;
            if (save != null)
            {
                newBest = save.Data.RecordClear(levelId, result, Mathf.CeilToInt(seconds));
                KitRecords.RecordClear(save.Data, HeroRoster.Current);
                if (!DailyChallenge.Active)
                {
                    ThreatLevel.RecordClear(save.Data, levelId, firstClear); // 每日挑戰的等級不受解鎖限制，不能拿來開放下一級
                }

                save.Save();
            }

            LastResult = new LevelResult
            {
                Victory = true,
                LevelId = levelId,
                LevelName = level != null ? level.displayName : string.Empty,
                Rank = result,
                Seconds = seconds,
                DamageTaken = rank != null ? rank.DamageTaken : 0,
                MaxHp = maxHp,
                PartsBroken = boss != null ? boss.PartsBroken : 0,
                TotalParts = totalParts,
                CoresFromRun = fromRun,
                FirstClearBonus = bonus,
                FirstClear = firstClear,
                ChipsFromParts = partChips,
                ChipsFromRank = rankChips,
                ChipsFromExtras = extraChips,
                Threat = ThreatLevel.Current,
                Rules = RunRules.Current,
                Daily = DailyChallenge.Active,
                Easy = EasyMode.Active,
                Missions = missions,
                OpenedThreat = ThreatLevel.JustOpened,
                NewBestRank = newBest,
                Tally = CurrentTally
            };

            Debug.Log(string.Format(
                "[Level] 通關：評級 {0}，時間 {1}，傷害比 {2:P0}，破壞部位 {3}/{4}，核心 +{5}（結算時自動收取 {6}，首次通關 +{7}）",
                result, LevelResult.FormatTime(seconds), LastResult.DamageRatio, LastResult.PartsBroken, totalParts,
                LastResult.CoresGained, collected, bonus));
            StartCoroutine(FinishVictory());
        }

        /// <summary>擊敗演出結束後才顯示結算；暫停期間不倒數。</summary>
        private IEnumerator FinishVictory()
        {
            yield return WaitInGameplay(victoryDelay);
            Finish(GameState.Victory);
        }

        /// <summary>等待指定的實際秒數（至少一個影格）；暫停期間不倒數。</summary>
        private static IEnumerator WaitInGameplay(float seconds)
        {
            float left = seconds;
            do
            {
                yield return null;
                GameStateManager state = GameStateManager.Instance;
                if (state == null || state.State == GameState.Gameplay)
                {
                    left -= Time.unscaledDeltaTime;
                }
            }
            while (left > 0f);
        }

        /// <summary>Boss 已經死了：召喚物與跳過的怪物一起消滅（核心隨後自動收取），飛行中的子彈收回。</summary>
        internal static void ClearHostiles()
        {
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                enemy.Kill();
            }

            foreach (Projectile bullet in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (bullet.IsFlying)
                {
                    bullet.Despawn();
                }
            }
        }

        private void Finish(GameState state)
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.SetState(state);
            }

            if (LevelEnded != null)
            {
                LevelEnded(LastResult);
            }
        }

        /// <summary>關卡開始時先建立彈幕、特效、拾取物的池，避免戰鬥中才 Instantiate（FR-4.6）。</summary>
        private void PrewarmPools()
        {
            if (level != null && level.sectors != null)
            {
                foreach (SectorConfig sector in level.AllSectors())
                {
                    if (sector == null || sector.waves == null)
                    {
                        continue;
                    }

                    foreach (WaveConfig wave in sector.waves)
                    {
                        if (wave == null || wave.entries == null)
                        {
                            continue;
                        }

                        foreach (WaveEntry entry in wave.entries)
                        {
                            if (entry != null && entry.prefab != null)
                            {
                                PrewarmEnemy(entry.prefab);
                            }
                        }
                    }
                }
            }

            foreach (int index in _guardianBySector)
            {
                if (index >= 0)
                {
                    PoolRegistry.Prewarm(_guardianPool[index].BulletPrefab, 80);
                    PoolRegistry.Prewarm(_guardianPool[index].PartBreakEffect, 4);
                }
            }

            if (boss != null)
            {
                PoolRegistry.Prewarm(boss.BulletPrefab, 80);
                PoolRegistry.Prewarm(boss.PartBreakEffect, 4);
                PoolRegistry.Prewarm(boss.DeathEffect, 2);
                PoolRegistry.Prewarm(boss.CorePickupPrefab, 20);
            }
        }

        internal static void PrewarmEnemy(EnemyBase prefab)
        {
            RangedShootBehaviour shooter = prefab.GetComponent<RangedShootBehaviour>();
            if (shooter != null)
            {
                PoolRegistry.Prewarm(shooter.BulletPrefab, 50);
            }

            foreach (IPoolUser user in prefab.GetComponents<IPoolUser>())
            {
                user.PrewarmPools();
            }

            PoolRegistry.Prewarm(prefab.CorePickupPrefab, 20);
            PoolRegistry.Prewarm(prefab.DeathEffect, 8);
        }

        private void ApplyDebugStart()
        {
            if (debugStartSector <= 0 || _sectors.Length == 0)
            {
                return;
            }

            Sector target = null;
            foreach (Sector sector in _sectors)
            {
                if (sector.Index < debugStartSector)
                {
                    sector.ForceClear();
                }
                else if (sector.Index == debugStartSector)
                {
                    target = sector;
                }
            }

            if (target == null || _player == null)
            {
                return;
            }

            MovePlayerTo(target);
            Debug.Log("[Level] 除錯：從 Sector " + debugStartSector + "「" + target.DisplayName + "」開始");
        }

        private void MovePlayerTo(Sector target)
        {
            if (_player == null)
            {
                return;
            }

            _player.Teleport(target.EntryPoint.position);
            Camera cam = Camera.main;
            CameraFollow follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            if (follow != null)
            {
                follow.Snap();
            }
        }
    }
}
