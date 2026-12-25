using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>Boss 技能、菁英詞綴與黃金票證偽造者的規則（FR-13）。</summary>
    public class BossSkillTests
    {
        private static Func<int, int> Seeded(int seed)
        {
            var random = new System.Random(seed);
            return max => random.Next(max);
        }

        // ---------------- 順序 ----------------

        [Test]
        public void Order_LoopsSmallSmallBig()
        {
            Assert.AreEqual(SkillKind.SmallA, BossSkillRules.Next(SkillKind.Big));
            Assert.AreEqual(SkillKind.SmallB, BossSkillRules.Next(SkillKind.SmallA));
            Assert.AreEqual(SkillKind.Big, BossSkillRules.Next(SkillKind.SmallB));
        }

        [Test]
        public void HalfHp_UsesTheBigSkillUnlessItJustEnded()
        {
            Assert.AreEqual(SkillKind.Big, BossSkillRules.AtHalf(1000f));
            Assert.AreEqual(SkillKind.Big, BossSkillRules.AtHalf(BossSkillRules.BigCooldown));
            Assert.AreEqual(SkillKind.SmallA, BossSkillRules.AtHalf(3f));
        }

        [Test]
        public void FarBasic_NeverRepeatsAndFillsInWhenPartsAreBroken()
        {
            Assert.IsFalse(BossSkillRules.UseFar(3, true, true, 0f), "不連續出同一種");
            Assert.IsTrue(BossSkillRules.UseFar(3, false, false, 0.5f), "沒用過的優先");
            Assert.IsFalse(BossSkillRules.UseFar(3, false, true, 0.5f));
            Assert.IsTrue(BossSkillRules.UseFar(1, false, true, 0.99f), "兩個部位都壞掉時和連射輪流");
            Assert.IsFalse(BossSkillRules.UseFar(1, true, true, 0f));
        }

        [Test]
        public void EveryBoss_HasTwoBasicsAndThreeSkillsWithDifferentIds()
        {
            var ids = new HashSet<string>();
            foreach (string boss in new[] { "neuron_core", "ransom_mother", "byzantine_core", "quantum_mother", "root_genesis" })
            {
                BossSkillSet set = BossSkillSet.For(boss);
                Assert.IsNotNull(set, boss);
                foreach (BossSkill skill in new[] { set.Far(), set.Near(), set.SmallA(), set.SmallB(), set.Big() })
                {
                    Assert.IsTrue(ids.Add(skill.Id), skill.Id + " 重複");
                }

                foreach (BossSkill skill in new[] { set.SmallA(), set.SmallB(), set.Big() })
                {
                    Assert.IsNotEmpty(skill.Name);
                    Assert.IsNotEmpty(skill.Hint);
                }
            }

            Assert.AreEqual(25, ids.Count);
            Assert.IsNull(BossSkillSet.For("neuron_core_guardian"), "守關者不使用技能");
            Assert.IsTrue(BossSkillSet.For("root_genesis").KeepsSpiral);
            Assert.IsFalse(BossSkillSet.For("quantum_mother").KeepsSpiral);
        }

        // ---------------- 場地 ----------------

        [Test]
        public void DeletedCells_AlwaysHaveASafeNeighbour()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                for (int count = 3; count <= 4; count++)
                {
                    List<int> cells = BossSkillRules.PickCells(3, 2, count, Seeded(seed));
                    Assert.That(cells.Count, Is.InRange(3, count));
                    Assert.AreEqual(cells.Count, new HashSet<int>(cells).Count);
                    Assert.IsTrue(BossSkillRules.HasEscape(cells, 3, 2), string.Join(",", cells));
                }
            }
        }

        [Test]
        public void Cells_CoverTheArena()
        {
            var arena = new Rect(-6f, 2f, 12f, 8f);
            Assert.AreEqual(new Rect(-6f, 2f, 4f, 4f), BossSkillRules.Cell(arena, 3, 2, 0));
            Assert.AreEqual(new Rect(2f, 6f, 4f, 4f), BossSkillRules.Cell(arena, 3, 2, 5));
            Assert.IsTrue(BossSkillRules.Adjacent(1, 4, 3));
            Assert.IsFalse(BossSkillRules.Adjacent(2, 3, 3), "換行的兩格不相鄰");
        }

        [Test]
        public void Vote_FindsTheMajority()
        {
            Assert.AreEqual(2, BossSkillRules.Majority(2, 0, 2));
            Assert.AreEqual(1, BossSkillRules.Majority(1, 1, 0));
            Assert.AreEqual(0, BossSkillRules.Majority(2, 0, 0));
            Assert.AreEqual(-1, BossSkillRules.Majority(0, 1, 2));
        }

        [Test]
        public void LateralSpread_AlwaysHasAFullGapInsideTheArena()
        {
            for (float y = -8f; y <= 8f; y += 0.5f)
            {
                for (float offset = -5f; offset <= 5f; offset += 1f)
                {
                    float center = BossSkillRules.GapCenter(y, offset, 3.5f, -8f, 8f);
                    Assert.That(center - 1.75f, Is.GreaterThanOrEqualTo(-8.001f));
                    Assert.That(center + 1.75f, Is.LessThanOrEqualTo(8.001f));
                    Assert.IsTrue(BossSkillRules.InGap(center, center, 3.5f));
                }
            }
        }

        [Test]
        public void Superposition_StandingStillIsNotALoophole()
        {
            Vector2 center = new Vector2(3f, 1f);
            Assert.AreEqual(0, BossSkillRules.HalfOf(center, 5f, 37f, center));
            Assert.AreEqual(0, BossSkillRules.HalfOf(center, 5f, 0f, center + Vector2.right));
            Assert.AreEqual(1, BossSkillRules.HalfOf(center, 5f, 0f, center + Vector2.left));
            Assert.AreEqual(-1, BossSkillRules.HalfOf(center, 5f, 0f, center + Vector2.right * 6f));
        }

        [Test]
        public void EventHorizon_BulletsAreCapped()
        {
            Assert.AreEqual(8, BossSkillRules.HorizonBullets(0));
            Assert.AreEqual(13, BossSkillRules.HorizonBullets(5));
            Assert.AreEqual(24, BossSkillRules.HorizonBullets(500));
        }

        [Test]
        public void Path_ReturnsAlongTheSameRoute()
        {
            var path = new List<Vector2> { Vector2.zero, new Vector2(4f, 0f), new Vector2(4f, 0f), new Vector2(4f, 4f) };
            Assert.AreEqual(8f, BossSkillRules.Length(path), 0.001f);
            Assert.AreEqual(new Vector2(2f, 0f), BossSkillRules.Along(path, 0.25f));
            Assert.AreEqual(new Vector2(4f, 2f), BossSkillRules.Along(path, 0.75f));
            Assert.AreEqual(new Vector2(4f, 4f), BossSkillRules.Along(path, 1f));
        }

        [Test]
        public void FloorShapes_MatchWhatThePlayerSees()
        {
            var ring = new FloorMark.Shape { Inner = 2.2f, Outer = 4.5f, Arc = 360f };
            Assert.Less(ring.Depth(new Vector2(1f, 0f)), 0f, "貼近安全");
            Assert.Greater(ring.Depth(new Vector2(3f, 0f)), 0f);
            Assert.Less(ring.Depth(new Vector2(5f, 0f)), 0f, "退遠安全");

            var fan = new FloorMark.Shape { Outer = 3.5f, Arc = 140f, Angle = 90f };
            Assert.Greater(fan.Depth(new Vector2(0f, 2f)), 0f);
            Assert.Less(fan.Depth(new Vector2(0f, -2f)), 0f, "背後安全");

            var box = new FloorMark.Shape { IsBox = true, Size = new Vector2(6f, 1f), Angle = 90f, Arc = 360f };
            Assert.Greater(box.Depth(new Vector2(0f, 2.5f)), 0f);
            Assert.Less(box.Depth(new Vector2(2.5f, 0f)), 0f);
        }

        // ---------------- 執行 ----------------

        private static IEnumerator Inner(List<string> log)
        {
            log.Add("inner");
            yield return null;
            log.Add("inner end");
        }

        private static IEnumerator Outer(List<string> log)
        {
            yield return Inner(log);
            log.Add("outer");
            yield return null;
            log.Add("outer end");
        }

        [Test]
        public void Scope_StepsNestedRoutinesAndClosesOnce()
        {
            var log = new List<string>();
            var scope = new SkillScope();
            int closed = 0;
            scope.OnClose(() => closed++);
            scope.Start(Outer(log));
            Assert.IsFalse(scope.Step(0.1f));
            CollectionAssert.AreEqual(new[] { "inner" }, log);
            Assert.IsFalse(scope.Step(0.1f));
            CollectionAssert.AreEqual(new[] { "inner", "inner end", "outer" }, log);
            Assert.IsTrue(scope.Step(0.1f));
            scope.Close();
            scope.Close();
            Assert.AreEqual(1, closed);
        }

        // ---------------- 技能鎖定 ----------------

        [Test]
        public void SkillLock_ChoosesOnlyUsableSlotsAndAlwaysReleases()
        {
            List<int> picked = SkillLock.Choose(new List<int> { 0, 2 }, 5, Seeded(1));
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, picked);
            Assert.AreEqual(0, SkillLock.Choose(new List<int>(), 1, Seeded(1)).Count);
            SkillLock.Lock(1, 100f);
            Assert.IsTrue(SkillLock.IsLocked(1));
            SkillLock.Clear();
            Assert.IsFalse(SkillLock.IsLocked(1));
            Assert.IsFalse(SkillLock.IsLocked(-1));
        }

        [Test]
        public void RunCores_RansomNeverGoesNegative()
        {
            var wallet = new CoreWallet();
            wallet.AddRun(6);
            Assert.IsTrue(wallet.TakeRun(5));
            Assert.IsFalse(wallet.TakeRun(5));
            Assert.AreEqual(1, wallet.Run);
        }

        // ---------------- 菁英詞綴 ----------------

        [Test]
        public void Media_EveryPictureAndSoundIsInstalled()
        {
            foreach (FxTable.Entry entry in FxTable.All)
            {
                for (int i = 0; i < entry.Frames; i++)
                {
                    string path = SkillFx.PathOf(entry, i);
                    Assert.IsNotNull(UnityEngine.Resources.Load<Sprite>(path), path);
                }
            }

            foreach (string path in SkillMedia.SoundPaths)
            {
                Assert.IsNotNull(UnityEngine.Resources.Load<AudioClip>(path), path);
            }

            foreach (string key in SkillMedia.PictureKeys)
            {
                Assert.IsNotNull(SkillFx.Picture(key), key);
            }
        }

        /// <summary>預告圖換算倍率後，大小要和判定範圍相同（圖的範圍外有光暈，容許 5%）。</summary>
        [TestCase("tele_circle", 2f, 2f)]
        [TestCase("tele_ring", 2f, 2f)]
        [TestCase("tele_quarter", 2f, 2f)]
        [TestCase("tele_lane", 4f, 1f)]
        [TestCase("ransom_wave", 14f, 14f)]
        public void Media_WarningArtHasTheDesignedSize(string key, float width, float height)
        {
            Vector2 size = SkillFx.Picture(key).bounds.size;
            Assert.AreEqual(width, size.x, width * 0.05f);
            Assert.AreEqual(height, size.y, height * 0.05f);
        }

        [Test]
        public void Affix_RespectsTheExclusions()
        {
            Assert.IsFalse(AffixRules.Allows("logic_bomb", "特化", AffixKind.Speed));
            Assert.IsFalse(AffixRules.Allows("logic_bomb", "特化", AffixKind.Burst));
            Assert.IsTrue(AffixRules.Allows("logic_bomb", "特化", AffixKind.Shield));
            Assert.IsFalse(AffixRules.Allows("firewall_stalker", "特化", AffixKind.Shield));
            Assert.IsFalse(AffixRules.Allows("null_pointer", "近戰", AffixKind.Burst));
            Assert.IsFalse(AffixRules.Allows("replicating_worm_small", null, AffixKind.Speed), "小蠕蟲");
            foreach (AffixKind affix in Enum.GetValues(typeof(AffixKind)))
            {
                Assert.IsFalse(AffixRules.Allows("zero_day", "近戰", affix), "隱形的怪物");
                Assert.IsFalse(AffixRules.Allows("root_ghost", "菁英", affix));
            }
        }

        [Test]
        public void Affix_PicksAtMostOneAllowedEnemy()
        {
            var ids = new List<string> { "root_ghost", "null_pointer", "hash_specter" };
            Func<string, string> kind = id => Bestiary.Find(id) != null ? Bestiary.Find(id).Kind : null;
            int hits = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                int index;
                AffixKind affix;
                if (AffixRules.Pick(ids, kind, Seeded(seed), out index, out affix))
                {
                    hits++;
                    Assert.IsTrue(AffixRules.Allows(ids[index], kind(ids[index]), affix));
                }
            }

            Assert.That(hits / 400f, Is.InRange(0.5f, 0.7f));
        }

        // ---------------- 黃金票證偽造者 ----------------

        [Test]
        public void Ticket_HalvesDamageAndSkipsElites()
        {
            Assert.AreEqual(5, EnemyModifiers.Reduce(10, true));
            Assert.AreEqual(1, EnemyModifiers.Reduce(1, true));
            Assert.AreEqual(10, EnemyModifiers.Reduce(10, false));
            Assert.IsTrue(TicketForger.CanReceive("replicating_worm"));
            Assert.IsFalse(TicketForger.CanReceive(TicketForger.DataId), "不能發給自己或其他菁英");
            Assert.IsFalse(TicketForger.CanReceive("replicating_worm_small"));
            Assert.IsFalse(TicketForger.CanReceive("neuron_core_guardian"));
        }
    }
}
