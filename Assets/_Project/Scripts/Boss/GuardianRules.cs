using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 第五關守關者的規則（FR-1.3、SDD §3.3，純函式，TC-LVL-10）。
    /// 守關者是前四關 Boss 的菁英版：HP 與傷害下修，免得戰鬥拖太長；一場抽出的守關者不重複。
    /// </summary>
    public static class GuardianRules
    {
        public const int MaxHp = 500;
        public const int PartHp = 80;
        public const int CoreDrop = 5;

        /// <summary>擊敗守關者時玩家回復的 HP。</summary>
        public const int ClearHeal = 20;

        private const int MaxDamage = 12; // SRS §3：菁英攻擊傷害 10–12

        /// <summary>Boss 的單發傷害換算成守關者的傷害：七成，最多 12。</summary>
        public static int Damage(int bossDamage)
        {
            return Mathf.Clamp(Mathf.RoundToInt(bossDamage * 0.7f), 1, MaxDamage);
        }

        /// <summary>
        /// 從 poolSize 隻裡抽 count 隻，依登場順序排列。
        /// 同一場不重複；上一場沒出場的這一場一定會出場，所以每次重玩組合都不同。
        /// </summary>
        /// <param name="previous">上一場的抽選結果，第一場為 null。</param>
        /// <param name="random">傳入 n，回傳 0 到 n-1 的亂數。</param>
        public static int[] Draw(int poolSize, int count, int[] previous, Func<int, int> random)
        {
            if (poolSize <= 0 || count <= 0)
            {
                return new int[0];
            }

            var bag = new int[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                bag[i] = i;
            }

            for (int i = poolSize - 1; i > 0; i--)
            {
                Swap(bag, i, random(i + 1));
            }

            int taken = Mathf.Min(count, poolSize);
            if (previous != null && previous.Length > 0)
            {
                BringBackMissing(bag, taken, previous, random(taken));
                if (taken > 1 && SameOrder(bag, previous, taken))
                {
                    Swap(bag, 0, 1);
                }
            }

            var result = new int[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = bag[i % poolSize]; // 池子比需要的少時才會重複
            }

            return result;
        }

        /// <summary>把抽選結果分配給有守關者的區域；沒有守關者的區域為 -1。</summary>
        public static int[] Assign(SectorConfig[] sectors, int[] drawn)
        {
            var result = new int[sectors != null ? sectors.Length : 0];
            int next = 0;
            for (int i = 0; i < result.Length; i++)
            {
                bool guarded = sectors[i] != null && sectors[i].guardian && drawn != null && next < drawn.Length;
                result[i] = guarded ? drawn[next++] : -1;
            }

            return result;
        }

        public static int CountGuarded(SectorConfig[] sectors)
        {
            int count = 0;
            if (sectors != null)
            {
                foreach (SectorConfig sector in sectors)
                {
                    if (sector != null && sector.guardian)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static void BringBackMissing(int[] bag, int taken, int[] previous, int start)
        {
            for (int i = taken; i < bag.Length; i++)
            {
                if (Array.IndexOf(previous, bag[i]) >= 0)
                {
                    continue;
                }

                for (int step = 0; step < taken; step++)
                {
                    int slot = (start + step) % taken;
                    if (Array.IndexOf(previous, bag[slot]) >= 0)
                    {
                        Swap(bag, i, slot);
                        break;
                    }
                }
            }
        }

        private static bool SameOrder(int[] bag, int[] previous, int count)
        {
            if (previous.Length != count)
            {
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                if (bag[i] != previous[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static void Swap(int[] bag, int a, int b)
        {
            int temp = bag[a];
            bag[a] = bag[b];
            bag[b] = temp;
        }
    }
}
