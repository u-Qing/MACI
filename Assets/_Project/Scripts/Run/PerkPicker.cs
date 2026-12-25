using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 三選一強化（FR-10.2）：清完一區（Boss 區除外）後暫停遊戲，從三個只在這一場有效的強化選一個，也可以略過。
    /// 滑鼠點選，或按 1、2、3。剛出現的 0.5 秒不收輸入，避免連按射擊或閃避時誤選。
    /// 由 LevelExtras 在正式關卡自動建立；選擇期間的狀態是 GameState.Upgrade（時間停止，ESC 無效）。
    /// </summary>
    public class PerkPicker : MonoBehaviour
    {
        /// <summary>清除後多久才出現，讓玩家先看到這一區打完了。</summary>
        public const float OpenDelay = 0.9f;

        /// <summary>剛出現時不收輸入的秒數。</summary>
        public const float LockSeconds = 0.5f;

        private sealed class Card
        {
            public GameObject Root;
            public Image Line;
            public Image Icon;
            public TMP_Text Kind;
            public TMP_Text Name;
            public TMP_Text Text;
            public TMP_Text Cost;
        }

        private static readonly string[] KindNames = { "攻擊", "生存", "技巧", "技能", "獎勵" };
        private static readonly string[] KindColors = { "#FF5C8AFF", "#5CFFA0FF", "#FFD24AFF", "#3DEBFFFF", "#C9A8FFFF" };

        private readonly List<Perk> _taken = new List<Perk>();
        private readonly List<Perk> _offer = new List<Perk>();
        private readonly Card[] _cards = new Card[PerkRules.Choices];
        private Sector[] _sectors = new Sector[0];
        private GameObject _screen;
        private CanvasGroup _group;
        private float _openedAt;
        private int _waiting;
        private System.Func<int, int> _random = max => Random.Range(0, max);

        public static PerkPicker Instance { get; private set; }

        /// <summary>目前正在選擇。</summary>
        public bool IsOpen { get; private set; }

        /// <summary>自動測試操作玩家時直接選第一項（選項本身是隨機抽的）；要自己按按鈕時關掉。</summary>
        public bool AutoPick { get; set; } = true;

        /// <summary>這一場拿到的強化，依順序。</summary>
        public IReadOnlyList<Perk> Taken
        {
            get { return _taken; }
        }

        /// <summary>目前的選項。</summary>
        public IReadOnlyList<Perk> Offered
        {
            get { return _offer; }
        }

        public static Color KindColor(PerkKind kind)
        {
            return UiKit.Hex(KindColors[(int)kind]);
        }

        private void Awake()
        {
            Instance = this;
            _screen = new GameObject("PerkPicker", typeof(RectTransform));
            _screen.transform.SetParent(transform, false);
            _group = UiKit.CreateCanvas(_screen, 75);
            _screen.AddComponent<GraphicRaycaster>();
            PickerLayout(_screen.transform);
            _screen.SetActive(false);
        }

        private void Start()
        {
            LevelManager manager = LevelManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (DailyChallenge.Active)
            {
                _random = DailyChallenge.Random(2);
            }

            _sectors = new Sector[manager.Sectors.Count];
            for (int i = 0; i < _sectors.Length; i++)
            {
                _sectors[i] = manager.Sectors[i];
                _sectors[i].Cleared += HandleCleared;
            }
        }

        private void OnDestroy()
        {
            foreach (Sector sector in _sectors)
            {
                if (sector != null)
                {
                    sector.Cleared -= HandleCleared;
                }
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------------- 版面 ----------------

        private void PickerLayout(Transform ui)
        {
            UiKit.Pic(ui, "Dim", "", UiKit.MC, 0f, 0f, 4000f, 3000f, "#04070FD9");
            UiKit.Txt(ui, "Title", "選擇一項強化", 56f, UiKit.MC, 0f, 372f, 1200f, 80f, "CB", "#EAF4FFFF");
            UiKit.Txt(ui, "Note", "只在這一場有效，離開關卡就消失　｜　點選或按 1、2、3", 27f, UiKit.MC, 0f, 312f, 1400f, 44f, "C", "#9DB0D6FF");
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i] = CardLayout(ui, i, (i - 1) * 480f);
            }

            Button skip = UiKit.Btn(ui, "Skip", "這次不選", 28f, 0f, -372f, 300f, 66f, "#0A1228F2", "#3DEBFFFF");
            skip.onClick.AddListener(Skip);
        }

        private Card CardLayout(Transform ui, int index, float x)
        {
            Button button = UiKit.Btn(ui, "Card" + index, string.Empty, 20f, x, -20f, 440f, 540f, "#0A1228F5", "#3DEBFFFF");
            button.onClick.AddListener(() => Choose(index));
            Transform root = button.transform;
            Transform key = UiKit.Panel(root, "Key", UiKit.TL, 22f, -22f, 56f, 56f, "#050A16FF", "#9DB0D6B3");
            UiKit.Txt(key, "Number", (index + 1).ToString(), 30f, UiKit.MC, 0f, 0f, 50f, 46f, "CB", "#EAF4FFFF");
            return new Card
            {
                Root = button.gameObject,
                Line = root.Find("Line").GetComponent<Image>(),
                Kind = UiKit.Txt(root, "Kind", "攻擊", 26f, UiKit.MC, 120f, 220f, 160f, 40f, "R", "#FF5C8AFF"),
                Icon = UiKit.Pic(root, "Icon", "", UiKit.MC, 0f, 130f, 136f, 136f, "#FFFFFFFF"),
                Name = UiKit.Txt(root, "Name", "重型彈", 42f, UiKit.MC, 0f, 22f, 392f, 60f, "CB", "#EAF4FFFF"),
                Text = UiKit.Txt(root, "Text", "每發傷害 +70%", 29f, UiKit.MC, 0f, -84f, 380f, 130f, "C", "#C6D4F0FF"),
                Cost = UiKit.Txt(root, "Cost", "代價：射速 −35%", 27f, UiKit.MC, 0f, -202f, 392f, 60f, "C", "#FFB37AFF")
            };
        }

        // ---------------- 流程 ----------------

        private void HandleCleared(Sector sector)
        {
            if (sector.Type == SectorType.Boss)
            {
                return;
            }

            Offer();
        }

        /// <summary>排一次三選一強化（競技場在打倒 Boss 或守關者後也會呼叫）。</summary>
        public void Offer()
        {
            if (!Extras.Perks || !Extras.Active || RunRules.Has(RunRule.NoPerks))
            {
                return;
            }

            _waiting++;
            if (_waiting == 1)
            {
                StartCoroutine(OfferAll());
            }
        }

        /// <summary>跳過遭遇戰時，兩區可能幾乎同時清除，所以排隊一次問一個。</summary>
        private IEnumerator OfferAll()
        {
            while (_waiting > 0)
            {
                yield return new WaitForSeconds(OpenDelay);
                while (GameStateManager.Instance.State != GameState.Gameplay)
                {
                    yield return null; // 玩家自己按了暫停，等他繼續
                }

                PlayerController player = PlayerController.Instance;
                if (LevelManager.Instance == null || LevelManager.Instance.Ended || player == null || !player.IsAlive)
                {
                    _waiting = 0;
                    yield break;
                }

                Open(player);
                while (IsOpen)
                {
                    yield return null;
                }

                _waiting--;
            }
        }

        private void Open(PlayerController player)
        {
            _offer.Clear();
            _offer.AddRange(PerkRules.Draw(HeroKits.Active ? KitPerks.For(HeroRoster.Current) : (IList<Perk>)PerkRules.All, _taken, ContextOf(player), PerkRules.Choices, _random));
            if (_offer.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Root.SetActive(i < _offer.Count);
                if (i < _offer.Count)
                {
                    Fill(_cards[i], _offer[i]);
                }
            }

            _openedAt = Time.unscaledTime;
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            _screen.SetActive(true);
            IsOpen = true;
            GameStateManager.Instance.SetState(GameState.Upgrade);
            AudioManager.PlaySfx(Sfx.PerkOpen);
        }

        /// <summary>強化的圖示；沒有專用圖示時用技能圖示代替。</summary>
        public static Sprite IconOf(Perk perk)
        {
            Sprite own = Resources.Load<Sprite>("PerkIcons/" + perk.Id);
            return own != null ? own : Resources.Load<Sprite>("SkillIcons/" + perk.Icon);
        }

        private static void Fill(Card card, Perk perk)
        {
            Color color = KindColor(perk.Kind);
            card.Line.color = color;
            card.Kind.text = KindNames[(int)perk.Kind];
            card.Kind.color = color;
            card.Icon.sprite = IconOf(perk);
            card.Icon.enabled = card.Icon.sprite != null;
            card.Name.text = perk.Name;
            card.Text.text = perk.Text;
            card.Cost.text = string.IsNullOrEmpty(perk.Cost) ? string.Empty : "代價：" + perk.Cost;
        }

        /// <summary>抽選時的玩家狀態。</summary>
        public static PerkContext ContextOf(PlayerController player)
        {
            var context = new PerkContext
            {
                HpRatio = (float)player.Hp / Mathf.Max(1, player.MaxHp),
                CanCounter = Extras.PerfectDodge
            };

            SkillSystem skills = SkillSystem.Instance;
            if (skills == null)
            {
                return context;
            }

            foreach (SkillNodeData skill in skills.Nodes)
            {
                if (skill != null && skill.type == SkillType.Active && skills.IsUnlocked(skill.id))
                {
                    context.HasActiveSkill = true;
                    context.HasShockwave |= skill.effect == SkillEffect.Shockwave || skill.effect == SkillEffect.Kit && skill.slot == 0;
                }
            }

            return context;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            float age = Time.unscaledTime - _openedAt;
            _group.alpha = Mathf.Clamp01(age / 0.18f);
            if (age < LockSeconds)
            {
                return;
            }

            _group.interactable = true;
            _group.blocksRaycasts = true;

            if (InputHandler.Source != null)
            {
                if (AutoPick)
                {
                    Choose(0);
                }

                return;
            }

            int choice = InputHandler.Instance != null ? InputHandler.Instance.ChoicePressed : -1;
            if (choice >= 0)
            {
                Choose(choice);
            }
        }

        public void Choose(int index)
        {
            if (!IsOpen || index < 0 || index >= _offer.Count)
            {
                return;
            }

            Perk perk = _offer[index];
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                perk.Apply(player.Modifiers);
                if (perk.Heal > 0)
                {
                    int healed = Mathf.Min(perk.Heal, player.MaxHp - player.Hp);
                    player.Heal(perk.Heal);
                    DamageNumbers.ShowHeal(player.transform.position, healed);
                }
            }

            _taken.Add(perk);
            Debug.Log("[Perk] 選擇「" + perk.Name + "」：" + perk.Text + (perk.Cost.Length > 0 ? "，代價：" + perk.Cost : string.Empty));
            AudioManager.PlaySfx(Sfx.PerkPick);
            Close();
        }

        /// <summary>這次不選。</summary>
        public void Skip()
        {
            if (IsOpen)
            {
                Debug.Log("[Perk] 這次不選");
                Close();
            }
        }

        private void Close()
        {
            IsOpen = false;
            _screen.SetActive(false);
            GameStateManager.Instance.SetState(GameState.Gameplay);
            TimeFx.Slow(0.35f, 0.4f); // 讓玩家重新進入狀況
        }
    }
}
