using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡選擇的角色按鈕與選擇畫面（FR-11.2）。由 LevelPreviewUI 建立，和「技能樹」「返回主選單」排成一列。
    /// 尚未開放的角色顯示剪影與開放條件。選了就存檔；點「完成」或按 ESC 關閉。
    /// </summary>
    public class HeroPicker : MonoBehaviour
    {
        private const float CardWidth = 400f;
        private const float BarWidth = 210f;

        private sealed class Card
        {
            public Hero Hero;
            public Button Button;
            public Image Line;
            public Image Portrait;
            public TMP_Text State;
        }

        private readonly List<Card> _cards = new List<Card>();
        private GameObject _screen;
        private Image _icon;
        private TMP_Text _label;
        private GameObject _lastSelected;
        private CosmeticShop _shop;

        public static HeroPicker Instance { get; private set; }

        public bool IsOpen
        {
            get { return _screen != null && _screen.activeSelf; }
        }

        private static SaveData Save
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }

        /// <param name="screen">關卡選擇畫面的根節點；座標與 Editor/UIBuilder 的 LevelSelectLayout 相同。</param>
        public static HeroPicker Create(Transform screen)
        {
            if (!Extras.Heroes)
            {
                return null;
            }

            // 原本兩個 420 寬的按鈕縮小，空出中間的位置
            Fit(screen.Find("SkillTree"), -722f, 316f);
            Fit(screen.Find("Back"), -148f, 256f);
            Button button = UiKit.Btn(screen, "Hero", string.Empty, 30f, -420f, -410f, 268f, 78f, "#0A1228F2", "#3DEBFFFF");
            var picker = button.gameObject.AddComponent<HeroPicker>();
            picker._icon = UiKit.Pic(button.transform, "Icon", "", UiKit.ML, 14f, 0f, 60f, 60f, "#FFFFFFFF");
            picker._label = UiKit.Txt(button.transform, "Label", "角色", 30f, UiKit.ML, 84f, 0f, 172f, 60f, "LB", "#EAF4FFFF");
            button.onClick.AddListener(picker.Open);
            picker.Build(screen);
            picker.Refresh();
            return picker;
        }

        private static void Fit(Transform target, float x, float width)
        {
            var rect = target as RectTransform;
            if (rect == null)
            {
                return;
            }

            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            var label = target.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = 18f;
                label.enableAutoSizing = true;
                label.textWrappingMode = TextWrappingModes.NoWrap; // 按鈕變窄後縮小字，不折成兩行
            }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------------- 版面 ----------------

        private void Build(Transform screen)
        {
            RectTransform root = UiKit.Node(screen, "HeroScreen", UiKit.MC, 0f, 0f, 1920f, 1080f);
            _screen = root.gameObject;
            UiKit.Pic(root, "Dim", "", UiKit.MC, 0f, 0f, 4000f, 3000f, "#04070FF5").raycastTarget = true; // 擋住下面的按鈕
            UiKit.Txt(root, "Title", "選擇角色", 56f, UiKit.MC, -588f, 448f, 500f, 80f, "LB", "#EAF4FFFF");
            UiKit.Txt(root, "Note", HeroKits.Active
                ? "其他三人的帳號被鎖住了，每搶回一關就解鎖一人。每個人有自己的攻擊、專屬技能與技能樹"
                : "其他三人的帳號被鎖住了，每搶回一關就解鎖一人。技能樹與評級標準所有角色共用", 27f, UiKit.MC, 0f, 384f, 1200f, 44f, "C", "#9DB0D6FF");
            IReadOnlyList<Hero> heroes = HeroRoster.All;
            for (int i = 0; i < heroes.Count; i++)
            {
                _cards.Add(CreateCard(root, heroes[i], (i - (heroes.Count - 1) * 0.5f) * (CardWidth + 24f)));
            }

            bool cosmetics = Cosmetics.Available;
            UiKit.Btn(root, "Done", "完成", 32f, cosmetics ? 170f : 0f, -444f, 300f, 72f, "#0A1228F2", "#3DEBFFFF").onClick.AddListener(Close);
            if (cosmetics)
            {
                Button look = UiKit.Btn(root, "Look", "外觀", 32f, -170f, -444f, 300f, 72f, "#0A1228F2", "#C9A8FFFF");
                UiKit.Icon(look, "ex_palette", 44f, "#C9A8FFFF");
                _shop = CosmeticShop.Create(root);
                look.onClick.AddListener(_shop.Open);
            }

            _screen.SetActive(false);
        }

        private Card CreateCard(Transform root, Hero hero, float x)
        {
            Button button = UiKit.Btn(root, "Hero_" + hero.Id, string.Empty, 20f, x, -26f, CardWidth, 730f, "#0A1228FF", hero.Color + "FF");
            button.onClick.AddListener(() => Choose(hero));
            Transform card = button.transform;
            string color = hero.Color + "FF";
            var result = new Card
            {
                Hero = hero,
                Button = button,
                Line = card.Find("Line").GetComponent<Image>(),
                Portrait = UiKit.Pic(card, "Portrait", "", UiKit.MC, 0f, 246f, 200f, 200f, "#FFFFFFFF")
            };
            result.Portrait.sprite = HeroSkin.Load(hero, "portrait");
            result.Portrait.enabled = result.Portrait.sprite != null;
            UiKit.Txt(card, "Name", hero.Name, 42f, UiKit.MC, 0f, 118f, 360f, 54f, "CB", "#EAF4FFFF");
            UiKit.Txt(card, "Role", hero.Role, 24f, UiKit.MC, 0f, 80f, 360f, 34f, "C", color);
            UiKit.Txt(card, "Bio", hero.Bio, 21f, UiKit.MC, 0f, 31f, 348f, 60f, "C", "#C6D4F0FF");
            UiKit.Txt(card, "Quote", "「" + hero.Quote + "」", 23f, UiKit.MC, 0f, -21f, 360f, 36f, "CB", color);
            Bar(card, "Hp", "生命", hero.MaxHp.ToString(), hero.MaxHp / 140f, -66f, color);
            Bar(card, "Speed", "速度", hero.MoveSpeed.ToString("0.0"), hero.MoveSpeed / 5.8f, -102f, color);
            KitInfo kit = HeroKits.Active ? HeroKits.InfoOf(hero) : null;
            float power = kit != null ? kit.GunPower : hero.FullDamagePerSecond;
            Bar(card, "Power", "火力", Mathf.RoundToInt(power).ToString(), power / 64f, -138f, color);
            Bar(card, "Range", "射程", hero.Range.ToString("0"), hero.Range / 17f, -174f, color);
            Bar(card, "Dodge", "閃避", hero.DodgeCooldown.ToString("0.0#") + " 秒", 0.75f / hero.DodgeCooldown, -210f, color);
            if (kit != null)
            {
                Move(card, "Gun", hero.Id + "_gun", kit.GunName, -122f);
                Move(card, "Melee", hero.Id + "_melee", kit.MeleeName, 0f);
                Move(card, "Skill", kit.SkillId, kit.SkillName, 122f);
            }
            else
            {
                UiKit.Txt(card, "Trait", hero.Trait, 22f, UiKit.MC, 0f, -264f, 352f, 62f, "C", "#C6D4F0FF");
            }

            result.State = UiKit.Txt(card, "State", string.Empty, 28f, UiKit.MC, 0f, -330f, 360f, 44f, "CB", "#EAF4FFFF");
            return result;
        }

        /// <summary>遠攻、近戰、專屬技能的圖示與名稱；詳細說明在技能樹。</summary>
        private static void Move(Transform card, string name, string icon, string label, float x)
        {
            Image image = UiKit.Pic(card, name + "Icon", "", UiKit.MC, x, -254f, 54f, 54f, "#FFFFFFFF");
            image.sprite = HeroKits.Icon(icon);
            image.enabled = image.sprite != null;
            UiKit.Txt(card, name + "Name", label, 19f, UiKit.MC, x, -293f, 118f, 26f, "C", "#C6D4F0FF");
        }

        private static void Bar(Transform card, string name, string label, string value, float ratio, float y, string color)
        {
            UiKit.Txt(card, name + "Label", label, 23f, UiKit.ML, 26f, y, 60f, 34f, "L", "#9DB0D6FF");
            UiKit.Pic(card, name + "Back", "", UiKit.ML, 92f, y, BarWidth, 12f, "#1B2747FF");
            UiKit.Pic(card, name + "Fill", "", UiKit.ML, 92f, y, BarWidth * Mathf.Clamp01(ratio), 12f, color);
            UiKit.Txt(card, name + "Value", value, 23f, UiKit.MR, -20f, y, 72f, 34f, "R", "#EAF4FFFF");
        }

        // ---------------- 操作 ----------------

        public void Open()
        {
            Refresh();
            EventSystem events = EventSystem.current;
            _lastSelected = events != null ? events.currentSelectedGameObject : null;
            if (events != null)
            {
                events.SetSelectedGameObject(null); // 按 Enter 不會進入後面的關卡
            }

            _screen.transform.SetAsLastSibling();
            _screen.SetActive(true);
        }

        /// <summary>ESC：先關外觀畫面，再關角色畫面。</summary>
        public void Back()
        {
            if (_shop != null && _shop.IsOpen)
            {
                _shop.Close();
            }
            else
            {
                Close();
            }
        }

        public void Close()
        {
            _screen.SetActive(false);
            if (EventSystem.current != null && _lastSelected != null)
            {
                EventSystem.current.SetSelectedGameObject(_lastSelected);
            }
        }

        public void Choose(Hero hero)
        {
            SaveData save = Save;
            if (!HeroRoster.Select(save, hero))
            {
                return;
            }

            SaveSystem.Instance.Save();
            AudioManager.PlaySfx(Sfx.Equip);
            if (SkillSystem.Instance != null)
            {
                SkillSystem.Instance.Refresh(); // 「技能樹」按鈕的可強化數量改成這名角色的
            }

            Refresh();
        }

        public void Refresh()
        {
            Hero selected = HeroRoster.Selected(Save);
            Cosmetic suit = Cosmetics.Selected(Save, Cosmetics.Suit);
            foreach (Card card in _cards)
            {
                bool unlocked = HeroRoster.IsUnlocked(Save, card.Hero);
                bool chosen = card.Hero == selected;
                card.Button.interactable = unlocked;
                card.Portrait.sprite = HeroSkin.Load(card.Hero, suit, "portrait");
                card.Portrait.color = unlocked ? Color.white : new Color(0.2f, 0.28f, 0.45f, 1f);
                card.Line.color = chosen ? Color.white : UiKit.Hex(card.Hero.Color + "FF");
                card.State.text = chosen ? "使用中" : unlocked ? "點選使用" : "帳號鎖定：通關第 " + card.Hero.UnlockLevel + " 關";
                card.State.color = chosen ? UiKit.Hex("#FFD24AFF") : UiKit.Hex(unlocked ? "#EAF4FFFF" : "#9DB0D6FF");
            }

            _icon.sprite = HeroSkin.Load(selected, "avatar");
            _icon.enabled = _icon.sprite != null;
            _label.text = "角色：" + selected.Name;
        }
    }
}
