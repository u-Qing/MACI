using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 地面危害區（FR-4.4），由 PoolRegistry 管理。
    /// - Trap：釣魚包的假登入介面，踩到受傷並短暫反向操作，觸發一次就消失。
    /// - Field：持續傷害並減速（核心垃圾回收器的記憶體碎片、APT 幽靈特工的追蹤磁場）。
    /// 放下後 armTime 秒才生效，玩家看得到再反應；同時存在數量有上限，避免地面被鋪滿。閃避無敵時可以穿過。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class HazardZone : MonoBehaviour
    {
        public enum ZoneKind
        {
            Trap,
            Field
        }

        private const int DefaultLimit = 14;
        private const float TickInterval = 1f;

        [SerializeField] private ZoneKind kind = ZoneKind.Trap;
        [SerializeField, Min(0.1f)] private float radius = 0.9f;
        [SerializeField, Min(0f)] private float armTime = 0.6f;
        [SerializeField] private Color color = Color.white;

        private static int _active;

        private SpriteRenderer _renderer;
        private System.Action<HazardZone> _release;
        private EnemyBase _owner;
        private DamageSource _source;
        private Vector3 _scale = Vector3.one;
        private int _damage;
        private float _lifeLeft;
        private float _effectSeconds;
        private float _age;
        private float _tickLeft;
        private bool _running;
        private Sprite _plain; // prefab 原本的圖；放置的怪物有專屬的圖時才換
        private bool _drawn;
        private bool _dropping;
        private SkillFx _ring;

        public float Radius
        {
            get { return radius; }
        }

        /// <summary>同時存在的上限：關卡有設定就用關卡的（第五關較少，避免地面與彈幕同時過載，SRS §4.4）。</summary>
        public static int LimitFor(LevelData level)
        {
            return level != null && level.maxHazardZones > 0 ? level.maxHazardZones : DefaultLimit;
        }

        private static int Limit
        {
            get { return LimitFor(LevelManager.Instance != null ? LevelManager.Instance.Level : null); }
        }

        /// <summary>在 position 放一個危害區；數量已滿或位置在牆裡時回傳 false。</summary>
        public static bool Place(HazardZone prefab, Vector2 position, int damage, float lifetime, float effectSeconds, EnemyBase owner)
        {
            if (prefab == null || _active >= Limit ||
                Physics2D.OverlapCircle(position, 0.5f, GameLayers.Mask(GameLayers.Environment)) != null)
            {
                return false;
            }

            System.Action<HazardZone> release;
            HazardZone zone = PoolRegistry.Get(prefab, out release, 10);
            zone.Begin(position, damage, lifetime, effectSeconds, owner, release);
            return true;
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _scale = transform.localScale;
            _plain = _renderer.sprite;
        }

        private void Dress()
        {
            string key = kind == ZoneKind.Field ? EnemyFx.ZoneOf(_owner) : null;
            Sprite picture = key != null ? SkillFx.Picture(key) : null;
            _drawn = picture != null;
            _renderer.sprite = _drawn ? picture : _plain;
            _dropping = kind == ZoneKind.Trap && SkillFx.Play("phishing_drop", transform.position, armTime) != null;
            if (_ring != null)
            {
                Destroy(_ring.gameObject);
            }

            if (_drawn && key == "apt_zone")
            {
                _ring = SkillFx.Hold("apt_zone_ring", transform.position, 1f, _renderer.sortingOrder, transform);
                _ring.Spin = 50f;
            }
        }

        private void Begin(Vector2 position, int damage, float lifetime, float effectSeconds, EnemyBase owner,
            System.Action<HazardZone> release)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            _damage = damage;
            _lifeLeft = lifetime;
            _effectSeconds = effectSeconds;
            _owner = owner;
            _source = DamageSource.From(owner, DamageWay.Zone);
            _release = release;
            _age = 0f;
            _tickLeft = 0f;
            _running = true;
            _active++;
            Dress();
            UpdateLook();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!_running || dt <= 0f)
            {
                return;
            }

            _age += dt;
            _lifeLeft -= dt;
            _tickLeft -= dt;

            // 主人死亡後陷阱很快失效，清場後才不會留下一地陷阱
            if (_owner == null && _lifeLeft > 0.4f)
            {
                _lifeLeft = 0.4f;
            }

            if (_lifeLeft <= 0f)
            {
                End();
                return;
            }

            UpdateLook();
            if (_age >= armTime)
            {
                CheckPlayer();
            }
        }

        private void CheckPlayer()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null || !player.IsAlive || player.IsDodgeInvincible ||
                ((Vector2)(player.transform.position - transform.position)).sqrMagnitude > radius * radius)
            {
                return;
            }

            PlayerDebuffs debuffs = PlayerDebuffs.For(player);
            if (kind == ZoneKind.Trap)
            {
                CombatSystem.ApplyDamage(player, _damage, _source);
                debuffs.Invert(_effectSeconds);
                if (SkillFx.Play("phishing_bite", transform.position, 0.4f) == null)
                {
                    RingBurst.Play(transform.position, radius * 1.4f, color);
                }

                AudioManager.PlaySfx(Sfx.TrapHit);
                End();
                return;
            }

            debuffs.Slow(0.25f); // 站在裡面會一直重新計時
            if (_tickLeft <= 0f)
            {
                _tickLeft = TickInterval;
                CombatSystem.ApplyDamage(player, _damage, _source);
            }
        }

        private void UpdateLook()
        {
            float arm = armTime > 0f ? Mathf.Clamp01(_age / armTime) : 1f;
            float fade = Mathf.Clamp01(_lifeLeft / 0.4f);
            float pulse = arm < 1f ? 0.5f : 0.85f + 0.15f * Mathf.Sin(_age * 8f);
            Color c = _drawn ? Color.white : color;
            c.a *= fade * pulse;
            if (_dropping && arm < 1f)
            {
                c.a = 0f; // 魚鉤動畫播完才換成陷阱本身
            }

            _renderer.color = c;
            if (_ring != null)
            {
                _ring.Paint(Color.white, c.a);
            }

            transform.localScale = _scale * Mathf.Lerp(0.5f, 1f, arm);
        }

        private void End()
        {
            if (!_running)
            {
                return;
            }

            _running = false;
            _active = Mathf.Max(0, _active - 1);
            transform.localScale = _scale;
            if (_release != null)
            {
                _release(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            // 換場景時直接被銷毀，數量也要扣回來
            if (_running)
            {
                _running = false;
                _active = Mathf.Max(0, _active - 1);
            }
        }
    }
}
