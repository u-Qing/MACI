using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>角色技能的圖片特效（Resources/Fx）：出現後淡出，共用池子。缺圖時不顯示，不影響判定。</summary>
    internal sealed class KitFx : MonoBehaviour
    {
        private const int Capacity = 24;
        private static readonly List<KitFx> Pool = new List<KitFx>();
        private static int _next;

        private SpriteRenderer _renderer;
        private float _age;
        private float _seconds;
        private float _scale;
        private float _grow;

        public static Sprite Load(string file)
        {
            return Resources.Load<Sprite>("Fx/" + file);
        }

        /// <param name="scale">圖原本是 4 單位寬。</param>
        /// <param name="grow">播放期間再放大多少比例。</param>
        public static void Play(string file, Vector2 position, float angle, float scale, float seconds, float grow = 0.12f, bool flip = false)
        {
            Sprite sprite = Load(file);
            if (sprite == null)
            {
                return;
            }

            KitFx effect = Next();
            effect.transform.position = new Vector3(position.x, position.y, 0f);
            effect.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            effect._renderer.sprite = sprite;
            effect._renderer.flipY = flip;
            effect._renderer.enabled = true;
            effect._age = 0f;
            effect._seconds = Mathf.Max(0.02f, seconds);
            effect._scale = scale;
            effect._grow = grow;
            effect.Apply();
        }

        private static KitFx Next()
        {
            Pool.RemoveAll(item => item == null); // 換場景後舊的已被銷毀
            if (Pool.Count < Capacity)
            {
                var go = new GameObject("KitFx");
                var created = go.AddComponent<KitFx>();
                created._renderer = go.AddComponent<SpriteRenderer>();
                created._renderer.sortingOrder = 21;
                Pool.Add(created);
                return created;
            }

            _next = (_next + 1) % Pool.Count;
            return Pool[_next];
        }

        private void Update()
        {
            if (!_renderer.enabled)
            {
                return;
            }

            _age += Time.deltaTime;
            if (_age >= _seconds)
            {
                _renderer.enabled = false;
                return;
            }

            Apply();
        }

        private void Apply()
        {
            float t = _age / _seconds;
            float size = _scale * (1f + _grow * t);
            transform.localScale = new Vector3(size, size, 1f);
            _renderer.color = new Color(1f, 1f, 1f, 1f - t * t);
        }
    }

    /// <summary>
    /// 留在地面一段時間的範圍（權限接管、小接管場、裂縫）：每隔 interval 秒呼叫一次 tick，時間到自己銷毀。
    /// </summary>
    internal sealed class KitArea : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Action<Vector2> _tick;
        private float _left;
        private float _interval;
        private float _wait;
        private float _spin;
        private float _alpha;

        /// <param name="artRadius">圖中圓圈的半徑（單位），用來換算倍率。</param>
        public static KitArea Create(string file, Vector2 center, float radius, float artRadius, float seconds, float interval, float spin,
            Color fallback, Action<Vector2> tick)
        {
            var go = new GameObject("KitArea_" + file);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var area = go.AddComponent<KitArea>();
            area._renderer = go.AddComponent<SpriteRenderer>();
            area._renderer.sortingOrder = 2; // 在角色腳下
            Sprite sprite = KitFx.Load(file);
            float size = sprite != null ? radius / artRadius : radius * 2f; // 光圈的直徑是 1 單位
            area._renderer.sprite = sprite != null ? sprite : RingEffect.RingSprite;
            area._renderer.color = sprite != null ? Color.white : fallback;
            area._alpha = area._renderer.color.a;
            go.transform.localScale = new Vector3(size, size, 1f);
            area._left = seconds;
            area._interval = interval;
            area._spin = spin;
            area._tick = tick;
            return area;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _left -= dt;
            _wait -= dt;
            if (_wait <= 0f)
            {
                _wait += _interval;
                _tick(transform.position);
            }

            transform.Rotate(0f, 0f, _spin * dt);
            Color color = _renderer.color;
            color.a = _alpha * Mathf.Clamp01(_left / 0.4f);
            _renderer.color = color;
            if (_left <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }

    /// <summary>跟在目標身上的標記（鎖定、日誌追蹤）：畫在最上層，隔著掩體也看得到。目標消失就跟著消失。</summary>
    internal sealed class KitMark : MonoBehaviour
    {
        private Component _target;
        private SpriteRenderer _renderer;
        private float _left;
        private float _spin;
        private float _height;

        /// <param name="height">在目標上方多高。</param>
        public static KitMark Attach(IDamageable target, string file, float scale, float seconds, float spin, float height, Color fallback)
        {
            var go = new GameObject("KitMark_" + file);
            var mark = go.AddComponent<KitMark>();
            mark._target = target as Component;
            mark._renderer = go.AddComponent<SpriteRenderer>();
            mark._renderer.sortingOrder = 118;
            Sprite sprite = KitFx.Load(file);
            mark._renderer.sprite = sprite != null ? sprite : RingEffect.RingSprite;
            mark._renderer.color = sprite != null ? Color.white : fallback;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            mark._left = seconds;
            mark._spin = spin;
            mark._height = height;
            mark.Follow();
            return mark;
        }

        public void Remove()
        {
            _left = 0f;
        }

        private void LateUpdate()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f || !KitHits.Alive(_target as IDamageable))
            {
                Destroy(gameObject);
                return;
            }

            Follow();
        }

        private void Follow()
        {
            if (_target != null)
            {
                Vector3 position = _target.transform.position;
                transform.position = new Vector3(position.x, position.y + _height, 0f);
                transform.Rotate(0f, 0f, _spin * Time.deltaTime);
            }
        }
    }
}
