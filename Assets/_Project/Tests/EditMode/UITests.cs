using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>介面的單元測試：血條顏色、暈影、冷卻文字、主選單進度、關卡預覽與載入提示（SRS §4.2、§4.6）。</summary>
    public class UITests
    {
        [Test]
        public void BarColor_ChangesAtHalfAndQuarter()
        {
            Color healthy = HudExtras.BarColor(1f);
            Color warn = HudExtras.BarColor(0.5f);
            Color danger = HudExtras.BarColor(0.25f);
            Assert.AreEqual(healthy, HudExtras.BarColor(0.51f));
            Assert.AreEqual(warn, HudExtras.BarColor(0.26f));
            Assert.AreNotEqual(healthy, warn);
            Assert.AreNotEqual(warn, danger);
        }

        [Test]
        public void Vignette_OnlyShowsAtLowHealth()
        {
            Assert.AreEqual(0f, HudExtras.VignetteAlpha(1f));
            Assert.AreEqual(0f, HudExtras.VignetteAlpha(0.31f));
            Assert.Greater(HudExtras.VignetteAlpha(LowHpAlert.LowRatio), 0f); // 和心跳聲同時出現
            Assert.Greater(HudExtras.VignetteAlpha(0.1f), HudExtras.VignetteAlpha(0.3f));
            Assert.AreEqual(0f, HudExtras.VignetteAlpha(0f)); // 死亡後關閉
        }

        [Test]
        public void CooldownText_Format()
        {
            Assert.AreEqual(string.Empty, HudExtras.CooldownText(0f));
            Assert.AreEqual("8", HudExtras.CooldownText(7.2f));
            Assert.AreEqual("3", HudExtras.CooldownText(3f));
            Assert.AreEqual("1.8", HudExtras.CooldownText(1.75f));
        }

        [Test]
        public void LoadingTip_NeverRepeatsImmediately()
        {
            for (int i = 0; i < LoadingSkin.Tips.Length; i++)
            {
                Assert.IsNotEmpty(LoadingSkin.Tips[i]);
                int next = LoadingSkin.NextTip(i, i);
                Assert.AreNotEqual(i, next);
                Assert.That(next, Is.InRange(0, LoadingSkin.Tips.Length - 1));
            }
        }

        [Test]
        public void MenuProgress_SplitsIntoTwoLines()
        {
            Assert.AreEqual("已通關 2 / 5\n核心 45　晶片 6", MenuProgress.TwoLines("已通關 2 / 5　核心 45　晶片 6"));
        }

        [Test]
        public void HeroProfiles_CoverEveryHero()
        {
            foreach (Hero hero in HeroRoster.All)
            {
                HeroProfile profile = HeroProfiles.Find(hero.Id);
                Assert.IsNotNull(profile, hero.Id);
                StringAssert.StartsWith(profile.RealName, hero.Bio);
                string[] values = CharactersUI.Values(profile);
                Assert.AreEqual(CharactersUI.Fields.Length, values.Length);
                foreach (string value in values)
                {
                    Assert.IsNotEmpty(value);
                }
            }
        }

        [Test]
        public void MenuProgress_CountsClearedLevels()
        {
            var first = ScriptableObject.CreateInstance<LevelData>();
            first.levelId = "level1";
            var second = ScriptableObject.CreateInstance<LevelData>();
            second.levelId = "level2";
            var levels = new List<LevelData> { first, second };

            SaveData save = SaveData.CreateDefault();
            StringAssert.Contains("尚未開始", MenuProgress.Describe(levels, save));
            StringAssert.Contains("尚未開始", MenuProgress.Describe(levels, null));

            save.RecordClear("level1", Rank.A, 200);
            save.playerData.energyCores = 45;
            string text = MenuProgress.Describe(levels, save);
            StringAssert.Contains("1 / 2", text);
            StringAssert.Contains("45", text);

            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void LevelPreview_ListsSectorsAndIgnoresMissingPrefabs()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            level.sectors = new[]
            {
                new SectorConfig
                {
                    displayName = "冷卻樓層",
                    waves = new[] { new WaveConfig { entries = new[] { new WaveEntry { prefab = null, count = 3 } } } }
                },
                new SectorConfig { displayName = "拜占庭崩解體", type = SectorType.Boss }
            };

            Assert.AreEqual("冷卻樓層 → Boss", LevelPreviewUI.SectorLine(level));
            Assert.IsEmpty(LevelPreviewUI.Roster(level));
            Object.DestroyImmediate(level);
        }

        [Test]
        public void Portraits_ExistForAllMonsters()
        {
            string[] files = Directory.GetFiles("Assets/_Project/Resources/Portraits", "*.png");
            Assert.AreEqual(25, files.Length);
        }
    }
}
