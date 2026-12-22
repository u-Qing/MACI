using System;
using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡解鎖規則（FR-1.8、1.9、規格補充 H，純函式，EditMode 測試 TC-LVL-04、05）。
    /// - 只看已實作的關卡，依 levelNumber 排序。
    /// - 第一個已實作的關卡一開始就解鎖；其他關卡在「前一個已實作的關卡」通關後解鎖。
    ///   例：只做了 1、2、5 關 → 通關第 2 關就解鎖第 5 關（未實作的 3、4 不擋路）。
    /// - 未實作的關卡一律不解鎖、不顯示。
    /// </summary>
    public static class LevelProgression
    {
        public static List<LevelData> Playable(IEnumerable<LevelData> all)
        {
            var result = new List<LevelData>();
            if (all == null)
            {
                return result;
            }

            foreach (LevelData level in all)
            {
                if (level != null && level.implemented && !result.Contains(level))
                {
                    result.Add(level);
                }
            }

            result.Sort((a, b) => a.levelNumber.CompareTo(b.levelNumber));
            return result;
        }

        public static bool IsUnlocked(IEnumerable<LevelData> all, LevelData level, Func<string, bool> hasCleared)
        {
            if (level == null || !level.implemented)
            {
                return false;
            }

            List<LevelData> playable = Playable(all);
            int index = playable.IndexOf(level);
            if (index < 0)
            {
                return false;
            }

            if (index == 0)
            {
                return true;
            }

            return hasCleared != null && hasCleared(playable[index - 1].levelId);
        }

        /// <summary>通關 level 之後的下一個可玩關卡；沒有就回傳 null。</summary>
        public static LevelData Next(IEnumerable<LevelData> all, LevelData level)
        {
            List<LevelData> playable = Playable(all);
            int index = playable.IndexOf(level);
            return index >= 0 && index + 1 < playable.Count ? playable[index + 1] : null;
        }

        /// <summary>依存檔判斷（SaveData.HasCleared）。</summary>
        public static bool IsUnlocked(IEnumerable<LevelData> all, LevelData level, SaveData save)
        {
            if (save == null)
            {
                return IsUnlocked(all, level, (Func<string, bool>)null);
            }

            return IsUnlocked(all, level, save.HasCleared);
        }
    }
}
