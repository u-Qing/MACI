using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>FR-5.2 評級（TC-RNK-01–05）：關卡 1 門檻 180／270／400 秒、最大 HP 100、兩個部位。</summary>
    public class RankRuleTests
    {
        private static Rank Rate(float seconds, int damage, int parts)
        {
            return RankSystem.Calculate(seconds, damage, 100, parts, 2, 180f, 270f, 400f);
        }

        [Test]
        public void TC_RNK_01_S()
        {
            Assert.AreEqual(Rank.S, Rate(170f, 19, 2));
        }

        [Test]
        public void TC_RNK_02_DamageRatio20_IsA()
        {
            Assert.AreEqual(Rank.A, Rate(170f, 20, 2));
        }

        [Test]
        public void TC_RNK_03_A()
        {
            Assert.AreEqual(Rank.A, Rate(260f, 30, 1));
        }

        [Test]
        public void TC_RNK_04_B()
        {
            Assert.AreEqual(Rank.B, Rate(260f, 40, 1));
        }

        [Test]
        public void TC_RNK_05_C()
        {
            Assert.AreEqual(Rank.C, Rate(450f, 0, 2));
        }

        [Test]
        public void S_RequiresAllParts_A_RequiresOnePart()
        {
            Assert.AreEqual(Rank.A, Rate(170f, 0, 1));
            Assert.AreEqual(Rank.B, Rate(170f, 0, 0));
        }

        [Test]
        public void DamageRatio_UsesMaxHpWithBonus()
        {
            // 裝甲強化後最大 HP 120：受傷 23 = 19.2%，仍是 S
            Assert.AreEqual(Rank.S, RankSystem.Calculate(170f, 23, 120, 2, 2, 180f, 270f, 400f));
        }

        [Test]
        public void RankValues_MatchChipRule()
        {
            Assert.AreEqual(0, (int)Rank.C);
            Assert.AreEqual(1, (int)Rank.B);
            Assert.AreEqual(2, (int)Rank.A);
            Assert.AreEqual(3, (int)Rank.S);
        }
    }

    /// <summary>資源規則（FR-1.10、TC-RES-02、03）與存檔紀錄（SDD §3.8）。</summary>
    public class ResourceAndSaveTests
    {
        [Test]
        public void Wallet_CommitAddsRunAndBonus()
        {
            var wallet = new CoreWallet { Held = 5 };
            wallet.AddRun(3);
            wallet.AddRun(20);

            int gained = wallet.Commit(10);

            Assert.AreEqual(33, gained);
            Assert.AreEqual(38, wallet.Held);
            Assert.AreEqual(0, wallet.Run);
        }

        [Test]
        public void TC_RES_02_DiscardRun_KeepsHeld()
        {
            var wallet = new CoreWallet { Held = 12 };
            wallet.AddRun(7);

            wallet.DiscardRun();

            Assert.AreEqual(12, wallet.Held);
            Assert.AreEqual(0, wallet.Run);
        }

        [Test]
        public void Spend_FailsWhenNotEnough()
        {
            var wallet = new CoreWallet { Held = 10 };

            Assert.IsFalse(wallet.Spend(15));
            Assert.AreEqual(10, wallet.Held);
            Assert.IsTrue(wallet.Spend(10));
            Assert.AreEqual(0, wallet.Held);
        }

        [Test]
        public void TC_RES_03_FirstClearOnlyOnce()
        {
            SaveData save = SaveData.CreateDefault();

            Assert.IsFalse(save.HasCleared("level1"));
            save.RecordClear("level1", Rank.B, 300);
            Assert.IsTrue(save.HasCleared("level1"));
            Assert.AreEqual(1, save.progress.levelsCleared);

            save.RecordClear("level1", Rank.C, 420);
            Assert.AreEqual(1, save.progress.levelsCleared);
        }

        [Test]
        public void RecordClear_OnlyOverwritesWhenBetter()
        {
            SaveData save = SaveData.CreateDefault();

            Assert.IsTrue(save.RecordClear("level1", Rank.A, 250));
            Assert.IsFalse(save.RecordClear("level1", Rank.B, 200));
            Assert.IsTrue(save.RecordClear("level1", Rank.S, 260));

            Rank best;
            Assert.IsTrue(save.TryGetBestRank("level1", out best));
            Assert.AreEqual(Rank.S, best);
            Assert.AreEqual(200, save.playerData.bestTimeSec["level1"]);
        }
    }

    /// <summary>生成防重疊（FR-1.6、規格補充 F）的純函式部分。</summary>
    public class SpawnPlannerTests
    {
        [Test]
        public void ReservedPositions_AreTooClose()
        {
            var reserved = new List<Vector2> { new Vector2(0f, 0f) };

            Assert.IsTrue(SpawnPlanner.IsReserved(new Vector2(0.5f, 0f), 0.5f, reserved));
            Assert.IsFalse(SpawnPlanner.IsReserved(new Vector2(1.01f, 0f), 0.5f, reserved));
        }

        [Test]
        public void Candidates_RingsMoveOutward()
        {
            Vector2 center = new Vector2(3f, 4f);
            Assert.AreEqual(center, SpawnPlanner.Candidate(center, 0, 0, 1f));
            for (int ring = 1; ring <= 3; ring++)
            {
                for (int i = 0; i < SpawnPlanner.CandidateCount(ring); i++)
                {
                    float distance = Vector2.Distance(center, SpawnPlanner.Candidate(center, ring, i, 1.1f));
                    Assert.AreEqual(ring * 1.1f, distance, 1e-4f);
                }
            }
        }

        [Test]
        public void TenSpawnsAtSamePoint_HaveEnoughCandidatesWithoutOverlap()
        {
            // 不用物理，只檢查候選點本身：同一點生成 10 隻時，前幾圈就能找到 10 個互不重疊的位置
            var reserved = new List<Vector2>();
            float radius = 0.5f;
            float step = radius * 2.2f;
            for (int ring = 0; ring <= SpawnPlanner.DefaultMaxRings && reserved.Count < 10; ring++)
            {
                for (int i = 0; i < SpawnPlanner.CandidateCount(ring) && reserved.Count < 10; i++)
                {
                    Vector2 candidate = SpawnPlanner.Candidate(Vector2.zero, ring, i, step);
                    if (!SpawnPlanner.IsReserved(candidate, radius, reserved))
                    {
                        reserved.Add(candidate);
                    }
                }
            }

            Assert.AreEqual(10, reserved.Count);
        }
    }

    /// <summary>Boss 招式（SDD §3.3、規格補充 E）。</summary>
    public class BossAttackTests
    {
        private static BossAttackData Attack(BossAttackPattern pattern, int waves, int bullets, float interval)
        {
            var attack = ScriptableObject.CreateInstance<BossAttackData>();
            attack.pattern = pattern;
            attack.waves = waves;
            attack.bulletsPerWave = bullets;
            attack.waveInterval = interval;
            attack.spreadAngle = 50f;
            return attack;
        }

        [Test]
        public void Spread_FiveBullets_Cover50Degrees()
        {
            Vector2[] directions = BossAttackMath.WaveDirections(BossAttackPattern.Spread, Vector2.right, 5, 50f, 0);

            Assert.AreEqual(5, directions.Length);
            Assert.AreEqual(-25f, VectorUtil.Angle(directions[0]), 0.01f);
            Assert.AreEqual(0f, VectorUtil.Angle(directions[2]), 0.01f);
            Assert.AreEqual(25f, VectorUtil.Angle(directions[4]), 0.01f);
        }

        [Test]
        public void Radial_14Bullets_EvenlySpaced_OddWaveOffsetHalfStep()
        {
            Vector2[] even = BossAttackMath.WaveDirections(BossAttackPattern.Radial, Vector2.right, 14, 0f, 0);
            Vector2[] odd = BossAttackMath.WaveDirections(BossAttackPattern.Radial, Vector2.right, 14, 0f, 1);
            float step = 360f / 14f;

            Assert.AreEqual(14, even.Length);
            Assert.AreEqual(step, Vector2.Angle(even[0], even[1]), 0.01f);
            Assert.AreEqual(step * 0.5f, Vector2.Angle(even[0], odd[0]), 0.01f);
        }

        [Test]
        public void Runner_WindupThenFiresAllWavesOnSchedule()
        {
            BossAttackData attack = Attack(BossAttackPattern.AimedBurst, 4, 1, 0.28f);
            var runner = new BossAttackRunner();
            var fired = new List<int>();
            float time = 0f;
            var fireTimes = new List<float>();

            runner.Begin(attack, 0.5f);
            bool finished = false;
            while (!finished && time < 5f)
            {
                time += 0.02f;
                finished = runner.Tick(0.02f, (a, wave) =>
                {
                    fired.Add(wave);
                    fireTimes.Add(time);
                });
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, fired);
            Assert.AreEqual(0.5f, fireTimes[0], 0.021f);
            Assert.AreEqual(0.5f + 0.28f * 3f, fireTimes[3], 0.041f);
            Assert.IsFalse(runner.IsRunning);
            Object.DestroyImmediate(attack);
        }

        [Test]
        public void Runner_CancelStopsFiring()
        {
            BossAttackData attack = Attack(BossAttackPattern.Radial, 3, 14, 0.45f);
            var runner = new BossAttackRunner();
            int waves = 0;
            runner.Begin(attack, 0.4f);
            runner.Tick(0.2f, (a, w) => waves++);

            runner.Cancel();
            bool finished = runner.Tick(1f, (a, w) => waves++);

            Assert.AreEqual(0, waves);
            Assert.IsFalse(finished);
            Assert.IsFalse(runner.IsRunning);
            Object.DestroyImmediate(attack);
        }
    }
}
