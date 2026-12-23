using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>FR-9 遊戲體驗的單元測試：打擊回饋、教學、修復包、圖鑑、成就、劇情、新增的存檔與設定。</summary>
    public class FeelTests
    {
        // ---------------- 打擊回饋 ----------------

        [Test]
        public void DamageNumber_BigHitsAreLarger()
        {
            Assert.Greater(DamageNumbers.HitScale(30), DamageNumbers.HitScale(10));
            Assert.AreEqual(1.6f, DamageNumbers.HitScale(9999), 0.001f);
            Assert.AreNotEqual(DamageNumbers.HitColor(10, false), DamageNumbers.HitColor(10, true));
            Assert.AreEqual(DamageNumbers.HitColor(DamageNumbers.BigHit, false), DamageNumbers.HitColor(DamageNumbers.BigHit, true));
        }

        [Test]
        public void CameraShake_StaysWithinLimitAndEndsAtZero()
        {
            for (int i = 0; i < 50; i++)
            {
                Vector2 offset = CameraShake.Offset(5f, 1f - i * 0.02f, 1f, i * 1.7f);
                Assert.LessOrEqual(Mathf.Abs(offset.x), CameraShake.MaxAmplitude + 0.001f);
                Assert.LessOrEqual(Mathf.Abs(offset.y), CameraShake.MaxAmplitude + 0.001f);
            }

            Assert.AreEqual(Vector2.zero, CameraShake.Offset(1f, 0f, 1f, 3f));
            Assert.AreEqual(Vector2.zero, CameraShake.Offset(0f, 1f, 1f, 3f));
        }

        [Test]
        public void HurtShake_GrowsWithDamage()
        {
            Assert.AreEqual(0.1f, FeelDirector.HurtAmplitude(1, 100), 0.001f);
            Assert.Greater(FeelDirector.HurtAmplitude(16, 100), FeelDirector.HurtAmplitude(5, 100));
            Assert.AreEqual(0.28f, FeelDirector.HurtAmplitude(90, 100), 0.001f);
        }

        [Test]
        public void EnemyBar_WidthFollowsTier()
        {
            Assert.AreEqual(0.9f, EnemyHealthBars.WidthFor(30));
            Assert.AreEqual(1.2f, EnemyHealthBars.WidthFor(60));
            Assert.AreEqual(1.6f, EnemyHealthBars.WidthFor(150));
        }

        // ---------------- 關卡提示與教學 ----------------

        [Test]
        public void Overlay_FadesInAndOut()
        {
            Assert.AreEqual(0f, LevelOverlayUI.Alpha(3f, 3f), 0.001f);
            Assert.AreEqual(1f, LevelOverlayUI.Alpha(1.5f, 3f), 0.001f);
            Assert.AreEqual(0.5f, LevelOverlayUI.Alpha(0.2f, 3f), 0.001f);
            Assert.AreEqual(0f, LevelOverlayUI.Alpha(0f, 3f));
        }

        [Test]
        public void Mission_ExistsForFiveLevels()
        {
            for (int level = 1; level <= 5; level++)
            {
                Assert.IsNotEmpty(LevelOverlayUI.MissionFor(level));
            }

            Assert.IsEmpty(LevelOverlayUI.MissionFor(0));
            Assert.IsEmpty(LevelOverlayUI.MissionFor(6));
        }

        [Test]
        public void Tutorial_AdvancesStepByStep()
        {
            var flow = new TutorialFlow();
            Assert.AreEqual(TutorialStep.Move, flow.Step);
            Assert.IsFalse(flow.Tick(0.5f, true, false, false, false));
            Assert.IsTrue(flow.Tick(0.5f, true, false, false, false));
            Assert.AreEqual(TutorialStep.Fire, flow.Step);
            Assert.IsTrue(flow.Tick(1f, false, true, false, false));
            Assert.IsTrue(flow.Tick(0.1f, false, false, true, false));
            Assert.IsTrue(flow.Tick(0.1f, false, false, false, true));
            Assert.AreEqual(TutorialStep.Done, flow.Step);
            Assert.IsFalse(flow.Tick(1f, true, true, true, true));
        }

        [Test]
        public void Tutorial_RemembersEarlierActions()
        {
            var flow = new TutorialFlow();
            flow.Tick(1f, false, true, true, true); // 還在教移動時就先射擊、閃避、進入區域
            Assert.AreEqual(TutorialStep.Move, flow.Step);
            flow.Tick(1f, true, false, false, true);
            flow.Tick(0.02f, false, false, false, true);
            flow.Tick(0.02f, false, false, false, true);
            flow.Tick(0.02f, false, false, false, true);
            Assert.AreEqual(TutorialStep.Done, flow.Step);
        }

        [Test]
        public void Tutorial_OnlyRunsOnFirstVisitToLevelOne()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            level.levelNumber = 1;
            level.levelId = "level1";
            SaveData save = SaveData.CreateDefault();
            Assert.IsTrue(TutorialDirector.ShouldRun(level, save));
            save.MarkSeen(TutorialDirector.SeenKey);
            Assert.IsFalse(TutorialDirector.ShouldRun(level, save));

            SaveData cleared = SaveData.CreateDefault();
            cleared.RecordClear("level1", Rank.C, 300);
            Assert.IsFalse(TutorialDirector.ShouldRun(level, cleared));
            level.levelNumber = 2;
            Assert.IsFalse(TutorialDirector.ShouldRun(level, SaveData.CreateDefault()));
        }

        // ---------------- 修復包 ----------------

        [Test]
        public void Repair_DropsOnlyAfterLockdownWithoutGuardian()
        {
            Assert.IsTrue(RepairDirector.ShouldDrop(SectorType.Lockdown, false));
            Assert.IsFalse(RepairDirector.ShouldDrop(SectorType.Lockdown, true));
            Assert.IsFalse(RepairDirector.ShouldDrop(SectorType.Encounter, false));
            Assert.IsFalse(RepairDirector.ShouldDrop(SectorType.Boss, false));
        }

        [Test]
        public void Repair_NeverExceedsMaxHp()
        {
            Assert.AreEqual(25, RepairPickup.HealFor(40, 100));
            Assert.AreEqual(10, RepairPickup.HealFor(90, 100));
            Assert.AreEqual(0, RepairPickup.HealFor(100, 100));
        }

        // ---------------- 圖鑑、成就、劇情 ----------------

        [Test]
        public void Bestiary_Has24UniqueMonstersWithPortraits()
        {
            var ids = new HashSet<string>();
            foreach (BestiaryEntry entry in Bestiary.Entries)
            {
                Assert.IsTrue(ids.Add(entry.Id), entry.Id + " 重複");
                Assert.That(entry.Level, Is.InRange(1, 5));
                Assert.IsNotEmpty(entry.Ability);
                Assert.IsNotEmpty(entry.Counter);
                Assert.IsNotNull(Resources.Load<Texture2D>("Portraits/" + entry.Id), "缺少頭像：" + entry.Id);
            }

            Assert.AreEqual(24, ids.Count);
        }

        [Test]
        public void Bestiary_CountsGuardiansAsTheOriginalBoss()
        {
            SaveData save = SaveData.CreateDefault();
            Assert.IsTrue(Bestiary.Record(save, "neuron_core"));
            Assert.IsTrue(Bestiary.Record(save, "neuron_core_guardian"));
            Assert.IsFalse(Bestiary.Record(save, "test_hp150"));
            Assert.AreEqual(2, Bestiary.Kills(save, "neuron_core"));
            Assert.AreEqual(1, Bestiary.Discovered(save));
            Assert.AreEqual(2, Bestiary.TotalKills(save));
        }

        [Test]
        public void Achievements_UnlockOnceAndOnlyWhenReached()
        {
            SaveData save = SaveData.CreateDefault();
            Assert.AreEqual(0, Achievements.Evaluate(save, null).Count);
            Bestiary.Record(save, "trojan_horse");
            List<Achievement> first = Achievements.Evaluate(save, null);
            Assert.AreEqual(1, first.Count);
            Assert.AreEqual("first_kill", first[0].Id);
            Assert.AreEqual(0, Achievements.Evaluate(save, null).Count);
        }

        [Test]
        public void Achievements_SingleRunConditions()
        {
            SaveData save = SaveData.CreateDefault();
            var failed = new LevelResult { Victory = false, DamageTaken = 0, PartsBroken = 2, TotalParts = 2 };
            Assert.AreEqual(0, Achievements.Evaluate(save, failed).Count);
            var won = new LevelResult { Victory = true, DamageTaken = 0, PartsBroken = 2, TotalParts = 2 };
            Achievements.Evaluate(save, won);
            Assert.IsTrue(Achievements.IsUnlocked(save, Achievements.Breaker));
            Assert.IsTrue(Achievements.IsUnlocked(save, Achievements.Untouched));
        }

        [Test]
        public void Story_PagesHaveTextAndPictures()
        {
            foreach (string key in new[] { Story.OpeningKey, Story.EndingKey })
            {
                foreach (StoryPage page in Story.Pages(key))
                {
                    Assert.IsNotEmpty(page.Title);
                    Assert.IsNotEmpty(page.Text);
                    Assert.IsNotNull(Resources.Load<Texture2D>("Story/" + page.Image), "缺少圖片：" + page.Image);
                }
            }

            Assert.AreEqual("下一頁", StoryUI.NextLabel(Story.OpeningKey, 0, 4));
            Assert.AreEqual("出發", StoryUI.NextLabel(Story.OpeningKey, 3, 4));
            Assert.AreEqual("結束", StoryUI.NextLabel(Story.EndingKey, 2, 3));
        }

        [Test]
        public void Story_OpeningPlaysOnlyForNewGame()
        {
            SaveData save = SaveData.CreateDefault();
            Assert.IsTrue(Story.ShouldPlayOpening(save));
            Assert.IsFalse(Story.EndingUnlocked(save));
            save.MarkSeen(Story.OpeningKey);
            Assert.IsFalse(Story.ShouldPlayOpening(save));

            SaveData old = SaveData.CreateDefault();
            old.RecordClear("level5", Rank.B, 500);
            Assert.IsFalse(Story.ShouldPlayOpening(old));
            Assert.IsTrue(Story.EndingUnlocked(old));
        }

        // ---------------- 存檔與設定 ----------------

        [Test]
        public void Save_KeepsNewFields()
        {
            SaveData save = SaveData.CreateDefault();
            Bestiary.Record(save, "trojan_horse");
            Achievements.Evaluate(save, null);
            save.MarkSeen(Story.OpeningKey);
            save.settings.musicVolume = 0.4f;
            save.settings.sfxVolume = 0.6f;
            save.settings.screenShake = false;

            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.AreEqual(1, Bestiary.Kills(loaded, "trojan_horse"));
            Assert.IsTrue(Achievements.IsUnlocked(loaded, "first_kill"));
            Assert.IsTrue(loaded.HasSeen(Story.OpeningKey));
            Assert.AreEqual(0.4f, loaded.settings.musicVolume, 0.0001f);
            Assert.AreEqual(0.6f, loaded.settings.sfxVolume, 0.0001f);
            Assert.IsFalse(loaded.settings.screenShake);
        }

        [Test]
        public void Save_OldFileWithoutNewFieldsStillLoads()
        {
            SaveData loaded = SaveSerializer.FromJson("{\"saveVersion\":\"1.0.0\",\"playerData\":{\"energyCores\":12},\"settings\":{\"masterVolume\":0.5}}");
            Assert.AreEqual(12, loaded.playerData.energyCores);
            Assert.AreEqual(0, Bestiary.TotalKills(loaded));
            Assert.AreEqual(1f, loaded.settings.musicVolume);
            Assert.AreEqual(1f, loaded.settings.sfxVolume);
            Assert.IsTrue(loaded.settings.screenShake);
            Assert.IsFalse(loaded.HasSeen(Story.OpeningKey));
        }

        [Test]
        public void Settings_VolumeIsStoredAsPercent()
        {
            Assert.AreEqual(0.37f, SettingsUI.RoundVolume(0.3704f), 0.0001f);
            Assert.AreEqual(0f, SettingsUI.RoundVolume(-1f));
            Assert.AreEqual(1f, SettingsUI.RoundVolume(2f));
        }

        [Test]
        public void ClearProgress_KeepsSettingsOnly()
        {
            SaveData old = SaveData.CreateDefault();
            old.playerData.energyCores = 90;
            old.RecordClear("level1", Rank.A, 150);
            Bestiary.Record(old, "trojan_horse");
            old.MarkSeen(Story.OpeningKey);
            old.settings.masterVolume = 0.35f;
            old.settings.bloomEnabled = false;

            SaveData fresh = SaveData.CreateKeepingSettings(old);
            Assert.AreEqual(0, fresh.playerData.energyCores);
            Assert.IsFalse(fresh.HasCleared("level1"));
            Assert.AreEqual(0, Bestiary.TotalKills(fresh));
            Assert.IsTrue(Story.ShouldPlayOpening(fresh));
            Assert.AreEqual(0.35f, fresh.settings.masterVolume, 0.0001f);
            Assert.IsFalse(fresh.settings.bloomEnabled);
            Assert.AreEqual(0.8f, SaveData.CreateKeepingSettings(null).settings.masterVolume, 0.0001f);
        }

        // ---------------- 低血量與技能提示 ----------------

        [Test]
        public void LowHp_StartsAtThirtyPercent()
        {
            Assert.IsFalse(LowHpAlert.IsLow(31, 100));
            Assert.IsTrue(LowHpAlert.IsLow(30, 100));
            Assert.IsTrue(LowHpAlert.IsLow(36, 120));
            Assert.IsFalse(LowHpAlert.IsLow(0, 100)); // 已經倒下，改由失敗畫面處理
            Assert.IsFalse(LowHpAlert.IsLow(10, 0));
        }

        [Test]
        public void SkillHints_OnlyShowWhenSomethingIsAvailable()
        {
            Assert.AreEqual("技能樹", SkillHints.ButtonLabel(0));
            StringAssert.Contains("3", SkillHints.ButtonLabel(3));
            Assert.IsEmpty(SkillHints.ResultTip(0));
            StringAssert.Contains("技能樹", SkillHints.ResultTip(2));
            Assert.AreEqual(0, SkillHints.CountAvailable(null));
        }

        [Test]
        public void Result_TipsDoNotRepeat()
        {
            string previous = ResultUI.NextTip();
            for (int i = 0; i < 8; i++)
            {
                string next = ResultUI.NextTip();
                Assert.AreNotEqual(previous, next);
                previous = next;
            }
        }
    }
}
