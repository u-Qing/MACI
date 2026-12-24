using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 外觀畫面（FR-10.21），從「選擇角色」打開。沒買過的要點兩次才會購買，避免誤花晶片；買到後直接換上並存檔。
    /// </summary>
    public class CosmeticShop : MonoBehaviour
    {
        private const string Bright = "#EAF4FFFF";
        private const string Muted = "#9DB0D6FF";
        private const string Gold = "#FFD24AFF";

        private sealed class Card
        {
            public string Kind;
            public Cosmetic Item;
            public Image Line;
            public Image Picture;
            public TMP_Text State;
        }

        private readonly List<Card> _cards = new List<Card>();
        private TMP_Text _chips;
        private TMP_Text _note;
        private Card _asking;

        public bool IsOpen
        {
            get { return gameObject.activeSelf; }
        }

        private static SaveData Save
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }

        public static CosmeticShop Create(Transform parent)
        {
            RectTransform root = UiKit.Node(parent, "Cosmetics", UiKit.MC, 0f, 0f, 1920f, 1080f);
            var shop = root.gameObject.AddComponent<CosmeticShop>();
            shop.Build(root);
            root.gameObject.SetActive(false);
            return shop;
        }

        private void Build(Transform root)
        {
            UiKit.Pic(root, "Dim", "", UiKit.MC, 0f, 0f, 4000f, 3000f, "#04070FFF").raycastTarget = true; // 擋住後面的角色卡片
            UiKit.Txt(root, "Title", "外觀", 56f, UiKit.MC, -588f, 448f, 500f, 80f, "LB", Bright);
            _chips = UiKit.Txt(root, "Chips", string.Empty, 34f, UiKit.MC, 588f, 448f, 500f, 50f, "R", "#C9A8FFFF");
            UiKit.Txt(root, "SuitTitle", "角色配色", 32f, UiKit.MC, 0f, 342f, 1000f, 46f, "CB", Muted);
            Row(root, Cosmetics.Suit, 142f, 330f, 340f, 200f, 200f);
            UiKit.Txt(root, "BulletTitle", "子彈顏色", 32f, UiKit.MC, 0f, -68f, 1000f, 46f, "CB", Muted);
            Row(root, Cosmetics.Bullet, -218f, 256f, 230f, 170f, 85f);
            _note = UiKit.Txt(root, "Note", string.Empty, 27f, UiKit.MC, 0f, -366f, 1400f, 42f, "C", "#FFB37AFF");
            UiKit.Btn(root, "Done", "返回", 32f, 0f, -444f, 300f, 72f, "#0A1228F2", "#3DEBFFFF").onClick.AddListener(Close);
        }

        private void Row(Transform root, string kind, float y, float width, float height, float pictureWidth, float pictureHeight)
        {
            Cosmetic[] items = Cosmetics.All(kind);
            for (int i = 0; i < items.Length; i++)
            {
                Cosmetic item = items[i];
                string color = item.Color + "FF";
                Button button = UiKit.Btn(root, kind + "_" + item.Id, string.Empty, 20f, (i - (items.Length - 1) * 0.5f) * (width + 24f), y, width, height, "#0A1228FF", color);
                var card = new Card { Kind = kind, Item = item, Line = button.transform.Find("Line").GetComponent<Image>() };
                card.Picture = UiKit.Pic(button.transform, "Picture", "", UiKit.MC, 0f, height * 0.5f - pictureHeight * 0.5f - 18f, pictureWidth, pictureHeight, "#FFFFFFFF");
                UiKit.Txt(button.transform, "Name", item.Name, 32f, UiKit.MC, 0f, -height * 0.5f + 82f, width - 30f, 44f, "CB", color);
                card.State = UiKit.Txt(button.transform, "State", string.Empty, 25f, UiKit.MC, 0f, -height * 0.5f + 38f, width - 30f, 38f, "C", Bright);
                button.onClick.AddListener(() => Choose(card));
                _cards.Add(card);
            }
        }

        public void Open()
        {
            _asking = null;
            _note.text = "只改變外觀，不影響數值";
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            if (HeroPicker.Instance != null)
            {
                HeroPicker.Instance.Refresh();
            }
        }

        private void Choose(Card card)
        {
            SaveData save = Save;
            if (save == null)
            {
                return;
            }

            if (!Cosmetics.Owned(save, card.Kind, card.Item))
            {
                if (!Buy(save, card))
                {
                    Refresh();
                    return;
                }
            }
            else
            {
                AudioManager.PlaySfx(Sfx.Equip);
            }

            _asking = null;
            _note.text = "已換上「" + card.Item.Name + "」";
            Cosmetics.Select(save, card.Kind, card.Item);
            SaveSystem.Instance.Save();
            Refresh();
        }

        /// <summary>第一次點只詢問，第二次才扣晶片。</summary>
        private bool Buy(SaveData save, Card card)
        {
            int price = card.Item.Price;
            ResourceSystem resources = ResourceSystem.Instance;
            if (resources == null || resources.CyberChips < price)
            {
                _asking = null;
                _note.text = "晶片不夠，還差 " + (price - (resources != null ? resources.CyberChips : 0)) + " 個";
                return false;
            }

            if (_asking != card)
            {
                _asking = card;
                _note.text = "再點一次，用 " + price + " 個晶片購買「" + card.Item.Name + "」";
                return false;
            }

            if (!resources.SpendChips(price))
            {
                return false;
            }

            Cosmetics.Grant(save, card.Kind, card.Item);
            AudioManager.PlaySfx(Sfx.Buy);
            Debug.Log("[Cosmetics] 購買「" + card.Item.Name + "」，花費 " + price + " 個晶片");
            return true;
        }

        private void Refresh()
        {
            SaveData save = Save;
            Hero hero = HeroRoster.Selected(save);
            _chips.text = "晶片 " + (ResourceSystem.Instance != null ? ResourceSystem.Instance.CyberChips : 0);
            foreach (Card card in _cards)
            {
                bool owned = Cosmetics.Owned(save, card.Kind, card.Item);
                bool chosen = Cosmetics.Selected(save, card.Kind) == card.Item;
                card.Line.color = chosen ? Color.white : UiKit.Hex(card.Item.Color + "FF");
                card.State.text = chosen ? "使用中" : owned ? "點選使用" : card == _asking ? "再點一次購買" : card.Item.Price + " 個晶片";
                card.State.color = UiKit.Hex(chosen || card == _asking ? Gold : owned ? Bright : "#C9A8FFFF");
                card.Picture.sprite = card.Kind == Cosmetics.Suit
                    ? HeroSkin.Load(hero, card.Item, "portrait")
                    : card.Item.Price > 0 ? Cosmetics.BulletSprite(card.Item) : Resources.Load<Sprite>(Cosmetics.Folder + "bullet_default");
                card.Picture.enabled = card.Picture.sprite != null;
            }
        }
    }
}
