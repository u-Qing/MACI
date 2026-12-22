using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    public class CombatSystemTests
    {
        private sealed class Dummy : IDamageable
        {
            public int Hp = 30;
            public bool Invincible;

            public bool IsAlive
            {
                get { return Hp > 0; }
            }

            public int TakeDamage(int amount)
            {
                if (Invincible)
                {
                    return 0;
                }

                int dealt = Mathf.Min(amount, Hp);
                Hp -= dealt;
                return dealt;
            }
        }

        [Test]
        public void ApplyDamage_ReturnsActualDamage_AndHpNeverNegative()
        {
            var dummy = new Dummy { Hp = 30 };

            Assert.AreEqual(10, CombatSystem.ApplyDamage(dummy, 10));
            Assert.AreEqual(20, CombatSystem.ApplyDamage(dummy, 999));
            Assert.AreEqual(0, dummy.Hp);
        }

        [Test]
        public void ApplyDamage_DeadOrInvincibleOrZero_ReturnsZero()
        {
            var dead = new Dummy { Hp = 0 };
            var invincible = new Dummy { Hp = 30, Invincible = true };
            var alive = new Dummy { Hp = 30 };

            Assert.AreEqual(0, CombatSystem.ApplyDamage(dead, 10));
            Assert.AreEqual(0, CombatSystem.ApplyDamage(invincible, 10));
            Assert.AreEqual(0, CombatSystem.ApplyDamage(alive, 0));
            Assert.AreEqual(0, CombatSystem.ApplyDamage(null, 10));
        }

        [Test]
        public void PlayerDamaged_NotRaisedForNonPlayer()
        {
            int raised = 0;
            System.Action<int> handler = amount => raised++;
            CombatSystem.PlayerDamaged += handler;
            try
            {
                CombatSystem.ApplyDamage(new Dummy(), 5);
            }
            finally
            {
                CombatSystem.PlayerDamaged -= handler;
            }

            Assert.AreEqual(0, raised);
        }
    }

    public class GameLayersTests
    {
        [Test]
        public void Bullets_DoNotCollideWithEachOther()
        {
            Assert.IsFalse(GameLayers.ShouldCollide(GameLayers.PlayerBullet, GameLayers.EnemyBullet));
            Assert.IsFalse(GameLayers.ShouldCollide(GameLayers.PlayerBullet, GameLayers.PlayerBullet));
            Assert.IsFalse(GameLayers.ShouldCollide(GameLayers.EnemyBullet, GameLayers.EnemyBullet));
        }

        [Test]
        public void Bullets_HitOnlyTheOtherSide()
        {
            Assert.IsTrue(GameLayers.ShouldCollide(GameLayers.PlayerBullet, GameLayers.Enemy));
            Assert.IsFalse(GameLayers.ShouldCollide(GameLayers.PlayerBullet, GameLayers.Player));
            Assert.IsTrue(GameLayers.ShouldCollide(GameLayers.EnemyBullet, GameLayers.Player));
            Assert.IsFalse(GameLayers.ShouldCollide(GameLayers.EnemyBullet, GameLayers.Enemy));
        }

        [Test]
        public void PickupAndTrigger_OnlyTouchPlayer()
        {
            foreach (int layer in GameLayers.All)
            {
                bool isPlayer = layer == GameLayers.Player;
                Assert.AreEqual(isPlayer, GameLayers.ShouldCollide(GameLayers.Pickup, layer), "Pickup vs " + layer);
                Assert.AreEqual(isPlayer, GameLayers.ShouldCollide(GameLayers.Trigger, layer), "Trigger vs " + layer);
            }
        }

        [Test]
        public void Matrix_IsSymmetric()
        {
            foreach (int a in GameLayers.All)
            {
                foreach (int b in GameLayers.All)
                {
                    Assert.AreEqual(GameLayers.ShouldCollide(a, b), GameLayers.ShouldCollide(b, a));
                }
            }
        }
    }

    public class ErrorLoggerTests
    {
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CyberInvasionLoggerTest_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void Write_AppendsEntryWithTypeAndMessage()
        {
            string path = Path.Combine(_folder, ErrorLogger.FileName);

            ErrorLogger.Write(path, LogType.Exception, "測試例外", "at Foo()");

            string text = File.ReadAllText(path);
            StringAssert.Contains("Exception: 測試例外", text);
            StringAssert.Contains("at Foo()", text);
        }

        [Test]
        public void RotateIfNeeded_MovesLargeFileToOldLog()
        {
            string path = Path.Combine(_folder, ErrorLogger.FileName);
            File.WriteAllText(path, new string('x', 200));

            bool rotated = ErrorLogger.RotateIfNeeded(path, 100);

            Assert.IsTrue(rotated);
            Assert.IsFalse(File.Exists(path));
            Assert.IsTrue(File.Exists(Path.Combine(_folder, ErrorLogger.OldFileName)));
        }

        [Test]
        public void RotateIfNeeded_SmallFile_Untouched()
        {
            string path = Path.Combine(_folder, ErrorLogger.FileName);
            File.WriteAllText(path, "small");

            Assert.IsFalse(ErrorLogger.RotateIfNeeded(path, 100));
            Assert.IsTrue(File.Exists(path));
        }
    }
}
