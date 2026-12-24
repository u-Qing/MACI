using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 結算畫面（FR-5、1.7、SDD §3.16）。LevelManager.LevelEnded 時顯示：
    /// 通關：評級、時間、傷害比、破壞部位、獲得核心（含首次通關獎勵）；失敗：無評級（TC-LVL-04）。
    /// 按鈕：重試（重新載入本關，計時與傷害比歸零）、返回關卡選擇；通關時多一個「下一關」，第五關改為「觀看結局」；失敗時顯示一則提示（FR-9.10）。
    /// 鍵盤焦點晚 0.6 秒才給按鈕，避免玩家還在連按 Space 閃避時直接跳走。掃描線與霓虹光效由 ResultFx 負責（FR-5.3）。
    /// </summary>
    public class ResultUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TMP_Text tipText;
        [Tooltip("結算表格，依序為時間、傷害比、破壞部位、核心、晶片。沒有設定時改用 detailText 一次列出。")]
        [SerializeField] private TMP_Text[] rowValues = new TMP_Text[0];
        [SerializeField] private TMP_Text[] rowNotes = new TMP_Text[0];
        [SerializeField] private Image rankBadge;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button nextButton;

        private static readonly string[] Tips =
        {
            "提示：閃避的衝刺期間不會受傷，留給躲不掉的彈幕。",
            "提示：前四關的封鎖戰清光後會出現修復包，HP 不夠時先撿再前進。",
            "提示：先打壞 Boss 的部位，牠會停住，也會少一招。",
            "提示：到技能樹解鎖技能，衝擊波可以一次清掉圍上來的怪物。",
            "提示：主選單的資料庫有每一種怪物的破解方式。",
            "提示：遠程怪血量比較少，先清掉牠們再處理近戰。",
            "提示：子彈快打中時才閃避，會變成精準閃避，接下來 2 秒傷害提高。"
        };

        private const float FocusDelay = 0.6f;

        private static int _tip = -1;

        private LevelManager _subscribed;
        private LevelData _next;
        private bool _showEnding;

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

            if (nextButton != null)
            {
                nextButton.onClick.AddListener(GoNext);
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

            FitTip();
            SetupNext(result);
            if (result.Victory)
            {
                SetText(titleText, "關卡完成：" + result.LevelName + (result.Threat > 0 ? "（威脅 " + result.Threat + "）" : string.Empty));
                SetText(rankText, result.Rank.ToString());
                if (rankText != null)
                {
                    rankText.color = RankColor(result.Rank);
                }

                if (rowValues.Length >= 5)
                {
                    ShowRows(result);
                    PlayFx(true);
                    return;
                }

                string cores = "獲得核心　+" + result.CoresGained;
                if (result.FirstClearBonus > 0)
                {
                    cores += "（首次通關 +" + result.FirstClearBonus + "）";
                }

                string chips = "獲得晶片　+" + result.ChipsGained;
                if (result.ChipsGained > 0)
                {
                    chips += "（" + ChipNote(result) + "）";
                }

                cores += "\n" + chips;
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

                if (rowValues.Length >= 5)
                {
                    ShowRows(result);
                }
                else
                {
                    SetText(detailText, string.Format(
                        "玩家 HP 歸零，沒有評級\n時間　{0}\n本次拾取的核心與晶片不保留",
                        LevelResult.FormatTime(result.Seconds)));
                }
            }

            PlayFx(result.Victory);
        }

        /// <summary>把結果填進表格（SDD §3.16）。失敗時核心與晶片為 0，並說明不保留。</summary>
        private void ShowRows(LevelResult result)
        {
            bool win = result.Victory;
            SetRow(0, LevelResult.FormatTime(result.Seconds), string.Empty);
            SetRow(1, Mathf.RoundToInt(result.DamageRatio * 100f) + "%", win ? "低於 20% 才有 S" : "HP 歸零");
            SetRow(2, result.PartsBroken + " / " + result.TotalParts, win ? "全部破壞才有 S" : string.Empty);
            SetRow(3, win ? "+" + result.CoresGained : "0",
                !win ? "這一場撿到的不保留" : result.FirstClearBonus > 0 ? "含首次通關 +" + result.FirstClearBonus : string.Empty);
            SetRow(4, win ? "+" + result.ChipsGained : "0",
                !win ? "這一場得到的不保留" : result.ChipsGained > 0 ? ChipNote(result) : string.Empty);
            SetText(detailText, win ? (result.NewBestRank ? "最佳評級更新！" : string.Empty) : "沒有評級，可以從關卡開頭重試");
            SetText(tipText, win
                ? WinTip(SkillHints.ResultTip(SkillHints.CountAvailable(SkillSystem.Instance)), result.OpenedThreat) : NextTip());
            if (rankBadge != null && rankText != null)
            {
                rankBadge.color = rankText.color;
            }
        }

        /// <summary>晶片的來源；威脅等級與強化有多給時才列出「額外」。</summary>
        public static string ChipNote(LevelResult result)
        {
            return "部位 +" + result.ChipsFromParts + "、評級 +" + result.ChipsFromRank +
                   (result.ChipsFromExtras > 0 ? "、額外 +" + result.ChipsFromExtras : string.Empty);
        }

        /// <summary>通關時的提示：可以強化的技能，以及新開放的威脅等級（FR-10.3）。</summary>
        public static string WinTip(string skillTip, int openedThreat)
        {
            if (openedThreat <= 0)
            {
                return skillTip;
            }

            string threat = "這一關開放威脅等級 " + openedThreat + "，可以在關卡選擇調高難度";
            return string.IsNullOrEmpty(skillTip) ? threat : skillTip + "　｜　" + threat;
        }

        private void SetRow(int index, string value, string note)
        {
            SetText(rowValues[index], value);
            if (index < rowNotes.Length)
            {
                SetText(rowNotes[index], note);
            }
        }

        /// <summary>提示固定一行，太長時縮小字，不超出視窗。</summary>
        private void FitTip()
        {
            if (tipText != null && !tipText.enableAutoSizing)
            {
                tipText.fontSizeMax = tipText.fontSize;
                tipText.fontSizeMin = 15f;
                tipText.enableAutoSizing = true;
                tipText.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private void PlayFx(bool victory)
        {
            if (panel == null)
            {
                return;
            }

            var fx = panel.GetComponent<ResultFx>();
            if (fx == null)
            {
                fx = panel.AddComponent<ResultFx>();
            }

            fx.Play(rankText != null ? rankText.rectTransform : null, rankText,
                victory ? new Color(0.25f, 0.9f, 1f, 1f) : new Color(1f, 0.3f, 0.4f, 1f));
        }

        /// <summary>失敗時輪流顯示一則提示，不會連續出現同一則。</summary>
        public static string NextTip()
        {
            _tip = (_tip + 1) % Tips.Length;
            return Tips[_tip];
        }

        /// <summary>通關時顯示「下一關」；最後一關改為「觀看結局」。失敗時隱藏，其餘兩個按鈕置中。</summary>
        private void SetupNext(LevelResult result)
        {
            LevelManager manager = LevelManager.Instance;
            LevelData level = manager != null ? manager.Level : null;
            LevelCatalog catalog = result.Victory && level != null ? LevelCatalog.Load() : null;
            _next = catalog != null ? LevelProgression.Next(catalog.levels, level) : null;
            _showEnding = result.Victory && _next == null && result.LevelId == "level5";
            bool show = nextButton != null && (_next != null || _showEnding);
            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(show);
                SetText(nextButton.GetComponentInChildren<TMP_Text>(true), _showEnding ? "觀看結局" : "下一關");
            }

            Place(retryButton, show ? -452f : -240f);
            Place(levelSelectButton, show ? 0f : 240f);
            Place(nextButton, 452f);
            StartCoroutine(Focus(show ? nextButton : retryButton));
        }

        private static IEnumerator Focus(Button button)
        {
            yield return new WaitForSecondsRealtime(FocusDelay);
            if (button != null)
            {
                button.Select();
            }
        }

        private static void Place(Button button, float x)
        {
            if (button != null)
            {
                var rect = (RectTransform)button.transform;
                rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            }
        }

        public void GoNext()
        {
            if (_next != null)
            {
                SceneLoader.Load(_next.sceneName);
            }
            else if (_showEnding)
            {
                StoryUI.PendingEnding = true;
                SceneLoader.Load(GameStateManager.MainMenuScene);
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
