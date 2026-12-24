using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>進關前可以加上的規則，可複選。</summary>
    [Flags]
    public enum RunRule
    {
        None = 0,
        NoRepair = 1,
        FastBullets = 2,
        NoPerks = 4,
        FastMobs = 8,
        Fragile = 16
    }

    /// <summary>一項規則的說明與獎勵。</summary>
    public sealed class RuleInfo
    {
        public readonly RunRule Rule;
        public readonly string Id;
        public readonly string Name;
        public readonly string Text;
        public readonly int Chips;

        public RuleInfo(RunRule rule, string id, string name, string text, int chips)
        {
            Rule = rule;
            Id = id;
            Name = name;
            Text = text;
            Chips = chips;
        }
    }

    /// <summary>
    /// 挑戰規則（FR-10.11）。通關過的關卡，進關前可以加上任意幾項規則，和威脅等級一起生效。
    /// 每一關的每一項規則，第一次帶著它通關時給晶片，之後不再給，晶片才不會用不完。
    /// 領過的紀錄存在 SaveData.playerData.seen，鍵為 rule_{關卡 id}_{規則 id}。
    /// </summary>
    public static class RunRules
    {
        public const float BulletMultiplier = 1.25f;
        public const float MoveMultiplier = 1.2f;
        public const float DamageMultiplier = 1.5f;

        public static readonly RuleInfo[] All =
        {
            new RuleInfo(RunRule.NoRepair, "no_repair", "斷糧", "沒有修復包，擊敗守關者也不回血", 1),
            new RuleInfo(RunRule.FastBullets, "fast_bullets", "高速彈幕", "敵方子彈速度 +25%", 1),
            new RuleInfo(RunRule.NoPerks, "no_perks", "裸裝", "清完一區不能選強化", 1),
            new RuleInfo(RunRule.FastMobs, "fast_mobs", "暴走", "怪物與 Boss 移動 +20%", 1),
            new RuleInfo(RunRule.Fragile, "fragile", "脆弱", "受到的傷害 +50%", 2)
        };

        /// <summary>玩家勾選的規則；換場景後保留，關閉遊戲後清空。</summary>
        public static RunRule Selected { get; private set; }

        /// <summary>這一場的規則。不在關卡中時為 None。</summary>
        public static RunRule Current { get; private set; }

        public static bool Has(RunRule rule)
        {
            return (Current & rule) != 0;
        }

        public static float BulletSpeed
        {
            get { return Has(RunRule.FastBullets) ? BulletMultiplier : 1f; }
        }

        public static float MoveSpeed
        {
            get { return Has(RunRule.FastMobs) ? MoveMultiplier : 1f; }
        }

        /// <summary>玩家受到的傷害；沒有「脆弱」與輕鬆模式、也不在無盡模式後期時原樣傳回；至少 1。</summary>
        public static int ScaleDamage(int amount)
        {
            float scale = ArenaMode.DamageScale * EasyMode.DamageTaken * (Has(RunRule.Fragile) ? DamageMultiplier : 1f);
            return amount > 0 && !Mathf.Approximately(scale, 1f) ? Mathf.Max(1, Mathf.RoundToInt(amount * scale)) : amount;
        }

        public static void Toggle(RunRule rule)
        {
            Selected ^= rule;
        }

        public static void Select(RunRule rules)
        {
            Selected = rules;
        }

        /// <summary>進入這一關時實際生效的規則；還沒通關過的關卡不能加規則。</summary>
        public static RunRule For(SaveData save, string levelId)
        {
            return Extras.Rules && save != null && save.HasCleared(levelId) ? Selected : RunRule.None;
        }

        /// <summary>關卡開始時由 LevelManager 呼叫。</summary>
        /// <param name="daily">每日挑戰指定的規則；一般關卡為 null。</param>
        public static void Begin(string levelId, RunRule? daily)
        {
            Current = daily ?? (Extras.Active ? For(SaveSystem.Instance != null ? SaveSystem.Instance.Data : null, levelId) : RunRule.None);
            if (Current != RunRule.None)
            {
                Debug.Log("[Rules] 挑戰規則：" + Names(Current));
            }
        }

        public static void End()
        {
            Current = RunRule.None;
        }

        // ---------------- 獎勵 ----------------

        public static bool Claimed(SaveData save, string levelId, RuleInfo info)
        {
            return save != null && save.HasSeen(Key(levelId, info));
        }

        /// <summary>帶著 rules 通關這一關可以拿到的晶片（只算還沒領過的）。</summary>
        public static int Reward(SaveData save, string levelId, RunRule rules)
        {
            int chips = 0;
            foreach (RuleInfo info in All)
            {
                chips += (rules & info.Rule) != 0 && !Claimed(save, levelId, info) ? info.Chips : 0;
            }

            return chips;
        }

        /// <summary>通關時呼叫：回傳這次的晶片，並記錄已領。</summary>
        public static int RecordClear(SaveData save, string levelId)
        {
            int chips = Reward(save, levelId, Current);
            if (save != null)
            {
                foreach (RuleInfo info in All)
                {
                    if (Has(info.Rule))
                    {
                        save.MarkSeen(Key(levelId, info));
                    }
                }
            }

            return save != null ? chips : 0;
        }

        private static string Key(string levelId, RuleInfo info)
        {
            return "rule_" + levelId + "_" + info.Id;
        }

        // ---------------- 顯示 ----------------

        public static int Count(RunRule rules)
        {
            int count = 0;
            foreach (RuleInfo info in All)
            {
                count += (rules & info.Rule) != 0 ? 1 : 0;
            }

            return count;
        }

        /// <summary>規則名稱，用頓號隔開；沒有時為空字串。</summary>
        public static string Names(RunRule rules)
        {
            var names = new List<string>();
            foreach (RuleInfo info in All)
            {
                if ((rules & info.Rule) != 0)
                {
                    names.Add(info.Name);
                }
            }

            return string.Join("、", names.ToArray());
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Selected = RunRule.None;
            Current = RunRule.None;
        }
    }
}
