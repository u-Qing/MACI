using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 幻影「後門」留下的分身：存在期間小怪會追分身，時間到就爆炸。玩家可以和它交換位置一次。
    /// </summary>
    internal sealed class KitClone : MonoBehaviour
    {
        private static readonly Color Tint = new Color(0.78f, 0.61f, 1f, 0.72f);

        private SpriteRenderer _renderer;
        private Action<Vector2> _burst;
        private float _left;
        private bool _swapped;

        public Vector2 Position
        {
            get { return transform.position; }
        }

        public bool CanSwap
        {
            get { return !_swapped && _left > 0f; }
        }

        /// <param name="pose">分身的姿勢；沒有動作總圖時為 null，用玩家目前的圖。</param>
        public static KitClone Create(SpriteRenderer look, Sprite pose, Vector2 position, float seconds, Action<Vector2> burst)
        {
            var go = new GameObject("KitClone");
            var clone = go.AddComponent<KitClone>();
            clone._renderer = go.AddComponent<SpriteRenderer>();
            clone._renderer.sortingOrder = 4;
            clone._renderer.color = Tint;
            if (look != null)
            {
                clone._renderer.sprite = pose != null ? pose : look.sprite;
                clone._renderer.flipX = look.flipX;
                go.transform.localScale = look.transform.lossyScale;
            }

            clone._left = seconds;
            clone._burst = burst;
            clone.MoveTo(position);
            return clone;
        }

        /// <summary>玩家換到分身的位置，分身移到玩家原本的位置。</summary>
        public void Swap(Vector2 position)
        {
            _swapped = true;
            MoveTo(position);
        }

        private void MoveTo(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            Lure.Set(position, _left);
        }

        private void Update()
        {
            _left -= Time.deltaTime;
            Color color = Tint;
            color.a = Tint.a * (0.75f + 0.25f * Mathf.Sin(Time.time * 18f));
            _renderer.color = color;
            if (_left > 0f)
            {
                return;
            }

            Lure.Clear();
            _burst(transform.position);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 破壁者的「防火門」：立在原地擋下敵方子彈，擋到耐久用完或時間到。解鎖「反彈」後，每擋兩發彈回一發。
    /// </summary>
    internal sealed class KitDoor : MonoBehaviour
    {
        private const float HalfLength = 1.55f;
        private const float HalfThickness = 0.45f;

        private readonly System.Collections.Generic.List<Projectile> _bullets = new System.Collections.Generic.List<Projectile>();
        private SpriteRenderer _renderer;
        private Vector2 _normal;
        private Action<Vector2, Vector2> _reflect;
        private float _left;
        private int _durability;
        private int _blocked;
        private float _flash;

        /// <param name="normal">門面對的方向。</param>
        /// <param name="reflect">彈回一發：位置與方向；沒有解鎖時為 null。</param>
        public static KitDoor Create(Vector2 position, Vector2 normal, int durability, float seconds, Action<Vector2, Vector2> reflect)
        {
            var go = new GameObject("KitDoor");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, VectorUtil.Angle(normal));
            var door = go.AddComponent<KitDoor>();
            door._renderer = go.AddComponent<SpriteRenderer>();
            door._renderer.sprite = KitFx.Load("breaker_door");
            door._renderer.sortingOrder = 12;
            door._normal = normal.normalized;
            door._durability = durability;
            door._left = seconds;
            door._reflect = reflect;
            return door;
        }

        /// <summary>offset 是子彈相對於門中心的位置（純計算）。</summary>
        public static bool Covers(Vector2 offset, Vector2 normal, float reach)
        {
            float depth = Vector2.Dot(offset, normal);
            float side = Vector2.Dot(offset, new Vector2(-normal.y, normal.x));
            return Mathf.Abs(depth) <= HalfThickness + reach && Mathf.Abs(side) <= HalfLength;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _left -= dt;
            _flash = Mathf.Max(0f, _flash - dt * 6f);
            BulletQuery.Collect(_bullets);
            foreach (Projectile bullet in _bullets)
            {
                Vector2 offset = (Vector2)bullet.transform.position - (Vector2)transform.position;
                if (_durability <= 0 || !Covers(offset, _normal, bullet.Speed * dt * 0.5f))
                {
                    continue;
                }

                Block(bullet);
            }

            float health = Mathf.Clamp01(_left / 0.5f);
            _renderer.color = Color.Lerp(new Color(1f, 1f, 1f, 0.9f * health), Color.white, _flash);
            if (_left <= 0f || _durability <= 0)
            {
                RingBurst.Play(transform.position, 1.6f, new Color(1f, 0.6f, 0.24f, 0.8f));
                Destroy(gameObject);
            }
        }

        private void Block(Projectile bullet)
        {
            _durability -= Mathf.Max(1, bullet.Damage);
            _blocked++;
            _flash = 1f;
            Vector2 position = bullet.transform.position;
            Vector2 back = -bullet.Direction;
            bullet.Despawn();
            if (_reflect != null && _blocked % 2 == 0)
            {
                _reflect(position, back);
            }
        }
    }
}
