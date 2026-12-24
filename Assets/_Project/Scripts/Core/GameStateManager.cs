using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    public enum GameState
    {
        MainMenu,
        LevelSelect,
        SkillTree,
        Gameplay,
        Pause,
        GameOver,
        Victory,
        Settings,
        Credits,

        /// <summary>三選一強化（FR-10.2）：時間停止，選完或略過後回到 Gameplay。</summary>
        Upgrade
    }

    /// <summary>
    /// 遊戲狀態與暫停（FR-8、SDD §3.11）。
    /// Pause、GameOver、Victory、Upgrade 時 Time.timeScale = 0（規格補充 G）；只有 Gameplay 開放玩家輸入。
    /// 場景載入時依場景名稱決定狀態：MainMenu、LevelSelect，其餘視為關卡（Gameplay）。
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        public const string MainMenuScene = "MainMenu";
        public const string LevelSelectScene = "LevelSelect";

        [Tooltip("視窗失焦時自動暫停（FR-8.2）。切回視窗後維持暫停，由玩家自己繼續。")]
        [SerializeField] private bool pauseOnFocusLost = true;

        public static GameStateManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.MainMenu;

        public bool IsPaused
        {
            get { return State == GameState.Pause; }
        }

        public event Action<GameState> OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            InputHandler input = InputHandler.Instance;
            bool loading = SceneLoader.Instance != null && SceneLoader.Instance.IsLoading;
            if (input == null || loading || !input.PausePressed)
            {
                return; // 載入中按 ESC 會讓遊戲在載入畫面底下繼續跑
            }

            if (State == GameState.Gameplay)
            {
                Pause();
            }
            else if (State == GameState.Pause)
            {
                Resume();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && pauseOnFocusLost)
            {
                Pause();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Pause();
            }
        }

        public void SetState(GameState next)
        {
            bool changed = next != State;
            State = next;

            Time.timeScale = IsFrozen(next) ? 0f : 1f;
            InputHandler input = InputHandler.Instance;
            if (input != null)
            {
                input.InputEnabled = next == GameState.Gameplay;
            }

            if (changed && OnStateChanged != null)
            {
                OnStateChanged(next);
            }
        }

        /// <summary>只在 Gameplay 有效（SDD §3.11）。</summary>
        public void Pause()
        {
            if (State == GameState.Gameplay)
            {
                SetState(GameState.Pause);
            }
        }

        public void Resume()
        {
            if (State == GameState.Pause)
            {
                SetState(GameState.Gameplay);
            }
        }

        public static GameState StateForScene(string sceneName)
        {
            if (sceneName == MainMenuScene)
            {
                return GameState.MainMenu;
            }

            if (sceneName == LevelSelectScene)
            {
                return GameState.LevelSelect;
            }

            return GameState.Gameplay;
        }

        private static bool IsFrozen(GameState state)
        {
            return state == GameState.Pause || state == GameState.GameOver || state == GameState.Victory ||
                   state == GameState.Upgrade;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive)
            {
                return;
            }

            SetState(StateForScene(scene.name));
        }
    }
}
