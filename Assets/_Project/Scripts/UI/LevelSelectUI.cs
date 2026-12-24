using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡選擇（FR-1.8、1.9、7.1、SDD §3.13）。
    /// - 只列出已實作的關卡；依 LevelProgression 顯示鎖定狀態，最佳評級與時間來自存檔。
    /// - 「技能樹」開啟 SkillTreeUI；「返回」回主選單；ESC 先關技能樹或挑戰視窗，再按一次回主選單。
    /// 卡片由 cardTemplate（停用的子物件）複製而來。
    /// </summary>
    public class LevelSelectUI : MonoBehaviour
    {
        [SerializeField] private RectTransform listRoot;
        [SerializeField] private LevelCardView cardTemplate;
        [SerializeField] private TMP_Text coreText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button skillTreeButton;
        [SerializeField] private Button backButton;
        [SerializeField] private SkillTreeUI skillTree;

        private readonly List<LevelCardView> _cards = new List<LevelCardView>();
        private LevelCatalog _catalog;

        private void Start()
        {
            _catalog = LevelCatalog.Load();
            if (cardTemplate != null)
            {
                cardTemplate.gameObject.SetActive(false);
            }

            if (skillTreeButton != null)
            {
                skillTreeButton.onClick.AddListener(OpenSkillTree);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(BackToMainMenu);
            }

            Refresh();
        }

        private void OnEnable()
        {
            ResourceSystem resources = ResourceSystem.Instance;
            if (resources != null)
            {
                resources.CoresChanged += HandleCoresChanged;
            }
        }

        private void OnDisable()
        {
            ResourceSystem resources = ResourceSystem.Instance;
            if (resources != null)
            {
                resources.CoresChanged -= HandleCoresChanged;
            }
        }

        private void Update()
        {
            InputHandler input = InputHandler.Instance;
            if (input == null || !input.PausePressed)
            {
                return;
            }

            if (HeroPicker.Instance != null && HeroPicker.Instance.IsOpen)
            {
                HeroPicker.Instance.Back();
            }
            else if (skillTree != null && skillTree.IsOpen)
            {
                skillTree.Close();
            }
            else if (ChallengeUI.Instance == null || !ChallengeUI.Instance.CloseWindow())
            {
                BackToMainMenu();
            }
        }

        public void Refresh()
        {
            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            List<LevelData> playable = LevelProgression.Playable(_catalog != null ? _catalog.levels : null);

            foreach (LevelCardView card in _cards)
            {
                if (card != null)
                {
                    Destroy(card.gameObject);
                }
            }

            _cards.Clear();
            LevelCardView firstUnlocked = null;
            if (cardTemplate != null && listRoot != null)
            {
                foreach (LevelData level in playable)
                {
                    LevelCardView card = Instantiate(cardTemplate, listRoot);
                    card.name = "Card_" + level.levelId;
                    card.gameObject.SetActive(true);
                    bool unlocked = LevelProgression.IsUnlocked(playable, level, save);
                    card.Bind(level, unlocked, save, Play);
                    _cards.Add(card);
                    if (unlocked && firstUnlocked == null)
                    {
                        firstUnlocked = card;
                    }
                }
            }

            if (firstUnlocked != null && firstUnlocked.Button != null)
            {
                firstUnlocked.Button.Select();
            }

            ShowMessage(playable.Count == 0 ? "沒有可遊玩的關卡（請執行選單 CyberInvasion/4）" : string.Empty);
            UpdateCores();
        }

        public void Play(LevelData level)
        {
            if (level == null)
            {
                return;
            }

            Debug.Log("[LevelSelect] 進入 " + level.levelId + "（" + level.sceneName + "）");
            SceneLoader.Load(level.sceneName);
        }

        public void OpenSkillTree()
        {
            if (skillTree != null)
            {
                skillTree.Open();
            }
        }

        public void BackToMainMenu()
        {
            SceneLoader.Load(GameStateManager.MainMenuScene);
        }

        public void ShowMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message;
            }
        }

        private void HandleCoresChanged(int held, int run)
        {
            UpdateCores();
        }

        private void UpdateCores()
        {
            if (coreText == null)
            {
                return;
            }

            int cores = ResourceSystem.Instance != null ? ResourceSystem.Instance.EnergyCores : 0;
            coreText.text = "高能核心 " + cores;
        }
    }
}
