using System;

namespace CyberInvasion
{
    public enum UnlockCheck
    {
        Ok,
        UnknownSkill,
        AlreadyUnlocked,
        PrerequisiteLocked,
        NotEnoughCores
    }

    public enum UpgradeCheck
    {
        Ok,
        Locked,
        MaxLevel,
        NotEnoughChips
    }

    /// <summary>技能節點的執行期狀態（SDD §3.6：從存檔建立的記憶體個體，不寫回 SO）。</summary>
    public class RuntimeSkillState
    {
        public RuntimeSkillState(SkillNodeData node, int level)
        {
            Node = node;
            Level = level;
        }

        public SkillNodeData Node { get; private set; }

        /// <summary>0 = 未解鎖，1–3 = 等級。</summary>
        public int Level { get; set; }

        public bool Unlocked
        {
            get { return Level > 0; }
        }
    }

    /// <summary>技能解鎖規則（純函式，EditMode 測試：TC-SKL-01 核心、TC-SKL-04 前置節點 P2）。</summary>
    public static class SkillRules
    {
        public static UnlockCheck CanUnlock(SkillNodeData node, Func<string, bool> isUnlocked, int cores)
        {
            if (node == null)
            {
                return UnlockCheck.UnknownSkill;
            }

            if (isUnlocked != null && isUnlocked(node.id))
            {
                return UnlockCheck.AlreadyUnlocked;
            }

            if (node.prerequisite != null && (isUnlocked == null || !isUnlocked(node.prerequisite.id)))
            {
                return UnlockCheck.PrerequisiteLocked;
            }

            if (cores < node.cost)
            {
                return UnlockCheck.NotEnoughCores;
            }

            return UnlockCheck.Ok;
        }

        /// <summary>升到下一級要多少晶片；已滿級回傳 0。</summary>
        public static int UpgradeCost(SkillNodeData node, int level)
        {
            int index = level - 1;
            return node != null && node.levelChipCosts != null && index >= 0 && index < node.levelChipCosts.Length
                ? node.levelChipCosts[index] : 0;
        }

        public static int MaxLevel(SkillNodeData node)
        {
            return 1 + (node != null && node.levelChipCosts != null ? node.levelChipCosts.Length : 0);
        }

        /// <summary>能不能用晶片升級（FR-3.5、TC-SKL-03）。</summary>
        public static UpgradeCheck CanUpgrade(SkillNodeData node, int level, int chips)
        {
            if (node == null || level <= 0)
            {
                return UpgradeCheck.Locked;
            }

            if (level >= MaxLevel(node))
            {
                return UpgradeCheck.MaxLevel;
            }

            return chips < UpgradeCost(node, level) ? UpgradeCheck.NotEnoughChips : UpgradeCheck.Ok;
        }

        public static string Describe(UnlockCheck check, SkillNodeData node)
        {
            switch (check)
            {
                case UnlockCheck.Ok:
                    return "可解鎖";
                case UnlockCheck.AlreadyUnlocked:
                    return "已解鎖";
                case UnlockCheck.PrerequisiteLocked:
                    return "需先解鎖「" + (node != null && node.prerequisite != null ? node.prerequisite.displayName : "前置節點") + "」";
                case UnlockCheck.NotEnoughCores:
                    return "核心不足（需要 " + (node != null ? node.cost : 0) + "）";
                default:
                    return "找不到技能";
            }
        }
    }
}
