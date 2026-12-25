using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>
    /// 角色專屬戰鬥啟用時的三選一強化（FR-12.5）：原本 12 個（「淨化衝擊波」改成適用所有角色的「淨化」），
    /// 加上共用的「近身搏鬥」與每名角色 2 個。抽選規則仍是 PerkRules。
    /// </summary>
    public static class KitPerks
    {
        private static readonly Perk Purge = new Perk(PerkRules.Purge, "淨化", PerkKind.Skill, "Q 會清掉範圍內或經過路線上的敵方子彈", string.Empty,
            "skill_shockwave", 0, m => m.PurgeBullets = true);

        private static readonly Perk Brawl = new Perk("kit_brawl", "近身搏鬥", PerkKind.Attack, "近戰傷害 +40%", "每發子彈傷害 −10%", "breaker_melee", 0, m =>
        {
            m.MeleeDamage *= 1.4f;
            m.BulletDamage *= 0.9f;
        });

        private static readonly Dictionary<string, Perk[]> Own = new Dictionary<string, Perk[]>
        {
            {
                "agent", new[]
                {
                    Flag("kit_double_override", "雙重權限", "權限接管可以存 2 次", "agent_override", KitPerk.DoubleOverride),
                    Flag("kit_high_sync", "高頻同步", "每 4 發就有同步彈", "agent_sync", KitPerk.HighSync)
                }
            },
            {
                "phantom", new[]
                {
                    Flag("kit_ghost_packet", "幽靈封包", "分身的爆炸傷害加倍，半徑 +1", "phantom_copy", KitPerk.GhostPacket),
                    new Perk("kit_shortcut", "抄捷徑", PerkKind.Skill, "「後門」的冷卻縮短 30%", string.Empty, "phantom_backdoor", 0, m => m.ExclusiveCooldown *= 0.7f)
                }
            },
            {
                "breaker", new[]
                {
                    Flag("kit_double_door", "雙開門", "「開門」多衝 3 單位，途中會往準星轉彎一次", "breaker_open", KitPerk.DoubleDoor),
                    new Perk("kit_heavy_sword", "重劍", PerkKind.Attack, "近戰傷害 +50%", "揮劍慢 20%", "breaker_heavyslash", 0, m =>
                    {
                        m.MeleeDamage *= 1.5f;
                        m.MeleeSpeed *= 0.8f;
                    })
                }
            },
            {
                "hunter", new[]
                {
                    Flag("kit_double_lock", "雙重鎖定", "可以同時鎖定 2 個目標", "hunter_lock", KitPerk.DoubleLock),
                    Flag("kit_cold_shot", "冷槍", "瞄準彈擊敗怪物後，下一發也是瞄準彈", "hunter_scope", KitPerk.ColdShot)
                }
            }
        };

        private static Perk Flag(string id, string name, string text, string icon, KitPerk perk)
        {
            return new Perk(id, name, PerkKind.Skill, text, string.Empty, icon, 0, m => m.KitPerks |= perk);
        }

        /// <summary>這名角色可以抽到的所有強化。</summary>
        public static List<Perk> For(Hero hero)
        {
            var list = new List<Perk>();
            foreach (Perk perk in PerkRules.All)
            {
                list.Add(perk.Id == PerkRules.Purge ? Purge : perk);
            }

            list.Add(Brawl);
            Perk[] own;
            if (hero != null && Own.TryGetValue(hero.Id, out own))
            {
                list.AddRange(own);
            }

            return list;
        }
    }
}
