using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>某一天的挑戰內容。</summary>
    public sealed class DailyPlan
    {
        /// <summary>日期，例如 20261224。</summary>
        public int Date;
        public string LevelId;
        public int Threat;
        public RunRule Rules;
    }

    /// <summary>
    /// 每日挑戰（FR-10.12），不需要網路：關卡、威脅等級（1–3）與兩項規則都由電腦的日期算出來，同一天每次都一樣；
    /// 怪物組合、守關者與強化選項也固定。只會抽到通關過的關卡，每天第一次通關給 3 個晶片。
    /// 每日挑戰不給威脅等級與規則的晶片，也不會開放更高的威脅等級；評級與時間照常記錄。
    /// 紀錄存在 SaveData.playerData.seen：daily_last（最近完成的日期）、daily_count（完成天數）。
    /// </summary>
    public static class DailyChallenge
    {
        public const int RewardChips = 3;
        public const int RuleCount = 2;
        public const int MaxThreat = 3;

        private const int Levels = 5;
        private const string LastKey = "daily_last";
        private const string CountKey = "daily_count";

        private static DailyPlan _pending;

        /// <summary>這一場的每日挑戰；一般關卡為 null。</summary>
        public static DailyPlan Current { get; private set; }

        public static bool Active
        {
            get { return Current != null; }
        }

        /// <summary>這一天的內容；還沒通關任何關卡時回傳 null。</summary>
        public static DailyPlan For(DateTime day, Func<string, bool> hasCleared)
        {
            int date = day.Year * 10000 + day.Month * 100 + day.Day;
            Func<int, int> random = Seeded(date);

            // 先抽完全部的亂數，再挑關卡：威脅與規則才不會因為進度不同而改變
            var order = new int[Levels];
            for (int i = 0; i < Levels; i++)
            {
                order[i] = i + 1;
            }

            for (int i = Levels - 1; i > 0; i--)
            {
                int j = random(i + 1);
                int swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }

            var plan = new DailyPlan { Date = date, Threat = 1 + random(MaxThreat) };
            int rule = random(RunRules.All.Length);
            for (int i = 0; i < RuleCount; i++)
            {
                plan.Rules |= RunRules.All[rule].Rule;
                rule = (rule + 1 + random(RunRules.All.Length - 1)) % RunRules.All.Length;
            }

            foreach (int level in order)
            {
                if (hasCleared != null && hasCleared("level" + level))
                {
                    plan.LevelId = "level" + level;
                    return plan;
                }
            }

            return null;
        }

        // ---------------- 流程 ----------------

        /// <summary>接下來進入這一關就是每日挑戰；重試時仍然有效，回到關卡選擇才取消。</summary>
        public static void Start(DailyPlan plan)
        {
            _pending = plan;
        }

        public static void Cancel()
        {
            _pending = null;
        }

        /// <summary>關卡開始時由 LevelManager 最先呼叫。</summary>
        public static void Begin(string levelId)
        {
            Current = Extras.Daily && Extras.Active && _pending != null && _pending.LevelId == levelId ? _pending : null;
            if (Current != null)
            {
                Debug.Log("[Daily] 每日挑戰 " + Current.Date + "：" + levelId + "，威脅 " + Current.Threat + "，" + RunRules.Names(Current.Rules));
            }
        }

        public static void End()
        {
            Current = null;
        }

        /// <summary>每日挑戰專用的亂數：同一天、同一個用途每次都相同。</summary>
        /// <param name="stream">用途編號，讓守關者與強化各用各的。</param>
        public static Func<int, int> Random(int stream)
        {
            return Seeded(Current.Date * 10 + stream);
        }

        /// <summary>自己的亂數產生器，結果不會因為 Unity 或 .NET 版本不同而改變。</summary>
        public static Func<int, int> Seeded(int seed)
        {
            unchecked
            {
                uint state = (uint)seed * 2654435761u ^ 0x9E3779B9u;
                state = state == 0u ? 1u : state;
                return max =>
                {
                    unchecked
                    {
                        state ^= state << 13;
                        state ^= state >> 17;
                        state ^= state << 5;
                        return (int)((state >> 8) % (uint)Mathf.Max(1, max));
                    }
                };
            }
        }

        // ---------------- 紀錄 ----------------

        /// <summary>這一天的獎勵已經領過。用「不早於」比較：把電腦日期往回調也不能重領。</summary>
        public static bool Done(SaveData save, int date)
        {
            return Read(save, LastKey) >= date;
        }

        public static int CompletedDays(SaveData save)
        {
            return Read(save, CountKey);
        }

        /// <summary>通關時呼叫，回傳獎勵晶片；同一天只有第一次有。</summary>
        public static int RecordClear(SaveData save)
        {
            if (save == null || Current == null || Done(save, Current.Date))
            {
                return 0;
            }

            int days = CompletedDays(save) + 1;
            if (save.playerData.seen == null)
            {
                save.playerData.seen = new Dictionary<string, int>();
            }

            save.playerData.seen[LastKey] = Current.Date;
            save.playerData.seen[CountKey] = days;
            return RewardChips;
        }

        private static int Read(SaveData save, string key)
        {
            int value;
            return save != null && save.playerData.seen != null && save.playerData.seen.TryGetValue(key, out value) ? value : 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _pending = null;
            Current = null;
        }
    }
}
