using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>技能樹的七欄，由左到右。</summary>
    public enum SkillRow
    {
        Q,
        E,
        R,
        Melee,
        Passive1,
        Passive2,
        Passive3
    }

    /// <summary>升級時變強的是哪一項：Damage 每級傷害 +25%、Cooldown 每級冷卻 −10%、Bonus 每級加成 +50%、None 沒有等級。</summary>
    public enum SkillGrowth
    {
        None,
        Damage,
        Cooldown,
        Bonus
    }

    /// <summary>角色技能樹的一格。Node 給 SkillSystem 用（花費、前置、晶片），其餘是角色技能才有的資料。</summary>
    public sealed class HeroSkill
    {
        public readonly string HeroId;
        public readonly SkillRow Row;
        public readonly SkillGrowth Growth;

        /// <summary>升級後的說明，{0} 換成數值；空字串表示只顯示冷卻或原本的說明。</summary>
        public readonly string Format;

        /// <summary>顯示時把數值乘上多少（百分比是 100）。</summary>
        public readonly float Scale;

        public readonly SkillNodeData Node;

        public HeroSkill(string heroId, SkillRow row, SkillGrowth growth, string format, float scale, SkillNodeData node)
        {
            HeroId = heroId;
            Row = row;
            Growth = growth;
            Format = format;
            Scale = scale;
            Node = node;
        }

        /// <summary>要先解鎖同一欄的基礎技能。</summary>
        public bool Advanced
        {
            get { return Node.prerequisite != null; }
        }
    }

    /// <summary>
    /// 四名角色各自的技能樹（FR-12.3）：每人 7 欄，每欄一個基礎、一個進階，合計 460 核心。
    /// 內容寫在程式裡，不需要重建資料；id 以角色名稱開頭，和舊的 skill_* 分開，存檔格式不變。
    /// </summary>
    public static class HeroSkills
    {
        /// <summary>舊的共用技能的 id 開頭；啟用角色技能後全部退還。</summary>
        public const string OldPrefix = "skill_";

        /// <summary>每名角色的技能數。</summary>
        public const int PerHero = 14;

        private static readonly List<HeroSkill> Skills = new List<HeroSkill>();
        private static readonly List<SkillNodeData> Nodes = new List<SkillNodeData>();
        private static readonly Dictionary<string, HeroSkill> ById = new Dictionary<string, HeroSkill>();
        private static readonly Dictionary<string, List<SkillNodeData>> ByHero = new Dictionary<string, List<SkillNodeData>>();

        /// <summary>四名角色的全部技能。</summary>
        public static IReadOnlyList<HeroSkill> All
        {
            get
            {
                Build();
                return Skills;
            }
        }

        public static IList<SkillNodeData> AllNodes
        {
            get
            {
                Build();
                return Nodes;
            }
        }

        public static IList<SkillNodeData> NodesOf(Hero hero)
        {
            Build();
            List<SkillNodeData> list;
            return hero != null && ByHero.TryGetValue(hero.Id, out list) ? list : new List<SkillNodeData>();
        }

        /// <summary>找不到時回傳 null。</summary>
        public static HeroSkill Find(string id)
        {
            Build();
            HeroSkill skill;
            return !string.IsNullOrEmpty(id) && ById.TryGetValue(id, out skill) ? skill : null;
        }

        public static SkillNodeData Node(string id)
        {
            HeroSkill skill = Find(id);
            return skill != null ? skill.Node : null;
        }

        // ---------------- 等級 ----------------

        public static float Value(SkillNodeData node, int level)
        {
            HeroSkill skill = node != null ? Find(node.id) : null;
            if (skill == null)
            {
                return 0f;
            }

            int extra = Mathf.Max(0, level - 1);
            switch (skill.Growth)
            {
                case SkillGrowth.Damage:
                    return node.value * (1f + 0.25f * extra);
                case SkillGrowth.Bonus:
                    return node.value * (1f + 0.5f * extra);
                default:
                    return node.value;
            }
        }

        public static float Cooldown(SkillNodeData node, int level)
        {
            HeroSkill skill = node != null ? Find(node.id) : null;
            if (skill == null)
            {
                return 0f;
            }

            return skill.Growth == SkillGrowth.Cooldown ? node.cooldown * (1f - 0.1f * Mathf.Max(0, level - 1)) : node.cooldown;
        }

        /// <summary>升到 level 之後的效果說明。</summary>
        public static string Describe(SkillNodeData node, int level)
        {
            HeroSkill skill = node != null ? Find(node.id) : null;
            if (skill == null)
            {
                return string.Empty;
            }

            if (skill.Growth == SkillGrowth.Cooldown)
            {
                return "冷卻 " + Cooldown(node, level).ToString("0.#") + " 秒";
            }

            if (skill.Growth == SkillGrowth.Damage)
            {
                return string.Format(skill.Format, Mathf.RoundToInt(Value(node, level)));
            }

            return skill.Format.Length > 0 ? string.Format(skill.Format, (Value(node, level) * skill.Scale).ToString("0.###")) : node.description;
        }

        // ---------------- 退還 ----------------

        public static bool IsOld(string id)
        {
            return id != null && id.StartsWith(OldPrefix, StringComparison.Ordinal);
        }

        /// <summary>這個角色解鎖了幾個技能。</summary>
        public static int CountUnlocked(SaveData save, Hero hero)
        {
            int count = 0;
            foreach (SkillNodeData node in NodesOf(hero))
            {
                int level;
                if (save != null && save.playerData.unlockedSkills != null &&
                    save.playerData.unlockedSkills.TryGetValue(node.id, out level) && level > 0)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>解鎖最多的那名角色解鎖了幾個（成就用）。</summary>
        public static int BestCount(SaveData save)
        {
            int best = 0;
            foreach (Hero hero in HeroRoster.All)
            {
                best = Mathf.Max(best, CountUnlocked(save, hero));
            }

            return best;
        }

        /// <summary>
        /// 取消符合條件的技能，算出花掉的核心與晶片（全額）。只改 unlockedSkills，核心與晶片由呼叫端發還。
        /// 找不到資料的 id 保留不動，避免算錯。沒有可以取消的技能時回傳 false。
        /// </summary>
        public static bool Refund(SaveData save, Func<string, bool> match, Func<string, SkillNodeData> find, out int cores, out int chips)
        {
            cores = 0;
            chips = 0;
            if (save == null || save.playerData.unlockedSkills == null)
            {
                return false;
            }

            var removed = new List<string>();
            foreach (KeyValuePair<string, int> pair in save.playerData.unlockedSkills)
            {
                SkillNodeData node = match(pair.Key) ? find(pair.Key) : null;
                if (node == null)
                {
                    continue;
                }

                removed.Add(pair.Key);
                if (pair.Value <= 0)
                {
                    continue;
                }

                cores += node.cost;
                for (int level = 1; level < pair.Value; level++)
                {
                    chips += SkillRules.UpgradeCost(node, level);
                }
            }

            foreach (string id in removed)
            {
                save.playerData.unlockedSkills.Remove(id);
            }

            return removed.Count > 0;
        }

        // ---------------- 內容 ----------------

        private static void Build()
        {
            if (Skills.Count > 0 && Skills[0].Node != null)
            {
                return;
            }

            Skills.Clear();
            Nodes.Clear();
            ById.Clear();
            ByHero.Clear();
            // 特務
            Add("agent", SkillRow.Q, "agent_pulse", "衝擊波", 20, "周圍半徑 3，傷害 30", SkillGrowth.Damage, 30f, 5f, "傷害 {0}", 1f);
            Add("agent", SkillRow.Q, "agent_pulse2", "餘震", 40, "0.6 秒後再震一次，傷害一半", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("agent", SkillRow.E, "agent_shield", "電磁護盾", 30, "吸收 30 傷害，3 秒", SkillGrowth.Cooldown, 30f, 8f, "", 1f);
            Add("agent", SkillRow.E, "agent_shield2", "回授", 40, "護盾結束時，剩下的一半變成 HP", SkillGrowth.None, 0.5f, 0f, "", 1f);
            Add("agent", SkillRow.R, "agent_overload", "過載", 40, "射速 ×1.5，5 秒", SkillGrowth.Cooldown, 1.5f, 15f, "", 1f);
            Add("agent", SkillRow.R, "agent_overload2", "超頻核心", 40, "多 1 秒，期間每 3 發就有同步彈", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("agent", SkillRow.Melee, "agent_boost", "方塊增幅", 20, "近戰傷害 +30%", SkillGrowth.Bonus, 0.3f, 0f, "近戰傷害 +{0}%", 100f);
            Add("agent", SkillRow.Melee, "agent_rebuild", "方塊重組", 40, "第三下留下小接管場 1.5 秒，減速 30%", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("agent", SkillRow.Passive1, "agent_armor", "裝甲強化", 20, "最大 HP +20", SkillGrowth.Bonus, 20f, 0f, "最大 HP +{0}", 1f);
            Add("agent", SkillRow.Passive1, "agent_backup", "應急電源", 40, "每關一次：致命傷留 1 HP，無敵 1.5 秒", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("agent", SkillRow.Passive2, "agent_power", "能量加速", 30, "所有傷害 +20%", SkillGrowth.Bonus, 0.2f, 0f, "所有傷害 +{0}%", 100f);
            Add("agent", SkillRow.Passive2, "agent_sync", "同步率", 40, "同步彈傷害由 1.5 倍變 2 倍", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("agent", SkillRow.Passive3, "agent_magnet", "磁吸模組", 20, "拾取範圍 ×2", SkillGrowth.Bonus, 1f, 0f, "拾取範圍 +{0}%", 100f);
            Add("agent", SkillRow.Passive3, "agent_harvest", "資料回收", 40, "每撿 5 個核心，所有冷卻 −1 秒", SkillGrowth.None, 0f, 0f, "", 1f);
            // 幻影
            Add("phantom", SkillRow.Q, "phantom_blades", "殘影飛刃", 20, "3 枚會追蹤的飛刃，各 14 傷害", SkillGrowth.Damage, 14f, 6f, "每枚傷害 {0}", 1f);
            Add("phantom", SkillRow.Q, "phantom_chain", "連鎖漏洞", 40, "飛刃擊敗怪物時再生 1 枚，最多 2 枚", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("phantom", SkillRow.E, "phantom_phase", "相位閃", 30, "1.2 秒不會受傷、移速 +40%，不能攻擊", SkillGrowth.Cooldown, 1.2f, 10f, "", 1f);
            Add("phantom", SkillRow.E, "phantom_phase2", "相位反擊", 40, "結束時震開半徑 2.5、傷害 25，並進入反擊狀態", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("phantom", SkillRow.R, "phantom_copy", "複製貼上", 40, "2 個分身跟著射擊 5 秒，傷害各 30%", SkillGrowth.Cooldown, 0.3f, 18f, "", 1f);
            Add("phantom", SkillRow.R, "phantom_copy2", "版本更新", 40, "分身變成 3 個", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("phantom", SkillRow.Melee, "phantom_combo", "連環踢", 20, "近戰速度 +20%", SkillGrowth.Bonus, 0.2f, 0f, "近戰速度 +{0}%", 100f);
            Add("phantom", SkillRow.Melee, "phantom_return", "踢回去", 40, "踢到的敵方子彈會飛回去，每發 12 傷害", SkillGrowth.None, 12f, 0f, "", 1f);
            Add("phantom", SkillRow.Passive1, "phantom_leg", "數據義足", 20, "移動速度 +10%", SkillGrowth.Bonus, 0.1f, 0f, "移動速度 +{0}%", 100f);
            Add("phantom", SkillRow.Passive1, "phantom_slide", "滑行", 40, "閃避後 1 秒移速再 +25%", SkillGrowth.Bonus, 0.25f, 0f, "閃避後 1 秒移速再 +{0}%", 100f);
            Add("phantom", SkillRow.Passive2, "phantom_timing", "抓時機", 20, "精準閃避的判定時間 +0.05 秒", SkillGrowth.Bonus, 0.05f, 0f, "判定時間 +{0} 秒", 1f);
            Add("phantom", SkillRow.Passive2, "phantom_streak", "連續破解", 40, "精準閃避成功後，閃避立刻可以再用", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("phantom", SkillRow.Passive3, "phantom_scan", "弱點掃描", 30, "12% 機率造成 2 倍傷害", SkillGrowth.Bonus, 0.12f, 0f, "{0}% 機率造成 2 倍傷害", 100f);
            Add("phantom", SkillRow.Passive3, "phantom_decrypt", "解密完成", 40, "打出 2 倍傷害時，Q、E、R 冷卻 −0.2 秒", SkillGrowth.None, 0f, 0f, "", 1f);
            // 破壁者
            Add("breaker", SkillRow.Q, "breaker_quake", "震地", 20, "周圍半徑 3.5，傷害 45，小怪暈 0.6 秒", SkillGrowth.Damage, 45f, 7f, "傷害 {0}", 1f);
            Add("breaker", SkillRow.Q, "breaker_crack", "裂縫", 40, "地面裂開 2.5 秒，每秒 12 傷害", SkillGrowth.None, 12f, 0f, "", 1f);
            Add("breaker", SkillRow.E, "breaker_door", "防火門", 30, "前方立一道門擋子彈，耐久 60、5 秒", SkillGrowth.Cooldown, 60f, 12f, "", 1f);
            Add("breaker", SkillRow.E, "breaker_reflect", "反彈", 40, "擋下的子彈有一半會彈回去，每發 8 傷害", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("breaker", SkillRow.R, "breaker_repair", "搶修模式", 40, "6 秒內受傷 −40%，每秒回 3 HP", SkillGrowth.Cooldown, 0.4f, 20f, "", 1f);
            Add("breaker", SkillRow.R, "breaker_overtime", "加班", 40, "期間散彈多 2 顆", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("breaker", SkillRow.Melee, "breaker_reach", "加長劍身", 20, "近戰範圍 +0.6", SkillGrowth.Bonus, 0.6f, 0f, "近戰範圍 +{0}", 1f);
            Add("breaker", SkillRow.Melee, "breaker_heavyslash", "蓄力斬", 40, "按住 0.8 秒放開：半徑 3.5，傷害 120", SkillGrowth.None, 120f, 0f, "", 1f);
            Add("breaker", SkillRow.Passive1, "breaker_vest", "厚背心", 20, "最大 HP +30", SkillGrowth.Bonus, 30f, 0f, "最大 HP +{0}", 1f);
            Add("breaker", SkillRow.Passive1, "breaker_rage", "越戰越勇", 40, "HP 低於一半時傷害 +20%", SkillGrowth.Bonus, 0.2f, 0f, "HP 低於一半時傷害 +{0}%", 100f);
            Add("breaker", SkillRow.Passive2, "breaker_shotgun", "散彈改裝", 30, "散彈每顆傷害由 6 變 8", SkillGrowth.Bonus, 2f, 0f, "散彈每顆傷害 +{0}", 1f);
            Add("breaker", SkillRow.Passive2, "breaker_close", "貼臉", 40, "距離 3 以內傷害 +25%", SkillGrowth.Bonus, 0.25f, 0f, "距離 3 以內傷害 +{0}%", 100f);
            Add("breaker", SkillRow.Passive3, "breaker_heavy", "重量級", 20, "推開距離 +50%，自己不會被推動", SkillGrowth.Bonus, 0.5f, 0f, "推開距離 +{0}%", 100f);
            Add("breaker", SkillRow.Passive3, "breaker_demolish", "拆除專家", 40, "對護盾與 Boss 部位傷害 +30%", SkillGrowth.Bonus, 0.3f, 0f, "對護盾與部位傷害 +{0}%", 100f);
            // 獵手
            Add("hunter", SkillRow.Q, "hunter_pierce", "穿甲彈", 20, "下一發傷害 90，打穿所有小怪和護盾", SkillGrowth.Damage, 90f, 7f, "傷害 {0}", 1f);
            Add("hunter", SkillRow.Q, "hunter_pierce2", "二次穿透", 40, "每打穿一隻傷害 +20%，最多 +60%", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("hunter", SkillRow.E, "hunter_spin", "迴旋刀", 30, "周圍半徑 2.2，傷害 35，並往後跳 3", SkillGrowth.Cooldown, 35f, 9f, "", 1f);
            Add("hunter", SkillRow.E, "hunter_bleed", "見血", 40, "被砍中的敵人減速 50%，2 秒", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("hunter", SkillRow.R, "hunter_trace", "日誌追蹤", 40, "標記畫面內所有敵人 6 秒，傷害 +20%", SkillGrowth.Cooldown, 0.2f, 18f, "", 1f);
            Add("hunter", SkillRow.R, "hunter_clear", "清單歸零", 40, "每擊敗一隻被標記的，所有冷卻 −1.5 秒", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("hunter", SkillRow.Melee, "hunter_whet", "磨刀", 20, "近戰傷害 +30%", SkillGrowth.Bonus, 0.3f, 0f, "近戰傷害 +{0}%", 100f);
            Add("hunter", SkillRow.Melee, "hunter_execute", "處決", 40, "HP 低於 30% 的小怪直接擊敗；Boss 傷害加成變 +80%", SkillGrowth.None, 0f, 0f, "", 1f);
            Add("hunter", SkillRow.Passive1, "hunter_scope", "長焦鏡", 20, "射程 +20%，子彈速度 +15%", SkillGrowth.Bonus, 0.2f, 0f, "射程 +{0}%，子彈速度 +15%", 100f);
            Add("hunter", SkillRow.Passive1, "hunter_far", "遠距獵殺", 40, "距離 9 以上傷害 +20%", SkillGrowth.Bonus, 0.2f, 0f, "距離 9 以上傷害 +{0}%", 100f);
            Add("hunter", SkillRow.Passive2, "hunter_breath", "呼吸法", 30, "瞄準彈的等待由 1.2 秒變 1 秒", SkillGrowth.Bonus, 0.2f, 0f, "瞄準彈的等待 −{0} 秒", 1f);
            Add("hunter", SkillRow.Passive2, "hunter_still", "靜止", 40, "站定 0.5 秒後，受到的傷害 −15%", SkillGrowth.Bonus, 0.15f, 0f, "站定 0.5 秒後受傷 −{0}%", 100f);
            Add("hunter", SkillRow.Passive3, "hunter_reconnect", "斷線重連", 20, "受傷後 1 秒移速 +20%，小怪暫時找不到你", SkillGrowth.Bonus, 0.2f, 0f, "受傷後 1 秒移速 +{0}%", 100f);
            Add("hunter", SkillRow.Passive3, "hunter_restore", "備份還原", 40, "每關一次：HP 低於 30% 時回復 25", SkillGrowth.None, 25f, 0f, "", 1f);
        }

        /// <summary>同一個角色同一欄的第二個就是進階，前置是第一個。</summary>
        private static void Add(string hero, SkillRow row, string id, string name, int cost, string text, SkillGrowth growth, float value,
            float cooldown, string format, float scale)
        {
            var node = ScriptableObject.CreateInstance<SkillNodeData>();
            node.hideFlags = HideFlags.HideAndDontSave;
            node.name = id;
            node.id = id;
            node.displayName = name;
            node.description = text;
            node.type = cooldown > 0f ? SkillType.Active : SkillType.Passive;
            node.effect = SkillEffect.Kit;
            node.slot = row <= SkillRow.R ? (int)row : 0;
            node.cost = cost;
            node.cooldown = cooldown;
            node.value = value;
            node.duration = 0f;
            node.radius = 0f;
            node.levelChipCosts = growth == SkillGrowth.None ? new int[0] : new[] { 2, 4 };
            foreach (HeroSkill other in Skills)
            {
                if (other.HeroId == hero && other.Row == row)
                {
                    node.prerequisite = other.Node;
                }
            }

            var skill = new HeroSkill(hero, row, growth, format, scale, node);
            Skills.Add(skill);
            Nodes.Add(node);
            ById[id] = skill;
            List<SkillNodeData> list;
            if (!ByHero.TryGetValue(hero, out list))
            {
                list = new List<SkillNodeData>();
                ByHero[hero] = list;
            }

            list.Add(node);
        }
    }
}
