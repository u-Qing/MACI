using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 資料庫（FR-9.7、9.8）：分成怪物圖鑑、成就、劇情三頁，主選單各有一個按鈕直接開啟。
    /// 圖鑑：擊敗過才顯示名稱與內容，沒遇過的只有剪影。劇情：可以重看開場，通關第五關後可以重看結局。
    /// </summary>
    public class DatabaseUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [Tooltip("主選單的按鈕，順序同 tabs。")]
        [SerializeField] private Button[] openButtons = new Button[0];
        [SerializeField] private Button backButton;
        [SerializeField] private StoryUI story;
        [Tooltip("順序：怪物圖鑑、成就、劇情。")]
        [SerializeField] private Button[] tabs = new Button[0];
        [SerializeField] private GameObject[] pages = new GameObject[0];
        [SerializeField] private TMP_Text countText;

        [Header("怪物圖鑑")]
        [SerializeField] private Button[] cells = new Button[0];
        [SerializeField] private Image[] portraits = new Image[0];
        [SerializeField] private Image detailPortrait;
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private TMP_Text detailKind;
        [SerializeField] private TMP_Text detailStats;
        [SerializeField] private TMP_Text detailAbility;
        [SerializeField] private TMP_Text detailCounter;

        [Header("成就")]
        [SerializeField] private Image[] achievementIcons = new Image[0];
        [SerializeField] private TMP_Text[] achievementNames = new TMP_Text[0];
        [SerializeField] private TMP_Text[] achievementTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text[] achievementProgress = new TMP_Text[0];

        [Header("劇情")]
        [SerializeField] private Button openingButton;
        [SerializeField] private Button endingButton;
        [SerializeField] private Image endingImage;
        [SerializeField] private TMP_Text endingText;

        private static readonly Color Silhouette = new Color(0.05f, 0.08f, 0.16f, 1f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.29f, 1f);
        private static readonly Color Dim = new Color(0.36f, 0.41f, 0.55f, 1f);

        private int _page;
        private int _opened;
        private int _selected;

        public bool IsOpen
        {
            get { return panel != null && panel.activeSelf; }
        }

        private static SaveData Data
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }

        private void Awake()
        {
            for (int i = 0; i < openButtons.Length; i++)
            {
                int page = i;
                Listen(openButtons[i], () => Open(page));
            }

            Listen(backButton, Close);
            Listen(openingButton, PlayOpening);
            Listen(endingButton, PlayEnding);
            for (int i = 0; i < tabs.Length; i++)
            {
                int page = i;
                Listen(tabs[i], () => ShowPage(page));
            }

            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                Listen(cells[i], () => Select(index));
            }

            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private static void Listen(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private void Update()
        {
            InputHandler input = InputHandler.Instance;
            bool storyOpen = story != null && story.IsPlaying;
            if (IsOpen && !storyOpen && input != null && input.PausePressed)
            {
                Close();
            }
        }

        public void Open()
        {
            Open(0);
        }

        public void Open(int page)
        {
            if (panel == null)
            {
                return;
            }

            panel.SetActive(true);
            Refresh();
            _opened = page;
            ShowPage(page);
            Select(FirstKnown(Data));
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            panel.SetActive(false);
            if (_opened < openButtons.Length && openButtons[_opened] != null)
            {
                openButtons[_opened].Select();
            }
        }

        /// <summary>第一隻收錄過的怪物；都沒有時回傳 0。</summary>
        public static int FirstKnown(SaveData save)
        {
            for (int i = 0; i < Bestiary.Entries.Length; i++)
            {
                if (Bestiary.Kills(save, Bestiary.Entries[i].Id) > 0)
                {
                    return i;
                }
            }

            return 0;
        }

        public void ShowPage(int page)
        {
            _page = page;
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null)
                {
                    pages[i].SetActive(i == page);
                }

                if (i < tabs.Length && tabs[i] != null)
                {
                    tabs[i].targetGraphic.color = i == page ? Color.white : new Color(0.55f, 0.6f, 0.7f, 1f);
                }
            }

            SetText(countText, CountText(page, Data));
        }

        /// <summary>右上角的完成度。</summary>
        public static string CountText(int page, SaveData save)
        {
            switch (page)
            {
                case 0:
                    return "已收錄 " + Bestiary.Discovered(save) + " / " + Bestiary.Entries.Length;
                case 1:
                    return "已解鎖 " + Achievements.UnlockedCount(save) + " / " + Achievements.All.Length;
                default:
                    return string.Empty;
            }
        }

        private void Refresh()
        {
            SaveData save = Data;
            for (int i = 0; i < portraits.Length && i < Bestiary.Entries.Length; i++)
            {
                BestiaryEntry entry = Bestiary.Entries[i];
                SetPortrait(portraits[i], entry.Id, Bestiary.Kills(save, entry.Id) > 0);
            }

            for (int i = 0; i < Achievements.All.Length && i < achievementNames.Length; i++)
            {
                Achievement item = Achievements.All[i];
                bool unlocked = Achievements.IsUnlocked(save, item.Id);
                achievementIcons[i].color = unlocked ? Gold : Dim;
                achievementNames[i].color = unlocked ? Gold : new Color(0.75f, 0.8f, 0.9f, 1f);
                SetText(achievementNames[i], item.Name);
                SetText(achievementTexts[i], item.Description);
                SetText(achievementProgress[i], unlocked ? "已解鎖"
                    : item.Goal > 1 ? Achievements.Progress(save, item) + " / " + item.Goal : "未解鎖");
            }

            bool ending = Story.EndingUnlocked(save);
            if (endingButton != null)
            {
                endingButton.interactable = ending;
            }

            if (endingImage != null)
            {
                endingImage.color = ending ? Color.white : Silhouette;
            }

            SetText(endingText, ending ? "結局" : "結局（通關第五關後解鎖）");
        }

        private void Select(int index)
        {
            if (index < 0 || index >= Bestiary.Entries.Length)
            {
                return;
            }

            _selected = index;
            BestiaryEntry entry = Bestiary.Entries[index];
            int kills = Bestiary.Kills(Data, entry.Id);
            bool known = kills > 0;
            SetPortrait(detailPortrait, entry.Id, known);
            SetText(detailName, known ? entry.Name : "？？？");
            SetText(detailKind, "第 " + entry.Level + " 關　" + entry.Kind);
            SetText(detailStats, known ? "HP " + entry.Hp + "　　擊敗 " + kills + " 次" : "擊敗一次後收錄");
            SetText(detailAbility, known ? entry.Ability : "尚無資料");
            SetText(detailCounter, known ? entry.Counter : "尚無資料");
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != null)
                {
                    cells[i].targetGraphic.color = i == _selected ? Color.white : new Color(0.5f, 0.56f, 0.7f, 1f);
                }
            }
        }

        private static void SetPortrait(Image image, string id, bool known)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = Resources.Load<Sprite>("Portraits/" + id);
            image.enabled = image.sprite != null;
            image.color = known ? Color.white : Silhouette;
        }

        private void PlayOpening()
        {
            if (story != null)
            {
                story.Play(Story.OpeningKey, Reselect);
            }
        }

        private void PlayEnding()
        {
            if (story != null && Story.EndingUnlocked(Data))
            {
                story.Play(Story.EndingKey, Reselect);
            }
        }

        private void Reselect()
        {
            if (_page < tabs.Length && tabs[_page] != null)
            {
                tabs[_page].Select();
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
