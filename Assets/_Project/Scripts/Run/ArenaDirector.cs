using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 競技場的流程（FR-10.14、10.15）：出怪、休息、強化與結束。由 LevelManager 在競技場模式建立，和它放在同一個物件上。
    /// 怪物都登記到 Boss 區（Sector.Adopt），分裂與召喚出來的也算，清光才進下一波。
    /// </summary>
    public class ArenaDirector : MonoBehaviour
    {
        private const float RestSeconds = 3f;
        private const float WarnSeconds = 1.8f;
        private const float MinPlayerDistance = 7f;

        private sealed class Pool
        {
            public readonly List<EnemyBase> Normals = new List<EnemyBase>();
            public readonly List<EnemyBase> Specials = new List<EnemyBase>();
            public readonly List<EnemyBase> Elites = new List<EnemyBase>();
        }

        private readonly Dictionary<int, Pool> _pools = new Dictionary<int, Pool>();
        private readonly List<Vector2> _reserved = new List<Vector2>();
        private readonly List<BossController> _bosses = new List<BossController>();
        private Sector _area;
        private Vector2 _spot;
        private Bounds _bounds;
        private BossController _boss;
        private int _lastGuardian = -1;
        private int _previousBest;

        public static ArenaDirector Instance { get; private set; }

        /// <summary>目前第幾波或第幾隻 Boss（1 起算）；還沒開始為 0。</summary>
        public int Step { get; private set; }

        /// <summary>已經撐過的波數或擊敗的 Boss 數。</summary>
        public int Beaten { get; private set; }

        /// <summary>這一場領到的晶片（已直接加進持有數）。</summary>
        public int Chips { get; private set; }

        /// <summary>場上這一波的 Boss 或守關者；沒有時為 null。</summary>
        public BossController Boss
        {
            get { return _boss; }
        }

        /// <summary>小地圖下方的文字。</summary>
        public string Status
        {
            get
            {
                string name = ArenaMode.Name(ArenaMode.Current);
                return ArenaMode.Current == ArenaKind.BossRush ? name + "　" + Mathf.Max(1, Step) + "/" + _bosses.Count
                    : name + "　第 " + Mathf.Max(1, Step) + " 波";
            }
        }

        private static bool Ended
        {
            get { return LevelManager.Instance == null || LevelManager.Instance.Ended; }
        }

        private static SaveData Save
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <param name="area">Boss 區。</param>
        /// <param name="spot">Boss 與守關者出現的位置。</param>
        public void Begin(Sector area, Vector2 spot)
        {
            _area = area;
            _spot = spot;
            _bounds = area.GetComponent<Collider2D>().bounds;
            LevelCatalog catalog = LevelCatalog.Load();
            foreach (LevelData level in LevelProgression.Playable(catalog != null ? catalog.levels : null))
            {
                Collect(level);
            }

            if (ArenaMode.Current == ArenaKind.BossRush)
            {
                _previousBest = ArenaMode.BestRush(Save);
                StartCoroutine(BossRush());
            }
            else
            {
                _previousBest = ArenaMode.BestWave(Save);
                StartCoroutine(Endless());
            }
        }

        private void Collect(LevelData level)
        {
            if (level.bossPrefab != null)
            {
                _bosses.Add(level.bossPrefab);
            }

            var pool = new Pool();
            _pools[level.levelNumber] = pool;
            foreach (SectorConfig sector in level.sectors)
            {
                foreach (WaveConfig wave in sector.waves)
                {
                    foreach (WaveEntry entry in wave.entries)
                    {
                        if (entry.prefab == null || entry.prefab.Data == null)
                        {
                            continue;
                        }

                        int hp = entry.prefab.Data.maxHp;
                        List<EnemyBase> list = hp <= 50 ? pool.Normals : hp < 150 ? pool.Specials : pool.Elites;
                        if (!list.Contains(entry.prefab))
                        {
                            list.Add(entry.prefab);
                            if (ArenaMode.Current == ArenaKind.Endless)
                            {
                                LevelManager.PrewarmEnemy(entry.prefab);
                            }
                        }
                    }
                }
            }
        }

        // ---------------- 無盡模式 ----------------

        private IEnumerator Endless()
        {
            yield return new WaitForSeconds(1.5f);
            while (!Ended)
            {
                Step++;
                ThreatLevel.SetArena(EndlessRules.Threat(Step));
                ArenaMode.DamageScale = EndlessRules.DamageScale(Step);
                bool guardian = EndlessRules.IsGuardianWave(Step);
                Announce("第 " + Step + " 波", guardian ? "守關者即將出現" : "撐過去");
                if (guardian)
                {
                    BossController prefab = NextGuardian();
                    if (prefab != null)
                    {
                        yield return SpawnBoss(prefab);
                    }
                }

                SpawnMobs();
                while (!Ended && (_area.AliveCount > 0 || BossAlive))
                {
                    yield return null;
                }

                if (Ended)
                {
                    yield break;
                }

                Beaten = Step;
                Grant(ArenaMode.RecordWave(Save, Beaten));
                if (guardian)
                {
                    Rest("第 " + Step + " 波結束，修復包已投下");
                }

                yield return new WaitForSeconds(RestSeconds);
            }
        }

        private BossController NextGuardian()
        {
            BossController[] pool = LevelManager.Instance.Level.guardianPool;
            if (pool == null || pool.Length == 0)
            {
                return null;
            }

            _lastGuardian = _lastGuardian < 0 || pool.Length == 1 ? Random.Range(0, pool.Length)
                : (_lastGuardian + 1 + Random.Range(0, pool.Length - 1)) % pool.Length;
            return pool[_lastGuardian];
        }

        private void SpawnMobs()
        {
            if (Ended)
            {
                return;
            }

            _reserved.Clear();
            Spawn(EndlessRules.Normals(Step), pool => pool.Normals);
            Spawn(EndlessRules.Specials(Step), pool => pool.Specials);
            Spawn(EndlessRules.Elites(Step), pool => pool.Elites);
        }

        private void Spawn(int count, System.Func<Pool, List<EnemyBase>> kind)
        {
            for (int i = 0; i < count; i++)
            {
                EnemyBase prefab = PickPrefab(kind);
                if (prefab == null)
                {
                    return;
                }

                Vector2 position = SpawnPlanner.FindFreePosition(RandomPoint(), 0.5f, _reserved, SpawnPlanner.BlockingMask);
                _area.Adopt(Instantiate(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity));
            }
        }

        /// <summary>抽到的關卡沒有這一類怪物時（第五關沒有菁英），往前面的關卡找。</summary>
        private EnemyBase PickPrefab(System.Func<Pool, List<EnemyBase>> kind)
        {
            int level = EndlessRules.PickLevel(Step, max => Random.Range(0, max));
            for (; level >= 1; level--)
            {
                Pool pool;
                List<EnemyBase> list = _pools.TryGetValue(level, out pool) ? kind(pool) : null;
                if (list != null && list.Count > 0)
                {
                    return list[Random.Range(0, list.Count)];
                }
            }

            return null;
        }

        /// <summary>區域內離玩家夠遠的位置；抽不到時用最遠的那一個。</summary>
        private Vector2 RandomPoint()
        {
            PlayerController player = PlayerController.Instance;
            Vector2 from = player != null ? (Vector2)player.transform.position : (Vector2)_bounds.center;
            Vector2 best = _bounds.center;
            float far = -1f;
            for (int i = 0; i < 12; i++)
            {
                var point = new Vector2(Random.Range(_bounds.min.x, _bounds.max.x), Random.Range(_bounds.min.y, _bounds.max.y));
                float distance = Vector2.Distance(point, from);
                if (distance > far)
                {
                    far = distance;
                    best = point;
                }

                if (distance >= MinPlayerDistance)
                {
                    return point;
                }
            }

            return best;
        }

        // ---------------- Boss 連戰 ----------------

        private IEnumerator BossRush()
        {
            yield return new WaitForSeconds(1.5f);
            if (_bosses.Count == 0)
            {
                Debug.LogError("[Arena] LevelData 沒有 bossPrefab，請執行選單 CyberInvasion/7");
                yield break;
            }

            foreach (BossController prefab in _bosses)
            {
                Step++;
                Announce("Boss " + Step + " / " + _bosses.Count, prefab.Data != null ? prefab.Data.displayName : prefab.name);
                yield return SpawnBoss(prefab);
                while (!Ended && BossAlive)
                {
                    yield return null;
                }

                if (Ended)
                {
                    yield break;
                }

                Beaten = Step;
                LevelManager.ClearHostiles(); // Root Genesis 的召喚物與飛行中的子彈
                if (Beaten < _bosses.Count)
                {
                    Rest("修復包已投下，準備下一隻");
                    yield return new WaitForSeconds(RestSeconds);
                }
            }

            int seconds = RankSystem.Instance != null ? Mathf.CeilToInt(RankSystem.Instance.ElapsedSeconds) : 0;
            Grant(ArenaMode.RecordRush(Save, seconds));
            LevelManager.Instance.FinishArena();
        }

        // ---------------- 共用 ----------------

        private bool BossAlive
        {
            get { return _boss != null && _boss.IsAlive; }
        }

        private IEnumerator SpawnBoss(BossController prefab)
        {
            AudioManager.PlaySfx(Sfx.Warning);
            CircleMark mark = CircleMark.Create("ArenaMark", 4);
            for (float left = WarnSeconds; left > 0f && !Ended; left -= Time.deltaTime)
            {
                float alpha = 0.55f + 0.35f * Mathf.Sin(Time.time * 14f);
                mark.Show(_spot, Mathf.Lerp(2.2f, 4.5f, left / WarnSeconds), new Color(1f, 0.78f, 0.3f, alpha));
                yield return null;
            }

            Destroy(mark.gameObject);
            if (Ended)
            {
                yield break;
            }

            _boss = Instantiate(prefab, new Vector3(_spot.x, _spot.y, 0f), Quaternion.identity);
            yield return null; // 等 BossController.Start 進入待機狀態
            if (_boss != null)
            {
                _boss.Activate(); // 守關者會自己啟動，重複呼叫沒有作用
            }
        }

        /// <summary>打倒 Boss 或守關者之後：修復包與一次三選一強化。</summary>
        private void Rest(string text)
        {
            _reserved.Clear();
            RepairPickup.Spawn(SpawnPlanner.FindFreePosition(_spot, 0.45f, _reserved, SpawnPlanner.BlockingMask));
            Announce("喘口氣", text);
            if (PerkPicker.Instance != null)
            {
                PerkPicker.Instance.Offer();
            }
        }

        private void Grant(int chips)
        {
            Chips += chips;
            if (chips > 0 && ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.GrantChips(chips);
            }
        }

        private static void Announce(string title, string text)
        {
            if (LevelOverlayUI.Instance != null)
            {
                LevelOverlayUI.Instance.ShowToast(title, text, 2.6f);
            }
        }

        /// <summary>把競技場的成績寫進結算資料。</summary>
        public void Fill(LevelResult result)
        {
            bool rush = ArenaMode.Current == ArenaKind.BossRush;
            result.Arena = ArenaMode.Current;
            result.ArenaScore = Beaten;
            result.ArenaTotal = rush ? _bosses.Count : 0;
            result.ArenaBest = rush ? ArenaMode.BestRush(Save) : ArenaMode.BestWave(Save);
            result.ArenaRecord = rush ? result.Victory && (_previousBest == 0 || result.ArenaBest < _previousBest) : Beaten > _previousBest;
            result.ChipsFromExtras = Chips;
        }
    }
}
