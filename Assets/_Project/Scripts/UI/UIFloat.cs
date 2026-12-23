using UnityEngine;

namespace CyberInvasion
{
    /// <summary>介面圖片緩慢上下飄動（主選單的角色）。用實際時間，不受 timeScale 影響。</summary>
    public class UIFloat : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float amplitude = 10f;
        [SerializeField, Min(0f)] private float speed = 1f;
        [SerializeField] private float phase;

        private RectTransform _rect;
        private Vector2 _origin;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _origin = _rect.anchoredPosition;
        }

        private void Update()
        {
            _rect.anchoredPosition = _origin + new Vector2(0f, Mathf.Sin(Time.unscaledTime * speed + phase) * amplitude);
        }
    }
}
