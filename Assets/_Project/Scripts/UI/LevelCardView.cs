using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>關卡選擇的一張卡片：名稱、最佳評級／時間、鎖定狀態。由 LevelSelectUI 複製樣板建立。</summary>
    public class LevelCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TMP_Text rankText;

        public LevelData Level { get; private set; }

        public bool Unlocked { get; private set; }

        public Button Button
        {
            get { return button; }
        }

        public void Bind(LevelData level, bool unlocked, SaveData save, Action<LevelData> onClick)
        {
            Level = level;
            Unlocked = unlocked;
            if (titleText != null)
            {
                titleText.text = "第 " + level.levelNumber + " 關　" + level.displayName;
            }

            Rank rank = Rank.C;
            bool cleared = save != null && save.TryGetBestRank(level.levelId, out rank);

            int bestSeconds = 0;
            bool hasTime = save != null && save.playerData.bestTimeSec != null &&
                           save.playerData.bestTimeSec.TryGetValue(level.levelId, out bestSeconds);

            if (detailText != null)
            {
                if (!unlocked)
                {
                    detailText.text = "<color=#8A8FA8>通關前一關後解鎖</color>";
                }
                else if (cleared)
                {
                    detailText.text = "最佳時間 " + (hasTime ? LevelResult.FormatTime(bestSeconds) : "--:--") +
                                      "　S：" + LevelResult.FormatTime(level.t1) + " 內・受傷低於 20%・部位全破";
                }
                else
                {
                    detailText.text = "尚未通關　S：" + LevelResult.FormatTime(level.t1) + " 內・受傷低於 20%・部位全破";
                }
            }

            if (rankText != null)
            {
                rankText.text = !unlocked ? "鎖" : (cleared ? rank.ToString() : "-");
                rankText.color = !unlocked ? new Color(0.5f, 0.52f, 0.6f) : RankColor(rank, cleared);
            }

            if (background != null)
            {
                background.color = unlocked ? new Color(0.06f, 0.12f, 0.24f, 0.95f) : new Color(0.08f, 0.08f, 0.1f, 0.9f);
            }

            if (button != null)
            {
                button.interactable = unlocked;
                button.onClick.RemoveAllListeners();
                if (unlocked && onClick != null)
                {
                    button.onClick.AddListener(() => onClick(level));
                }
            }
        }

        private static Color RankColor(Rank rank, bool cleared)
        {
            if (!cleared)
            {
                return new Color(0.7f, 0.72f, 0.8f);
            }

            switch (rank)
            {
                case Rank.S:
                    return new Color(1f, 0.85f, 0.2f);
                case Rank.A:
                    return new Color(0.2f, 0.95f, 1f);
                case Rank.B:
                    return new Color(0.55f, 1f, 0.55f);
                default:
                    return Color.white;
            }
        }
    }
}
