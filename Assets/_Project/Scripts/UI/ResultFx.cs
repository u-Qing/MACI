using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 結算畫面的掃描線與霓虹光效（FR-5.3、TC-UI-03）：往下移動的細掃描線、一道亮帶、評級字彈出後持續發光。
    /// 結算時 timeScale 為 0，全部用實際時間。由 ResultUI 自動加到面板上。
    /// </summary>
    public class ResultFx : MonoBehaviour
    {
        private static Texture2D _lines;

        private RawImage _scan;
        private RectTransform _sweep;
        private Image _sweepImage;
        private RectTransform _rank;
        private Graphic _rankGraphic;
        private Color _rankColor = Color.white;
        private Color _tint = Color.cyan;
        private float _time;
        private bool _playing;

        public void Play(RectTransform rank, Graphic rankGraphic, Color tint)
        {
            Build();
            _rank = rank;
            _rankGraphic = rankGraphic;
            _rankColor = rankGraphic != null ? rankGraphic.color : Color.white;
            _tint = tint;
            _time = 0f;
            _playing = true;
            Apply();
        }

        private void Build()
        {
            if (_scan != null)
            {
                return;
            }

            if (_lines == null)
            {
                _lines = new Texture2D(1, 4, TextureFormat.RGBA32, false);
                _lines.filterMode = FilterMode.Point;
                _lines.wrapMode = TextureWrapMode.Repeat;
                _lines.SetPixels32(new[]
                {
                    new Color32(255, 255, 255, 46), new Color32(255, 255, 255, 14), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0)
                });
                _lines.Apply();
            }

            GameObject scan = Child("Scanlines");
            _scan = scan.AddComponent<RawImage>();
            _scan.texture = _lines;
            _scan.raycastTarget = false;

            GameObject sweep = Child("Sweep");
            _sweepImage = sweep.AddComponent<Image>();
            _sweepImage.raycastTarget = false;
            _sweep = (RectTransform)sweep.transform;
            _sweep.anchorMin = new Vector2(0f, 1f);
            _sweep.anchorMax = new Vector2(1f, 1f);
            _sweep.pivot = new Vector2(0.5f, 0.5f);
            _sweep.sizeDelta = new Vector2(0f, 10f);
        }

        private GameObject Child(string objectName)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            Transform window = transform.Find("Window");
            go.transform.SetSiblingIndex(window != null ? window.GetSiblingIndex() + 1 : 0); // 在底板之上、文字與按鈕後面
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go;
        }

        private void Update()
        {
            if (_playing)
            {
                _time += Time.unscaledDeltaTime;
                Apply();
            }
        }

        private void Apply()
        {
            float height = Mathf.Max(1f, ((RectTransform)transform).rect.height);
            _scan.uvRect = new Rect(0f, _time * 3f, 1f, height / 8f);
            _scan.color = new Color(_tint.r, _tint.g, _tint.b, 0.55f);

            float sweep = Mathf.Repeat(_time / 2.6f, 1f);
            _sweep.anchoredPosition = new Vector2(0f, -sweep * height);
            _sweepImage.color = new Color(_tint.r, _tint.g, _tint.b, 0.3f * (1f - sweep * 0.6f));

            if (_rank != null)
            {
                _rank.localScale = Vector3.one * PopScale(_time);
            }

            if (_rankGraphic != null)
            {
                float glow = 0.5f + 0.5f * Mathf.Sin(_time * 4f);
                _rankGraphic.color = Color.Lerp(_rankColor, Color.white, glow * 0.45f);
            }
        }

        /// <summary>評級字的縮放：0.45 秒內由 2.4 倍縮到 1 倍，略微回彈。</summary>
        public static float PopScale(float time)
        {
            float t = Mathf.Clamp01(time / 0.45f);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            return Mathf.Lerp(2.4f, 1f, ease) - Mathf.Sin(t * Mathf.PI) * 0.12f * t;
        }
    }
}
