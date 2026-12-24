using System.Collections.Generic;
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

        private readonly SlowMix _mix = new SlowMix();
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

            _instance._mix.Add(Mathf.Clamp(scale, 0.02f, 1f), seconds);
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
                _mix.Clear();
                return;
            }

            Time.timeScale = _mix.Tick(Time.unscaledDeltaTime);
            _active = _mix.Active;
        }
    }

    /// <summary>
    /// 同時有好幾個慢動作時的規則（純 C#）：每一個各自倒數，取目前最慢的。
    /// 只記最後一個倍率會讓 0.08 秒的停頓沿用慢動作剩下的時間，畫面看起來像當掉（BUG-019）。
    /// </summary>
    public sealed class SlowMix
    {
        private readonly List<Vector2> _items = new List<Vector2>(); // x = 倍率，y = 剩下的秒數

        public bool Active
        {
            get { return _items.Count > 0; }
        }

        public void Add(float scale, float seconds)
        {
            if (seconds > 0f)
            {
                _items.Add(new Vector2(scale, seconds));
            }
        }

        public void Clear()
        {
            _items.Clear();
        }

        /// <summary>經過 deltaTime 秒（實際時間），回傳現在的倍率；全部結束時為 1。</summary>
        public float Tick(float deltaTime)
        {
            float scale = 1f;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Vector2 item = _items[i];
                item.y -= deltaTime;
                if (item.y <= 0f)
                {
                    _items.RemoveAt(i);
                    continue;
                }

                _items[i] = item;
                scale = Mathf.Min(scale, item.x);
            }

            return scale;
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
