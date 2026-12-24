namespace CyberInvasion
{
    /// <summary>賽博晶片的發放規則（FR-3.5，純函式，TC-RES-04）：評級晶片採差額制，每關累計最多 3 個，拿到 SS 再多 1 個。</summary>
    public static class ChipRules
    {
        /// <summary>SS=4、S=3、A=2、B=1、C=0。只補發高於先前最佳評級的差額；沒有紀錄視為 0。</summary>
        public static int RankChips(bool hadRank, Rank previousBest, Rank current)
        {
            int before = hadRank ? (int)previousBest : 0;
            int gained = (int)current - before;
            return gained > 0 ? gained : 0;
        }
    }
}
