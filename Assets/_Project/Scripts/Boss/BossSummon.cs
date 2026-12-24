using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Root Genesis Behemoth 的召喚：總 HP 降到 75%、50%、25% 時各召喚一批第五關雜兵。
    /// prefabs 順序固定：自我複製蠕蟲、自主防衛巡弋者、核心垃圾回收器。擊敗 Boss 即通關，剩下的召喚物一起消滅（LevelManager）。
    /// </summary>
    [RequireComponent(typeof(BossController))]
    public class BossSummon : MonoBehaviour, IPoolUser
    {
        private static readonly float[] Thresholds = { 0.75f, 0.5f, 0.25f };

        // 每批的數量：蠕蟲、巡弋者、回收器
        private static readonly int[,] Waves = { { 2, 1, 0 }, { 2, 0, 1 }, { 1, 2, 1 } };

        [SerializeField] private EnemyBase[] prefabs = new EnemyBase[0];
        [SerializeField, Min(1f)] private float distance = 4.5f;

        private readonly List<Vector2> _reserved = new List<Vector2>();
        private BossController _boss;
        private int _next;

        /// <summary>HP 比例為 ratio 時應該已經召喚幾批。</summary>
        public static int WavesDue(float ratio)
        {
            int due = 0;
            foreach (float threshold in Thresholds)
            {
                if (ratio <= threshold)
                {
                    due++;
                }
            }

            return due;
        }

        public void PrewarmPools()
        {
            foreach (EnemyBase prefab in prefabs)
            {
                if (prefab == null)
                {
                    continue;
                }

                foreach (IPoolUser user in prefab.GetComponents<IPoolUser>())
                {
                    if (!ReferenceEquals(user, this))
                    {
                        user.PrewarmPools();
                    }
                }
            }
        }

        private void Awake()
        {
            _boss = GetComponent<BossController>();
        }

        private void Start()
        {
            PrewarmPools();
        }

        private void OnEnable()
        {
            _boss.OnHpChanged += HandleHpChanged;
        }

        private void OnDisable()
        {
            _boss.OnHpChanged -= HandleHpChanged;
        }

        private void HandleHpChanged(int hp, int maxHp)
        {
            if (hp <= 0 || maxHp <= 0)
            {
                return;
            }

            int due = Mathf.Min(WavesDue((float)hp / maxHp), Waves.GetLength(0));
            while (_next < due)
            {
                Summon(_next);
                _next++;
            }
        }

        private void Summon(int wave)
        {
            _reserved.Clear();
            Sector sector = LevelManager.Instance != null ? LevelManager.Instance.CurrentSector : null;
            int index = 0;
            for (int type = 0; type < prefabs.Length && type < Waves.GetLength(1); type++)
            {
                for (int i = 0; i < Waves[wave, type]; i++)
                {
                    if (prefabs[type] == null)
                    {
                        continue;
                    }

                    Vector2 center = transform.position;
                    Vector2 goal = Steering.ClampToWall(center, center + VectorUtil.Rotate(Vector2.right, index * 100f + wave * 40f) * distance);
                    Vector2 position = SpawnPlanner.FindFreePosition(goal, 0.5f, _reserved, SpawnPlanner.BlockingMask);
                    EnemyBase enemy = Instantiate(prefabs[type], new Vector3(position.x, position.y, 0f), Quaternion.identity);
                    if (sector != null)
                    {
                        sector.Adopt(enemy); // 計入同區怪物上限（SplitBehaviour）
                    }

                    RingBurst.Play(position, 1.4f, new Color(1f, 0.8f, 0.3f, 0.9f));
                    index++;
                }
            }

            AudioManager.PlaySfx(Sfx.Summon);
            NoticeUI.Show("Root Genesis 呼叫子行程", 1.6f);
        }
    }
}
