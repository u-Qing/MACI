using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 劇情播放（FR-9.6），放在主選單場景。點「下一頁」、按 Enter 或空白鍵換頁；「略過」或 ESC 直接結束。
    /// 看過後記在存檔的 seen。結局由結算畫面設定 PendingEnding，回到主選單時播放，結束後打開製作群。
    /// </summary>
    public class StoryUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Image picture;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text pageText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button skipButton;
        [SerializeField, Min(0.05f)] private float fadeSeconds = 0.45f;

        private IList<StoryPage> _pages;
        private Action _finished;
        private string _key;
        private int _index;
        private float _age;
        private bool _skipped;

        /// <summary>結算畫面按下「觀看結局」時設為 true，主選單載入後會播放並清掉。</summary>
        public static bool PendingEnding { get; set; }

        public bool IsPlaying
        {
            get { return panel != null && panel.activeSelf; }
        }

        private void Awake()
        {
            if (nextButton != null)
            {
                nextButton.onClick.AddListener(Next);
            }

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(Finish);
            }

            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        public void Play(string key, Action finished)
        {
            _key = key;
            _finished = finished;
            _pages = Story.Pages(key);
            _index = 0;
            _skipped = false;
            if (panel == null || _pages.Count == 0)
            {
                Finish();
                return;
            }

            panel.SetActive(true);
            ShowPage();
            if (nextButton != null)
            {
                nextButton.Select(); // Enter、空白鍵換頁
            }
        }

        public void Next()
        {
            if (!IsPlaying)
            {
                return;
            }

            _index++;
            if (_index >= _pages.Count)
            {
                Finish();
                return;
            }

            ShowPage();
        }

        private void ShowPage()
        {
            StoryPage page = _pages[_index];
            _age = 0f;
            if (picture != null)
            {
                picture.sprite = Resources.Load<Sprite>("Story/" + page.Image);
                picture.enabled = picture.sprite != null;
            }

            SetText(titleText, page.Title);
            SetText(bodyText, page.Text);
            SetText(pageText, _index + 1 + " / " + _pages.Count);
            if (nextButton != null)
            {
                SetText(nextButton.GetComponentInChildren<TMP_Text>(true), NextLabel(_key, _index, _pages.Count));
            }

            Apply();
        }

        /// <summary>最後一頁的按鈕文字不同，讓玩家知道接下來會結束。</summary>
        public static string NextLabel(string key, int index, int count)
        {
            return index + 1 < count ? "下一頁" : key == Story.EndingKey ? "結束" : "出發";
        }

        private void Finish()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }

            SaveSystem save = SaveSystem.Instance;
            if (save != null && save.Data != null && !string.IsNullOrEmpty(_key) && !save.Data.HasSeen(_key))
            {
                save.Data.MarkSeen(_key);
                save.Save();
            }

            Action finished = _finished;
            _finished = null;
            if (finished != null)
            {
                finished();
            }
        }

        private void Update()
        {
            if (!IsPlaying)
            {
                return;
            }

            if (_skipped)
            {
                Finish(); // 晚一幀才結束，避免同一次 ESC 又把後面開的製作群關掉
                return;
            }

            _age += Time.unscaledDeltaTime;
            Apply();
            InputHandler input = InputHandler.Instance;
            _skipped = input != null && input.PausePressed;
        }

        /// <summary>換頁淡入，圖片同時慢慢放大。</summary>
        private void Apply()
        {
            float alpha = Mathf.Clamp01(_age / fadeSeconds);
            if (picture != null)
            {
                picture.color = new Color(alpha, alpha, alpha, 1f);
                picture.rectTransform.localScale = Vector3.one * (1f + 0.04f * Mathf.Clamp01(_age / 8f));
            }

            SetAlpha(titleText, alpha);
            SetAlpha(bodyText, alpha);
        }

        private static void SetAlpha(TMP_Text text, float alpha)
        {
            if (text != null)
            {
                text.alpha = alpha;
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }
    }
}
