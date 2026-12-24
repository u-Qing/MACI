using TMPro;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>暫停畫面上的關卡名稱、區域與經過時間。每次打開時更新一次（暫停中時間不會走）。</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class PauseInfo : MonoBehaviour
    {
        private void OnEnable()
        {
            LevelManager manager = LevelManager.Instance;
            var text = GetComponent<TMP_Text>();
            if (manager == null || manager.Level == null)
            {
                text.text = "測試場景"; // Sandbox 沒有關卡資料
                return;
            }

            Sector sector = manager.CurrentSector;
            float seconds = RankSystem.Instance != null ? RankSystem.Instance.ElapsedSeconds : 0f;
            if (ArenaDirector.Instance != null)
            {
                text.text = ArenaDirector.Instance.Status + "　時間 " + LevelResult.FormatTime(seconds);
                return;
            }

            text.text = "第 " + manager.Level.levelNumber + " 關　" + manager.Level.displayName +
                        (sector != null && sector.IsRoute ? "　岔路 " + sector.DisplayName
                            : sector != null ? "　區域 " + (sector.Index + 1) + "/" + manager.Sectors.Count : string.Empty) +
                        "　時間 " + LevelResult.FormatTime(seconds);
        }
    }
}
