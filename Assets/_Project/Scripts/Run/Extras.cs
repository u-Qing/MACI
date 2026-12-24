using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 重玩玩法（FR-10）的總開關：精準閃避、三選一強化、威脅等級。
    /// 某一項有問題時，把對應的欄位改成 false 就會整項關閉，其他程式不用改。
    /// 自動測試工具操作玩家時預設全部關閉，驗收數值才會和 SRS §3 相同；
    /// 要連同這些玩法一起測，測試計畫加上 extras（可再加 threat:等級）。
    /// </summary>
    public static class Extras
    {
        public static bool PerfectDodge = true;
        public static bool Perks = true;
        public static bool Threat = true;

        /// <summary>自動測試期間也啟用。</summary>
        public static bool AllowInTests { get; set; }

        /// <summary>目前由真人操作，或自動測試明確要求啟用。</summary>
        public static bool Active
        {
            get { return InputHandler.Source == null || AllowInTests; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllowInTests = false;
        }
    }
}
