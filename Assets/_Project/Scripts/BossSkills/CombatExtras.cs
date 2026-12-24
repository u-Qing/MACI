namespace CyberInvasion
{
    /// <summary>
    /// 擴充版戰鬥內容（FR-13）的開關。改成 false 就整項關閉，其他程式不用改。
    /// 和 Extras 的其他玩法一樣，自動測試預設不啟用，測試計畫加上 extras 才會出現。
    /// </summary>
    public static class CombatExtras
    {
        /// <summary>Boss 的 10 種專屬普攻與 15 個技能；關閉後恢復原本的招式（第 3、4 關也恢復螺旋彈幕）。</summary>
        public static bool BossSkills = true;

        /// <summary>菁英詞綴：通關過的關卡，小怪偶爾帶一個特性。</summary>
        public static bool Affixes = true;

        public static bool BossSkillsActive
        {
            get { return BossSkills && Extras.Active; }
        }

        public static bool AffixesActive
        {
            get { return Affixes && Extras.Active; }
        }
    }
}
