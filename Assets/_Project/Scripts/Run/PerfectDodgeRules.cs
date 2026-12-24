using UnityEngine;

namespace CyberInvasion
{
    /// <summary>精準閃避的判定（純函式，FR-10.1）：玩家如果站著不動，是不是馬上就會被打中。</summary>
    public static class PerfectDodgeRules
    {
        /// <summary>多久以內會打中才算「快打中」（秒）。</summary>
        public const float Window = 0.25f;

        /// <summary>子彈與玩家的判定距離：玩家半徑 0.4 加子彈 0.12，再留一點餘裕。</summary>
        public const float BulletReach = 0.62f;

        /// <summary>怪物貼身的判定距離：兩者半徑各 0.4，再留一點餘裕。</summary>
        public const float BodyReach = 0.95f;

        /// <param name="offset">威脅相對於玩家的位置。</param>
        /// <param name="velocity">威脅的速度。</param>
        public static bool WillHit(Vector2 offset, Vector2 velocity, float reach, float window)
        {
            float speed = velocity.sqrMagnitude;
            float approach = -Vector2.Dot(offset, velocity);
            if (speed < 0.0001f || approach <= 0f)
            {
                return false; // 沒有在動，或正在遠離
            }

            float time = Mathf.Min(window, approach / speed);
            return (offset + velocity * time).sqrMagnitude <= reach * reach;
        }
    }
}
