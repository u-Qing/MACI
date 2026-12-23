using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 場景載入（FR-1.5、SDD §3.5、TC-LVL-02），掛在 _Systems。
    /// 用 LoadSceneAsync 背景載入，期間顯示載入畫面（進度條、百分比、旋轉方塊），畫面持續更新不凍結。
    /// 載入畫面由程式建立，不需要 prefab；用 unscaled time，暫停或結算中（timeScale = 0）也能載入。
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float minimumShowTime = 0.5f;

        private GameObject _overlay;
        private RectTransform _fill;
        private RectTransform _spinner;
        private TMP_Text _label;

        public static SceneLoader Instance { get; private set; }

        public bool IsLoading { get; private set; }

        /// <summary>載入場景；_Systems 不存在時直接同步載入。</summary>
        public static void Load(string sceneName)
        {
            if (Instance != null)
            {
                Instance.LoadAsync(sceneName);
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneName);
            }
        }

        /// <summary>重新載入目前場景（重試）。</summary>
        public static void ReloadCurrent()
        {
            Load(SceneManager.GetActiveScene().name);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void LoadAsync(string sceneName)
        {
            if (IsLoading)
            {
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("場景「" + sceneName + "」不在 Build Settings 裡，無法載入。");
                return;
            }

            StartCoroutine(LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            IsLoading = true;
            if (InputHandler.Instance != null)
            {
                InputHandler.Instance.InputEnabled = false;
            }

            ShowOverlay(true);
            SetProgress(0f);
            yield return null;

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            operation.allowSceneActivation = false;
            float shown = 0f;
            while (operation.progress < 0.9f || shown < minimumShowTime)
            {
                shown += Time.unscaledDeltaTime;
                float loadProgress = Mathf.Clamp01(operation.progress / 0.9f);
                float timeProgress = minimumShowTime > 0f ? Mathf.Clamp01(shown / minimumShowTime) : 1f;
                SetProgress(Mathf.Min(loadProgress, timeProgress) * 0.95f);
                yield return null;
            }

            SetProgress(1f);
            operation.allowSceneActivation = true;
            while (!operation.isDone)
            {
                yield return null;
            }

            ShowOverlay(false);
            IsLoading = false;
        }

        private void Update()
        {
            if (_overlay != null && _overlay.activeSelf && _spinner != null)
            {
                _spinner.Rotate(0f, 0f, -360f * Time.unscaledDeltaTime);
            }
        }

        private void SetProgress(float value)
        {
            if (_fill != null)
            {
                _fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            }

            if (_label != null)
            {
                _label.text = "載入中… " + Mathf.RoundToInt(value * 100f) + "%";
            }
        }

        private void ShowOverlay(bool show)
        {
            if (show && _overlay == null)
            {
                BuildOverlay();
            }

            if (_overlay != null)
            {
                _overlay.SetActive(show);
            }
        }

        private void BuildOverlay()
        {
            _overlay = new GameObject("LoadingOverlay", typeof(RectTransform));
            _overlay.transform.SetParent(transform, false);
            var canvas = _overlay.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = _overlay.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 21:9 與 16:10 都不裁切（TC-UI-01）
            _overlay.AddComponent<GraphicRaycaster>();

            RectTransform background = CreateImage(_overlay.transform, "Background", new Color(0.02f, 0.02f, 0.06f, 1f));
            Stretch(background);

            RectTransform barBack = CreateImage(_overlay.transform, "Bar", new Color(1f, 1f, 1f, 0.12f));
            Place(barBack, new Vector2(0f, -40f), new Vector2(800f, 18f));
            _fill = CreateImage(barBack, "Fill", new Color(0.2f, 0.95f, 1f, 1f));
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(0f, 1f);
            _fill.offsetMin = Vector2.zero;
            _fill.offsetMax = Vector2.zero;

            _spinner = CreateImage(_overlay.transform, "Spinner", new Color(0.55f, 0.25f, 1f, 1f));
            Place(_spinner, new Vector2(0f, 60f), new Vector2(40f, 40f));

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(_overlay.transform, false);
            _label = labelObject.AddComponent<TextMeshProUGUI>();
            _label.alignment = TextAlignmentOptions.Center;
            _label.fontSize = 32f;
            _label.color = Color.white;
            Place((RectTransform)labelObject.transform, new Vector2(0f, -90f), new Vector2(800f, 50f));
        }

        private static RectTransform CreateImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
