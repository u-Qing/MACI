using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 技能等級的效果（FR-3.5，純函式，TC-SKL-03）。
    /// 主動：衝擊波每級傷害 +25%；護盾、過載每級冷卻 −10%。被動：每級數值加成 +50%。
    /// </summary>
    public static class SkillLevels
    {
        public static float Value(SkillNodeData skill, int level)
        {
            if (skill != null && skill.effect == SkillEffect.Kit)
            {
                return HeroSkills.Value(skill, level);
            }

            int extra = Mathf.Max(0, level - 1);
            if (skill == null || extra == 0)
            {
                return skill != null ? skill.value : 0f;
            }

            if (skill.type == SkillType.Active)
            {
                return skill.effect == SkillEffect.Shockwave ? skill.value * (1f + 0.25f * extra) : skill.value;
            }

            // 磁吸模組的數值是倍率（×2），加成的部分是 1
            if (skill.effect == SkillEffect.PickupRange)
            {
                return 1f + (skill.value - 1f) * (1f + 0.5f * extra);
            }

            return skill.value * (1f + 0.5f * extra);
        }

        public static float Cooldown(SkillNodeData skill, int level)
        {
            if (skill == null)
            {
                return 0f;
            }

            if (skill.effect == SkillEffect.Kit)
            {
                return HeroSkills.Cooldown(skill, level);
            }

            int extra = Mathf.Max(0, level - 1);
            return skill.effect == SkillEffect.Shockwave ? skill.cooldown : skill.cooldown * (1f - 0.1f * extra);
        }

        /// <summary>升到 level 之後的效果說明，顯示在技能樹。</summary>
        public static string Describe(SkillNodeData skill, int level)
        {
            if (skill == null)
            {
                return string.Empty;
            }

            if (skill.effect == SkillEffect.Kit)
            {
                return HeroSkills.Describe(skill, level);
            }

            float value = Value(skill, level);
            switch (skill.effect)
            {
                case SkillEffect.Shockwave:
                    return "傷害 " + Mathf.RoundToInt(value);
                case SkillEffect.Shield:
                case SkillEffect.Overload:
                    return "冷卻 " + Cooldown(skill, level).ToString("0.#") + " 秒";
                case SkillEffect.MaxHp:
                    return "最大 HP +" + Mathf.RoundToInt(value);
                case SkillEffect.Damage:
                    return "攻擊力 +" + Mathf.RoundToInt(value * 100f) + "%";
                case SkillEffect.PickupRange:
                    return "吸附範圍 ×" + value.ToString("0.#");
                case SkillEffect.ShockwaveRadius:
                    return "衝擊波半徑 +" + value.ToString("0.##");
                case SkillEffect.ShieldAmount:
                    return "護盾吸收 +" + Mathf.RoundToInt(value);
                case SkillEffect.OverloadDuration:
                    return "過載時間 +" + value.ToString("0.#") + " 秒";
                case SkillEffect.KillHeal:
                    return "擊敗怪物回復 " + Mathf.RoundToInt(value) + " HP";
                case SkillEffect.FireRate:
                    return "射速 +" + Mathf.RoundToInt(value * 100f) + "%";
                case SkillEffect.MoveSpeed:
                    return "移動速度 +" + Mathf.RoundToInt(value * 100f) + "%";
                default:
                    return skill.description;
            }
        }
    }
}
