using System.Collections.Generic;
using NUnit.Framework;

namespace CyberInvasion.Tests
{
    /// <summary>輕鬆模式、失敗提示、停電區、隨機掩體、外觀與新開放通知的單元測試（FR-10.17–10.22）。</summary>
    public class PolishTests
    {
        [TearDown]
        public void Restore()
        {
            EasyMode.End();
            RunRules.End();
        }

        [Test]
        public void Easy_HalvesDamageAndCapsRank()
        {
            SaveData save = SaveData.CreateDefault();
            EasyMode.Begin(save, true);
            Assert.IsFalse(EasyMode.Active, "預設關閉");
            Assert.AreEqual(8, RunRules.ScaleDamage(8));
            Assert.AreEqual(Rank.S, EasyMode.Cap(Rank.S));

            EasyMode.Set(save, true);
            EasyMode.Begin(save, false);
            Assert.IsFalse(EasyMode.Active, "每日挑戰與競技場不套用");

            EasyMode.Begin(save, true);
            Assert.AreEqual(4, RunRules.ScaleDamage(8));
            Assert.AreEqual(1, RunRules.ScaleDamage(1), "至少 1");
            Assert.AreEqual(0, RunRules.ScaleDamage(0));
            Assert.AreEqual(Rank.A, EasyMode.Cap(Rank.SS));
            Assert.AreEqual(Rank.B, EasyMode.Cap(Rank.B));
        }

        [Test]
        public void Easy_IsSaved()
        {
            SaveData save = SaveData.CreateDefault();
            EasyMode.Set(save, true);
            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.IsTrue(EasyMode.IsOn(loaded));
            EasyMode.Set(loaded, false);
            Assert.IsFalse(EasyMode.IsOn(loaded));
        }

        [Test]
        public void DefeatTip_NamesTheEnemyAndTheCounter()
        {
            string bullet = new DamageSource("mitm_sniper", DamageWay.Bullet).Tip();
            StringAssert.StartsWith("提示：", bullet);
            StringAssert.Contains("中間人狙擊手", bullet);
            StringAssert.Contains("子彈", bullet);
            StringAssert.Contains(Bestiary.Find("mitm_sniper").Counter, bullet);
            StringAssert.Contains("神經元核心", new DamageSource("neuron_core" + Bestiary.GuardianSuffix, DamageWay.Touch).Tip(), "守關者算原本的 Boss");
            StringAssert.Contains("自我複製蠕蟲", new DamageSource("replicating_worm_small", DamageWay.Touch).Tip(), "分裂出來的小蠕蟲");
            Assert.IsNull(default(DamageSource).Tip(), "不知道是誰時改用一般提示");
            Assert.IsNull(new DamageSource("test_dummy", DamageWay.Touch).Tip());

            var result = new LevelResult { Victory = false };
            StringAssert.StartsWith("提示：", ResultUI.DefeatTip(result));
        }

        [Test]
        public void Blackout_IsClearNearAndDarkFar()
        {
            Assert.AreEqual(0f, Blackout.AlphaAt(0f), 0.0001f);
            Assert.AreEqual(0f, Blackout.AlphaAt(Blackout.ClearRadius), 0.0001f);
            Assert.AreEqual(Blackout.Darkness, Blackout.AlphaAt(Blackout.DarkRadius), 0.0001f);
            Assert.AreEqual(Blackout.Darkness, Blackout.AlphaAt(40f), 0.0001f);
            Assert.AreEqual(-1, Blackout.SectorOf("level1"));
            Assert.AreEqual(-1, Blackout.SectorOf("level5"));
            Assert.GreaterOrEqual(Blackout.SectorOf("level3"), 0);
        }

        [Test]
        public void Covers_KeepMostAndNeverRepeat()
        {
            Assert.AreEqual(0, CoverShuffle.RemoveCount(0));
            Assert.AreEqual(0, CoverShuffle.RemoveCount(1));
            var random = new System.Random(7);
            for (int covers = 2; covers <= 9; covers++)
            {
                List<int> previous = null;
                for (int run = 0; run < 50; run++)
                {
                    List<int> picked = CoverShuffle.Pick(covers, previous, max => random.Next(max));
                    Assert.That(picked.Count, Is.InRange(1, 2));
                    Assert.Less(picked.Count, covers);
                    CollectionAssert.AllItemsAreUnique(picked);
                    foreach (int index in picked)
                    {
                        Assert.That(index, Is.InRange(0, covers - 1));
                        Assert.IsTrue(previous == null || !previous.Contains(index), "和上一場不同");
                    }

                    previous = picked;
                }
            }
        }

        [Test]
        public void Unlocks_ListEverythingOnce()
        {
            var ids = new List<string>();
            for (int level = 1; level <= 5; level++)
            {
                List<Unlock> list = Unlocks.After("level" + level);
                Assert.LessOrEqual(list.Count, 2, "最多兩張卡片");
                foreach (Unlock unlock in list)
                {
                    ids.Add(level + ":" + unlock.Id);
                    Assert.IsNotNull(unlock.Icon, unlock.Id + " 的圖示");
                }
            }

            CollectionAssert.AreEqual(new[] { "1:phantom", "1:daily", "2:breaker", "3:hunter", "5:arena" }, ids);
            Assert.IsEmpty(Unlocks.After(string.Empty));

            var result = new LevelResult { Victory = true, FirstClear = true, LevelId = "level1" };
            Assert.IsTrue(ResultUI.NewContent(result));
            result.FirstClear = false;
            Assert.IsFalse(ResultUI.NewContent(result), "重玩不再出現");
        }

        [Test]
        public void Cosmetics_MustBeOwnedToSelect()
        {
            SaveData save = SaveData.CreateDefault();
            Cosmetic item = Cosmetics.Bullets[1];
            Assert.AreSame(Cosmetics.Bullets[0], Cosmetics.Selected(save, Cosmetics.Bullet));
            Assert.IsFalse(Cosmetics.Select(save, Cosmetics.Bullet, item));
            Cosmetics.Grant(save, Cosmetics.Bullet, item);
            Assert.IsTrue(Cosmetics.Select(save, Cosmetics.Bullet, item));
            Assert.IsFalse(Cosmetics.Owned(save, Cosmetics.Suit, Cosmetics.Suits[1]), "兩種分開購買");

            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.AreSame(item, Cosmetics.Selected(loaded, Cosmetics.Bullet));
            loaded.playerData.seen[Cosmetics.Bullet] = 99;
            Assert.AreSame(Cosmetics.Bullets[0], Cosmetics.Selected(loaded, Cosmetics.Bullet), "資料不合理時用預設");
        }

        [Test]
        public void Cosmetics_HaveUniqueIdsAndOneFreeDefault()
        {
            foreach (string kind in new[] { Cosmetics.Suit, Cosmetics.Bullet })
            {
                var ids = new HashSet<string>();
                Cosmetic[] items = Cosmetics.All(kind);
                for (int i = 0; i < items.Length; i++)
                {
                    Assert.IsTrue(ids.Add(items[i].Id));
                    Assert.AreEqual(i == 0, items[i].Price == 0);
                }
            }
        }
    }
}
