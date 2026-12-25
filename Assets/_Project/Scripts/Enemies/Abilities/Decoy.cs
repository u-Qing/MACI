using UnityEngine;
using UnityEngine.Rendering;

namespace CyberInvasion
{
    /// <summary>
    /// 假分身（FR-4.4，SDD §3.4）：跟著本體的動作、繞著本體移動，不造成傷害，也不掉核心。
    /// 辨認方式：分身比較透明、沒有影子，Boss 的分身沒有破壞部位。被打幾下就消失。
    /// </summary>
    public class Decoy : MonoBehaviour, IDamageable
    {
        private CharacterVisual _source;
        private SpriteRenderer _body;
        private SpriteRenderer _face;
        private SortingGroup _group;
        private Rigidbody2D _rigidbody;
        private float _angle;
        private float _radius;
        private float _spin;
        private float _lifeLeft;
        private int _hp;

        public bool IsAlive
        {
            get { return gameObject.activeSelf && _hp > 0 && _source != null; }
        }

        public static Decoy Create(CharacterVisual source, float colliderRadius)
        {
            var go = new GameObject(source.name + "_Decoy");
            go.layer = GameLayers.Enemy;
            go.transform.position = source.transform.position;
            var decoy = go.AddComponent<Decoy>();
            decoy._source = source;
            decoy._rigidbody = go.AddComponent<Rigidbody2D>();
            decoy._rigidbody.bodyType = RigidbodyType2D.Kinematic;
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = colliderRadius;
            circle.isTrigger = true; // 子彈打得到，但不會推擠玩家
            decoy._group = go.AddComponent<SortingGroup>();
            decoy._body = AddLayer(go.transform, "Body", 8);
            decoy._face = AddLayer(go.transform, "Face", 9);
            go.SetActive(false);
            return decoy;
        }

        private static SpriteRenderer AddLayer(Transform parent, string layerName, int order)
        {
            var child = new GameObject(layerName);
            child.transform.SetParent(parent, false);
            var layerRenderer = child.AddComponent<SpriteRenderer>();
            layerRenderer.sortingOrder = order;
            return layerRenderer;
        }

        public void Appear(float angle, float radius, int hp, float lifetime)
        {
            _angle = angle;
            _radius = radius;
            _spin = UnityEngine.Random.value < 0.5f ? -40f : 40f;
            _hp = hp;
            _lifeLeft = lifetime;
            gameObject.SetActive(true);
            MoveTo(GoalPosition());
            Pop(1f, 0.7f, true);
        }

        public void Vanish()
        {
            if (gameObject.activeSelf)
            {
                Pop(0.8f, 0.5f, false);
                gameObject.SetActive(false);
            }
        }

        /// <summary>出現時倒著播，消失時正著播。</summary>
        private void Pop(float radius, float alpha, bool appearing)
        {
            var enemy = _source != null ? _source.GetComponent<EnemyBase>() : null;
            Color color = enemy != null ? EnemyFx.ColorOf(enemy) : new Color(0.78f, 0.61f, 1f, 1f);
            float size = Mathf.Max(1f, GetComponent<CircleCollider2D>().radius / 0.55f);
            if (SkillFx.Play("decoy_pop", transform.position, 0.4f, 0f, size, SkillFx.Above, color, null, false, appearing) == null)
            {
                RingBurst.Play(transform.position, radius, new Color(0.8f, 0.8f, 1f, alpha));
            }
        }

        /// <summary>和本體換位時使用：以新的位置重新計算環繞角度。</summary>
        public void SwapTo(Vector2 position)
        {
            _angle += 180f;
            MoveTo(position);
        }

        public int TakeDamage(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return 0;
            }

            int dealt = Mathf.Min(amount, _hp);
            _hp -= dealt;
            if (_hp <= 0)
            {
                Vanish();
            }

            return dealt;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (_source == null)
            {
                Destroy(gameObject);
                return;
            }

            _lifeLeft -= dt;
            if (_lifeLeft <= 0f)
            {
                Vanish();
                return;
            }

            _angle += _spin * dt;
            MoveTo(Vector2.MoveTowards(transform.position, GoalPosition(), 6f * dt));
        }

        private Vector2 GoalPosition()
        {
            Vector2 center = _source.transform.position;
            return Steering.ClampToWall(center, center + VectorUtil.Rotate(Vector2.right, _angle) * _radius);
        }

        private void MoveTo(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            _rigidbody.position = position;
        }

        private void LateUpdate()
        {
            if (_source == null)
            {
                return;
            }

            float alpha = 0.55f + 0.1f * Mathf.Sin(Time.time * 18f + _angle);
            Copy(_source.BodyRenderer, _body, alpha);
            Copy(_source.FaceRenderer, _face, alpha);
            _group.sortingOrder = VisualMath.SortingOrder(transform.position.y - 0.4f - CharacterVisual.ReferenceY);
        }

        private void Copy(SpriteRenderer from, SpriteRenderer to, float alpha)
        {
            if (from == null)
            {
                to.enabled = false;
                return;
            }

            to.enabled = from.enabled;
            to.sprite = from.sprite;
            to.flipX = from.flipX;
            Color c = from.color;
            to.color = new Color(c.r, c.g, c.b, alpha);
            to.transform.position = transform.position + (from.transform.position - _source.transform.position);
            to.transform.rotation = from.transform.rotation;
            to.transform.localScale = from.transform.lossyScale;
        }
    }
}
