using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡區域（FR-1.4、SDD §3.5）。觸發區放 Trigger 圖層，只偵測玩家。
    /// 流程：玩家進入 →（封鎖戰／Boss 區關閘門）→ 依 LevelData 的波次生成 → 敵人數歸零 → 下一波 → 全部清光開閘門。
    /// Boss 區：啟動場景中的 Boss，Boss 死亡即清除。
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
        [SerializeField] private Transform[] spawnPoints = new Transform[0];
        [Tooltip("封鎖戰／Boss 區進入時關閉、清光時打開的閘門。")]
        [SerializeField] private Gate[] lockGates = new Gate[0];
        [Tooltip("Boss 區：要啟動的 Boss。")]
        [SerializeField] private BossController boss;
        [Tooltip("除錯從這個 Sector 開始時，玩家出現的位置。")]
        [SerializeField] private Transform entryPoint;
        [SerializeField, Min(0.1f)] private float spawnRadius = 0.5f;
        [SerializeField, Min(0f)] private float waveDelay = 0.8f;

        private readonly List<EnemyBase> _alive = new List<EnemyBase>();
        private readonly List<Vector2> _reserved = new List<Vector2>();
        private Action<EnemyBase> _onEnemyDied;
        private int _waveIndex = -1;
        private float _waveDelayLeft;
        private bool _waitingNextWave;

        public event Action<Sector> Activated;
        public event Action<Sector> Cleared;

        public int Index
        {
            get { return sectorIndex; }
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

        public int WaveCount
        {
            get { return Config != null && Config.waves != null ? Config.waves.Length : 0; }
        }

        public int AliveCount
        {
            get { return _alive.Count; }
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
            Config = manager != null && manager.Level != null ? manager.Level.GetSector(sectorIndex) : null;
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
            if (State != Phase.Running || !_waitingNextWave)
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
                SpawnWave(_waveIndex);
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
        }

        private void SpawnWave(int index)
        {
            WaveConfig wave = Config.waves[index];
            _reserved.Clear();
            int pointIndex = 0;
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
            if (State == Phase.Running && _alive.Count == 0 && !_waitingNextWave)
            {
                StartNextWave();
            }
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
