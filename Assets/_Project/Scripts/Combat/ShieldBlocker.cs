using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 擋子彈的能量盾（防火牆穿透者、後量子奇點母體），放在怪物的子物件上，自己有 Enemy 圖層的碰撞體。
    /// 打到盾只扣盾的耐久；打破後 downSeconds 秒才恢復。
    /// - Front：盾在正面，慢慢轉向玩家，繞到側面或背後就打得到本體。
    /// - Ring：整圈護盾，只撐 upSeconds 秒，時間到自動關閉。衝擊波不受影響。
    /// </summary>
    public class ShieldBlocker : MonoBehaviour, IDamageable
    {
        public enum ShieldMode
        {
            Front,
            Ring
        }

        [SerializeField] private ShieldMode mode = ShieldMode.Front;
        [SerializeField, Min(1)] private int durability = 60;
        [SerializeField, Min(0.1f)] private float downSeconds = 5f;
        [Tooltip("Ring：每次最多撐多久。")]
        [SerializeField, Min(0.1f)] private float upSeconds = 8f;
        [Tooltip("Front：每秒轉向玩家的角度；越小越容易繞到背後。")]
        [SerializeField, Min(0f)] private float turnSpeed = 80f;
        [SerializeField] private SpriteRenderer visual;

        private EnemyBase _enemy;
        private BossController _boss;
        private Collider2D _collider;
        private Color _color = Color.white;
        private float _timer;
        private float _flashLeft;
        private bool _restoring;

        public bool IsUp { get; private set; }

        public int Durability { get; private set; }

        public bool IsAlive
        {
            get { return IsUp; }
        }

        private bool OwnerReady
        {
            get
            {
                if (_boss != null)
                {
                    return _boss.IsAlive && _boss.IsActivated;
                }

                return _enemy != null && _enemy.IsAlive;
            }
        }

        private void Awake()
        {
            _enemy = GetComponentInParent<EnemyBase>();
            _boss = GetComponentInParent<BossController>();
            _collider = GetComponent<Collider2D>();
            if (visual != null)
            {
                _color = visual.color;
            }
        }

        private void Start()
        {
            SetUp(mode == ShieldMode.Front);
            if (mode == ShieldMode.Ring)
            {
                _timer = 4f; // Boss 啟動後 4 秒第一次開盾
            }
        }

        public int TakeDamage(int amount)
        {
            if (!IsUp || amount <= 0)
            {
                return 0;
            }

            Durability -= amount;
            _flashLeft = 0.08f;
            if (Durability <= 0)
            {
                if (mode == ShieldMode.Ring || SkillFx.Play("firewall_break", transform.position, 0.42f, transform.eulerAngles.z) == null)
                {
                    RingBurst.Play(transform.position, mode == ShieldMode.Ring ? 3f : 1.4f, _color);
                }

                AudioManager.PlaySfx(Sfx.ShieldBreak);
                SetUp(false);
            }
            else
            {
                AudioManager.PlaySfx(Sfx.ShieldHit);
            }

            return 0; // 擋下來的傷害不算命中
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (!OwnerReady)
            {
                if (IsUp && mode == ShieldMode.Ring)
                {
                    SetUp(false);
                }

                return;
            }

            _flashLeft -= dt;
            if (mode == ShieldMode.Front)
            {
                TurnToPlayer(dt);
                if (!IsUp)
                {
                    _timer -= dt;
                    if (!_restoring && _timer <= 0.4f)
                    {
                        _restoring = true;
                        SkillFx.Play("firewall_restore", transform.position, 0.4f, transform.eulerAngles.z, 1f, SkillFx.Above, null, transform);
                    }

                    if (_timer <= 0f)
                    {
                        SetUp(true);
                        AudioManager.PlaySfx(Sfx.ShieldUp);
                    }
                }
            }
            else
            {
                _timer -= dt;
                if (_timer <= 0f)
                {
                    SetUp(!IsUp);
                    if (IsUp)
                    {
                        AudioManager.PlaySfx(Sfx.ShieldUp);
                    }
                }

                transform.Rotate(0f, 0f, 25f * dt);
            }

            UpdateLook();
        }

        /// <summary>關閉護盾，seconds 秒內不會打開（Boss 大技能期間）。</summary>
        public void Suppress(float seconds)
        {
            SetUp(false);
            _timer = Mathf.Max(_timer, seconds);
        }

        private void TurnToPlayer(float dt)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                return;
            }

            float target = VectorUtil.Angle(player.transform.position - transform.parent.position);
            float angle = Mathf.MoveTowardsAngle(transform.eulerAngles.z, target, turnSpeed * dt);
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void SetUp(bool up)
        {
            IsUp = up;
            _restoring = false;
            Durability = up ? durability : 0;
            _timer = up ? upSeconds : downSeconds;
            if (_collider != null)
            {
                _collider.enabled = up;
            }

            UpdateLook();
        }

        private void UpdateLook()
        {
            if (visual == null)
            {
                return;
            }

            visual.enabled = IsUp;
            float health = durability > 0 ? (float)Durability / durability : 0f;
            Color c = _flashLeft > 0f ? Color.white : _color;
            c.a = _color.a * Mathf.Lerp(0.4f, 1f, health);
            visual.color = c;
        }
    }
}
