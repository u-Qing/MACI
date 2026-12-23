using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>P3 功能的單元測試：第五關守關者的抽選與數值、危害區上限、第五關地圖（FR-1.3）。</summary>
    public class P3Tests
    {
        private const int PoolSize = 4;

        private static SectorConfig[] FinalLevel()
        {
            return new[]
            {
                new SectorConfig { type = SectorType.Lockdown, guardian = true },
                new SectorConfig { type = SectorType.Lockdown, guardian = true },
                new SectorConfig { type = SectorType.Lockdown, guardian = true },
                new SectorConfig { type = SectorType.Boss }
            };
        }

        private static Func<int, int> Seeded(int seed)
        {
            var random = new System.Random(seed);
            return max => random.Next(max);
        }

        // ---------------- 抽選（TC-LVL-10）----------------

        [Test]
        public void Draw_HasNoRepeats()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                int[] drawn = GuardianRules.Draw(PoolSize, 3, null, Seeded(seed));
                Assert.AreEqual(3, drawn.Length);
                CollectionAssert.AllItemsAreUnique(drawn);
                foreach (int index in drawn)
                {
                    Assert.IsTrue(index >= 0 && index < PoolSize);
                }
            }
        }

        [Test]
        public void Draw_BringsBackTheBossMissingLastTime()
        {
            Func<int, int> random = Seeded(7);
            int[] previous = GuardianRules.Draw(PoolSize, 3, null, random);
            for (int run = 0; run < 200; run++)
            {
                int missing = 6 - previous[0] - previous[1] - previous[2]; // 0+1+2+3 = 6
                int[] next = GuardianRules.Draw(PoolSize, 3, previous, random);
                CollectionAssert.AllItemsAreUnique(next);
                CollectionAssert.Contains(next, missing);
                previous = next;
            }
        }

        [Test]
        public void Draw_EveryBossCanAppearInEverySlot()
        {
            var seen = new bool[3, PoolSize];
            Func<int, int> random = Seeded(3);
            int[] previous = null;
            for (int run = 0; run < 300; run++)
            {
                previous = GuardianRules.Draw(PoolSize, 3, previous, random);
                for (int slot = 0; slot < 3; slot++)
                {
                    seen[slot, previous[slot]] = true;
                }
            }

            foreach (bool appeared in seen)
            {
                Assert.IsTrue(appeared);
            }
        }

        [Test]
        public void Draw_HandlesSmallPools()
        {
            Assert.AreEqual(0, GuardianRules.Draw(0, 3, null, Seeded(1)).Length);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, GuardianRules.Draw(1, 3, null, Seeded(1)));
            int[] first = GuardianRules.Draw(2, 2, null, Seeded(1));
            CollectionAssert.AreNotEqual(first, GuardianRules.Draw(2, 2, first, Seeded(1)));
        }

        [Test]
        public void Assign_SkipsTheBossSector()
        {
            SectorConfig[] sectors = FinalLevel();
            Assert.AreEqual(3, GuardianRules.CountGuarded(sectors));
            CollectionAssert.AreEqual(new[] { 2, 0, 3, -1 }, GuardianRules.Assign(sectors, new[] { 2, 0, 3 }));
            CollectionAssert.AreEqual(new[] { -1, -1, -1, -1 }, GuardianRules.Assign(sectors, null));
        }

        // ---------------- 數值（SRS §3 菁英 10–12）----------------

        [Test]
        public void GuardianDamage_StaysInEliteRange()
        {
            for (int boss = 15; boss <= 20; boss++)
            {
                int damage = GuardianRules.Damage(boss);
                Assert.IsTrue(damage >= 10 && damage <= 12, boss + " → " + damage);
            }
        }

        [Test]
        public void HazardLimit_UsesLevelValueWhenSet()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            int usual = HazardZone.LimitFor(null);
            Assert.AreEqual(usual, HazardZone.LimitFor(level));
            level.maxHazardZones = 8;
            Assert.AreEqual(8, HazardZone.LimitFor(level));
            Assert.Less(8, usual);
        }

        // ---------------- 地圖 ----------------

        [Test]
        public void FinalLevelMap_HasAGuardianSpotInThreeSectors()
        {
            string text = File.ReadAllText("Assets/_Project/Data/Maps/level5.txt");
            foreach (char symbol in "efg")
            {
                Assert.AreEqual(1, text.Split(symbol).Length - 1, "守關者位置 " + symbol);
            }

            Assert.AreEqual(0, text.Split('h').Length - 1, "Boss 區不放守關者");
        }
    }
}
