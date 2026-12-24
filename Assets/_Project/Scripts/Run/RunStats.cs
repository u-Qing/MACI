using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 記錄這一場的命中率與連殺（FR-10.6），並套用連殺加成：連殺 3 隻起，每擊敗一隻，技能冷卻減 0.5 秒（FR-10.7）。
    /// 由 LevelExtras 在正式關卡自動建立；統計一律記錄，加成可以用 Extras.StreakBonus 關閉。
    /// </summary>
    public class RunStats : MonoBehaviour
    {
        private PlayerSkillController _skills;

        public static RunStats Instance { get; private set; }

        public RunTally Tally { get; private set; }

        /// <summary>連殺加成目前是否啟用。</summary>
        public static bool BonusEnabled
        {
            get { return Extras.StreakBonus && Extras.Active; }
        }

        /// <summary>開始記錄一次射擊；不在關卡中或勝負已定時為 null。</summary>
        /// <param name="bullets">這次同時射出、要一起計算的子彈數。</param>
        public static RunShot NewShot(int bullets)
        {
            bool ended = LevelManager.Instance != null && LevelManager.Instance.Ended;
            return Instance != null && !ended ? new RunShot(Instance.Tally, bullets) : null;
        }

        private void Awake()
        {
            Instance = this;
            Tally = new RunTally();
        }

        private void OnEnable()
        {
            CombatSystem.DamageApplied += HandleDamage;
        }

        private void OnDisable()
        {
            CombatSystem.DamageApplied -= HandleDamage;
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
            Tally.Tick(Time.deltaTime);
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            if (ProgressTracker.KilledId(target).Length == 0 || !Tally.Kill() || !BonusEnabled)
            {
                return;
            }

            if (_skills == null && PlayerController.Instance != null)
            {
                _skills = PlayerController.Instance.GetComponent<PlayerSkillController>();
            }

            if (_skills != null)
            {
                _skills.Recover(RunTally.BonusSeconds);
                if (Tally.Streak == RunTally.BonusStreak || Tally.Streak % 5 == 0)
                {
                    AudioManager.PlaySfx(Sfx.Streak);
                }
            }
        }
    }
}
