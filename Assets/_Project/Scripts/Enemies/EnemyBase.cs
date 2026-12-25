using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 一般怪物（SDD §3.1、§3.4）。狀態機：Spawn（出現 0.35 秒）→ Active → Hurt → Die，同時只有一個狀態。
    /// 行為由同物件上的 EnemyBehaviour 元件組合（Chase、KeepDistance、RangedShoot），只在 Active 時執行。
    /// 受擊硬直有冷卻：進入 Hurt 後 hurtCooldown（1.0 秒）內再被打只閃白、照常行動（TC-HIT-02）。
    /// 死亡時掉落核心、播放特效、觸發 OnDied，然後銷毀。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyBase : MonoBehaviour, IDamageable
    {
        [SerializeField] private EnemyData data;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private CorePickup corePickupPrefab;
        [SerializeField] private BurstEffect deathEffect;
        [SerializeField, Min(0f)] private float spawnDuration = 0.35f;
        [Tooltip("開發版在 Console 記錄進入 Hurt 的時間（TC-HIT-02 驗收用）。")]
        [SerializeField] private bool logHurt;

        private static readonly List<EnemyBase> Present = new List<EnemyBase>();

        private readonly StateMachine _fsm = new StateMachine();
        private EnemyStatus _status;
        private Rigidbody2D _body;
        private Hitbox _hitbox;
        private Collider2D[] _colliders = new Collider2D[0];
        private EnemyBehaviour[] _behaviours = new EnemyBehaviour[0];
        private Color _baseColor = Color.white;
        private Vector3 _baseScale = Vector3.one;
        private Vector2 _desiredVelocity;
        private float _hurtCooldownLeft;
        private float _flashLeft;
        private bool _dead;

        private IState _spawning;
        private IState _active;
        private IState _hurt;
        private IState _die;

        public event Action<int, int> OnHpChanged;

        /// <summary>死亡時觸發（Sector 用來計算波次剩餘數量）。</summary>
        public event Action<EnemyBase> OnDied;

        public EnemyData Data
        {
            get { return data; }
        }

        public CorePickup CorePickupPrefab
        {
            get { return corePickupPrefab; }
        }

        public BurstEffect DeathEffect
        {
            get { return deathEffect; }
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

        public bool IsActive
        {
            get { return _fsm.Current == _active; }
        }

        public string StateName
        {
            get { return _fsm.Current == null ? "-" : _fsm.Current.ToString(); }
        }

        public Vector2 Position
        {
            get { return _body != null ? _body.position : (Vector2)transform.position; }
        }

        /// <summary>場上所有啟用中的怪物，包含正在出現與剛被擊敗的。</summary>
        public static IReadOnlyList<EnemyBase> All
        {
            get { return Present; }
        }

        /// <summary>目前要追擊的玩家；玩家死亡、不存在或暫時找不到（Lure）時為 null。</summary>
        public PlayerController Target
        {
            get
            {
                PlayerController player = PlayerController.Instance;
                return player != null && player.IsAlive && !Lure.Hidden ? player : null;
            }
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;

            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                Debug.LogWarning(name + " 沒有指定 EnemyData，使用預設值。");
            }

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (bodyRenderer != null)
            {
                _baseColor = bodyRenderer.color;
            }

            _baseScale = transform.localScale;
            _colliders = GetComponentsInChildren<Collider2D>();
            _hitbox = GetComponent<Hitbox>();
            if (_hitbox != null)
            {
                _hitbox.Damage = data.contactDamage;
            }

            _behaviours = GetComponents<EnemyBehaviour>();
            foreach (EnemyBehaviour behaviour in _behaviours)
            {
                behaviour.Bind(this);
            }

            Hp = data.maxHp;
            _spawning = new SpawnState(this);
            _active = new ActiveState(this);
            _hurt = new HurtState(this);
            _die = new DieState(this);
        }

        private void OnEnable()
        {
            Present.Add(this);
        }

        private void OnDisable()
        {
            Present.Remove(this);
        }

        private void Start()
        {
            _fsm.ChangeState(_spawning);
        }

        /// <summary>角色技能造成的暈眩、減速與推開；第一次使用時建立。</summary>
        public EnemyStatus Affect()
        {
            if (_status == null)
            {
                _status = gameObject.AddComponent<EnemyStatus>();
            }

            return _status;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (_hurtCooldownLeft > 0f)
            {
                _hurtCooldownLeft -= dt;
            }

            if (_flashLeft > 0f)
            {
                _flashLeft -= dt;
                if (bodyRenderer != null)
                {
                    bodyRenderer.color = _flashLeft > 0f ? Color.white : _baseColor;
                }
            }

            _fsm.Tick(dt);
        }

        private void FixedUpdate()
        {
            Vector2 push = _status != null ? _status.Push : Vector2.zero;
            Rb2DCompat.SetVelocity(_body, _dead ? Vector2.zero : _desiredVelocity + push);
        }

        public int TakeDamage(int amount)
        {
            if (amount <= 0 || !IsAlive)
            {
                return 0;
            }

            amount = EnemyStatus.Scale(_status, amount);

            amount = EnemyModifiers.FilterDamage(this, amount); // 詞綴護盾與金色票證
            if (amount <= 0)
            {
                _flashLeft = 0.06f;
                return 0;
            }

            int dealt = Mathf.Min(amount, Hp);
            Hp -= dealt;
            _flashLeft = 0.06f;
            if (OnHpChanged != null)
            {
                OnHpChanged(Hp, MaxHp);
            }

            if (Hp <= 0)
            {
                Hp = 0;
                ChangeState(_die);
            }
            else if (_hurtCooldownLeft <= 0f && _fsm.Current == _active)
            {
                ChangeState(_hurt);
            }

            return dealt;
        }

        /// <summary>行為元件設定移動速度（每幀覆寫）。威脅等級只加快走路，不改衝刺與撲擊。</summary>
        public void SetDesiredVelocity(Vector2 velocity)
        {
            _desiredVelocity = ThreatLevel.ScaleWalk(EnemyModifiers.ScaleWalk(this, velocity, data.moveSpeed), data.moveSpeed) *
                               (_status != null ? _status.Speed : 1f);
        }

        /// <summary>立刻死亡（測試或關卡重置用）。</summary>
        public void Kill()
        {
            if (IsAlive)
            {
                EnemyModifiers.Clear(this); // 護盾與減傷不能擋下強制死亡
                TakeDamage(Hp);
            }
        }

        private void ChangeState(IState next)
        {
            if (_fsm.Current != next)
            {
                _fsm.ChangeState(next);
            }
        }

        private void SetHitboxEnabled(bool value)
        {
            if (_hitbox != null)
            {
                _hitbox.enabled = value;
            }
        }

        private void DropCores()
        {
            if (corePickupPrefab == null)
            {
                return;
            }

            int count = UnityEngine.Random.Range(data.coreDropMin, data.coreDropMax + 1);
            if (count <= 0)
            {
                return;
            }

            // 小額拆成多顆（看起來是噴出來的），大額合成一顆
            if (count <= 3)
            {
                for (int i = 0; i < count; i++)
                {
                    CorePickup.Spawn(corePickupPrefab, Position, 1);
                }
            }
            else
            {
                CorePickup.Spawn(corePickupPrefab, Position, count);
            }
        }

        // ---------------- 狀態 ----------------

        private abstract class EnemyState : IState
        {
            protected readonly EnemyBase Owner;
            private readonly string _name;

            protected EnemyState(EnemyBase owner, string name)
            {
                Owner = owner;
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

        private sealed class SpawnState : EnemyState
        {
            private float _time;

            public SpawnState(EnemyBase owner) : base(owner, "Spawn")
            {
            }

            public override void Enter()
            {
                _time = 0f;
                Owner._desiredVelocity = Vector2.zero;
                Owner.SetHitboxEnabled(false);
                EnemyFx.Spawn(Owner);
                Owner.transform.localScale = Owner._baseScale * 0.3f;
            }

            public override void Tick(float deltaTime)
            {
                _time += deltaTime;
                float t = Owner.spawnDuration <= 0f ? 1f : Mathf.Clamp01(_time / Owner.spawnDuration);
                Owner.transform.localScale = Owner._baseScale * Mathf.Lerp(0.3f, 1f, t);
                if (t >= 1f)
                {
                    Owner.ChangeState(Owner._active);
                }
            }

            public override void Exit()
            {
                Owner.transform.localScale = Owner._baseScale;
                Owner.SetHitboxEnabled(true);
            }
        }

        private sealed class ActiveState : EnemyState
        {
            public ActiveState(EnemyBase owner) : base(owner, "Active")
            {
            }

            public override void Tick(float deltaTime)
            {
                Owner._desiredVelocity = Vector2.zero;
                if (Owner._status != null && Owner._status.Stunned)
                {
                    return;
                }

                foreach (EnemyBehaviour behaviour in Owner._behaviours)
                {
                    if (behaviour != null && behaviour.enabled)
                    {
                        behaviour.TickBehaviour(deltaTime);
                    }
                }
            }
        }

        /// <summary>硬直：停止移動與攻擊 hurtDuration 秒，並開始硬直冷卻。</summary>
        private sealed class HurtState : EnemyState
        {
            private float _timeLeft;

            public HurtState(EnemyBase owner) : base(owner, "Hurt")
            {
            }

            public override void Enter()
            {
                _timeLeft = Owner.data.hurtDuration;
                Owner._hurtCooldownLeft = Owner.data.hurtCooldown;
                Owner._desiredVelocity = Vector2.zero;
                if (Owner.logHurt && Debug.isDebugBuild)
                {
                    Debug.Log(string.Format("[Enemy] {0} 進入 Hurt（t = {1:F2} 秒）", Owner.name, Time.time));
                }
            }

            public override void Tick(float deltaTime)
            {
                Owner._desiredVelocity = Vector2.zero;
                _timeLeft -= deltaTime;
                if (_timeLeft <= 0f)
                {
                    Owner.ChangeState(Owner._active);
                }
            }
        }

        /// <summary>終止狀態：停止一切行動，掉落核心後銷毀（TC-FSM-01）。</summary>
        private sealed class DieState : EnemyState
        {
            public DieState(EnemyBase owner) : base(owner, "Die")
            {
            }

            public override void Enter()
            {
                Owner._dead = true;
                Owner._desiredVelocity = Vector2.zero;
                Owner.SetHitboxEnabled(false);
                foreach (Collider2D collider in Owner._colliders)
                {
                    if (collider != null)
                    {
                        collider.enabled = false;
                    }
                }

                Owner._body.simulated = false;
                Owner.DropCores();
                if (!EnemyFx.Death(Owner))
                {
                    BurstEffect.Play(Owner.deathEffect, Owner.Position);
                }

                if (Owner.OnDied != null)
                {
                    Owner.OnDied(Owner);
                }

                UnityEngine.Object.Destroy(Owner.gameObject);
            }
        }
    }
}
