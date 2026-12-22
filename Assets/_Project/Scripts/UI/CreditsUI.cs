using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 製作群畫面（FR-7.3）：開啟時文字由下往上捲動，滑鼠滾輪可手動捲；ESC 或「返回」關閉。
    /// 開啟期間 GameState = Credits，關閉回 MainMenu。
    /// </summary>
    public class CreditsUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private CreditsData data;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Button backButton;
        [SerializeField, Min(0f)] private float autoScrollSpeed = 0.04f;

        private bool _autoScroll;

        public bool IsOpen
        {
            get { return panel != null && panel.activeSelf; }
        }

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(Close);
            }

            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        public void Open()
        {
            if (panel == null)
            {
                return;
            }

            if (bodyText != null && data != null)
            {
                bodyText.text = data.ToRichText();
            }

            panel.SetActive(true);
            if (scroll != null)
            {
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 1f;
            }

            _autoScroll = true;
            SetState(GameState.Credits);
        }

        public void Close()
        {
            if (panel == null || !panel.activeSelf)
            {
                return;
            }

            panel.SetActive(false);
            SetState(GameState.MainMenu);
        }

        private void Update()
        {
            if (!IsOpen || scroll == null || !_autoScroll)
            {
                return;
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f || Input.GetMouseButton(0))
            {
                _autoScroll = false;
                return;
            }
#endif

            scroll.verticalNormalizedPosition = Mathf.Max(0f, scroll.verticalNormalizedPosition - autoScrollSpeed * Time.unscaledDeltaTime);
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
