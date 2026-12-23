using UnityEngine;

namespace CyberInvasion
{
    /// <summary>簡單避障：前方被牆或掩體擋住時，往兩側找最接近的可走方向，怪物才不會卡在掩體後面。</summary>
    public static class Steering
    {
        private const float BodyRadius = 0.42f;
        private static readonly float[] Angles = { 30f, 55f, 80f, 105f };

        /// <param name="distance">到目標的距離；比這更遠的牆不用避。</param>
        /// <param name="seed">每隻怪物固定的數字，決定先往左或往右繞，避免左右抖動。</param>
        /// <returns>單位向量；輸入為零向量時回傳零向量。</returns>
        public static Vector2 Around(Vector2 position, Vector2 desired, float distance, int seed)
        {
            if (desired.sqrMagnitude < 0.0001f)
            {
                return Vector2.zero;
            }

            Vector2 direction = desired.normalized;
            float look = Mathf.Min(1.3f, distance);
            if (IsClear(position, direction, look))
            {
                return direction;
            }

            float side = (seed & 1) == 0 ? 1f : -1f;
            foreach (float angle in Angles)
            {
                Vector2 first = VectorUtil.Rotate(direction, angle * side);
                if (IsClear(position, first, look))
                {
                    return first;
                }

                Vector2 second = VectorUtil.Rotate(direction, -angle * side);
                if (IsClear(position, second, look))
                {
                    return second;
                }
            }

            return direction;
        }

        public static bool IsClear(Vector2 position, Vector2 direction, float distance)
        {
            return Physics2D.CircleCast(position, BodyRadius, direction, distance,
                GameLayers.Mask(GameLayers.Environment)).collider == null;
        }

        /// <summary>從 from 往 to 走，遇到牆就停在牆前。</summary>
        public static Vector2 ClampToWall(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 0.001f)
            {
                return to;
            }

            RaycastHit2D hit = Physics2D.CircleCast(from, BodyRadius, delta / distance, distance,
                GameLayers.Mask(GameLayers.Environment));
            return hit.collider == null ? to : from + delta / distance * Mathf.Max(0f, hit.distance - 0.05f);
        }
    }
}
