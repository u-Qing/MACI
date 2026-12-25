using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 重玩玩法（FR-10）的總開關：精準閃避、三選一強化、威脅等級、隨機波次、第 3、4 關守關者、連殺加成、硬直加傷、成就晶片、挑戰規則、每日挑戰、SS 評級、無盡模式與 Boss 連戰、每關任務、輕鬆模式、失敗原因、停電區、隨機掩體、外觀、角色專屬戰鬥。
    /// 某一項有問題時，把對應的欄位改成 false 就會整項關閉，其他程式不用改。
    /// 自動測試工具操作玩家時預設全部關閉，驗收數值才會和 SRS §3 相同；
    /// 要連同這些玩法一起測，測試計畫加上 extras（可再加 threat:等級）。
    /// </summary>
    public static class Extras
    {
        public static bool PerfectDodge = true;
        public static bool Perks = true;
        public static bool Threat = true;
        public static bool Heroes = true;
        public static bool Routes = true;

        /// <summary>通關過的關卡，每一場的波次組合不同。</summary>
        public static bool WaveShuffle = true;

        /// <summary>第 3、4 關的封鎖戰也有守關者；第五關的守關者不受影響。</summary>
        public static bool MidGuardians = true;

        /// <summary>連殺 3 隻起，每擊敗一隻，技能冷卻減 0.5 秒。</summary>
        public static bool StreakBonus = true;

        /// <summary>Boss 硬直期間受到的傷害 ×1.5。</summary>
        public static bool StaggerBonus = true;

        /// <summary>每個成就送 1 個晶片。</summary>
        public static bool AchievementChips = true;

        /// <summary>關卡選擇的「挑戰規則」。</summary>
        public static bool Rules = true;

        /// <summary>關卡選擇的「每日挑戰」。</summary>
        public static bool Daily = true;

        /// <summary>SS 評級；關閉後最高為 S，已經拿到的 SS 紀錄保留。</summary>
        public static bool PerfectRank = true;

        /// <summary>無盡模式與 Boss 連戰。</summary>
        public static bool Arena = true;

        /// <summary>每關挑戰任務。</summary>
        public static bool Missions = true;

        /// <summary>關卡選擇的「輕鬆模式」。</summary>
        public static bool Easy = true;

        /// <summary>失敗畫面說明被哪一種怪物擊倒；關閉後輪流顯示一般提示。</summary>
        public static bool DefeatCause = true;

        /// <summary>第 3、4 關的停電區。</summary>
        public static bool Blackout = true;

        /// <summary>通關過的關卡，每一場拿掉幾個掩體。</summary>
        public static bool CoverShuffle = true;

        /// <summary>用晶片購買外觀；關閉後恢復原本的外觀，買過的紀錄保留。</summary>
        public static bool Cosmetics = true;

        /// <summary>每名角色自己的遠攻、近戰、專屬技能與技能樹（FR-12）；關閉後回到共用的射擊與技能樹。自動測試另外由 HeroKits 控制。</summary>
        public static bool Kits = true;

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
