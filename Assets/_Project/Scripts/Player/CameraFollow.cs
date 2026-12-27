using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 攝影機跟隨（規格補充 C）。執行順序 -100，在 Update 移動，
    /// 玩家的瞄準與射擊在之後才計算，所以邊移動邊射擊時準星與彈道仍一致（TC-AIM-01）。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("0 = 完全貼住目標；數值越大越平滑。")]
        [SerializeField, Min(0f)] private float smoothTime = 0.08f;
        [SerializeField] private Vector2 offset = Vector2.zero;

        private Vector3 _velocity;

        public Transform Target
        {
            get { return target; }
            set
            {
                target = value;
                Snap();
            }
        }

        private void Start()
        {
            if (target == null && PlayerController.Instance != null)
            {
                target = PlayerController.Instance.transform;
            }

            Snap();
        }

        private void Update()
        {
            if (target == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            Vector3 goal = Goal();
            transform.position = smoothTime <= 0f
                ? goal
                : Vector3.SmoothDamp(transform.position, goal, ref _velocity, smoothTime, Mathf.Infinity, dt);
        }

        /// <summary>立刻移到目標位置。</summary>
        public void Snap()
        {
            if (target == null)
            {
                return;
            }

            transform.position = Goal();
            _velocity = Vector3.zero;
        }

        private Vector3 Goal()
        {
            Vector3 p = target.position;
            return new Vector3(p.x + offset.x, p.y + offset.y + NorthView.Shift(p), transform.position.z);
        }
    }
}
