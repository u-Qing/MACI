using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 暫停選單（FR-8、規格補充 G）：繼續／重新開始／返回關卡選擇。
    /// 只在 GameState.Pause 時顯示；按鈕不受 timeScale 影響。
    /// panel 要放在子物件，這個元件本身保持啟用，才收得到狀態變化。
    /// 「重新開始」與「返回關卡選擇」視同失敗：未結算的拾取由 ResourceSystem（T14）在場景切換時丟棄。
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button levelSelectButton;

        private GameStateManager _subscribed;

        private void Awake()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(Resume);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(Restart);
            }

            if (levelSelectButton != null)
            {
                levelSelectButton.onClick.AddListener(BackToLevelSelect);
            }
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
        }

        private void Start()
        {
            HandleState(GameStateManager.Instance != null ? GameStateManager.Instance.State : GameState.Gameplay);
        }

        public void Resume()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.Resume();
            }
        }

        public void Restart()
        {
            SceneLoader.ReloadCurrent();
        }

        public void BackToLevelSelect()
        {
            SceneLoader.Load(GameStateManager.LevelSelectScene);
        }

        private void HandleState(GameState state)
        {
            if (panel != null)
            {
                panel.SetActive(state == GameState.Pause);
            }
        }
    }
}
