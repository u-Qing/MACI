using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 結算畫面（FR-5、1.7、SDD §3.16）。LevelManager.LevelEnded 時顯示：
    /// 通關：評級、時間、傷害比、破壞部位、獲得核心（含首次通關獎勵）；失敗：無評級（TC-LVL-04）。
    /// 按鈕：重試（重新載入本關，計時與傷害比歸零）、返回關卡選擇。掃描線與霓虹光效為 P2（FR-5.3）。
    /// </summary>
    public class ResultUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button levelSelectButton;

        private LevelManager _subscribed;

        private void Awake()
        {
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(Retry);
            }

            if (levelSelectButton != null)
            {
                levelSelectButton.onClick.AddListener(BackToLevelSelect);
            }

            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private void Start()
        {
            _subscribed = LevelManager.Instance;
            if (_subscribed != null)
            {
                _subscribed.LevelEnded += Show;
            }
        }

        private void OnDestroy()
        {
            if (_subscribed != null)
            {
                _subscribed.LevelEnded -= Show;
            }
        }

        public void Show(LevelResult result)
        {
            if (result == null)
            {
                return;
            }

            if (panel != null)
            {
                panel.SetActive(true);
            }

            if (result.Victory)
            {
                SetText(titleText, "關卡完成：" + result.LevelName);
                SetText(rankText, result.Rank.ToString());
                if (rankText != null)
                {
                    rankText.color = RankColor(result.Rank);
                }

                string cores = "獲得核心　+" + result.CoresGained;
                if (result.FirstClearBonus > 0)
                {
                    cores += "（首次通關 +" + result.FirstClearBonus + "）";
                }

                SetText(detailText, string.Format(
                    "時間　{0}\n傷害比　{1:P0}\n破壞部位　{2}/{3}\n{4}{5}",
                    LevelResult.FormatTime(result.Seconds), result.DamageRatio, result.PartsBroken, result.TotalParts,
                    cores, result.NewBestRank ? "\n最佳評級更新！" : string.Empty));
            }
            else
            {
                SetText(titleText, "任務失敗");
                SetText(rankText, "—");
                if (rankText != null)
                {
                    rankText.color = new Color(0.6f, 0.6f, 0.7f, 1f);
                }

                SetText(detailText, string.Format(
                    "玩家 HP 歸零，沒有評級\n時間　{0}\n本次拾取的核心不保留",
                    LevelResult.FormatTime(result.Seconds)));
            }
        }

        public void Retry()
        {
            SceneLoader.ReloadCurrent();
        }

        public void BackToLevelSelect()
        {
            SceneLoader.Load(GameStateManager.LevelSelectScene);
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }

        /// <summary>評級顏色，關卡選擇也使用同一組。</summary>
        internal static Color RankColor(Rank rank)
        {
            switch (rank)
            {
                case Rank.S:
                    return new Color(1f, 0.85f, 0.2f, 1f);
                case Rank.A:
                    return new Color(0.3f, 1f, 0.9f, 1f);
                case Rank.B:
                    return new Color(0.6f, 0.5f, 1f, 1f);
                default:
                    return new Color(0.8f, 0.8f, 0.85f, 1f);
            }
        }
    }
}
