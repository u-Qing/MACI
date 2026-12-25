using System;
using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>圖鑑的一筆資料。</summary>
    public sealed class BestiaryEntry
    {
        public readonly string Id;
        public readonly string Name;
        public readonly int Level;
        public readonly string Kind;
        public readonly int Hp;
        public readonly string Ability;
        public readonly string Counter;

        public BestiaryEntry(string id, string name, int level, string kind, int hp, string ability, string counter)
        {
            Id = id;
            Name = name;
            Level = level;
            Kind = kind;
            Hp = hp;
            Ability = ability;
            Counter = counter;
        }
    }

    /// <summary>
    /// 怪物圖鑑的內容（FR-9.7）：SRS §4.4 的 24 種怪物，加上擴充版的黃金票證偽造者共 25 種，能力與破解方式同 SDD §3.3、§3.4。
    /// 順序是關卡 1–5，每關依近戰、遠程、特化、菁英、Boss 排列。
    /// </summary>
    public static class Bestiary
    {
        public const string GuardianSuffix = "_guardian";

        public static readonly BestiaryEntry[] Entries =
        {
            new BestiaryEntry("trojan_horse", "特洛伊木馬", 1, "近戰", 30,
                "成群衝過來，碰到就受傷。",
                "邊退邊打，不要被包圍。"),
            new BestiaryEntry("packet_blocker", "阻斷封包獸", 1, "遠程", 20,
                "保持距離，直線發射子彈。",
                "側移就能躲開，優先清掉。"),
            new BestiaryEntry("phishing_packet", "釣魚包", 1, "特化", 60,
                "在你附近放假的登入畫面，踩到會受傷並反向操作 1.5 秒。",
                "繞開陷阱；擊敗本體後陷阱消失。"),
            new BestiaryEntry("overfit_phantom", "過擬合幻影", 1, "菁英", 150,
                "帶 2 個假分身，沿直線連衝 3 次。",
                "分身沒有影子；看到方向鎖定就往旁邊移。"),
            new BestiaryEntry("neuron_core", "神經元核心", 1, "Boss", 1500,
                "連射、扇形、環狀彈幕，還會沿你走過的路放電。大招「反向傳播」的電流會原路跑回來。",
                "先打壞部位。電流第一趟過後別站回線上；打掉三個節點會讓牠停住。"),
            new BestiaryEntry("zombie_process", "殭屍行程", 2, "近戰", 30,
                "數量很多，一起擠過來。",
                "往開闊處拉開，再回頭射擊。"),
            new BestiaryEntry("mitm_sniper", "中間人狙擊手", 2, "遠程", 20,
                "站得很遠，子彈速度快。",
                "看到蓄力就閃避，再衝過去。"),
            new BestiaryEntry("firewall_stalker", "防火牆穿透者", 2, "特化", 60,
                "站在遠程怪前面擋子彈，近距離會突刺。",
                "盾只擋正面：繞到側面，或用範圍技能。"),
            new BestiaryEntry("deadlock_stalker", "無限迴圈死鎖", 2, "菁英", 150,
                "束縛光束命中後，定身 1.2 秒。",
                "光束變亮時閃避；被定身就按 Space 掙脫。"),
            new BestiaryEntry("ransom_mother", "加密勒索母體", 2, "Boss", 1500,
                "彈幕更密，會鎖住你身旁的掩體。大招「勒索加密」會鎖住你的技能。",
                "離開上鎖的掩體；閃避穿過波，被鎖就打掉金鑰解鎖。"),
            new BestiaryEntry("null_pointer", "野蠻指標錯誤", 3, "近戰", 30,
                "靠近後開始倒數，0.55 秒後自爆。",
                "看到警示圈馬上離開，或在遠處先擊敗。"),
            new BestiaryEntry("hash_specter", "雜湊干擾器", 3, "遠程", 20,
                "一次兩顆子彈，飛到一半會交叉。",
                "不要站在交叉點。"),
            new BestiaryEntry("nat_phantom", "位址轉換幽靈", 3, "特化", 60,
                "有 2 個分身，每 5 秒和隊友交換位置。",
                "有影子的才是本體。"),
            new BestiaryEntry("root_ghost", "Root 幽靈", 3, "菁英", 150,
                "存活 12 秒後升級，開始發射雷射。",
                "登場後 12 秒內優先擊敗。"),
            new BestiaryEntry("byzantine_core", "拜占庭崩解體", 3, "Boss", 1800,
                "召喚 2 個假分身，會射沒有傷害的假子彈。大招「共識投票」轟炸得兩票的區域。",
                "有影子的是本體；離開兩票的區域，或打倒投錯票的分身。"),
            new BestiaryEntry("zero_day", "零日突擊兵", 4, "近戰", 30,
                "隱形接近，3 公尺左右突然現身突刺。",
                "看地上的影子。"),
            new BestiaryEntry("adversarial_sniper", "對抗性擾動狙擊手", 4, "遠程", 20,
                "子彈命中後，技能冷卻多 1.5 秒。",
                "用閃避或防禦技能擋掉。"),
            new BestiaryEntry("logic_bomb", "邏輯炸彈引爆者", 4, "特化", 60,
                "不會移動，9 秒後大範圍爆炸。",
                "先打它，來不及就跑出圓圈。"),
            new BestiaryEntry("apt_stalker", "APT 幽靈特工", 4, "菁英", 150,
                "隱形跟著你，在你腳下放磁場。",
                "不要停下來；打中後會現形 1 秒。"),
            new BestiaryEntry("quantum_mother", "後量子奇點母體", 4, "Boss", 2100,
                "張開整圈護盾，最多 7 秒。大招「事件視界」用黑洞拉你，並吃掉子彈。",
                "集中火力破盾；黑洞出現時停火，吃得越少爆得越少。"),
            new BestiaryEntry("replicating_worm", "自我複製蠕蟲", 5, "近戰", 30,
                "每 5 秒複製一隻小蠕蟲。",
                "優先打大隻的，小的不會再複製。"),
            new BestiaryEntry("sentinel", "自主防衛巡弋者", 5, "遠程", 20,
                "瞄準線鎖定後，發射雷射。",
                "瞄準線變亮的瞬間閃避。"),
            new BestiaryEntry("garbage_collector", "核心垃圾回收器", 5, "特化", 60,
                "走過的地方會留下危害區。",
                "拉開距離，別讓它繞過你的退路。"),
            new BestiaryEntry("golden_ticket_forger", "黃金票證偽造者", 5, "菁英", 150,
                "發金色票證給 2 隻隊友，讓牠們受傷減半、跑得更快。",
                "沿著金線找到牠先打倒，票證立刻失效；蓄力時打中可以打斷。"),
            new BestiaryEntry("root_genesis", "Root Genesis Behemoth", 5, "Boss", 2700,
                "剩 75%、50%、25% 血量時召喚怪物。大招「rm -rf /」會刪除部分地板。",
                "看到紅格就跑到「受保護」的格子；擊敗 Boss 就通關。")
        };

        /// <summary>守關者算在原本的 Boss 上。</summary>
        public static string Normalize(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return string.Empty;
            }

            return id.EndsWith(GuardianSuffix, StringComparison.Ordinal) ? id.Substring(0, id.Length - GuardianSuffix.Length) : id;
        }

        /// <summary>找不到時回傳 null（例如測試用的怪物）。</summary>
        public static BestiaryEntry Find(string id)
        {
            string key = Normalize(id);
            foreach (BestiaryEntry entry in Entries)
            {
                if (entry.Id == key)
                {
                    return entry;
                }
            }

            return null;
        }

        public static int Kills(SaveData save, string id)
        {
            int count;
            return save != null && save.playerData.kills != null && save.playerData.kills.TryGetValue(id, out count) ? count : 0;
        }

        /// <summary>記錄一次擊敗；不在圖鑑裡的怪物不記錄。</summary>
        public static bool Record(SaveData save, string id)
        {
            BestiaryEntry entry = Find(id);
            if (save == null || entry == null)
            {
                return false;
            }

            if (save.playerData.kills == null)
            {
                save.playerData.kills = new Dictionary<string, int>();
            }

            save.playerData.kills[entry.Id] = Kills(save, entry.Id) + 1;
            return true;
        }

        /// <summary>已收錄（至少擊敗一次）的種類數。</summary>
        public static int Discovered(SaveData save)
        {
            int count = 0;
            foreach (BestiaryEntry entry in Entries)
            {
                if (Kills(save, entry.Id) > 0)
                {
                    count++;
                }
            }

            return count;
        }

        public static int TotalKills(SaveData save)
        {
            int total = 0;
            foreach (BestiaryEntry entry in Entries)
            {
                total += Kills(save, entry.Id);
            }

            return total;
        }
    }
}
