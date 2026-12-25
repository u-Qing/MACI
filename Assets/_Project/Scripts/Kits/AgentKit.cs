using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 特務：每第 5 發是同步彈；方塊鎚三段連擊，第三下砸地；專屬技能「權限接管」張開一塊安全區。
    /// </summary>
    internal sealed class AgentKit : HeroKit
    {
        private const float FieldRadius = 3f;
        private const float FieldSeconds = 4f;
        private const float FieldReach = 6f;
        private const int CoresPerRecover = 5;

        private static readonly Color Cyan = new Color(0.24f, 0.92f, 1f, 0.9f);
        private static readonly Color Heat = new Color(1f, 0.25f, 0.85f, 1f);

        private readonly MeleeSpec _melee = new MeleeSpec
        {
            Damage = new[] { 24f, 24f, 36f }, Interval = 0.55f, Range = 2f, Angle = 100f, WeaponScale = 1.25f,
            Swing = "agent_melee_swing", SwingRadius = 1.48f
        };

        private Sprite _syncBullet;
        private ResourceSystem _resources;
        private int _shots;
        private int _lastCores;
        private int _collected;
        private float _overloadLeft;
        private float _echoLeft;
        private float _echoDamage;
        private bool _backupUsed;

        public AgentKit(PlayerKit host) : base(host)
        {
        }

        public override MeleeSpec Melee
        {
            get { return _melee; }
        }

        public override float BulletDamage
        {
            get { return 10f; }
        }

        public override float MeleeDamage
        {
            get { return 1f + Host.Value("agent_boost"); }
        }

        public override float FireRate
        {
            get { return _overloadLeft > 0f ? HeroSkills.Node("agent_overload").value : 1f; }
        }

        public override void Begin()
        {
            _syncBullet = Host.SpecialBullet("sync");
            _resources = ResourceSystem.Instance;
            if (_resources != null)
            {
                _lastCores = _resources.RunCores;
                _resources.CoresChanged += HandleCores;
            }

            if (Host.Skills != null)
            {
                Host.Skills.Shield.Expired += HandleShieldExpired;
            }
        }

        public override void End()
        {
            if (_resources != null)
            {
                _resources.CoresChanged -= HandleCores;
            }
        }

        public override void Passives(KitBonus bonus)
        {
            bonus.MaxHp += Mathf.RoundToInt(Host.Value("agent_armor"));
            bonus.Damage += Host.Value("agent_power");
            bonus.Pickup += Host.Value("agent_magnet");
        }

        public override void Tick(float dt)
        {
            _overloadLeft = Mathf.Max(0f, _overloadLeft - dt);
            if (_echoLeft > 0f)
            {
                _echoLeft -= dt;
                if (_echoLeft <= 0f)
                {
                    Pulse(_echoDamage);
                }
            }
        }

        // ---------------- 遠攻與近戰 ----------------

        public override void Fire(Vector2 origin, Vector2 direction, float power)
        {
            _shots++;
            RunShot shot = RunStats.NewShot(1);
            if (!KitRules.IsSync(_shots, _overloadLeft > 0f && Host.Has("agent_overload2"), Perk(KitPerk.HighSync)))
            {
                Player.Spawn(origin, direction, power * BulletDamage, KitShot.Normal).Track(shot);
                return;
            }

            _shots = 0;
            Host.ShotSound = "agent_shot_sync";
            float strength = Host.Has("agent_sync") ? 2f : 1.5f;
            Player.Spawn(origin, direction, power * BulletDamage * strength, KitShot.Normal, _syncBullet, 1.35f, 1).Track(shot);
        }

        public override void Swing(int step)
        {
            float damage = _melee.Damage[step] * Host.MeleePower;
            int count;
            if (step < 2)
            {
                SwingFx(_melee.Swing, _melee.SwingRadius, Reach, Host.Flip);
                count = Slash(Reach, _melee.Angle, damage);
            }
            else
            {
                Vector2 center = Position + Aim;
                KitFx.Play("agent_melee_slam", center, 0f, Reach / 1.53f, 0.3f);
                List<IDamageable> hits = Host.Circle(center, Reach);
                count = hits.Count;
                foreach (IDamageable target in hits)
                {
                    EnemyStatus status = target is EnemyBase ? EnemyStatus.For(target) : null;
                    if (status != null)
                    {
                        status.Stun(0.3f);
                    }
                }

                Host.StrikeAll(hits, damage, HitKind.Melee, center, 0f);
                if (Host.Has("agent_rebuild"))
                {
                    KitArea.Create("agent_override", center, 1.8f, 1.84f, 1.5f, 0.1f, 30f, Cyan, point => Hold(point, 1.8f, 0.7f, false));
                }
            }

            if (count > 0)
            {
                Host.MeleeConnected();
            }
        }

        // ---------------- 專屬技能：權限接管 ----------------

        public override bool Exclusive()
        {
            InputHandler input = InputHandler.Instance;
            Vector2 aim = input != null ? input.AimWorld : Position + Aim * 3f;
            Vector2 center = KitRules.Clamp(Position, aim, FieldReach);
            RingBurst.Play(center, FieldRadius, Cyan);
            KitArea.Create("agent_override", center, FieldRadius, 1.84f, FieldSeconds, 0.1f, 14f, Cyan, point => Hold(point, FieldRadius, 0.6f, true));
            return true;
        }

        /// <summary>接管場的效果：小怪與 Boss 減速；完整的接管場另外清掉子彈、增加受到的傷害。</summary>
        private void Hold(Vector2 center, float radius, float speed, bool full)
        {
            if (full)
            {
                BulletQuery.Purge(center, radius);
            }

            foreach (IDamageable target in Host.Circle(center, radius))
            {
                EnemyStatus status = EnemyStatus.For(target);
                if (status == null)
                {
                    continue;
                }

                status.Slow(KitHits.IsBoss(target) ? 0.85f : speed, 0.25f);
                if (full)
                {
                    status.Expose(1.15f, 0.25f);
                }
            }
        }

        // ---------------- Q、E、R ----------------

        public override bool Cast(int slot, float value)
        {
            switch (slot)
            {
                case 0:
                    float damage = value * Host.Power;
                    Pulse(damage);
                    if (Host.Has("agent_pulse2"))
                    {
                        _echoDamage = damage * 0.5f;
                        _echoLeft = 0.6f;
                    }

                    return true;
                case 1:
                    Host.Skills.Shield.Activate(Mathf.RoundToInt(value), 3f);
                    return true;
                default:
                    _overloadLeft = Host.Has("agent_overload2") ? 6f : 5f;
                    Host.Glow(Heat, _overloadLeft);
                    return true;
            }
        }

        private void Pulse(float damage)
        {
            Blast(Position, 3f, damage, 0f, 0f, Cyan, Player.Modifiers.PurgeBullets);
        }

        // ---------------- 被動 ----------------

        /// <summary>回授：護盾時間到時，剩下的一半變成 HP。</summary>
        private void HandleShieldExpired(int left)
        {
            if (Host.Has("agent_shield2"))
            {
                Player.Heal(left / 2);
            }
        }

        /// <summary>資料回收：這一場每撿 5 個核心，所有冷卻 −1 秒。</summary>
        private void HandleCores(int held, int run)
        {
            int gained = run - _lastCores;
            _lastCores = run;
            if (gained <= 0 || !Host.Has("agent_harvest"))
            {
                return;
            }

            _collected += gained;
            while (_collected >= CoresPerRecover)
            {
                _collected -= CoresPerRecover;
                Host.RecoverAll(1f);
            }
        }

        /// <summary>應急電源：每關一次。</summary>
        public override bool PreventDeath()
        {
            if (_backupUsed || !Host.Has("agent_backup"))
            {
                return false;
            }

            _backupUsed = true;
            Player.GrantInvincibility(1.5f);
            RingBurst.Play(Position, 2f, Cyan);
            AudioManager.PlaySfx(Sfx.PowerOn);
            return true;
        }
    }
}
