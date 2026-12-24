using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 岔路的傳送點（第四關：岔路和 Boss 區不相鄰）。清光岔路後啟用，走進去就到會合區的入口。
    /// 圓圈用 CircleMark 畫，不需要圖片；未啟用時是暗的。
    /// </summary>
    public class RoutePortal : MonoBehaviour
    {
        private const float EnterRadius = 1.1f;

        private CircleMark _outer;
        private CircleMark _inner;
        private Transform _target;

        public bool IsActive
        {
            get { return _target != null; }
        }

        private void Start()
        {
            _outer = CircleMark.Create("PortalOuter", 4);
            _inner = CircleMark.Create("PortalInner", 4);
        }

        private void OnDestroy()
        {
            if (_outer != null)
            {
                Destroy(_outer.gameObject);
            }

            if (_inner != null)
            {
                Destroy(_inner.gameObject);
            }
        }

        public void Activate(Transform target)
        {
            _target = target;
            RingBurst.Play(transform.position, 3f, new Color(1f, 0.68f, 0.28f, 0.9f));
        }

        private void Update()
        {
            Vector2 position = transform.position;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            Color color = IsActive ? new Color(1f, 0.68f, 0.28f, 0.6f + 0.4f * wave) : new Color(0.5f, 0.5f, 0.6f, 0.25f);
            _outer.Show(position, 1.4f, color);
            _inner.Show(position, IsActive ? 0.4f + 0.8f * wave : 0.7f, color);

            PlayerController player = PlayerController.Instance;
            if (IsActive && player != null && player.IsAlive && Vector2.Distance(position, player.transform.position) <= EnterRadius)
            {
                Send(player);
            }
        }

        private void Send(PlayerController player)
        {
            Vector2 destination = _target.position;
            _target = null; // 只用一次
            RingBurst.Play(player.transform.position, 2f, Color.white);
            player.Teleport(destination);
            Camera view = Camera.main;
            CameraFollow follow = view != null ? view.GetComponent<CameraFollow>() : null;
            if (follow != null)
            {
                follow.Snap();
            }

            RingBurst.Play(destination, 2f, Color.white);
            AudioManager.PlaySfx(Sfx.Portal);
        }
    }
}
