using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Boss 破壞部位（FR-4.2、4.8）。打到部位時，部位與 Boss 總 HP 同時減少相同數值（TC-BRK-01）。
    /// 部位 HP 歸零就破壞：碰撞體關閉、變暗，Boss 進入 Stagger 並封鎖 blockedAttack 這一招。
    /// 放在 Boss 的子物件上，需要自己的 Collider2D（Enemy 圖層）。
    /// </summary>
    public class BodyPart : MonoBehaviour, IDamageable
    {
        [SerializeField] private BodyPartData data;
        [SerializeField] private SpriteRenderer partRenderer;

        private BossController _boss;
        private Collider2D[] _colliders = new Collider2D[0];
        private Color _baseColor = Color.white;
        private float _flashLeft;
        private bool _bound;

        public event Action<int, int> OnHpChanged;

        public BodyPartData Data
        {
            get { return data; }
        }

        /// <summary>所屬的 Boss（範圍技能用來避免同一隻 Boss 被身體與部位各扣一次）。</summary>
        public BossController Boss
        {
            get { return _boss; }
        }

        public int Hp { get; private set; }

        public int MaxHp
        {
            get { return data != null ? data.maxHp : 200; }
        }

        public bool IsBroken { get; private set; }

        public string BlockedAttack
        {
            get { return data != null ? data.blockedAttack : string.Empty; }
        }

        public float StaggerDuration
        {
            get { return data != null ? data.staggerDuration : 1.5f; }
        }

        public string DisplayName
        {
            get { return data != null && !string.IsNullOrEmpty(data.displayName) ? data.displayName : name; }
        }

        public bool IsAlive
        {
            get { return !IsBroken && _boss != null && _boss.IsAlive; }
        }

        /// <summary>由 BossController.Awake 呼叫。</summary>
        internal void Bind(BossController boss)
        {
            if (_bound)
            {
                return;
            }

            _bound = true;
            _boss = boss;
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<BodyPartData>();
                Debug.LogWarning(name + " 沒有指定 BodyPartData，使用預設值。");
            }

            if (partRenderer == null)
            {
                partRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (partRenderer != null)
            {
                _baseColor = partRenderer.color;
            }

            _colliders = GetComponents<Collider2D>();
            Hp = data.maxHp;
        }

        public int TakeDamage(int amount)
        {
            if (amount <= 0 || !IsAlive)
            {
                return 0;
            }

            int partDealt = Mathf.Min(_boss.ScaleIncoming(amount), Hp); // 另一個部位剛破壞的硬直期間 ×1.5
            Hp -= partDealt;
            _flashLeft = 0.06f;
            if (OnHpChanged != null)
            {
                OnHpChanged(Hp, MaxHp);
            }

            // 先處理破壞（記錄部位、硬直），再扣總 HP；同一發打掉部位又打死 Boss 時，部位也算數
            if (Hp <= 0)
            {
                Hp = 0;
                Break();
            }

            // 總 HP 扣的量和部位相同，最後一發超出部位 HP 的部分不算（FR-4.8、TC-BRK-01）
            return _boss.ApplyTotalDamage(partDealt);
        }

        private void Break()
        {
            IsBroken = true;
            foreach (Collider2D collider in _colliders)
            {
                if (collider != null)
                {
                    collider.enabled = false;
                }
            }

            if (partRenderer != null)
            {
                partRenderer.color = new Color(_baseColor.r * 0.25f, _baseColor.g * 0.25f, _baseColor.b * 0.3f, 0.8f);
            }

            _boss.HandlePartBroken(this);
        }

        private void Update()
        {
            if (IsBroken || partRenderer == null || _flashLeft <= 0f)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _flashLeft -= dt;
            partRenderer.color = _flashLeft > 0f ? Color.white : _baseColor;
        }
    }
}
