using System.Collections.Generic;

namespace CyberInvasion
{
    public enum MissionKind
    {
        LockdownDamage,
        BossDamage,
        BossSeconds,
        Accuracy,
        Streak,
        PerfectDodge,
        NoSkills,

        /// <summary>用近戰擊敗幾隻（FR-12）。</summary>
        MeleeKills,

        /// <summary>用幾次專屬技能（FR-12）。</summary>
        Exclusive
    }

    /// <summary>一場的數據，任務用它判斷有沒有達成。</summary>
    public sealed class MissionStats
    {
        public int LockdownDamage;
        public int BossDamage;
        public float BossSeconds;

        /// <summary>命中率，0–100。</summary>
        public int Accuracy;
        public int BestStreak;
        public int PerfectDodges;
        public int SkillsUsed;
        public int MeleeKills;
        public int ExclusiveUses;
    }

    public sealed class MissionInfo
    {
        public readonly string LevelId;
        public readonly MissionKind Kind;
        public readonly int Target;

        public MissionInfo(int level, MissionKind kind, int target)
        {
            LevelId = "level" + level;
            Kind = kind;
            Target = target;
        }

        public string Id
        {
            get { return LevelId + "_" + Kind; }
        }

        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case MissionKind.LockdownDamage:
                        return Target == 0 ? "封鎖戰不受傷" : "封鎖戰受傷不超過 " + Target;
                    case MissionKind.BossDamage:
                        return Target == 0 ? "Boss 戰不受傷" : "Boss 戰受傷不超過 " + Target;
                    case MissionKind.BossSeconds:
                        return Target + " 秒內擊敗 Boss";
                    case MissionKind.Accuracy:
                        return "命中率達到 " + Target + "%";
                    case MissionKind.Streak:
                        return "連殺達到 " + Target;
                    case MissionKind.PerfectDodge:
                        return "精準閃避 " + Target + " 次";
                    case MissionKind.MeleeKills:
                        return "用近戰擊敗 " + Target + " 隻";
                    case MissionKind.Exclusive:
                        return "用專屬技能 " + Target + " 次";
                    default:
                        return "不使用 Q、E、R";
                }
            }
        }

        public bool Met(MissionStats stats)
        {
            switch (Kind)
            {
                case MissionKind.LockdownDamage:
                    return stats.LockdownDamage <= Target;
                case MissionKind.BossDamage:
                    return stats.BossDamage <= Target;
                case MissionKind.BossSeconds:
                    return stats.BossSeconds <= Target;
                case MissionKind.Accuracy:
                    return stats.Accuracy >= Target;
                case MissionKind.Streak:
                    return stats.BestStreak >= Target;
                case MissionKind.PerfectDodge:
                    return stats.PerfectDodges >= Target;
                case MissionKind.MeleeKills:
                    return stats.MeleeKills >= Target;
                case MissionKind.Exclusive:
                    return stats.ExclusiveUses >= Target;
                default:
                    return stats.SkillsUsed == 0;
            }
        }
    }

    /// <summary>
    /// 每關挑戰任務（FR-10.16）：每關 3 項，通關時達成就給 1 個晶片，每項只給一次；可以分幾場完成。
    /// 紀錄存在 SaveData.playerData.seen，鍵為 mission_{任務 id}。目標數值是暫定，試玩後在 All 調整。
    /// </summary>
    public static class Missions
    {
        public const int RewardChips = 1;

        public static readonly MissionInfo[] All =
        {
            new MissionInfo(1, MissionKind.LockdownDamage, 0),
            new MissionInfo(1, MissionKind.Streak, 5),
            new MissionInfo(1, MissionKind.Accuracy, 60),
            new MissionInfo(2, MissionKind.PerfectDodge, 3),
            new MissionInfo(2, MissionKind.LockdownDamage, 10),
            new MissionInfo(2, MissionKind.BossSeconds, 60),
            new MissionInfo(3, MissionKind.Streak, 7),
            new MissionInfo(3, MissionKind.BossDamage, 20),
            new MissionInfo(3, MissionKind.NoSkills, 0),
            new MissionInfo(4, MissionKind.PerfectDodge, 5),
            new MissionInfo(4, MissionKind.Accuracy, 65),
            new MissionInfo(4, MissionKind.BossSeconds, 80),
            new MissionInfo(5, MissionKind.Streak, 8),
            new MissionInfo(5, MissionKind.BossDamage, 30),
            new MissionInfo(5, MissionKind.NoSkills, 0)
        };

        /// <summary>
        /// 角色專屬戰鬥啟用時，每關換掉一項（依關卡順序，放在換掉的位置）。已經完成的舊任務不會重發晶片，
        /// 換上的任務是新的，可以再拿一次。
        /// </summary>
        public static readonly MissionInfo[] KitVersion =
        {
            new MissionInfo(1, MissionKind.MeleeKills, 5),
            new MissionInfo(2, MissionKind.Exclusive, 4),
            new MissionInfo(3, MissionKind.MeleeKills, 10),
            new MissionInfo(4, MissionKind.Exclusive, 6),
            new MissionInfo(5, MissionKind.MeleeKills, 12)
        };

        // 每關被換掉的那一項
        private static readonly MissionKind[] Replaced =
        {
            MissionKind.Accuracy, MissionKind.LockdownDamage, MissionKind.Streak, MissionKind.Accuracy, MissionKind.Streak
        };

        public static List<MissionInfo> For(string levelId)
        {
            return For(levelId, HeroKits.Active);
        }

        /// <param name="kits">角色專屬戰鬥啟用時的任務。</param>
        public static List<MissionInfo> For(string levelId, bool kits)
        {
            var list = new List<MissionInfo>();
            foreach (MissionInfo mission in All)
            {
                if (mission.LevelId == levelId)
                {
                    list.Add(kits ? Swap(mission) : mission);
                }
            }

            return list;
        }

        private static MissionInfo Swap(MissionInfo mission)
        {
            for (int i = 0; i < KitVersion.Length; i++)
            {
                if (KitVersion[i].LevelId == mission.LevelId && Replaced[i] == mission.Kind)
                {
                    return KitVersion[i];
                }
            }

            return mission;
        }

        public static bool Done(SaveData save, MissionInfo mission)
        {
            return save != null && save.HasSeen(Key(mission));
        }

        public static int DoneCount(SaveData save, string levelId)
        {
            int count = 0;
            foreach (MissionInfo mission in For(levelId))
            {
                count += Done(save, mission) ? 1 : 0;
            }

            return count;
        }

        /// <summary>通關時呼叫：記錄並回傳這次新完成的任務。</summary>
        public static List<MissionInfo> Complete(SaveData save, string levelId, MissionStats stats)
        {
            var completed = new List<MissionInfo>();
            if (save == null || stats == null)
            {
                return completed;
            }

            foreach (MissionInfo mission in For(levelId))
            {
                if (!Done(save, mission) && mission.Met(stats))
                {
                    save.MarkSeen(Key(mission));
                    completed.Add(mission);
                }
            }

            return completed;
        }

        private static string Key(MissionInfo mission)
        {
            return "mission_" + mission.Id;
        }
    }
}
