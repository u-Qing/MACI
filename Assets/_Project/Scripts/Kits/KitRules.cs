using UnityEngine;

namespace CyberInvasion
{
    /// <summary>角色戰鬥的純計算（FR-12），單元測試直接呼叫。</summary>
    public static class KitRules
    {
        /// <summary>貼身時不看角度，避免敵人重疊在身上卻打不到。</summary>
        public const float CloseRange = 0.55f;

        /// <summary>每次揮擊打中，專屬技能減少的冷卻秒數。</summary>
        public const float HitRecover = 0.3f;

        /// <summary>近戰時的移動速度倍率。</summary>
        public const float MeleeMove = 0.8f;

        /// <summary>方向 offset 是不是在扇形內；angle 是總角度。</summary>
        public static bool InArc(Vector2 offset, Vector2 direction, float radius, float angle)
        {
            float distance = offset.magnitude;
            return distance <= radius && (angle >= 360f || distance <= CloseRange || Vector2.Angle(direction, offset) <= angle * 0.5f);
        }

        /// <summary>從 from 往 to 最多走 limit 單位。</summary>
        public static Vector2 Clamp(Vector2 from, Vector2 to, float limit)
        {
            return from + Vector2.ClampMagnitude(to - from, limit);
        }

        /// <summary>二次穿透：每打穿一個 +gain，最多 +60%。</summary>
        public static float PassBonus(int passed, float gain)
        {
            return 1f + Mathf.Min(0.6f, passed * gain);
        }

        /// <summary>這一發是不是同步彈；shots 是上一次同步彈之後射出的發數（含這一發）。</summary>
        public static bool IsSync(int shots, bool overclocked, bool highSync)
        {
            return shots >= (overclocked ? 3 : highSync ? 4 : 5);
        }

        /// <summary>致命傷害只剩 1 HP 時，實際要扣多少。</summary>
        public static int KeepAlive(int damage, int hp)
        {
            return damage >= hp ? Mathf.Max(0, hp - 1) : damage;
        }
    }
}
