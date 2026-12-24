using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>一種外觀：角色配色或子彈顏色。</summary>
    public sealed class Cosmetic
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Color;
        public readonly int Price;

        public Cosmetic(string id, string name, string color, int price)
        {
            Id = id;
            Name = name;
            Color = color;
            Price = price;
        }
    }

    /// <summary>
    /// 外觀（FR-10.21）：用晶片購買角色配色與子彈顏色，買過就能隨時更換。只改圖片，不影響任何數值。
    /// 配色四名角色共用。買過的記在 SaveData.playerData.seen 的 own_{種類}_{id}，目前使用的記在 suit 與 bullet。
    /// 圖片在 Resources/Cosmetics；缺圖時整個功能不出現，維持原本的外觀。
    /// </summary>
    public static class Cosmetics
    {
        public const string Suit = "suit";
        public const string Bullet = "bullet";
        public const string Folder = "Cosmetics/";

        // 存檔記的是位置，新的外觀只能加在最後面；第一個是免費的預設外觀
        public static readonly Cosmetic[] Suits =
        {
            new Cosmetic("default", "原色", "#3DEBFF", 0),
            new Cosmetic("crimson", "緋紅", "#FF5C6E", 4),
            new Cosmetic("gold", "黃金", "#FFD24A", 6),
            new Cosmetic("shadow", "暗夜", "#8C96B8", 6)
        };

        public static readonly Cosmetic[] Bullets =
        {
            new Cosmetic("default", "青光", "#3DEBFF", 0),
            new Cosmetic("ember", "橘焰", "#FF9A3C", 3),
            new Cosmetic("leaf", "翠綠", "#5CFFA0", 3),
            new Cosmetic("violet", "紫電", "#B98CFF", 3),
            new Cosmetic("rose", "霓虹粉", "#FF6CB8", 3),
            new Cosmetic("gold", "金色", "#FFD24A", 5)
        };

        /// <summary>圖片已經安裝，而且功能沒有關閉。</summary>
        public static bool Available
        {
            get { return Extras.Cosmetics && BulletSprite(Bullets[1]) != null; }
        }

        /// <summary>這一場的角色配色；自動測試操作時一律是預設。</summary>
        public static Cosmetic CurrentSuit
        {
            get { return Current(Suit); }
        }

        public static Cosmetic CurrentBullet
        {
            get { return Current(Bullet); }
        }

        private static Cosmetic Current(string kind)
        {
            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            return Extras.Cosmetics && Extras.Active ? Selected(save, kind) : All(kind)[0];
        }

        public static Cosmetic[] All(string kind)
        {
            return kind == Suit ? Suits : Bullets;
        }

        // ---------------- 擁有與選擇 ----------------

        public static bool Owned(SaveData save, string kind, Cosmetic item)
        {
            return item.Price <= 0 || save != null && save.HasSeen(OwnKey(kind, item));
        }

        /// <summary>目前選的外觀；沒選過、資料不合理或沒買過時是預設。</summary>
        public static Cosmetic Selected(SaveData save, string kind)
        {
            Cosmetic[] items = All(kind);
            int index;
            if (save == null || save.playerData.seen == null || !save.playerData.seen.TryGetValue(kind, out index) ||
                index < 0 || index >= items.Length || !Owned(save, kind, items[index]))
            {
                return items[0];
            }

            return items[index];
        }

        /// <summary>換上買過的外觀；沒買過時不變並回傳 false。呼叫端負責存檔。</summary>
        public static bool Select(SaveData save, string kind, Cosmetic item)
        {
            int index = System.Array.IndexOf(All(kind), item);
            if (save == null || index < 0 || !Owned(save, kind, item))
            {
                return false;
            }

            if (save.playerData.seen == null)
            {
                save.playerData.seen = new Dictionary<string, int>();
            }

            save.playerData.seen[kind] = index;
            return true;
        }

        /// <summary>記下已經買過；扣晶片由呼叫端先完成。</summary>
        public static void Grant(SaveData save, string kind, Cosmetic item)
        {
            if (save != null && item.Price > 0)
            {
                save.MarkSeen(OwnKey(kind, item));
            }
        }

        private static string OwnKey(string kind, Cosmetic item)
        {
            return "own_" + kind + "_" + item.Id;
        }

        // ---------------- 圖片 ----------------

        /// <summary>子彈的圖；預設外觀或缺圖時回傳 null，維持原本的圖。</summary>
        public static Sprite BulletSprite(Cosmetic item)
        {
            return item == null || item.Price <= 0 ? null : Resources.Load<Sprite>(Folder + "bullet_" + item.Id);
        }

        /// <summary>換過配色的角色圖所在的資料夾；預設配色時是角色原本的資料夾。</summary>
        public static string FolderOf(Hero hero, Cosmetic suit)
        {
            return suit == null || suit.Price <= 0 ? HeroSkin.Folder + hero.Id + "/" : Folder + suit.Id + "/" + hero.Id + "/";
        }
    }
}
