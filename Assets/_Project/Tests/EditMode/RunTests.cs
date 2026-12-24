using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>FR-10 重玩玩法的單元測試：精準閃避的判定、三選一強化的抽選與效果、威脅等級的數值與解鎖。</summary>
    public class RunTests
    {
        [TearDown]
        public void Restore()
        {
            ThreatLevel.TestLevel = -1;
            ThreatLevel.Select(0);
            ThreatLevel.End();
        }

        private static void SetThreat(int level)
        {
            ThreatLevel.TestLevel = level;
            ThreatLevel.Begin("level1");
        }

        private static Perk Find(string id)
        {
            foreach (Perk perk in PerkRules.All)
            {
                if (perk.Id == id)
                {
                    return perk;
                }
            }

            Assert.Fail("沒有強化 " + id);
            return null;
        }

        private static PerkContext Healthy()
        {
            return new PerkContext { HpRatio = 0.7f, HasActiveSkill = true, HasShockwave = true, CanCounter = true };
        }

        private static List<Perk> Draw(PerkContext context, ICollection<Perk> taken, int seed)
        {
            var random = new System.Random(seed);
            return PerkRules.Draw(PerkRules.All, taken, context, PerkRules.Choices, max => random.Next(max));
        }

        // ---------------- 單場加成 ----------------

        [Test]
        public void Modifiers_AreNeutralByDefault()
        {
            var modifiers = new RunModifiers();
            Assert.AreEqual(1f, modifiers.TotalDamage);
            Assert.AreEqual(1f, modifiers.BulletDamage);
            Assert.AreEqual(1f, modifiers.FireRate);
            Assert.AreEqual(1f, modifiers.MoveSpeed);
            Assert.AreEqual(1f, modifiers.DodgeCooldown);
            Assert.AreEqual(1f, modifiers.SkillCooldown);
            Assert.AreEqual(1f, modifiers.BulletSize);
            Assert.AreEqual(0, modifiers.SideShots + modifiers.Pierce + modifiers.BonusChips);
            Assert.AreEqual(7, modifiers.ScaleTaken(7));
        }

        [Test]
        public void Counter_RaisesDamageOnlyWhileActive()
        {
            var modifiers = new RunModifiers { Damage = 1.2f };
            Assert.AreEqual(1.2f, modifiers.TotalDamage, 0.0001f);
            modifiers.Countering = true;
            Assert.AreEqual(1.8f, modifiers.TotalDamage, 0.0001f);
        }

        [Test]
        public void DamageTaken_RoundsAndNeverDropsBelowOne()
        {
            var modifiers = new RunModifiers { DamageTaken = 0.75f };
            Assert.AreEqual(12, modifiers.ScaleTaken(16));
            Assert.AreEqual(1, modifiers.ScaleTaken(1));
            Assert.AreEqual(0, modifiers.ScaleTaken(0));
        }

        // ---------------- 精準閃避 ----------------

        private static bool WillHit(Vector2 offset, Vector2 velocity)
        {
            return PerfectDodgeRules.WillHit(offset, velocity, PerfectDodgeRules.BulletReach, PerfectDodgeRules.Window);
        }

        [Test]
        public void PerfectDodge_NeedsAnImmediateThreat()
        {
            Assert.IsTrue(WillHit(new Vector2(2f, 0f), new Vector2(-8f, 0f)), "0.2 秒左右就會打中");
            Assert.IsFalse(WillHit(new Vector2(5f, 0f), new Vector2(-8f, 0f)), "還很遠");
            Assert.IsFalse(WillHit(new Vector2(2f, 0f), new Vector2(8f, 0f)), "正在遠離");
            Assert.IsFalse(WillHit(new Vector2(2f, 1.2f), new Vector2(-8f, 0f)), "會從旁邊飛過");
            Assert.IsFalse(WillHit(new Vector2(0.3f, 0f), Vector2.zero), "沒有在動");
        }

        [Test]
        public void PerfectDodge_FastBulletsThatPassWithinTheWindowCount()
        {
            Assert.IsTrue(WillHit(new Vector2(3f, 0.3f), new Vector2(-30f, 0f)), "窗口內就會穿過玩家");
        }

        // ---------------- 強化清單 ----------------

        [Test]
        public void Perks_AreCompleteAndUnique()
        {
            Assert.AreEqual(12, PerkRules.All.Length);
            var ids = new HashSet<string>();
            var names = new HashSet<string>();
            foreach (Perk perk in PerkRules.All)
            {
                Assert.IsTrue(ids.Add(perk.Id), "重複的 id：" + perk.Id);
                Assert.IsTrue(names.Add(perk.Name), "重複的名稱：" + perk.Name);
                Assert.IsNotEmpty(perk.Text, perk.Id);
                Assert.IsNotNull(perk.Cost, perk.Id);
                Assert.IsNotNull(Resources.Load<Sprite>("SkillIcons/" + perk.Icon), "找不到圖示：" + perk.Icon);
            }
        }

        [Test]
        public void Perks_AllHaveAnEffect()
        {
            foreach (Perk perk in PerkRules.All)
            {
                var before = new RunModifiers();
                var after = new RunModifiers();
                perk.Apply(after);
                bool changed = perk.Heal > 0;
                foreach (PropertyInfo property in typeof(RunModifiers).GetProperties())
                {
                    changed |= !Equals(property.GetValue(before, null), property.GetValue(after, null));
                }

                Assert.IsTrue(changed, perk.Name + " 沒有任何效果");
            }
        }

        [Test]
        public void Perks_NumbersMatchTheirText()
        {
            var m = new RunModifiers();
            Find("heavy").Apply(m);
            Assert.AreEqual(1.7f, m.BulletDamage, 0.0001f);
            Assert.AreEqual(0.65f, m.FireRate, 0.0001f);

            m = new RunModifiers();
            Find("rapid").Apply(m);
            Assert.AreEqual(0.8f, m.BulletDamage, 0.0001f);
            Assert.AreEqual(1.4f, m.FireRate, 0.0001f);

            m = new RunModifiers();
            Find("glass").Apply(m);
            Assert.AreEqual(1.3f, m.Damage, 0.0001f);
            Assert.AreEqual(1.3f, m.DamageTaken, 0.0001f);

            m = new RunModifiers();
            Find("armor").Apply(m);
            Assert.AreEqual(0.75f, m.DamageTaken, 0.0001f);
            Assert.AreEqual(0.92f, m.MoveSpeed, 0.0001f);

            m = new RunModifiers();
            Find(PerkRules.Counter).Apply(m);
            Assert.AreEqual(2f, m.CounterDamage);
            Assert.AreEqual(3f, m.CounterSeconds);
            Assert.AreEqual(40, Find(PerkRules.Repair).Heal);
        }

        // ---------------- 抽選 ----------------

        [Test]
        public void Draw_GivesThreeDifferentPerksThatWereNotTaken()
        {
            var taken = new List<Perk> { Find("heavy"), Find("rapid"), Find("glass") };
            for (int seed = 0; seed < 200; seed++)
            {
                List<Perk> offer = Draw(Healthy(), taken, seed);
                Assert.AreEqual(3, offer.Count);
                Assert.AreEqual(3, new HashSet<Perk>(offer).Count, "同一次不重複");
                foreach (Perk perk in offer)
                {
                    Assert.IsFalse(taken.Contains(perk), "拿過的不再出現：" + perk.Name);
                }
            }
        }

        [Test]
        public void Draw_OffersRepairByHealth()
        {
            Perk repair = Find(PerkRules.Repair);
            var taken = new List<Perk> { repair }; // 緊急修復可以重複拿
            PerkContext low = Healthy();
            low.HpRatio = 0.3f;
            PerkContext full = Healthy();
            full.HpRatio = 1f;
            var places = new HashSet<int>();
            for (int seed = 0; seed < 200; seed++)
            {
                List<Perk> offer = Draw(low, taken, seed);
                Assert.IsTrue(offer.Contains(repair), "HP 低時一定有");
                places.Add(offer.IndexOf(repair));
                Assert.IsFalse(Draw(full, null, seed).Contains(repair), "全滿時沒有");
            }

            Assert.AreEqual(3, places.Count, "位置不固定");
        }

        [Test]
        public void Draw_SkipsPerksThatWouldDoNothing()
        {
            var none = new PerkContext { HpRatio = 0.7f };
            PerkContext shieldOnly = none;
            shieldOnly.HasActiveSkill = true;
            for (int seed = 0; seed < 200; seed++)
            {
                foreach (Perk perk in Draw(none, null, seed))
                {
                    Assert.IsFalse(perk.Id == PerkRules.Cooldown || perk.Id == PerkRules.Purge || perk.Id == PerkRules.Counter, perk.Name);
                }

                foreach (Perk perk in Draw(shieldOnly, null, seed))
                {
                    Assert.AreNotEqual(PerkRules.Purge, perk.Id, "沒有衝擊波");
                }
            }
        }

        [Test]
        public void Draw_ReturnsWhatIsLeft()
        {
            var all = new[] { Find("heavy"), Find("rapid") };
            Assert.AreEqual(2, PerkRules.Draw(all, null, Healthy(), 3, max => 0).Count);
            Assert.AreEqual(1, PerkRules.Draw(all, new List<Perk> { all[0] }, Healthy(), 3, max => 0).Count);
            Assert.AreEqual(0, PerkRules.Draw(all, all, Healthy(), 3, max => 0).Count);
        }

        // ---------------- 威脅等級 ----------------

        [Test]
        public void Threat_ZeroChangesNothing()
        {
            SetThreat(0);
            Assert.AreEqual(1f, ThreatLevel.BulletSpeed);
            Assert.AreEqual(1f, ThreatLevel.MoveSpeed);
            Assert.AreEqual(1f, ThreatLevel.Interval);
            Assert.AreEqual(0, ThreatLevel.BonusChips);
            Assert.AreEqual(13, ThreatLevel.ScaleDamage(13));
            Assert.AreEqual(new Vector2(2f, 1f), ThreatLevel.ScaleWalk(new Vector2(2f, 1f), 2.5f));
        }

        [Test]
        public void Threat_ScalesWithLevel()
        {
            SetThreat(5);
            Assert.AreEqual(5, ThreatLevel.Current);
            Assert.AreEqual(16, ThreatLevel.ScaleDamage(10));
            Assert.AreEqual(1.25f, ThreatLevel.MoveSpeed, 0.0001f);
            Assert.AreEqual(1.3f, ThreatLevel.BulletSpeed, 0.0001f);
            Assert.AreEqual(0.75f, ThreatLevel.Interval, 0.0001f);
            Assert.AreEqual(5, ThreatLevel.BonusChips);
            Assert.AreEqual(2.5f, ThreatLevel.ScaleWalk(new Vector2(2f, 0f), 2f).x, 0.0001f, "走路加快");
            Assert.AreEqual(9f, ThreatLevel.ScaleWalk(new Vector2(9f, 0f), 2f).x, 0.0001f, "衝刺維持原速");
            Assert.AreEqual(0, ThreatLevel.ScaleDamage(0));

            ThreatLevel.End();
            Assert.AreEqual(0, ThreatLevel.Current, "離開關卡後歸零");
        }

        [Test]
        public void Threat_OpensOneLevelAtATime()
        {
            SaveData save = SaveData.CreateDefault();
            Assert.AreEqual(0, ThreatLevel.Unlocked(save, "level1"), "還沒通關");
            Assert.AreEqual(0, ThreatLevel.Unlocked(null, "level1"));

            save.RecordClear("level1", Rank.B, 200);
            Assert.AreEqual(1, ThreatLevel.Unlocked(save, "level1"));
            Assert.AreEqual(0, ThreatLevel.Unlocked(save, "level2"), "每一關分開計算");

            ThreatLevel.Select(9);
            Assert.AreEqual(ThreatLevel.Max, ThreatLevel.Selected);
            Assert.AreEqual(1, ThreatLevel.For(save, "level1"), "以開放的上限為準");
            Assert.AreEqual(0, ThreatLevel.For(save, "level2"));
        }

        [Test]
        public void Threat_RecordsTheHighestClear()
        {
            SaveData save = SaveData.CreateDefault();
            SetThreat(0);
            save.RecordClear("level1", Rank.C, 300);
            ThreatLevel.RecordClear(save, "level1", true);
            Assert.AreEqual(1, ThreatLevel.JustOpened, "第一次通關開放 1 級");

            ThreatLevel.RecordClear(save, "level1", false);
            Assert.AreEqual(0, ThreatLevel.JustOpened, "同一級再通關不會再開放");

            SetThreat(1);
            ThreatLevel.RecordClear(save, "level1", false);
            Assert.AreEqual(1, ThreatLevel.Best(save, "level1"));
            Assert.AreEqual(2, ThreatLevel.JustOpened);

            SetThreat(5);
            ThreatLevel.RecordClear(save, "level1", false);
            Assert.AreEqual(5, ThreatLevel.Best(save, "level1"));
            Assert.AreEqual(ThreatLevel.Max, ThreatLevel.Unlocked(save, "level1"));

            SetThreat(2);
            ThreatLevel.RecordClear(save, "level1", false);
            Assert.AreEqual(5, ThreatLevel.Best(save, "level1"), "低等級通關不會覆蓋紀錄");
            Assert.AreEqual(0, ThreatLevel.JustOpened);
        }

        [Test]
        public void Threat_SurvivesTheSaveFile()
        {
            SaveData save = SaveData.CreateDefault();
            save.RecordClear("level3", Rank.A, 250);
            SetThreat(3);
            ThreatLevel.RecordClear(save, "level3", false);
            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.AreEqual(3, ThreatLevel.Best(loaded, "level3"));
            Assert.AreEqual(4, ThreatLevel.Unlocked(loaded, "level3"));

            SaveData old = SaveSerializer.FromJson("{\"saveVersion\":\"1.0.0\",\"playerData\":{\"bestRank\":{\"level1\":\"S\"}}}");
            Assert.AreEqual(1, ThreatLevel.Unlocked(old, "level1"), "舊存檔通關過的關卡直接開放 1 級");
            Assert.AreEqual(0, ThreatLevel.Best(old, "level1"));
        }

        // ---------------- 介面與狀態 ----------------

        [Test]
        public void Result_ListsExtraChipsOnlyWhenEarned()
        {
            var result = new LevelResult { ChipsFromParts = 2, ChipsFromRank = 3 };
            Assert.AreEqual(5, result.ChipsGained);
            Assert.AreEqual("部位 +2、評級 +3", ResultUI.ChipNote(result));
            result.ChipsFromExtras = 4;
            Assert.AreEqual(9, result.ChipsGained);
            Assert.AreEqual("部位 +2、評級 +3、額外 +4", ResultUI.ChipNote(result));
        }

        [Test]
        public void Result_TipMentionsANewThreatLevel()
        {
            Assert.AreEqual(string.Empty, ResultUI.WinTip(string.Empty, 0));
            Assert.AreEqual("技能", ResultUI.WinTip("技能", 0));
            StringAssert.Contains("威脅等級 2", ResultUI.WinTip(string.Empty, 2));
            StringAssert.StartsWith("技能", ResultUI.WinTip("技能", 2));
        }

        [Test]
        public void Upgrade_KeepsTheBattleMusicButQuieter()
        {
            Assert.AreEqual(MusicTrack.Battle, AudioManager.SelectTrack(GameState.Upgrade, false, 1f, MusicTrack.Menu));
            Assert.AreEqual(AudioManager.DuckFor(GameState.Pause), AudioManager.DuckFor(GameState.Upgrade));
        }

        /// <summary>BUG-019：精準閃避的慢動作中打壞部位，停頓只能維持自己的 0.08 秒，之後回到慢動作。</summary>
        [Test]
        public void SlowMix_ShortStopDoesNotStretch()
        {
            var mix = new SlowMix();
            mix.Add(0.3f, 0.35f);
            Assert.AreEqual(0.3f, mix.Tick(0.05f), 0.001f);
            mix.Add(0.05f, 0.08f);
            Assert.AreEqual(0.05f, mix.Tick(0.05f), 0.001f);
            Assert.AreEqual(0.3f, mix.Tick(0.05f), 0.001f);
            Assert.AreEqual(1f, mix.Tick(0.3f), 0.001f);
            Assert.IsFalse(mix.Active);
        }
    }
}
