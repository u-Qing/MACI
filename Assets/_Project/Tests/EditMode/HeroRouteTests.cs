using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>角色與岔路的單元測試（FR-11、TC-HER、TC-RTE）。</summary>
    public class HeroRouteTests
    {
        private static SaveData Cleared(params string[] levels)
        {
            var save = new SaveData();
            foreach (string level in levels)
            {
                save.RecordClear(level, Rank.B, 200);
            }

            return save;
        }

        // ---------------- 角色 ----------------

        [Test]
        public void DefaultHero_MatchesPlayerStats()
        {
            var stats = ScriptableObject.CreateInstance<PlayerStats>();
            var modifiers = new RunModifiers();
            HeroRoster.Apply(HeroRoster.Default, stats, modifiers);
            var original = ScriptableObject.CreateInstance<PlayerStats>();
            Assert.AreEqual(original.maxHp, stats.maxHp);
            Assert.AreEqual(original.moveSpeed, stats.moveSpeed, 0.001f);
            Assert.AreEqual(original.bulletDamage, stats.bulletDamage);
            Assert.AreEqual(original.fireRate, stats.fireRate, 0.001f);
            Assert.AreEqual(original.bulletSpeed, stats.bulletSpeed, 0.001f);
            Assert.AreEqual(original.bulletLifetime, stats.bulletLifetime, 0.001f);
            Assert.AreEqual(original.dodgeCooldown, stats.dodgeCooldown, 0.001f);
            Assert.AreEqual(0, modifiers.Pellets);
            Assert.AreEqual(0, modifiers.Pierce);
            Assert.AreEqual(RunModifiers.BaseCounterDamage, modifiers.CounterDamage, 0.001f);
            Assert.AreEqual(RunModifiers.BaseCounterSeconds, modifiers.CounterSeconds, 0.001f);
        }

        [Test]
        public void Heroes_UnlockByLevel_AndSelectionIsSaved()
        {
            SaveData save = Cleared();
            Hero phantom = HeroRoster.Find("phantom");
            Assert.IsTrue(HeroRoster.IsUnlocked(save, HeroRoster.Default));
            Assert.IsFalse(HeroRoster.Select(save, phantom));
            Assert.AreSame(HeroRoster.Default, HeroRoster.Selected(save));

            save = Cleared("level1");
            Assert.IsTrue(HeroRoster.Select(save, phantom));
            Assert.AreSame(phantom, HeroRoster.Selected(save));
            Assert.IsFalse(HeroRoster.IsUnlocked(save, HeroRoster.Find("breaker")));
            Assert.IsFalse(HeroRoster.IsUnlocked(save, HeroRoster.Find("hunter")));
        }

        [Test]
        public void BadSelection_FallsBackToDefault()
        {
            Assert.AreSame(HeroRoster.Default, HeroRoster.Selected(null));
            foreach (int index in new[] { -1, 99, 1 })
            {
                SaveData save = Cleared(); // 1 = 幻影，還沒開放
                save.playerData.seen = new Dictionary<string, int> { { "hero", index } };
                Assert.AreSame(HeroRoster.Default, HeroRoster.Selected(save), index.ToString());
            }
        }

        [Test]
        public void Heroes_AreComplete()
        {
            var ids = new HashSet<string>();
            foreach (Hero hero in HeroRoster.All)
            {
                Assert.IsNotEmpty(hero.Bio);
                Assert.LessOrEqual(hero.Bio.Length, 32, "人設最多兩行");
                Assert.IsNotEmpty(hero.Quote);
                Assert.IsTrue(ids.Add(hero.Id), hero.Id);
                Assert.IsNotEmpty(hero.Name);
                Assert.IsNotEmpty(hero.Trait);
                Assert.Greater(hero.MaxHp, 0);
                Assert.Greater(hero.Range, 5f, hero.Id);
                string folder = "Assets/_Project/Resources/Characters/" + hero.Id + "/";
                Assert.IsTrue(File.Exists(folder + "portrait.png"), hero.Id);
                Assert.IsTrue(File.Exists(folder + "avatar.png"), hero.Id);
                if (hero == HeroRoster.Default)
                {
                    continue;
                }

                foreach (string file in new[] { "player", "player_face", "player_dodge", "player_down" })
                {
                    Assert.IsTrue(File.Exists(folder + file + ".png"), hero.Id + " " + file);
                }

                for (int i = 0; i < HeroSkin.MoveFrames; i++)
                {
                    Assert.IsTrue(File.Exists(folder + "player_move_" + i + ".png"), hero.Id + " " + i);
                }
            }
        }

        // ---------------- 岔路 ----------------

        [Test]
        public void MapFiles_HaveRouteInFirstFourLevels()
        {
            for (int level = 1; level <= 5; level++)
            {
                string text = File.ReadAllText("Assets/_Project/Data/Maps/level" + level + ".txt");
                int gates = text.Split('R').Length - 1;
                int portals = text.Split('T').Length - 1;
                Assert.AreEqual(level == 5 ? 0 : level == 4 ? 2 : 4, gates, "關卡 " + level + " 岔路閘門格數");
                Assert.AreEqual(level == 4 ? 1 : 0, portals, "關卡 " + level + " 傳送點");
                Assert.AreEqual(level != 5, text.Contains("4"), "關卡 " + level + " 岔路地板");
            }
        }

        private static int CountSectors(LevelData level)
        {
            int count = 0;
            foreach (SectorConfig sector in level.AllSectors())
            {
                count += sector != null ? 1 : 0;
            }

            return count;
        }

        [Test]
        public void Route_WithoutWaves_DoesNotExist()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            level.sectors = new[] { new SectorConfig { displayName = "A" }, new SectorConfig { displayName = "B", type = SectorType.Boss } };
            Assert.IsFalse(level.route.Exists);
            Assert.AreEqual(2, CountSectors(level));
            Assert.AreEqual("A → Boss", LevelPreviewUI.SectorLine(level));

            level.route.replaces = 0;
            level.route.sector = new SectorConfig { displayName = "C", waves = new[] { new WaveConfig() } };
            Assert.IsTrue(level.route.Exists);
            Assert.AreEqual(3, CountSectors(level));
            Assert.AreEqual("A／岔路：C → Boss", LevelPreviewUI.SectorLine(level));
        }

        [Test]
        public void Sign_StaysOnTheRoomSide()
        {
            Assert.Less(RouteSign.Place(Vector2.zero, new Vector2(-8f, 3f), false).x, -3f);
            Assert.AreEqual(0f, RouteSign.Place(Vector2.zero, new Vector2(-8f, 3f), false).y, 0.001f);
            Assert.Greater(RouteSign.Place(Vector2.zero, new Vector2(-8f, 3f), true).y, 2f);
        }
    }
}
