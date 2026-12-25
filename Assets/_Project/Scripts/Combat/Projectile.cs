using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>掛在子彈 prefab 上的命中附加效果（例如干擾技能冷卻）。dealt 為實際扣血，0 表示被無敵或護盾擋下。</summary>
    public interface IHitEffect
    {
        void OnHit(IDamageable target, int dealt);
    }

    /// <summary>
    /// 子彈（玩家光束、怪物彈幕共用）。每幀用 CircleCast 掃過這一幀的移動路徑，高速也不會穿牆。
    /// 能打到哪些圖層由 Layer Collision Matrix 決定：PlayerBullet 打 Enemy、Environment；
    /// EnemyBullet 打 Player、Environment。子彈本身沒有碰撞體，所以彈幕互相穿透。
    /// 由 ObjectPool 管理：命中或時間到就呼叫 release 收回。
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];
        private static readonly List<Projectile> HostileBullets = new List<Projectile>();

        [SerializeField, Min(0.01f)] private float radius = 0.12f;

        private Vector2 _direction = Vector2.right;
        private float _speed;
        private int _damage;
        private float _lifeLeft;
        private Transform _owner;
        private Action<Projectile> _release;
        private ContactFilter2D _filter;
        private bool _flying;
        private IHitEffect _hitEffect;
        private Vector3 _baseScale = Vector3.one;
        private float _size = 1f;
        private int _pierceLeft;
        private readonly List<Transform> _pierced = new List<Transform>(); // 打穿過的，不會再打一次
        private RunShot _shot;
        private DamageSource _source;
        private SpriteRenderer _renderer;
        private IShotRules _rules;
        private KitShot _kitShot;
        private bool _listed;

        /// <summary>場上的敵方子彈（BulletQuery 用）；走訪時不要收回子彈，先複製一份。</summary>
        internal static IReadOnlyList<Projectile> Hostile
        {
            get { return HostileBullets; }
        }

        public int Damage
        {
            get { return _damage; }
        }

        public Vector2 Direction
        {
            get { return _direction; }
        }

        public float Speed
        {
            get { return _speed; }
        }

        public bool IsFlying
        {
            get { return _flying; }
        }

        private void Awake()
        {
            _hitEffect = GetComponent<IHitEffect>();
            _baseScale = transform.localScale;
            _renderer = GetComponentInChildren<SpriteRenderer>(true);
        }

        /// <param name="owner">發射者，路徑上碰到自己的碰撞體會略過。</param>
        /// <param name="release">收回方法（通常是 pool.Release）；null 時直接停用。</param>
        public void Launch(Vector2 position, Vector2 direction, float speed, int damage, float lifetime,
            Transform owner, Action<Projectile> release)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            _speed = Mathf.Max(0f, speed);
            _damage = damage;
            _lifeLeft = lifetime;
            _owner = owner;
            _release = release;

            transform.position = new Vector3(position.x, position.y, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, VectorUtil.Angle(_direction));

            _filter = new ContactFilter2D();
            _filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
            _filter.useTriggers = true;
            _flying = true;
            _pierced.Clear();
            // 發射時就記下來：子彈打中時，發射的怪物可能已經被擊敗
            _source = gameObject.layer == GameLayers.EnemyBullet ? DamageSource.From(owner, DamageWay.Bullet) : default(DamageSource);
            _shot = null;
            _rules = null;
            _kitShot = null;
            Enhance(1f, 0);
            if (!_listed && gameObject.layer == GameLayers.EnemyBullet)
            {
                _listed = true;
                HostileBullets.Add(this);
            }
        }

        /// <summary>發射後呼叫：由角色決定這一發的傷害加成、轉向與穿透（FR-12）。</summary>
        internal void Assign(IShotRules rules, KitShot shot)
        {
            _rules = rules;
            _kitShot = shot;
        }

        /// <summary>飛行途中改變方向（追蹤用）。</summary>
        internal void Turn(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
            {
                _direction = direction.normalized;
                transform.rotation = Quaternion.Euler(0f, 0f, VectorUtil.Angle(_direction));
            }
        }

        /// <summary>發射後呼叫：這一發的結果要記進命中率（FR-10.6）。穿透時只算第一次命中。</summary>
        public void Track(RunShot shot)
        {
            _shot = shot;
        }

        /// <summary>換成玩家選的子彈外觀（FR-10.21）；null 時不變。</summary>
        public void Dress(Sprite sprite)
        {
            if (sprite != null && _renderer != null)
            {
                _renderer.sprite = sprite;
            }
        }

        /// <summary>飛行中改變方向（擺動、轉彎的子彈）。</summary>
        public void Steer(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
            {
                _direction = direction.normalized;
                transform.rotation = Quaternion.Euler(0f, 0f, VectorUtil.Angle(_direction));
            }
        }

        /// <summary>飛行中改變速度；0 為停在原地，仍然會打到碰上來的玩家。</summary>
        public void SetSpeed(float speed)
        {
            _speed = Mathf.Max(0f, speed);
        }

        private void Resolve(bool hit)
        {
            if (_shot != null)
            {
                _shot.Resolve(hit);
                _shot = null;
            }
        }

        /// <summary>發射後套用玩家這一場的強化（FR-10.2）。</summary>
        /// <param name="size">大小與判定半徑的倍率。</param>
        /// <param name="pierce">可以打穿幾隻小怪；Boss、護盾與掩體打不穿。</param>
        public void Enhance(float size, int pierce)
        {
            _pierceLeft = Mathf.Max(0, pierce);
            if (!Mathf.Approximately(_size, size))
            {
                _size = Mathf.Max(0.1f, size);
                transform.localScale = _baseScale * _size;
            }
        }

        private void Update()
        {
            if (!_flying)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (_rules != null)
            {
                _rules.Fly(this, _kitShot, dt);
            }

            Vector2 origin = transform.position;
            float distance = _speed * dt;
            int count = Physics2D.CircleCast(origin, radius * _size, _direction, _filter, Hits, distance);

            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider2D other = Hits[i].collider;
                if (other == null || IsOwner(other) || WasPierced(other))
                {
                    continue;
                }

                if (Hits[i].distance < bestDistance)
                {
                    bestDistance = Hits[i].distance;
                    best = i;
                }
            }

            if (best >= 0)
            {
                Hit(Hits[best].collider, origin + _direction * Hits[best].distance);
                return;
            }

            transform.position = origin + _direction * distance;
            _lifeLeft -= dt;
            if (_lifeLeft <= 0f)
            {
                Resolve(false);
                Despawn();
            }
        }

        private bool IsOwner(Collider2D other)
        {
            return _owner != null && other.transform.IsChildOf(_owner);
        }

        private bool WasPierced(Collider2D other)
        {
            foreach (Transform target in _pierced)
            {
                if (target != null && other.transform.IsChildOf(target))
                {
                    return true;
                }
            }

            return false;
        }

        private void Hit(Collider2D other, Vector2 point)
        {
            transform.position = new Vector3(point.x, point.y, 0f);
            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                int amount = _rules != null ? _rules.Damage(target, _damage, _kitShot) : _damage;
                int dealt = CombatSystem.ApplyDamage(target, amount, _source);
                Resolve(dealt > 0);
                if (_hitEffect != null)
                {
                    _hitEffect.OnHit(target, dealt);
                }

                if (_rules != null)
                {
                    _rules.AfterHit(target, dealt, _kitShot);
                    if (_rules.PassThrough(target, _kitShot))
                    {
                        _pierced.Add(((Component)target).transform);
                        return; // 從命中的位置繼續飛
                    }
                }

                var enemy = target as EnemyBase;
                if (_pierceLeft > 0 && dealt > 0 && enemy != null)
                {
                    _pierceLeft--;
                    _pierced.Add(enemy.transform);
                    return; // 打穿後從命中的位置繼續飛
                }
            }

            Resolve(false); // 打到掩體；已經記過的不會重複
            Despawn();
        }

        public void Despawn()
        {
            if (!_flying)
            {
                return;
            }

            _flying = false;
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
            _flying = false;
            if (_listed)
            {
                _listed = false;
                HostileBullets.Remove(this);
            }
        }
    }
}
