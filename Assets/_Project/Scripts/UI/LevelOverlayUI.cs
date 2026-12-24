using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡中的提示（FR-9.5、9.6）：開場字卡、區域提示、Boss 警告、教學提示。
    /// 由 LevelExtras 在關卡開始時建立；都不暫停遊戲，暫停與結算時隱藏。
    /// 名稱結尾是 Layout 的方法只放版面，art_source/uiview.py 會讀取這裡的數字畫預覽。
    /// </summary>
    public class LevelOverlayUI : MonoBehaviour
    {
        private sealed class Card
        {
            public CanvasGroup Group;
            public float Left;
            public float Total;

            public void Show(float seconds)
            {
                Left = seconds;
                Total = seconds;
            }

            public void Tick(float dt)
            {
                Left = Mathf.Max(0f, Left - dt);
                Group.alpha = Alpha(Left, Total);
            }
        }

        private static readonly string[] Missions =
        {
            "入侵從這裡開始。清出通往市中心的路。",
            "勒索程式鎖住了全城的資料。把鑰匙搶回來。",
            "節點開始互相說謊。找出真正的母體。",
            "它正在計算所有的密鑰。在它算完之前關掉它。",
            "Root 就在最底層。之前的 Boss 都被重新開機了。"
        };

        private readonly Card _title = new Card();
        private readonly Card _toast = new Card();
        private readonly Card _warning = new Card();
        private readonly Card _hint = new Card();
        private CanvasGroup _root;
        private TMP_Text _toastTitle;
        private TMP_Text _toastText;
        private TMP_Text _warningName;
        private TMP_Text _hintText;
        private TMP_Text _hintStep;
        private Image _hintIcon;
        private Image _warningBand;
        private Sector[] _sectors = new Sector[0];

        public static LevelOverlayUI Instance { get; private set; }

        /// <summary>下方的提示列正在顯示內容。</summary>
        public bool HintBusy
        {
            get { return _hint.Left > 0.4f; }
        }

        /// <summary>開場字卡的任務說明；超出範圍時回傳空字串。</summary>
        public static string MissionFor(int levelNumber)
        {
            return levelNumber >= 1 && levelNumber <= Missions.Length ? Missions[levelNumber - 1] : string.Empty;
        }

        /// <summary>進入區域時的說明。</summary>
        public static string EnterText(SectorType type, bool guardian)
        {
            if (guardian)
            {
                return "清光怪物後，守關者會出現";
            }

            return type == SectorType.Lockdown ? "封鎖戰：清光怪物，閘門才會打開" : "擊敗這一區的怪物";
        }

        /// <summary>淡入 0.2 秒、淡出 0.4 秒。</summary>
        public static float Alpha(float left, float total)
        {
            if (left <= 0f || total <= 0f)
            {
                return 0f;
            }

            return Mathf.Min(Mathf.Clamp01((total - left) / 0.2f), Mathf.Clamp01(left / 0.4f));
        }

        private void Awake()
        {
            Instance = this;
            var canvas = new GameObject("LevelOverlay", typeof(RectTransform));
            canvas.transform.SetParent(transform, false);
            _root = UiKit.CreateCanvas(canvas, 60);
            Transform ui = canvas.transform;
            OverlayLayout(ui);
            Bind(_title, ui, "TitleCard");
            Bind(_toast, ui, "Toast");
            Bind(_warning, ui, "Warning");
            Bind(_hint, ui, "Hint");
            _toastTitle = Label(ui, "Toast/Title");
            _toastText = Label(ui, "Toast/Text");
            _warningName = Label(ui, "Warning/Name");
            _warningBand = ui.Find("Warning/Band").GetComponent<Image>();
            _hintText = Label(ui, "Hint/Text");
            _hintStep = Label(ui, "Hint/Step");
            _hintIcon = ui.Find("Hint/Icon").GetComponent<Image>();
        }

        private static void Bind(Card card, Transform ui, string path)
        {
            card.Group = ui.Find(path).gameObject.AddComponent<CanvasGroup>();
            card.Group.alpha = 0f;
        }

        private static TMP_Text Label(Transform ui, string path)
        {
            return ui.Find(path).GetComponent<TMP_Text>();
        }

        // ---------------- 版面 ----------------

        private static void OverlayLayout(Transform ui)
        {
            Transform title = UiKit.Node(ui, "TitleCard", UiKit.MC, 0f, 160f, 1920f, 230f);
            UiKit.Pic(title, "Band", "", UiKit.MC, 0f, 0f, 4000f, 230f, "#060B1AD9");
            UiKit.Pic(title, "LineTop", "", UiKit.MC, 0f, 114f, 4000f, 3f, "#3DEBFFB3");
            UiKit.Pic(title, "LineBottom", "", UiKit.MC, 0f, -114f, 4000f, 3f, "#3DEBFFB3");
            UiKit.Txt(title, "Number", "第 1 關", 34f, UiKit.MC, 0f, 72f, 900f, 46f, "CB", "#FF3D8BFF");
            UiKit.Txt(title, "Name", "高架橋", 84f, UiKit.MC, 0f, 8f, 1200f, 104f, "CB", "#EAF4FFFF");
            UiKit.Txt(title, "Mission", "入侵從這裡開始。清出通往市中心的路。", 30f, UiKit.MC, 0f, -76f, 1400f, 46f, "C", "#9DB0D6FF");

            Transform toast = UiKit.Panel(ui, "Toast", UiKit.TL, 24f, -166f, 546f, 92f, "#0A1228E0", "#3DEBFF80");
            UiKit.Pic(toast, "Bar", "", UiKit.ML, 22f, 0f, 6f, 60f, "#FF3D8BFF");
            UiKit.Txt(toast, "Title", "封鎖橋面", 30f, UiKit.ML, 44f, 18f, 480f, 40f, "LB", "#EAF4FFFF");
            UiKit.Txt(toast, "Text", "封鎖戰：清光怪物，閘門才會打開", 23f, UiKit.ML, 44f, -20f, 480f, 34f, "L", "#FFD24AFF");

            Transform warning = UiKit.Node(ui, "Warning", UiKit.MC, 0f, 160f, 1920f, 210f);
            UiKit.Pic(warning, "Band", "", UiKit.MC, 0f, 0f, 4000f, 210f, "#4A0618D9");
            UiKit.Pic(warning, "StripeTop", "warn_stripe", UiKit.MC, 0f, 96f, 2560f, 24f, "#FF3D5CFF");
            UiKit.Pic(warning, "StripeBottom", "warn_stripe", UiKit.MC, 0f, -96f, 2560f, 24f, "#FF3D5CFF");
            UiKit.Txt(warning, "Label", "警告　偵測到高威脅目標", 32f, UiKit.MC, 0f, 48f, 1200f, 46f, "CB", "#FF8095FF");
            UiKit.Txt(warning, "Name", "神經元核心", 80f, UiKit.MC, 0f, -22f, 1400f, 100f, "CB", "#FFFFFFFF");

            Transform hint = UiKit.Panel(ui, "Hint", UiKit.BC, 0f, 206f, 900f, 104f, "#0A1228EB", "#FFD24AB3");
            UiKit.Pic(hint, "Icon", "hint_move", UiKit.ML, 34f, 0f, 112f, 76f, "#FFFFFFFF");
            UiKit.Txt(hint, "Text", "用 W、A、S、D 移動", 32f, UiKit.ML, 170f, 0f, 610f, 76f, "LB", "#EAF4FFFF");
            UiKit.Txt(hint, "Step", "1 / 4", 26f, UiKit.MR, -30f, 0f, 90f, 60f, "R", "#FFD24AFF");
        }

        // ---------------- 關卡事件 ----------------

        private void Start()
        {
            LevelManager manager = LevelManager.Instance;
            if (manager == null)
            {
                return;
            }

            LevelData level = manager.Level;
            if (level != null)
            {
                Transform ui = _root.transform;
                Label(ui, "TitleCard/Number").text = "第 " + level.levelNumber + " 關" +
                    (DailyChallenge.Active ? "　每日挑戰" : string.Empty) +
                    (ThreatLevel.Current > 0 ? "　威脅等級 " + ThreatLevel.Current : string.Empty);
                Label(ui, "TitleCard/Name").text = level.displayName;
                Label(ui, "TitleCard/Mission").text = RunRules.Current != RunRule.None
                    ? "規則：" + RunRules.Names(RunRules.Current) : MissionFor(level.levelNumber);
                if (ArenaMode.Active)
                {
                    Label(ui, "TitleCard/Number").text = "競技場";
                    Label(ui, "TitleCard/Name").text = ArenaMode.Name(ArenaMode.Current);
                    Label(ui, "TitleCard/Mission").text = ArenaMode.Current == ArenaKind.BossRush
                        ? "五隻 Boss 連續登場，越快越好" : "怪物不會停，看你能撐幾波";
                }

                _title.Show(3f);
            }

            _sectors = new Sector[manager.Sectors.Count];
            for (int i = 0; i < _sectors.Length; i++)
            {
                _sectors[i] = manager.Sectors[i];
                _sectors[i].Activated += HandleActivated;
                _sectors[i].Cleared += HandleCleared;
            }
        }

        private void OnDestroy()
        {
            foreach (Sector sector in _sectors)
            {
                if (sector != null)
                {
                    sector.Activated -= HandleActivated;
                    sector.Cleared -= HandleCleared;
                }
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleActivated(Sector sector)
        {
            if (sector.Type == SectorType.Boss)
            {
                BossController boss = LevelManager.Instance != null ? LevelManager.Instance.Boss : null;
                _warningName.text = boss != null && boss.Data != null ? boss.Data.displayName : sector.DisplayName;
                _title.Show(0f);
                _warning.Show(2.2f);
                AudioManager.PlaySfx(Sfx.Warning);
                CameraShake.Shake(0.12f, 0.6f);
                return;
            }

            bool guardian = LevelManager.Instance != null && LevelManager.Instance.GuardianFor(sector.Index) != null;
            ShowToast(sector.DisplayName, EnterText(sector.Type, guardian), 3f);
        }

        private void HandleCleared(Sector sector)
        {
            if (sector.Type != SectorType.Boss)
            {
                ShowToast("區域清除", "閘門已開啟，跟著右上角的箭頭前進", 2.6f);
            }
        }

        public void ShowToast(string title, string text, float seconds)
        {
            _toastTitle.text = title;
            _toastText.text = text;
            _toast.Show(seconds);
        }

        /// <param name="icon">Resources/UI 底下的檔名。</param>
        /// <param name="step">右側的進度文字，可以是空字串。</param>
        public void ShowHint(string icon, string text, string step, float seconds)
        {
            UiKit.SetSprite(_hintIcon, icon);
            _hintText.text = text;
            _hintStep.text = step;
            _hint.Show(seconds);
        }

        public void HideHint()
        {
            _hint.Left = Mathf.Min(_hint.Left, 0.4f); // 直接進入淡出
        }

        private void Update()
        {
            GameStateManager state = GameStateManager.Instance;
            bool playing = state == null || state.State == GameState.Gameplay;
            _root.alpha = playing ? 1f : 0f;
            if (!playing)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime; // 慢動作時提示照常消失
            _title.Tick(dt);
            _toast.Tick(dt);
            _warning.Tick(dt);
            _hint.Tick(dt);
            if (_warning.Left > 0f)
            {
                float pulse = 0.6f + 0.25f * Mathf.Sin(Time.unscaledTime * 12f);
                _warningBand.color = new Color(0.36f, 0.02f, 0.1f, pulse);
            }
        }
    }
}
