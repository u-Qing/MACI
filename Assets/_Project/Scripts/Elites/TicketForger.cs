using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 黃金票證偽造者（FR-13.4，第五關菁英）。
    /// - 授權：每 6 秒選最近的 2 隻隊友，蓄力 0.8 秒後發金色票證 5 秒（受傷減半、移速 +20%），本體與隊友之間有金線。
    /// - 攻擊：每 3 秒射 3 張扇形票證彈；沒有隊友時不授權，改成每 2 秒射一次。
    /// - 蓄力中被打到硬直就中斷；本體倒下，票證立刻失效（EnemyModifiers.HasTicket）。
    /// 移動由 KeepDistanceBehaviour 負責，要放在它後面，蓄力時才能停下來。
    /// </summary>
    public sealed class TicketForger : EnemyBehaviour, IChargeCue, IPoolUser
    {
        public const string DataId = "golden_ticket_forger";
        private const int MaxTickets = 2;
        private const float GrantRange = 12f;
        private const float RetryAfterInterrupt = 3f;
        private const float Fan = 36f;

        [SerializeField] private Projectile bulletPrefab;
        [SerializeField, Min(0.1f)] private float grantWindup = 0.8f;
        [SerializeField, Min(0.1f)] private float ticketSeconds = 5f;
        [SerializeField, Min(0.1f)] private float shotWindup = 0.5f;
        [SerializeField, Min(0.1f)] private float loneInterval = 2f;

        private readonly List<EnemyBase> _allies = new List<EnemyBase>();
        private readonly BeamLine[] _links = new BeamLine[MaxTickets];
        private float _grantTimer;
        private float _shotTimer;
        private float _windupLeft;
        private bool _granting;
        private bool _shooting;

        public bool IsCharging
        {
            get { return _granting || _shooting; }
        }

        public void PrewarmPools()
        {
            PoolRegistry.Prewarm(bulletPrefab, 30);
        }

        protected override void OnBind()
        {
            _grantTimer = Data.abilityCooldown * 0.35f; // 登場後約 2 秒第一次授權
            _shotTimer = Data.fireInterval;
        }

        public override void TickBehaviour(float deltaTime)
        {
            _grantTimer -= deltaTime;
            _shotTimer -= deltaTime;
            Vector2 toTarget;
            bool hasTarget = TryGetToTarget(out toTarget);
            if (IsCharging)
            {
                Owner.SetDesiredVelocity(Vector2.zero);
                _windupLeft -= deltaTime;
                if (_windupLeft > 0f)
                {
                    return;
                }

                if (_granting)
                {
                    Grant();
                }
                else if (hasTarget)
                {
                    Shoot(toTarget);
                }

                _granting = false;
                _shooting = false;
                return;
            }

            if (_grantTimer <= 0f && FindAllies())
            {
                _granting = true;
                _windupLeft = grantWindup;
                SkillMedia.Play("ticket_charge", Sfx.Shield);
                return;
            }

            if (_shotTimer <= 0f && hasTarget && toTarget.magnitude <= Data.attackRange)
            {
                _shooting = true;
                _windupLeft = shotWindup;
            }
        }

        /// <summary>票證可以發給：近戰、遠程與特化；菁英、守關者、小蠕蟲與自己不行。</summary>
        public static bool CanReceive(string id)
        {
            BestiaryEntry entry = Bestiary.Find(id);
            return entry != null && (entry.Kind == "近戰" || entry.Kind == "遠程" || entry.Kind == "特化");
        }

        private bool FindAllies()
        {
            _allies.Clear();
            foreach (EnemyBase enemy in EnemyTools.SectorEnemies)
            {
                if (enemy != null && enemy != Owner && enemy.IsAlive && enemy.Data != null && CanReceive(enemy.Data.id) &&
                    Vector2.Distance(enemy.Position, Owner.Position) <= GrantRange)
                {
                    _allies.Add(enemy);
                }
            }

            _allies.Sort((a, b) => (a.Position - Owner.Position).sqrMagnitude.CompareTo((b.Position - Owner.Position).sqrMagnitude));
            if (_allies.Count > MaxTickets)
            {
                _allies.RemoveRange(MaxTickets, _allies.Count - MaxTickets);
            }

            return _allies.Count > 0;
        }

        private void Grant()
        {
            _grantTimer = Data.abilityCooldown;
            foreach (EnemyBase ally in _allies)
            {
                if (ally != null && ally.IsAlive)
                {
                    EnemyModifiers.For(ally).Grant(Owner, ticketSeconds);
                    if (SkillFx.Play("forger_grant", ally.Position, 0.44f, 0f, 1f, SkillFx.Above, null, ally.transform) == null)
                    {
                        RingBurst.Play(ally.Position, 1f, new Color(1f, 0.82f, 0.29f, 0.9f));
                    }
                }
            }

            SkillMedia.Play("ticket_stamp", Sfx.Shockwave);
        }

        private void Shoot(Vector2 toTarget)
        {
            _shotTimer = FindAllies() ? Data.fireInterval : loneInterval;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 direction = VectorUtil.Rotate(toTarget.normalized, i * Fan * 0.5f);
                Projectile bullet = PoolRegistry.FireProjectile(bulletPrefab, Owner.Position + direction * 0.6f, direction,
                    Data.bulletSpeed * ThreatLevel.BulletSpeed, Data.bulletDamage, 5f, Owner.transform);
                BulletMotion.Skin(bullet, "ticket_bullet"); // prefab 的圖縮得太小，看不清楚
            }

            SkillMedia.Play("ticket_shoot", Sfx.Shoot);
        }

        private void Update()
        {
            if (_granting && Owner.StateName == "Hurt")
            {
                _granting = false;
                _grantTimer = RetryAfterInterrupt;
            }
            else if (_shooting && Owner.StateName == "Hurt")
            {
                _shooting = false;
                _shotTimer = 1f;
            }

            DrawLinks();
        }

        /// <summary>金線：蓄力時細，生效中較亮；沿著線就找得到本體。</summary>
        private void DrawLinks()
        {
            for (int i = 0; i < _links.Length; i++)
            {
                EnemyBase ally = i < _allies.Count ? _allies[i] : null;
                bool show = ally != null && ally.IsAlive && (_granting || EnemyModifiers.For(ally).HasTicket);
                if (!show)
                {
                    if (_links[i] != null)
                    {
                        _links[i].Hide();
                    }

                    continue;
                }

                if (_links[i] == null)
                {
                    _links[i] = BeamLine.Create("TicketLink", 6);
                }

                float alpha = _granting ? 0.35f : 0.75f + 0.15f * Mathf.Sin(Time.time * 8f);
                _links[i].Show(Owner.Position, ally.Position, _granting ? 0.05f : 0.09f, new Color(1f, 0.82f, 0.29f, alpha));
            }
        }

        private void OnDestroy()
        {
            foreach (BeamLine link in _links)
            {
                if (link != null)
                {
                    Destroy(link.gameObject);
                }
            }
        }
    }
}
