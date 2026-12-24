using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 勒索加密鎖住的技能（只鎖技能鍵，不鎖閃避、射擊、近戰）。
    /// 一定會解開：每一格都有期限，換場景、過關與死亡時 BossSkillRunner 也會清空。
    /// </summary>
    public static class SkillLock
    {
        /// <summary>0 = Q、1 = E、2 = R、3 = F。</summary>
        public const int Slots = 4;

        private static readonly float[] Until = new float[Slots];

        public static bool IsLocked(int slot)
        {
            return slot >= 0 && slot < Slots && Time.time < Until[slot];
        }

        public static void Lock(int slot, float seconds)
        {
            if (slot >= 0 && slot < Slots)
            {
                Until[slot] = Time.time + seconds;
            }
        }

        public static void Unlock(int slot)
        {
            if (slot >= 0 && slot < Slots)
            {
                Until[slot] = 0f;
            }
        }

        public static void Clear()
        {
            for (int i = 0; i < Slots; i++)
            {
                Until[i] = 0f;
            }
        }

        public static string KeyName(int slot)
        {
            return slot >= 0 && slot < Slots ? "QERF".Substring(slot, 1) : string.Empty;
        }

        /// <summary>從可用的技能中抽 count 個，不重複；不夠時有幾個抽幾個。</summary>
        public static List<int> Choose(IList<int> usable, int count, System.Func<int, int> random)
        {
            var pool = new List<int>(usable);
            var result = new List<int>();
            while (pool.Count > 0 && result.Count < count)
            {
                int index = random(pool.Count);
                result.Add(pool[index]);
                pool.RemoveAt(index);
            }

            return result;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Clear();
        }
    }
}
