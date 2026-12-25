using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 角色專屬戰鬥的主控（FR-12），PlayerController 在 HeroKits.Active 時加到玩家身上。
    /// 負責右鍵近戰、F 專屬技能與冷卻、傷害結算、武器顯示；各角色的內容在 HeroKit 的子類別。
    /// Q、E、R 的按鍵與冷卻仍由 PlayerSkillController 處理，施放時轉給這裡。
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    [DefaultExecutionOrder(-10)] // 比 PlayerController 早，同一幀就知道能不能開槍
    internal sealed class PlayerKit : MonoBehaviour, IShotRules
    {
        private const float SideShotAngle = 11f;

        private readonly Dictionary<string, int> _levels = new Dictionary<string, int>();
        private readonly List<IDamageable> _hits = new List<IDamageable>();
        private readonly List<Projectile> _bullets = new List<Projectile>();
        private readonly SkillCooldown _cooldown = new SkillCooldown();
        private HeroKit _hero;
        private KitMelee _melee;
        private KitHud _hud;
        private PlayerSkillController _skills;
        private SpriteRenderer _weapon;
        private bool _recharging;
        private bool _flip;
        private Color _glow = Color.white;
        private float _glowLeft;
        private HeroAct _act;
        private float _actTime;
        private float _actLength;

        public PlayerController Player { get; private set; }

        public Hero Hero { get; private set; }

        public KitInfo Info { get; private set; }

        /// <summary>這一場用近戰擊敗的怪物數。</summary>
        public int MeleeKills { get; private set; }

        /// <summary>這一場用了幾次專屬技能。</summary>
        public int ExclusiveUses { get; private set; }

        /// <summary>專屬技能目前可以用幾次。</summary>
        public int Ready { get; private set; }

        public KitMelee Melee
        {
            get { return _melee; }
        }

        /// <summary>自動測試檢查角色內容用。</summary>
        public HeroKit Kit
        {
            get { return _hero; }
        }

        public PlayerSkillController Skills
        {
            get
            {
                if (_skills == null)
                {
                    _skills = GetComponent<PlayerSkillController>();
                }

                return _skills;
            }
        }

        private void Awake()
        {
            Player = GetComponent<PlayerController>();
            Hero = HeroRoster.Current;
            Info = HeroKits.InfoOf(Hero);
            _hero = HeroKit.Create(this, Hero);
            _melee = new KitMelee(this);
            Ready = 1;
        }

        private void OnEnable()
        {
            Player.DodgeStarted += HandleDodge;
            CombatSystem.PlayerDamaged += HandleDamaged;
            PerfectDodge.Rewarded += HandlePerfectDodge;
        }

        private void OnDisable()
        {
            Player.DodgeStarted -= HandleDodge;
            CombatSystem.PlayerDamaged -= HandleDamaged;
            PerfectDodge.Rewarded -= HandlePerfectDodge;
            Lure.Clear();
        }

        private void Start()
        {
            _weapon = CreateWeapon();
            _hud = KitHud.Create(this);
            _hero.Begin();
            Debug.Log("[Kit] " + Hero.Name + "：" + Info.GunName + "、" + Info.MeleeName + "、" + Info.SkillName);
        }

        private void OnDestroy()
        {
            _hero.End();
        }

        private void HandleDodge()
        {
            _melee.Cancel();
            _actLength = 0f;
            _hero.Dodged();
        }

        private void HandleDamaged(int amount)
        {
            _actLength = 0f;
            _hero.Damaged(amount);
        }

        private void HandlePerfectDodge()
        {
            _hero.PerfectDodged();
        }

        // ---------------- 每幀 ----------------

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            TickCooldown(dt);
            _hero.Tick(dt);
            TickGlow(dt);
            _actTime += dt;
            if (_hud != null)
            {
                _hud.Tick(dt);
            }

            InputHandler input = InputHandler.Instance;
            bool free = input != null && Player.IsAlive && Player.CurrentState != Player.Dodging &&
                        Player.CurrentState != Player.Hurting && Player.CurrentState != Player.Dead && !Player.Dashing;
            if (!free || _hero.Pacified)
            {
                _melee.Cancel();
            }
            else
            {
                _melee.Tick(dt, input.MeleeHeld, _hero.Charges);
            }

            if (input != null && Player.IsAlive && input.ExclusivePressed)
            {
                TryExclusive();
            }
        }

        private void TickCooldown(float dt)
        {
            int limit = (Player.Modifiers.KitPerks & KitPerk.DoubleOverride) != 0 ? 2 : 1;
            if (Ready >= limit)
            {
                Ready = limit;
                _recharging = false;
                _cooldown.Reset();
                return;
            }

            if (!_recharging)
            {
                _recharging = true;
                _cooldown.Start(ExclusiveCooldown);
            }

            _cooldown.Tick(dt);
            if (_cooldown.Ready)
            {
                _recharging = false;
                Ready++;
            }
        }

        // ---------------- 專屬技能 ----------------

        /// <summary>專屬技能的總冷卻秒數，含強化。</summary>
        public float ExclusiveCooldown
        {
            get { return Info.Cooldown * Player.Modifiers.ExclusiveCooldown; }
        }

        /// <summary>距離下一次可以用還有幾秒；還有次數時為 0。</summary>
        public float ExclusiveLeft
        {
            get { return Ready > 0 ? 0f : _recharging ? _cooldown.Remaining : ExclusiveCooldown; }
        }

        public bool TryExclusive()
        {
            if (_hero.Again())
            {
                AudioManager.PlayHero(Info.SkillSound, Sfx.Shield);
                return true;
            }

            if (SkillLock.IsLocked(3))
            {
                NoticeUI.Show(SkillLock.KeyName(3) + " 被加密，打掉金鑰才能解鎖", 1f);
                return false;
            }

            if (Ready <= 0 || !Player.IsAlive || _hero.Pacified)
            {
                return false;
            }

            _melee.Cancel();
            if (!_hero.Exclusive())
            {
                return false;
            }

            Ready--;
            ExclusiveUses++;
            if (!_hero.HoldsWeapon)
            {
                Perform(HeroAct.SkillF, 0.48f); // 開門的動作跟著衝刺，不用計時
            }

            AudioManager.PlayHero(Info.SkillSound, Sfx.Shield);
            Debug.Log("[Kit] 專屬技能「" + Info.SkillName + "」");
            return true;
        }

        /// <summary>專屬技能的剩餘冷卻減少總冷卻的 ratio 倍（鎖定期間擊敗目標）。</summary>
        public void RefundExclusive(float ratio)
        {
            RecoverExclusive(ExclusiveCooldown * ratio);
        }

        private void RecoverExclusive(float seconds)
        {
            if (Ready <= 0 && !_recharging)
            {
                _recharging = true; // 同一幀剛用掉，冷卻還沒開始
                _cooldown.Start(ExclusiveCooldown);
            }

            _cooldown.Reduce(seconds);
        }

        /// <summary>所有技能的冷卻都減少，包含專屬技能。</summary>
        public void RecoverAll(float seconds)
        {
            RecoverExclusive(seconds);
            if (Skills != null)
            {
                Skills.Recover(seconds);
            }
        }

        // ---------------- Q、E、R 與被動 ----------------

        /// <summary>PlayerSkillController 確認解鎖與冷卻後呼叫。</summary>
        public bool Cast(SkillNodeData skill)
        {
            if (_hero.Pacified)
            {
                return false;
            }

            _melee.Cancel();
            if (!_hero.Cast(skill.slot, Value(skill.id)))
            {
                return false;
            }

            Perform(skill.slot == 0 ? HeroAct.SkillQ : skill.slot == 1 ? HeroAct.SkillE : HeroAct.SkillR, skill.slot == 2 ? 0.7f : 0.48f);
            AudioManager.PlayHero(skill.id, skill.slot == 0 ? Sfx.Shockwave : skill.slot == 1 ? Sfx.Shield : Sfx.Overload);
            return true;
        }

        public bool Has(string id)
        {
            return _levels.ContainsKey(id);
        }

        /// <summary>技能目前等級的數值；沒解鎖時為 0。</summary>
        public float Value(string id)
        {
            int level;
            return _levels.TryGetValue(id, out level) ? HeroSkills.Value(HeroSkills.Node(id), level) : 0f;
        }

        /// <summary>關卡開始與技能改變時：記下解鎖的技能，套用被動加成。</summary>
        public void ApplyPassives()
        {
            _levels.Clear();
            foreach (SkillNodeData node in HeroSkills.NodesOf(Hero))
            {
                if (Skills != null && Skills.IsUsable(node))
                {
                    _levels[node.id] = Skills.LevelOf(node);
                }
            }

            var bonus = new KitBonus();
            _hero.Passives(bonus);
            Player.SetMaxHpBonus(bonus.MaxHp);
            Player.DamageMultiplier = bonus.Damage;
            Player.PickupRangeMultiplier = bonus.Pickup;
            Player.MoveSpeedMultiplier = bonus.MoveSpeed;
            Player.FireRateMultiplier = 1f;
        }

        // ---------------- 給 PlayerController 與外觀用 ----------------

        public bool BlocksFire
        {
            get { return _melee.Busy || _hero.Pacified; }
        }

        public float MoveSpeed
        {
            get { return (_melee.Busy ? KitRules.MeleeMove : 1f) * _hero.MoveSpeed; }
        }

        public float FireRate
        {
            get { return _hero.FireRate; }
        }

        /// <summary>正在揮近戰武器，或專屬技能把武器拿在手上。</summary>
        public bool ShowsMelee
        {
            get { return _melee.Swinging || _melee.Charge > 0.15f || _hero.HoldsWeapon; }
        }

        public float Alpha
        {
            get { return _hero.Alpha; }
        }

        /// <summary>抓時機：精準閃避的判定多幾秒。</summary>
        public float DodgeWindow
        {
            get { return Value("phantom_timing"); }
        }

        /// <summary>這一次射擊的聲音；同步彈與瞄準彈在 HeroKit.Fire 裡換掉。</summary>
        public string ShotSound { get; set; }

        public void Fire(Vector2 origin, Vector2 direction)
        {
            RunModifiers modifiers = Player.Modifiers;
            float power = Power * modifiers.BulletDamage;
            ShotSound = Hero.Id + "_shot";
            if (_actTime > 0.25f)
            {
                _actLength = 0f; // 施法動作做到一半就開槍：讓出來給舉槍的動作
            }

            _hero.Fire(origin, direction, power);
            StrongShot = Hero.Id == "breaker" || ShotSound != Hero.Id + "_shot";
            AudioManager.PlayHero(ShotSound, Sfx.Shoot);
            float side = power * _hero.BulletDamage * modifiers.SideDamage;
            for (int i = 1; i <= modifiers.SideShots; i++)
            {
                Player.Spawn(origin, VectorUtil.Rotate(direction, SideShotAngle * i), side, KitShot.Normal);
                Player.Spawn(origin, VectorUtil.Rotate(direction, -SideShotAngle * i), side, KitShot.Normal);
            }
        }

        public int ScaleTaken(int amount)
        {
            float taken = _hero.Taken;
            return amount <= 0 || Mathf.Approximately(taken, 1f) ? amount : Mathf.Max(1, Mathf.RoundToInt(amount * taken));
        }

        /// <summary>扣血前最後一次修改：應急電源。</summary>
        public int LimitFatal(int amount, int hp)
        {
            return amount >= hp && _hero.PreventDeath() ? KitRules.KeepAlive(amount, hp) : amount;
        }

        // ---------------- 傷害 ----------------

        /// <summary>技能樹與強化的傷害倍率，所有攻擊共用。</summary>
        public float Power
        {
            get { return Player.DamageMultiplier * Player.Modifiers.TotalDamage; }
        }

        public List<IDamageable> Circle(Vector2 center, float radius)
        {
            KitHits.Circle(center, radius, _hits);
            return _hits;
        }

        public List<IDamageable> Arc(Vector2 center, Vector2 direction, float radius, float angle)
        {
            KitHits.Arc(center, direction, radius, angle, _hits);
            return _hits;
        }

        /// <summary>傷害一個目標；amount 已經包含 Power，這裡再乘上角色的條件加成。</summary>
        public int Strike(IDamageable target, float amount, HitKind kind)
        {
            int damage = Mathf.Max(1, Mathf.RoundToInt(amount * _hero.Bonus(target, kind)));
            int dealt = CombatSystem.ApplyDamage(target, damage);
            Finish(target, dealt, kind, null);
            return dealt;
        }

        /// <summary>依序傷害 targets；shove 大於 0 時把小怪從 from 推開。</summary>
        public void StrikeAll(List<IDamageable> targets, float amount, HitKind kind, Vector2 from, float shove)
        {
            foreach (IDamageable target in targets.ToArray())
            {
                if (shove > 0f)
                {
                    Shove(target, from, shove);
                }

                Strike(target, amount, kind);
            }
        }

        public void Shove(IDamageable target, Vector2 from, float distance)
        {
            EnemyStatus status = target is EnemyBase ? EnemyStatus.For(target) : null;
            if (status != null)
            {
                status.Shove(KitHits.PositionOf(target) - from, distance);
            }
        }

        private void Finish(IDamageable target, int dealt, HitKind kind, KitShot shot)
        {
            _hero.Hit(target, dealt, kind, shot);
            if (dealt <= 0 || ProgressTracker.KilledId(target).Length == 0)
            {
                return;
            }

            if (kind == HitKind.Melee)
            {
                MeleeKills++;
                KitRecords.AddMeleeKill();
            }

            _hero.Killed(target, kind, shot);
        }

        // ---------------- 子彈 ----------------

        public void Fly(Projectile bullet, KitShot shot, float deltaTime)
        {
            if (shot.Purge)
            {
                BulletQuery.Purge(bullet.transform.position, 0.8f);
            }

            _hero.Fly(bullet, shot, deltaTime);
        }

        public int Damage(IDamageable target, int amount, KitShot shot)
        {
            float gain = shot.GainPerPass > 0f ? KitRules.PassBonus(shot.Passed, shot.GainPerPass) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(amount * gain * _hero.Bonus(target, HitKind.Bullet)));
        }

        public void AfterHit(IDamageable target, int dealt, KitShot shot)
        {
            Finish(target, dealt, HitKind.Bullet, shot);
        }

        public bool PassThrough(IDamageable target, KitShot shot)
        {
            if (!shot.Piercing || !(target is EnemyBase) && !(target is ShieldBlocker))
            {
                return false;
            }

            shot.Passed += target is EnemyBase ? 1 : 0;
            return true;
        }

        /// <summary>角色專用的子彈圖；買了子彈外觀時以外觀為準，回傳 null。</summary>
        public Sprite SpecialBullet(string file)
        {
            return Cosmetics.CurrentBullet.Price > 0 ? null : HeroSkin.Load(Hero, file);
        }

        /// <summary>扇形範圍內的敵方子彈。</summary>
        public List<Projectile> BulletsIn(Vector2 center, Vector2 direction, float radius, float angle)
        {
            BulletQuery.Collect(_bullets);
            _bullets.RemoveAll(bullet => !KitRules.InArc((Vector2)bullet.transform.position - center, direction, radius, angle));
            return _bullets;
        }

        // ---------------- 近戰 ----------------

        public int MeleeSteps
        {
            get { return _hero.Melee.Damage.Length; }
        }

        /// <summary>這一下要幾秒，含加速。</summary>
        public float MeleeSeconds
        {
            get { return _hero.Melee.Interval / Mathf.Max(0.1f, _hero.MeleeSpeed * Player.Modifiers.MeleeSpeed); }
        }

        /// <summary>近戰的傷害倍率：共用加成、強化、技能。</summary>
        public float MeleePower
        {
            get { return Power * Player.Modifiers.MeleeDamage * _hero.MeleeDamage; }
        }

        public void SwingStarted(int step)
        {
            _flip = !_flip;
            Swings++;
            _actLength = 0f;
            bool finish = step == KitMelee.Heavy || MeleeSteps > 1 && step == MeleeSteps - 1;
            AudioManager.PlayHero(Hero.Id + (finish ? "_melee_finish" : "_melee"), Sfx.Dodge);
        }

        public void SwingHits(int step)
        {
            _hero.Swing(step);
        }

        /// <summary>這一下打中東西：專屬技能冷卻 −0.3 秒。</summary>
        public void MeleeConnected()
        {
            RecoverExclusive(KitRules.HitRecover);
        }

        /// <summary>這一下由左往右還是由右往左。</summary>
        public bool Flip
        {
            get { return _flip; }
        }

        // ---------------- 動作圖（PlayerVisual 讀取） ----------------

        /// <summary>武器已經畫在動作圖裡，不用再顯示武器圖層。</summary>
        public bool WeaponInPose { get; set; }

        /// <summary>這一場揮了幾下，獵手用來輪流換刀法。</summary>
        public int Swings { get; private set; }

        /// <summary>剛才那一槍是同步彈、瞄準彈或散彈：後座力的動作較大。</summary>
        public bool StrongShot { get; private set; }

        /// <summary>專屬技能進行中，武器要拿在手上。</summary>
        public bool HoldsWeapon
        {
            get { return _hero.HoldsWeapon; }
        }

        public bool CanCharge
        {
            get { return _hero.Charges; }
        }

        private void Perform(HeroAct act, float seconds)
        {
            _act = act;
            _actTime = 0f;
            _actLength = seconds;
        }

        /// <summary>正在做施法動作時回傳 true，progress 是 0–1。</summary>
        public bool Performing(out HeroAct act, out float progress)
        {
            act = _act;
            progress = _actLength > 0f ? _actTime / _actLength : 1f;
            return progress < 1f;
        }

        private SpriteRenderer CreateWeapon()
        {
            var go = new GameObject("MeleeWeapon");
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = HeroSkin.Load(Hero, "melee");
            renderer.enabled = false;
            return renderer;
        }

        private void LateUpdate()
        {
            if (_weapon == null)
            {
                return;
            }

            bool show = !WeaponInPose && ShowsMelee && Player.IsAlive && _weapon.sprite != null;
            _weapon.enabled = show;
            if (!show)
            {
                return;
            }

            MeleeSpec spec = _hero.Melee;
            Vector2 aim = Player.AimDirection;
            float t = 1f - Mathf.Pow(1f - _melee.Progress, 3f); // 先快後慢
            float sweep = 0f;
            float distance = 0.62f;
            if (_melee.Swinging && spec.Thrust)
            {
                distance = Mathf.Lerp(0.35f, 0.95f, Mathf.Sin(t * Mathf.PI));
            }
            else if (_melee.Swinging)
            {
                sweep = Mathf.Lerp(-0.5f, 0.5f, t) * Mathf.Min(200f, spec.Angle * 1.2f) * (_flip ? -1f : 1f);
            }
            else if (_melee.Charge > 0f)
            {
                sweep = -100f * _melee.Charge * (_flip ? -1f : 1f); // 蓄力時往後拉
            }

            Vector2 direction = VectorUtil.Rotate(aim, sweep);
            Transform weapon = _weapon.transform;
            weapon.position = transform.position + (Vector3)(direction * (distance * spec.WeaponScale));
            weapon.rotation = Quaternion.Euler(0f, 0f, VectorUtil.Angle(direction));
            weapon.localScale = new Vector3(spec.WeaponScale, spec.WeaponScale, 1f);
            _weapon.flipY = aim.x < 0f;
            _weapon.sortingOrder = aim.y > 0.35f ? 7 : 14;
        }

        // ---------------- 發光 ----------------

        /// <summary>身體閃爍 color，持續 seconds 秒（過載、搶修模式）。</summary>
        public void Glow(Color color, float seconds)
        {
            _glow = color;
            _glowLeft = seconds;
        }

        private void TickGlow(float dt)
        {
            SpriteRenderer body = Player.BodyRenderer;
            if (_glowLeft <= 0f || body == null)
            {
                return;
            }

            _glowLeft -= dt;
            if (!Player.IsAlive)
            {
                _glowLeft = 0f; // 倒下的顏色由 PlayerController 處理
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 20f);
            body.color = _glowLeft > 0f ? Color.Lerp(Color.white, _glow, 0.3f + 0.3f * pulse) : Color.white;
        }
    }
}
