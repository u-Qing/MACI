using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>角色動畫與攻擊預兆的計算。</summary>
    public class VisualTests
    {
        [Test]
        public void FrameIndex_WrapsAndReverses()
        {
            Assert.AreEqual(0, VisualMath.FrameIndex(0f, 6, false));
            Assert.AreEqual(5, VisualMath.FrameIndex(5.9f, 6, false));
            Assert.AreEqual(1, VisualMath.FrameIndex(7.2f, 6, false));
            Assert.AreEqual(5, VisualMath.FrameIndex(0f, 6, true));
            Assert.AreEqual(0, VisualMath.FrameIndex(3f, 0, false));
        }

        [Test]
        public void LookOffset_StaysInsideRange()
        {
            var range = new Vector2(0.05f, 0.02f);
            Vector2 right = VisualMath.LookOffset(new Vector2(10f, 0f), range);
            Assert.AreEqual(0.05f, right.x, 0.0001f);
            Vector2 down = VisualMath.LookOffset(new Vector2(0f, -10f), range);
            Assert.AreEqual(-0.02f, down.y, 0.0001f);
            Assert.AreEqual(Vector2.zero, VisualMath.LookOffset(Vector2.zero, range));
        }

        [Test]
        public void SortingOrder_LowerIsInFront_AndStaysBetweenGateAndPickup()
        {
            Assert.Greater(VisualMath.SortingOrder(-3f), VisualMath.SortingOrder(2f));
            Assert.GreaterOrEqual(VisualMath.SortingOrder(100f), 2);
            Assert.Less(VisualMath.SortingOrder(-100f), 30);
        }

        [Test]
        public void RangedCooldown_OutOfRange_KeepsWindup()
        {
            float cooldown = 1f;
            for (int i = 0; i < 100; i++)
            {
                cooldown = RangedShootBehaviour.NextCooldown(cooldown, 0.1f, false, 0.4f);
            }

            Assert.AreEqual(0.4f, cooldown, 0.0001f);
        }

        [Test]
        public void RangedCooldown_InRange_CountsDownNormally()
        {
            Assert.AreEqual(0.9f, RangedShootBehaviour.NextCooldown(1f, 0.1f, true, 0.4f), 0.0001f);
            Assert.Less(RangedShootBehaviour.NextCooldown(0.05f, 0.1f, true, 0.4f), 0f);
        }
    }
}
