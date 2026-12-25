using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 記錄這一場任務需要的數據（FR-10.16）：封鎖戰與 Boss 戰各受多少傷、Boss 戰時間、用了幾次技能。
    /// 命中率、連殺與精準閃避直接讀 RunStats 與 PerfectDodge。由 LevelExtras 在正式關卡自動建立。
    /// </summary>
    public class MissionTracker : MonoBehaviour
    {
        private int _lockdownDamage;
        private int _bossDamage;
        private float _bossSeconds;
        private int _skills;

        public static MissionTracker Instance { get; private set; }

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

        private void OnEnable()
        {
            CombatSystem.PlayerDamaged += HandleDamaged;
            PlayerSkillController.Casted += HandleCast;
        }

        private void OnDisable()
        {
            CombatSystem.PlayerDamaged -= HandleDamaged;
            PlayerSkillController.Casted -= HandleCast;
        }

        private void HandleCast(int slot)
        {
            _skills++;
        }

        private static Sector Fighting
        {
            get
            {
                Sector sector = LevelManager.Instance != null ? LevelManager.Instance.CurrentSector : null;
                return sector != null && sector.State == Sector.Phase.Running ? sector : null;
            }
        }

        private void HandleDamaged(int amount)
        {
            Sector sector = Fighting;
            if (sector != null && sector.Type == SectorType.Lockdown && !sector.IsRoute) // 岔路不算，選難走的路不會更難完成任務
            {
                _lockdownDamage += amount;
            }
            else if (sector != null && sector.Type == SectorType.Boss)
            {
                _bossDamage += amount;
            }
        }

        private void Update()
        {
            Sector sector = Fighting;
            if (sector != null && sector.Type == SectorType.Boss && !LevelManager.Instance.Ended)
            {
                _bossSeconds += Time.deltaTime;
            }
        }

        public MissionStats Stats()
        {
            PlayerKit kit = PlayerController.Instance != null ? PlayerController.Instance.Kit : null;
            RunTally tally = RunStats.Instance != null ? RunStats.Instance.Tally : null;
            return new MissionStats
            {
                LockdownDamage = _lockdownDamage,
                BossDamage = _bossDamage,
                BossSeconds = _bossSeconds,
                Accuracy = tally != null ? Mathf.FloorToInt(tally.Accuracy * 100f) : 0,
                BestStreak = tally != null ? tally.BestStreak : 0,
                PerfectDodges = PerfectDodge.Instance != null ? PerfectDodge.Instance.Count : 0,
                SkillsUsed = _skills,
                MeleeKills = kit != null ? kit.MeleeKills : 0,
                ExclusiveUses = kit != null ? kit.ExclusiveUses : 0
            };
        }

        /// <summary>通關時由 LevelManager 呼叫，回傳新完成的任務；輕鬆模式不計。</summary>
        public static List<MissionInfo> Complete(SaveData save, string levelId)
        {
            return Extras.Missions && Extras.Active && !EasyMode.Active && Instance != null ? Missions.Complete(save, levelId, Instance.Stats()) : new List<MissionInfo>();
        }
    }
}
