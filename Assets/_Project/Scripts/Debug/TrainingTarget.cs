using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 測試靶（TC-AIM-02）：不會死，統計命中數、平均射速與每發傷害並寫到 Console。
    /// 停火超過 1 秒後重新計算。正式怪物（T10）完成後可以刪掉。
    /// </summary>
    public class TrainingTarget : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private int reportEvery = 10;

        private SpriteRenderer _renderer;
        private Color _baseColor = Color.white;
        private float _flashLeft;
        private int _hits;
        private int _totalDamage;
        private float _firstHitTime;
        private float _lastHitTime = -999f;

        public bool IsAlive
        {
            get { return true; }
        }

        private void Awake()
        {
            _renderer = GetComponentInChildren<SpriteRenderer>();
            if (_renderer != null)
            {
                _baseColor = _renderer.color;
            }
        }

        public int TakeDamage(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            float now = Time.time;
            if (now - _lastHitTime > 1f)
            {
                _hits = 0;
                _totalDamage = 0;
                _firstHitTime = now;
            }

            _lastHitTime = now;
            _hits++;
            _totalDamage += amount;
            _flashLeft = 0.06f;

            if (_hits % reportEvery == 0)
            {
                float elapsed = now - _firstHitTime;
                float rate = elapsed > 0f ? (_hits - 1) / elapsed : 0f;
                Debug.Log(string.Format(
                    "[靶] 命中 {0} 發，用時 {1:F2} 秒，平均 {2:F2} 發/秒，每發 {3} 傷害（TC-AIM-02：應為 4 發/秒、10 傷害）",
                    _hits, elapsed, rate, amount));
            }

            return amount;
        }

        private void Update()
        {
            if (_renderer == null || _flashLeft <= 0f)
            {
                return;
            }

            _flashLeft -= Time.deltaTime;
            _renderer.color = _flashLeft > 0f ? Color.white : _baseColor;
        }
    }
}
