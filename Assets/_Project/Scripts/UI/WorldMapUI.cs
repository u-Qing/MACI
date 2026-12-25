using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CyberInvasion
{
    public enum WorldMapState
    {
        Locked,
        Current,
        Cleared
    }

    /// <summary>
    /// 關卡選擇的世界地圖。進入 LevelSelect 場景時自動加上，不用改場景，也不用執行選單。
    /// - 全圖：看五關的位置與進度。點一關就放大，右邊出現原本的關卡預覽（LevelPreviewUI）與「進入關卡」。
    /// - 未解鎖變暗並上鎖；目前的關卡路線會流動；通關後路線變青色並打勾，紅色根系熄滅。
    /// - 剛通關回到這個畫面時，播放一次解鎖過程。
    /// 原本的卡片清單只是隱藏：解鎖規則、預覽、威脅等級與自動測試都還在使用它。
    /// 圖片在 Resources/WorldMap；找不到圖或 Enabled 為 false 時維持原本的卡片清單。
    /// </summary>
    public class WorldMapUI : MonoBehaviour
    {
        private const float OverviewScale = 0.66f;
        private const float MoveSeconds = 0.4f;
        private const float FadeSpeed = 1.6f;
        private const float DotSpacing = 60f;
        private const float DotSpeed = 90f;
        private const string Clean = "#35E6FFFF";

        private static readonly Vector2 OverviewPosition = new Vector2(100f, -64f);
        private static readonly Vector2 RegionCenter = new Vector2(-450f, 18f);
        private static readonly Vector2 RegionSize = new Vector2(880f, 740f);

        /// <summary>看全圖時，左下角按鈕的位置（放在地底的空白處，不擋終局核心）。放大後回到原本的位置。</summary>
        private static readonly Dictionary<string, Vector2> OverviewButtons = new Dictionary<string, Vector2>
        {
            { "SkillTree", new Vector2(-772f, -290f) },
            { "Hero", new Vector2(-468f, -290f) },
            { "Back", new Vector2(-802f, -374f) },
            { "Challenge/Missions", new Vector2(-580f, -374f) },
            { "Challenge/Rules", new Vector2(-404f, -374f) },
            { "Challenge/Daily", new Vector2(-848f, -452f) },
            { "Challenge/Arena", new Vector2(-674f, -452f) },
            { "Challenge/Easy", new Vector2(-500f, -452f) }
        };

        private sealed class Site
        {
            public WorldMapSite Info;
            public LevelData Level;
            public WorldMapState State;
            public Image On;
            public Image Off;
            public Image Line;
            public Image Now;
            public Image Done;
            public Image Vein;
            public Color VeinColor;
            public Image Lock;
            public Image Plate;
            public CanvasGroup Label;
            public Button Button;
            public TMP_Text Name;
            public TMP_Text Rank;
        }

        private sealed class MovingButton
        {
            public RectTransform Rect;
            public Vector2 Home;
            public Vector2 Overview;
        }

        private readonly List<Site> _sites = new List<Site>();
        private readonly List<MovingButton> _buttons = new List<MovingButton>();
        private readonly List<RectTransform> _dots = new List<RectTransform>();
        private readonly Dictionary<Graphic, Color> _targets = new Dictionary<Graphic, Color>();
        private readonly List<Graphic> _finished = new List<Graphic>();
        private RectTransform _map;
        private RectTransform _dotRoot;
        private RectTransform _arrow;
        private RectTransform _ring;
        private Image _ringImage;
        private Image _liftBeam;
        private Image _wellBack;
        private Image _wellFront;
        private CanvasGroup _preview;
        private CanvasGroup _threat;
        private CanvasGroup _overviewButton;
        private CanvasGroup _status;
        private TMP_Text _statusText;
        private Site _current;
        private Site _focus;
        private Site _lastFocus;
        private float _progress = 1f;
        private float _fromScale;
        private float _toScale;
        private Vector2 _fromPosition;
        private Vector2 _toPosition;
        private float _detail;
        private bool _ready;

        /// <summary>上次在這個畫面看到的通關關卡；只存在記憶體，用來判斷要不要播放解鎖過程。</summary>
        private static HashSet<string> _seen;

        /// <summary>關掉就回到原本的卡片清單。要在進入關卡選擇之前設定。</summary>
        public static bool Enabled { get; set; } = true;

        public static WorldMapUI Instance { get; private set; }

        /// <summary>正在看全圖（右邊的關卡預覽沒有顯示）。</summary>
        public bool IsOverview
        {
            get { return _focus == null; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _seen = null;
            Enabled = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Enabled || Load("base_l") == null)
            {
                return;
            }

            var select = FindAnyObjectByType<LevelSelectUI>();
            if (select != null && select.GetComponent<WorldMapUI>() == null)
            {
                select.gameObject.AddComponent<WorldMapUI>();
            }
        }

        public static WorldMapState StateOf(bool unlocked, bool cleared)
        {
            return cleared ? WorldMapState.Cleared : unlocked ? WorldMapState.Current : WorldMapState.Locked;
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

        private IEnumerator Start()
        {
            SaveData save = Save;
            Transform list = transform.Find("List");
            if (list != null)
            {
                SetVisible(Group(list), 0f);
            }

            Build(save);
            HashSet<string> cleared = ClearedLevels(save);
            bool reveal = _seen != null && !cleared.SetEquals(_seen) && cleared.IsSupersetOf(_seen);
            Apply(reveal ? _seen : cleared, save, true);
            SnapTo(OverviewScale, OverviewPosition);
            _detail = 0f;
            _preview = GroupAt("Preview");
            SetVisible(_preview, 0f);

            // 威脅等級、角色與挑戰按鈕由 LevelPreviewUI.Start 建立，預設關卡在 LateUpdate 選定，等它們完成
            yield return null;
            yield return null;
            _threat = GroupAt("Threat");
            foreach (KeyValuePair<string, Vector2> pair in OverviewButtons)
            {
                var rect = transform.Find(pair.Key) as RectTransform;
                if (rect != null)
                {
                    _buttons.Add(new MovingButton { Rect = rect, Home = rect.anchoredPosition, Overview = pair.Value });
                }
            }

            _ready = true;
            ApplyDetail();
            SelectCurrent();
            _seen = cleared;
            if (reveal)
            {
                yield return new WaitForSecondsRealtime(0.7f);
                Apply(cleared, save, false);
                SelectCurrent();
            }
        }

        // ---------------- 建立 ----------------

        private void Build(SaveData save)
        {
            _map = UiKit.Node(transform, "WorldMap", UiKit.MC, 0f, 0f, WorldMapLayout.Width, WorldMapLayout.Height);
            _map.SetAsFirstSibling(); // 疊在標題、按鈕與所有視窗的下面
            Fill("SkyFill", new Rect(-4000f, -3000f, 10500f, 3002f), "#160B33FF");
            Fill("GroundFill", new Rect(-4000f, 1438f, 10500f, 3000f), "#0D0719FF");
            Layer("base_l");
            Layer("base_r");
            _wellBack = Picture("beam", new Rect(1052f, 200f, 56f, 330f));
            _liftBeam = Picture("beam", new Rect(1672f, 268f, 56f, 80f));

            LevelCatalog catalog = LevelCatalog.Load();
            List<LevelData> playable = LevelProgression.Playable(catalog != null ? catalog.levels : null);
            foreach (LevelData level in playable)
            {
                int index = level.levelNumber - 1;
                if (index >= 0 && index < WorldMapLayout.Sites.Length)
                {
                    _sites.Add(new Site { Info = WorldMapLayout.Sites[index], Level = level });
                }
            }

            // 終局核心在最底層，其他關卡依序疊上去
            for (int i = _sites.Count - 1; i >= 0; i--)
            {
                if (_sites[i].Level.levelNumber == 5)
                {
                    BuildPlace(_sites[i]);
                }
            }

            foreach (Site site in _sites)
            {
                if (site.Level.levelNumber != 5)
                {
                    BuildPlace(site);
                }
            }

            _wellFront = Picture("beam", new Rect(1052f, 586f, 56f, 714f));
            foreach (Site site in _sites)
            {
                string vein = "vein" + site.Level.levelNumber;
                site.Vein = WorldMapLayout.Layers.ContainsKey(vein) ? Layer(vein) : null;
            }

            foreach (Site site in _sites)
            {
                site.Line = Layer("line" + site.Level.levelNumber);
            }

            _dotRoot = UiKit.Node(_map, "Dots", UiKit.TL, 0f, 0f, WorldMapLayout.Width, WorldMapLayout.Height);
            foreach (Site site in _sites)
            {
                site.Now = Layer("now" + site.Level.levelNumber);
                site.Done = Layer("done" + site.Level.levelNumber);
            }

            _ringImage = Picture("ring", new Rect(0f, 0f, 96f, 96f));
            _ring = _ringImage.rectTransform;
            _arrow = Picture("arrow", new Rect(0f, 0f, 60f, 72f)).rectTransform;
            foreach (Site site in _sites)
            {
                BuildLabel(site);
            }

            LinkNavigation();
            BuildOverlay();
        }

        private void BuildPlace(Site site)
        {
            int number = site.Level.levelNumber;
            site.Off = Layer("lv" + number + "_off");
            site.On = Layer("lv" + number + "_on");
        }

        private void BuildLabel(Site site)
        {
            Image area = Picture(string.Empty, site.Info.Hit);
            area.name = "Hit" + site.Level.levelNumber;
            area.color = Color.clear;
            MakeButton(area, site).navigation = new Navigation { mode = Navigation.Mode.None };

            site.Lock = Picture("lock", new Rect(site.Info.Lock.x - 48f, site.Info.Lock.y - 48f, 96f, 96f));
            Vector2 at = site.Info.Label;
            site.Plate = Picture("plate", new Rect(at.x, at.y, 360f, 76f));
            site.Plate.name = "Level" + site.Level.levelNumber;
            site.Button = MakeButton(site.Plate, site);
            site.Plate.gameObject.AddComponent<ButtonHover>();
            site.Label = Group(site.Plate.transform);
            Transform plate = site.Plate.transform;
            UiKit.Txt(plate, "Number", site.Level.levelNumber.ToString(), 44f, UiKit.ML, 6f, 0f, 68f, 64f, "CB", "#120A24FF");
            site.Name = UiKit.Txt(plate, "Name", string.Empty, 38f, UiKit.ML, 90f, 0f, 184f, 60f, "LB", "#FFFFFFFF");
            site.Rank = UiKit.Txt(plate, "Rank", string.Empty, 42f, UiKit.ML, 276f, 0f, 72f, 60f, "CB", "#FFFFFFFF");
        }

        private Button MakeButton(Image image, Site site)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => Focus(site));
            image.gameObject.AddComponent<ButtonSfx>();
            return button;
        }

        /// <summary>鍵盤：左／上是前一關，右／下是後一關。</summary>
        private void LinkNavigation()
        {
            for (int i = 0; i < _sites.Count; i++)
            {
                Button before = i > 0 ? _sites[i - 1].Button : null;
                Button after = i + 1 < _sites.Count ? _sites[i + 1].Button : null;
                _sites[i].Button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = before,
                    selectOnUp = before,
                    selectOnRight = after,
                    selectOnDown = after
                };
            }
        }

        private void BuildOverlay()
        {
            Button back = UiKit.Btn(transform, "MapOverview", "看全圖", 28f, -130f, 366f, 220f, 60f, "#0A1228F2", "#3DEBFFFF");
            back.onClick.AddListener(ShowOverview);
            _overviewButton = Group(back.transform);
            RectTransform status = UiKit.Panel(transform, "MapStatus", UiKit.MC, 705f, -468f, 440f, 96f, "#0A1228E6", "#3DEBFF73");
            _status = Group(status);
            _statusText = UiKit.Txt(status, "Text", string.Empty, 28f, UiKit.MC, 0f, 18f, 400f, 42f, "CB", "#EAF4FFFF");
            UiKit.Txt(status, "Hint", "點選關卡查看情報", 22f, UiKit.MC, 0f, -22f, 400f, 34f, "C", "#9DB0D6FF");
            back.transform.SetSiblingIndex(1); // 緊接在地圖上面，任務、規則、角色等視窗會蓋住它們
            status.SetSiblingIndex(2);
        }

        // ---------------- 進度 ----------------

        private void Apply(HashSet<string> cleared, SaveData save, bool instant)
        {
            var levels = new List<LevelData>();
            foreach (Site site in _sites)
            {
                levels.Add(site.Level);
            }

            _current = null;
            int count = 0;
            foreach (Site site in _sites)
            {
                bool done = cleared.Contains(site.Level.levelId);
                site.State = StateOf(LevelProgression.IsUnlocked(levels, site.Level, cleared.Contains), done);
                if (done)
                {
                    count++;
                }
                else if (site.State == WorldMapState.Current && _current == null)
                {
                    _current = site;
                }

                Show(site, save, instant);
            }

            Tint(_liftBeam, Alpha(StateAt(4) != WorldMapState.Locked), instant);
            Tint(_wellBack, Alpha(StateAt(5) != WorldMapState.Locked), instant);
            Tint(_wellFront, Alpha(StateAt(5) != WorldMapState.Locked), instant);
            _statusText.text = count == _sites.Count ? "全部淨化完成" : "已淨化 " + count + "／" + _sites.Count;
            BuildDots();
            _arrow.gameObject.SetActive(_current != null);
            _ring.gameObject.SetActive(_current != null);
            if (_current != null)
            {
                Place(_ring, _current.Info.Entry);
            }
        }

        private void Show(Site site, SaveData save, bool instant)
        {
            bool open = site.State != WorldMapState.Locked;
            bool done = site.State == WorldMapState.Cleared;
            Color own = UiKit.Hex(site.Info.Color);
            Color line = done ? UiKit.Hex(Clean) : own;
            line.a = open ? 1f : 0f;
            Tint(site.On, Alpha(open), instant);
            Tint(site.Off, Alpha(!open), instant);
            Tint(site.Line, line, instant);
            Tint(site.Now, Alpha(open && !done), instant);
            Tint(site.Done, Alpha(done), instant);
            Tint(site.Lock, Alpha(!open), instant);
            Tint(site.Plate, !open ? UiKit.Hex("#8D7BB5FF") : done ? UiKit.Hex(Clean) : own, instant);
            site.VeinColor = UiKit.Hex(done ? "#3F7FA0FF" : "#FF3B55FF");
            if (instant && site.Vein != null)
            {
                site.Vein.color = site.VeinColor;
            }

            site.Name.text = open ? site.Level.displayName : "未解鎖";
            site.Name.color = UiKit.Hex(open ? "#FFFFFFFF" : "#B9AED6FF");
            Rank rank = Rank.C;
            bool ranked = done && save != null && save.TryGetBestRank(site.Level.levelId, out rank);
            site.Rank.text = ranked ? rank.ToString() : string.Empty;
            site.Rank.color = ResultUI.RankColor(rank);
        }

        private WorldMapState StateAt(int levelNumber)
        {
            foreach (Site site in _sites)
            {
                if (site.Level.levelNumber == levelNumber)
                {
                    return site.State;
                }
            }

            return WorldMapState.Locked;
        }

        private HashSet<string> ClearedLevels(SaveData save)
        {
            var cleared = new HashSet<string>();
            foreach (Site site in _sites)
            {
                if (save != null && save.HasCleared(site.Level.levelId))
                {
                    cleared.Add(site.Level.levelId);
                }
            }

            return cleared;
        }

        private void BuildDots()
        {
            foreach (RectTransform dot in _dots)
            {
                Destroy(dot.gameObject);
            }

            _dots.Clear();
            if (_current == null)
            {
                return;
            }

            int count = Mathf.FloorToInt(WorldMapLayout.Length(_current.Info.Path) / DotSpacing);
            for (int i = 0; i < count; i++)
            {
                Image dot = Picture("dot", new Rect(0f, 0f, 10f, 10f));
                dot.transform.SetParent(_dotRoot, false);
                _dots.Add(dot.rectTransform);
            }
        }

        // ---------------- 切換 ----------------

        /// <summary>放大某一關並顯示右邊的預覽；沒解鎖的也可以看，但不能進入。</summary>
        public void Focus(int levelNumber)
        {
            foreach (Site site in _sites)
            {
                if (site.Level.levelNumber == levelNumber)
                {
                    Focus(site);
                }
            }
        }

        private void Focus(Site site)
        {
            if (!_ready)
            {
                return;
            }

            _focus = site;
            _lastFocus = site;
            ApplyDetail();
            LevelPreviewUI preview = LevelPreviewUI.Instance;
            foreach (LevelCardView card in GetComponentsInChildren<LevelCardView>())
            {
                if (preview != null && card.Level == site.Level)
                {
                    preview.Show(card);
                }
            }

            float scale;
            Vector2 position;
            WorldMapLayout.Frame(site.Info.Focus, RegionCenter, RegionSize, 1.25f, out scale, out position);
            MoveTo(scale, position);
            Transform enter = transform.Find("Preview/Enter");
            if (enter != null && site.State != WorldMapState.Locked)
            {
                SetVisible(_preview, Mathf.Max(_detail, 0.02f)); // 先開放互動，才能用 Enter 鍵直接進入
                enter.GetComponent<Button>().Select();
            }
        }

        public void ShowOverview()
        {
            Site last = _focus;
            _focus = null;
            MoveTo(OverviewScale, OverviewPosition);
            if (last != null)
            {
                last.Button.Select();
            }
        }

        private void SelectCurrent()
        {
            Site site = _current ?? (_sites.Count > 0 ? _sites[_sites.Count - 1] : null);
            if (site != null && IsOverview && !WindowOpen)
            {
                site.Button.Select();
            }
        }

        private void MoveTo(float scale, Vector2 position)
        {
            _fromScale = _map.localScale.x;
            _fromPosition = _map.anchoredPosition;
            _toScale = scale;
            _toPosition = position;
            _progress = 0f;
        }

        private void SnapTo(float scale, Vector2 position)
        {
            _toScale = scale;
            _toPosition = position;
            _progress = 1f;
            _map.localScale = new Vector3(scale, scale, 1f);
            _map.anchoredPosition = position;
        }

        private void Update()
        {
            if (!_ready)
            {
                return;
            }

            if (!IsOverview && Input.GetMouseButtonDown(1) && !WindowOpen)
            {
                ShowOverview();
            }

            float delta = Time.unscaledDeltaTime;
            if (_progress < 1f)
            {
                _progress = Mathf.Min(1f, _progress + delta / MoveSeconds);
                float t = Mathf.SmoothStep(0f, 1f, _progress);
                float scale = Mathf.Lerp(_fromScale, _toScale, t);
                _map.localScale = new Vector3(scale, scale, 1f);
                _map.anchoredPosition = Vector2.Lerp(_fromPosition, _toPosition, t);
            }

            float detail = Mathf.MoveTowards(_detail, IsOverview ? 0f : 1f, delta / MoveSeconds);
            if (!Mathf.Approximately(detail, _detail))
            {
                _detail = detail;
                ApplyDetail();
            }

            UpdateTints(delta);
            UpdateRoute();
        }

        private void ApplyDetail()
        {
            SetVisible(_preview, _detail);
            SetVisible(_threat, _detail);
            SetVisible(_overviewButton, _detail);
            SetVisible(_status, 1f - _detail);
            foreach (Site site in _sites)
            {
                // 放大時只留這一關的名牌，其他的會壓到按鈕
                SetVisible(site.Label, site == _lastFocus ? 1f : 1f - _detail);
            }

            float t = Mathf.SmoothStep(0f, 1f, _detail);
            foreach (MovingButton button in _buttons)
            {
                button.Rect.anchoredPosition = Vector2.Lerp(button.Overview, button.Home, t);
            }
        }

        private void UpdateTints(float delta)
        {
            float step = FadeSpeed * delta;
            _finished.Clear();
            foreach (KeyValuePair<Graphic, Color> pair in _targets)
            {
                pair.Key.color = Toward(pair.Key.color, pair.Value, step);
                if (pair.Key.color == pair.Value)
                {
                    _finished.Add(pair.Key);
                }
            }

            foreach (Graphic graphic in _finished)
            {
                _targets.Remove(graphic);
            }

            float pulse = 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 3f);
            foreach (Site site in _sites)
            {
                if (site.Vein == null)
                {
                    continue;
                }

                Color target = site.VeinColor;
                target.a = site.State == WorldMapState.Cleared ? 1f : pulse;
                site.Vein.color = Toward(site.Vein.color, target, step);
            }
        }

        /// <summary>目前關卡的路線：白點往終點流動，入口有跳動的箭頭與光圈。</summary>
        private void UpdateRoute()
        {
            if (_current == null)
            {
                return;
            }

            float time = Time.unscaledTime;
            float length = _dots.Count * DotSpacing;
            for (int i = 0; i < _dots.Count; i++)
            {
                Place(_dots[i], WorldMapLayout.PointAt(_current.Info.Path, Mathf.Repeat(time * DotSpeed + i * DotSpacing, length)));
            }

            Vector2 entry = _current.Info.Entry;
            Place(_arrow, new Vector2(entry.x, entry.y - 58f - 8f * Mathf.Abs(Mathf.Sin(time * 3f))));
            float wave = Mathf.Repeat(time * 0.7f, 1f);
            float size = Mathf.Lerp(0.7f, 1.7f, wave);
            _ring.localScale = new Vector3(size, size, 1f);
            _ringImage.color = new Color(1f, 1f, 1f, 1f - wave);
        }

        // ---------------- 工具 ----------------

        private static SaveData Save
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }

        private static bool WindowOpen
        {
            get
            {
                return (ChallengeUI.Instance != null && ChallengeUI.Instance.IsOpen) ||
                       (HeroPicker.Instance != null && HeroPicker.Instance.IsOpen);
            }
        }

        private static Sprite Load(string name)
        {
            return Resources.Load<Sprite>("WorldMap/" + name);
        }

        private Image Layer(string name)
        {
            return Picture(name, WorldMapLayout.Layers[name]);
        }

        private void Fill(string name, Rect area, string color)
        {
            Image image = Picture(string.Empty, area);
            image.name = name;
            image.color = UiKit.Hex(color);
        }

        /// <summary>在地圖座標放一張圖；軸心在中央，縮放時不會位移。</summary>
        private Image Picture(string sprite, Rect area)
        {
            RectTransform node = UiKit.Node(_map, sprite, UiKit.TL, 0f, 0f, area.width, area.height);
            node.pivot = UiKit.MC;
            Place(node, area.center);
            var image = node.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            if (sprite.Length > 0)
            {
                image.sprite = Load(sprite);
                image.enabled = image.sprite != null; // 少圖時不要出現白色方塊
            }

            return image;
        }

        private static void Place(RectTransform rect, Vector2 point)
        {
            rect.anchoredPosition = new Vector2(point.x, -point.y);
        }

        private void Tint(Graphic graphic, Color color, bool instant)
        {
            if (instant)
            {
                _targets.Remove(graphic);
                graphic.color = color;
            }
            else
            {
                _targets[graphic] = color;
            }
        }

        private static Color Alpha(bool visible)
        {
            return new Color(1f, 1f, 1f, visible ? 1f : 0f);
        }

        private static Color Toward(Color from, Color to, float step)
        {
            return new Color(Mathf.MoveTowards(from.r, to.r, step), Mathf.MoveTowards(from.g, to.g, step),
                Mathf.MoveTowards(from.b, to.b, step), Mathf.MoveTowards(from.a, to.a, step));
        }

        private CanvasGroup GroupAt(string path)
        {
            Transform target = transform.Find(path);
            return target != null ? Group(target) : null;
        }

        private static CanvasGroup Group(Transform target)
        {
            var group = target.GetComponent<CanvasGroup>();
            return group != null ? group : target.gameObject.AddComponent<CanvasGroup>();
        }

        private static void SetVisible(CanvasGroup group, float alpha)
        {
            if (group == null)
            {
                return;
            }

            group.alpha = alpha;
            group.interactable = alpha > 0.01f;
            group.blocksRaycasts = alpha > 0.5f;
        }
    }
}
