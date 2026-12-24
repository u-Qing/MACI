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

        /// <summary>威脅等級與三選一強化多給的晶片（FR-10）。</summary>
        public int ChipsFromExtras;

        /// <summary>這一場的威脅等級。</summary>
        public int Threat;

        /// <summary>這次通關新開放的威脅等級；沒有為 0。</summary>
        public int OpenedThreat;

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
