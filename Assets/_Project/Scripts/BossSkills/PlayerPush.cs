using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 推開或拉近玩家（斥力場、事件視界）。在玩家自己的移動之外再加位移，遇到牆與掩體就停，不會穿過去。
    /// 閃避無敵時不受影響。第一次需要時自動加到玩家身上。
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerPush : MonoBehaviour
    {
        private const float PushSpeed = 18f;

        private PlayerController _player;
        private Rigidbody2D _body;
        private Vector2 _impulse;
        private Vector2 _pull;

        public static PlayerPush For(PlayerController player)
        {
            var push = player.GetComponent<PlayerPush>();
            return push != null ? push : player.gameObject.AddComponent<PlayerPush>();
        }

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _body = GetComponent<Rigidbody2D>();
        }

        /// <summary>推開一段距離（向量長度就是距離）。</summary>
        public void Shove(Vector2 offset)
        {
            _impulse = offset;
        }

        /// <summary>這一個物理步的拉力速度；要持續拉就每幀呼叫。</summary>
        public void Pull(Vector2 velocity)
        {
            _pull = velocity;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 step = _pull * dt;
            _pull = Vector2.zero;
            if (_impulse.sqrMagnitude > 0.0001f)
            {
                Vector2 push = Vector2.ClampMagnitude(_impulse, PushSpeed * dt);
                _impulse -= push;
                step += push;
            }

            float distance = step.magnitude;
            if (distance < 0.0001f || !_player.IsAlive || _player.IsDodgeInvincible)
            {
                return;
            }

            float free = EnemyAim.FreeDistance(_body.position, step, distance + 0.05f);
            _body.position += step / distance * Mathf.Clamp(free - 0.05f, 0f, distance);
        }
    }
}
