using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>主選單左上的進度卡：使用的角色、已通關數、核心與晶片。新存檔顯示「尚未開始」。</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class MenuProgress : MonoBehaviour
    {
        [SerializeField] private Image avatar;
        [SerializeField] private TMP_Text heroName;

        private void Start()
        {
            Refresh();
        }

        public void Refresh()
        {
            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            LevelCatalog catalog = LevelCatalog.Load();
            List<LevelData> playable = LevelProgression.Playable(catalog != null ? catalog.levels : null);
            GetComponent<TMP_Text>().text = TwoLines(Describe(playable, save));
            Hero hero = HeroRoster.Selected(save);
            if (heroName != null)
            {
                heroName.text = hero.Name;
            }

            if (avatar != null)
            {
                avatar.sprite = HeroSkin.Load(hero, "avatar");
                avatar.enabled = avatar.sprite != null;
            }
        }

        /// <summary>在第一個分隔處換行，放進進度卡。</summary>
        public static string TwoLines(string text)
        {
            int cut = text.IndexOfAny(new[] { '　', '，' });
            return cut < 0 ? text : text.Substring(0, cut) + "\n" + text.Substring(cut + 1);
        }

        /// <summary>組出進度文字；save 為 null 或沒有紀錄時視為新遊戲。</summary>
        public static string Describe(IList<LevelData> playable, SaveData save)
        {
            int total = playable != null ? playable.Count : 0;
            int cleared = 0;
            for (int i = 0; i < total; i++)
            {
                if (save != null && playable[i] != null && save.HasCleared(playable[i].levelId))
                {
                    cleared++;
                }
            }

            int cores = save != null ? save.playerData.energyCores : 0;
            int chips = save != null ? save.playerData.cyberChips : 0;
            if (cleared == 0 && cores == 0 && chips == 0)
            {
                return "尚未開始，按「開始遊戲」";
            }

            return "已通關 " + cleared + " / " + total + "　核心 " + cores + "　晶片 " + chips;
        }
    }
}
