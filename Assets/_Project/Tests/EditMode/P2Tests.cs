using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>P2 功能的單元測試：晶片、技能升級與分支、存檔備份與升級、小地圖、怪物能力計算、地圖檔。</summary>
    public class P2Tests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "CyberInvasionP2_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        private static SkillNodeData Node(SkillType type, SkillEffect effect, float value, float cooldown)
        {
            var node = ScriptableObject.CreateInstance<SkillNodeData>();
            node.id = "test_" + effect;
            node.type = type;
            node.effect = effect;
            node.value = value;
            node.cooldown = cooldown;
            node.cost = 40;
            return node;
        }

        // ---------------- 晶片（TC-RES-04、05）----------------

        [Test]
        public void RankChips_OnlyPayTheDifference()
        {
            Assert.AreEqual(2, ChipRules.RankChips(false, Rank.C, Rank.A));
            Assert.AreEqual(0, ChipRules.RankChips(true, Rank.A, Rank.A));
            Assert.AreEqual(1, ChipRules.RankChips(true, Rank.A, Rank.S));
            Assert.AreEqual(0, ChipRules.RankChips(true, Rank.S, Rank.S));

            Assert.AreEqual(0, ChipRules.RankChips(false, Rank.C, Rank.C));
            Assert.AreEqual(1, ChipRules.RankChips(true, Rank.C, Rank.B));
        }

        [Test]
        public void PartChips_AreRepeatable_AndLostOnFailure()
        {
            var go = new GameObject("Resources");
            try
            {
                var resources = go.AddComponent<ResourceSystem>();
                for (int run = 0; run < 2; run++)
                {
                    resources.AddRunChips(1);
                    resources.AddRunChips(1);
                    resources.CommitRun(null, false);
                }

                Assert.AreEqual(4, resources.CyberChips);

                resources.AddRunChips(1);
                resources.DiscardRun();
                Assert.AreEqual(4, resources.CyberChips);
                Assert.AreEqual(0, resources.RunChips);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        // ---------------- 技能（TC-SKL-03、04）----------------

        [Test]
        public void Upgrade_CostsTwoThenFour_AndStopsAtLevelThree()
        {
            SkillNodeData node = Node(SkillType.Passive, SkillEffect.MaxHp, 20f, 0f);
            Assert.AreEqual(UpgradeCheck.Locked, SkillRules.CanUpgrade(node, 0, 99));
            Assert.AreEqual(UpgradeCheck.NotEnoughChips, SkillRules.CanUpgrade(node, 1, 1));
            Assert.AreEqual(UpgradeCheck.Ok, SkillRules.CanUpgrade(node, 1, 2));
            Assert.AreEqual(4, SkillRules.UpgradeCost(node, 2));
            Assert.AreEqual(UpgradeCheck.NotEnoughChips, SkillRules.CanUpgrade(node, 2, 3));
            Assert.AreEqual(UpgradeCheck.MaxLevel, SkillRules.CanUpgrade(node, 3, 99));
        }

        [Test]
        public void Levels_ImproveActiveAndPassiveSkills()
        {
            SkillNodeData armor = Node(SkillType.Passive, SkillEffect.MaxHp, 20f, 0f);
            Assert.AreEqual(30f, SkillLevels.Value(armor, 2), 0.001f);
            Assert.AreEqual(40f, SkillLevels.Value(armor, 3), 0.001f);

            SkillNodeData magnet = Node(SkillType.Passive, SkillEffect.PickupRange, 2f, 0f);
            Assert.AreEqual(2.5f, SkillLevels.Value(magnet, 2), 0.001f);

            SkillNodeData shockwave = Node(SkillType.Active, SkillEffect.Shockwave, 30f, 5f);
            Assert.AreEqual(37.5f, SkillLevels.Value(shockwave, 2), 0.001f);
            Assert.AreEqual(5f, SkillLevels.Cooldown(shockwave, 2), 0.001f);

            SkillNodeData shield = Node(SkillType.Active, SkillEffect.Shield, 30f, 8f);
            Assert.AreEqual(7.2f, SkillLevels.Cooldown(shield, 2), 0.001f);
            Assert.AreEqual(30f, SkillLevels.Value(shield, 3), 0.001f);
        }

        [Test]
        public void AdvancedNode_NeedsPrerequisite()
        {
            SkillNodeData basic = Node(SkillType.Active, SkillEffect.Shockwave, 30f, 5f);
            SkillNodeData advanced = Node(SkillType.Passive, SkillEffect.ShockwaveRadius, 1.5f, 0f);
            advanced.prerequisite = basic;
            Assert.AreEqual(UnlockCheck.PrerequisiteLocked, SkillRules.CanUnlock(advanced, id => false, 999));
            Assert.AreEqual(UnlockCheck.Ok, SkillRules.CanUnlock(advanced, id => id == basic.id, 40));
        }

        [Test]
        public void Cooldown_Extend_DelaysReadySkill()
        {
            var cooldown = new SkillCooldown();
            cooldown.Extend(1.5f);
            Assert.IsFalse(cooldown.Ready);
            Assert.AreEqual(1f, cooldown.Ratio, 0.001f);
            cooldown.Tick(1.5f);
            Assert.IsTrue(cooldown.Ready);
        }

        // ---------------- 存檔（TC-SAV-02–04）----------------

        private static SaveData WithCores(int cores)
        {
            SaveData data = SaveData.CreateDefault();
            data.playerData.energyCores = cores;
            return data;
        }

        [Test]
        public void SecondWrite_KeepsPreviousVersionAsBackup()
        {
            SaveFileStore.Write(_directory, WithCores(11));
            SaveFileStore.Write(_directory, WithCores(22));
            string backup = File.ReadAllText(Path.Combine(_directory, SaveFileStore.BackupFile));
            Assert.AreEqual(11, SaveSerializer.FromJson(backup).playerData.energyCores);
        }

        [Test]
        public void CorruptMainFile_FallsBackToBackup()
        {
            SaveFileStore.Write(_directory, WithCores(11));
            SaveFileStore.Write(_directory, WithCores(22));
            File.WriteAllText(SaveFileStore.MainPath(_directory), "{ broken");

            SaveData loaded;
            string message;
            Assert.AreEqual(SaveReadResult.RecoveredFromBackup, SaveFileStore.Read(_directory, out loaded, out message));
            Assert.AreEqual(11, loaded.playerData.energyCores);
        }

        [Test]
        public void Read_BrieflyLockedFile_WaitsInsteadOfUsingDefaults()
        {
            SaveFileStore.Write(_directory, WithCores(33));
            var locked = new FileStream(SaveFileStore.MainPath(_directory), FileMode.Open, FileAccess.Read, FileShare.None);
            var release = new System.Threading.Thread(() =>
            {
                System.Threading.Thread.Sleep(150);
                locked.Dispose();
            });
            release.Start();

            SaveData loaded;
            string message;
            SaveReadResult result = SaveFileStore.Read(_directory, out loaded, out message);
            release.Join();
            Assert.AreEqual(SaveReadResult.Loaded, result, message);
            Assert.AreEqual(33, loaded.playerData.energyCores);
        }

        [Test]
        public void OldVersion_IsUpgraded()
        {
            File.WriteAllText(SaveFileStore.MainPath(_directory),
                "{\"saveVersion\":\"0.9.0\",\"energyCores\":35,\"unlockedSkills\":[\"skill_shockwave\",\"skill_armor\"]}");

            SaveData loaded;
            string message;
            Assert.AreEqual(SaveReadResult.Loaded, SaveFileStore.Read(_directory, out loaded, out message));
            Assert.AreEqual(SaveData.CurrentVersion, loaded.saveVersion);
            Assert.AreEqual(35, loaded.playerData.energyCores);
            Assert.AreEqual(1, loaded.playerData.unlockedSkills["skill_armor"]);
        }

        [Test]
        public void NewerVersion_IsResetSafely()
        {
            File.WriteAllText(SaveFileStore.MainPath(_directory), "{\"saveVersion\":\"9.9.9\",\"playerData\":{\"energyCores\":5}}");

            SaveData loaded;
            string message;
            Assert.AreEqual(SaveReadResult.ResetByVersion, SaveFileStore.Read(_directory, out loaded, out message));
            Assert.AreEqual(0, loaded.playerData.energyCores);
            Assert.IsTrue(File.Exists(Path.Combine(_directory, SaveFileStore.CorruptFile)));
        }

        // ---------------- 小地圖（TC-LVL-06）----------------

        [Test]
        public void Minimap_PointsToNextSector()
        {
            var states = new List<Sector.Phase> { Sector.Phase.Cleared, Sector.Phase.Waiting, Sector.Phase.Waiting };
            Assert.AreEqual(1, MinimapMath.CurrentIndex(states));
            states[1] = Sector.Phase.Cleared;
            states[2] = Sector.Phase.Cleared;
            Assert.AreEqual(2, MinimapMath.CurrentIndex(states));
            Assert.AreEqual(-90f, MinimapMath.ArrowAngle(Vector2.zero, Vector2.right), 0.01f);
            Assert.AreEqual(0f, MinimapMath.ArrowAngle(Vector2.zero, Vector2.up), 0.01f);
        }

        [Test]
        public void Minimap_SkippedEncounterDoesNotHoldTheArrow()
        {
            // 遭遇戰沒清光就往前走：第 1 區還在戰鬥中
            var states = new List<Sector.Phase> { Sector.Phase.Running, Sector.Phase.Running, Sector.Phase.Waiting };
            Assert.AreEqual(1, MinimapMath.CurrentIndex(states));
            states[1] = Sector.Phase.Cleared;
            Assert.AreEqual(2, MinimapMath.CurrentIndex(states));
        }

        // ---------------- 區域清除（TC-LVL-01）----------------

        [Test]
        public void Sector_BossAreaIsNotClearedBySummons()
        {
            Assert.IsTrue(Sector.WaveCleared(SectorType.Lockdown, 0, false));
            Assert.IsFalse(Sector.WaveCleared(SectorType.Lockdown, 1, false));
            Assert.IsFalse(Sector.WaveCleared(SectorType.Lockdown, 0, true)); // 下一波或守關者還沒出場
            Assert.IsFalse(Sector.WaveCleared(SectorType.Boss, 0, false));
        }

        // ---------------- 怪物能力（TC-ENM-02）----------------

        [Test]
        public void Debuffs_CombineCorrectly()
        {
            Assert.AreEqual(1f, PlayerDebuffs.MoveMultiplier(false, false, false));
            Assert.AreEqual(0f, PlayerDebuffs.MoveMultiplier(true, true, true));
            Assert.AreEqual(-1f, PlayerDebuffs.MoveMultiplier(false, true, false));
            Assert.Less(PlayerDebuffs.MoveMultiplier(false, false, true), 1f);
        }

        [Test]
        public void BeamHit_UsesDistanceToSegment()
        {
            Assert.AreEqual(1f, EnemyTools.DistanceToSegment(new Vector2(2f, 1f), Vector2.zero, new Vector2(5f, 0f)), 0.001f);
            Assert.AreEqual(3f, EnemyTools.DistanceToSegment(new Vector2(8f, 0f), Vector2.zero, new Vector2(5f, 0f)), 0.001f);
        }

        [Test]
        public void OverfitDash_SnapsToEightDirections()
        {
            Vector2 direction = EnemyTools.SnapToEight(new Vector2(5f, 1f));
            Assert.AreEqual(1f, direction.x, 0.001f);
            Assert.AreEqual(0f, direction.y, 0.001f);
            direction = EnemyTools.SnapToEight(new Vector2(1f, 0.9f));
            Assert.AreEqual(direction.x, direction.y, 0.001f);
        }

        [Test]
        public void FinalBoss_SummonsAtThreeThresholds()
        {
            Assert.AreEqual(0, BossSummon.WavesDue(0.9f));
            Assert.AreEqual(1, BossSummon.WavesDue(0.75f));
            Assert.AreEqual(2, BossSummon.WavesDue(0.4f));
            Assert.AreEqual(3, BossSummon.WavesDue(0.1f));
        }

        [Test]
        public void SpiralPattern_RotatesEachWave()
        {
            Vector2[] first = BossAttackMath.WaveDirections(BossAttackPattern.Spiral, Vector2.down, 4, 0f, 0);
            Vector2[] second = BossAttackMath.WaveDirections(BossAttackPattern.Spiral, Vector2.down, 4, 0f, 1);
            Assert.AreEqual(4, first.Length);
            Assert.AreEqual(90f, Vector2.Angle(first[0], first[1]), 0.1f);
            Assert.AreEqual(BossAttackMath.SpiralStep, Vector2.Angle(first[0], second[0]), 0.1f);
        }

        // ---------------- 結算與地圖檔 ----------------

        [Test]
        public void RankLetter_SettlesAtNormalSize()
        {
            Assert.Greater(ResultFx.PopScale(0f), 2f);
            Assert.AreEqual(1f, ResultFx.PopScale(1f), 0.001f);
        }

        [Test]
        public void MapFiles_HavePlayerBossAndAllSectors()
        {
            for (int level = 1; level <= 5; level++)
            {
                string text = File.ReadAllText("Assets/_Project/Data/Maps/level" + level + ".txt");
                Assert.AreEqual(1, text.Split('P').Length - 1, "關卡 " + level + " 玩家起點");
                Assert.AreEqual(1, text.Split('B').Length - 1, "關卡 " + level + " Boss 位置");
                for (int i = 0; i < 4; i++)
                {
                    Assert.IsTrue(text.Contains(i.ToString()), "關卡 " + level + " 缺少第 " + i + " 區");
                }

                Assert.AreEqual(6, text.Split('G').Length - 1, "關卡 " + level + " 閘門格數");
            }
        }
    }
}
