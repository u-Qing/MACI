using UnityEngine;

namespace CyberInvasion
{
    /// <summary>角色動畫的純計算（EditMode 測試用）。</summary>
    public static class VisualMath
    {
        /// <summary>目前要顯示第幾格；reverse 時倒著播（後退走）。</summary>
        public static int FrameIndex(float frameTime, int count, bool reverse)
        {
            if (count <= 0)
            {
                return 0;
            }

            int index = Mathf.FloorToInt(Mathf.Repeat(frameTime, count));
            index = Mathf.Clamp(index, 0, count - 1);
            return reverse ? count - 1 - index : index;
        }

        /// <summary>眼睛看向目標時的位移：方向正確、不超過 range 的橢圓；目標越近位移越小。</summary>
        public static Vector2 LookOffset(Vector2 toTarget, Vector2 range)
        {
            float distance = toTarget.magnitude;
            if (distance < 0.0001f)
            {
                return Vector2.zero;
            }

            Vector2 direction = toTarget / distance * Mathf.Clamp01(distance);
            return new Vector2(direction.x * range.x, direction.y * range.y);
        }

        /// <summary>依腳底的 y（相對於玩家）排前後：越下面越前面。限制在閘門（-40）與拾取物（30）之間。</summary>
        public static int SortingOrder(float footY)
        {
            return Mathf.Clamp(15 - Mathf.RoundToInt(footY), 2, 28);
        }
    }
}
