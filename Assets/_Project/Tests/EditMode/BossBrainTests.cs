using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>Boss 的決策規則（SDD §3.3）：挑招、瞄準、時機、走位。</summary>
    public class BossBrainTests
    {
        private static BossSense Sense(float distance, float sideways, bool visible = true)
        {
            return new BossSense { Distance = distance, Sideways = sideways, Room = 1f, Visible = visible };
        }

        private static BossAttackPattern Best(BossSense sense)
        {
            BossAttackPattern best = BossAttackPattern.AimedBurst;
            foreach (BossAttackPattern pattern in System.Enum.GetValues(typeof(BossAttackPattern)))
            {
                if (BossBrain.Score(pattern, sense) > BossBrain.Score(best, sense))
                {
                    best = pattern;
                }
            }

            return best;
        }

        [Test]
        public void Score_PicksTheAttackThatFitsTheSituation()
        {
            Assert.AreEqual(BossAttackPattern.Radial, Best(Sense(2.5f, 0.5f)), "貼身");
            Assert.AreEqual(BossAttackPattern.Spread, Best(Sense(6f, 1f)), "橫移");
            Assert.AreEqual(BossAttackPattern.Spiral, Best(Sense(6f, 0f, false)), "躲在掩體後");
        }

        [Test]
        public void InterceptTime_BulletMeetsARunningPlayer()
        {
            var toPlayer = new Vector2(0f, 7f);
            var velocity = new Vector2(5f, 0f);
            float time = BossBrain.InterceptTime(toPlayer, velocity, 9f, 5f);

            Assert.AreEqual(9f * time, (toPlayer + velocity * time).magnitude, 0.01f);
            Assert.AreEqual(1.2f, BossBrain.InterceptTime(toPlayer, new Vector2(0f, 20f), 9f, 1.2f), "追不上時用上限");
        }

        [Test]
        public void PickBurst_FollowsTheHabit_AndSweepsOnlyWhenAllowed()
        {
            int chase = 0;
            int bracket = 0;
            for (int i = 0; i < 100; i++)
            {
                float roll = i / 100f;
                chase += BossBrain.PickBurst(1f, -1, false, roll) == BurstStyle.Chase ? 1 : 0;
                bracket += BossBrain.PickBurst(0f, -1, false, roll) == BurstStyle.Bracket ? 1 : 0;
                Assert.AreNotEqual(BurstStyle.Sweep, BossBrain.PickBurst(0.5f, -1, false, roll));
            }

            Assert.Greater(chase, 80, "一直同方向 → 追擊");
            Assert.Greater(bracket, 70, "來回晃動 → 包夾");
            Assert.AreEqual(BurstStyle.Sweep, BossBrain.PickBurst(1f, -1, true, 1f));
        }

        [Test]
        public void BurstAngle_BracketCoversBothSides_SweepMovesForward()
        {
            Assert.AreEqual(20f, BossBrain.BurstAngle(BurstStyle.Chase, 0, 4, 20f, 34f), 0.001f);
            Assert.AreEqual(0f, BossBrain.BurstAngle(BurstStyle.Chase, 1, 4, 20f, 34f), 0.001f);
            Assert.Greater(BossBrain.BurstAngle(BurstStyle.Bracket, 1, 4, 0f, 34f), 0f);
            Assert.Less(BossBrain.BurstAngle(BurstStyle.Bracket, 2, 4, 0f, 34f), 0f);
            for (int wave = 1; wave < 5; wave++)
            {
                Assert.Greater(BossBrain.BurstAngle(BurstStyle.Sweep, wave, 5, 0f, 34f),
                    BossBrain.BurstAngle(BurstStyle.Sweep, wave - 1, 5, 0f, 34f));
            }
        }

        [Test]
        public void Windup_StaysInsideTheSpec_AndIsShortestWhenThePlayerCannotDodge()
        {
            for (int i = 0; i <= 10; i++)
            {
                Assert.That(BossBrain.Windup(0.4f, 0.6f, true, i / 10f), Is.InRange(0.499f, 0.601f));
                Assert.AreEqual(0.4f, BossBrain.Windup(0.4f, 0.6f, false, i / 10f), 0.0001f);
            }
        }

        [Test]
        public void Retaliate_IsFasterThanTheInterval_AndLaterBossesAreSmarter()
        {
            Assert.Less(BossBrain.RetaliateDelay(1.8f, 0.6f), 1f);
            Assert.AreEqual(0.5f, BossBrain.RetaliateDelay(0.5f, 0.6f), 0.0001f, "不會比原本的間隔長");
            Assert.AreEqual(0.6f, BossBrain.Intellect(1, false), 0.0001f);
            Assert.AreEqual(1f, BossBrain.Intellect(5, false), 0.0001f);
            Assert.AreEqual(0.6f, BossBrain.Intellect(5, true), 0.0001f, "守關者");
        }

        [Test]
        public void HeadingScore_PrefersOpenDirectionsWithAView()
        {
            var open = new HeadingView { Clear = BossBrain.Look, Distance = 6f, Visible = true };
            var wall = new HeadingView { Clear = 0.1f, Distance = 6f, Visible = true };
            var hidden = new HeadingView { Clear = BossBrain.Look, Distance = 6f, Visible = false };

            Assert.Greater(BossBrain.HeadingScore(open, true, 5f, 8f), BossBrain.HeadingScore(wall, true, 5f, 8f));
            Assert.Greater(BossBrain.HeadingScore(open, true, 5f, 8f), BossBrain.HeadingScore(hidden, true, 5f, 8f));
        }
    }

    /// <summary>Boss 學玩家的走位習慣。</summary>
    public class AimHabitTests
    {
        /// <summary>玩家在上方 7 單位，每次 Boss 瞄準後以 velocity 橫移 1.2 秒，重複 12 次。</summary>
        private static float Learn(float velocity)
        {
            var habit = new AimHabit(0.3f);
            float lead = -BossBrain.FullLead(5f, 9f); // 往右跑是順時針，角度為負
            float now = 0f;
            for (int shot = 0; shot < 12; shot++)
            {
                habit.Observe(Vector2.zero, new Vector2(0f, 7f), lead, 9f, now);
                for (float t = 0f; t < 1.2f; t += 0.02f)
                {
                    now += 0.02f;
                    habit.Resolve(new Vector2(velocity * t, 7f), now);
                }
            }

            return habit.Value;
        }

        [Test]
        public void KeepsRunning_LearnsFullLead()
        {
            Assert.AreEqual(1f, Learn(5f), 0.12f);
        }

        [Test]
        public void StandsStill_LearnsToAimStraight()
        {
            Assert.AreEqual(0f, Learn(0f), 0.1f);
        }

        [Test]
        public void AlwaysReverses_LearnsTheOppositeSide()
        {
            Assert.Less(Learn(-5f), -0.3f);
        }
    }

    /// <summary>蓄力後看不到玩家時忍住不開火。</summary>
    public class BossHoldFireTests
    {
        [Test]
        public void Runner_HoldsFireUntilReleased_ThenGivesTimeToReact()
        {
            var attack = ScriptableObject.CreateInstance<BossAttackData>();
            attack.waves = 4;
            attack.waveInterval = 0.28f;
            var runner = new BossAttackRunner();
            int fired = 0;
            runner.Begin(attack, 0.5f);
            for (int i = 0; i < 100; i++)
            {
                runner.Tick(0.02f, (a, wave) => fired++, true);
            }

            Assert.AreEqual(0, fired);
            Assert.IsTrue(runner.Holding);
            Assert.IsTrue(runner.InWindup, "忍住時仍顯示蓄力");

            runner.Tick(0.1f, (a, wave) => fired++);
            Assert.AreEqual(0, fired, "露頭後至少還有 0.2 秒");
            Assert.IsFalse(runner.Holding);
            runner.Tick(0.12f, (a, wave) => fired++);
            Assert.AreEqual(1, fired);
            Object.DestroyImmediate(attack);
        }
    }

    /// <summary>活動障礙物的來回移動。</summary>
    public class ShuttleMotionTests
    {
        [Test]
        public void GoesToTheEnd_Pauses_AndComesBack()
        {
            var motion = new ShuttleMotion(4f, 2f, 0.5f, 0.8f);
            for (int i = 0; i < 100; i++)
            {
                motion.Tick(0.02f, false);
            }

            Assert.AreEqual(4f, motion.Position, 0.05f);
            for (int i = 0; i < 135; i++)
            {
                motion.Tick(0.02f, false);
            }

            Assert.AreEqual(0f, motion.Position, 0.05f);
        }

        [Test]
        public void SomeoneAhead_StopsAndThenTurnsBack()
        {
            var motion = new ShuttleMotion(4f, 2f, 0f, 0.8f);
            for (int i = 0; i < 50; i++)
            {
                motion.Tick(0.02f, false);
            }

            float stopped = motion.Position;
            for (int i = 0; i < 30; i++)
            {
                motion.Tick(0.02f, true);
            }

            Assert.AreEqual(stopped, motion.Position, 0.0001f, "前方有人就停住");
            for (int i = 0; i < 15; i++)
            {
                motion.Tick(0.02f, true);
            }

            motion.Tick(0.02f, false);
            Assert.Less(motion.Position, stopped, "等太久就往回走");
        }
    }
}
