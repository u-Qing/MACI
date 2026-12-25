using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Boss（FR-4.2、4.7、4.8、SDD §3.3）。狀態機：Dormant（等玩家進入 Boss 區）→ Active → Stagger → Dead。
    /// - 打身體只扣總 HP、閃白，不進入 Hurt（FR-4.7、TC-BRK-03）。
    /// - 部位（BodyPart）破壞：記錄評級、播放火花特效、封鎖對應招式，Boss 硬直 1.5 秒不移動不出招（TC-BRK-02、06、07）。
    /// - 招式：從目前階段可用且未封鎖的招式中，依戰況挑選（BossBrain），蓄力後依波次發射；至少一招不可封鎖（規格補充 E）。
    /// - 判斷：學玩家的走位習慣修正預判（AimHabit）；看不到玩家時忍住不開火，先繞到有視線的位置；
    ///   硬直結束後提早反擊；走位會避開牆角，並用身體擋住受損部位。關卡越後面反應越快。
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

        private const int Directions = 16;
        private const float SteerInterval = 0.2f;
        private static readonly RaycastHit2D[] CastHits = new RaycastHit2D[16];

        private readonly StateMachine _fsm = new StateMachine();
        private EnemyStatus _status;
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
        private AimHabit _habit;
        private BossSkillRunner _skills;
        private ContactFilter2D _wallFilter;
        private float _intellect;
        private int _lastBurst = -1;
        private float _runSide = 1f;
        private bool _sees = true;
        private bool _retaliate;
        private float _holdTime;
        private float _repositionLeft;
        private float _steerLeft;
        private Vector2 _heading;
        private bool _dead;

        private IState _dormant;
        private IState _active;
        private IState _stagger;
        private IState _dying;

        /// <summary>硬直期間的傷害倍率（FR-10.9）。</summary>
        public const float StaggerMultiplier = 1.5f;

        /// <summary>場景中目前的 Boss（HUD v2、DebugTools 用）。</summary>
        public static BossController Current { get; private set; }

        public event Action<int, int> OnHpChanged;
        public event Action OnDied;
        public event Action<BodyPart> OnPartBroken;

        public EnemyData Data
        {
            get { return data; }
        }

        /// <summary>守關者，不是這一關的 Boss。</summary>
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
            get
            {
                if (_skills != null && _skills.IsRunning)
                {
                    return _skills.Current.Id;
                }

                return _runner.Current != null ? _runner.Current.id : string.Empty;
            }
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
            _wallFilter = new ContactFilter2D();
            _wallFilter.SetLayerMask(GameLayers.Mask(GameLayers.Environment));
            _wallFilter.useTriggers = false;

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
            LevelManager manager = LevelManager.Instance;
            int number = manager != null && manager.Level != null ? manager.Level.levelNumber : 1;
            _intellect = BossBrain.Intellect(number, guardian);
            _habit = new AimHabit(BossBrain.LearnRate(_intellect));
            _skills = BossSkillRunner.Attach(this); // 沒有啟用專屬技能時為 null，行為和原本相同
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

        /// <summary>硬直加傷目前是否啟用（FR-10.9）。</summary>
        public static bool StaggerBonusEnabled
        {
            get { return Extras.StaggerBonus && Extras.Active; }
        }

        /// <summary>硬直期間受到的傷害 ×1.5；身體與部位共用。</summary>
        public static int StaggerDamage(int amount, bool staggered)
        {
            return staggered && amount > 0 ? Mathf.RoundToInt(amount * StaggerMultiplier) : amount;
        }

        /// <summary>角色技能造成的減速與受傷增加；Boss 不會被暈眩或推開。第一次使用時建立。</summary>
        public EnemyStatus Affect()
        {
            if (_status == null)
            {
                _status = gameObject.AddComponent<EnemyStatus>();
            }

            return _status;
        }

        internal int ScaleIncoming(int amount)
        {
            return StaggerDamage(EnemyStatus.Scale(_status, amount), _fsm.Current == _stagger && StaggerBonusEnabled);
        }

        /// <summary>打到身體：只扣總 HP，不硬直（FR-4.7）。</summary>
        public int TakeDamage(int amount)
        {
            return ApplyTotalDamage(ScaleIncoming(amount));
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

        /// <summary>破解技能的獎勵：硬直 seconds 秒，和部位破壞相同；已經在硬直時取較長的。</summary>
        public void StaggerFor(float seconds)
        {
            if (!IsAlive || _fsm.Current == _dormant)
            {
                return;
            }

            _staggerLeft = _fsm.Current == _stagger ? Mathf.Max(_staggerLeft, seconds) : seconds;
            ChangeState(_stagger);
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
                if (Hp > 0)
                {
                    AudioManager.PlaySfx(Sfx.BossPhase);
                }
            }
        }

        private float AttackInterval
        {
            get
            {
                BossPhaseData phase = CurrentPhase;
                return (phase != null ? phase.attackInterval : 1.8f) * ThreatLevel.Interval;
            }
        }

        private float MoveSpeed
        {
            get
            {
                BossPhaseData phase = CurrentPhase;
                return (phase != null ? phase.moveSpeed : data.moveSpeed) * ThreatLevel.MoveSpeed * (_status != null ? _status.Speed : 1f);
            }
        }

        /// <summary>從可用且未封鎖的招式中，挑目前戰況下分數最高的；帶一點隨機，玩家背不出順序。</summary>
        private BossAttackData PickAttack(PlayerController player)
        {
            _candidates.Clear();
            BossPhaseData phase = CurrentPhase;
            if (phase == null || phase.attacks == null)
            {
                return null;
            }

            foreach (BossAttackData attack in phase.attacks)
            {
                if (attack != null && !IsAttackBlocked(attack.id) &&
                    (_skills == null || attack.pattern != BossAttackPattern.Spiral || _skills.KeepsSpiral))
                {
                    _candidates.Add(attack);
                }
            }

            if (_skills != null && _skills.TryBasic(_candidates.Count))
            {
                return null; // 這次用專屬普攻，由 BossSkillRunner 施放
            }

            // 不連續出同一招
            if (_candidates.Count > 1)
            {
                _candidates.Remove(_lastAttack);
            }

            BossSense sense = Observe(player);
            float noise = BossBrain.Noise(_intellect);
            BossAttackData pick = null;
            float best = float.MinValue;
            foreach (BossAttackData attack in _candidates)
            {
                float score = BossBrain.Score(attack.pattern, sense) + UnityEngine.Random.Range(0f, noise);
                score += _skills != null ? _skills.FreshBonus(attack.id) : 0f;
                if (score > best)
                {
                    best = score;
                    pick = attack;
                }
            }

            if (pick != null)
            {
                _lastAttack = pick;
                if (_skills != null)
                {
                    _skills.NoteShared(pick.id);
                }
            }

            return pick;
        }

        /// <summary>看玩家的距離、移動方式與前方空間，供挑招使用。</summary>
        private BossSense Observe(PlayerController player)
        {
            Vector2 position = player.transform.position;
            Vector2 toPlayer = position - _body.position;
            var sense = new BossSense { Distance = toPlayer.magnitude, Room = 1f, Visible = _sees };
            Vector2 velocity = EnemyAim.PlayerVelocity(player);
            if (velocity.sqrMagnitude > 1f)
            {
                float sideways = Mathf.Abs(Cross(toPlayer.normalized, velocity));
                sense.Sideways = Mathf.Clamp01(sideways / Mathf.Max(0.1f, player.Stats.moveSpeed));
                sense.Room = EnemyAim.FreeDistance(position, velocity, 3f) / 3f;
            }

            return sense;
        }

        private static float Cross(Vector2 a, Vector2 b)
        {
            return a.x * b.y - a.y * b.x;
        }

        private int _chargeCue;

        private void BeginAttack(BossAttackData attack, PlayerController player)
        {
            if (attack.pattern == BossAttackPattern.AimedBurst)
            {
                bool allowSweep = _phaseIndex > 0 || _intellect > 0.75f; // 關卡 1、2 到第二階段才會掃射
                _lastBurst = (int)BossBrain.PickBurst(_habit.Value, _lastBurst, allowSweep, UnityEngine.Random.value);
            }

            _holdTime = 0f;
            float windup = BossBrain.Windup(attack.windupMin, attack.windupMax, player.DodgeReady, UnityEngine.Random.value);
            _chargeCue = AudioManager.PlayEnding(Sfx.BossCharge, windup);
            _runner.Begin(attack, windup);
        }

        /// <summary>推進目前的招式。蓄力好了卻看不到玩家就先忍住，露頭才開火，不對著掩體浪費子彈。</summary>
        private void TickAttack(float deltaTime)
        {
            bool finished = _runner.Tick(deltaTime, _fireWave, !_sees && _holdTime < BossBrain.MaxHold);
            if (_runner.Holding)
            {
                _holdTime += deltaTime;
            }

            if (finished)
            {
                _holdTime = 0f;
                _attackTimer = AttackInterval;
                _repositionLeft = BossBrain.RepositionTime;
            }
        }

        /// <summary>推進專屬普攻與技能；進行中時由它決定移動，回傳 true。</summary>
        private bool TickSkills(float deltaTime, PlayerController target)
        {
            if (_skills == null)
            {
                return false;
            }

            bool was = _skills.IsRunning;
            if (_skills.Tick(deltaTime, target, _runner.IsRunning))
            {
                _desiredVelocity = _skills.Velocity;
                return true;
            }

            if (was)
            {
                _attackTimer = _skills.LastWasSkill ? 0.8f : AttackInterval;
                _repositionLeft = BossBrain.RepositionTime;
                _steerLeft = 0f;
            }

            return false;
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
            Vector2 aim = player != null ? Aim(attack, waveIndex, origin, player) : Vector2.down;
            Vector2[] directions = BossAttackMath.WaveDirections(attack.pattern, aim, attack.bulletsPerWave,
                attack.spreadAngle, waveIndex);
            AudioManager.PlaySfx(attack.pattern == BossAttackPattern.Radial ? Sfx.BossBurst
                : attack.pattern == BossAttackPattern.Spiral ? Sfx.BossSpiral
                : attack.pattern == BossAttackPattern.Spread ? Sfx.BossSpread : Sfx.BossShoot);
            foreach (Vector2 direction in directions)
            {
                PoolRegistry.FireProjectile(bulletPrefab, origin + direction * 0.3f, direction, BulletSpeed(attack),
                    attack.damage, attack.bulletLifetime, transform);
            }
        }

        private static float BulletSpeed(BossAttackData attack)
        {
            return attack.bulletSpeed * ThreatLevel.BulletSpeed;
        }

        /// <summary>這一輪瞄哪裡：預判幾成由玩家的走位習慣決定；連射依打法改變，扇形只取一半，讓兩側都蓋得到。</summary>
        private Vector2 Aim(BossAttackData attack, int waveIndex, Vector2 origin, PlayerController player)
        {
            Vector2 toPlayer = (Vector2)player.transform.position - origin;
            float speed = BulletSpeed(attack);
            float lead = EnemyAim.LeadAngle(origin, player, speed);
            _habit.Observe(origin, toPlayer, lead, speed, Time.time);
            float learned = lead * _habit.Value;
            switch (attack.pattern)
            {
                case BossAttackPattern.AimedBurst:
                    float side = Cross(toPlayer.normalized, EnemyAim.PlayerVelocity(player));
                    if (Mathf.Abs(side) > 0.5f)
                    {
                        _runSide = Mathf.Sign(side);
                    }

                    float full = _runSide * BossBrain.FullLead(player.Stats.moveSpeed, speed);
                    return VectorUtil.Rotate(toPlayer,
                        BossBrain.BurstAngle((BurstStyle)_lastBurst, waveIndex, attack.waves, learned, full));
                case BossAttackPattern.Spread:
                    return VectorUtil.Rotate(toPlayer, learned * 0.5f);
                default:
                    return VectorUtil.Rotate(toPlayer, learned);
            }
        }

        private void TickMovement(float deltaTime, PlayerController target)
        {
            // 蓄力時停下來當預兆；蓄好力在等玩家露頭時，邊走邊找視線
            if (target == null || (_runner.InWindup && !_runner.Holding))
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

            Vector2 player = target.transform.position;
            _repositionLeft -= deltaTime;
            _steerLeft -= deltaTime;
            if (_steerLeft <= 0f)
            {
                _steerLeft = SteerInterval;
                _heading = ChooseHeading(player);
            }

            float distance = Vector2.Distance(player, _body.position);
            bool inRange = distance >= preferredDistanceMin && distance <= preferredDistanceMax;
            // 發射中移動減半；忍住不開火時要趕快找到視線，不減速
            float speed = _runner.IsRunning && !_runner.Holding ? MoveSpeed * 0.5f : MoveSpeed;
            _desiredVelocity = _heading * (speed * BossBrain.MoveFactor(_sees, _repositionLeft > 0f, inRange));
        }

        /// <summary>比較 16 個方向：保持距離、避開牆角、看得到玩家、繞著玩家走，並用身體擋住受損部位。</summary>
        private Vector2 ChooseHeading(Vector2 player)
        {
            Vector2 position = _body.position;
            Vector2 toPlayer = VectorUtil.SafeNormalize(player - position, Vector2.down);
            Vector2 circle = new Vector2(-toPlayer.y, toPlayer.x) * _strafeSign;
            if (ClearDistance(circle, 1f) < 0.4f)
            {
                _strafeSign = -_strafeSign; // 這一側是牆，換邊繞
                circle = -circle;
            }

            Vector2 guard = GuardDirection();
            float reach = _sees ? BossBrain.Look : BossBrain.FarLook;
            Vector2 best = _heading;
            float bestScore = float.MinValue;
            for (int i = 0; i < Directions; i++)
            {
                Vector2 direction = VectorUtil.Rotate(Vector2.right, 360f * i / Directions);
                float clear = ClearDistance(direction, reach);
                Vector2 next = position + direction * Mathf.Min(clear, BossBrain.Look);
                var view = new HeadingView
                {
                    Clear = clear,
                    Distance = Vector2.Distance(next, player),
                    Visible = EnemyAim.HasLineOfSight(next, player),
                    OpensView = !_sees && clear > 2f && EnemyAim.HasLineOfSight(position + direction * clear, player)
                };

                float score = BossBrain.HeadingScore(view, _sees, preferredDistanceMin, preferredDistanceMax) +
                              BossBrain.HeadingBias(direction, circle, guard, _heading);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = direction;
                }
            }

            return best;
        }

        /// <summary>整個身體（含部位）往這個方向能走多遠；部位比身體寬，只看身體會卡在掩體旁。</summary>
        private float ClearDistance(Vector2 direction, float distance)
        {
            int count = _body.Cast(direction, _wallFilter, CastHits, distance);
            float nearest = distance;
            for (int i = 0; i < count; i++)
            {
                // 已經貼著牆時，沿著牆或往外走不算被擋住
                Vector2 toWall = CastHits[i].collider.ClosestPoint(_body.position) - _body.position;
                if (CastHits[i].distance > 0.02f || Vector2.Dot(toWall, direction) > 0.1f)
                {
                    nearest = Mathf.Min(nearest, CastHits[i].distance);
                }
            }

            return Mathf.Max(0f, nearest);
        }

        /// <summary>往受損部位那一側移動，玩家就會落到另一側，要繞過來才打得到。</summary>
        private Vector2 GuardDirection()
        {
            Vector2 sum = Vector2.zero;
            foreach (BodyPart part in _parts)
            {
                float lost = part.IsBroken || part.MaxHp <= 0 ? 0f : 1f - (float)part.Hp / part.MaxHp;
                if (lost > 0.15f)
                {
                    sum += ((Vector2)(part.transform.position - transform.position)).normalized * lost;
                }
            }

            return sum;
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
                // 部位破壞的硬直結束後提早反擊，其他情況照原本的間隔
                Boss._attackTimer = Boss._retaliate
                    ? BossBrain.RetaliateDelay(Boss.AttackInterval, Boss._intellect)
                    : Boss.AttackInterval;
                Boss._retaliate = false;
                Boss._steerLeft = 0f;
            }

            public override void Tick(float deltaTime)
            {
                PlayerController player = PlayerController.Instance;
                PlayerController target = player != null && player.IsAlive ? player : null;
                EnemyAim.Track(target);
                if (target != null)
                {
                    Vector2 position = target.transform.position;
                    Boss._sees = EnemyAim.HasLineOfSight(Boss._body.position, position);
                    Boss._habit.Resolve(position, Time.time);
                }

                if (target != null && Boss.TickSkills(deltaTime, target))
                {
                    return;
                }

                Boss.TickMovement(deltaTime, target);
                if (target == null)
                {
                    return;
                }

                if (Boss._runner.IsRunning)
                {
                    Boss.TickAttack(deltaTime);
                    return;
                }

                Boss._attackTimer -= deltaTime;
                if (Boss._attackTimer > 0f)
                {
                    return;
                }

                BossAttackData next = Boss.PickAttack(target);
                if (next != null)
                {
                    Boss.BeginAttack(next, target);
                }
                else if (Boss._skills == null || !Boss._skills.IsRunning)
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
                AudioManager.StopCue(Boss._chargeCue);
                if (Boss._skills != null)
                {
                    Boss._skills.Cancel(); // 硬直會中斷進行中的技能
                }

                Boss._holdTime = 0f;
                Boss._retaliate = true;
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
                AudioManager.StopCue(Boss._chargeCue);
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
