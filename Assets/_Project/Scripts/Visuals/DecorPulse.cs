using UnityEngine;

namespace CyberInvasion
{
    /// <summary>場景裝飾的燈光緩慢明暗（牆面螢幕、地面線路）。只改透明度，沒有碰撞，不影響玩法；看不到時不更新。</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DecorPulse : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float minAlpha = 0.6f;
        [SerializeField, Min(0.1f)] private float period = 3f;

        private SpriteRenderer _renderer;
        private Color _color;
        private float _phase;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _color = _renderer.color;
            Vector3 p = transform.position;
            _phase = Mathf.Repeat(p.x * 0.37f + p.y * 0.61f, 1f); // 每個錯開，不會一起閃
        }

        private void Update()
        {
            if (!_renderer.isVisible)
            {
                return;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin((Time.time / period + _phase) * 2f * Mathf.PI);
            Color c = _color;
            c.a *= Mathf.Lerp(minAlpha, 1f, wave);
            _renderer.color = c;
        }
    }
}
