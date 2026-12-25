using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>第一次通關某一關後開放的內容。</summary>
    public sealed class Unlock
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Detail;
        public readonly string Color;
        public readonly Sprite Icon;

        /// <summary>圖示是單色圖，要染成 Color；角色頭像維持原色。</summary>
        public readonly bool TintIcon;

        public Unlock(string id, string title, string detail, string color, Sprite icon, bool tintIcon)
        {
            Id = id;
            Title = title;
            Detail = detail;
            Color = color;
            Icon = icon;
            TintIcon = tintIcon;
        }
    }

    /// <summary>
    /// 結算畫面「新開放」要列出的內容（FR-10.22）：角色、每日挑戰與規則、競技場。
    /// 開放條件以各功能自己的判斷為準，這裡只負責說明；威脅等級寫在結算的提示列，不重複。
    /// </summary>
    public static class Unlocks
    {
        private const string FirstLevel = "level1"; // 關卡依序解鎖，所以第一次通關的一定是第 1 關
        private const string Gold = "#FFD24A";

        /// <summary>第一次通關 levelId 時開放的內容；沒有時為空清單。</summary>
        public static List<Unlock> After(string levelId)
        {
            var list = new List<Unlock>();
            if (Extras.Heroes)
            {
                foreach (Hero hero in HeroRoster.All)
                {
                    if (hero.UnlockLevel > 0 && levelId == "level" + hero.UnlockLevel)
                    {
                        KitInfo kit = Extras.Kits ? HeroKits.InfoOf(hero) : null;
                        list.Add(new Unlock(hero.Id, "新角色：" + hero.Name, kit != null ? "專屬技能「" + kit.SkillName + "」，到關卡選擇換角色"
                                : hero.Role + "，到關卡選擇換角色", hero.Color,
                            HeroSkin.Load(hero, "avatar"), false));
                    }
                }
            }

            if (levelId == FirstLevel && Extras.Daily && Extras.Rules)
            {
                list.Add(new Unlock("daily", "每日挑戰與規則", "在關卡選擇左下方打開", Gold, Icon("ex_daily"), true));
            }

            if (levelId == ArenaMode.LevelId && Extras.Arena)
            {
                list.Add(new Unlock("arena", "無盡模式與 Boss 連戰", "在關卡選擇的「競技場」開始", "#FF5C8A", Icon("ex_arena"), true));
            }

            return list;
        }

        private static Sprite Icon(string file)
        {
            return Resources.Load<Sprite>("UI/" + file);
        }
    }
}
