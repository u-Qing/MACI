using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>這一場實際要出的一波：組合與第一隻出現的生成點。</summary>
    public sealed class PlannedWave
    {
        public WaveConfig Config;

        /// <summary>從第幾個生成點開始輪流（取餘數）。</summary>
        public int FirstPoint;
    }

    /// <summary>
    /// 隨機波次（FR-10.5）。每一波有 3 種組合：原本的、近戰較多、遠程較多；出現的位置也會換。
    /// 總隻數、特化與菁英的數量都不變，總 HP 的差距不超過 10%；同一波連續兩場不會是同一種組合。
    /// 第一次通關之前一律照 LevelData 的內容，驗收案例（TC-LVL-01、TC-ENM-01）不受影響。
    /// </summary>
    public static class WaveShuffle
    {
        public const int Variants = 3;
        public const float HpTolerance = 0.1f;

        private const int NormalMaxHp = 50; // 一般怪 20／30，特化 60 以上不更動
        private const int MaxMoved = 2;
        private const int PointRange = 60;  // 生成點數量的公倍數，取餘數後機率相同

        private static readonly Dictionary<string, int> Last = new Dictionary<string, int>();

        /// <summary>指定後每次都出同樣的組合（測試用）；null 為隨機。</summary>
        public static int? Seed { get; set; }

        /// <summary>這一關這一場的出怪計畫；照原本的內容出怪時回傳 null。</summary>
        /// <param name="seed">這一場指定的亂數種子；null 時看 Seed。</param>
        public static PlannedWave[][] Create(LevelData level, SaveData save, int? seed = null)
        {
            if (!Extras.WaveShuffle || !Extras.Active || level == null || save == null || !save.HasCleared(level.levelId))
            {
                return null;
            }

            seed = seed ?? Seed;
            if (seed.HasValue)
            {
                var random = new System.Random(seed.Value);
                return Plan(level, null, max => random.Next(max));
            }

            return Plan(level, Last, max => UnityEngine.Random.Range(0, max));
        }

        /// <param name="last">每一波上一場的組合，會更新；null 表示不記錄。</param>
        /// <param name="random">傳入 n，回傳 0 到 n-1 的亂數。</param>
        public static PlannedWave[][] Plan(LevelData level, IDictionary<string, int> last, Func<int, int> random)
        {
            int sectors = level.sectors != null ? level.sectors.Length : 0;
            var plan = new PlannedWave[sectors][];
            for (int s = 0; s < sectors; s++)
            {
                WaveConfig[] waves = level.sectors[s] != null ? level.sectors[s].waves : null;
                plan[s] = new PlannedWave[waves != null ? waves.Length : 0];
                for (int w = 0; w < plan[s].Length; w++)
                {
                    string key = level.levelId + "/" + s + "/" + w;
                    int previous;
                    if (last == null || !last.TryGetValue(key, out previous))
                    {
                        previous = -1;
                    }

                    int variant = Pick(previous, random);
                    if (last != null)
                    {
                        last[key] = variant;
                    }

                    plan[s][w] = new PlannedWave { Config = Build(waves[w], variant), FirstPoint = random(PointRange) };
                }
            }

            return plan;
        }

        /// <summary>抽一種組合，不和上一場相同；previous 小於 0 表示沒有上一場。</summary>
        public static int Pick(int previous, Func<int, int> random)
        {
            return previous < 0 ? random(Variants) : (previous + 1 + random(Variants - 1)) % Variants;
        }

        /// <summary>
        /// 各種怪物的數量。0 = 原本的；1 = 把遠程換成近戰（HP 較高的一般怪）；2 = 反過來。
        /// 最多換 2 隻，被換的種類至少留 1 隻。
        /// </summary>
        public static int[] Counts(int[] counts, int[] hp, int variant)
        {
            var result = (int[])counts.Clone();
            int heavy = -1;
            int light = -1;
            int total = 0;
            for (int i = 0; i < counts.Length; i++)
            {
                total += counts[i] * hp[i];
                if (counts[i] <= 0 || hp[i] > NormalMaxHp)
                {
                    continue;
                }

                heavy = heavy < 0 || hp[i] > hp[heavy] ? i : heavy;
                light = light < 0 || hp[i] < hp[light] ? i : light;
            }

            if (variant == 0 || heavy == light)
            {
                return result;
            }

            int from = variant == 1 ? light : heavy;
            int to = variant == 1 ? heavy : light;
            int difference = hp[heavy] - hp[light];
            for (int moved = 1; moved <= MaxMoved && result[from] > 1 && moved * difference <= total * HpTolerance; moved++)
            {
                result[from]--;
                result[to]++;
            }

            return result;
        }

        private static WaveConfig Build(WaveConfig source, int variant)
        {
            var entries = new List<WaveEntry>();
            if (source != null && source.entries != null)
            {
                foreach (WaveEntry entry in source.entries)
                {
                    if (entry != null && entry.prefab != null)
                    {
                        entries.Add(entry);
                    }
                }
            }

            var counts = new int[entries.Count];
            var hp = new int[entries.Count];
            for (int i = 0; i < counts.Length; i++)
            {
                counts[i] = entries[i].count;
                hp[i] = entries[i].prefab.Data != null ? entries[i].prefab.Data.maxHp : int.MaxValue / 1000;
            }

            int[] mixed = Counts(counts, hp, variant);
            var result = new WaveEntry[counts.Length];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = new WaveEntry { prefab = entries[i].prefab, count = mixed[i] }; // 不改動 LevelData 資產
            }

            return new WaveConfig { entries = result };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Last.Clear();
            Seed = null;
        }
    }
}
