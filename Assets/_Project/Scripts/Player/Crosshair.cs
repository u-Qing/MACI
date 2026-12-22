using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 準星：跟著滑鼠的世界座標（FR-2.2）。遊戲中隱藏系統游標，暫停或選單時顯示游標、隱藏準星。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Crosshair : MonoBehaviour
    {
        [SerializeField] private bool hideSystemCursor = true;

        private SpriteRenderer _renderer;
        private GameStateManager _subscribed;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            _subscribed = GameStateManager.Instance;
            if (_subscribed != null)
            {
                _subscribed.OnStateChanged += HandleState;
            }
        }

        private void OnDisable()
        {
            if (_subscribed != null)
            {
                _subscribed.OnStateChanged -= HandleState;
                _subscribed = null;
            }

            Cursor.visible = true;
        }

        private void Start()
        {
            HandleState(GameStateManager.Instance != null ? GameStateManager.Instance.State : GameState.Gameplay);
        }

        private void Update()
        {
            InputHandler input = InputHandler.Instance;
            if (input == null)
            {
                return;
            }

            Vector2 aim = input.AimWorld;
            transform.position = new Vector3(aim.x, aim.y, 0f);
        }

        private void HandleState(GameState state)
        {
            bool playing = state == GameState.Gameplay;
            _renderer.enabled = playing;
            if (hideSystemCursor)
            {
                Cursor.visible = !playing;
            }
        }
    }
}
