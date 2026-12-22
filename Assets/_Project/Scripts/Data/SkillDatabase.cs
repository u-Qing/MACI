using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 技能清單（放在 Resources/SkillDatabase.asset，SkillSystem 啟動時讀取）。
    /// 順序就是技能樹畫面的顯示順序。
    /// </summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Skill Database", fileName = "SkillDatabase")]
    public class SkillDatabase : ScriptableObject
    {
        public SkillNodeData[] skills = new SkillNodeData[0];

        public SkillNodeData Find(string id)
        {
            if (skills == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (SkillNodeData skill in skills)
            {
                if (skill != null && skill.id == id)
                {
                    return skill;
                }
            }

            return null;
        }
    }
}
