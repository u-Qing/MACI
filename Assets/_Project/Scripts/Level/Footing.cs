using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 腳下有沒有地板：破洞放在 Pit 圖層的觸發區，不和任何東西碰撞，所以子彈與視線照樣穿過。
    /// 怪物找路時把洞當成障礙（GameLayers.Unwalkable），掉落由 PitZone 處理。
    /// </summary>
    public static class Footing
    {
        /// <summary>腳底相對角色中心的位置。</summary>
        public static readonly Vector2 Foot = new Vector2(0f, -0.4f);

        private const float FootRadius = 0.2f;

        /// <summary>站在 center 時腳底是否在洞上。</summary>
        public static bool IsOverPit(Vector2 center)
        {
            return Physics2D.OverlapPoint(center + Foot, GameLayers.Mask(GameLayers.Pit)) != null;
        }

        /// <summary>站在 center 時四周 distance 內都有地板。</summary>
        public static bool IsSafe(Vector2 center, float distance)
        {
            return Physics2D.OverlapCircle(center + Foot, distance, GameLayers.Mask(GameLayers.Pit)) == null;
        }

        /// <summary>從 from 直走到 to，腳底不會經過洞。</summary>
        public static bool IsLineSafe(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            return Physics2D.CircleCast(from + Foot, FootRadius, delta.normalized, delta.magnitude,
                GameLayers.Mask(GameLayers.Pit)).collider == null;
        }
    }
}
