using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 獵手：停火一下，下一發就是瞄準彈；雙刀收掉殘血的敵人；專屬技能「鎖定」讓子彈追著目標跑。
    /// </summary>
    internal sealed class HunterKit : HeroKit
    {
        private const float AimedWait = 1.2f;
        private const float LowHp = 0.3f;

        /// <summary>獵手的持續火力最低，Boss 戰拖太久；對 Boss 與守關者補一點傷害。</summary>
        internal const float BossBonus = 1.1f;

        private const float FarRange = 9f;
        private const float LockTurn = 300f;
        private const float LockSeconds = 5f;

        private static readonly Color Rose = new Color(1f, 0.35f, 0.47f, 0.9f);

        private readonly MeleeSpec _melee = new MeleeSpec
        {
            Damage = new[] { 13f }, Interval = 0.45f, Range = 1.8f, Angle = 90f, WeaponScale = 1.05f,
            Swing = "hunter_melee_swing", SwingRadius = 1.44f
        };

        private sealed class Locked
        {
            public IDamageable Target;
            public KitMark Mark;
        }

        private readonly List<Locked> _locks = new List<Locked>();
        private readonly HashSet<IDamageable> _traced = new HashSet<IDamageable>();
        private Sprite _aimedBullet;
        private BeamLine _sight;
        private float _idle;
        private float _lockLeft;
        private float _traceLeft;
        private float _stillFor;
        private float _hurryLeft;
        private bool _cold;
        private bool _charged;
        private bool _restored;

        public HunterKit(PlayerKit host) : base(host)
        {
        }

        public override MeleeSpec Melee
        {
            get { return _melee; }
        }

        public override float BulletDamage
        {
            get { return 27f; }
        }

        public override float MeleeDamage
        {
            get { return 1f + Host.Value("hunter_whet"); }
        }

        public override float MoveSpeed
        {
            get { return _hurryLeft > 0f ? 1f + Host.Value("hunter_reconnect") : 1f; }
        }

        public override float Taken
        {
            get { return _stillFor >= 0.5f ? 1f - Host.Value("hunter_still") : 1f; }
        }

        /// <summary>下一發是瞄準彈。</summary>
        public bool AimedReady
        {
            get { return _cold || _idle >= AimedWait - Host.Value("hunter_breath"); }
        }

        public override void Begin()
        {
            _aimedBullet = Host.SpecialBullet("aimed");
            _sight = BeamLine.Create("AimedSight", 6);
        }

        public override void End()
        {
            if (_sight != null)
            {
                Object.Destroy(_sight.gameObject);
            }
        }

        public override void Tick(float dt)
        {
            _idle += dt;
            _hurryLeft = Mathf.Max(0f, _hurryLeft - dt);
            _stillFor = Player.MoveInput.sqrMagnitude < 0.01f && !Player.Dashing ? _stillFor + dt : 0f;
            TickSight();
            TickLocks(dt);
            if (_traceLeft > 0f)
            {
                _traceLeft -= dt;
                if (_traceLeft <= 0f)
                {
                    _traced.Clear();
                }
            }
        }

        /// <summary>瞄準彈或穿甲彈準備好時，槍口前有一條細線。</summary>
        private void TickSight()
        {
            if (!Player.IsAlive || !_charged && !AimedReady)
            {
                _sight.Hide();
                return;
            }

            Vector2 from = Position + Aim * 1f;
            _sight.Show(from, from + Aim * 4.5f, _charged ? 0.07f : 0.035f, new Color(Rose.r, Rose.g, Rose.b, _charged ? 0.6f : 0.35f));
        }

        // ---------------- 遠攻與近戰 ----------------

        public override void Fire(Vector2 origin, Vector2 direction, float power)
        {
            float range = Host.Value("hunter_scope");
            float speed = range > 0f ? 1.15f : 1f;
            float life = (1f + range) / speed;
            bool aimed = AimedReady;
            _idle = 0f;
            Host.ShotSound = aimed || _charged ? "hunter_shot_aimed" : "hunter_shot";
            RunShot track = RunStats.NewShot(1);
            if (_charged)
            {
                _charged = false;
                var pierce = new KitShot
                {
                    Piercing = true, GainPerPass = Host.Has("hunter_pierce2") ? 0.2f : 0f, Purge = Player.Modifiers.PurgeBullets
                };
                Player.Spawn(origin, direction, Host.Value("hunter_pierce") * Host.Power, pierce, _aimedBullet, 1.5f, 0, speed, life).Track(track);
                return;
            }

            if (aimed)
            {
                _cold = false;
                Player.Spawn(origin, direction, power * BulletDamage * 2f, new KitShot { Aimed = true }, _aimedBullet, 1.25f, 2, speed, life).Track(track);
                return;
            }

            Player.Spawn(origin, direction, power * BulletDamage, KitShot.Normal, null, 1f, 0, speed, life).Track(track);
        }

        /// <summary>一次兩刀。處決：HP 低於 30% 的小怪直接擊敗。</summary>
        public override void Swing(int step)
        {
            SwingFx(_melee.Swing, _melee.SwingRadius, Reach, Host.Flip);
            IDamageable[] hits = Host.Arc(Position, Aim, Reach, _melee.Angle).ToArray();
            float damage = _melee.Damage[0] * Host.MeleePower;
            bool execute = Host.Has("hunter_execute");
            foreach (IDamageable target in hits)
            {
                for (int blade = 0; blade < 2 && KitHits.Alive(target); blade++)
                {
                    var enemy = target as EnemyBase;
                    bool finish = execute && enemy != null && KitHits.HpRatio(target) < LowHp;
                    Host.Strike(target, finish ? Mathf.Max(damage, enemy.Hp * 2f) : damage, HitKind.Melee);
                }
            }

            if (hits.Length > 0)
            {
                Host.MeleeConnected();
            }
        }

        // ---------------- 專屬技能：鎖定 ----------------

        public override bool Exclusive()
        {
            Vector2 aim = InputHandler.Instance != null ? InputHandler.Instance.AimWorld : Position + Aim * 4f;
            List<IDamageable> targets = Candidates();
            targets.Sort((a, b) => (KitHits.PositionOf(a) - aim).sqrMagnitude.CompareTo((KitHits.PositionOf(b) - aim).sqrMagnitude));
            int count = Mathf.Min(targets.Count, Perk(KitPerk.DoubleLock) ? 2 : 1);
            if (count == 0)
            {
                return false; // 場上沒有敵人，不進入冷卻
            }

            ClearLocks();
            _lockLeft = LockSeconds;
            for (int i = 0; i < count; i++)
            {
                _locks.Add(new Locked
                {
                    Target = targets[i], Mark = KitMark.Attach(targets[i], "hunter_lock", 0.42f, LockSeconds, 60f, 0f, Rose)
                });
            }

            return true;
        }

        /// <summary>場上可以鎖定的敵人；Boss 有還沒壞的部位時只列部位。</summary>
        private static List<IDamageable> Candidates()
        {
            var list = new List<IDamageable>();
            foreach (EnemyBase enemy in EnemyBase.All)
            {
                if (enemy.IsAlive)
                {
                    list.Add(enemy);
                }
            }

            BossController boss = BossController.Current;
            if (boss == null || !boss.IsAlive || !boss.IsActivated)
            {
                return list;
            }

            int before = list.Count;
            foreach (BodyPart part in boss.Parts)
            {
                if (part.IsAlive)
                {
                    list.Add(part);
                }
            }

            if (list.Count == before)
            {
                list.Add(boss);
            }

            return list;
        }

        private void TickLocks(float dt)
        {
            if (_locks.Count == 0)
            {
                return;
            }

            _lockLeft -= dt;
            if (_lockLeft <= 0f || !Player.IsAlive)
            {
                ClearLocks();
                return;
            }

            for (int i = _locks.Count - 1; i >= 0; i--)
            {
                if (!KitHits.Alive(_locks[i].Target))
                {
                    _locks.RemoveAt(i);
                    Host.RefundExclusive(0.5f); // 鎖定期間擊敗目標（或打壞部位）
                }
            }
        }

        private void ClearLocks()
        {
            foreach (Locked item in _locks)
            {
                if (item.Mark != null)
                {
                    item.Mark.Remove();
                }
            }

            _locks.Clear();
        }

        private bool IsLocked(IDamageable target)
        {
            foreach (Locked item in _locks)
            {
                if (ReferenceEquals(item.Target, target))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>子彈轉向最近的鎖定目標。</summary>
        public override void Fly(Projectile bullet, KitShot shot, float dt)
        {
            if (_locks.Count == 0)
            {
                return;
            }

            Vector2 from = bullet.transform.position;
            Vector2 best = Vector2.zero;
            float nearest = float.MaxValue;
            foreach (Locked item in _locks)
            {
                Vector2 offset = KitHits.PositionOf(item.Target) - from;
                if (KitHits.Alive(item.Target) && offset.sqrMagnitude < nearest)
                {
                    nearest = offset.sqrMagnitude;
                    best = offset;
                }
            }

            if (nearest < float.MaxValue)
            {
                bullet.Turn(Vector3.RotateTowards(bullet.Direction, best, LockTurn * Mathf.Deg2Rad * dt, 0f));
            }
        }

        // ---------------- Q、E、R ----------------

        public override bool Cast(int slot, float value)
        {
            switch (slot)
            {
                case 0:
                    _charged = true;
                    return true;
                case 1:
                    Spin(value * Host.Power);
                    return true;
                default:
                    Trace();
                    return true;
            }
        }

        private void Spin(float damage)
        {
            Vector2 center = Position;
            KitFx.Play(_melee.Swing, center, VectorUtil.Angle(Aim), 2.2f / _melee.SwingRadius, 0.25f);
            KitFx.Play(_melee.Swing, center, VectorUtil.Angle(-Aim), 2.2f / _melee.SwingRadius, 0.25f);
            if (Host.Has("hunter_bleed"))
            {
                foreach (IDamageable target in Host.Circle(center, 2.2f))
                {
                    EnemyStatus status = EnemyStatus.For(target);
                    if (status != null)
                    {
                        status.Slow(KitHits.IsBoss(target) ? 0.85f : 0.5f, 2f);
                    }
                }
            }

            Blast(center, 2.2f, damage, 0f, 0f, Rose, false);
            Player.Dash(-Aim * 16.7f, 0.18f);
        }

        /// <summary>標記畫面內的敵人 6 秒，受到的傷害 +20%。</summary>
        private void Trace()
        {
            _traceLeft = 6f;
            _traced.Clear();
            float taken = 1f + Host.Value("hunter_trace");
            Camera view = Camera.main;
            foreach (IDamageable target in Candidates())
            {
                if (view != null && !InView(view, KitHits.PositionOf(target)))
                {
                    continue;
                }

                EnemyStatus status = EnemyStatus.For(target);
                if (status != null)
                {
                    status.Expose(taken, _traceLeft);
                    _traced.Add(target);
                    KitMark.Attach(target, "hunter_mark", 0.16f, _traceLeft, 0f, 0.85f, Rose);
                }
            }
        }

        private static bool InView(Camera view, Vector2 position)
        {
            Vector3 point = view.WorldToViewportPoint(position);
            return point.x > -0.02f && point.x < 1.02f && point.y > -0.02f && point.y < 1.02f;
        }

        // ---------------- 命中與受傷 ----------------

        public override float Bonus(IDamageable target, HitKind kind)
        {
            float bonus = IsLocked(target) ? 1.25f : 1f;
            if (KitHits.IsBoss(target))
            {
                bonus *= BossBonus;
            }

            if (kind == HitKind.Melee && KitHits.HpRatio(target) < LowHp)
            {
                bonus *= KitHits.IsBoss(target) && Host.Has("hunter_execute") ? 1.8f : 1.5f;
            }

            float far = Host.Value("hunter_far");
            return far > 0f && KitHits.Distance(target, Position) >= FarRange ? bonus * (1f + far) : bonus;
        }

        public override void Killed(IDamageable target, HitKind kind, KitShot shot)
        {
            if (shot != null && shot.Aimed && Perk(KitPerk.ColdShot))
            {
                _cold = true;
            }

            if (_traced.Remove(target) && Host.Has("hunter_clear"))
            {
                Host.RecoverAll(1.5f);
            }
        }

        public override void Damaged(int amount)
        {
            if (Host.Has("hunter_reconnect"))
            {
                _hurryLeft = 1f;
                Lure.Hide(1f);
            }

            if (!_restored && Host.Has("hunter_restore") && Player.IsAlive && Player.Hp < Player.MaxHp * LowHp)
            {
                _restored = true;
                Player.Heal(Mathf.RoundToInt(Host.Value("hunter_restore")));
                RingBurst.Play(Position, 1.4f, new Color(0.36f, 1f, 0.63f, 0.9f));
                AudioManager.PlaySfx(Sfx.Heal);
            }
        }
    }
}
