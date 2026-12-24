using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡選擇的威脅等級（FR-10.3），在關卡預覽的下方：通關過的關卡可以用 − 與 ＋ 調整。
    /// 由 LevelPreviewUI 建立，換關卡時更新。選的等級超過這一關開放的上限時，以上限為準。
    /// </summary>
    public class ThreatPicker : MonoBehaviour
    {
        private TMP_Text _value;
        private TMP_Text _text;
        private Button _less;
        private Button _more;
        private LevelData _level;

        public static ThreatPicker Instance { get; private set; }

        /// <param name="screen">關卡選擇畫面的根節點；座標與 Editor/UIBuilder 的 LevelSelectLayout 相同。</param>
        public static ThreatPicker Create(Transform screen)
        {
            RectTransform bar = UiKit.Panel(screen, "Threat", UiKit.MC, 450f, -464f, 860f, 78f, "#0A1228F2", "#FF5C8A80");
            var picker = bar.gameObject.AddComponent<ThreatPicker>();
            UiKit.Txt(bar, "Label", "威脅等級", 27f, UiKit.ML, 28f, 0f, 120f, 46f, "LB", "#FF8FB0FF");
            picker._less = UiKit.Btn(bar, "Less", "−", 36f, -240f, 0f, 58f, 52f, "#050A16FF", "#FF8FB0FF");
            picker._value = UiKit.Txt(bar, "Value", "0", 38f, UiKit.MC, -180f, 0f, 56f, 52f, "CB", "#FFFFFFFF");
            picker._more = UiKit.Btn(bar, "More", "＋", 32f, -120f, 0f, 58f, 52f, "#050A16FF", "#FF8FB0FF");
            picker._text = UiKit.Txt(bar, "Text", "標準難度", 21f, UiKit.MC, 166f, 0f, 480f, 64f, "L", "#C6D4F0FF");
            picker._less.onClick.AddListener(() => picker.Change(-1));
            picker._more.onClick.AddListener(() => picker.Change(1));
            return picker;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>換成另一關。鎖定的關卡不顯示；還沒通關過的關卡只顯示說明。</summary>
        public void Show(LevelData level, bool unlocked)
        {
            _level = level;
            gameObject.SetActive(Extras.Threat && level != null && unlocked);
            Refresh();
        }

        private void Change(int step)
        {
            if (_level != null)
            {
                SaveData save = Save;
                ThreatLevel.Select(Mathf.Clamp(ThreatLevel.For(save, _level.levelId) + step, 0, ThreatLevel.Unlocked(save, _level.levelId)));
                Refresh();
            }
        }

        /// <summary>更新顯示；輕鬆模式打開時不能調整等級。</summary>
        public void Refresh()
        {
            if (_level == null)
            {
                return;
            }

            int highest = ThreatLevel.Unlocked(Save, _level.levelId);
            int level = ThreatLevel.For(Save, _level.levelId);
            bool easy = EasyMode.IsOn(Save);
            bool open = highest > 0 && !easy;
            _less.gameObject.SetActive(open);
            _more.gameObject.SetActive(open);
            _value.gameObject.SetActive(open);
            _less.interactable = level > 0;
            _more.interactable = level < highest;
            _value.text = level.ToString();
            _text.rectTransform.anchoredPosition = new Vector2(open ? 166f : 0f, 0f);
            _text.text = easy ? "輕鬆模式：受到的傷害減半，最高評級 A，不計任務" : !open ? "通關這一關後，可以提高等級再挑戰"
                : level == 0 ? "標準難度　往上調會更難，晶片更多" : ThreatLevel.Describe(level);
        }

        private static SaveData Save
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }
    }
}
