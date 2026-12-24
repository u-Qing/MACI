using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 執行中建立介面用的小工具（字卡、教學、成就提示、三選一強化、威脅等級）。函式的參數順序與 Editor/UIBuilder 相同，
    /// 圖片放在 Resources/UI；找不到圖片時面板維持純色、圖示不顯示，不會出錯。
    /// </summary>
    public static class UiKit
    {
        public static readonly Vector2 TL = new Vector2(0f, 1f);
        public static readonly Vector2 TC = new Vector2(0.5f, 1f);
        public static readonly Vector2 ML = new Vector2(0f, 0.5f);
        public static readonly Vector2 MC = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 MR = new Vector2(1f, 0.5f);
        public static readonly Vector2 BL = new Vector2(0f, 0f);
        public static readonly Vector2 BC = new Vector2(0.5f, 0f);

        private const float PanelBorder = 60f;

        /// <summary>建立一張疊在最上層的畫布，不擋滑鼠。畫布至少有 1920×1080，21:9 與 16:10 都不裁切。</summary>
        public static CanvasGroup CreateCanvas(GameObject host, int order)
        {
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var group = host.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        public static RectTransform Node(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        /// <param name="sprite">Resources/UI 底下的檔名，空字串表示純色方塊。</param>
        public static Image Pic(Transform parent, string name, string sprite, Vector2 anchor, float x, float y, float width, float height,
            string color)
        {
            var image = Node(parent, name, anchor, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = Hex(color);
            image.raycastTarget = false;
            SetSprite(image, sprite);
            return image;
        }

        /// <summary>換圖片；指定了檔名卻找不到時隱藏，避免出現白色方塊。</summary>
        public static void SetSprite(Image image, string sprite)
        {
            if (string.IsNullOrEmpty(sprite))
            {
                return;
            }

            image.sprite = Resources.Load<Sprite>("UI/" + sprite);
            image.enabled = image.sprite != null;
        }

        public static RectTransform Panel(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height,
            string fill, string line)
        {
            RectTransform node = Node(parent, name, anchor, x, y, width, height);
            var image = node.gameObject.AddComponent<Image>();
            image.color = Hex(fill);
            image.raycastTarget = false;
            Slice(image, "UI/ui_panel", width, height);

            RectTransform outline = Node(node, "Line", MC, 0f, 0f, width, height);
            var frame = outline.gameObject.AddComponent<Image>();
            frame.color = Hex(line);
            frame.raycastTarget = false;
            frame.enabled = Slice(frame, "UI/ui_panel_line", width, height);
            frame.fillCenter = false;
            return node;
        }

        private static bool Slice(Image image, string resource, float width, float height)
        {
            var sprite = Resources.Load<Sprite>(resource);
            if (sprite == null)
            {
                return false;
            }

            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Mathf.Max(1f, PanelBorder * 2f / Mathf.Min(width, height));
            return true;
        }

        /// <param name="style">L、C、R 為垂直置中的靠左、置中、靠右；加上 B 是粗體。</param>
        public static TMP_Text Txt(Transform parent, string name, string text, float size, Vector2 anchor, float x, float y,
            float width, float height, string style, string color)
        {
            var label = Node(parent, name, anchor, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = SceneFont();
            if (font != null)
            {
                label.font = font;
            }

            label.text = text;
            label.fontSize = size;
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.6f;
            label.enableAutoSizing = true; // 太長時縮小，不會超出面板
            label.color = Hex(color);
            label.raycastTarget = false;
            label.alignment = style[0] == 'L' ? TextAlignmentOptions.Left
                : style[0] == 'R' ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
            label.fontStyle = style.Length > 1 ? FontStyles.Bold : FontStyles.Normal;
            return label;
        }

        /// <summary>按鈕：面板加置中文字，滑過時外框變亮並略微放大。所在的畫布要有 GraphicRaycaster；鍵盤方向鍵不會選到。</summary>
        public static Button Btn(Transform parent, string name, string text, float size, float x, float y, float width, float height,
            string fill, string line)
        {
            RectTransform node = Panel(parent, name, MC, x, y, width, height, fill, line);
            node.GetComponent<Image>().raycastTarget = true;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = node.Find("Line").GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.6f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(1f, 1f, 1f, 0.6f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0.8f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.25f);
            button.colors = colors;
            node.gameObject.AddComponent<ButtonHover>();
            node.gameObject.AddComponent<ButtonSfx>();
            if (!string.IsNullOrEmpty(text))
            {
                Txt(node, "Label", text, size, MC, 0f, 0f, width - 16f, height - 10f, "CB", "#EAF4FFFF");
            }

            return button;
        }

        /// <summary>在按鈕左邊加圖示，文字往右讓開；找不到圖片時按鈕不變。</summary>
        public static void Icon(Button button, string sprite, float size, string color)
        {
            if (Resources.Load<Sprite>("UI/" + sprite) == null)
            {
                return;
            }

            Pic(button.transform, "Icon", sprite, ML, 10f, 0f, size, size, color);
            Transform label = button.transform.Find("Label");
            if (label != null)
            {
                var rect = (RectTransform)label;
                rect.anchoredPosition += new Vector2(size * 0.5f + 2f, 0f);
                rect.sizeDelta -= new Vector2(size + 8f, 0f);
            }
        }

        public static Color Hex(string html)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(html, out color) ? color : Color.white;
        }

        /// <summary>沿用場景介面的中文字型，避免預設字型缺字；場景裡沒有文字時回傳 null。</summary>
        public static TMP_FontAsset SceneFont()
        {
            if (_font != null)
            {
                return _font;
            }

            TMP_FontAsset fallback = null;
            foreach (TextMeshProUGUI text in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (text.font == null)
                {
                    continue;
                }

                // 跨場景保留的物件（NoticeUI）可能還是預設字型，優先用場景裡的文字
                if (text.gameObject.scene.buildIndex >= 0)
                {
                    _font = text.font;
                    return _font;
                }

                fallback = text.font;
            }

            return fallback;
        }

        private static TMP_FontAsset _font;
    }
}
