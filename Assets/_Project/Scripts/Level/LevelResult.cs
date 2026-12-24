using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>一次關卡嘗試的結果（結算畫面顯示用）。失敗時沒有評級（FR-1.7）。</summary>
    public class LevelResult
    {
        public bool Victory;
        public string LevelId;
        public string LevelName;
        public Rank Rank;
        public float Seconds;
        public int DamageTaken;
        public int MaxHp;
        public int PartsBroken;
        public int TotalParts;
        public int CoresFromRun;
        public int FirstClearBonus;
        public bool FirstClear;
        public bool NewBestRank;
        public int ChipsFromParts;
        public int ChipsFromRank;

        /// <summary>威脅等級、挑戰規則、每日挑戰、任務、競技場與三選一強化多給的晶片（FR-10）。</summary>
        public int ChipsFromExtras;

        /// <summary>這一場的威脅等級。</summary>
        public int Threat;

        /// <summary>這一場的挑戰規則。</summary>
        public RunRule Rules;

        /// <summary>這一場是輕鬆模式。</summary>
        public bool Easy;

        /// <summary>失敗時最後一擊的來源。</summary>
        public DamageSource KilledBy;

        /// <summary>這一場是每日挑戰。</summary>
        public bool Daily;

        /// <summary>這次新完成的任務；沒有時為 null 或空清單。</summary>
        public List<MissionInfo> Missions;

        /// <summary>競技場模式；一般關卡為 None，以下欄位也只有競技場使用。</summary>
        public ArenaKind Arena;

        /// <summary>撐過的波數，或擊敗的 Boss 數。</summary>
        public int ArenaScore;

        /// <summary>Boss 連戰的總數；無盡模式為 0。</summary>
        public int ArenaTotal;

        /// <summary>最佳紀錄：波數，或 Boss 連戰的秒數。</summary>
        public int ArenaBest;

        /// <summary>這一場刷新了紀錄。</summary>
        public bool ArenaRecord;

        /// <summary>這次通關新開放的威脅等級；沒有為 0。</summary>
        public int OpenedThreat;

        /// <summary>命中率與連殺（FR-10.6）；沒有記錄時為 null。</summary>
        public RunTally Tally;

        public int ChipsGained
        {
            get { return ChipsFromParts + ChipsFromRank + ChipsFromExtras; }
        }

        public float DamageRatio
        {
            get { return MaxHp > 0 ? (float)DamageTaken / MaxHp : 0f; }
        }

        public int CoresGained
        {
            get { return CoresFromRun + FirstClearBonus; }
        }

        /// <summary>秒數轉成 m:ss，不足 1 秒進位（與存檔的 bestTimeSec 一致；180.3 秒已超過 3:00，顯示 3:01）。</summary>
        public static string FormatTime(float seconds)
        {
            int total = UnityEngine.Mathf.Max(0, UnityEngine.Mathf.CeilToInt(seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }
    }
}
