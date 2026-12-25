using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 玩家（FR-2、SDD §3.1–3.2）。狀態機：Idle、Move、Attack、Dodge、Hurt、Die，同時只有一個狀態。
    /// - Attack 可以邊移動邊射擊，速度與不射擊時相同（TC-MOV-03）。
    /// - Dodge：無敵 0.3 秒、冷卻 1.0 秒；Exit 一律恢復受擊判定（TC-DOD-01–03）。
    /// - 受擊：先由 IDamageAbsorber（護盾）吸收，剩餘扣 HP；即使全被吸收也進入 0.5 秒受擊無敵並閃爍
    ///   （規格補充 D、TC-HIT-01、03）。HP 不會低於 0（TC-FSM-02）。
    /// - 子彈從槍口射向準星位置，彈道一定通過準星（TC-AIM-01）。
    /// - Kit：角色專屬戰鬥（FR-12）啟用時，射擊、近戰與專屬技能由 PlayerKit 處理；沒有時和原本完全相同。
    /// - Modifiers：只在這一場有效的加成（三選一強化、精準閃避，FR-10）；沒有時全部是 1 或 0，數值不變。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerStats stats;
        [SerializeField] private Projectile bulletPrefab;
        [Tooltip("槍口位置；建議放在 AimPivot 底下，離中心約 0.6。")]
        [SerializeField] private Transform muzzle;
        [Tooltip("會轉向準星的節點（槍的圖），可留空。")]
        [SerializeField] private Transform aimPivot;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField, Min(0)] private int bulletPrewarm = 50;
        [SerializeField, Min(0.02f)] private float blinkInterval = 0.08f;
        [Tooltip("開發版在 Console 記錄受傷、閃避無效等訊息（TC-DOD-01、02、HIT-01 驗收用）。")]
        [SerializeField] private bool logCombat = true;

        private const float SideShotAngle = 11f;
        private const float PelletAngle = 5f;

        private readonly StateMachine _fsm = new StateMachine();
        private readonly RunModifiers _modifiers = new RunModifiers();
        private Rigidbody2D _body;
        private IDamageAbsorber[] _absorbers = new IDamageAbsorber[0];
        private ObjectPool<Projectile> _bulletPool;
        private Action<Projectile> _releaseBullet;
        private Color _bodyColor = Color.white;
        private Sprite _bulletSprite;

        private Vector2 _desiredVelocity;
        private Vector2 _aimDirection = Vector2.right;
        private float _fireCooldown;
        private float _dodgeCooldownLeft;
        private float _hitInvincibleLeft;
        private float _blinkTimer;
        private bool _dead;
        private Vector2 _dashVelocity;
        private float _dashLeft;

        // 狀態（PlayerStates.cs）
        internal IState Idle;
        internal IState Moving;
        internal IState Attacking;
        internal IState Dodging;
        internal IState Hurting;
        internal IState Dead;

        public static PlayerController Instance { get; private set; }

        /// <summary>(目前 HP, 最大 HP)。</summary>
        public event Action<int, int> OnHpChanged;

        public event Action OnDied;

        /// <summary>開始閃避（精準閃避的判定用）。</summary>
        public event Action DodgeStarted;

        /// <summary>閃避的無敵時間擋下一次攻擊，參數為原本的傷害。</summary>
        public event Action<int> HitDodged;

        /// <summary>只在這一場有效的加成（FR-10）。</summary>
        public RunModifiers Modifiers
        {
            get { return _modifiers; }
        }

        /// <summary>角色專屬戰鬥；沒有啟用時為 null。</summary>
        internal PlayerKit Kit { get; private set; }

        /// <summary>身體的 SpriteRenderer（技能特效改色用）。</summary>
        public SpriteRenderer BodyRenderer
        {
            get { return bodyRenderer; }
        }

        public PlayerStats Stats
        {
            get { return stats; }
        }

        public int Hp { get; private set; }

        /// <summary>被動技能加的最大 HP（T18，HP+20）。</summary>
        public int MaxHpBonus { get; private set; }

        public int MaxHp
        {
            get { return stats.maxHp + MaxHpBonus; }
        }

        /// <summary>攻擊倍率（T18 被動攻擊 +20% 設為 1.2）。</summary>
        public float DamageMultiplier { get; set; } = 1f;

        /// <summary>射速倍率（T18 過載設為 1.5）。</summary>
        public float FireRateMultiplier { get; set; } = 1f;

        /// <summary>核心吸附範圍倍率（T18 磁吸模組設為 2）。</summary>
        public float PickupRangeMultiplier { get; set; } = 1f;

        /// <summary>移動速度倍率（技能「輕量化」）。</summary>
        public float MoveSpeedMultiplier { get; set; } = 1f;

        /// <summary>負面狀態的移動倍率（PlayerDebuffs）：0 = 定身、負值 = 反向操作、小於 1 = 減速。不影響閃避。</summary>
        public float DebuffMoveMultiplier { get; set; } = 1f;

        public bool IsAlive
        {
            get { return !_dead && Hp > 0; }
        }

        public bool IsDodgeInvincible { get; private set; }

        public bool IsHitInvincible
        {
            get { return _hitInvincibleLeft > 0f; }
        }

        /// <summary>完全不受傷：打倒 Boss 之後由 LevelManager 開啟。</summary>
        public bool Invulnerable { get; set; }

        /// <summary>幻影的「相位閃」期間：不會受傷。</summary>
        public bool Phased { get; set; }

        public bool IsInvincible
        {
            get { return IsDodgeInvincible || IsHitInvincible || Invulnerable || Phased; }
        }

        public bool DodgeReady
        {
            get { return _dodgeCooldownLeft <= 0f; }
        }

        /// <summary>閃避冷卻的總秒數（含強化）。</summary>
        public float DodgeCooldown
        {
            get { return stats.dodgeCooldown * _modifiers.DodgeCooldown; }
        }

        public Vector2 AimDirection
        {
            get { return _aimDirection; }
        }

        public IState CurrentState
        {
            get { return _fsm.Current; }
        }

        /// <summary>目前狀態名稱（Idle、Move、Attack、Dodge、Hurt、Die）。</summary>
        public string StateName
        {
            get { return _fsm.Current == null ? "-" : _fsm.Current.ToString(); }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("場景中有多個 PlayerController，以最後一個為準。");
            }

            Instance = this;

            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;

            if (stats == null)
            {
                stats = ScriptableObject.CreateInstance<PlayerStats>();
                Debug.LogWarning("PlayerController 沒有指定 PlayerStats，使用預設值。");
            }

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (bodyRenderer != null)
            {
                _bodyColor = bodyRenderer.color;
            }

            stats = HeroRoster.Equip(stats, _modifiers); // 特務時就是原本的 stats
            _bulletSprite = Cosmetics.BulletSprite(Cosmetics.CurrentBullet);
            RefreshAbsorbers();
            Hp = MaxHp;

            Idle = new PlayerIdleState(this);
            Moving = new PlayerMoveState(this);
            Attacking = new PlayerAttackState(this);
            Dodging = new PlayerDodgeState(this);
            Hurting = new PlayerHurtState(this);
            Dead = new PlayerDieState(this);

            _releaseBullet = ReleaseBullet;
            if (bulletPrefab != null)
            {
                var root = new GameObject("PlayerBullets").transform;
                _bulletPool = new ObjectPool<Projectile>(bulletPrefab, bulletPrewarm, root);
            }
            else
            {
                Debug.LogWarning("PlayerController 沒有指定子彈 Prefab，無法射擊。");
            }

            if (HeroKits.Active)
            {
                if (_bulletSprite == null)
                {
                    _bulletSprite = HeroSkin.Load(HeroRoster.Current, "bullet"); // 沒有買子彈外觀時，每名角色一種
                }

                Kit = gameObject.AddComponent<PlayerKit>();
            }
        }

        private void Start()
        {
            _fsm.ChangeState(Idle);
            RaiseHpChanged();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return; // 暫停中
            }

            UpdateTimers(dt);
            UpdateAim();
            _fsm.Tick(dt);
        }

        private void FixedUpdate()
        {
            if (_dashLeft > 0f && !_dead)
            {
                _dashLeft -= Time.fixedDeltaTime;
                Rb2DCompat.SetVelocity(_body, _dashVelocity);
                return;
            }

            Rb2DCompat.SetVelocity(_body, _dead ? Vector2.zero : _desiredVelocity);
        }

        // ---------------- 對外 ----------------

        public int TakeDamage(int amount)
        {
            if (amount <= 0 || !IsAlive)
            {
                return 0;
            }

            amount = _modifiers.ScaleTaken(RunRules.ScaleDamage(ThreatLevel.ScaleDamage(amount)));
            if (IsInvincible)
            {
                ReportDodged(amount);
                return 0;
            }

            if (Kit != null)
            {
                amount = Kit.ScaleTaken(amount);
            }

            int remaining = amount;
            for (int i = 0; i < _absorbers.Length && remaining > 0; i++)
            {
                IDamageAbsorber absorber = _absorbers[i];
                var behaviour = absorber as Behaviour;
                if (behaviour == null || !behaviour.isActiveAndEnabled)
                {
                    continue;
                }

                remaining = Mathf.Max(0, absorber.Absorb(remaining));
            }

            // 規格補充 D：即使全被護盾吸收，也進入受擊無敵
            StartHitInvincibility();
            if (Kit != null && remaining > 0)
            {
                remaining = Kit.LimitFatal(remaining, Hp);
            }

            if (remaining <= 0)
            {
                LogCombat("護盾吸收 " + amount + " 傷害，進入受擊無敵");
                return 0;
            }

            int dealt = Mathf.Min(remaining, Hp);
            Hp -= dealt;
            RaiseHpChanged();
            LogCombat("受到 " + dealt + " 傷害，HP " + Hp + "/" + MaxHp);

            if (Hp <= 0)
            {
                Hp = 0;
                ChangeState(Dead);
            }
            else
            {
                ChangeState(Hurting);
            }

            return dealt;
        }

        /// <summary>有攻擊打到身上，但被閃避的無敵時間擋下。</summary>
        public void ReportDodged(int amount)
        {
            if (!IsDodgeInvincible)
            {
                return;
            }

            LogCombat("閃避無敵中，忽略 " + amount + " 傷害");
            if (HitDodged != null)
            {
                HitDodged(amount);
            }
        }

        /// <summary>重新抓身上的 IDamageAbsorber（執行中加上護盾元件後呼叫）。</summary>
        public void RefreshAbsorbers()
        {
            _absorbers = GetComponents<IDamageAbsorber>();
        }

        /// <summary>設定被動技能的最大 HP 加成；增加的部分同時補進目前 HP。</summary>
        public void SetMaxHpBonus(int bonus)
        {
            int oldMax = MaxHp;
            MaxHpBonus = Mathf.Max(0, bonus);
            if (IsAlive && MaxHp > oldMax)
            {
                Hp += MaxHp - oldMax;
            }

            Hp = Mathf.Min(Hp, MaxHp);
            RaiseHpChanged();
        }

        /// <summary>瞬間移動（除錯從指定 Sector 開始、重生點用），同時更新剛體位置。</summary>
        public void Teleport(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _body.position = position;
            _dashLeft = 0f;
            _desiredVelocity = Vector2.zero;
            Rb2DCompat.SetVelocity(_body, Vector2.zero);
        }

        public void Heal(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return;
            }

            Hp = Mathf.Min(MaxHp, Hp + amount);
            RaiseHpChanged();
        }

        // ---------------- 給角色專屬戰鬥用 ----------------

        /// <summary>被技能帶著衝刺（開門、迴旋刀），期間不受移動輸入影響；閃避可以中斷。</summary>
        internal bool Dashing
        {
            get { return _dashLeft > 0f; }
        }

        internal Vector2 DashDirection
        {
            get { return _dashVelocity.sqrMagnitude > 0.0001f ? _dashVelocity.normalized : _aimDirection; }
        }

        internal void Dash(Vector2 velocity, float seconds)
        {
            _dashVelocity = velocity;
            _dashLeft = seconds;
        }

        /// <summary>閃避立刻可以再用（連續破解）。</summary>
        internal void ResetDodge()
        {
            _dodgeCooldownLeft = 0f;
        }

        /// <summary>接下來 seconds 秒不會受傷，身體閃爍（應急電源）。</summary>
        internal void GrantInvincibility(float seconds)
        {
            _hitInvincibleLeft = Mathf.Max(_hitInvincibleLeft, seconds);
        }

        /// <summary>體重倍率：越重越不會被怪物推動（重量級）。</summary>
        internal void SetWeight(float mass)
        {
            _body.mass = mass;
        }

        /// <summary>發射一顆角色的子彈；大小與穿透會再加上這一場的強化。</summary>
        /// <param name="sprite">null 表示一般的子彈圖。</param>
        /// <param name="speed">速度倍率。</param>
        /// <param name="life">飛行時間倍率。</param>
        internal Projectile Spawn(Vector2 origin, Vector2 direction, float power, KitShot shot, Sprite sprite = null, float size = 1f,
            int pierce = 0, float speed = 1f, float life = 1f)
        {
            Projectile bullet = _bulletPool.Get();
            bullet.Launch(origin, direction, stats.bulletSpeed * speed, Mathf.Max(1, Mathf.RoundToInt(power)), stats.bulletLifetime * life,
                transform, _releaseBullet);
            bullet.Enhance(_modifiers.BulletSize * size, _modifiers.Pierce + pierce);
            bullet.Dress(sprite != null ? sprite : _bulletSprite);
            bullet.Assign(Kit, shot);
            return bullet;
        }

        // ---------------- 給狀態類別用 ----------------

        internal Vector2 MoveInput
        {
            get { return InputHandler.Instance != null ? InputHandler.Instance.Move : Vector2.zero; }
        }

        internal bool FireHeld
        {
            get { return InputHandler.Instance != null && InputHandler.Instance.FireHeld; }
        }

        /// <summary>這一幀按了閃避且冷卻完成。冷卻中按下視為無效（TC-DOD-02）。</summary>
        internal bool DodgeRequested
        {
            get
            {
                if (InputHandler.Instance == null || !InputHandler.Instance.DodgePressed)
                {
                    return false;
                }

                if (!DodgeReady)
                {
                    LogCombat(string.Format("閃避冷卻中（剩 {0:F2} 秒），這次無效", _dodgeCooldownLeft));
                    return false;
                }

                return true;
            }
        }

        internal void ChangeState(IState next)
        {
            if (next != null && _fsm.Current != next)
            {
                _fsm.ChangeState(next);
            }
        }

        internal IState LocomotionState()
        {
            if (FireHeld && (Kit == null || !Kit.BlocksFire))
            {
                return Attacking;
            }

            return MoveInput.sqrMagnitude > 0.0001f ? Moving : Idle;
        }

        /// <summary>Idle／Move／Attack 共用：可閃避、依輸入切換、移動、按住左鍵就射擊。</summary>
        internal void TickLocomotion(IState current)
        {
            if (DodgeRequested)
            {
                ChangeState(Dodging);
                return;
            }

            IState next = LocomotionState();
            if (next != current)
            {
                ChangeState(next);
            }

            _desiredVelocity = MoveInput * (stats.moveSpeed * MoveSpeedMultiplier * DebuffMoveMultiplier * _modifiers.MoveSpeed *
                                              (Kit != null ? Kit.MoveSpeed : 1f));
            if (next == Attacking)
            {
                FireTick();
            }
        }

        internal void SetVelocity(Vector2 velocity)
        {
            _desiredVelocity = velocity;
        }

        internal void BeginDodge()
        {
            IsDodgeInvincible = true;
            _dodgeCooldownLeft = DodgeCooldown;
            _dashLeft = 0f;
            LogCombat("閃避開始（無敵 " + stats.dodgeDuration + " 秒，冷卻 " + DodgeCooldown + " 秒）");
            if (DodgeStarted != null)
            {
                DodgeStarted();
            }
        }

        internal void EndDodge()
        {
            if (IsDodgeInvincible)
            {
                LogCombat("閃避結束，恢復受擊判定");
            }

            IsDodgeInvincible = false;
        }

        internal void HandleDeath()
        {
            _dead = true;
            IsDodgeInvincible = false;
            _hitInvincibleLeft = 0f;
            _desiredVelocity = Vector2.zero;
            Rb2DCompat.SetVelocity(_body, Vector2.zero);
            _body.simulated = false; // 不再被打到、不再推擠

            if (bodyRenderer != null)
            {
                bodyRenderer.enabled = true;
                bodyRenderer.color = new Color(0.35f, 0.35f, 0.4f, 1f);
            }

            Debug.Log("[Player] Die");
            if (OnDied != null)
            {
                OnDied();
            }
        }

        // ---------------- 內部 ----------------

        private void UpdateTimers(float dt)
        {
            if (_dodgeCooldownLeft > 0f)
            {
                _dodgeCooldownLeft = Mathf.Max(0f, _dodgeCooldownLeft - dt);
            }

            // 射擊用累加器：不射擊時歸零（按下立刻開第一槍），射擊中保留誤差，平均射速才準（TC-AIM-02）
            _fireCooldown -= dt;
            if (_fsm.Current != Attacking && _fireCooldown < 0f)
            {
                _fireCooldown = 0f;
            }

            if (_hitInvincibleLeft > 0f)
            {
                _hitInvincibleLeft -= dt;
                _blinkTimer -= dt;
                if (_blinkTimer <= 0f)
                {
                    _blinkTimer = blinkInterval;
                    if (bodyRenderer != null)
                    {
                        bodyRenderer.enabled = !bodyRenderer.enabled;
                    }
                }

                if (_hitInvincibleLeft <= 0f)
                {
                    _hitInvincibleLeft = 0f;
                    if (bodyRenderer != null)
                    {
                        bodyRenderer.enabled = true;
                    }
                }
            }
        }

        private void UpdateAim()
        {
            if (_dead || InputHandler.Instance == null)
            {
                return;
            }

            Vector2 toAim = InputHandler.Instance.AimWorld - (Vector2)transform.position;
            if (toAim.sqrMagnitude > 0.0001f)
            {
                _aimDirection = toAim.normalized;
            }

            if (aimPivot != null)
            {
                aimPivot.rotation = Quaternion.Euler(0f, 0f, VectorUtil.Angle(_aimDirection));
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.flipX = _aimDirection.x < 0f;
            }
        }

        private void FireTick()
        {
            if (_bulletPool == null)
            {
                return;
            }

            float interval = 1f / Mathf.Max(0.01f, stats.fireRate * FireRateMultiplier * _modifiers.FireRate *
                                               (Kit != null ? Kit.FireRate : 1f));
            int guard = 0;
            while (_fireCooldown <= 0f && guard < 4)
            {
                FireOne();
                _fireCooldown += interval;
                guard++;
            }
        }

        private void FireOne()
        {
            Vector2 origin = muzzle != null
                ? (Vector2)muzzle.position
                : (Vector2)transform.position + _aimDirection * 0.6f;

            Vector2 direction = _aimDirection;
            if (InputHandler.Instance != null)
            {
                Vector2 toAim = InputHandler.Instance.AimWorld - origin;
                // 準星太靠近槍口時改用角色朝向，避免往反方向射
                if (toAim.sqrMagnitude > 0.04f && Vector2.Dot(toAim, _aimDirection) > 0f)
                {
                    direction = toAim.normalized;
                }
            }

            if (Kit != null)
            {
                Kit.Fire(origin, direction);
                return;
            }

            float power = stats.bulletDamage * DamageMultiplier * _modifiers.BulletDamage * _modifiers.TotalDamage;
            RunShot shot = RunStats.NewShot(1 + 2 * _modifiers.Pellets); // 主彈與角色的散彈算同一發；強化的側彈不算
            Shoot(origin, direction, power).Track(shot);
            for (int i = 1; i <= _modifiers.Pellets; i++)
            {
                Shoot(origin, VectorUtil.Rotate(direction, PelletAngle * i), power * _modifiers.PelletDamage).Track(shot);
                Shoot(origin, VectorUtil.Rotate(direction, -PelletAngle * i), power * _modifiers.PelletDamage).Track(shot);
            }

            for (int i = 1; i <= _modifiers.SideShots; i++)
            {
                Shoot(origin, VectorUtil.Rotate(direction, SideShotAngle * i), power * _modifiers.SideDamage);
                Shoot(origin, VectorUtil.Rotate(direction, -SideShotAngle * i), power * _modifiers.SideDamage);
            }
        }

        private Projectile Shoot(Vector2 origin, Vector2 direction, float power)
        {
            Projectile bullet = _bulletPool.Get();
            bullet.Launch(origin, direction, stats.bulletSpeed, Mathf.Max(1, Mathf.RoundToInt(power)), stats.bulletLifetime,
                transform, _releaseBullet);
            bullet.Enhance(_modifiers.BulletSize, _modifiers.Pierce);
            bullet.Dress(_bulletSprite);
            return bullet;
        }

        private void ReleaseBullet(Projectile bullet)
        {
            if (_bulletPool != null)
            {
                _bulletPool.Release(bullet);
            }
        }

        private void StartHitInvincibility()
        {
            _hitInvincibleLeft = stats.hitInvincibleTime;
            _blinkTimer = 0f;
        }

        private void LogCombat(string message)
        {
            if (logCombat && Debug.isDebugBuild)
            {
                Debug.Log("[Player] " + message);
            }
        }

        private void RaiseHpChanged()
        {
            if (OnHpChanged != null)
            {
                OnHpChanged(Hp, MaxHp);
            }
        }
    }
}
