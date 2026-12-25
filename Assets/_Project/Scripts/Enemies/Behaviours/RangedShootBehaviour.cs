using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 遠程射擊：玩家在 attackRange 內且看得到時，每 fireInterval 秒朝玩家發射怪物彈幕（EnemyBullet 圖層）。
    /// 子彈從 PoolRegistry 取用，不在戰鬥中 Instantiate（FR-4.6）。
    /// 開火前 windup 秒為預兆（IsWindingUp，EnemyVisual 會換成蓄力臉）；玩家剛走進射程或剛露出掩體時也至少有這段時間可以反應。
    /// 一般遠程怪直射與預判交替，每第三次射三發扇形；雙生彈（bulletsPerShot 大於 1）與有其他能力的怪物不射扇形。
    /// </summary>
    public class RangedShootBehaviour : EnemyBehaviour, IPoolUser
    {
        private const float SniperSpeed = 10f; // 彈速到這裡就算狙擊，用比較尖銳的開火聲

        [SerializeField] private Projectile bulletPrefab;
        [SerializeField, Min(0f)] private float muzzleOffset = 0.5f;
        [SerializeField, Min(0.1f)] private float bulletLifetime = 3f;
        [Tooltip("開火前的預兆時間（秒），SDD §3.4。")]
        [SerializeField, Min(0f)] private float windup = 0.4f;
        [Tooltip("一次發射幾顆；雜湊干擾器為 2（雙生彈）。")]
        [SerializeField, Min(1)] private int bulletsPerShot = 1;
        [Tooltip("多顆時彼此的間距；子彈會在飛行途中交叉。")]
        [SerializeField, Min(0f)] private float lateralSpacing = 0.7f;
        [SerializeField, Range(0f, 30f)] private float crossAngle = 5f;
        [Tooltip("偶數次射擊的預判程度；0 = 一律直射。")]
        [SerializeField, Range(0f, 1f)] private float lead = 0.9f;
        [Tooltip("扇形三發中相鄰兩發的角度。")]
        [SerializeField, Range(0f, 45f)] private float fanAngle = 14f;

        private float _cooldown;
        private int _shots;
        private bool _canFan;

        public Projectile BulletPrefab
        {
            get { return bulletPrefab; }
        }

        private float BulletSpeed
        {
            get { return Data.bulletSpeed * ThreatLevel.BulletSpeed; }
        }

        /// <summary>即將開火。</summary>
        public bool IsWindingUp { get; private set; }

        protected override void OnBind()
        {
            // 錯開同一波怪物的第一發
            _cooldown = UnityEngine.Random.Range(0.4f, Data.fireInterval);
            // 移動＋射擊以外還有別的行為，就是特化或菁英怪
            _canFan = bulletsPerShot == 1 && GetComponents<EnemyBehaviour>().Length <= 2;
        }

        public override void TickBehaviour(float deltaTime)
        {
            EnemyAim.Track(Owner.Target);
            Vector2 toTarget = Vector2.zero;
            bool ready = bulletPrefab != null && TryGetToTarget(out toTarget) && toTarget.magnitude <= Data.attackRange &&
                         EnemyAim.HasLineOfSight(Owner.Position, Owner.Position + toTarget);
            _cooldown = NextCooldown(_cooldown, deltaTime, ready, windup);
            bool winding = ready && _cooldown <= windup;
            if (winding && !IsWindingUp && Data.bulletSpeed >= SniperSpeed)
            {
                SkillFx.Play("sniper_glint", Owner.Position, 0.42f, 0f, 1f, SkillFx.Above, EnemyFx.ColorOf(Owner), Owner.transform);
            }

            IsWindingUp = winding;
            if (!ready || _cooldown > 0f)
            {
                return;
            }

            _cooldown = Data.fireInterval * ThreatLevel.Interval;
            IsWindingUp = false;
            Fire();
        }

        private void Fire()
        {
            _shots++;
            AudioManager.PlaySfx(Data.bulletSpeed >= SniperSpeed ? Sfx.SniperShoot : Sfx.EnemyShoot);
            Vector2 center = Owner.Position;
            Vector2 direction = (Lure.Active ? Lure.Position - center
                : EnemyAim.Lead(center, Owner.Target, BulletSpeed, _shots % 2 == 0 ? lead : 0f)).normalized;
            SkillFx.Play("enemy_muzzle", center + direction * muzzleOffset, 0.16f, VectorUtil.Angle(direction), 1f, SkillFx.Above,
                EnemyFx.ColorOf(Owner));
            if (_canFan)
            {
                int side = _shots % 3 == 0 ? 1 : 0;
                for (int i = -side; i <= side; i++)
                {
                    Vector2 aim = VectorUtil.Rotate(direction, i * fanAngle);
                    Shoot(center + aim * muzzleOffset, aim);
                }

                return;
            }

            Vector2 origin = center + direction * muzzleOffset;
            for (int i = 0; i < bulletsPerShot; i++)
            {
                float side = bulletsPerShot == 1 ? 0f : i - (bulletsPerShot - 1) * 0.5f;
                Vector2 offset = new Vector2(-direction.y, direction.x) * (side * lateralSpacing);
                Shoot(origin + offset, VectorUtil.Rotate(direction, -side * 2f * crossAngle)); // 往中間交叉
            }
        }

        private void Shoot(Vector2 position, Vector2 direction)
        {
            PoolRegistry.FireProjectile(bulletPrefab, position, direction, BulletSpeed, Data.bulletDamage,
                bulletLifetime, Owner.transform);
        }

        public void PrewarmPools()
        {
            PoolRegistry.Prewarm(bulletPrefab, 50);
        }

        /// <summary>冷卻倒數；看不到玩家時停在 windup，保證開火前一定看得到預兆。</summary>
        public static float NextCooldown(float cooldown, float deltaTime, bool ready, float windup)
        {
            float next = cooldown - deltaTime;
            return ready ? next : Mathf.Max(next, windup);
        }
    }
}
