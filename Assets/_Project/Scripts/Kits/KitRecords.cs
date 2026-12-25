using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>
    /// 角色專屬戰鬥的累計紀錄（成就用）：近戰擊敗數、哪些角色通關過。存在 SaveData.playerData.seen，存檔格式不變。
    /// </summary>
    public static class KitRecords
    {
        private const string MeleeKey = "melee_kills";
        private const string ClearPrefix = "clear_";

        public static int MeleeKills(SaveData save)
        {
            int count;
            return save != null && save.playerData.seen != null && save.playerData.seen.TryGetValue(MeleeKey, out count) ? count : 0;
        }

        /// <summary>關卡中用近戰擊敗一隻；跟著下一次存檔寫入。</summary>
        internal static void AddMeleeKill()
        {
            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (save != null && LevelManager.Instance != null)
            {
                AddMeleeKill(save);
            }
        }

        public static void AddMeleeKill(SaveData save)
        {
            if (save.playerData.seen == null)
            {
                save.playerData.seen = new Dictionary<string, int>();
            }

            save.playerData.seen[MeleeKey] = MeleeKills(save) + 1;
        }

        /// <summary>記下這名角色通關過。</summary>
        public static void RecordClear(SaveData save, Hero hero)
        {
            if (save != null && hero != null)
            {
                save.MarkSeen(ClearPrefix + hero.Id);
            }
        }

        /// <summary>有幾名角色通關過任一關。</summary>
        public static int HeroesCleared(SaveData save)
        {
            int count = 0;
            foreach (Hero hero in HeroRoster.All)
            {
                count += save != null && save.HasSeen(ClearPrefix + hero.Id) ? 1 : 0;
            }

            return count;
        }

        /// <summary>有幾名角色已經開放。</summary>
        public static int HeroesUnlocked(SaveData save)
        {
            int count = 0;
            foreach (Hero hero in HeroRoster.All)
            {
                count += HeroRoster.IsUnlocked(save, hero) ? 1 : 0;
            }

            return count;
        }
    }
}
