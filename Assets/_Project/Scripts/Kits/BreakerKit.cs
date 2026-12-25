using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 破壁者：五管散彈，貼近時把小怪推開；大劍兩段重擊，劈開護盾與子彈；專屬技能「開門」舉劍衝鋒。
    /// </summary>
    internal sealed class BreakerKit : HeroKit
    {
        private const float PelletAngle = 5f;
        private const float RushSpeed = 16f;
        private const float RushDamage = 80f;
        private const float CloseRange = 3f;

        private static readonly Color Amber = new Color(1f, 0.6f, 0.24f, 0.9f);

        private readonly MeleeSpec _melee = new MeleeSpec
        {
            Damage = new[] { 54f, 68f }, Interval = 0.9f, Range = 2.8f, Angle = 140f, WeaponScale = 2.3f,
            Swing = "breaker_melee_swing", SwingRadius = 1.84f
        };

        private readonly HashSet<IDamageable> _rammed = new HashSet<IDamageable>();
        private float _rushLeft;
        private float _turnAt;
        private float _repairLeft;
        private float _regen;

        public BreakerKit(PlayerKit host) : base(host)
        {
        }

        public override MeleeSpec Melee
        {
            get { return _melee; }
        }

        public override float BulletDamage
        {
            get { return 9f; }
        }

        public override float Reach
        {
            get { return _melee.Range + Host.Value("breaker_reach"); }
        }

        public override bool Charges
        {
            get { return Host.Has("breaker_heavyslash"); }
        }

        public override bool HoldsWeapon
        {
            get { return _rushLeft > 0f; }
        }

        private bool Repairing
        {
            get { return _repairLeft > 0f; }
        }

        public override float Taken
        {
            get { return (_rushLeft > 0f ? 0.5f : 1f) * (Repairing ? 1f - Host.Value("breaker_repair") : 1f); }
        }

        public override void Passives(KitBonus bonus)
        {
            bonus.MaxHp += Mathf.RoundToInt(Host.Value("breaker_vest"));
            Player.SetWeight(Host.Has("breaker_heavy") ? 20f : 1f);
        }

        public override void Tick(float dt)
        {
            TickRush(dt);
            if (!Repairing)
            {
                return;
            }

            _repairLeft -= dt;
            _regen += 3f * dt;
            if (_regen >= 1f)
            {
                _regen -= 1f;
                Player.Heal(1);
            }
        }

        // ---------------- 遠攻與近戰 ----------------

        public override void Fire(Vector2 origin, Vector2 direction, float power)
        {
            int side = 2 + (Repairing && Host.Has("breaker_overtime") ? 1 : 0);
            float pellet = 6f + Host.Value("breaker_shotgun");
            RunShot shot = RunStats.NewShot(1 + 2 * side);
            Player.Spawn(origin, direction, power * BulletDamage, KitShot.Normal).Track(shot);
            for (int i = 1; i <= side; i++)
            {
                Player.Spawn(origin, VectorUtil.Rotate(direction, PelletAngle * i), power * pellet, KitShot.Normal).Track(shot);
                Player.Spawn(origin, VectorUtil.Rotate(direction, -PelletAngle * i), power * pellet, KitShot.Normal).Track(shot);
            }
        }

        public override void Swing(int step)
        {
            int count;
            if (step == KitMelee.Heavy)
            {
                Vector2 center = Position;
                KitFx.Play(_melee.Swing, center, VectorUtil.Angle(Aim), 3.5f / _melee.SwingRadius, 0.3f, 0.1f, Host.Flip);
                RingBurst.Play(center, 3.5f, Amber);
                BulletQuery.Purge(center, 3.5f);
                List<IDamageable> hits = Host.Circle(center, 3.5f);
                count = hits.Count;
                Host.StrikeAll(hits, Host.Value("breaker_heavyslash") * Host.MeleePower, HitKind.Melee, center, ShoveDistance(1.5f));
            }
            else
            {
                SwingFx(_melee.Swing, _melee.SwingRadius, Reach, Host.Flip);
                foreach (Projectile bullet in Host.BulletsIn(Position, Aim, Reach, _melee.Angle).ToArray())
                {
                    bullet.Despawn();
                }

                count = Slash(Reach, _melee.Angle, _melee.Damage[step] * Host.MeleePower, ShoveDistance(0.8f));
            }

            if (count > 0)
            {
                Host.MeleeConnected();
            }
        }

        private float ShoveDistance(float distance)
        {
            return distance * (1f + Host.Value("breaker_heavy"));
        }

        // ---------------- 專屬技能：開門 ----------------

        public override bool Exclusive()
        {
            bool longer = Perk(KitPerk.DoubleDoor);
            float distance = longer ? 8f : 5f;
            _rammed.Clear();
            _rushLeft = distance / RushSpeed;
            _turnAt = longer ? _rushLeft * 0.5f : -1f;
            Player.Dash(Aim * RushSpeed, _rushLeft);
            return true;
        }

        private void TickRush(float dt)
        {
            if (_rushLeft <= 0f)
            {
                return;
            }

            if (!Player.Dashing)
            {
                _rushLeft = 0f; // 閃避中斷，或已經衝完
                return;
            }

            _rushLeft -= dt;
            if (_turnAt > 0f && _rushLeft <= _turnAt)
            {
                _turnAt = -1f;
                Player.Dash(Aim * RushSpeed, _rushLeft); // 雙開門：途中往準星轉一次
            }

            Vector2 position = Position;
            Vector2 direction = Player.DashDirection;
            KitFx.Play("breaker_charge", position + direction * 0.5f, VectorUtil.Angle(direction), 0.55f, 0.12f);
            BulletQuery.Purge(position + direction, 1.6f);
            foreach (IDamageable target in Host.Arc(position, direction, 1.5f, 240f).ToArray())
            {
                if (!_rammed.Add(target))
                {
                    continue;
                }

                Host.Shove(target, position - direction, ShoveDistance(2.5f));
                Host.Strike(target, RushDamage * Host.Power * (target is ShieldBlocker ? 2f : 1f), HitKind.Skill);
            }
        }

        // ---------------- Q、E、R ----------------

        public override bool Cast(int slot, float value)
        {
            switch (slot)
            {
                case 0:
                    Vector2 center = Position;
                    Blast(center, 3.5f, value * Host.Power, 0.6f, 0f, Amber, Player.Modifiers.PurgeBullets);
                    if (Host.Has("breaker_crack"))
                    {
                        // 每 0.5 秒一次，所以每次是一半
                        KitArea.Create("breaker_crack", center, 3f, 1.9f, 2.5f, 0.5f, 0f, Amber, Crack);
                    }

                    return true;
                case 1:
                    System.Action<Vector2, Vector2> reflect = null;
                    if (Host.Has("breaker_reflect"))
                    {
                        reflect = (from, back) => Player.Spawn(from, back, 8f * Host.Power, KitShot.Normal);
                    }

                    KitDoor.Create(Position + Aim * 1.5f, Aim, Mathf.RoundToInt(value), 5f, reflect);
                    return true;
                default:
                    _repairLeft = 6f;
                    _regen = 0f;
                    Host.Glow(new Color(0.36f, 1f, 0.63f, 1f), _repairLeft);
                    return true;
            }
        }

        private void Crack(Vector2 center)
        {
            Host.StrikeAll(Host.Circle(center, 3f), Host.Value("breaker_crack") * 0.5f * Host.Power, HitKind.Skill, center, 0f);
        }

        // ---------------- 命中 ----------------

        public override float Bonus(IDamageable target, HitKind kind)
        {
            float bonus = 1f;
            if (kind == HitKind.Melee && target is ShieldBlocker)
            {
                bonus *= 1.5f;
            }

            if (target is ShieldBlocker || target is BodyPart)
            {
                bonus *= 1f + Host.Value("breaker_demolish");
            }

            if (Player.Hp * 2 < Player.MaxHp)
            {
                bonus *= 1f + Host.Value("breaker_rage");
            }

            float close = Host.Value("breaker_close");
            return close > 0f && KitHits.Distance(target, Position) <= CloseRange ? bonus * (1f + close) : bonus;
        }

        /// <summary>散彈在距離 3 以內把小怪推開。</summary>
        public override void Hit(IDamageable target, int dealt, HitKind kind, KitShot shot)
        {
            if (kind == HitKind.Bullet && dealt > 0 && target.IsAlive && KitHits.Distance(target, Position) <= CloseRange)
            {
                Host.Shove(target, Position, ShoveDistance(0.7f));
            }
        }
    }
}
