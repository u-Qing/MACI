using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 遠程射擊：玩家在 attackRange 內時，每 fireInterval 秒朝玩家發射一顆怪物彈幕（EnemyBullet 圖層）。
    /// 子彈從 PoolRegistry 取用，不在戰鬥中 Instantiate（FR-4.6）。
    /// </summary>
    public class RangedShootBehaviour : EnemyBehaviour
    {
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField, Min(0f)] private float muzzleOffset = 0.5f;
        [SerializeField, Min(0.1f)] private float bulletLifetime = 3f;

        private const float Windup = 0.4f; // SDD §3.4

        private float _cooldown;
        private float _windupLeft;
        private int _shots;
        private Transform _visual;
        private Vector3 _visualScale;

        public Projectile BulletPrefab
        {
            get { return bulletPrefab; }
        }

        protected override void OnBind()
        {
            // 錯開同一波怪物的第一發
            _cooldown = UnityEngine.Random.Range(0.4f, Data.fireInterval);
            _visual = transform.Find("Body");
            if (_visual != null)
            {
                _visualScale = _visual.localScale;
            }
        }

        public override void TickBehaviour(float deltaTime)
        {
            EnemyAim.Track(Owner.Target);
            _cooldown -= deltaTime;

            Vector2 toTarget;
            if (bulletPrefab == null || !TryGetToTarget(out toTarget))
            {
                return;
            }

            if (_windupLeft > 0f)
            {
                _windupLeft -= deltaTime;
                if (_windupLeft <= 0f)
                {
                    SetSwell(1f);
                    Fire();
                }

                return;
            }

            // 看不到玩家時不開火，保留冷卻，一露出來就蓄力
            if (_cooldown > Windup || toTarget.magnitude > Data.attackRange ||
                !EnemyAim.HasLineOfSight(Owner.Position, Owner.Position + toTarget))
            {
                return;
            }

            _windupLeft = Windup;
            SetSwell(1.2f);
        }

        /// <summary>直射與預判交替；每第三次射三發扇形。</summary>
        private void Fire()
        {
            _cooldown = Data.fireInterval;
            _shots++;
            Vector2 origin = Owner.Position;
            Vector2 aim = EnemyAim.Lead(origin, Owner.Target, Data.bulletSpeed, _shots % 2 == 0 ? 0.9f : 0f).normalized;
            int side = _shots % 3 == 0 ? 1 : 0;
            for (int i = -side; i <= side; i++)
            {
                Vector2 direction = VectorUtil.Rotate(aim, i * 14f);
                PoolRegistry.FireProjectile(bulletPrefab, origin + direction * muzzleOffset, direction,
                    Data.bulletSpeed, Data.bulletDamage, bulletLifetime, Owner.transform);
            }
        }

        private void SetSwell(float factor)
        {
            if (_visual != null)
            {
                _visual.localScale = _visualScale * factor;
            }
        }
    }
}
