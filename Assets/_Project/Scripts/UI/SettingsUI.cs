using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 設定畫面（T26、SRS §4.6、SDD §3.13）：由主選單的「設定」進入，調整主音量、音樂、音效、Bloom、畫面震動與全螢幕。
    /// - 改動立刻寫進 SaveData.settings：AudioManager 與 BloomSetting 會自動套用。
    /// - 全螢幕（FR-9.11）由 Unity 自己記住，不寫進存檔。
    /// - 停止調整 0.4 秒後存檔，關閉畫面時也會存（FR-6.5、TC-SAV-01）。
    /// - 開啟期間 GameState = Settings；ESC 或「返回」關閉。
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        private const float SaveDelay = 0.4f;

        [SerializeField] private GameObject panel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeText;
        [SerializeField] private Toggle bloomToggle;
        [SerializeField] private TMP_Text bloomText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TMP_Text musicText;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text sfxText;
        [SerializeField] private Toggle shakeToggle;
        [SerializeField] private Toggle fullscreenToggle;

        private bool _dirty;
        private float _saveAt;

        public bool IsOpen
        {
            get { return panel != null && panel.activeSelf; }
        }

        private static SettingsData Settings
        {
            get
            {
                SaveSystem save = SaveSystem.Instance;
                return save != null && save.Data != null ? save.Data.settings : null;
            }
        }

        private void Awake()
        {
            if (openButton != null)
            {
                openButton.onClick.AddListener(Open);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(Close);
            }

            if (volumeSlider != null)
            {
                volumeSlider.onValueChanged.AddListener(SetVolume);
            }

            if (bloomToggle != null)
            {
                bloomToggle.onValueChanged.AddListener(SetBloom);
            }

            if (musicSlider != null)
            {
                musicSlider.onValueChanged.AddListener(SetMusic);
            }

            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.AddListener(SetSfx);
            }

            if (shakeToggle != null)
            {
                shakeToggle.onValueChanged.AddListener(SetShake);
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
            }

            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private void Update()
        {
            if (_dirty && Time.unscaledTime >= _saveAt)
            {
                SaveNow();
            }

            InputHandler input = InputHandler.Instance;
            if (IsOpen && input != null && input.PausePressed)
            {
                Close();
            }
        }

        private void OnDisable()
        {
            SaveNow();
        }

        public void Open()
        {
            if (panel == null)
            {
                return;
            }

            panel.SetActive(true);
            SettingsData settings = Settings;
            if (settings != null)
            {
                if (volumeSlider != null)
                {
                    volumeSlider.SetValueWithoutNotify(Mathf.Clamp01(settings.masterVolume));
                }

                if (bloomToggle != null)
                {
                    bloomToggle.SetIsOnWithoutNotify(settings.bloomEnabled);
                }

                if (musicSlider != null)
                {
                    musicSlider.SetValueWithoutNotify(Mathf.Clamp01(settings.musicVolume));
                }

                if (sfxSlider != null)
                {
                    sfxSlider.SetValueWithoutNotify(Mathf.Clamp01(settings.sfxVolume));
                }

                if (shakeToggle != null)
                {
                    shakeToggle.SetIsOnWithoutNotify(settings.screenShake);
                }
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            }

            RefreshText();
            SetState(GameState.Settings);
            if (volumeSlider != null)
            {
                volumeSlider.Select();
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            SaveNow();
            panel.SetActive(false);
            SetState(GameState.MainMenu);
            if (openButton != null)
            {
                openButton.Select();
            }
        }

        public void SetVolume(float value)
        {
            SettingsData settings = Settings;
            if (settings != null)
            {
                settings.masterVolume = RoundVolume(value);
                MarkDirty();
            }

            RefreshText();
        }

        public void SetMusic(float value)
        {
            SettingsData settings = Settings;
            if (settings != null)
            {
                settings.musicVolume = RoundVolume(value);
                MarkDirty();
            }

            RefreshText();
        }

        public void SetSfx(float value)
        {
            SettingsData settings = Settings;
            if (settings != null)
            {
                settings.sfxVolume = RoundVolume(value);
                MarkDirty();
            }

            RefreshText();
        }

        public void SetShake(bool value)
        {
            SettingsData settings = Settings;
            if (settings != null)
            {
                settings.screenShake = value;
                MarkDirty();
            }
        }

        /// <summary>全螢幕用螢幕原本的解析度；視窗模式是 1600×900，可以拖曳調整。</summary>
        public void SetFullscreen(bool value)
        {
            if (value)
            {
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            }
        }

        /// <summary>存成整數百分比。</summary>
        public static float RoundVolume(float value)
        {
            return Mathf.Round(Mathf.Clamp01(value) * 100f) / 100f;
        }

        public void SetBloom(bool value)
        {
            SettingsData settings = Settings;
            if (settings != null)
            {
                settings.bloomEnabled = value;
                MarkDirty();
            }

            RefreshText();
        }

        private void RefreshText()
        {
            ShowPercent(volumeText, volumeSlider);
            ShowPercent(musicText, musicSlider);
            ShowPercent(sfxText, sfxSlider);

            if (bloomText != null && bloomToggle != null)
            {
                bloomText.text = bloomToggle.isOn ? "開啟" : "關閉";
            }
        }

        private static void ShowPercent(TMP_Text text, Slider slider)
        {
            if (text != null && slider != null)
            {
                text.text = Mathf.RoundToInt(slider.value * 100f) + "%";
            }
        }

        private void MarkDirty()
        {
            _dirty = true;
            _saveAt = Time.unscaledTime + SaveDelay;
        }

        private void SaveNow()
        {
            if (!_dirty)
            {
                return;
            }

            _dirty = false;
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Save();
            }
        }

        private static void SetState(GameState state)
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.SetState(state);
            }
        }
    }
}
