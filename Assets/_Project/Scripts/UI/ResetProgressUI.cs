using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 設定畫面的「清除進度」（FR-9.14）。第一次按只會改變文字，4 秒內再按一次才真的清除，避免誤按。
    /// 清除後重新載入主選單，畫面上的進度、圖鑑與技能都會重讀。
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ResetProgressUI : MonoBehaviour
    {
        public const string IdleText = "清除進度";
        public const string ConfirmText = "再按一次，全部清除";
        private const float ConfirmSeconds = 4f;

        [SerializeField] private TMP_Text label;

        private float _confirmLeft;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Press);
        }

        private void OnEnable()
        {
            Cancel();
        }

        private void Update()
        {
            if (_confirmLeft <= 0f)
            {
                return;
            }

            _confirmLeft -= Time.unscaledDeltaTime;
            if (_confirmLeft <= 0f)
            {
                Cancel();
            }
        }

        public void Press()
        {
            if (_confirmLeft <= 0f)
            {
                _confirmLeft = ConfirmSeconds;
                Show(ConfirmText);
                return;
            }

            Cancel();
            if (SaveSystem.Instance == null)
            {
                return;
            }

            SaveSystem.Instance.ClearProgress();
            if (SkillSystem.Instance != null)
            {
                SkillSystem.Instance.Reload();
            }

            Debug.Log("[Save] 玩家清除了進度，設定保留");
            SceneLoader.Load(GameStateManager.MainMenuScene);
        }

        private void Cancel()
        {
            _confirmLeft = 0f;
            Show(IdleText);
        }

        private void Show(string text)
        {
            if (label != null)
            {
                label.text = text;
            }
        }
    }
}
