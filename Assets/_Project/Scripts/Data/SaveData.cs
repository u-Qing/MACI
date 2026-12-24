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

        /// <summary>全新的進度，但沿用原本的設定（音量、泛光、震動）。</summary>
        public static SaveData CreateKeepingSettings(SaveData previous)
        {
            SaveData fresh = CreateDefault();
            if (previous != null && previous.settings != null)
            {
                fresh.settings = previous.settings;
            }

            return fresh;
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

        public bool HasSeen(string key)
        {
            return playerData.seen != null && playerData.seen.ContainsKey(key);
        }

        public void MarkSeen(string key)
        {
            if (playerData.seen == null)
            {
                playerData.seen = new Dictionary<string, int>();
            }

            playerData.seen[key] = 1;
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

        /// <summary>各怪物累計擊敗數，鍵為怪物 id（怪物圖鑑，FR-9.7）。</summary>
        public Dictionary<string, int> kills = new Dictionary<string, int>();

        /// <summary>已解鎖的成就（FR-9.8）；1 = 還沒領晶片，2 = 已領（FR-10.10）。</summary>
        public Dictionary<string, int> achievements = new Dictionary<string, int>();

        /// <summary>看過的劇情與教學，值固定為 1，看過就不再自動播放（FR-9.5、9.6）。</summary>
        public Dictionary<string, int> seen = new Dictionary<string, int>();
    }

    [Serializable]
    public class SettingsData
    {
        public float masterVolume = 0.8f;
        public bool bloomEnabled = true;

        /// <summary>音樂與音效的音量，各自再乘上主音量（FR-7.4）。</summary>
        public float musicVolume = 1f;
        public float sfxVolume = 1f;

        /// <summary>受擊、部位破壞、擊敗 Boss 時的畫面震動與短暫停頓（FR-9.2）。</summary>
        public bool screenShake = true;
    }
}
