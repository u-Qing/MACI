using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CyberInvasion.Tests
{
    /// <summary>第二批地基（FR-10.5–10.10、Boss HP）：隨機波次、統計與連殺、硬直加傷、成就晶片、第 3、4 關守關者。</summary>
    public class FoundationTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (Object item in _made)
            {
                Object.DestroyImmediate(item);
            }

            _made.Clear();
            WaveShuffle.Seed = null;
            Extras.WaveShuffle = true;
        }

        private static Func<int, int> Seeded(int seed)
        {
            var random = new System.Random(seed);
            return max => random.Next(max);
        }

        private EnemyBase Mob(int hp)
        {
            var data = ScriptableObject.CreateInstance<EnemyData>();
            data.maxHp = hp;
            var go = new GameObject("Mob" + hp);
            _made.Add(data);
            _made.Add(go);
            var enemy = go.AddComponent<EnemyBase>();
            var serialized = new UnityEditor.SerializedObject(enemy);
            serialized.FindProperty("data").objectReferenceValue = data;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return enemy;
        }

        private LevelData Level()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            _made.Add(level);
            level.levelId = "level1";
            level.sectors = new[]
            {
                new SectorConfig
                {
                    waves = new[]
                    {
                        new WaveConfig { entries = new[] { new WaveEntry { prefab = Mob(30), count = 5 }, new WaveEntry { prefab = Mob(20), count = 2 } } },
                        new WaveConfig { entries = new[] { new WaveEntry { prefab = Mob(30), count = 4 }, new WaveEntry { prefab = Mob(20), count = 3 }, new WaveEntry { prefab = Mob(60), count = 1 } } }
                    }
                },
                new SectorConfig { type = SectorType.Boss }
            };
            return level;
        }

        // ---------------- 隨機波次 ----------------

        // 五關實際用到的組合：近戰、遠程、特化或菁英
        private static readonly int[][] RealWaves =
        {
            new[] { 4, 2, 0 }, new[] { 5, 2, 0 }, new[] { 4, 3, 1 }, new[] { 4, 2, 1 }, new[] { 5, 2, 2 }, new[] { 5, 3, 0 }, new[] { 4, 2, 2 }, new[] { 4, 3, 1 }
        };

        [Test]
        public void Waves_KeepTheCountTheSpecialsAndTheTotalHp()
        {
            foreach (int special in new[] { 60, 150 })
            {
                var hp = new[] { 30, 20, special };
                foreach (int[] wave in RealWaves)
                {
                    int total = wave[0] * 30 + wave[1] * 20 + wave[2] * special;
                    for (int variant = 0; variant < WaveShuffle.Variants; variant++)
                    {
                        int[] mixed = WaveShuffle.Counts(wave, hp, variant);
                        Assert.AreEqual(wave[0] + wave[1] + wave[2], mixed[0] + mixed[1] + mixed[2], "總隻數");
                        Assert.AreEqual(wave[2], mixed[2], "特化與菁英不變");
                        Assert.IsTrue(mixed[0] >= 1 && mixed[1] >= 1, "兩種都還在");
                        int changed = mixed[0] * 30 + mixed[1] * 20 + mixed[2] * special;
                        Assert.LessOrEqual(Mathf.Abs(changed - total), total * WaveShuffle.HpTolerance + 0.01f);
                        Assert.AreEqual(variant != 0, mixed[0] != wave[0], "三種組合都不同");
                    }
                }
            }
        }

        [Test]
        public void Waves_WithOneKindStayTheSame()
        {
            CollectionAssert.AreEqual(new[] { 6 }, WaveShuffle.Counts(new[] { 6 }, new[] { 30 }, 1));
            CollectionAssert.AreEqual(new[] { 2, 1 }, WaveShuffle.Counts(new[] { 2, 1 }, new[] { 60, 150 }, 2));
        }

        [Test]
        public void Waves_NeverRepeatTheLastVariant()
        {
            Func<int, int> random = Seeded(5);
            var seen = new HashSet<int>();
            int last = -1;
            for (int run = 0; run < 200; run++)
            {
                int next = WaveShuffle.Pick(last, random);
                Assert.That(next, Is.InRange(0, WaveShuffle.Variants - 1));
                Assert.AreNotEqual(last, next);
                seen.Add(next);
                last = next;
            }

            Assert.AreEqual(WaveShuffle.Variants, seen.Count);
        }

        [Test]
        public void Waves_PlanDoesNotTouchTheLevelAsset()
        {
            LevelData level = Level();
            var last = new Dictionary<string, int>();
            for (int seed = 0; seed < 10; seed++)
            {
                PlannedWave[][] plan = WaveShuffle.Plan(level, last, Seeded(seed));
                Assert.AreEqual(2, plan.Length);
                Assert.AreEqual(0, plan[1].Length, "Boss 區沒有波次");
                Assert.AreEqual(7, plan[0][0].Config.TotalCount);
                Assert.AreEqual(8, plan[0][1].Config.TotalCount);
            }

            Assert.AreEqual(5, level.sectors[0].waves[0].entries[0].count);
            Assert.AreEqual(2, level.sectors[0].waves[0].entries[1].count);
        }

        [Test]
        public void Waves_AreFixedUntilTheFirstClear()
        {
            LevelData level = Level();
            SaveData save = SaveData.CreateDefault();
            Assert.IsNull(WaveShuffle.Create(level, save));
            save.RecordClear("level1", Rank.B, 200);
            Assert.IsNotNull(WaveShuffle.Create(level, save));
            Extras.WaveShuffle = false;
            Assert.IsNull(WaveShuffle.Create(level, save));
        }

        [Test]
        public void Waves_SameSeedGivesTheSamePlan()
        {
            LevelData level = Level();
            SaveData save = SaveData.CreateDefault();
            save.RecordClear("level1", Rank.B, 200);
            WaveShuffle.Seed = 20261223;
            PlannedWave[][] first = WaveShuffle.Create(level, save);
            PlannedWave[][] second = WaveShuffle.Create(level, save);
            for (int wave = 0; wave < 2; wave++)
            {
                Assert.AreEqual(first[0][wave].FirstPoint, second[0][wave].FirstPoint);
                Assert.AreEqual(first[0][wave].Config.entries[0].count, second[0][wave].Config.entries[0].count);
            }
        }

        // ---------------- 統計與連殺 ----------------

        [Test]
        public void Tally_CountsAccuracyAndBestStreak()
        {
            var tally = new RunTally();
            StringAssert.Contains("命中率 —", tally.Describe());
            tally.Resolve(true);
            tally.Resolve(true);
            tally.Resolve(false);
            Assert.AreEqual(2f / 3f, tally.Accuracy, 0.0001f);

            Assert.IsFalse(tally.Kill());
            Assert.IsFalse(tally.Kill());
            Assert.IsTrue(tally.Kill(), "第 3 隻開始有加成");
            Assert.IsTrue(tally.Kill());
            Assert.AreEqual("命中率 67%　最高連殺 4", tally.Describe());
        }

        [Test]
        public void Shot_CountsAVolleyOnce()
        {
            var tally = new RunTally();
            var hit = new RunShot(tally, 5);
            hit.Resolve(false);
            hit.Resolve(true);
            hit.Resolve(true);
            hit.Resolve(false);
            Assert.AreEqual(1, tally.Shots);
            Assert.AreEqual(1, tally.Hits);

            var miss = new RunShot(tally, 3);
            miss.Resolve(false);
            miss.Resolve(false);
            Assert.AreEqual(1, tally.Shots, "還有一顆在飛");
            miss.Resolve(false);
            Assert.AreEqual(2, tally.Shots);
            Assert.AreEqual(1, tally.Hits);
        }

        [Test]
        public void Tally_StreakEndsAfterThreeSeconds()
        {
            var tally = new RunTally();
            tally.Kill();
            tally.Tick(2.9f);
            tally.Kill();
            tally.Tick(0f); // 暫停
            tally.Tick(2.9f);
            Assert.AreEqual(2, tally.Streak);
            tally.Tick(0.2f);
            Assert.AreEqual(0, tally.Streak);
            Assert.AreEqual(2, tally.BestStreak);
        }

        [Test]
        public void Cooldown_ReduceStopsAtZero()
        {
            var cooldown = new SkillCooldown();
            cooldown.Start(5f);
            cooldown.Reduce(0.5f);
            Assert.AreEqual(4.5f, cooldown.Remaining, 0.0001f);
            cooldown.Reduce(-1f);
            Assert.AreEqual(4.5f, cooldown.Remaining, 0.0001f);
            cooldown.Reduce(99f);
            Assert.IsTrue(cooldown.Ready);
            Assert.AreEqual(0f, cooldown.Remaining);
        }

        // ---------------- 硬直加傷 ----------------

        [Test]
        public void Stagger_RaisesDamageByHalf()
        {
            Assert.AreEqual(15, BossController.StaggerDamage(10, true));
            Assert.AreEqual(10, BossController.StaggerDamage(10, false));
            Assert.AreEqual(0, BossController.StaggerDamage(0, true));
        }

        // ---------------- 成就晶片 ----------------

        [Test]
        public void Achievements_PayOnlyOnce()
        {
            SaveData save = SaveData.CreateDefault();
            Assert.AreEqual(0, Achievements.ClaimRewards(save));
            Assert.AreEqual(0, Achievements.ClaimRewards(null));
            save.RecordClear("level1", Rank.S, 100);
            int unlocked = Achievements.Evaluate(save, null).Count;
            Assert.AreEqual(2, unlocked, "通關第一關、取得 S");
            Assert.AreEqual(2, Achievements.ClaimRewards(save));
            Assert.AreEqual(0, Achievements.ClaimRewards(save));
            Assert.AreEqual(0, Achievements.Evaluate(save, null).Count, "領過之後仍是已解鎖");

            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.AreEqual(2, Achievements.UnlockedCount(loaded));
            Assert.AreEqual(0, Achievements.ClaimRewards(loaded), "重開遊戲後不會再發");
        }

        [Test]
        public void Achievements_OldSavesArePaidBack()
        {
            SaveData old = SaveSerializer.FromJson("{\"saveVersion\":\"1.0.0\",\"playerData\":{\"achievements\":{\"first_kill\":1,\"clear_1\":1,\"unknown\":1}}}");
            Assert.AreEqual(2, Achievements.ClaimRewards(old), "不認得的 id 不發");
            Assert.AreEqual(0, Achievements.ClaimRewards(old));
        }

        // ---------------- 守關者與 Boss HP ----------------

        [Test]
        public void MiddleLevels_HaveOneGuardianSpotInTheLockdown()
        {
            foreach (int level in new[] { 3, 4 })
            {
                string text = File.ReadAllText("Assets/_Project/Data/Maps/level" + level + ".txt");
                Assert.AreEqual(1, text.Split('f').Length - 1, "關卡 " + level);
                foreach (char other in "egh")
                {
                    Assert.AreEqual(0, text.Split(other).Length - 1, "關卡 " + level + " 其他區沒有守關者");
                }
            }
        }

        [Test]
        public void Guardian_AlternatesInASmallPool()
        {
            Func<int, int> random = Seeded(9);
            int[] previous = GuardianRules.Draw(2, 1, null, random);
            for (int run = 0; run < 50; run++)
            {
                int[] next = GuardianRules.Draw(2, 1, previous, random);
                Assert.AreEqual(1 - previous[0], next[0], "只有兩隻時輪流出現");
                previous = next;
            }
        }

        [Test]
        public void Bestiary_ShowsTheNewBossHp()
        {
            var expected = new Dictionary<string, int>
            {
                { "neuron_core", 1500 }, { "ransom_mother", 1500 }, { "byzantine_core", 1800 }, { "quantum_mother", 2100 }, { "root_genesis", 2700 }
            };
            int found = 0;
            foreach (BestiaryEntry entry in Bestiary.Entries)
            {
                int hp;
                if (expected.TryGetValue(entry.Id, out hp))
                {
                    Assert.AreEqual(hp, entry.Hp, entry.Name);
                    found++;
                }
            }

            Assert.AreEqual(expected.Count, found);
        }
    }
}
