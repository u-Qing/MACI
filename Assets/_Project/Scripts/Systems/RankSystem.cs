using UnityEngine;

namespace CyberInvasion
{
    /// <summary>評級。數值即晶片差額制的評級值：C=0、B=1、A=2、S=3（FR-3.5）、SS=4（FR-10.13）。</summary>
    public enum Rank
    {
        C = 0,
        B = 1,
        A = 2,
        S = 3,

        /// <summary>零受傷、S 時間的 75% 以內、部位全破。</summary>
        SS = 4
    }

    /// <summary>
    /// 評級系統（FR-5、SDD §3.8），掛在 _Systems。
    /// 計時從關卡開始（LevelManager.Start）到 Boss 死亡，以 Time.deltaTime 累加，暫停時不計（TC-RNK-06）。
    /// 受傷只記實際扣血：訂閱 CombatSystem.PlayerDamaged，護盾吸收不會觸發（TC-RNK-07）。
    /// </summary>
    public class RankSystem : MonoBehaviour
    {
        /// <summary>SS 的時間門檻是 S 的幾成。</summary>
        public const float PerfectTimeRatio = 0.75f;

        public static RankSystem Instance { get; private set; }

        public static bool PerfectEnabled
        {
            get { return Extras.PerfectRank && Extras.Active; }
        }

        /// <summary>這一關 SS 的時間上限（秒）。</summary>
        public static float PerfectSeconds(LevelData level)
        {
            return Mathf.Floor((level != null ? level.t1 : 180f) * PerfectTimeRatio);
        }

        /// <summary>拿到 S 之後，是否再升為 SS：完全沒扣血（護盾吸收不算），而且夠快。</summary>
        public static bool IsPerfect(Rank rank, float seconds, int damageTaken, float limit)
        {
            return rank == Rank.S && damageTaken == 0 && seconds <= limit;
        }

        public bool IsRunning { get; private set; }

        /// <summary>通關時間（秒，不含暫停）。</summary>
        public float ElapsedSeconds { get; private set; }

        /// <summary>累積實際扣血。</summary>
        public int DamageTaken { get; private set; }

        public int PartsBroken { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            CombatSystem.PlayerDamaged += RecordPlayerDamage;
        }

        private void OnDisable()
        {
            CombatSystem.PlayerDamaged -= RecordPlayerDamage;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (IsRunning)
            {
                ElapsedSeconds += Time.deltaTime;
            }
        }

        /// <summary>開始新的一次嘗試：時間、受傷、部位全部歸零（重試時也會重新計算，TC-LVL-04）。</summary>
        public void StartTimer()
        {
            ElapsedSeconds = 0f;
            DamageTaken = 0;
            PartsBroken = 0;
            IsRunning = true;
        }

        public void StopTimer()
        {
            IsRunning = false;
        }

        public void RecordPlayerDamage(int amount)
        {
            if (IsRunning && amount > 0)
            {
                DamageTaken += amount;
            }
        }

        public void RecordPartBroken()
        {
            if (IsRunning)
            {
                PartsBroken++;
            }
        }

        /// <param name="maxHp">玩家最大 HP（含裝甲強化加成），用來算傷害比。</param>
        /// <param name="totalParts">該關 Boss 的破壞部位總數。</param>
        public Rank Evaluate(LevelData level, int maxHp, int totalParts)
        {
            float t1 = level != null ? level.t1 : 180f;
            float t2 = level != null ? level.t2 : 270f;
            float t3 = level != null ? level.t3 : 400f;
            Rank rank = Calculate(ElapsedSeconds, DamageTaken, maxHp, PartsBroken, totalParts, t1, t2, t3);
            return EasyMode.Cap(PerfectEnabled && IsPerfect(rank, ElapsedSeconds, DamageTaken, PerfectSeconds(level)) ? Rank.SS : rank);
        }

        /// <summary>
        /// FR-5.2 評級規則（純函式，EditMode 測試），最高到 S；SS 由 Evaluate 另外判斷：
        /// S：時間 ≤ T₁、傷害比 &lt; 20%、破壞全部部位；A：時間 ≤ T₂、傷害比 &lt; 35%、至少 1 個部位；
        /// B：時間 ≤ T₃；其餘 C。傷害比用整數比較，避免浮點誤差（20/100 不算 &lt; 20%）。
        /// </summary>
        public static Rank Calculate(float seconds, int damageTaken, int maxHp, int partsBroken, int totalParts,
            float t1, float t2, float t3)
        {
            int hp = Mathf.Max(1, maxHp);
            bool under20 = damageTaken * 100 < 20 * hp;
            bool under35 = damageTaken * 100 < 35 * hp;
            bool allParts = partsBroken >= totalParts;
            bool anyPart = totalParts == 0 || partsBroken >= 1;

            if (seconds <= t1 && under20 && allParts)
            {
                return Rank.S;
            }

            if (seconds <= t2 && under35 && anyPart)
            {
                return Rank.A;
            }

            if (seconds <= t3)
            {
                return Rank.B;
            }

            return Rank.C;
        }
    }
}
