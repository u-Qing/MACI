using System;
using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>抽選時的玩家狀態，用來排除選了也沒用的強化。</summary>
    public struct PerkContext
    {
        public float HpRatio;
        public bool HasActiveSkill;
        public bool HasShockwave;
        public bool CanCounter;
    }

    /// <summary>三選一強化的清單與抽選（FR-10.2，純函式）。</summary>
    public static class PerkRules
    {
        public const int Choices = 3;
        public const string Repair = "repair";
        public const string Counter = "counter";
        public const string Cooldown = "cooldown";
        public const string Purge = "purge";

        /// <summary>HP 低於這個比例時，三個選項裡一定有緊急修復。</summary>
        public const float LowHp = 0.5f;

        /// <summary>HP 高於這個比例時，不會出現緊急修復。</summary>
        public const float HealthyHp = 0.85f;

        public static readonly Perk[] All =
        {
            new Perk("heavy", "重型彈", PerkKind.Attack, "每發傷害 +70%，子彈也變大", "射速 −35%", "skill_power", 0, m =>
            {
                m.BulletDamage *= 1.7f;
                m.FireRate *= 0.65f;
                m.BulletSize *= 1.5f;
            }),
            new Perk("rapid", "速射", PerkKind.Attack, "射速 +40%", "每發傷害 −20%", "skill_rapid", 0, m =>
            {
                m.FireRate *= 1.4f;
                m.BulletDamage *= 0.8f;
            }),
            new Perk("split", "散射彈", PerkKind.Attack, "左右各多射一發側彈，越近打中越多", "主彈傷害 −20%", "skill_aftershock", 0, m =>
            {
                m.SideShots += 1;
                m.SideDamage = 0.4f;
                m.BulletDamage *= 0.8f;
            }),
            new Perk("pierce", "穿透彈", PerkKind.Attack, "子彈可以打穿一隻小怪", "每發傷害 −10%", "skill_overclock", 0, m =>
            {
                m.Pierce += 1;
                m.BulletDamage *= 0.9f;
            }),
            new Perk("glass", "玻璃大砲", PerkKind.Attack, "傷害 +30%", "受到的傷害 +30%", "skill_overload", 0, m =>
            {
                m.Damage *= 1.3f;
                m.DamageTaken *= 1.3f;
            }),
            new Perk("armor", "厚裝甲", PerkKind.Survival, "受到的傷害 −25%", "移動 −8%", "skill_armor", 0, m =>
            {
                m.DamageTaken *= 0.75f;
                m.MoveSpeed *= 0.92f;
            }),
            new Perk(Repair, "緊急修復", PerkKind.Survival, "立刻回復 40 HP", string.Empty, "skill_nanites", 40, null),
            new Perk("dash", "快速閃避", PerkKind.Technique, "閃避冷卻縮短 30%", string.Empty, "skill_light", 0, m => m.DodgeCooldown *= 0.7f),
            new Perk(Counter, "反擊強化", PerkKind.Technique, "精準閃避後的傷害加成變成 +100%，時間延長為 3 秒", string.Empty, "skill_shield", 0, m =>
            {
                m.CounterDamage = 2f;
                m.CounterSeconds = 3f;
            }),
            new Perk(Cooldown, "冷卻優化", PerkKind.Skill, "Q、E、R 的冷卻縮短 25%", string.Empty, "skill_barrier", 0, m => m.SkillCooldown *= 0.75f),
            new Perk(Purge, "淨化衝擊波", PerkKind.Skill, "Q 會同時清掉範圍內的敵方子彈", string.Empty, "skill_shockwave", 0, m => m.PurgeBullets = true),
            new Perk("harvest", "資料收割", PerkKind.Reward, "通關時多得 2 個晶片", "這一場傷害 −10%", "skill_magnet", 0, m =>
            {
                m.BonusChips += 2;
                m.Damage *= 0.9f;
            })
        };

        /// <summary>這個強化現在選了有沒有用。</summary>
        public static bool Allowed(Perk perk, PerkContext context)
        {
            switch (perk.Id)
            {
                case Repair:
                    return context.HpRatio < HealthyHp;
                case Counter:
                    return context.CanCounter;
                case Cooldown:
                    return context.HasActiveSkill;
                case Purge:
                    return context.HasShockwave;
                default:
                    return true;
            }
        }

        /// <summary>抽出最多 count 個不重複的強化；拿過的不再出現，只有緊急修復可以重複拿。</summary>
        /// <param name="random">傳入上限 n，回傳 0 到 n−1 的亂數。</param>
        public static List<Perk> Draw(IList<Perk> all, ICollection<Perk> taken, PerkContext context, int count, Func<int, int> random)
        {
            var pool = new List<Perk>();
            Perk repair = null;
            foreach (Perk perk in all)
            {
                if (!Allowed(perk, context) || (perk.Id != Repair && taken != null && taken.Contains(perk)))
                {
                    continue;
                }

                pool.Add(perk);
                if (perk.Id == Repair)
                {
                    repair = perk;
                }
            }

            var result = new List<Perk>();
            if (repair != null && context.HpRatio < LowHp && count > 0)
            {
                result.Add(repair);
                pool.Remove(repair);
            }

            while (result.Count < count && pool.Count > 0)
            {
                int index = random(pool.Count);
                result.Add(pool[index]);
                pool.RemoveAt(index);
            }

            if (result.Count > 1 && result[0] == repair)
            {
                int target = random(result.Count); // 緊急修復不要永遠在最左邊
                result[0] = result[target];
                result[target] = repair;
            }

            return result;
        }
    }
}
