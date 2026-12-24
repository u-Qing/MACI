using UnityEngine;

namespace CyberInvasion
{
    /// <summary>怪物與 Boss 共用的瞄準輔助：視線判斷、預判射擊。</summary>
    public static class EnemyAim
    {
        private static int _frame = -1;
        private static Vector2 _lastPosition;
        private static float _lastTime;
        private static Vector2 _velocity;
        private static PlayerController _tracked;

        /// <summary>兩點之間沒有牆、掩體或閘門。</summary>
        public static bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            return Physics2D.CircleCast(from, 0.15f, delta.normalized, delta.magnitude,
                1 << GameLayers.Environment).collider == null;
        }

        /// <summary>依玩家位置變化估計速度；需要瞄準的物件每幀呼叫。</summary>
        public static void Track(PlayerController player)
        {
            if (player == null || _frame == Time.frameCount)
            {
                return;
            }

            Vector2 position = player.transform.position;
            float elapsed = Time.time - _lastTime;
            if (_tracked == player && elapsed > 0f && elapsed < 0.2f)
            {
                _velocity = Vector2.Lerp(_velocity, (position - _lastPosition) / elapsed, 0.25f);
            }
            else
            {
                _velocity = Vector2.zero;
            }

            _tracked = player;
            _frame = Time.frameCount;
            _lastPosition = position;
            _lastTime = Time.time;
        }

        /// <summary>估計的玩家速度。閃避衝刺只有 0.3 秒，所以最多當成正常跑速的 1.2 倍，不會被閃避騙走。</summary>
        public static Vector2 PlayerVelocity(PlayerController player)
        {
            return player == null || _tracked != player
                ? Vector2.zero
                : Vector2.ClampMagnitude(_velocity, player.Stats.moveSpeed * 1.2f);
        }

        /// <summary>完全預判比直射多轉幾度（逆時針為正）：假設玩家維持目前速度，前方是牆就停在牆前。</summary>
        public static float LeadAngle(Vector2 origin, PlayerController player, float bulletSpeed)
        {
            Vector2 position = player.transform.position;
            Vector2 toPlayer = position - origin;
            Vector2 velocity = PlayerVelocity(player);
            Vector2 travel = velocity * BossBrain.InterceptTime(toPlayer, velocity, bulletSpeed, 1.2f);
            float distance = travel.magnitude;
            if (distance < 0.01f)
            {
                return 0f;
            }

            return Vector2.SignedAngle(toPlayer, toPlayer + travel / distance * FreeDistance(position, travel, distance));
        }

        /// <summary>從 from 往 direction 走，遇到牆、掩體或閘門前能走多遠（最多 distance）。</summary>
        public static float FreeDistance(Vector2 from, Vector2 direction, float distance)
        {
            RaycastHit2D hit = Physics2D.CircleCast(from, 0.3f, direction.normalized, distance, 1 << GameLayers.Environment);
            return hit.collider == null ? distance : hit.distance;
        }

        /// <summary>朝玩家預計到達的位置瞄準；strength 0 = 直接瞄準，1 = 完全預判。</summary>
        public static Vector2 Lead(Vector2 origin, PlayerController player, float bulletSpeed, float strength)
        {
            Vector2 position = player.transform.position;
            float flight = Mathf.Min(1f, (position - origin).magnitude / Mathf.Max(0.1f, bulletSpeed));
            return position + _velocity * (flight * strength) - origin;
        }
    }
}
