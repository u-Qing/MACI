using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CyberInvasion.Tests
{
    /// <summary>M3（T16–T21）的純邏輯測試：存檔、技能、關卡解鎖、護盾、冷卻、製作群。</summary>
    public class M3Tests
    {
        private string _directory;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "CyberInvasionTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }

            foreach (Object obj in _created)
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }

            _created.Clear();
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private static SaveData SampleSave()
        {
            SaveData data = SaveData.CreateDefault();
            data.playerData.energyCores = 37;
            data.playerData.cyberChips = 2;
            data.playerData.unlockedSkills["skill_shockwave"] = 1;
            data.playerData.unlockedSkills["skill_armor"] = 1;
            data.RecordClear("level1", Rank.A, 245);
            data.settings.masterVolume = 0.35f;
            data.settings.bloomEnabled = false;
            return data;
        }

        // ---------------- T16 存檔 ----------------

        [Test]
        public void Save_RoundTrip_KeepsAllFields()
        {
            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(SampleSave()));

            Assert.AreEqual(SaveData.CurrentVersion, loaded.saveVersion);
            Assert.AreEqual(1, loaded.progress.levelsCleared);
            Assert.AreEqual(37, loaded.playerData.energyCores);
            Assert.AreEqual(2, loaded.playerData.cyberChips);
            Assert.AreEqual(1, loaded.playerData.unlockedSkills["skill_shockwave"]);
            Assert.AreEqual(1, loaded.playerData.unlockedSkills["skill_armor"]);
            Assert.AreEqual(2, loaded.playerData.unlockedSkills.Count);
            Assert.AreEqual("A", loaded.playerData.bestRank["level1"]);
            Assert.AreEqual(245, loaded.playerData.bestTimeSec["level1"]);
            Assert.AreEqual(0.35f, loaded.settings.masterVolume, 0.0001f);
            Assert.IsFalse(loaded.settings.bloomEnabled);
            Assert.IsTrue(loaded.HasCleared("level1"));
        }

        [Test]
        public void Save_Json_UsesSrsFieldNames()
        {
            string json = SaveSerializer.ToJson(SampleSave());
            foreach (string field in new[]
                     {
                         "\"saveVersion\"", "\"progress\"", "\"levelsCleared\"", "\"playerData\"", "\"energyCores\"",
                         "\"cyberChips\"", "\"unlockedSkills\"", "\"bestRank\"", "\"bestTimeSec\"", "\"settings\"",
                         "\"masterVolume\"", "\"bloomEnabled\""
                     })
            {
                StringAssert.Contains(field, json);
            }
        }

        [Test]
        public void Save_MissingFields_UseDefaults()
        {
            SaveData loaded = SaveSerializer.FromJson("{\"saveVersion\":\"1.0.0\",\"playerData\":{\"energyCores\":5}}");

            Assert.AreEqual(5, loaded.playerData.energyCores);
            Assert.AreEqual(0, loaded.progress.levelsCleared);
            Assert.AreEqual(0, loaded.playerData.unlockedSkills.Count);
            Assert.AreEqual(0.8f, loaded.settings.masterVolume, 0.0001f);
            Assert.IsTrue(loaded.settings.bloomEnabled);
        }

        [Test]
        public void Save_NegativeOrWrongTypes_AreSanitized()
        {
            SaveData loaded = SaveSerializer.FromJson(
                "{\"playerData\":{\"energyCores\":-9,\"unlockedSkills\":{\"a\":1,\"b\":\"x\"}},\"settings\":{\"masterVolume\":3}}");

            Assert.AreEqual(0, loaded.playerData.energyCores);
            Assert.AreEqual(1, loaded.playerData.unlockedSkills.Count);
            Assert.AreEqual(1f, loaded.settings.masterVolume, 0.0001f);
        }

        [Test]
        public void Save_InvalidJson_Throws()
        {
            Assert.Throws<FormatException>(() => SaveSerializer.FromJson("{ not json"));
            Assert.Throws<FormatException>(() => SaveSerializer.FromJson("[1,2,3]"));
        }

        [Test]
        public void FileStore_WriteThenRead_Loaded()
        {
            SaveFileStore.Write(_directory, SampleSave());
            Assert.IsTrue(File.Exists(SaveFileStore.MainPath(_directory)));
            Assert.IsFalse(File.Exists(Path.Combine(_directory, SaveFileStore.TempFile)), "寫完不應留下 save.tmp");

            SaveData loaded;
            string message;
            Assert.AreEqual(SaveReadResult.Loaded, SaveFileStore.Read(_directory, out loaded, out message));
            Assert.AreEqual(37, loaded.playerData.energyCores);
        }

        [Test]
        public void FileStore_Overwrite_KeepsLatest()
        {
            SaveData data = SampleSave();
            SaveFileStore.Write(_directory, data);
            data.playerData.energyCores = 99;
            SaveFileStore.Write(_directory, data);

            SaveData loaded;
            string message;
            SaveFileStore.Read(_directory, out loaded, out message);
            Assert.AreEqual(99, loaded.playerData.energyCores);
        }

        [Test]
        public void FileStore_Missing_ReturnsDefault()
        {
            SaveData loaded;
            string message;
            Assert.AreEqual(SaveReadResult.Missing, SaveFileStore.Read(_directory, out loaded, out message));
            Assert.IsNotNull(loaded);
            Assert.AreEqual(0, loaded.playerData.energyCores);
        }

        [Test]
        public void FileStore_Corrupt_ReturnsDefaultAndKeepsCopy()
        {
            File.WriteAllText(SaveFileStore.MainPath(_directory), "{\"playerData\": {\"energyCores\": 12");

            SaveData loaded;
            string message;
            Assert.AreEqual(SaveReadResult.Corrupt, SaveFileStore.Read(_directory, out loaded, out message));
            Assert.AreEqual(0, loaded.playerData.energyCores);
            Assert.IsTrue(File.Exists(Path.Combine(_directory, SaveFileStore.CorruptFile)));
        }

        // ---------------- T17 技能規則 ----------------

        private SkillNodeData Node(string id, int cost, SkillNodeData prerequisite = null)
        {
            var node = Create<SkillNodeData>();
            node.id = id;
            node.displayName = id;
            node.cost = cost;
            node.prerequisite = prerequisite;
            return node;
        }

        [Test]
        public void SkillRules_EnoughCores_Ok()
        {
            Assert.AreEqual(UnlockCheck.Ok, SkillRules.CanUnlock(Node("q", 10), id => false, 10));
        }

        [Test]
        public void SkillRules_NotEnoughCores()
        {
            Assert.AreEqual(UnlockCheck.NotEnoughCores, SkillRules.CanUnlock(Node("q", 10), id => false, 9));
        }

        [Test]
        public void SkillRules_AlreadyUnlocked()
        {
            Assert.AreEqual(UnlockCheck.AlreadyUnlocked, SkillRules.CanUnlock(Node("q", 10), id => id == "q", 100));
        }

        [Test]
        public void SkillRules_PrerequisiteRequired()
        {
            SkillNodeData root = Node("root", 5);
            SkillNodeData child = Node("child", 5, root);
            Assert.AreEqual(UnlockCheck.PrerequisiteLocked, SkillRules.CanUnlock(child, id => false, 100));
            Assert.AreEqual(UnlockCheck.Ok, SkillRules.CanUnlock(child, id => id == "root", 100));
        }

        [Test]
        public void SkillRules_NullNode_Unknown()
        {
            Assert.AreEqual(UnlockCheck.UnknownSkill, SkillRules.CanUnlock(null, id => false, 100));
        }

        [Test]
        public void SkillDatabase_FindById()
        {
            var database = Create<SkillDatabase>();
            database.skills = new[] { Node("a", 1), Node("b", 2) };
            Assert.AreEqual(2, database.Find("b").cost);
            Assert.IsNull(database.Find("missing"));
        }

        [Test]
        public void CoreWallet_SpendForSkill_DeductsOnlyWhenEnough()
        {
            var wallet = new CoreWallet { Held = 25 };
            Assert.IsTrue(wallet.Spend(20));
            Assert.AreEqual(5, wallet.Held);
            Assert.IsFalse(wallet.Spend(10));
            Assert.AreEqual(5, wallet.Held, "核心不足時不扣除（TC-SKL-01）");
        }

        // ---------------- T18 護盾與冷卻 ----------------

        [Test]
        public void Shield_AbsorbsUpToAmount()
        {
            var shield = new ShieldMeter();
            shield.Activate(30, 3f);
            Assert.AreEqual(0, shield.Absorb(20));
            Assert.AreEqual(10, shield.Remaining);
            Assert.AreEqual(5, shield.Absorb(15), "超出護盾的部分扣 HP");
            Assert.IsFalse(shield.Active);
            Assert.AreEqual(8, shield.Absorb(8), "護盾用完後不再吸收");
        }

        [Test]
        public void Shield_ExpiresAfterDuration()
        {
            var shield = new ShieldMeter();
            shield.Activate(30, 3f);
            shield.Tick(2.9f);
            Assert.IsTrue(shield.Active);
            shield.Tick(0.2f);
            Assert.IsFalse(shield.Active);
            Assert.AreEqual(10, shield.Absorb(10));
        }

        [Test]
        public void Cooldown_RatioCountsDown()
        {
            var cooldown = new SkillCooldown();
            Assert.IsTrue(cooldown.Ready);
            cooldown.Start(5f);
            Assert.IsFalse(cooldown.Ready);
            Assert.AreEqual(1f, cooldown.Ratio, 0.0001f);
            cooldown.Tick(2f);
            Assert.AreEqual(0.6f, cooldown.Ratio, 0.0001f);
            cooldown.Tick(0f);
            Assert.AreEqual(3f, cooldown.Remaining, 0.0001f, "暫停時 deltaTime = 0，不倒數");
            cooldown.Tick(3f);
            Assert.IsTrue(cooldown.Ready);
            Assert.AreEqual(0f, cooldown.Ratio, 0.0001f);
        }

        // ---------------- T19 關卡解鎖（TC-LVL-04、05） ----------------

        private LevelData Level(string id, int number, bool implemented)
        {
            var level = Create<LevelData>();
            level.levelId = id;
            level.levelNumber = number;
            level.implemented = implemented;
            return level;
        }

        [Test]
        public void Progression_OnlyImplementedLevels_Sorted()
        {
            LevelData l1 = Level("level1", 1, true);
            LevelData l2 = Level("level2", 2, true);
            LevelData l3 = Level("level3", 3, false);
            LevelData l5 = Level("level5", 5, true);

            List<LevelData> playable = LevelProgression.Playable(new[] { l5, l3, l2, l1 });
            CollectionAssert.AreEqual(new[] { l1, l2, l5 }, playable);
        }

        [Test]
        public void Progression_SkipsUnimplementedLevels()
        {
            LevelData l1 = Level("level1", 1, true);
            LevelData l2 = Level("level2", 2, true);
            LevelData l3 = Level("level3", 3, false);
            LevelData l4 = Level("level4", 4, false);
            LevelData l5 = Level("level5", 5, true);
            LevelData[] all = { l1, l2, l3, l4, l5 };
            var cleared = new HashSet<string>();

            Assert.IsTrue(LevelProgression.IsUnlocked(all, l1, cleared.Contains));
            Assert.IsFalse(LevelProgression.IsUnlocked(all, l2, cleared.Contains));

            cleared.Add("level1");
            Assert.IsTrue(LevelProgression.IsUnlocked(all, l2, cleared.Contains));
            Assert.IsFalse(LevelProgression.IsUnlocked(all, l5, cleared.Contains));

            cleared.Add("level2");
            Assert.IsTrue(LevelProgression.IsUnlocked(all, l5, cleared.Contains), "通關第 2 關就解鎖第 5 關（TC-LVL-05）");
            Assert.IsFalse(LevelProgression.IsUnlocked(all, l3, cleared.Contains), "未實作的關卡不解鎖");
            Assert.AreEqual(l5, LevelProgression.Next(all, l2));
            Assert.IsNull(LevelProgression.Next(all, l5));
        }

        [Test]
        public void Progression_UsesSaveData()
        {
            LevelData l1 = Level("level1", 1, true);
            LevelData l2 = Level("level2", 2, true);
            LevelData[] all = { l1, l2 };
            SaveData save = SaveData.CreateDefault();

            Assert.IsFalse(LevelProgression.IsUnlocked(all, l2, save));
            save.RecordClear("level1", Rank.C, 500);
            Assert.IsTrue(LevelProgression.IsUnlocked(all, l2, save));
        }

        // ---------------- 製作群 ----------------

        [Test]
        public void Credits_RichTextContainsSections()
        {
            var credits = Create<CreditsData>();
            credits.sections = new[] { new CreditsSection { heading = "程式", lines = new[] { "羅雨涵" } } };
            string text = credits.ToRichText();
            StringAssert.Contains(credits.title, text);
            StringAssert.Contains("程式", text);
            StringAssert.Contains("羅雨涵", text);
        }
    }
}
