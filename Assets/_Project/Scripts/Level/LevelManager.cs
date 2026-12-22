using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡流程（SDD §3.5、§3.16）。每個關卡場景放一個。
    /// - 開始：丟棄上一次的拾取緩衝、開始計時（玩家可操作時）、預先建立彈幕與特效的物件池。
    /// - 玩家死亡：失敗、無評級、緩衝丟棄、GameOver（FR-1.7、1.10）。
    /// - Boss 死亡：收取場上核心 → 停止計時與評級 → 判斷首次通關 → 合併資源 → 更新最佳紀錄 → 存檔 → Victory。
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class LevelManager : MonoBehaviour
    {
        [SerializeField] private LevelData level;
        [SerializeField] private BossController boss;
        [Header("除錯")]
        [Tooltip("從第幾個 Sector 開始（0 = 正常開始）。前面的 Sector 視為已清除，玩家移到該 Sector 的入口。")]
        [SerializeField, Min(0)] private int debugStartSector;

        private Sector[] _sectors = new Sector[0];
        private PlayerController _player;
        private Action<Sector> _onSectorActivated;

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

            _sectors = FindObjectsByType<Sector>(FindObjectsSortMode.None);
            Array.Sort(_sectors, (a, b) => a.Index.CompareTo(b.Index));
            _onSectorActivated = sector => CurrentSector = sector;
            foreach (Sector sector in _sectors)
            {
                sector.Activated += _onSectorActivated;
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
            }

            PrewarmPools();
            ApplyDebugStart();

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
            }
        }

        private void HandlePlayerDied()
        {
            if (Ended)
            {
                return;
            }

            Ended = true;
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
                Victory = false,
                LevelId = level != null ? level.levelId : string.Empty,
                LevelName = level != null ? level.displayName : string.Empty,
                Seconds = rank != null ? rank.ElapsedSeconds : 0f,
                DamageTaken = rank != null ? rank.DamageTaken : 0,
                MaxHp = _player != null ? _player.MaxHp : 0,
                PartsBroken = boss != null ? boss.PartsBroken : 0,
                TotalParts = boss != null ? boss.TotalParts : 0
            };

            Debug.Log("[Level] 失敗：玩家 HP 歸零，無評級，本次拾取的資源不保留");
            Finish(GameState.GameOver);
        }

        private void HandleBossDied()
        {
            if (Ended)
            {
                return;
            }

            Ended = true;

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

            ResourceSystem resources = ResourceSystem.Instance;
            int fromRun = resources != null ? resources.RunCores : 0;
            int bonus = firstClear && level != null ? level.firstClearCores : 0;
            if (resources != null)
            {
                resources.CommitRun(level, firstClear);
            }

            bool newBest = false;
            if (save != null)
            {
                newBest = save.Data.RecordClear(levelId, result, Mathf.CeilToInt(seconds));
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
                NewBestRank = newBest
            };

            Debug.Log(string.Format(
                "[Level] 通關：評級 {0}，時間 {1}，傷害比 {2:P0}，破壞部位 {3}/{4}，核心 +{5}（結算時自動收取 {6}，首次通關 +{7}）",
                result, LevelResult.FormatTime(seconds), LastResult.DamageRatio, LastResult.PartsBroken, totalParts,
                LastResult.CoresGained, collected, bonus));
            Finish(GameState.Victory);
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
                foreach (SectorConfig sector in level.sectors)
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

            if (boss != null)
            {
                PoolRegistry.Prewarm(boss.BulletPrefab, 80);
                PoolRegistry.Prewarm(boss.PartBreakEffect, 4);
                PoolRegistry.Prewarm(boss.DeathEffect, 2);
                PoolRegistry.Prewarm(boss.CorePickupPrefab, 20);
            }
        }

        private static void PrewarmEnemy(EnemyBase prefab)
        {
            RangedShootBehaviour shooter = prefab.GetComponent<RangedShootBehaviour>();
            if (shooter != null)
            {
                PoolRegistry.Prewarm(shooter.BulletPrefab, 50);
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

            _player.Teleport(target.EntryPoint.position);
            Camera cam = Camera.main;
            CameraFollow follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            if (follow != null)
            {
                follow.Snap();
            }

            Debug.Log("[Level] 除錯：從 Sector " + debugStartSector + "「" + target.DisplayName + "」開始");
        }
    }
}
