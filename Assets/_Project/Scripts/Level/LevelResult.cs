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

        public float DamageRatio
        {
            get { return MaxHp > 0 ? (float)DamageTaken / MaxHp : 0f; }
        }

        public int CoresGained
        {
            get { return CoresFromRun + FirstClearBonus; }
        }

        /// <summary>秒數轉成 m:ss。</summary>
        public static string FormatTime(float seconds)
        {
            int total = UnityEngine.Mathf.Max(0, UnityEngine.Mathf.FloorToInt(seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }
    }
}
