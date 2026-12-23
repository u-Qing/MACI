using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>場景中的直線標示：雷射預兆、雷射本體、衝刺路徑。由使用它的怪物建立與銷毀。</summary>
    public sealed class BeamLine : MonoBehaviour
    {
        private static Sprite _white;
        private SpriteRenderer _renderer;

        public static BeamLine Create(string objectName, int sortingOrder)
        {
            if (_white == null)
            {
                Texture2D texture = Texture2D.whiteTexture;
                _white = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0f, 0.5f), texture.height);
            }

            var go = new GameObject(objectName);
            var line = go.AddComponent<BeamLine>();
            line._renderer = go.AddComponent<SpriteRenderer>();
            line._renderer.sprite = _white;
            line._renderer.sortingOrder = sortingOrder;
            line._renderer.enabled = false;
            return line;
        }

        public void Show(Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 delta = to - from;
            transform.position = new Vector3(from.x, from.y, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, VectorUtil.Angle(delta));
            transform.localScale = new Vector3(delta.magnitude, width, 1f);
            _renderer.color = color;
            _renderer.enabled = true;
        }

        public void Hide()
        {
            _renderer.enabled = false;
        }
    }

    /// <summary>場景中的圓圈標示：爆炸範圍預兆。</summary>
    public sealed class CircleMark : MonoBehaviour
    {
        private SpriteRenderer _renderer;

        public static CircleMark Create(string objectName, int sortingOrder)
        {
            var go = new GameObject(objectName);
            var mark = go.AddComponent<CircleMark>();
            mark._renderer = go.AddComponent<SpriteRenderer>();
            mark._renderer.sprite = RingEffect.RingSprite;
            mark._renderer.sortingOrder = sortingOrder;
            mark._renderer.enabled = false;
            return mark;
        }

        public void Show(Vector2 center, float radius, Color color)
        {
            transform.position = new Vector3(center.x, center.y, 0f);
            transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            _renderer.color = color;
            _renderer.enabled = true;
        }

        public void Hide()
        {
            _renderer.enabled = false;
        }
    }

    /// <summary>擴散光圈的共用池（爆炸、換位、分身消失）。</summary>
    public static class RingBurst
    {
        private const int Capacity = 12;
        private static readonly List<RingEffect> Rings = new List<RingEffect>();
        private static int _next;

        public static void Play(Vector2 position, float radius, Color color)
        {
            Rings.RemoveAll(item => item == null); // 換場景後舊的已被銷毀
            RingEffect ring;
            if (Rings.Count < Capacity)
            {
                ring = RingEffect.Create("RingBurst", 20);
                Rings.Add(ring);
            }
            else
            {
                _next = (_next + 1) % Rings.Count;
                ring = Rings[_next];
            }

            ring.Play(position, radius, color);
        }
    }
}
