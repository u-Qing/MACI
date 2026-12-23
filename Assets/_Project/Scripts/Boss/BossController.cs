using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Boss（FR-4.2、4.7、4.8、SDD §3.3）。狀態機：Dormant（等玩家進入 Boss 區）→ Active → Stagger → Dead。
    /// - 打身體只扣總 HP、閃白，不進入 Hurt（FR-4.7、TC-BRK-03）。
    /// - 部位（BodyPart）破壞：記錄評級、播放火花特效、封鎖對應招式，Boss 硬直 1.5 秒不移動不出招（TC-BRK-02、06、07）。
    /// - 招式：從目前階段可用且未封鎖的招式中隨機選，蓄力後依波次發射；至少一招不可封鎖（規格補充 E）。
    /// - 總 HP 歸零：掉落核心 20、觸發 OnDied（LevelManager 進入結算）。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class BossController : MonoBehaviour, IDamageable
    {
        [SerializeField] private EnemyData data;
        [Tooltip("依 hpThreshold 由高到低排列；P1 只需要第一階段。")]
        [SerializeField] private BossPhaseData[] phases = new BossPhaseData[0];
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private BurstEffect partBreakEffect;
        [SerializeField] private BurstEffect deathEffect;
        [SerializeField] private CorePickup corePickupPrefab;
        [SerializeField, Min(0f)] private float preferredDistanceMin = 5f;
        [SerializeField, Min(0f)] private float preferredDistanceMax = 8f;
        [Tooltip("不經過 Sector，場景開始就啟動（單獨測試 Boss 用）。")]
        [SerializeField] private bool activateOnStart;
        [Tooltip("第五關的守關者（FR-1.3）：部位不計入評級，音樂不切換到第二階段。")]
        [SerializeField] private bool guardian;

        private readonly StateMachine _fsm = new StateMachine();
        private readonly BossAttackRunner _runner = new BossAttackRunner();
        private readonly HashSet<string> _blocked = new HashSet<string>();
        private readonly List<BossAttackData> _candidates = new List<BossAttackData>();
        private Rigidbody2D _body;
        private Hitbox _hitbox;
        private Collider2D[] _colliders = new Collider2D[0];
        private BodyPart[] _parts = new BodyPart[0];
        private Action<BossAttackData, int> _fireWave;
        private Color _baseColor = Color.white;
        private Vector2 _desiredVelocity;
        private float _attackTimer;
        private float _staggerLeft;
        private float _flashLeft;
        private float _strafeSign = 1f;
        private float _strafeTimer = 2f;
        private int _phaseIndex;
        private BossAttackData _lastAttack;
        private float _repathLeft;
        private Vector2 _waypoint;
        private bool _dead;

        private IState _dormant;
        private IState _active;
        private IState _stagger;
        private IState _dying;

        /// <summary>場景中目前的 Boss（HUD v2、DebugTools 用）。</summary>
        public static BossController Current { get; private set; }

        public event Action<int, int> OnHpChanged;
        public event Action OnDied;
        public event Action<BodyPart> OnPartBroken;

        public EnemyData Data
        {
            get { return data; }
        }

        /// <summary>第五關的守關者，不是這一關的 Boss。</summary>
        public bool IsGuardian
        {
            get { return guardian; }
        }

        public int Hp { get; private set; }

        public int MaxHp
        {
            get { return data.maxHp; }
        }

        public bool IsAlive
        {
            get { return !_dead && Hp > 0; }
        }

        public bool IsActivated
        {
            get { return _fsm.Current != null && _fsm.Current != _dormant; }
        }

        public string StateName
        {
            get { return _fsm.Current == null ? "-" : _fsm.Current.ToString(); }
        }

        public int PartsBroken { get; private set; }

        public int TotalParts
        {
            get { return _parts.Length; }
        }

        public IReadOnlyList<BodyPart> Parts
        {
            get { return _parts; }
        }

        public int PhaseIndex
        {
            get { return _phaseIndex; }
        }

        public BossPhaseData CurrentPhase
        {
            get { return phases != null && _phaseIndex < phases.Length ? phases[_phaseIndex] : null; }
        }

        /// <summary>目前施放中的招式 id；沒有時為空字串。</summary>
        public string CurrentAttackId
        {
            get { return _runner.Current != null ? _runner.Current.id : string.Empty; }
        }

        public Projectile BulletPrefab
        {
            get { return bulletPrefab; }
        }

        public BurstEffect PartBreakEffect
        {
            get { return partBreakEffect; }
        }

        public BurstEffect DeathEffect
        {
            get { return deathEffect; }
        }

        public CorePickup CorePickupPrefab
        {
            get { return corePickupPrefab; }
        }

        public bool IsAttackBlocked(string attackId)
        {
            return !string.IsNullOrEmpty(attackId) && _blocked.Contains(attackId);
        }

        private void Awake()
        {
            Current = this;
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;

            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                data.maxHp = 1500;
                Debug.LogWarning(name + " 沒有指定 EnemyData，使用 HP 1500。");
            }

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (bodyRenderer != null)
            {
                _baseColor = bodyRenderer.color;
            }

            _hitbox = GetComponent<Hitbox>();
            if (_hitbox != null)
            {
                _hitbox.Damage = data.contactDamage;
            }

            _colliders = GetComponentsInChildren<Collider2D>();
            _parts = GetComponentsInChildren<BodyPart>(true);
            foreach (BodyPart part in _parts)
            {
                part.Bind(this);
            }

            Hp = data.maxHp;
            _fireWave = FireWave;
            _dormant = new DormantState(this);
            _active = new ActiveState(this);
            _stagger = new StaggerState(this);
            _dying = new DeadState(this);
        }

        private void Start()
        {
            _fsm.ChangeState(activateOnStart ? _active : _dormant);
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (_flashLeft > 0f)
            {
                _flashLeft -= dt;
            }

            _fsm.Tick(dt);
            UpdateColor();
        }

        private void FixedUpdate()
        {
            Rb2DCompat.SetVelocity(_body, _dead ? Vector2.zero : _desiredVelocity);
        }

        /// <summary>玩家進入 Boss 區時由 Sector 呼叫。</summary>
        public void Activate()
        {
            if (_fsm.Current == _dormant)
            {
                Current = this; // 守關者登場時會暫時取代，輪到自己時要換回來
                ChangeState(_active);
                Debug.Log("[Boss] " + name + " 啟動");
            }
        }

        /// <summary>打到身體：只扣總 HP，不硬直（FR-4.7）。</summary>
        public int TakeDamage(int amount)
        {
            return ApplyTotalDamage(amount);
        }

        /// <summary>扣總 HP（身體與部位共用），回傳實際扣除量。</summary>
        internal int ApplyTotalDamage(int amount)
        {
            if (amount <= 0 || !IsAlive)
            {
                return 0;
            }

            int dealt = Mathf.Min(amount, Hp);
            Hp -= dealt;
            _flashLeft = 0.06f;
            if (OnHpChanged != null)
            {
                OnHpChanged(Hp, MaxHp);
            }

            UpdatePhase();
            if (Hp <= 0)
            {
                Hp = 0;
                ChangeState(_dying);
            }

            return dealt;
        }

        internal void HandlePartBroken(BodyPart part)
        {
            PartsBroken++;
            if (!string.IsNullOrEmpty(part.BlockedAttack))
            {
                _blocked.Add(part.BlockedAttack);
            }

            if (!guardian && RankSystem.Instance != null)
            {
                RankSystem.Instance.RecordPartBroken();
            }

            BurstEffect.Play(partBreakEffect, part.transform.position);
            Debug.Log(string.Format("[Boss] 部位「{0}」破壞（{1}/{2}），封鎖招式：{3}",
                part.DisplayName, PartsBroken, TotalParts,
                string.IsNullOrEmpty(part.BlockedAttack) ? "無" : part.BlockedAttack));

            if (OnPartBroken != null)
            {
                OnPartBroken(part);
            }

            if (!IsAlive)
            {
                return;
            }

            _staggerLeft = part.StaggerDuration;
            if (_fsm.Current != _stagger)
            {
                ChangeState(_stagger);
            }
        }

        private void ChangeState(IState next)
        {
            if (_fsm.Current != next)
            {
                _fsm.ChangeState(next);
            }
        }

        private void UpdatePhase()
        {
            if (phases == null)
            {
                return;
            }

            float ratio = MaxHp > 0 ? (float)Hp / MaxHp : 0f;
            while (_phaseIndex + 1 < phases.Length && phases[_phaseIndex + 1] != null &&
                   ratio < phases[_phaseIndex + 1].hpThreshold)
            {
                _phaseIndex++;
                Debug.Log("[Boss] 進入第 " + (_phaseIndex + 1) + " 階段");
            }
        }

        private float AttackInterval
        {
            get
            {
                BossPhaseData phase = CurrentPhase;
                return phase != null ? phase.attackInterval : 1.8f;
            }
        }

        private float MoveSpeed
        {
            get
            {
                BossPhaseData phase = CurrentPhase;
                return phase != null ? phase.moveSpeed : data.moveSpeed;
            }
        }

        private BossAttackData PickAttack()
        {
            _candidates.Clear();
            BossPhaseData phase = CurrentPhase;
            if (phase == null || phase.attacks == null)
            {
                return null;
            }

            foreach (BossAttackData attack in phase.attacks)
            {
                if (attack != null && !IsAttackBlocked(attack.id))
                {
                    _candidates.Add(attack);
                }
            }

            // 不連續出同一招
            if (_candidates.Count > 1)
            {
                _candidates.Remove(_lastAttack);
            }

            if (_candidates.Count == 0)
            {
                return null;
            }

            // 依距離挑招：近身偏好環狀，遠距偏好瞄準與扇形
            PlayerController player = PlayerController.Instance;
            bool near = player != null && Vector2.Distance(player.transform.position, _body.position) < 5f;
            BossAttackData pick = _candidates[UnityEngine.Random.Range(0, _candidates.Count)];
            if ((pick.pattern == BossAttackPattern.Radial) != near)
            {
                pick = _candidates[UnityEngine.Random.Range(0, _candidates.Count)];
            }

            _lastAttack = pick;
            return pick;
        }

        private Vector2 FireOrigin
        {
            get { return firePoint != null ? (Vector2)firePoint.position : _body.position; }
        }

        private void FireWave(BossAttackData attack, int waveIndex)
        {
            if (bulletPrefab == null)
            {
                return;
            }

            PlayerController player = PlayerController.Instance;
            Vector2 origin = FireOrigin;
            Vector2 aim = player != null ? (Vector2)player.transform.position - origin : Vector2.down;
            if (player != null)
            {
                // 連射逐輪交替直射與預判；扇形半預判，封住走位方向
                float lead = attack.pattern == BossAttackPattern.Spread ? 0.5f : (waveIndex % 2 == 1 ? 1f : 0f);
                aim = EnemyAim.Lead(origin, player, attack.bulletSpeed, lead);
            }

            Vector2[] directions = BossAttackMath.WaveDirections(attack.pattern, aim, attack.bulletsPerWave,
                attack.spreadAngle, waveIndex);
            foreach (Vector2 direction in directions)
            {
                PoolRegistry.FireProjectile(bulletPrefab, origin + direction * 0.3f, direction, attack.bulletSpeed,
                    attack.damage, attack.bulletLifetime, transform);
            }
        }

        private void TickMovement(float deltaTime, PlayerController target)
        {
            if (target == null || _runner.InWindup)
            {
                _desiredVelocity = Vector2.zero;
                return;
            }

            _strafeTimer -= deltaTime;
            if (_strafeTimer <= 0f)
            {
                _strafeSign = -_strafeSign;
                _strafeTimer = UnityEngine.Random.Range(2f, 4f);
            }

            Vector2 toTarget = (Vector2)target.transform.position - _body.position;
            float distance = toTarget.magnitude;
            Vector2 direction = distance > 0.0001f ? toTarget / distance : Vector2.down;
            Vector2 velocity;
            _repathLeft -= deltaTime;
            if (!EnemyAim.HasLineOfSight(_body.position, _body.position + toTarget))
            {
                if (_repathLeft <= 0f || (_waypoint - _body.position).sqrMagnitude < 0.04f)
                {
                    _waypoint = ChaseBehaviour.FindWaypoint(_body.position, _body.position + toTarget);
                    _repathLeft = 0.4f;
                }

                velocity = (_waypoint - _body.position).normalized;
            }
            else if (distance > preferredDistanceMax)
            {
                velocity = direction;
            }
            else if (distance < preferredDistanceMin)
            {
                velocity = -direction;
            }
            else
            {
                velocity = new Vector2(-direction.y, direction.x) * (0.5f * _strafeSign);
            }

            // 發射中移動減半
            float speed = _runner.IsRunning ? MoveSpeed * 0.5f : MoveSpeed;
            _desiredVelocity = velocity * speed;
        }

        private void UpdateColor()
        {
            if (bodyRenderer == null || _dead)
            {
                return;
            }

            Color color = _baseColor;
            if (_fsm.Current == _stagger)
            {
                bool flicker = Mathf.Repeat(Time.time * 10f, 1f) > 0.5f;
                color = Color.Lerp(_baseColor, new Color(0.3f, 0.7f, 1f, 1f), flicker ? 0.8f : 0.3f);
            }
            else if (_runner.InWindup)
            {
                color = Color.Lerp(_baseColor, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 30f));
            }

            if (_flashLeft > 0f)
            {
                color = Color.white;
            }

            bodyRenderer.color = color;
        }

        // ---------------- 狀態 ----------------

        private abstract class BossState : IState
        {
            protected readonly BossController Boss;
            private readonly string _name;

            protected BossState(BossController boss, string name)
            {
                Boss = boss;
                _name = name;
            }

            public virtual void Enter()
            {
            }

            public virtual void Tick(float deltaTime)
            {
            }

            public virtual void Exit()
            {
            }

            public override string ToString()
            {
                return _name;
            }
        }

        private sealed class DormantState : BossState
        {
            public DormantState(BossController boss) : base(boss, "Dormant")
            {
            }

            public override void Enter()
            {
                Boss._desiredVelocity = Vector2.zero;
            }
        }

        private sealed class ActiveState : BossState
        {
            public ActiveState(BossController boss) : base(boss, "Active")
            {
            }

            public override void Enter()
            {
                Boss._attackTimer = Boss.AttackInterval;
            }

            public override void Tick(float deltaTime)
            {
                PlayerController player = PlayerController.Instance;
                PlayerController target = player != null && player.IsAlive ? player : null;
                EnemyAim.Track(target);
                Boss.TickMovement(deltaTime, target);
                if (target == null)
                {
                    return;
                }

                if (Boss._runner.IsRunning)
                {
                    if (Boss._runner.Tick(deltaTime, Boss._fireWave))
                    {
                        Boss._attackTimer = Boss.AttackInterval;
                    }

                    return;
                }

                Boss._attackTimer -= deltaTime;
                if (Boss._attackTimer > 0f)
                {
                    return;
                }

                BossAttackData next = Boss.PickAttack();
                if (next != null)
                {
                    Boss._runner.Begin(next);
                }
                else
                {
                    Boss._attackTimer = Boss.AttackInterval;
                }
            }
        }

        /// <summary>部位破壞硬直：中斷招式、不移動不出招（TC-BRK-06）。</summary>
        private sealed class StaggerState : BossState
        {
            public StaggerState(BossController boss) : base(boss, "Stagger")
            {
            }

            public override void Enter()
            {
                Boss._runner.Cancel();
                Boss._desiredVelocity = Vector2.zero;
            }

            public override void Tick(float deltaTime)
            {
                Boss._desiredVelocity = Vector2.zero;
                Boss._staggerLeft -= deltaTime;
                if (Boss._staggerLeft <= 0f)
                {
                    Boss.ChangeState(Boss._active);
                }
            }
        }

        private sealed class DeadState : BossState
        {
            public DeadState(BossController boss) : base(boss, "Dead")
            {
            }

            public override void Enter()
            {
                Boss._dead = true;
                Boss._runner.Cancel();
                Boss._desiredVelocity = Vector2.zero;
                if (Boss._hitbox != null)
                {
                    Boss._hitbox.enabled = false;
                }

                foreach (Collider2D collider in Boss._colliders)
                {
                    if (collider != null)
                    {
                        collider.enabled = false;
                    }
                }

                Boss._body.simulated = false;
                if (Boss.bodyRenderer != null)
                {
                    Color c = Boss._baseColor;
                    Boss.bodyRenderer.color = new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.35f, 0.7f);
                }

                int cores = UnityEngine.Random.Range(Boss.data.coreDropMin, Boss.data.coreDropMax + 1);
                CorePickup.Spawn(Boss.corePickupPrefab, Boss._body.position, cores);
                BurstEffect.Play(Boss.deathEffect, Boss._body.position);
                Debug.Log("[Boss] 擊敗（總 HP 0）");

                if (Boss.OnDied != null)
                {
                    Boss.OnDied();
                }
            }
        }
    }
}
