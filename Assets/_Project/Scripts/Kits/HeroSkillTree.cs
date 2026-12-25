using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 角色技能樹的畫面（FR-12.3）：上方四個角色分頁，下方 7 欄 × 2 列（上排基礎、下排進階），右下角可以重置。
    /// 由 SkillTreeUI 在角色專屬戰鬥啟用時建立並取代原本的清單；尚未開放的角色可以看，不能解鎖。
    /// </summary>
    internal sealed class HeroSkillTree : MonoBehaviour
    {
        private const string Bright = "#EAF4FFFF";
        private const string Muted = "#9DB0D6FF";
        private const string Gold = "#FFD24AFF";
        private const string Red = "#FF8A8AFF";
        private const float CardWidth = 246f;
        private const float CardHeight = 270f;
        private const float ColumnStep = 258f;

        private static readonly string[] RowNames = { "Q", "E", "R", "近戰", "被動", "被動", "被動" };

        private sealed class Card
        {
            public Image Line;
            public Image Back;
            public Image Icon;
            public TMP_Text Kind;
            public TMP_Text Name;
            public TMP_Text Text;
            public TMP_Text Status;
            public Button Button;
            public TMP_Text Label;
            public SkillNodeData Node;
        }

        private sealed class Tab
        {
            public Hero Hero;
            public Image Line;
            public Image Avatar;
            public TMP_Text State;
        }

        private readonly List<Card> _cards = new List<Card>();
        private readonly List<Tab> _tabs = new List<Tab>();
        private readonly Image[] _moveIcons = new Image[3];
        private readonly TMP_Text[] _moveNames = new TMP_Text[3];
        private readonly TMP_Text[] _moveTexts = new TMP_Text[3];
        private SkillTreeUI _owner;
        private Hero _hero;
        private TMP_Text _cores;
        private TMP_Text _chips;
        private TMP_Text _message;
        private Button _reset;
        private TMP_Text _resetLabel;
        private bool _confirming;
        private GameObject _lastSelected;

        /// <summary>目前顯示的角色。</summary>
        public Hero Shown
        {
            get { return _hero; }
        }

        public static HeroSkillTree Create(SkillTreeUI owner, Transform screen)
        {
            RectTransform root = UiKit.Node(screen, "HeroSkillTree", UiKit.MC, 0f, 0f, 1920f, 1080f);
            var tree = root.gameObject.AddComponent<HeroSkillTree>();
            tree._owner = owner;
            tree.Build(root);
            root.gameObject.SetActive(false);
            return tree;
        }

        // ---------------- 版面 ----------------

        private void Build(Transform root)
        {
            UiKit.Pic(root, "Dim", "", UiKit.MC, 0f, 0f, 4000f, 3000f, "#04070FFA").raycastTarget = true; // 擋住下面的按鈕
            UiKit.Txt(root, "Title", "技能樹", 52f, UiKit.MC, -780f, 480f, 300f, 72f, "LB", Bright);
            _cores = UiKit.Txt(root, "Cores", string.Empty, 28f, UiKit.MC, 604f, 480f, 230f, 50f, "R", Gold);
            _chips = UiKit.Txt(root, "Chips", string.Empty, 28f, UiKit.MC, 830f, 480f, 210f, 50f, "R", "#C9A8FFFF");
            IReadOnlyList<Hero> heroes = HeroRoster.All;
            for (int i = 0; i < heroes.Count; i++)
            {
                _tabs.Add(TabLayout(root, heroes[i], (i - (heroes.Count - 1) * 0.5f) * 300f - 110f));
            }

            for (int i = 0; i < 3; i++)
            {
                MoveLayout(root, i, (i - 1) * 604f);
            }

            for (int row = 0; row < 2; row++)
            {
                for (int column = 0; column < RowNames.Length; column++)
                {
                    float x = (column - (RowNames.Length - 1) * 0.5f) * ColumnStep;
                    _cards.Add(CardLayout(root, column, row, x, row == 0 ? 122f : -168f));
                }
            }

            _message = UiKit.Txt(root, "Message", string.Empty, 26f, UiKit.MC, 0f, -346f, 1700f, 44f, "C", Muted);
            UiKit.Btn(root, "Close", "返回", 32f, 0f, -436f, 320f, 72f, "#0A1228F2", "#3DEBFFFF").onClick.AddListener(() => _owner.Close());
            _reset = UiKit.Btn(root, "Reset", "重置這個角色", 26f, 640f, -436f, 400f, 64f, "#0A1228F2", "#FFB37AFF");
            _reset.onClick.AddListener(ResetHero);
            _resetLabel = _reset.transform.Find("Label").GetComponent<TMP_Text>();
        }

        private Tab TabLayout(Transform root, Hero hero, float x)
        {
            Button button = UiKit.Btn(root, "Tab_" + hero.Id, string.Empty, 24f, x, 480f, 288f, 84f, "#0A1228FF", hero.Color + "FF");
            button.onClick.AddListener(() => Show(hero));
            Transform tab = button.transform;
            var result = new Tab { Hero = hero, Line = tab.Find("Line").GetComponent<Image>() };
            result.Avatar = UiKit.Pic(tab, "Avatar", "", UiKit.ML, 10f, 0f, 66f, 66f, "#FFFFFFFF");
            result.Avatar.sprite = HeroSkin.Load(hero, "avatar");
            result.Avatar.enabled = result.Avatar.sprite != null;
            UiKit.Txt(tab, "Name", hero.Name, 30f, UiKit.ML, 88f, 15f, 190f, 40f, "LB", hero.Color + "FF");
            result.State = UiKit.Txt(tab, "State", string.Empty, 21f, UiKit.ML, 88f, -19f, 190f, 30f, "L", Muted);
            return result;
        }

        /// <summary>不用解鎖的三種攻擊：左鍵、右鍵、F。</summary>
        private void MoveLayout(Transform root, int index, float x)
        {
            Transform box = UiKit.Panel(root, "Move" + index, UiKit.MC, x, 344f, 592f, 124f, "#0A1228F2", "#3DEBFF40");
            _moveIcons[index] = UiKit.Pic(box, "Icon", "", UiKit.ML, 14f, 0f, 92f, 92f, "#FFFFFFFF");
            _moveNames[index] = UiKit.Txt(box, "Name", string.Empty, 27f, UiKit.ML, 120f, 30f, 456f, 40f, "LB", Bright);
            _moveTexts[index] = UiKit.Txt(box, "Text", string.Empty, 21f, UiKit.ML, 120f, -18f, 456f, 58f, "L", "#C6D4F0FF");
        }

        private Card CardLayout(Transform root, int column, int row, float x, float y)
        {
            if (row == 1)
            {
                UiKit.Pic(root, "Link" + column, "", UiKit.MC, x, (122f - 168f) * 0.5f, 6f, 24f, "#3DEBFF66"); // 連到上面的基礎技能
            }

            RectTransform box = UiKit.Panel(root, "Skill" + column + "_" + row, UiKit.MC, x, y, CardWidth, CardHeight, "#0A1228F5", "#3DEBFFFF");
            var card = new Card
            {
                Back = box.GetComponent<Image>(),
                Line = box.Find("Line").GetComponent<Image>(),
                Icon = UiKit.Pic(box, "Icon", "", UiKit.TL, 12f, -12f, 70f, 70f, "#FFFFFFFF"),
                Kind = UiKit.Txt(box, "Kind", string.Empty, 20f, UiKit.TL, 90f, -14f, 146f, 28f, "L", "#7FE9FFFF"),
                Name = UiKit.Txt(box, "Name", string.Empty, 27f, UiKit.TL, 90f, -42f, 148f, 38f, "LB", Bright),
                Text = UiKit.Txt(box, "Text", string.Empty, 19f, UiKit.TC, 0f, -88f, CardWidth - 24f, 88f, "C", "#C6D4F0FF"),
                Status = UiKit.Txt(box, "Status", string.Empty, 19f, UiKit.BC, 0f, 60f, CardWidth - 20f, 28f, "C", Muted)
            };
            card.Button = UiKit.Btn(box, "Buy", "解鎖", 23f, 0f, -CardHeight * 0.5f + 32f, CardWidth - 56f, 44f, "#12305CFF", "#3DEBFFFF");
            card.Button.onClick.AddListener(() => Press(card.Node));
            card.Label = card.Button.transform.Find("Label").GetComponent<TMP_Text>();
            return card;
        }

        // ---------------- 操作 ----------------

        public void Open()
        {
            EventSystem events = EventSystem.current;
            if (events != null)
            {
                _lastSelected = events.currentSelectedGameObject;
                events.SetSelectedGameObject(null); // 按 Enter 不會進入後面的關卡
            }

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            Show(HeroKits.Hero);
        }

        public void Hide()
        {
            if (gameObject.activeSelf && EventSystem.current != null && _lastSelected != null)
            {
                EventSystem.current.SetSelectedGameObject(_lastSelected);
            }

            gameObject.SetActive(false);
        }

        public void Show(Hero hero)
        {
            _hero = hero;
            _confirming = false;
            KitInfo info = HeroKits.InfoOf(hero);
            SetMove(0, hero.Id + "_gun", "左鍵　" + info.GunName, info.GunText);
            SetMove(1, hero.Id + "_melee", "右鍵　" + info.MeleeName, info.MeleeText);
            SetMove(2, info.SkillId, "F　" + info.SkillName + "　<size=75%><color=#9DB0D6>冷卻 " + info.Cooldown.ToString("0") + " 秒</color></size>", info.SkillText);
            foreach (SkillNodeData node in HeroSkills.NodesOf(hero))
            {
                HeroSkill skill = HeroSkills.Find(node.id);
                Card card = _cards[(skill.Advanced ? RowNames.Length : 0) + (int)skill.Row];
                card.Node = node;
                card.Kind.text = RowNames[(int)skill.Row] + (skill.Advanced ? "　進階" : string.Empty);
                card.Name.text = node.displayName;
                card.Icon.sprite = HeroKits.Icon(node.id);
                card.Icon.enabled = card.Icon.sprite != null;
            }

            Say(Unlocked ? "核心解鎖技能，晶片提升等級；下排要先解鎖同一欄的上排。核心與晶片四人共用，重置會全額退還" : LockedText);
            Refresh();
        }

        private bool Unlocked
        {
            get { return HeroRoster.IsUnlocked(SaveSystem.Instance != null ? SaveSystem.Instance.Data : null, _hero); }
        }

        private string LockedText
        {
            get { return "「" + _hero.Name + "」還沒開放：通關第 " + _hero.UnlockLevel + " 關後才能解鎖技能"; }
        }

        private void SetMove(int index, string icon, string title, string text)
        {
            _moveIcons[index].sprite = HeroKits.Icon(icon);
            _moveIcons[index].enabled = _moveIcons[index].sprite != null;
            _moveNames[index].text = title;
            _moveTexts[index].text = text;
        }

        private void Press(SkillNodeData node)
        {
            SkillSystem skills = SkillSystem.Instance;
            if (skills == null || node == null)
            {
                return;
            }

            if (!Unlocked)
            {
                Say(LockedText);
                return;
            }

            _confirming = false;
            if (!skills.IsUnlocked(node.id))
            {
                UnlockCheck result;
                Say(skills.TryUnlock(node.id, out result) ? "已解鎖「" + node.displayName + "」：" + node.description : SkillRules.Describe(result, node));
            }
            else
            {
                UpgradeCheck result;
                if (skills.TryUpgrade(node.id, out result))
                {
                    int level = skills.GetLevel(node.id);
                    AudioManager.PlaySfx(Sfx.SkillUnlock);
                    Say("「" + node.displayName + "」升到 Lv" + level + "：" + SkillLevels.Describe(node, level));
                }
                else
                {
                    Say(result == UpgradeCheck.MaxLevel ? "已經是最高等級" : "晶片不足：破壞 Boss 部位、提高關卡評級可以獲得");
                }
            }

            Refresh();
        }

        /// <summary>第一次點只詢問，第二次才重置。</summary>
        private void ResetHero()
        {
            SkillSystem skills = SkillSystem.Instance;
            if (skills == null)
            {
                return;
            }

            if (!_confirming)
            {
                _confirming = true;
                Say("再點一次，重置「" + _hero.Name + "」的全部技能，花掉的核心與晶片全額退還");
                Refresh();
                return;
            }

            _confirming = false;
            int cores;
            int chips;
            Say(skills.ResetHero(_hero, out cores, out chips) ? "已重置「" + _hero.Name + "」，退還 " + cores + " 個核心、" + chips + " 個晶片"
                : "「" + _hero.Name + "」還沒有解鎖任何技能");
            Refresh();
        }

        private void Say(string text)
        {
            _message.text = text;
        }

        // ---------------- 更新 ----------------

        public void Refresh()
        {
            SkillSystem skills = SkillSystem.Instance;
            if (skills == null || _hero == null)
            {
                Say("沒有 SkillSystem：請從 _Systems 啟動（Bootstrap）");
                return;
            }

            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            ResourceSystem resources = ResourceSystem.Instance;
            _cores.text = "高能核心 " + (resources != null ? resources.EnergyCores : 0);
            _chips.text = "賽博晶片 " + (resources != null ? resources.CyberChips : 0);
            foreach (Tab tab in _tabs)
            {
                bool open = HeroRoster.IsUnlocked(save, tab.Hero);
                bool shown = tab.Hero == _hero;
                tab.Line.color = shown ? Color.white : UiKit.Hex(tab.Hero.Color + "80");
                tab.Avatar.color = open ? Color.white : new Color(0.2f, 0.28f, 0.45f, 1f);
                tab.State.text = open ? HeroSkills.CountUnlocked(save, tab.Hero) + " / " + HeroSkills.PerHero : "通關第 " + tab.Hero.UnlockLevel + " 關開放";
            }

            bool usable = Unlocked;
            foreach (Card card in _cards)
            {
                RefreshCard(card, skills, usable);
            }

            bool any = HeroSkills.CountUnlocked(save, _hero) > 0;
            _reset.interactable = any;
            _resetLabel.text = _confirming ? "再點一次確認重置" : "重置這個角色";
        }

        /// <summary>沒解鎖：說明；解鎖後：目前的數值，還能升級時接著寫下一級。</summary>
        private static string Explain(SkillNodeData node, int level, int max)
        {
            if (level <= 0 || max <= 1)
            {
                return node.description;
            }

            bool number = HeroSkills.Find(node.id).Growth == SkillGrowth.Bonus; // 被動的數值說明本身就是完整的句子
            string text = number ? HeroSkills.Describe(node, level) : node.description + "\n<color=#5CFFA0>" + HeroSkills.Describe(node, level) + "</color>";
            string next = level < max ? (number ? "\n" : string.Empty) + "<color=#8A93AE> → " + HeroSkills.Describe(node, level + 1) + "</color>" : string.Empty;
            return text + next;
        }

        private static void RefreshCard(Card card, SkillSystem skills, bool usable)
        {
            SkillNodeData node = card.Node;
            if (node == null)
            {
                return;
            }

            int level = skills.GetLevel(node.id);
            int max = SkillRules.MaxLevel(node);
            bool unlocked = level > 0;
            UnlockCheck unlock = skills.CheckUnlock(node.id);
            UpgradeCheck upgrade = skills.CheckUpgrade(node.id);
            bool can = usable && (unlocked ? upgrade == UpgradeCheck.Ok : unlock == UnlockCheck.Ok);
            card.Text.text = Explain(node, level, max);
            card.Icon.color = unlocked ? Color.white : new Color(0.5f, 0.56f, 0.7f, 0.85f);
            card.Back.color = unlocked ? new Color(0.06f, 0.22f, 0.2f, 0.96f) : new Color(0.05f, 0.08f, 0.17f, 0.96f);
            card.Line.color = level >= max ? UiKit.Hex(Gold) : unlocked ? new Color(0.34f, 1f, 0.6f, 0.85f)
                : can ? new Color(0.24f, 0.92f, 1f, 1f) : new Color(0.45f, 0.52f, 0.68f, 0.5f);
            card.Button.gameObject.SetActive(level < max);
            card.Button.interactable = can;
            card.Label.text = unlocked ? "升級" : "解鎖";
            if (level >= max)
            {
                card.Status.text = max > 1 ? "Lv" + level + "　已滿級" : "已解鎖";
                card.Status.color = UiKit.Hex(Gold);
            }
            else if (unlocked)
            {
                card.Status.text = "Lv" + level + " / " + max + "　升級 " + SkillRules.UpgradeCost(node, level) + " 晶片";
                card.Status.color = UiKit.Hex(can ? Bright : Red);
            }
            else
            {
                card.Status.text = unlock == UnlockCheck.PrerequisiteLocked ? "先解鎖「" + node.prerequisite.displayName + "」" : node.cost + " 核心";
                card.Status.color = UiKit.Hex(can ? Bright : unlock == UnlockCheck.PrerequisiteLocked ? Muted : Red);
            }
        }
    }
}
