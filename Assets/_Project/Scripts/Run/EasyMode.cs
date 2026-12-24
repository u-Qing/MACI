using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 輕鬆模式（FR-10.17）：受到的傷害減半，適合新手與展示。怪物 HP、波次、速度與晶片都不變。
    /// 代價：最高評級是 A，不計任務；威脅等級與挑戰規則不生效。每日挑戰與競技場不套用。
    /// 開關存在 SaveData.playerData.seen 的 easy，舊存檔不需要升級。
    /// </summary>
    public static class EasyMode
    {
        public const float DamageScale = 0.5f;
        public const Rank HighestRank = Rank.A;

        private const string Key = "easy";

        /// <summary>這一場是輕鬆模式。</summary>
        public static bool Active { get; private set; }

        /// <summary>玩家在關卡選擇打開了輕鬆模式。</summary>
        public static bool IsOn(SaveData save)
        {
            int value;
            return Extras.Easy && save != null && save.playerData.seen != null && save.playerData.seen.TryGetValue(Key, out value) && value == 1;
        }

        /// <summary>打開或關閉；呼叫端負責存檔。</summary>
        public static void Set(SaveData save, bool on)
        {
            if (save == null)
            {
                return;
            }

            if (save.playerData.seen == null)
            {
                save.playerData.seen = new Dictionary<string, int>();
            }

            if (on)
            {
                save.playerData.seen[Key] = 1;
            }
            else
            {
                save.playerData.seen.Remove(Key);
            }
        }

        /// <summary>關卡開始時由 LevelManager 呼叫。</summary>
        /// <param name="normal">一般關卡；每日挑戰與競技場為 false。</param>
        public static void Begin(SaveData save, bool normal)
        {
            Active = normal && Extras.Active && IsOn(save);
            if (Active)
            {
                Debug.Log("[Easy] 輕鬆模式：受到的傷害減半，最高評級 " + HighestRank);
            }
        }

        public static void End()
        {
            Active = false;
        }

        /// <summary>這一場受到的傷害倍率。</summary>
        public static float DamageTaken
        {
            get { return Active ? DamageScale : 1f; }
        }

        public static Rank Cap(Rank rank)
        {
            return Active && rank > HighestRank ? HighestRank : rank;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active = false;
        }
    }
}
