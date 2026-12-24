using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>挑戰規則、每日挑戰與 SS 評級的單元測試（FR-10.11–10.13）。</summary>
    public class ChallengeTests
    {
        private static readonly RunRule Everything = RunRule.NoRepair | RunRule.FastBullets | RunRule.NoPerks | RunRule.FastMobs | RunRule.Fragile;

        [TearDown]
        public void Restore()
        {
            RunRules.Select(RunRule.None);
            RunRules.End();
            DailyChallenge.Cancel();
            DailyChallenge.End();
            ThreatLevel.End();
        }

        private static SaveData Cleared(params string[] levels)
        {
            SaveData save = SaveData.CreateDefault();
            foreach (string level in levels)
            {
                save.RecordClear(level, Rank.B, 200);
            }

            return save;
        }

        // ---------------- 挑戰規則 ----------------

        [Test]
        public void Rules_AreUniqueAndCoverEveryFlag()
        {
            var ids = new HashSet<string>();
            RunRule all = RunRule.None;
            foreach (RuleInfo info in RunRules.All)
            {
                Assert.IsTrue(ids.Add(info.Id));
                Assert.AreEqual(RunRule.None, all & info.Rule, "旗標重複：" + info.Id);
                Assert.Greater(info.Chips, 0);
                all |= info.Rule;
            }

            Assert.AreEqual(Everything, all);
            Assert.AreEqual(5, RunRules.Count(all));
        }

        [Test]
        public void Rules_ChangeOnlyWhatTheySay()
        {
            RunRules.Begin("level1", RunRule.None);
            Assert.AreEqual(1f, ThreatLevel.BulletSpeed);
            Assert.AreEqual(1f, ThreatLevel.MoveSpeed);
            Assert.AreEqual(8, RunRules.ScaleDamage(8));

            RunRules.Begin("level1", RunRule.FastBullets);
            Assert.AreEqual(1.25f, ThreatLevel.BulletSpeed, 0.0001f);
            Assert.AreEqual(1f, ThreatLevel.MoveSpeed);

            RunRules.Begin("level1", RunRule.FastMobs | RunRule.Fragile);
            Assert.AreEqual(1.2f, ThreatLevel.MoveSpeed, 0.0001f);
            Assert.AreEqual(2.4f, ThreatLevel.ScaleWalk(new Vector2(2f, 0f), 2f).x, 0.0001f);
            Assert.AreEqual(9f, ThreatLevel.ScaleWalk(new Vector2(9f, 0f), 2f).x, 0.0001f, "衝刺維持原速");
            Assert.AreEqual(12, RunRules.ScaleDamage(8));
            Assert.AreEqual(0, RunRules.ScaleDamage(0));
        }

        [Test]
        public void Rules_NeedAClearedLevel()
        {
            RunRules.Select(Everything);
            SaveData save = Cleared("level1");
            Assert.AreEqual(Everything, RunRules.For(save, "level1"));
            Assert.AreEqual(RunRule.None, RunRules.For(save, "level2"));
            Assert.AreEqual(RunRule.None, RunRules.For(null, "level1"));
            RunRules.Toggle(RunRule.NoPerks);
            Assert.AreEqual(4, RunRules.Count(RunRules.Selected));
        }

        [Test]
        public void Rules_PayOncePerLevel()
        {
            SaveData save = Cleared("level1", "level2");
            RunRules.Begin("level1", RunRule.NoRepair | RunRule.Fragile);
            Assert.AreEqual(3, RunRules.RecordClear(save, "level1"));
            Assert.AreEqual(0, RunRules.RecordClear(save, "level1"));
            Assert.AreEqual(3, RunRules.Reward(save, "level2", RunRules.Current), "每一關分開計算");
            Assert.AreEqual(3, RunRules.Reward(save, "level1", Everything), "其他規則還沒領");

            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.AreEqual(0, RunRules.Reward(loaded, "level1", RunRule.NoRepair | RunRule.Fragile), "重開遊戲後仍是已領");
        }

        // ---------------- 每日挑戰 ----------------

        [Test]
        public void Daily_IsTheSameAllDayAndIgnoresTheClock()
        {
            SaveData save = Cleared("level1", "level2", "level3", "level4", "level5");
            DailyPlan morning = DailyChallenge.For(new DateTime(2026, 12, 24, 0, 1, 0), save.HasCleared);
            DailyPlan night = DailyChallenge.For(new DateTime(2026, 12, 24, 23, 59, 0), save.HasCleared);
            Assert.AreEqual(20261224, morning.Date);
            Assert.AreEqual(morning.LevelId, night.LevelId);
            Assert.AreEqual(morning.Threat, night.Threat);
            Assert.AreEqual(morning.Rules, night.Rules);
        }

        [Test]
        public void Daily_UsesOnlyClearedLevels()
        {
            Assert.IsNull(DailyChallenge.For(new DateTime(2026, 12, 24), SaveData.CreateDefault().HasCleared));
            SaveData first = Cleared("level1");
            SaveData all = Cleared("level1", "level2", "level3", "level4", "level5");
            for (int i = 0; i < 60; i++)
            {
                DateTime day = new DateTime(2026, 12, 24).AddDays(i);
                DailyPlan early = DailyChallenge.For(day, first.HasCleared);
                DailyPlan late = DailyChallenge.For(day, all.HasCleared);
                Assert.AreEqual("level1", early.LevelId);
                Assert.AreEqual(late.Threat, early.Threat, "威脅與規則不因進度不同");
                Assert.AreEqual(late.Rules, early.Rules);
            }
        }

        [Test]
        public void Daily_CoversLevelsThreatsAndRules()
        {
            SaveData save = Cleared("level1", "level2", "level3", "level4", "level5");
            var levels = new HashSet<string>();
            var threats = new HashSet<int>();
            RunRule rules = RunRule.None;
            for (int i = 0; i < 90; i++)
            {
                DailyPlan plan = DailyChallenge.For(new DateTime(2026, 12, 24).AddDays(i), save.HasCleared);
                Assert.That(plan.Threat, Is.InRange(1, DailyChallenge.MaxThreat));
                Assert.AreEqual(DailyChallenge.RuleCount, RunRules.Count(plan.Rules), "兩項不重複");
                levels.Add(plan.LevelId);
                threats.Add(plan.Threat);
                rules |= plan.Rules;
            }

            Assert.AreEqual(5, levels.Count);
            Assert.AreEqual(DailyChallenge.MaxThreat, threats.Count);
            Assert.AreEqual(Everything, rules);
        }

        [Test]
        public void Daily_StartsOnlyInItsLevel()
        {
            DailyChallenge.Start(new DailyPlan { Date = 20261224, LevelId = "level2", Threat = 2, Rules = RunRule.NoPerks });
            DailyChallenge.Begin("level1");
            Assert.IsFalse(DailyChallenge.Active);
            DailyChallenge.Begin("level2");
            Assert.IsTrue(DailyChallenge.Active);
            DailyChallenge.End();
            DailyChallenge.Begin("level2");
            Assert.IsTrue(DailyChallenge.Active, "重試仍是每日挑戰");
            DailyChallenge.Cancel();
            DailyChallenge.Begin("level2");
            Assert.IsFalse(DailyChallenge.Active);
        }

        [Test]
        public void Daily_PaysOnceADayAndNotForEarlierDates()
        {
            SaveData save = Cleared("level1");
            foreach (int[] step in new[] { new[] { 20261224, 3, 1 }, new[] { 20261224, 0, 1 }, new[] { 20261223, 0, 1 }, new[] { 20261231, 3, 2 }, new[] { 20270101, 3, 3 } })
            {
                DailyChallenge.Start(new DailyPlan { Date = step[0], LevelId = "level1" });
                DailyChallenge.Begin("level1");
                Assert.AreEqual(step[1], DailyChallenge.RecordClear(save), step[0] + " 的獎勵");
                Assert.AreEqual(step[2], DailyChallenge.CompletedDays(save));
            }

            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.IsTrue(DailyChallenge.Done(loaded, 20270101));
            Assert.AreEqual(3, DailyChallenge.CompletedDays(loaded));
        }

        [Test]
        public void Seeded_RepeatsAndStaysInRange()
        {
            Func<int, int> first = DailyChallenge.Seeded(7);
            Func<int, int> second = DailyChallenge.Seeded(7);
            for (int i = 0; i < 200; i++)
            {
                int value = first(4);
                Assert.That(value, Is.InRange(0, 3));
                Assert.AreEqual(value, second(4));
            }
        }

        // ---------------- SS 評級 ----------------

        [Test]
        public void Perfect_NeedsSpeedAndNoDamage()
        {
            Assert.IsTrue(RankSystem.IsPerfect(Rank.S, 135f, 0, 135f));
            Assert.IsFalse(RankSystem.IsPerfect(Rank.S, 135.1f, 0, 135f), "太慢");
            Assert.IsFalse(RankSystem.IsPerfect(Rank.S, 100f, 1, 135f), "有受傷");
            Assert.IsFalse(RankSystem.IsPerfect(Rank.A, 100f, 0, 135f), "部位沒有全破");
            Assert.AreEqual(135f, RankSystem.PerfectSeconds(null), "第 1 關 3:00 的 75%");
        }

        [Test]
        public void Perfect_BeatsSAndGivesOneMoreChip()
        {
            Assert.AreEqual(1, ChipRules.RankChips(true, Rank.S, Rank.SS));
            Assert.AreEqual(4, ChipRules.RankChips(false, Rank.C, Rank.SS));
            SaveData save = SaveData.CreateDefault();
            save.RecordClear("level1", Rank.S, 150);
            Assert.IsTrue(save.RecordClear("level1", Rank.SS, 120));
            Assert.IsFalse(save.RecordClear("level1", Rank.S, 110), "之後拿 S 不會蓋掉");
            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Rank best;
            Assert.IsTrue(loaded.TryGetBestRank("level1", out best));
            Assert.AreEqual(Rank.SS, best);
        }

        [Test]
        public void Perfect_StillCountsAsSForAchievements()
        {
            SaveData save = SaveData.CreateDefault();
            for (int level = 1; level <= 5; level++)
            {
                save.RecordClear("level" + level, level % 2 == 0 ? Rank.S : Rank.SS, 100);
            }

            foreach (Achievement item in Achievements.All)
            {
                if (item.Id == "rank_all_s")
                {
                    Assert.AreEqual(5, Achievements.Progress(save, item));
                }
            }
        }

        [Test]
        public void Result_TitleListsWhatWasActive()
        {
            Assert.AreEqual(string.Empty, ResultUI.TitleNote(new LevelResult()));
            Assert.AreEqual("（威脅 1）", ResultUI.TitleNote(new LevelResult { Threat = 1 }));
            Assert.AreEqual("（每日挑戰・威脅 2・規則 2）",
                ResultUI.TitleNote(new LevelResult { Daily = true, Threat = 2, Rules = RunRule.NoPerks | RunRule.Fragile }));
        }
    }
}
