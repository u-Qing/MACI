using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CyberInvasion.Tests
{
    /// <summary>無盡模式、Boss 連戰與每關任務的單元測試（FR-10.14–10.16）。</summary>
    public class ArenaTests
    {
        [TearDown]
        public void Restore()
        {
            ArenaMode.Select(ArenaKind.None);
            ArenaMode.End();
            RunRules.End();
        }

        // ---------------- 模式 ----------------

        [Test]
        public void Arena_OpensAfterTheFinalLevelAndOnlyThere()
        {
            SaveData save = SaveData.CreateDefault();
            save.RecordClear("level4", Rank.S, 200);
            Assert.IsFalse(ArenaMode.Unlocked(save));
            save.RecordClear("level5", Rank.C, 900);
            Assert.IsTrue(ArenaMode.Unlocked(save));

            ArenaMode.Select(ArenaKind.Endless);
            ArenaMode.Begin("level1");
            Assert.IsFalse(ArenaMode.Active);
            ArenaMode.Begin("level5");
            Assert.AreEqual(ArenaKind.Endless, ArenaMode.Current);
            ArenaMode.Select(ArenaKind.None);
            ArenaMode.Begin("level5");
            Assert.IsFalse(ArenaMode.Active, "一般的第五關不受影響");
        }

        [Test]
        public void Endless_RecordsTheBestAndPaysEveryFiveWavesOnce()
        {
            SaveData save = SaveData.CreateDefault();
            Assert.AreEqual(0, ArenaMode.RecordWave(save, 4));
            Assert.AreEqual(1, ArenaMode.RecordWave(save, 5));
            Assert.AreEqual(0, ArenaMode.RecordWave(save, 6));
            Assert.AreEqual(0, ArenaMode.RecordWave(save, 5), "下一場再到第 5 波不會重複給");
            Assert.AreEqual(6, ArenaMode.BestWave(save));
            Assert.AreEqual(1, ArenaMode.RecordWave(save, 10));
            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.AreEqual(10, ArenaMode.BestWave(loaded));
            Assert.AreEqual(ArenaMode.MaxEndlessChips - 2, ArenaMode.RecordWave(loaded, 500), "總共最多 6 個");
        }

        [Test]
        public void Rush_KeepsTheFastestTime()
        {
            SaveData save = SaveData.CreateDefault();
            Assert.AreEqual(ArenaMode.RushChips, ArenaMode.RecordRush(save, 300));
            Assert.AreEqual(0, ArenaMode.RecordRush(save, 320));
            Assert.AreEqual(300, ArenaMode.BestRush(save));
            Assert.AreEqual(0, ArenaMode.RecordRush(save, 280));
            Assert.AreEqual(280, ArenaMode.BestRush(save));
        }

        // ---------------- 無盡模式的內容 ----------------

        [Test]
        public void Endless_StaysUnderSixteenAndGetsHarder()
        {
            int threat = 0;
            for (int wave = 1; wave <= 200; wave++)
            {
                int total = EndlessRules.Normals(wave) + EndlessRules.Specials(wave) + EndlessRules.Elites(wave);
                Assert.LessOrEqual(total, 16, "第 " + wave + " 波");
                Assert.IsTrue(total > 0 || EndlessRules.IsGuardianWave(wave), "第 " + wave + " 波沒有敵人");
                Assert.GreaterOrEqual(EndlessRules.Threat(wave), threat);
                threat = EndlessRules.Threat(wave);
            }

            Assert.AreEqual(0, EndlessRules.Threat(5));
            Assert.AreEqual(1, EndlessRules.Threat(6));
            Assert.AreEqual(ThreatLevel.Max, threat);
            Assert.AreEqual(1f, EndlessRules.DamageScale(30));
            Assert.AreEqual(1.5f, EndlessRules.DamageScale(40), 0.0001f);
        }

        [Test]
        public void Endless_UsesOnlyLevelsReachedSoFar()
        {
            var random = new System.Random(4);
            var late = new HashSet<int>();
            for (int wave = 1; wave <= 60; wave++)
            {
                for (int i = 0; i < 50; i++)
                {
                    int level = EndlessRules.PickLevel(wave, max => random.Next(max));
                    Assert.That(level, Is.InRange(1, EndlessRules.Tier(wave)));
                    if (wave > 25)
                    {
                        late.Add(level);
                    }
                }
            }

            Assert.AreEqual(1, EndlessRules.Tier(5));
            Assert.AreEqual(2, EndlessRules.Tier(6));
            Assert.AreEqual(5, late.Count);
        }

        [Test]
        public void Endless_LateDamageAppliesOnlyInTheArena()
        {
            Assert.AreEqual(10, RunRules.ScaleDamage(10));
            ArenaMode.DamageScale = 1.5f;
            Assert.AreEqual(15, RunRules.ScaleDamage(10));
            ArenaMode.End();
            Assert.AreEqual(10, RunRules.ScaleDamage(10));
        }

        // ---------------- 任務 ----------------

        private static MissionStats Poor()
        {
            return new MissionStats { LockdownDamage = 99, BossDamage = 99, BossSeconds = 999f, SkillsUsed = 3 };
        }

        [Test]
        public void Missions_ThreePerLevelWithUniqueIds()
        {
            var ids = new HashSet<string>();
            foreach (MissionInfo mission in Missions.All)
            {
                Assert.IsTrue(ids.Add(mission.Id), "重複：" + mission.Id);
                Assert.IsNotEmpty(mission.Text);
                Assert.IsFalse(mission.Met(Poor()), mission.Id + " 不應該自動達成");
            }

            for (int level = 1; level <= 5; level++)
            {
                Assert.AreEqual(3, Missions.For("level" + level).Count);
            }
        }

        [Test]
        public void Missions_CanBeFinishedAcrossRunsAndPayOnce()
        {
            SaveData save = SaveData.CreateDefault();
            MissionStats first = Poor();
            first.LockdownDamage = 0;
            Assert.AreEqual(1, Missions.Complete(save, "level1", first).Count);
            Assert.AreEqual(0, Missions.Complete(save, "level1", first).Count);

            MissionStats second = Poor();
            second.BestStreak = 5;
            second.Accuracy = 60;
            Assert.AreEqual(2, Missions.Complete(save, "level1", second).Count);
            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.AreEqual(3, Missions.DoneCount(loaded, "level1"));
            Assert.AreEqual(0, Missions.DoneCount(loaded, "level2"));
        }

        [Test]
        public void Missions_CompareAgainstTheirTarget()
        {
            Assert.IsTrue(new MissionInfo(2, MissionKind.BossSeconds, 60).Met(new MissionStats { BossSeconds = 60f }));
            Assert.IsFalse(new MissionInfo(2, MissionKind.BossSeconds, 60).Met(new MissionStats { BossSeconds = 60.1f }));
            Assert.IsFalse(new MissionInfo(4, MissionKind.Accuracy, 65).Met(new MissionStats { Accuracy = 64 }));
            Assert.IsTrue(new MissionInfo(3, MissionKind.BossDamage, 20).Met(new MissionStats { BossDamage = 20 }));
            Assert.IsFalse(new MissionInfo(3, MissionKind.NoSkills, 0).Met(new MissionStats { SkillsUsed = 1 }));
        }

        [Test]
        public void Result_ListsFinishedMissions()
        {
            Assert.AreEqual(string.Empty, ResultUI.MissionTip(new LevelResult()));
            var result = new LevelResult { Missions = new List<MissionInfo> { Missions.All[0], Missions.All[1] } };
            StringAssert.Contains("封鎖戰不受傷、連殺達到 5", ResultUI.MissionTip(result));
        }

        [Test]
        public void Achievements_IgnoreTheArena()
        {
            SaveData save = SaveData.CreateDefault();
            var arena = new LevelResult { Victory = true, DamageTaken = 0, Arena = ArenaKind.BossRush };
            Assert.AreEqual(0, Achievements.Evaluate(save, arena).Count, "Boss 連戰不算「通關任一關」");
        }
    }
}
