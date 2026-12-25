using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 幻影：一次並排兩發；相位踢越踢越快；專屬技能「後門」瞬移並留下會爆炸的分身。
    /// </summary>
    internal sealed class PhantomKit : HeroKit
    {
        private const float CopyShare = 0.3f;
        private const float BladeTurn = 420f;

        private static readonly Color Violet = new Color(0.78f, 0.61f, 1f, 0.9f);

        private readonly MeleeSpec _melee = new MeleeSpec
        {
            Damage = new[] { 16f, 16f, 20f }, Interval = 0.35f, Range = 1.7f, Angle = 80f, WeaponScale = 1.05f, Thrust = true,
            Swing = "phantom_melee_swing", SwingRadius = 1.33f
        };

        private readonly List<SpriteRenderer> _copies = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _copyFaces = new List<SpriteRenderer>();
        private Sprite _blade;
        private KitClone _clone;
        private float _copyLeft;
        private float _phaseLeft;
        private float _slideLeft;
        private float _hasteLeft;
        private int _haste;

        public PhantomKit(PlayerKit host) : base(host)
        {
        }

        public override MeleeSpec Melee
        {
            get { return _melee; }
        }

        public override float BulletDamage
        {
            get { return 5f; }
        }

        public override float MeleeSpeed
        {
            get { return 1f + Host.Value("phantom_combo"); }
        }

        public override float MoveSpeed
        {
            get
            {
                float speed = _hasteLeft > 0f ? 1f + 0.08f * _haste : 1f;
                speed *= _slideLeft > 0f ? 1f + Host.Value("phantom_slide") : 1f;
                return _phaseLeft > 0f ? speed * 1.4f : speed;
            }
        }

        public override bool Pacified
        {
            get { return _phaseLeft > 0f; }
        }

        public override float Alpha
        {
            get { return _phaseLeft > 0f ? 0.4f : 1f; }
        }

        public override void Begin()
        {
            _blade = KitFx.Load("phantom_blade");
        }

        public override void End()
        {
            foreach (SpriteRenderer copy in _copies)
            {
                if (copy != null)
                {
                    Object.Destroy(copy.gameObject);
                }
            }

            _copies.Clear();
            _copyFaces.Clear(); // 臉是分身的子物件，已經一起刪除
        }

        public override void Passives(KitBonus bonus)
        {
            bonus.MoveSpeed += Host.Value("phantom_leg");
        }

        public override void Tick(float dt)
        {
            _slideLeft = Mathf.Max(0f, _slideLeft - dt);
            _hasteLeft = Mathf.Max(0f, _hasteLeft - dt);
            if (_hasteLeft <= 0f)
            {
                _haste = 0;
            }

            if (_phaseLeft > 0f)
            {
                _phaseLeft -= dt;
                if (_phaseLeft <= 0f || !Player.IsAlive)
                {
                    EndPhase();
                }
            }

            TickCopies(dt);
        }

        // ---------------- 遠攻與近戰 ----------------

        public override void Fire(Vector2 origin, Vector2 direction, float power)
        {
            Vector2 side = new Vector2(-direction.y, direction.x) * 0.17f;
            RunShot shot = RunStats.NewShot(2);
            Player.Spawn(origin + side, direction, power * BulletDamage, KitShot.Normal).Track(shot);
            Player.Spawn(origin - side, direction, power * BulletDamage, KitShot.Normal).Track(shot);
            if (_copyLeft <= 0f)
            {
                return;
            }

            Vector2 target = Position + Aim * Mathf.Max(3f, AimDistance);
            foreach (SpriteRenderer copy in _copies)
            {
                Vector2 from = copy.transform.position;
                Vector2 line = VectorUtil.SafeNormalize(target - from, direction);
                Player.Spawn(from + line * 0.5f, line, power * BulletDamage * 2f * CopyShare, KitShot.Normal, null, 0.8f);
            }
        }

        private float AimDistance
        {
            get { return InputHandler.Instance != null ? Vector2.Distance(InputHandler.Instance.AimWorld, Position) : 6f; }
        }

        public override void Swing(int step)
        {
            float damage = _melee.Damage[step] * Host.MeleePower;
            float angle = _melee.Angle;
            int count;
            if (Host.Has("phantom_return"))
            {
                ReturnBullets(step == 2 ? 360f : angle + 20f);
            }

            if (step < 2)
            {
                SwingFx(_melee.Swing, _melee.SwingRadius, Reach, Host.Flip);
                count = Slash(Reach, angle, damage);
            }
            else
            {
                SwingFx("phantom_melee_spin", 1.48f, Reach, Host.Flip);
                count = Slash(Reach, 360f, damage, 1.8f);
            }

            if (count > 0)
            {
                _haste = Mathf.Min(3, _haste + 1);
                _hasteLeft = 2f;
                Host.MeleeConnected();
            }
        }

        /// <summary>踢回去：踢到的敵方子彈往反方向飛，每發 12 傷害。</summary>
        private void ReturnBullets(float angle)
        {
            foreach (Projectile bullet in Host.BulletsIn(Position, Aim, Reach + 0.3f, angle).ToArray())
            {
                Vector2 from = bullet.transform.position;
                Vector2 back = -bullet.Direction;
                bullet.Despawn();
                Player.Spawn(from, back, Host.Value("phantom_return") * Host.Power, KitShot.Normal);
            }
        }

        // ---------------- 專屬技能：後門 ----------------

        public override bool Exclusive()
        {
            Vector2 move = Player.MoveInput;
            Vector2 direction = move.sqrMagnitude > 0.01f ? move.normalized : Aim;
            Vector2 from = Position;
            RaycastHit2D wall = Physics2D.CircleCast(from, 0.42f, direction, 5f, GameLayers.Mask(GameLayers.Environment));
            float distance = wall.collider != null ? Mathf.Max(0f, wall.distance - 0.05f) : 5f;
            KitFx.Play("phantom_backdoor", from, 0f, 0.55f, 0.45f);
            Player.Teleport(from + direction * distance);
            KitFx.Play("phantom_backdoor", Position, 0f, 0.55f, 0.45f);
            _clone = KitClone.Create(Player.BodyRenderer, Taunt(), from, 2.5f, Burst);
            return true;
        }

        /// <summary>分身還在時再按一次：和分身交換位置，只能換一次。</summary>
        public override bool Again()
        {
            if (_clone == null || !_clone.CanSwap || !Player.IsAlive)
            {
                return false;
            }

            Vector2 here = Position;
            Vector2 there = _clone.Position;
            _clone.Swap(here);
            Player.Teleport(there);
            KitFx.Play("phantom_backdoor", there, 0f, 0.55f, 0.45f);
            return true;
        }

        private void Burst(Vector2 center)
        {
            bool ghost = Perk(KitPerk.GhostPacket);
            Blast(center, ghost ? 3.5f : 2.5f, (ghost ? 80f : 40f) * Host.Power, 0f, 1f, Violet, false);
            AudioManager.PlaySfx(Sfx.PartBreak);
        }

        // ---------------- Q、E、R ----------------

        public override bool Cast(int slot, float value)
        {
            switch (slot)
            {
                case 0:
                    var chain = new BladeChain { Left = Host.Has("phantom_chain") ? 2 : 0, Damage = value * Host.Power };
                    for (int i = -1; i <= 1; i++)
                    {
                        Blade(Position + Aim * 0.5f, VectorUtil.Rotate(Aim, i * 28f), chain);
                    }

                    return true;
                case 1:
                    _phaseLeft = value;
                    Player.Phased = true;
                    KitFx.Play("phantom_backdoor", Position, 0f, 0.55f, 0.35f);
                    return true;
                default:
                    _copyLeft = 5f;
                    MakeCopies(Host.Has("phantom_copy2") ? 3 : 2);
                    return true;
            }
        }

        private void Blade(Vector2 from, Vector2 direction, BladeChain chain)
        {
            var shot = new KitShot { Homing = true, Chain = chain, Purge = Player.Modifiers.PurgeBullets };
            Player.Spawn(from, direction, chain.Damage, shot, _blade, 1f, 0, 0.75f, 2f);
        }

        /// <summary>飛刃往最近的敵人轉彎。</summary>
        public override void Fly(Projectile bullet, KitShot shot, float dt)
        {
            if (!shot.Homing)
            {
                return;
            }

            Vector2 from = bullet.transform.position;
            Vector2 target;
            if (Nearest(from, 9f, out target))
            {
                bullet.Turn(Vector3.RotateTowards(bullet.Direction, target - from, BladeTurn * Mathf.Deg2Rad * dt, 0f));
            }
        }

        private static bool Nearest(Vector2 from, float reach, out Vector2 position)
        {
            float best = reach * reach;
            position = Vector2.zero;
            bool found = false;
            foreach (EnemyBase enemy in EnemyBase.All)
            {
                float distance = enemy.IsAlive ? (enemy.Position - from).sqrMagnitude : float.MaxValue;
                if (distance < best)
                {
                    best = distance;
                    position = enemy.Position;
                    found = true;
                }
            }

            BossController boss = BossController.Current;
            if (boss != null && boss.IsAlive && boss.IsActivated && ((Vector2)boss.transform.position - from).sqrMagnitude < best)
            {
                position = boss.transform.position;
                found = true;
            }

            return found;
        }

        private void EndPhase()
        {
            _phaseLeft = 0f;
            Player.Phased = false;
            if (!Player.IsAlive || !Host.Has("phantom_phase2"))
            {
                return;
            }

            Blast(Position, 2.5f, 25f * Host.Power, 0f, 1.6f, Violet, false);
            if (PerfectDodge.Instance != null)
            {
                PerfectDodge.Instance.BeginCounter();
            }
        }

        /// <summary>分身比手勢挑釁的圖。</summary>
        private static Sprite Taunt()
        {
            HeroActs acts = HeroActs.Load(HeroRoster.Current, Cosmetics.CurrentSuit);
            return acts != null ? acts.Get(HeroAct.Win, 3, false) : null;
        }

        // ---------------- 複製貼上 ----------------

        private void MakeCopies(int count)
        {
            End();
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("PhantomCopy" + i);
                go.transform.position = Position;
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.color = new Color(0.78f, 0.61f, 1f, 0.55f);
                renderer.sortingOrder = 4;
                _copies.Add(renderer);
                var eyes = new GameObject("Face").AddComponent<SpriteRenderer>(); // 臉是另一層，分身也要有
                eyes.transform.SetParent(go.transform, false);
                eyes.color = renderer.color;
                eyes.sortingOrder = 5;
                _copyFaces.Add(eyes);
            }
        }

        private void TickCopies(float dt)
        {
            if (_copies.Count == 0)
            {
                return;
            }

            _copyLeft -= dt;
            if (_copyLeft <= 0f || !Player.IsAlive)
            {
                _copyLeft = 0f;
                End();
                return;
            }

            SpriteRenderer body = Player.BodyRenderer;
            var look = Player.GetComponent<PlayerVisual>();
            SpriteRenderer face = look != null ? look.FaceRenderer : null;
            for (int i = 0; i < _copies.Count; i++)
            {
                float angle = i == 0 ? 105f : i == 1 ? -105f : 180f;
                Vector2 goal = Position + VectorUtil.Rotate(Aim, angle) * 1.15f;
                Transform copy = _copies[i].transform;
                copy.position = Vector2.Lerp(copy.position, goal, 1f - Mathf.Exp(-12f * dt));
                copy.localScale = body.transform.lossyScale;
                _copies[i].sprite = body.sprite;
                _copies[i].flipX = body.flipX;
                _copyFaces[i].enabled = face != null && face.enabled;
                if (face != null)
                {
                    _copyFaces[i].sprite = face.sprite;
                    _copyFaces[i].flipX = face.flipX;
                    _copyFaces[i].transform.localPosition = face.transform.localPosition;
                    _copyFaces[i].transform.localRotation = face.transform.localRotation;
                }
            }
        }

        // ---------------- 被動 ----------------

        public override float Bonus(IDamageable target, HitKind kind)
        {
            float chance = Host.Value("phantom_scan");
            if (chance <= 0f || Random.value >= chance)
            {
                return 1f;
            }

            if (Host.Has("phantom_decrypt"))
            {
                Host.Skills.Recover(0.2f);
            }

            return 2f;
        }

        public override void Killed(IDamageable target, HitKind kind, KitShot shot)
        {
            if (shot == null || shot.Chain == null || shot.Chain.Left <= 0)
            {
                return;
            }

            shot.Chain.Left--;
            Blade(KitHits.PositionOf(target), VectorUtil.Rotate(Aim, Random.Range(-60f, 60f)), shot.Chain);
        }

        public override void Dodged()
        {
            if (Host.Has("phantom_slide"))
            {
                _slideLeft = Player.Stats.dodgeDuration + 1f;
            }
        }

        public override void PerfectDodged()
        {
            if (Host.Has("phantom_streak"))
            {
                Player.ResetDodge();
            }
        }
    }
}
