using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 保持距離：離玩家太遠就靠近、太近就後退，在 keepDistanceMin–Max 之間時繞著玩家橫移。
    /// 搭配 RangedShoot 成為遠程怪（阻斷封包獸、中間人狙擊手）。
    /// </summary>
    public class KeepDistanceBehaviour : EnemyBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float strafeFactor = 0.5f;
        [SerializeField, Min(0.2f)] private float strafeSwitchMin = 1.5f;
        [SerializeField, Min(0.2f)] private float strafeSwitchMax = 3f;

        private float _strafeSign = 1f;
        private float _switchTimer;
        private int _lastHp;
        private float _dodgeLeft;
        private float _dodgeCooldown;
        private float _repathLeft;
        private Vector2 _waypoint;

        protected override void OnBind()
        {
            _strafeSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            _switchTimer = UnityEngine.Random.Range(strafeSwitchMin, strafeSwitchMax);
        }

        public override void TickBehaviour(float deltaTime)
        {
            Vector2 toTarget;
            if (!TryGetToTarget(out toTarget))
            {
                Owner.SetDesiredVelocity(Vector2.zero);
                return;
            }

            _switchTimer -= deltaTime;
            if (_switchTimer <= 0f)
            {
                _strafeSign = -_strafeSign;
                _switchTimer = UnityEngine.Random.Range(strafeSwitchMin, strafeSwitchMax);
            }

            Vector2 from = Owner.Position;
            _dodgeLeft -= deltaTime;
            _dodgeCooldown -= deltaTime;
            _repathLeft -= deltaTime;

            // 中彈後向側面急閃
            if (Owner.Hp < _lastHp && _dodgeCooldown <= 0f)
            {
                _dodgeLeft = 0.3f;
                _dodgeCooldown = 1.2f;
                _strafeSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            }

            _lastHp = Owner.Hp;
            Vector2 side = new Vector2(-toTarget.y, toTarget.x).normalized;
            if (IsBlocked(from, side * _strafeSign))
            {
                _strafeSign = -_strafeSign;
            }

            if (_dodgeLeft > 0f)
            {
                Owner.SetDesiredVelocity(side * (_strafeSign * Data.moveSpeed * 2.2f));
                return;
            }

            // 被掩體擋住視線，或太遠而中間有破洞時，繞過去
            float gap = toTarget.magnitude - Data.keepDistanceMax;
            if (!EnemyAim.HasLineOfSight(from, from + toTarget) ||
                (gap > 0f && !Footing.IsLineSafe(from, from + toTarget.normalized * gap)))
            {
                if (_repathLeft <= 0f || (_waypoint - from).sqrMagnitude < 0.04f)
                {
                    _waypoint = ChaseBehaviour.FindWaypoint(from, from + toTarget);
                    _repathLeft = 0.3f + UnityEngine.Random.Range(0f, 0.1f);
                }

                Owner.SetDesiredVelocity((_waypoint - from).normalized * Data.moveSpeed);
                return;
            }

            float distance = toTarget.magnitude;
            Vector2 direction = distance > 0.0001f ? toTarget / distance : Vector2.right;
            Vector2 velocity;
            if (distance > Data.keepDistanceMax)
            {
                velocity = direction;
            }
            else if (distance < Data.keepDistanceMin)
            {
                // 背後是牆就改橫移，不頂著牆後退
                velocity = IsBlocked(from, -direction) ? side * _strafeSign : -direction;
            }
            else
            {
                velocity = new Vector2(-direction.y, direction.x) * (_strafeSign * strafeFactor);
            }

            Owner.SetDesiredVelocity(velocity * Data.moveSpeed);
        }

        private static bool IsBlocked(Vector2 from, Vector2 direction)
        {
            return Physics2D.CircleCast(from, 0.4f, direction, 0.6f, GameLayers.Unwalkable).collider != null;
        }
    }
}
