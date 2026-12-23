using UnityEngine;

namespace CyberInvasion
{
    /// <summary>怪物死亡的殘影：白色剪影往左右拉開、上下壓扁後消失（像關掉螢幕）。由 PoolRegistry 管理。</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DeathGhost : MonoBehaviour
    {
        [SerializeField, Min(0.02f)] private float duration = 0.18f;

        private SpriteRenderer _renderer;
        private Vector3 _scale = Vector3.one;
        private float _time;
        private bool _playing;
        private System.Action<DeathGhost> _release;

        /// <summary>在 source（怪物的閃白圖層）的位置播放。</summary>
        public static void Play(DeathGhost prefab, SpriteRenderer source)
        {
            if (prefab == null || source == null)
            {
                return;
            }

            System.Action<DeathGhost> release;
            DeathGhost ghost = PoolRegistry.Get(prefab, out release, 10);
            ghost.Begin(source, release);
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void Begin(SpriteRenderer source, System.Action<DeathGhost> release)
        {
            _release = release;
            _renderer.sprite = source.sprite;
            _renderer.flipX = source.flipX;
            transform.position = source.transform.position;
            _scale = source.transform.lossyScale;
            _time = 0f;
            _playing = true;
            Apply(0f);
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            _time += Time.deltaTime;
            Apply(Mathf.Clamp01(_time / duration));
            if (_time < duration)
            {
                return;
            }

            _playing = false;
            if (_release != null)
            {
                _release(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void Apply(float t)
        {
            float ease = t * t;
            transform.localScale = new Vector3(_scale.x * (1f + 0.6f * ease), _scale.y * Mathf.Lerp(1f, 0.03f, ease), 1f);
            _renderer.color = new Color(1f, 1f, 1f, 0.95f - 0.35f * t);
        }

        private void OnDisable()
        {
            _playing = false;
        }
    }
}
