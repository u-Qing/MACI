using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Unity 2022.3 與 Unity 6 的 API 差異（Unity 6 把 Rigidbody2D.velocity 改名為 linearVelocity）。
    /// </summary>
    public static class Rb2DCompat
    {
        public static void SetVelocity(Rigidbody2D body, Vector2 velocity)
        {
            if (body == null)
            {
                return;
            }

#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = velocity;
#else
            body.velocity = velocity;
#endif
        }

        public static Vector2 GetVelocity(Rigidbody2D body)
        {
            if (body == null)
            {
                return Vector2.zero;
            }

#if UNITY_6000_0_OR_NEWER
            return body.linearVelocity;
#else
            return body.velocity;
#endif
        }
    }

    public static class VectorUtil
    {
        /// <summary>逆時針旋轉 degrees 度。</summary>
        public static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }

        public static float Angle(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        public static Vector2 SafeNormalize(Vector2 vector, Vector2 fallback)
        {
            return vector.sqrMagnitude > 0.0001f ? vector.normalized : fallback;
        }
    }
}
