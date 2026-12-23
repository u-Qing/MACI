using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 暫停選單裡的三條音量（FR-9.13）：和設定畫面改的是同一份 SaveData.settings，AudioManager 會立刻套用。
    /// 關閉選單時存檔一次。放在暫停面板底下，跟著面板開關。
    /// </summary>
    public class VolumePanel : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private TMP_Text masterText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TMP_Text musicText;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text sfxText;

        private bool _dirty;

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
            Listen(masterSlider);
            Listen(musicSlider);
            Listen(sfxSlider);
        }

        private void Listen(Slider slider)
        {
            if (slider != null)
            {
                slider.onValueChanged.AddListener(HandleChanged);
            }
        }

        private void OnEnable()
        {
            SettingsData settings = Settings;
            if (settings != null)
            {
                SetSilently(masterSlider, settings.masterVolume);
                SetSilently(musicSlider, settings.musicVolume);
                SetSilently(sfxSlider, settings.sfxVolume);
            }

            RefreshText();
        }

        private void OnDisable()
        {
            if (_dirty && SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Save();
            }

            _dirty = false;
        }

        private void HandleChanged(float value)
        {
            SettingsData settings = Settings;
            if (settings != null)
            {
                settings.masterVolume = Read(masterSlider, settings.masterVolume);
                settings.musicVolume = Read(musicSlider, settings.musicVolume);
                settings.sfxVolume = Read(sfxSlider, settings.sfxVolume);
                _dirty = true;
            }

            RefreshText();
        }

        private static float Read(Slider slider, float current)
        {
            return slider != null ? SettingsUI.RoundVolume(slider.value) : current;
        }

        private static void SetSilently(Slider slider, float value)
        {
            if (slider != null)
            {
                slider.SetValueWithoutNotify(Mathf.Clamp01(value));
            }
        }

        private void RefreshText()
        {
            ShowPercent(masterText, masterSlider);
            ShowPercent(musicText, musicSlider);
            ShowPercent(sfxText, sfxSlider);
        }

        private static void ShowPercent(TMP_Text text, Slider slider)
        {
            if (text != null && slider != null)
            {
                text.text = Mathf.RoundToInt(slider.value * 100f) + "%";
            }
        }
    }
}
