using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡環境音（風、機房、散熱塔、量子共鳴、岩漿），由 AudioManager 加上。
    /// 關卡中循環播放 Resources/Ambience/amb_levelN，離開關卡淡出；音量跟著「音效」滑桿，暫停與結算時和音樂一起轉小。
    /// 音源放在子物件，不影響 AudioManager 的音樂音量。
    /// </summary>
    public class AmbiencePlayer : MonoBehaviour
    {
        private const float Level = 0.5f;
        private const float FadeSeconds = 1.2f;

        private AudioSource _source;
        private int _playing;
        private float _weight;
        private float _duck = 1f;

        /// <summary>第 level 關的環境音在 Resources 裡的路徑。</summary>
        public static string ResourcePath(int level)
        {
            return "Ambience/amb_level" + level;
        }

        /// <summary>這個狀態下要放第幾關的環境音；0 = 不放。</summary>
        public static int LevelFor(GameState state, int level)
        {
            switch (state)
            {
                case GameState.Gameplay:
                case GameState.Pause:
                case GameState.Upgrade:
                case GameState.Victory:
                case GameState.GameOver:
                    return level;
                default:
                    return 0;
            }
        }

        private void Awake()
        {
            var child = new GameObject("Ambience");
            child.transform.SetParent(transform, false);
            _source = child.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            GameState state = GameStateManager.Instance != null ? GameStateManager.Instance.State : GameState.MainMenu;
            LevelManager manager = LevelManager.Instance;
            int wanted = LevelFor(state, manager != null && manager.Level != null ? manager.Level.levelNumber : 0);

            bool matches = wanted != 0 && wanted == _playing;
            _weight = Mathf.MoveTowards(_weight, matches ? 1f : 0f, dt / FadeSeconds);
            if (!matches && _weight <= 0f && wanted != _playing)
            {
                Switch(wanted);
            }

            _duck = Mathf.MoveTowards(_duck, AudioManager.DuckFor(state), dt * 3f);
            _source.volume = Level * _weight * _duck * AudioManager.Gain(AudioManager.SfxVolume) * AudioManager.Gain(AudioManager.MasterVolume);
        }

        private void Switch(int level)
        {
            _playing = level;
            _source.Stop();
            _source.clip = level > 0 ? Resources.Load<AudioClip>(ResourcePath(level)) : null;
            if (_source.clip != null)
            {
                _source.Play();
            }
        }
    }
}
