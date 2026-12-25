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
            "提示：到技能樹解鎖技能；被圍住時用範圍技能，可以一次清掉一圈。",
            "提示：主選單的資料庫有每一種怪物的破解方式。",
            "提示：遠程怪血量比較少，先清掉牠們再處理近戰。",
            "提示：子彈快打中時才閃避，會變成精準閃避，接下來 2 秒傷害提高。",
            "提示：3 秒內接連擊敗怪物，第 3 隻起技能冷卻會變快。",
            "提示：想先熟悉關卡，可以在關卡選擇打開輕鬆模式，受到的傷害減半。",
            "提示：怪物貼上來時按住右鍵用近戰，傷害比開槍高，打中還會縮短專屬技能的冷卻。"
        };

        private const float FocusDelay = 0.6f;

        private static int _tip = -1;

        private LevelManager _subscribed;
        private LevelData _next;
        private bool _showEnding;
        private Image _killer;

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
            ShowKiller(result);
            ShowUnlocks(NewContent(result) ? result.LevelId : string.Empty);
            StartCoroutine(Celebrate(result));
            if (result.Arena != ArenaKind.None)
            {
                ShowArena(result);
                PlayFx(result.Victory || result.ArenaRecord);
                return;
            }

            if (result.Victory)
            {
                SetText(titleText, "關卡完成：" + result.LevelName + TitleNote(result));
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

        /// <summary>競技場的結算（FR-10.14、10.15）：沒有評級，大字是撐過的波數或擊敗的 Boss 數。</summary>
        private void ShowArena(LevelResult result)
        {
            bool rush = result.Arena == ArenaKind.BossRush;
            string score = rush ? result.ArenaScore + "/" + result.ArenaTotal : result.ArenaScore.ToString();
            string best = rush ? (result.ArenaBest > 0 ? "最快 " + LevelResult.FormatTime(result.ArenaBest) : "還沒有完成紀錄") : "最高 " + result.ArenaBest + " 波";
            SetText(titleText, ArenaMode.Name(result.Arena) + (result.Victory ? "　完成" : "　結束"));
            SetText(rankText, result.ArenaScore.ToString()); // 大字只放一個數字，才不會超出徽章
            if (rankText != null)
            {
                rankText.color = result.ArenaRecord ? RankColor(Rank.S) : RankColor(Rank.A);
            }

            if (rowValues.Length < 5)
            {
                SetText(detailText, "時間　" + LevelResult.FormatTime(result.Seconds) + "\n" + best);
                return;
            }

            SetRow(0, LevelResult.FormatTime(result.Seconds), result.Tally != null ? result.Tally.Describe() : string.Empty);
            SetRow(1, Mathf.RoundToInt(result.DamageRatio * 100f) + "%", string.Empty);
            Transform label = rowValues[2] != null ? rowValues[2].transform.parent.Find("RowLabel2") : null;
            SetText(label != null ? label.GetComponent<TMP_Text>() : null, rush ? "擊敗 Boss" : "撐過波數");
            SetRow(2, score, best);
            SetRow(3, "0", "競技場不保留核心");
            SetRow(4, "+" + result.ChipsFromExtras, rush ? "第一次完成 +" + ArenaMode.RushChips : "每 " + ArenaMode.WavesPerChip + " 波新紀錄 +1");
            SetText(detailText, result.ArenaRecord ? "新紀錄！" : string.Empty);
            SetText(tipText, result.Victory ? string.Empty : DefeatTip(result));
            if (rankBadge != null && rankText != null)
            {
                rankBadge.color = rankText.color;
            }
        }

        /// <summary>把結果填進表格（SDD §3.16）。失敗時核心與晶片為 0，並說明不保留。</summary>
        private void ShowRows(LevelResult result)
        {
            bool win = result.Victory;
            SetRow(0, LevelResult.FormatTime(result.Seconds), result.Tally != null ? result.Tally.Describe() : string.Empty);
            SetRow(1, Mathf.RoundToInt(result.DamageRatio * 100f) + "%", !win ? "HP 歸零" : result.Easy ? "輕鬆模式最高評級 A" : result.Rank == Rank.S && RankSystem.PerfectEnabled ? PerfectNote() : "低於 20% 才有 S");
            SetRow(2, result.PartsBroken + " / " + result.TotalParts, win && !result.Easy ? "全部破壞才有 S" : string.Empty);
            SetRow(3, win ? "+" + result.CoresGained : "0",
                !win ? "這一場撿到的不保留" : result.FirstClearBonus > 0 ? "含首次通關 +" + result.FirstClearBonus : string.Empty);
            SetRow(4, win ? "+" + result.ChipsGained : "0",
                !win ? "這一場得到的不保留" : result.ChipsGained > 0 ? ChipNote(result) : string.Empty);
            SetText(detailText, win ? (result.NewBestRank ? "最佳評級更新！" : string.Empty) : "沒有評級，可以從關卡開頭重試");
            string mission = MissionTip(result);
            // 完成任務時不再列技能提示，一行才放得下
            string skills = mission.Length > 0 ? string.Empty : SkillHints.ResultTip(SkillHints.CountAvailable(SkillSystem.Instance));
            SetText(tipText, win ? mission + WinTip(skills, result.OpenedThreat) : DefeatTip(result));
            if (rankBadge != null && rankText != null)
            {
                rankBadge.color = rankText.color;
            }
        }

        /// <summary>標題後面的括號：每日挑戰、威脅等級與規則數；都沒有時為空字串。</summary>
        public static string TitleNote(LevelResult result)
        {
            string note = result.Daily ? "每日挑戰" : result.Easy ? "輕鬆模式" : string.Empty;
            if (result.Threat > 0)
            {
                note += (note.Length > 0 ? "・" : string.Empty) + "威脅 " + result.Threat;
            }

            int rules = RunRules.Count(result.Rules);
            if (rules > 0)
            {
                note += (note.Length > 0 ? "・" : string.Empty) + "規則 " + rules;
            }

            return note.Length > 0 ? "（" + note + "）" : string.Empty;
        }

        /// <summary>拿到 S 之後，提示 SS 還差什麼（FR-10.13）。</summary>
        private static string PerfectNote()
        {
            LevelData level = LevelManager.Instance != null ? LevelManager.Instance.Level : null;
            return "SS：零受傷、" + LevelResult.FormatTime(RankSystem.PerfectSeconds(level)) + " 內";
        }

        /// <summary>晶片的來源；威脅等級、規則與強化有多給時才列出「額外」。</summary>
        public static string ChipNote(LevelResult result)
        {
            return "部位 +" + result.ChipsFromParts + "、評級 +" + result.ChipsFromRank +
                   (result.ChipsFromExtras > 0 ? "、額外 +" + result.ChipsFromExtras : string.Empty);
        }

        /// <summary>這次完成的任務；沒有時為空字串。</summary>
        public static string MissionTip(LevelResult result)
        {
            if (result.Missions == null || result.Missions.Count == 0)
            {
                return string.Empty;
            }

            var names = new string[result.Missions.Count];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = result.Missions[i].Text;
            }

            return "任務完成：" + string.Join("、", names) + "　";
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

        /// <summary>失敗提示（FR-10.18）：知道是被誰擊倒時說明破解方式，否則輪流顯示一般提示。</summary>
        public static string DefeatTip(LevelResult result)
        {
            string tip = Extras.DefeatCause ? result.KilledBy.Tip() : null;
            return tip ?? NextTip();
        }

        /// <summary>失敗時，徽章中間換成擊倒玩家的怪物。</summary>
        private void ShowKiller(LevelResult result)
        {
            BestiaryEntry entry = result.Victory || result.Arena != ArenaKind.None || !Extras.DefeatCause ? null : result.KilledBy.Entry;
            Sprite portrait = entry != null ? Resources.Load<Sprite>("Portraits/" + entry.Id) : null;
            if (portrait == null || rankBadge == null || rankText == null)
            {
                return;
            }

            _killer = UiKit.Pic(rankText.transform.parent, "Killer", "", UiKit.MC, 0f, 0f, 230f, 230f, "#FFFFFFFF");
            _killer.rectTransform.position = rankBadge.rectTransform.position;
            _killer.sprite = portrait;
            rankText.enabled = false;
        }

        /// <summary>過關音效之後，再播放完成任務、新開放或新紀錄的音效。</summary>
        private static IEnumerator Celebrate(LevelResult result)
        {
            bool mission = result.Missions != null && result.Missions.Count > 0;
            bool unlocked = NewContent(result) && Unlocks.After(result.LevelId).Count > 0;
            if (!mission && !unlocked && !result.ArenaRecord)
            {
                yield break;
            }

            yield return new WaitForSecondsRealtime(1.2f);
            AudioManager.PlaySfx(result.ArenaRecord ? Sfx.Record : Sfx.Mission);
        }

        /// <summary>第一次通關才會開放新內容；重玩、失敗與競技場都不會。</summary>
        public static bool NewContent(LevelResult result)
        {
            return Extras.Active && result.Victory && result.FirstClear && result.Arena == ArenaKind.None;
        }

        /// <summary>在視窗上方列出通關 levelId 後開放的內容；沒有時清掉。</summary>
        public void ShowUnlocks(string levelId)
        {
            if (panel != null)
            {
                UnlockCards.Show(panel.transform, Unlocks.After(levelId));
            }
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
            bool campaign = result.Victory && result.Arena == ArenaKind.None;
            LevelCatalog catalog = campaign && level != null ? LevelCatalog.Load() : null;
            _next = catalog != null ? LevelProgression.Next(catalog.levels, level) : null;
            _showEnding = campaign && _next == null && result.LevelId == "level5";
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
                case Rank.SS:
                    return new Color(1f, 0.48f, 0.86f, 1f);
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
