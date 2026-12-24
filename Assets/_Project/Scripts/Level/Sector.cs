using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡區域（FR-1.4、SDD §3.5）。觸發區放 Trigger 圖層，只偵測玩家。
    /// 流程：玩家進入 →（封鎖戰／Boss 區關閘門）→ 依 LevelData 的波次生成 → 敵人數歸零 → 下一波 → 全部清光開閘門。
    /// 第五關（FR-1.3）與第 3、4 關的封鎖戰（FR-10.8）：波次清光後再出現一隻守關者，擊敗牠才算清除。
    /// Boss 區：啟動場景中的 Boss，Boss 死亡即清除；Boss 召喚或複製出來的怪物不影響。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Sector : MonoBehaviour
    {
        public enum Phase
        {
            Waiting,
            Running,
            Cleared
        }

        [Tooltip("對應 LevelData.sectors 的索引。")]
        [SerializeField, Min(0)] private int sectorIndex;
        [Tooltip("岔路：設定讀 LevelData.route，不用 sectorIndex。")]
        [SerializeField] private bool isRoute;
        [SerializeField] private Transform[] spawnPoints = new Transform[0];
        [Tooltip("封鎖戰／Boss 區進入時關閉、清光時打開的閘門。")]
        [SerializeField] private Gate[] lockGates = new Gate[0];
        [Tooltip("Boss 區：要啟動的 Boss。")]
        [SerializeField] private BossController boss;
        [Tooltip("除錯從這個 Sector 開始時，玩家出現的位置。")]
        [SerializeField] private Transform entryPoint;
        [Tooltip("通往下一區的門口（小地圖箭頭用）；最後一區留空。")]
        [SerializeField] private Transform exitPoint;
        [Tooltip("守關者出現的位置（第五關）；留空時用區域中心。")]
        [SerializeField] private Transform guardPoint;
        [SerializeField, Min(0.1f)] private float spawnRadius = 0.5f;
        [SerializeField, Min(0f)] private float waveDelay = 0.8f;
        [Tooltip("守關者登場前的警示秒數，讓玩家離開牠出現的位置。")]
        [SerializeField, Min(0f)] private float guardianDelay = 1.8f;

        private readonly List<EnemyBase> _alive = new List<EnemyBase>();
        private readonly List<Vector2> _reserved = new List<Vector2>();
        private Action<EnemyBase> _onEnemyDied;
        private int _waveIndex = -1;
        private float _waveDelayLeft;
        private bool _waitingNextWave;
        private BossController _guardianPrefab;
        private BossController _guardian;
        private CircleMark _guardianMark;

        public event Action<Sector> Activated;
        public event Action<Sector> Cleared;

        public int Index
        {
            get { return sectorIndex; }
        }

        /// <summary>這是岔路，不在 LevelManager.Sectors 裡（FR-11.3）。</summary>
        public bool IsRoute
        {
            get { return isRoute; }
        }

        public Phase State { get; private set; }

        public SectorConfig Config { get; private set; }

        public SectorType Type
        {
            get
            {
                if (Config != null)
                {
                    return Config.type;
                }

                return boss != null ? SectorType.Boss : SectorType.Encounter;
            }
        }

        public string DisplayName
        {
            get { return Config != null && !string.IsNullOrEmpty(Config.displayName) ? Config.displayName : name; }
        }

        /// <summary>目前第幾波（1 起算），尚未開始為 0。</summary>
        public int CurrentWave
        {
            get { return Mathf.Max(0, _waveIndex + 1); }
        }

        /// <summary>總波數；守關者算最後一波。</summary>
        public int WaveCount
        {
            get { return MobWaveCount + (_guardianPrefab != null ? 1 : 0); }
        }

        private int MobWaveCount
        {
            get { return Config != null && Config.waves != null ? Config.waves.Length : 0; }
        }

        /// <summary>正在等守關者登場，或正在和守關者戰鬥。</summary>
        public bool InGuardianWave
        {
            get { return State == Phase.Running && _guardianPrefab != null && _waveIndex == MobWaveCount; }
        }

        public int AliveCount
        {
            get { return _alive.Count; }
        }

        /// <summary>這一區目前場上的怪物。</summary>
        public IReadOnlyList<EnemyBase> Enemies
        {
            get { return _alive; }
        }

        private static bool LevelEnded
        {
            get { return LevelManager.Instance != null && LevelManager.Instance.Ended; }
        }

        public Transform ExitPoint
        {
            get { return exitPoint; }
        }

        public Transform EntryPoint
        {
            get { return entryPoint != null ? entryPoint : transform; }
        }

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            _onEnemyDied = HandleEnemyDied;
        }

        private void Start()
        {
            LevelManager manager = LevelManager.Instance;
            LevelData level = manager != null ? manager.Level : null;
            Config = level == null ? null : isRoute ? level.route.sector : level.GetSector(sectorIndex);
            _guardianPrefab = manager != null && !isRoute ? manager.GuardianFor(sectorIndex) : null;
            if (Config == null && boss == null)
            {
                Debug.LogWarning(name + "：LevelData 沒有第 " + sectorIndex + " 個 Sector 的設定。");
            }
        }

        private void OnDestroy()
        {
            if (boss != null)
            {
                boss.OnDied -= HandleBossDied;
            }

            if (_guardian != null)
            {
                _guardian.OnDied -= HandleGuardianDied;
            }

            foreach (EnemyBase enemy in _alive)
            {
                if (enemy != null)
                {
                    enemy.OnDied -= _onEnemyDied;
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (State != Phase.Waiting || other.gameObject.layer != GameLayers.Player)
            {
                return;
            }

            if (other.GetComponentInParent<PlayerController>() != null)
            {
                Activate();
            }
        }

        private void Update()
        {
            if (State != Phase.Running || !_waitingNextWave || LevelEnded)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _waveDelayLeft -= dt;
            if (_waveDelayLeft <= 0f)
            {
                _waitingNextWave = false;
                if (InGuardianWave)
                {
                    SpawnGuardian();
                }
                else
                {
                    SpawnWave(_waveIndex);
                }
            }
            else if (InGuardianWave)
            {
                ShowGuardianMark();
            }
        }

        public void Activate()
        {
            if (State != Phase.Waiting)
            {
                return;
            }

            State = Phase.Running;
            SectorType type = Type;
            if (type == SectorType.Lockdown || type == SectorType.Boss)
            {
                SetGates(false);
            }

            Debug.Log("[Sector] 進入「" + DisplayName + "」（" + type + "）");
            if (Activated != null)
            {
                Activated(this);
            }

            if (type == SectorType.Boss)
            {
                if (boss != null)
                {
                    boss.OnDied += HandleBossDied;
                    boss.Activate();
                }
                else
                {
                    ClearSector();
                }

                return;
            }

            _waveIndex = -1;
            StartNextWave();
        }

        /// <summary>把戰鬥中新增的怪物（蠕蟲複製、Boss 召喚）算進這一區；波次戰要清光牠們才算過關。</summary>
        public void Adopt(EnemyBase enemy)
        {
            if (enemy == null || State != Phase.Running || _alive.Contains(enemy))
            {
                return;
            }

            enemy.OnDied += _onEnemyDied;
            _alive.Add(enemy);
        }

        /// <summary>競技場模式：關上閘門，怪物由 ArenaDirector 登記進來；不啟動 Boss，也不會自己清除。</summary>
        public void BeginArena()
        {
            State = Phase.Running;
            SetGates(false);
        }

        /// <summary>玩家選了另一條路：這一區視為已清除，不生成怪物、不動閘門，也不觸發 Cleared（沒有獎勵）。</summary>
        public void Bypass()
        {
            if (State == Phase.Waiting)
            {
                State = Phase.Cleared;
            }
        }

        /// <summary>除錯跳關：不生成怪物，直接標記清除並打開閘門。</summary>
        public void ForceClear()
        {
            if (State == Phase.Cleared)
            {
                return;
            }

            foreach (EnemyBase enemy in _alive.ToArray())
            {
                if (enemy != null)
                {
                    enemy.OnDied -= _onEnemyDied;
                    enemy.Kill();
                }
            }

            _alive.Clear();
            if (_guardian != null)
            {
                _guardian.OnDied -= HandleGuardianDied;
                Destroy(_guardian.gameObject);
                _guardian = null;
            }

            HideGuardianMark();
            _waitingNextWave = false;
            State = Phase.Cleared;
            SetGates(true);
        }

        private void StartNextWave()
        {
            _waveIndex++;
            if (_waveIndex >= WaveCount)
            {
                ClearSector();
                return;
            }

            _waitingNextWave = true;
            _waveDelayLeft = _waveIndex == 0 ? 0.3f : waveDelay;
            if (InGuardianWave)
            {
                _waveDelayLeft = guardianDelay;
                string guardianName = _guardianPrefab.Data != null ? _guardianPrefab.Data.displayName : _guardianPrefab.name;
                NoticeUI.Show(guardianName + " 即將出現", guardianDelay + 0.6f);
                AudioManager.PlaySfx(Sfx.Guardian);
            }
        }

        // ---------------- 守關者（第五關，FR-1.3）----------------

        private Vector2 GuardianPosition
        {
            get { return guardPoint != null ? (Vector2)guardPoint.position : (Vector2)transform.position; }
        }

        /// <summary>登場前在地上畫縮小的圓圈，提醒玩家離開。</summary>
        private void ShowGuardianMark()
        {
            if (_guardianMark == null)
            {
                _guardianMark = CircleMark.Create("GuardianMark", 4);
            }

            float left = guardianDelay > 0f ? Mathf.Clamp01(_waveDelayLeft / guardianDelay) : 0f;
            float alpha = 0.55f + 0.35f * Mathf.Sin(Time.time * 14f);
            _guardianMark.Show(GuardianPosition, Mathf.Lerp(2.2f, 4.5f, left), new Color(1f, 0.78f, 0.3f, alpha));
        }

        private void HideGuardianMark()
        {
            if (_guardianMark != null)
            {
                Destroy(_guardianMark.gameObject);
                _guardianMark = null;
            }
        }

        private void SpawnGuardian()
        {
            HideGuardianMark();
            Vector2 position = GuardianPosition;
            _guardian = Instantiate(_guardianPrefab, new Vector3(position.x, position.y, 0f), Quaternion.identity);
            _guardian.OnDied += HandleGuardianDied;
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.RegisterGuardian(_guardian);
            }

            Debug.Log("[Sector] 「" + DisplayName + "」守關者登場：" + _guardianPrefab.name);
        }

        private void HandleGuardianDied()
        {
            _guardian.OnDied -= HandleGuardianDied;
            _guardian = null;
            PlayerController player = PlayerController.Instance;
            bool heals = (LevelManager.Instance == null || LevelManager.Instance.GuardianHeals) && !RunRules.Has(RunRule.NoRepair);
            if (heals && player != null && player.IsAlive)
            {
                player.Heal(GuardianRules.ClearHeal);
                NoticeUI.Show("擊敗守關者，回復 " + GuardianRules.ClearHeal + " HP", 1.6f);
            }

            StartNextWave();
        }

        private void SpawnWave(int index)
        {
            PlannedWave planned = LevelManager.Instance != null ? LevelManager.Instance.WaveFor(sectorIndex, index) : null;
            WaveConfig wave = planned != null ? planned.Config : Config.waves[index];
            _reserved.Clear();
            int pointIndex = planned != null ? planned.FirstPoint : 0;
            int spawned = 0;
            if (wave != null && wave.entries != null)
            {
                foreach (WaveEntry entry in wave.entries)
                {
                    if (entry == null || entry.prefab == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < entry.count; i++)
                    {
                        Vector2 desired = NextSpawnPoint(ref pointIndex);
                        EnemyBase enemy = SpawnEnemy(entry.prefab, desired, _reserved);
                        enemy.OnDied += _onEnemyDied;
                        _alive.Add(enemy);
                        spawned++;
                    }
                }
            }

            Debug.Log(string.Format("[Sector] 「{0}」第 {1}/{2} 波：{3} 隻", DisplayName, index + 1, WaveCount, spawned));
            if (_alive.Count == 0)
            {
                StartNextWave();
            }
        }

        private Vector2 NextSpawnPoint(ref int pointIndex)
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                return transform.position;
            }

            Transform point = spawnPoints[pointIndex % spawnPoints.Length];
            pointIndex++;
            return point != null ? (Vector2)point.position : (Vector2)transform.position;
        }

        private EnemyBase SpawnEnemy(EnemyBase prefab, Vector2 desired, List<Vector2> reserved)
        {
            Vector2 position = SpawnPlanner.FindFreePosition(desired, spawnRadius, reserved, SpawnPlanner.BlockingMask);
            return Instantiate(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity);
        }

        private void HandleEnemyDied(EnemyBase enemy)
        {
            enemy.OnDied -= _onEnemyDied;
            _alive.Remove(enemy);
            if (State == Phase.Running && WaveCleared(Type, _alive.Count, _waitingNextWave || InGuardianWave) && !LevelEnded)
            {
                StartNextWave();
            }
        }

        /// <summary>場上清光後要不要進入下一波。Boss 區沒有波次：打倒召喚物不能讓閘門提早打開。</summary>
        public static bool WaveCleared(SectorType type, int alive, bool waiting)
        {
            return type != SectorType.Boss && alive == 0 && !waiting;
        }

        private void HandleBossDied()
        {
            if (boss != null)
            {
                boss.OnDied -= HandleBossDied;
            }

            ClearSector();
        }

        private void ClearSector()
        {
            if (State == Phase.Cleared)
            {
                return;
            }

            State = Phase.Cleared;
            _waitingNextWave = false;
            SetGates(true);
            Debug.Log("[Sector] 「" + DisplayName + "」清除");
            if (Cleared != null)
            {
                Cleared(this);
            }
        }

        private void SetGates(bool open)
        {
            if (lockGates == null)
            {
                return;
            }

            foreach (Gate gate in lockGates)
            {
                if (gate != null)
                {
                    gate.SetOpen(open);
                }
            }
        }

        /// <summary>TC-LVL-03：在第一個生成點附近一次生成 10 隻（Play 模式下從 Inspector 右上角選單執行）。</summary>
        [ContextMenu("TC-LVL-03：在第一個生成點生成 10 隻")]
        private void DebugSpawnTen()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("請在 Play 模式下執行。");
                return;
            }

            EnemyBase prefab = FirstEnemyPrefab();
            if (prefab == null)
            {
                Debug.LogWarning("這個 Sector 的波次沒有怪物 prefab。");
                return;
            }

            Vector2 center = spawnPoints != null && spawnPoints.Length > 0 && spawnPoints[0] != null
                ? (Vector2)spawnPoints[0].position
                : (Vector2)transform.position;
            var reserved = new List<Vector2>();
            for (int i = 0; i < 10; i++)
            {
                SpawnEnemy(prefab, center, reserved);
            }

            Debug.Log("[Sector] TC-LVL-03：在 " + center + " 附近生成 10 隻 " + prefab.name);
        }

        private EnemyBase FirstEnemyPrefab()
        {
            if (Config == null || Config.waves == null)
            {
                return null;
            }

            foreach (WaveConfig wave in Config.waves)
            {
                if (wave == null || wave.entries == null)
                {
                    continue;
                }

                foreach (WaveEntry entry in wave.entries)
                {
                    if (entry != null && entry.prefab != null)
                    {
                        return entry.prefab;
                    }
                }
            }

            return null;
        }
    }
}
