namespace CyberInvasion
{
    /// <summary>提醒玩家有技能可以解鎖或升級（FR-9.15）。用在關卡選擇的按鈕與通關結算。</summary>
    public static class SkillHints
    {
        /// <summary>以目前的核心與晶片，現在就能解鎖或升級的技能數（各自計算，不是能一次全買）。</summary>
        public static int CountAvailable(SkillSystem skills)
        {
            if (skills == null)
            {
                return 0;
            }

            int count = 0;
            foreach (SkillNodeData node in skills.Nodes)
            {
                if (node == null)
                {
                    continue;
                }

                if (skills.IsUnlocked(node.id)
                    ? skills.CheckUpgrade(node.id) == UpgradeCheck.Ok
                    : skills.CheckUnlock(node.id) == UnlockCheck.Ok)
                {
                    count++;
                }
            }

            return count;
        }

        public static string ButtonLabel(int count)
        {
            return count > 0 ? "技能樹（可強化 " + count + "）" : "技能樹";
        }

        public static string ResultTip(int count)
        {
            return count > 0 ? "有 " + count + " 個技能可以強化，到關卡選擇的「技能樹」看看" : string.Empty;
        }
    }
}
