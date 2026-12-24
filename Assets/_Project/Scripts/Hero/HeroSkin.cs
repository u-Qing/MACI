using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>角色的圖片（FR-11.1）：從 Resources/Characters 讀取。缺圖時維持原本的特務外觀。</summary>
    public static class HeroSkin
    {
        public const int MoveFrames = 6;
        public const string Folder = "Characters/";

        /// <param name="file">例如 portrait、avatar、player_dodge。</param>
        public static Sprite Load(Hero hero, string file)
        {
            return hero != null ? Resources.Load<Sprite>(Folder + hero.Id + "/" + file) : null;
        }

        /// <summary>換上配色的角色圖（FR-10.21）；沒有那張圖時用原本的。</summary>
        public static Sprite Load(Hero hero, Cosmetic suit, string file)
        {
            Sprite dressed = hero != null ? Resources.Load<Sprite>(Cosmetics.FolderOf(hero, suit) + file) : null;
            return dressed != null ? dressed : Load(hero, file);
        }

        /// <summary>走路的六張圖；缺任何一張時回傳 null。</summary>
        public static Sprite[] LoadMoves(Hero hero, Cosmetic suit)
        {
            var frames = new Sprite[MoveFrames];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = Load(hero, suit, "player_move_" + i);
                if (frames[i] == null)
                {
                    return null;
                }
            }

            return frames;
        }

        /// <summary>血條左邊的頭像換成目前的角色。</summary>
        public static void DressHud()
        {
            if (HeroRoster.Current == HeroRoster.Default)
            {
                return;
            }

            GameObject avatar = GameObject.Find("HUD/Avatar");
            Image image = avatar != null ? avatar.GetComponent<Image>() : null;
            Sprite sprite = Load(HeroRoster.Current, "avatar");
            if (image != null && sprite != null)
            {
                image.sprite = sprite;
            }
        }
    }
}
