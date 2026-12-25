using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Boss 技能放在場上、可以打掉的東西：反向傳播的節點、勒索加密的金鑰、fork 炸彈。
    /// 放在 Enemy 圖層的觸發碰撞體，子彈、近戰與範圍技能都打得到，不會推擠玩家。
    /// </summary>
    public sealed class SkillTarget : MonoBehaviour, IDamageable
    {
        private static readonly List<SkillTarget> Targets = new List<SkillTarget>();

        private SpriteRenderer _renderer;
        private Rigidbody2D _body;
        private Color _color = Color.white;
        private float _flashLeft;
        private int _hp;

        /// <summary>被玩家打掉時觸發；技能結束自己收掉的不算。</summary>
        public event Action<SkillTarget> Broken;

        public static IReadOnlyList<SkillTarget> Active
        {
            get { return Targets; }
        }

        public bool IsAlive
        {
            get { return _hp > 0; }
        }

        public float Radius { get; private set; }

        /// <summary>當成子彈處理：清除子彈的技能可以清掉（fork 炸彈）。</summary>
        public bool CountsAsBullet { get; set; }

        public Vector2 Velocity { get; set; }

        public Vector2 Position
        {
            get { return transform.position; }
        }

        public static SkillTarget Create(string objectName, Vector2 position, float radius, int hp, Sprite sprite, Color color, float artScale = 1f)
        {
            var go = new GameObject(objectName);
            go.layer = GameLayers.Enemy;
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var target = go.AddComponent<SkillTarget>();
            target._hp = Mathf.Max(1, hp);
            target._color = color;
            target.Radius = radius;
            target._body = go.AddComponent<Rigidbody2D>();
            target._body.bodyType = RigidbodyType2D.Kinematic;
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = radius;
            circle.isTrigger = true;

            var look = new GameObject("Look");
            look.transform.SetParent(go.transform, false);
            target._renderer = look.AddComponent<SpriteRenderer>();
            target._renderer.sprite = sprite != null ? sprite : ShapeSprites.Circle;
            target._renderer.color = sprite != null ? Color.white : color;
            target._renderer.sortingOrder = 22;
            // 特效圖照設計的大小顯示，程式畫的圓依判定半徑縮放
            float size = target._renderer.sprite.bounds.size.x;
            look.transform.localScale = Vector3.one * (sprite != null ? artScale : radius * 2.4f / Mathf.Max(0.01f, size));
            if (sprite != null)
            {
                target._color = Color.white;
            }

            RingBurst.Play(position, radius * 2f, color);
            return target;
        }

        public int TakeDamage(int amount)
        {
            if (amount <= 0 || !IsAlive)
            {
                return 0;
            }

            int dealt = Mathf.Min(amount, _hp);
            _hp -= dealt;
            _flashLeft = 0.08f;
            if (_hp <= 0)
            {
                RingBurst.Play(Position, Radius * 3f, new Color(1f, 1f, 1f, 0.9f));
                AudioManager.PlaySfx(Sfx.PartBreak);
                if (Broken != null)
                {
                    Broken(this);
                }

                Destroy(gameObject);
            }

            return dealt;
        }

        /// <summary>技能結束或撞到東西，直接收掉，不算玩家打掉的。</summary>
        public void Remove()
        {
            _hp = 0;
            Destroy(gameObject);
        }

        /// <summary>清除子彈的技能：打掉範圍內算子彈的目標，回傳數量。</summary>
        public static int Purge(Vector2 center, float radius)
        {
            int count = 0;
            for (int i = Targets.Count - 1; i >= 0; i--)
            {
                SkillTarget target = Targets[i];
                if (target != null && target.IsAlive && target.CountsAsBullet &&
                    (target.Position - center).sqrMagnitude <= radius * radius)
                {
                    target.Remove();
                    count++;
                }
            }

            return count;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (Velocity.sqrMagnitude > 0.0001f)
            {
                Vector2 next = Position + Velocity * dt;
                transform.position = new Vector3(next.x, next.y, 0f);
                _body.position = next;
            }

            _flashLeft -= dt;
            _renderer.color = _flashLeft > 0f ? new Color(1f, 0.6f, 0.6f, 1f) : _color;
        }

        private void OnEnable()
        {
            Targets.Add(this);
        }

        private void OnDisable()
        {
            Targets.Remove(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Targets.Clear();
        }
    }
}
