using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 短暫停頓與慢動作（FR-9.2、9.4）。只在 GameState.Gameplay 時調整 Time.timeScale；
    /// 一離開 Gameplay（暫停、結算）就立刻放手，交給 GameStateManager 決定，避免把暫停中的遊戲解凍。
    /// </summary>
    public class TimeFx : MonoBehaviour
    {
        private static TimeFx _instance;

        private float _scale = 1f;
        private float _left;
        private bool _active;

        private static bool Playing
        {
            get
            {
                GameStateManager manager = GameStateManager.Instance;
                return manager == null || manager.State == GameState.Gameplay;
            }
        }

        /// <param name="scale">0–1，越小越慢。</param>
        /// <param name="seconds">持續的實際秒數。</param>
        public static void Slow(float scale, float seconds)
        {
            if (_instance == null || !FeelSettings.Enabled || !Playing)
            {
                return;
            }

            _instance._scale = Mathf.Clamp(scale, 0.02f, 1f);
            _instance._left = Mathf.Max(_instance._left, seconds);
            _instance._active = true;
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

            if (_active && Playing)
            {
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            if (!_active)
            {
                return;
            }

            if (!Playing)
            {
                _active = false;
                _left = 0f;
                return;
            }

            _left -= Time.unscaledDeltaTime;
            if (_left > 0f)
            {
                Time.timeScale = _scale;
                return;
            }

            _active = false;
            _left = 0f;
            Time.timeScale = 1f;
        }
    }

    /// <summary>「畫面震動」設定（FR-9.2）；沒有存檔系統時視為開啟。</summary>
    public static class FeelSettings
    {
        public static bool Enabled
        {
            get
            {
                SaveSystem save = SaveSystem.Instance;
                return save == null || save.Data == null || save.Data.settings == null || save.Data.settings.screenShake;
            }
        }
    }
}
