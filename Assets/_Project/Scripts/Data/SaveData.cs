using System;
using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>
    /// 存檔資料（SRS §6）。T14 先用骨架（只在記憶體），T16 起由 SaveSerializer（MiniJson）讀寫。
    /// 欄位名稱與 SRS §6 的 JSON 一致。
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const string CurrentVersion = "1.0.0";

        public string saveVersion = CurrentVersion;
        public ProgressData progress = new ProgressData();
        public PlayerSaveData playerData = new PlayerSaveData();
        public SettingsData settings = new SettingsData();

        public static SaveData CreateDefault()
        {
            return new SaveData();
        }

        /// <summary>是否通關過這一關（有最佳評級紀錄就算）。用來判斷首次通關。</summary>
        public bool HasCleared(string levelId)
        {
            return playerData.bestRank != null && playerData.bestRank.ContainsKey(levelId);
        }

        public bool TryGetBestRank(string levelId, out Rank rank)
        {
            rank = Rank.C;
            string text;
            if (playerData.bestRank == null || !playerData.bestRank.TryGetValue(levelId, out text))
            {
                return false;
            }

            return Enum.TryParse(text, out rank);
        }

        /// <summary>
        /// 記錄一次通關（SDD §3.8：只在更好時覆寫）。回傳評級是否刷新（首次通關也算）。
        /// 最佳時間各自比較，時間更短就更新。
        /// </summary>
        public bool RecordClear(string levelId, Rank rank, int seconds)
        {
            if (playerData.bestRank == null)
            {
                playerData.bestRank = new Dictionary<string, string>();
            }

            if (playerData.bestTimeSec == null)
            {
                playerData.bestTimeSec = new Dictionary<string, int>();
            }

            bool firstClear = !HasCleared(levelId);
            Rank previous;
            bool hadRank = TryGetBestRank(levelId, out previous);
            bool improved = !hadRank || rank > previous;
            if (improved)
            {
                playerData.bestRank[levelId] = rank.ToString();
            }

            int bestTime;
            if (!playerData.bestTimeSec.TryGetValue(levelId, out bestTime) || seconds < bestTime)
            {
                playerData.bestTimeSec[levelId] = seconds;
            }

            if (firstClear)
            {
                progress.levelsCleared++;
            }

            return improved;
        }
    }

    [Serializable]
    public class ProgressData
    {
        /// <summary>依解鎖順序已通關的關數（只用於解鎖）。</summary>
        public int levelsCleared;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int energyCores;
        public int cyberChips;
        public Dictionary<string, int> unlockedSkills = new Dictionary<string, int>();
        public Dictionary<string, string> bestRank = new Dictionary<string, string>();
        public Dictionary<string, int> bestTimeSec = new Dictionary<string, int>();
    }

    [Serializable]
    public class SettingsData
    {
        public float masterVolume = 0.8f;
        public bool bloomEnabled = true;
    }
}
