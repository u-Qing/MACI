using UnityEngine;

namespace CyberInvasion
{
    public enum SkillType
    {
        Active,
        Passive
    }

    public enum SkillEffect
    {
        /// <summary>周圍範圍傷害（value = 傷害、radius = 半徑）。</summary>
        Shockwave,

        /// <summary>電磁護盾（value = 吸收量、duration = 持續秒數）。</summary>
        Shield,

        /// <summary>過載（value = 攻速倍率、duration = 持續秒數）。</summary>
        Overload,

        /// <summary>裝甲強化（value = 最大 HP 加成）。</summary>
        MaxHp,

        /// <summary>能量加速（value = 攻擊加成比例，0.2 = +20%）。</summary>
        Damage,

        /// <summary>磁吸模組（value = 拾取範圍倍率）。</summary>
        PickupRange,

        // ---- 進階節點（P2，FR-3.3）----

        /// <summary>餘震（value = 衝擊波半徑加成）。</summary>
        ShockwaveRadius,

        /// <summary>強化護盾（value = 護盾吸收加成）。</summary>
        ShieldAmount,

        /// <summary>超頻核心（value = 過載秒數加成）。</summary>
        OverloadDuration,

        /// <summary>奈米修復（value = 每擊敗一隻怪物回復的 HP）。</summary>
        KillHeal,

        /// <summary>高速彈匣（value = 射速加成比例，0.15 = +15%）。</summary>
        FireRate,

        /// <summary>輕量化（value = 移動速度加成比例）。</summary>
        MoveSpeed,

        /// <summary>角色自己的技能（FR-12）：由 HeroKit 依 id 執行，內容在 HeroSkills。</summary>
        Kit
    }

    /// <summary>
    /// 技能節點（FR-3.1、SDD §3.6）。數值依 SRS §3 技能表：
    /// 衝擊波 Q 傷害 30／冷卻 5／10 核心；電磁護盾 E 吸收 30、3 秒／冷卻 8／15 核心；過載 R 攻速 ×1.5、5 秒／冷卻 15／20 核心；
    /// 裝甲強化 HP+20／10 核心；能量加速 攻擊 +20%／15 核心；磁吸模組 拾取 ×2／10 核心。全部 80 核心。
    /// 執行期不寫回這份資產（解鎖狀態存在 SaveData，見 RuntimeSkillState）。
    /// </summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Skill Node", fileName = "Skill")]
    public class SkillNodeData : ScriptableObject
    {
        public string id = "skill_shockwave";
        public string displayName = "衝擊波";
        [TextArea] public string description = "周圍範圍傷害 30";
        public SkillType type = SkillType.Active;
        public SkillEffect effect = SkillEffect.Shockwave;

        [Tooltip("主動技能的快捷鍵：0 = Q、1 = E、2 = R。")]
        [Range(0, 2)] public int slot;

        [Min(0)] public int cost = 10;
        [Min(0f)] public float cooldown = 5f;
        public float value = 30f;
        [Min(0f)] public float duration;
        [Min(0f)] public float radius = 3f;

        [Tooltip("前置節點（P2 的分支用；P1 全部留空）。")]
        public SkillNodeData prerequisite;

        [Header("技能等級（P2，FR-3.5）：升到 Lv2、Lv3 所需晶片")]
        public int[] levelChipCosts = { 2, 4 };

        public static string SlotKey(int slot)
        {
            switch (slot)
            {
                case 0:
                    return "Q";
                case 1:
                    return "E";
                default:
                    return "R";
            }
        }
    }
}
