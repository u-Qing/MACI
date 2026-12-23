using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 畫面震動（FR-9.2）。偏移只存在於「LateUpdate 之後到下一次 Update 之前」：
    /// 每個 Update 最先執行（-200，早於 CameraFollow 的 -100），先把上一次的偏移拿掉，
    /// 所以攝影機跟隨、瞄準與準星都用沒有震動的位置計算，FR-2.2 的精度不受影響。
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class CameraShake : MonoBehaviour
    {
        public const float MaxAmplitude = 0.35f;
        private const float Frequency = 24f;

        private static CameraShake _instance;

        private Vector3 _applied;
        private float _amplitude;
        private float _duration;
        private float _left;
        private float _seed;

        /// <param name="amplitude">最大位移（世界單位，畫面高度是 14）。</param>
        public static void Shake(float amplitude, float seconds)
        {
            if (_instance != null && FeelSettings.Enabled)
            {
                _instance.Begin(amplitude, seconds);
            }
        }

        /// <summary>某個時間點的位移。left 為剩餘秒數，越接近結束越小。</summary>
        public static Vector2 Offset(float amplitude, float left, float duration, float seed)
        {
            if (left <= 0f || duration <= 0f || amplitude <= 0f)
            {
                return Vector2.zero;
            }

            float fade = Mathf.Clamp01(left / duration);
            float time = (duration - left) * Frequency;
            float x = Mathf.Clamp01(Mathf.PerlinNoise(seed, time)) * 2f - 1f;
            float y = Mathf.Clamp01(Mathf.PerlinNoise(seed + 37f, time)) * 2f - 1f;
            return new Vector2(x, y) * (Mathf.Min(amplitude, MaxAmplitude) * fade * fade);
        }

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void OnDisable()
        {
            Restore();
        }

        private void Begin(float amplitude, float seconds)
        {
            float current = _duration > 0f ? _amplitude * Mathf.Clamp01(_left / _duration) : 0f;
            if (amplitude < current)
            {
                return; // 正在震更大的，小的忽略
            }

            _amplitude = amplitude;
            _duration = Mathf.Max(0.02f, seconds);
            _left = _duration;
            _seed = Random.Range(0f, 100f);
        }

        private void Restore()
        {
            transform.position -= _applied;
            _applied = Vector3.zero;
        }

        private void Update()
        {
            Restore();
        }

        private void LateUpdate()
        {
            if (_left <= 0f || Time.timeScale <= 0f)
            {
                return; // 暫停與結算時畫面不動
            }

            _left -= Time.unscaledDeltaTime;
            Vector2 offset = Offset(_amplitude, _left, _duration, _seed);
            _applied = new Vector3(offset.x, offset.y, 0f);
            transform.position += _applied;
        }
    }
}
