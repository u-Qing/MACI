using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 接觸傷害：碰到 targetLayers 裡可受傷的物件就呼叫 CombatSystem。
    /// 碰撞體是實體或 Trigger 都可以。頻率由目標的受擊無敵限制（玩家每 0.5 秒最多一次，TC-HIT-01）。
    /// 怪物（T10）把它掛在身上，damage 填 EnemyData.contactDamage。
    /// </summary>
    public class Hitbox : MonoBehaviour
    {
        [SerializeField, Min(0)] private int damage = 8;
        [SerializeField] private LayerMask targetLayers = 1 << GameLayers.Player;

        private IDamageable _self;

        public int Damage
        {
            get { return damage; }
            set { damage = Mathf.Max(0, value); }
        }

        public LayerMask TargetLayers
        {
            get { return targetLayers; }
            set { targetLayers = value; }
        }

        private void Awake()
        {
            _self = GetComponentInParent<IDamageable>();
        }

        // 有 OnEnable 才會在 Inspector 顯示啟用勾選框；碰撞回呼即使元件停用也會收到，所以 TryHit 會檢查 enabled
        private void OnEnable()
        {
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryHit(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryHit(collision.collider);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHit(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryHit(other);
        }

        private void TryHit(Collider2D other)
        {
            if (!enabled || other == null || damage <= 0)
            {
                return;
            }

            if ((targetLayers.value & (1 << other.gameObject.layer)) == 0)
            {
                return;
            }

            if (_self != null && !_self.IsAlive)
            {
                return;
            }

            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target == null || ReferenceEquals(target, _self))
            {
                return;
            }

            CombatSystem.ApplyDamage(target, damage, target is PlayerController ? DamageSource.From(this, DamageWay.Touch) : default(DamageSource));
        }
    }
}
