using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 畫面上方的短暫提示：存檔失敗（FR-6.4、TC-SAV-05）、異常狀態、菁英怪升級。
    /// 遊戲啟動時自動建立並跨場景保留，不需要在場景裡放任何東西；用實際時間計時，暫停時也會消失。
    /// </summary>
    public class NoticeUI : MonoBehaviour
    {
        private static NoticeUI _instance;

        private CanvasGroup _group;
        private TextMeshProUGUI _text;
        private SaveSystem _save;
        private float _left;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (_instance == null)
            {
                var go = new GameObject("NoticeUI");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<NoticeUI>();
            }
        }

        /// <summary>顯示一句提示；新的會蓋掉舊的。</summary>
        public static void Show(string message, float seconds)
        {
            if (_instance != null)
            {
                _instance.Display(message, seconds);
            }
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -150f);
            rect.sizeDelta = new Vector2(820f, 64f);
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.04f, 0.07f, 0.15f, 0.94f);
            image.raycastTarget = false;
            Style(image, "UI/ui_panel");

            var line = new GameObject("Line", typeof(RectTransform));
            line.transform.SetParent(panel.transform, false);
            var lineRect = (RectTransform)line.transform;
            lineRect.anchorMin = Vector2.zero;
            lineRect.anchorMax = Vector2.one;
            lineRect.offsetMin = Vector2.zero;
            lineRect.offsetMax = Vector2.zero;
            var lineImage = line.AddComponent<Image>();
            lineImage.color = new Color(1f, 0.82f, 0.29f, 0.9f);
            lineImage.raycastTarget = false;
            lineImage.enabled = Style(lineImage, "UI/ui_panel_line");

            var label = new GameObject("Text", typeof(RectTransform));
            label.transform.SetParent(panel.transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            _text = label.AddComponent<TextMeshProUGUI>();
            _text.alignment = TextAlignmentOptions.Center;
            _text.fontSize = 30f;
            _text.color = new Color(1f, 0.86f, 0.45f, 1f);
            _text.raycastTarget = false;

            _save = SaveSystem.Instance;
            if (_save != null)
            {
                _save.SaveFailed += HandleSaveFailed;
            }
        }

        /// <summary>套用九宮格圖片；找不到圖片時維持純色。</summary>
        private static bool Style(Image image, string resource)
        {
            var sprite = Resources.Load<Sprite>(resource);
            if (sprite == null)
            {
                return false;
            }

            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.9f;
            return true;
        }

        private void OnDestroy()
        {
            if (_save != null)
            {
                _save.SaveFailed -= HandleSaveFailed;
            }

            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void HandleSaveFailed(string message)
        {
            Display("存檔失敗，這次的進度可能不會保留（詳見 error.log）", 4f);
        }

        private void Display(string message, float seconds)
        {
            UseSceneFont();
            _text.text = message;
            _left = Mathf.Max(0.5f, seconds);
            _group.alpha = 1f;
        }

        /// <summary>沿用場景介面的中文字型，避免預設字型缺字。</summary>
        private void UseSceneFont()
        {
            foreach (TMP_Text other in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                if (other != _text && other.font != null)
                {
                    _text.font = other.font;
                    return;
                }
            }
        }

        private void Update()
        {
            if (_left <= 0f)
            {
                return;
            }

            _left -= Time.unscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(_left / 0.35f);
        }
    }
}
