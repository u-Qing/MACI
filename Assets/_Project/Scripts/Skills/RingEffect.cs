using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 擴散光圈（衝擊波的視覺）：從小擴大到指定半徑並淡出。
    /// 不需要美術資源：沒有指定 Sprite 時用程式產生的圓環貼圖。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class RingEffect : MonoBehaviour
    {
        private static Sprite _ringSprite;

        [SerializeField, Min(0.05f)] private float duration = 0.3f;

        private SpriteRenderer _renderer;
        private Color _color = Color.cyan;
        private float _radius = 3f;
        private float _time;
        private bool _playing;

        /// <summary>程式產生的圓環（直徑 1 單位），玩家護盾與衝擊波共用。</summary>
        public static Sprite RingSprite
        {
            get
            {
                if (_ringSprite == null)
                {
                    _ringSprite = CreateRing(128, 0.12f);
                }

                return _ringSprite;
            }
        }

        /// <summary>在場景中建立一個光圈物件（沒有 prefab 時用）。</summary>
        public static RingEffect Create(string objectName, int sortingOrder)
        {
            var go = new GameObject(objectName);
            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = RingSprite;
            spriteRenderer.sortingOrder = sortingOrder;
            spriteRenderer.enabled = false;
            return go.AddComponent<RingEffect>();
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer.sprite == null)
            {
                _renderer.sprite = RingSprite;
            }

            _renderer.enabled = false;
        }

        public void Play(Vector2 position, float radius, Color color)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            _radius = Mathf.Max(0.1f, radius);
            _color = color;
            _time = 0f;
            _playing = true;
            _renderer.enabled = true;
            Apply(0f);
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            _time += Time.deltaTime;
            float t = Mathf.Clamp01(_time / duration);
            Apply(t);
            if (t >= 1f)
            {
                _playing = false;
                _renderer.enabled = false;
            }
        }

        private void Apply(float t)
        {
            float eased = 1f - (1f - t) * (1f - t);
            float diameter = Mathf.Lerp(0.3f, _radius * 2f, eased);
            transform.localScale = new Vector3(diameter, diameter, 1f);
            Color c = _color;
            c.a = _color.a * (1f - t);
            _renderer.color = c;
        }

        private static Sprite CreateRing(int size, float thickness)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            float center = (size - 1) * 0.5f;
            float outer = size * 0.5f;
            float inner = outer * (1f - thickness * 2f);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    float edgeOuter = Mathf.Clamp01(outer - distance);
                    float edgeInner = Mathf.Clamp01(distance - inner);
                    float alpha = Mathf.Min(edgeOuter, edgeInner);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
