using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 主選單的「角色」頁（擴充版）：四名角色的全身圖與人物設定，也可以在這裡換使用的角色。
    /// 還沒開放的角色一樣看得到資料，只是不能使用。
    /// </summary>
    public class CharactersUI : MonoBehaviour
    {
        /// <summary>文字欄位，順序和 Values 相同。</summary>
        public static readonly string[] Fields =
        {
            "Job", "Age", "Body", "Likes", "Dislikes", "Habit", "Fear", "Goal", "Story", "Bonds", "Style"
        };

        private const float TallestCm = 191f;
        private const float TallestHeight = 551f;

        [SerializeField] private GameObject panel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button useButton;
        [SerializeField] private MenuProgress progress;
        [Tooltip("順序同 HeroRoster。")]
        [SerializeField] private Button[] tabs = new Button[0];
        [SerializeField] private Image[] avatars = new Image[0];
        [SerializeField] private Sprite[] arts = new Sprite[0];
        [SerializeField] private Image art;
        [SerializeField] private Image artLine;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text roleText;
        [SerializeField] private TMP_Text quoteText;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text[] fields = new TMP_Text[0];

        private int _index;

        public bool IsOpen
        {
            get { return panel != null && panel.activeSelf; }
        }

        private static SaveData Save
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }

        private void Awake()
        {
            openButton.onClick.AddListener(Open);
            backButton.onClick.AddListener(Close);
            useButton.onClick.AddListener(Use);
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].onClick.AddListener(() => Show(index));
            }

            panel.SetActive(false);
        }

        private void Update()
        {
            InputHandler input = InputHandler.Instance;
            if (IsOpen && input != null && input.PausePressed)
            {
                Close();
            }
        }

        public void Open()
        {
            panel.SetActive(true);
            IReadOnlyList<Hero> heroes = HeroRoster.All;
            Hero selected = HeroRoster.Selected(Save);
            int index = 0;
            for (int i = 0; i < heroes.Count && i < avatars.Length; i++)
            {
                avatars[i].sprite = HeroSkin.Load(heroes[i], "avatar");
                avatars[i].enabled = avatars[i].sprite != null;
                index = heroes[i] == selected ? i : index;
            }

            Show(index);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            panel.SetActive(false);
            openButton.Select();
        }

        public void Show(int index)
        {
            Hero hero = HeroRoster.All[index];
            HeroProfile profile = HeroProfiles.Find(hero.Id);
            Color color;
            ColorUtility.TryParseHtmlString(hero.Color, out color);
            _index = index;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].targetGraphic.color = i == index ? Color.white : new Color(0.55f, 0.6f, 0.7f, 1f);
            }

            art.sprite = arts[index];
            art.rectTransform.sizeDelta = new Vector2(art.rectTransform.sizeDelta.x, TallestHeight * profile.HeightCm / TallestCm / profile.BodyRatio);
            artLine.color = color;
            nameText.text = hero.Name + "　" + profile.RealName;
            roleText.text = hero.Role;
            roleText.color = color;
            quoteText.text = "「" + hero.Quote + "」";
            quoteText.color = color;
            string[] values = Values(profile);
            for (int i = 0; i < fields.Length; i++)
            {
                fields[i].text = values[i];
            }

            Refresh();
        }

        public static string[] Values(HeroProfile profile)
        {
            return new[]
            {
                profile.Job, profile.Age, profile.Body, profile.Likes, profile.Dislikes, profile.Habit, profile.Fear, profile.Goal,
                profile.Story, profile.Bonds, profile.Style + "\n強項：" + profile.Strength + "\n弱點：" + profile.Weakness
            };
        }

        private void Use()
        {
            if (!HeroRoster.Select(Save, HeroRoster.All[_index]))
            {
                return;
            }

            SaveSystem.Instance.Save();
            AudioManager.PlaySfx(Sfx.Equip);
            progress.Refresh();
            Refresh();
        }

        private void Refresh()
        {
            Hero hero = HeroRoster.All[_index];
            bool unlocked = HeroRoster.IsUnlocked(Save, hero);
            bool chosen = hero == HeroRoster.Selected(Save);
            stateText.text = chosen ? "使用中" : unlocked ? "已開放" : "通關第 " + hero.UnlockLevel + " 關後開放";
            useButton.interactable = unlocked && !chosen;
        }
    }
}
