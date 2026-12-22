using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 簡易爆散特效（不用 ParticleSystem，URP 2D 下不需要另外設材質）。
    /// sparks 往外飛並淡出（部位破壞的藍色短路火花），bits 慢慢往下飄並閃爍（數位矩陣粒子）。
    /// 由 PoolRegistry 管理，播完自動收回（TC-BRK-02）。
    /// </summary>
    public class BurstEffect : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] sparks = new SpriteRenderer[0];
        [SerializeField] private SpriteRenderer[] bits = new SpriteRenderer[0];
        [SerializeField, Min(0.05f)] private float duration = 0.7f;
        [SerializeField, Min(0f)] private float sparkSpeedMin = 3f;
        [SerializeField, Min(0f)] private float sparkSpeedMax = 8f;
        [SerializeField, Min(0f)] private float bitRadius = 0.9f;
        [SerializeField, Min(0f)] private float bitFallSpeed = 1.2f;

        private Vector2[] _sparkVelocity = new Vector2[0];
        private Color[] _sparkColor = new Color[0];
        private Color[] _bitColor = new Color[0];
        private Vector3[] _sparkScale = new Vector3[0];
        private float _time;
        private bool _playing;
        private System.Action<BurstEffect> _release;

        /// <summary>在 position 播放 prefab 的特效。</summary>
        public static void Play(BurstEffect prefab, Vector2 position)
        {
            if (prefab == null)
            {
                return;
            }

            System.Action<BurstEffect> release;
            BurstEffect effect = PoolRegistry.Get(prefab, out release, 6);
            effect.Begin(position, release);
        }

        private void Awake()
        {
            _sparkVelocity = new Vector2[sparks.Length];
            _sparkColor = new Color[sparks.Length];
            _sparkScale = new Vector3[sparks.Length];
            for (int i = 0; i < sparks.Length; i++)
            {
                _sparkColor[i] = sparks[i] != null ? sparks[i].color : Color.white;
                _sparkScale[i] = sparks[i] != null ? sparks[i].transform.localScale : Vector3.one;
            }

            _bitColor = new Color[bits.Length];
            for (int i = 0; i < bits.Length; i++)
            {
                _bitColor[i] = bits[i] != null ? bits[i].color : Color.white;
            }
        }

        public void Begin(Vector2 position, System.Action<BurstEffect> release)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            _release = release;
            _time = 0f;
            _playing = true;

            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i] == null)
                {
                    continue;
                }

                float angle = UnityEngine.Random.Range(0f, 360f);
                float speed = UnityEngine.Random.Range(sparkSpeedMin, sparkSpeedMax);
                _sparkVelocity[i] = VectorUtil.Rotate(Vector2.right, angle) * speed;
                Transform t = sparks[i].transform;
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.Euler(0f, 0f, angle);
                t.localScale = _sparkScale[i];
                sparks[i].color = _sparkColor[i];
            }

            for (int i = 0; i < bits.Length; i++)
            {
                if (bits[i] == null)
                {
                    continue;
                }

                Vector2 offset = UnityEngine.Random.insideUnitCircle * bitRadius;
                bits[i].transform.localPosition = new Vector3(offset.x, offset.y, 0f);
                bits[i].color = _bitColor[i];
            }
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _time += dt;
            float t = Mathf.Clamp01(_time / duration);
            float fade = 1f - t;

            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i] == null)
                {
                    continue;
                }

                Transform st = sparks[i].transform;
                st.localPosition += (Vector3)(_sparkVelocity[i] * dt);
                _sparkVelocity[i] *= Mathf.Clamp01(1f - 4f * dt);
                Color c = _sparkColor[i];
                c.a *= fade;
                sparks[i].color = c;
            }

            for (int i = 0; i < bits.Length; i++)
            {
                if (bits[i] == null)
                {
                    continue;
                }

                Transform bt = bits[i].transform;
                bt.localPosition += Vector3.down * (bitFallSpeed * dt);
                Color c = _bitColor[i];
                bool on = Mathf.Repeat(_time * 12f + i * 0.37f, 1f) > 0.35f;
                c.a *= on ? fade : fade * 0.2f;
                bits[i].color = c;
            }

            if (_time >= duration)
            {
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
        }

        private void OnDisable()
        {
            _playing = false;
        }
    }
}
