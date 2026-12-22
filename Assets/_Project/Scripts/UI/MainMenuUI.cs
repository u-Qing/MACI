using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 主選單（FR-7.1、SDD §3.13）：開始遊戲 → 關卡選擇；製作群；離開遊戲。
    /// 「設定」於 T26（M4）加入。
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private CreditsUI credits;
        [SerializeField] private TMP_Text versionText;

        private void Start()
        {
            if (startButton != null)
            {
                startButton.onClick.AddListener(StartGame);
            }

            if (creditsButton != null)
            {
                creditsButton.onClick.AddListener(OpenCredits);
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(Quit);
            }

            if (versionText != null)
            {
                versionText.text = "v" + Application.version + (Debug.isDebugBuild ? "  Development" : string.Empty);
            }

            if (startButton != null)
            {
                startButton.Select();
            }
        }

        private void Update()
        {
            InputHandler input = InputHandler.Instance;
            if (input != null && input.PausePressed && credits != null && credits.IsOpen)
            {
                credits.Close();
            }
        }

        public void StartGame()
        {
            SceneLoader.Load(GameStateManager.LevelSelectScene);
        }

        public void OpenCredits()
        {
            if (credits != null)
            {
                credits.Open();
            }
        }

        public void Quit()
        {
            Debug.Log("[Menu] 離開遊戲");
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Save();
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
