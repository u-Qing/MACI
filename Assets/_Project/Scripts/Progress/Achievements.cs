using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>一個成就：條件寫成「目前進度／目標」，達到目標就解鎖。</summary>
    public sealed class Achievement
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly int Goal;

        public Achievement(string id, string name, string description, int goal)
        {
            Id = id;
            Name = name;
            Description = description;
            Goal = goal;
        }
    }

    /// <summary>
    /// 成就（FR-9.8）。大部分從存檔就能算出進度；只有「單場」條件要看 LevelResult，達成後只記錄已解鎖。
    /// </summary>
    public static class Achievements
    {
        public const string Breaker = "breaker";
        public const string Untouched = "untouched";

        /// <summary>每個成就送的晶片（FR-10.10）。</summary>
        public const int RewardChips = 1;

        // 存檔中的值：1 = 已解鎖、還沒領晶片；2 = 已領。舊存檔全部是 1，讀檔後會補發一次
        private const int Rewarded = 2;

        public static readonly Achievement[] All =
        {
            new Achievement("first_kill", "第一個錯誤", "擊敗第一隻怪物", 1),
            new Achievement("clear_1", "橋上的缺口", "通關第一關", 1),
            new Achievement(Breaker, "拆解專家", "單場破壞 Boss 的全部部位並通關", 1),
            new Achievement(Untouched, "零接觸", "完全沒有受傷地通關任一關", 1),
            new Achievement("rank_s", "最高權限", "取得一個 S 評級", 1),
            new Achievement("rank_all_s", "系統管理員", "五關都取得 S 評級", 5),
            new Achievement("skill_basic", "基本配備", "同一名角色解鎖 6 個技能", 6),
            new Achievement("skill_all", "全副武裝", "一名角色解鎖全部 14 個技能", 14),
            new Achievement("kill_100", "清理行程", "累計擊敗 100 隻怪物", 100),
            new Achievement("kill_500", "大掃除", "累計擊敗 500 隻怪物", 500),
            new Achievement("bestiary", "威脅情資", "收錄全部 25 種怪物", 25),
            new Achievement("clear_5", "漏洞已修補", "擊敗 Root Genesis Behemoth", 1),
            new Achievement("all_heroes", "全員到齊", "開放全部四名角色", 4),
            new Achievement("melee_100", "近身處理", "用近戰擊敗 100 隻怪物", 100),
            new Achievement("four_keys", "四把鑰匙", "四名角色各通關一次", 4)
        };

        public static bool IsUnlocked(SaveData save, string id)
        {
            return save != null && save.playerData.achievements != null && save.playerData.achievements.ContainsKey(id);
        }

        public static int UnlockedCount(SaveData save)
        {
            int count = 0;
            foreach (Achievement item in All)
            {
                if (IsUnlocked(save, item.Id))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>目前進度，最多到 Goal。已解鎖的直接回傳 Goal。</summary>
        public static int Progress(SaveData save, Achievement item)
        {
            if (save == null)
            {
                return 0;
            }

            if (IsUnlocked(save, item.Id))
            {
                return item.Goal;
            }

            int value;
            switch (item.Id)
            {
                case "first_kill":
                case "kill_100":
                case "kill_500":
                    value = Bestiary.TotalKills(save);
                    break;
                case "bestiary":
                    value = Bestiary.Discovered(save);
                    break;
                case "clear_1":
                    value = save.HasCleared("level1") ? 1 : 0;
                    break;
                case "clear_5":
                    value = save.HasCleared("level5") ? 1 : 0;
                    break;
                case "rank_s":
                case "rank_all_s":
                    value = CountRankS(save);
                    break;
                case "skill_basic":
                case "skill_all":
                    value = HeroSkills.BestCount(save);
                    break;
                case "all_heroes":
                    value = KitRecords.HeroesUnlocked(save);
                    break;
                case "melee_100":
                    value = KitRecords.MeleeKills(save);
                    break;
                case "four_keys":
                    value = KitRecords.HeroesCleared(save);
                    break;
                default:
                    value = 0; // 單場條件，見 Evaluate
                    break;
            }

            return value < item.Goal ? value : item.Goal;
        }

        /// <summary>檢查並記錄新達成的成就。result 可以是 null（不是關卡結束時）。</summary>
        public static List<Achievement> Evaluate(SaveData save, LevelResult result)
        {
            var unlocked = new List<Achievement>();
            if (save == null)
            {
                return unlocked;
            }

            if (save.playerData.achievements == null)
            {
                save.playerData.achievements = new Dictionary<string, int>();
            }

            foreach (Achievement item in All)
            {
                if (IsUnlocked(save, item.Id))
                {
                    continue;
                }

                if (Progress(save, item) >= item.Goal || MeetsRun(item.Id, result))
                {
                    save.playerData.achievements[item.Id] = 1;
                    unlocked.Add(item);
                }
            }

            return unlocked;
        }

        /// <summary>把還沒領過的成就標成已領，回傳要發的晶片數。每個成就只會發一次。</summary>
        public static int ClaimRewards(SaveData save)
        {
            int chips = 0;
            if (save == null || save.playerData.achievements == null)
            {
                return chips;
            }

            foreach (Achievement item in All)
            {
                int state;
                if (save.playerData.achievements.TryGetValue(item.Id, out state) && state < Rewarded)
                {
                    save.playerData.achievements[item.Id] = Rewarded;
                    chips += RewardChips;
                }
            }

            return chips;
        }

        private static bool MeetsRun(string id, LevelResult result)
        {
            if (result == null || !result.Victory || result.Arena != ArenaKind.None)
            {
                return false;
            }

            switch (id)
            {
                case Breaker:
                    return result.TotalParts > 0 && result.PartsBroken >= result.TotalParts;
                case Untouched:
                    return result.DamageTaken == 0;
                default:
                    return false;
            }
        }

        private static int CountRankS(SaveData save)
        {
            int count = 0;
            for (int level = 1; level <= 5; level++)
            {
                Rank rank;
                if (save.TryGetBestRank("level" + level, out rank) && rank >= Rank.S)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
