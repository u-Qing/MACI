using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 關卡選擇左下方的「任務」「規則」「每日挑戰」「競技場」「輕鬆模式」按鈕，以及各自的視窗（FR-10.11–10.17）。
    /// 由 LevelPreviewUI 建立，換關卡時更新。ESC 先關視窗，再按一次才回主選單。
    /// </summary>
    public class ChallengeUI : MonoBehaviour
    {
        private const string Fill = "#0A1228F2";
        private const string Bright = "#EAF4FFFF";
        private const string Muted = "#9DB0D6FF";
        private const string Gold = "#FFD24AFF";
        private const int MissionRows = 3;

        private readonly TMP_Text[] _states = new TMP_Text[RunRules.All.Length];
        private readonly TMP_Text[] _rewards = new TMP_Text[RunRules.All.Length];
        private LevelSelectUI _owner;
        private LevelData _level;
        private bool _open;
        private Button _rulesButton;
        private Button _dailyButton;
        private Button _missionsButton;
        private Button _arenaButton;
        private Button _easyButton;
        private GameObject _rules;
        private GameObject _daily;
        private GameObject _missions;
        private GameObject _arena;
        private readonly TMP_Text[] _missionTexts = new TMP_Text[MissionRows];
        private readonly TMP_Text[] _missionStates = new TMP_Text[MissionRows];
        private TMP_Text _missionsTitle;
        private TMP_Text _endlessText;
        private TMP_Text _rushText;
        private Button _endlessStart;
        private Button _rushStart;
        private TMP_Text _rulesTotal;
        private TMP_Text _dailyTitle;
        private TMP_Text _dailyText;
        private TMP_Text _dailyReward;
        private Button _start;
        private DailyPlan _plan;
        private GameObject _lastSelected;

        public static ChallengeUI Instance { get; private set; }

        /// <summary>有視窗開著。</summary>
        public bool IsOpen
        {
            get { return _rules.activeSelf || _daily.activeSelf || _missions.activeSelf || _arena.activeSelf; }
        }

        /// <param name="screen">關卡選擇畫面的根節點；座標與 Editor/UIBuilder 的 LevelSelectLayout 相同。</param>
        public static ChallengeUI Create(Transform screen, LevelSelectUI owner)
        {
            RectTransform root = UiKit.Node(screen, "Challenge", UiKit.MC, 0f, 0f, 1920f, 1080f);
            var ui = root.gameObject.AddComponent<ChallengeUI>();
            ui._owner = owner;
            ui._missionsButton = UiKit.Btn(root, "Missions", "任務", 24f, -798f, -496f, 164f, 62f, Fill, "#5CFFA0FF");
            ui._rulesButton = UiKit.Btn(root, "Rules", "規則", 24f, -624f, -496f, 164f, 62f, Fill, "#FFB37AFF");
            ui._dailyButton = UiKit.Btn(root, "Daily", "每日挑戰", 24f, -450f, -496f, 164f, 62f, Fill, Gold);
            ui._arenaButton = UiKit.Btn(root, "Arena", "競技場", 24f, -276f, -496f, 164f, 62f, Fill, "#FF5C8AFF");
            ui._easyButton = UiKit.Btn(root, "Easy", "輕鬆", 24f, -102f, -496f, 164f, 62f, Fill, "#9DFFC4FF");
            UiKit.Icon(ui._missionsButton, "ex_mission", 38f, "#5CFFA0FF");
            UiKit.Icon(ui._rulesButton, "ex_rules", 38f, "#FFB37AFF");
            UiKit.Icon(ui._dailyButton, "ex_daily", 38f, Gold);
            UiKit.Icon(ui._arenaButton, "ex_arena", 38f, "#FF5C8AFF");
            UiKit.Icon(ui._easyButton, "ex_easy", 38f, "#9DFFC4FF");
            ui._easyButton.onClick.AddListener(ui.ToggleEasy);
            ui._easyButton.gameObject.SetActive(Extras.Easy);
            ui._missionsButton.onClick.AddListener(ui.OpenMissions);
            ui._arenaButton.onClick.AddListener(ui.OpenArena);
            ui._rulesButton.onClick.AddListener(ui.OpenRules);
            ui._dailyButton.onClick.AddListener(ui.OpenDaily);
            ui.BuildRules(root);
            ui.BuildDaily(root);
            ui.BuildMissions(root);
            ui.BuildArena(root);
            ui._missionsButton.gameObject.SetActive(Extras.Missions);
            ui._arenaButton.gameObject.SetActive(Extras.Arena);
            ui._rulesButton.gameObject.SetActive(Extras.Rules);
            ui._dailyButton.gameObject.SetActive(Extras.Daily);
            return ui;
        }

        private void Awake()
        {
            Instance = this;
            DailyChallenge.Cancel(); // 回到關卡選擇，下一場就是一般關卡
            ArenaMode.Select(ArenaKind.None);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------------- 版面 ----------------

        private static Transform Window(Transform root, string name, string title, float height, out GameObject screen)
        {
            RectTransform node = UiKit.Node(root, name, UiKit.MC, 0f, 0f, 1920f, 1080f);
            screen = node.gameObject;
            Image dim = UiKit.Pic(node, "Dim", "", UiKit.MC, 0f, 0f, 4000f, 3000f, "#04070FD9");
            dim.raycastTarget = true; // 擋住後面的卡片與按鈕
            Transform panel = UiKit.Panel(node, "Panel", UiKit.MC, 0f, 0f, 1000f, height, "#0A1228FA", "#3DEBFF99");
            UiKit.Txt(panel, "Title", title, 42f, UiKit.MC, 0f, height * 0.5f - 56f, 900f, 60f, "CB", Bright);
            return panel;
        }

        private void BuildRules(Transform root)
        {
            Transform panel = Window(root, "RulesWindow", "挑戰規則", 760f, out _rules);
            UiKit.Txt(panel, "Note", "可以複選。每一關的每項規則，第一次帶著通關時給晶片", 25f, UiKit.MC, 0f, 268f, 900f, 40f, "C", Muted);
            for (int i = 0; i < RunRules.All.Length; i++)
            {
                RuleInfo info = RunRules.All[i];
                Button row = UiKit.Btn(panel, info.Id, string.Empty, 20f, 0f, 190f - i * 88f, 920f, 78f, "#050A16FF", "#9DB0D6FF");
                row.onClick.AddListener(() => Toggle(info.Rule));
                _states[i] = UiKit.Txt(row.transform, "State", "關", 28f, UiKit.ML, 20f, 0f, 60f, 50f, "CB", Muted);
                bool icon = Resources.Load<Sprite>("UI/ex_rule_" + info.Id) != null;
                if (icon)
                {
                    UiKit.Pic(row.transform, "Icon", "ex_rule_" + info.Id, UiKit.ML, 88f, 0f, 48f, 48f, "#FFB37AFF");
                }

                UiKit.Txt(row.transform, "Name", info.Name, 29f, UiKit.ML, icon ? 146f : 100f, 0f, icon ? 128f : 170f, 50f, "LB", Bright);
                UiKit.Txt(row.transform, "Text", info.Text, 24f, UiKit.ML, 280f, 0f, 460f, 50f, "L", "#C6D4F0FF");
                _rewards[i] = UiKit.Txt(row.transform, "Reward", "晶片 +1", 24f, UiKit.MR, -24f, 0f, 150f, 50f, "R", Gold);
            }

            _rulesTotal = UiKit.Txt(panel, "Total", "", 26f, UiKit.MC, 0f, -240f, 900f, 42f, "C", Gold);
            Button close = UiKit.Btn(panel, "Close", "完成", 30f, 0f, -316f, 320f, 68f, Fill, "#3DEBFFFF");
            close.onClick.AddListener(() => CloseWindow());
            _rules.SetActive(false);
        }

        private void BuildDaily(Transform root)
        {
            Transform panel = Window(root, "DailyWindow", "每日挑戰", 620f, out _daily);
            _dailyTitle = UiKit.Txt(panel, "Level", "", 36f, UiKit.MC, 0f, 170f, 900f, 54f, "CB", Gold);
            _dailyText = UiKit.Txt(panel, "Text", "", 27f, UiKit.MC, 0f, 38f, 900f, 180f, "C", "#C6D4F0FF");
            _dailyReward = UiKit.Txt(panel, "Reward", "", 25f, UiKit.MC, 0f, -118f, 900f, 80f, "C", Muted);
            _start = UiKit.Btn(panel, "Start", "開始挑戰", 30f, -180f, -232f, 320f, 72f, Fill, Gold);
            _start.onClick.AddListener(StartDaily);
            Button close = UiKit.Btn(panel, "Close", "返回", 30f, 180f, -232f, 320f, 72f, Fill, "#3DEBFFFF");
            close.onClick.AddListener(() => CloseWindow());
            _daily.SetActive(false);
        }

        private void BuildMissions(Transform root)
        {
            Transform panel = Window(root, "MissionsWindow", "任務", 560f, out _missions);
            _missionsTitle = UiKit.Txt(panel, "Level", "", 26f, UiKit.MC, 0f, 168f, 900f, 42f, "C", Muted);
            for (int i = 0; i < MissionRows; i++)
            {
                Transform row = UiKit.Panel(panel, "Row" + i, UiKit.MC, 0f, 90f - i * 88f, 920f, 78f, "#050A16FF", "#9DB0D680");
                _missionTexts[i] = UiKit.Txt(row, "Text", "", 28f, UiKit.ML, 30f, 0f, 640f, 50f, "L", Bright);
                _missionStates[i] = UiKit.Txt(row, "State", "", 25f, UiKit.MR, -28f, 0f, 200f, 50f, "R", Gold);
            }

            Button close = UiKit.Btn(panel, "Close", "返回", 30f, 0f, -214f, 320f, 68f, Fill, "#3DEBFFFF");
            close.onClick.AddListener(() => CloseWindow());
            _missions.SetActive(false);
        }

        private void BuildArena(Transform root)
        {
            Transform panel = Window(root, "ArenaWindow", "競技場", 640f, out _arena);
            UiKit.Txt(panel, "Note", "沒有評級，不保留核心；威脅等級與規則不生效", 25f, UiKit.MC, 0f, 204f, 900f, 40f, "C", Muted);
            _endlessStart = ArenaRow(panel, "Endless", 96f, out _endlessText, ArenaKind.Endless);
            _rushStart = ArenaRow(panel, "BossRush", -72f, out _rushText, ArenaKind.BossRush);
            Button close = UiKit.Btn(panel, "Close", "返回", 30f, 0f, -250f, 320f, 68f, Fill, "#3DEBFFFF");
            close.onClick.AddListener(() => CloseWindow());
            _arena.SetActive(false);
        }

        private Button ArenaRow(Transform panel, string name, float y, out TMP_Text text, ArenaKind kind)
        {
            Transform row = UiKit.Panel(panel, name, UiKit.MC, 0f, y, 920f, 150f, "#050A16FF", "#FF5C8A80");
            string art = kind == ArenaKind.Endless ? "ex_endless" : "ex_rush";
            bool icon = Resources.Load<Sprite>("UI/" + art) != null;
            if (icon)
            {
                UiKit.Pic(row, "Icon", art, UiKit.ML, 24f, 0f, 96f, 96f, "#FF8FB0FF");
            }

            float left = icon ? 138f : 30f;
            UiKit.Txt(row, "Name", ArenaMode.Name(kind), 34f, UiKit.ML, left, 42f, 480f, 50f, "LB", Bright);
            text = UiKit.Txt(row, "Text", "", 23f, UiKit.ML, left, -24f, 560f, 80f, "L", "#C6D4F0FF");
            Button start = UiKit.Btn(row, "Start", "開始", 28f, 330f, 0f, 200f, 72f, Fill, Gold);
            start.onClick.AddListener(() => StartArena(kind));
            return start;
        }

        // ---------------- 流程 ----------------

        private static SaveData Save
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }

        /// <summary>換成另一關；還沒通關過的關卡不能加規則。</summary>
        public void Show(LevelData level, bool unlocked)
        {
            _level = level;
            _open = level != null && unlocked && Save != null && Save.HasCleared(level.levelId);
            Refresh();
        }

        public void OpenRules()
        {
            if (_open && !EasyMode.IsOn(Save))
            {
                Open(_rules);
            }
        }

        public void OpenMissions()
        {
            Open(_missions);
        }

        public void OpenArena()
        {
            Open(_arena);
        }

        public void OpenDaily()
        {
            Open(_daily);
        }

        private void Open(GameObject window)
        {
            EventSystem events = EventSystem.current;
            _lastSelected = events != null ? events.currentSelectedGameObject : null;
            if (events != null)
            {
                events.SetSelectedGameObject(null); // 視窗開著時按 Enter 不會進入後面的關卡
            }

            _rules.SetActive(window == _rules);
            _daily.SetActive(window == _daily);
            _missions.SetActive(window == _missions);
            _arena.SetActive(window == _arena);
            Refresh();
        }

        /// <summary>關閉視窗；本來就沒開時回傳 false。</summary>
        public bool CloseWindow()
        {
            if (!IsOpen)
            {
                return false;
            }

            _rules.SetActive(false);
            _daily.SetActive(false);
            _missions.SetActive(false);
            _arena.SetActive(false);
            if (EventSystem.current != null && _lastSelected != null)
            {
                EventSystem.current.SetSelectedGameObject(_lastSelected);
            }

            return true;
        }

        /// <summary>打開或關閉輕鬆模式，立刻存檔。</summary>
        public void ToggleEasy()
        {
            SaveData save = Save;
            if (save == null)
            {
                return;
            }

            EasyMode.Set(save, !EasyMode.IsOn(save));
            SaveSystem.Instance.Save();
            Refresh();
            if (ThreatPicker.Instance != null)
            {
                ThreatPicker.Instance.Refresh();
            }
        }

        public void Toggle(RunRule rule)
        {
            RunRules.Toggle(rule);
            Refresh();
        }

        public void StartDaily()
        {
            LevelData level = LevelOf(_plan != null ? _plan.LevelId : string.Empty);
            if (level != null && _owner != null)
            {
                DailyChallenge.Start(_plan);
                _owner.Play(level);
            }
        }

        public void StartArena(ArenaKind kind)
        {
            LevelData level = LevelOf(ArenaMode.LevelId);
            if (ArenaMode.Unlocked(Save) && level != null && _owner != null)
            {
                ArenaMode.Select(kind);
                _owner.Play(level);
            }
        }

        private void Refresh()
        {
            Label(_easyButton).text = EasyMode.IsOn(Save) ? "輕鬆　開" : "輕鬆　關";
            RefreshRules();
            RefreshDaily();
            RefreshMissions();
            RefreshArena();
        }

        private void RefreshMissions()
        {
            string id = _level != null ? _level.levelId : string.Empty;
            System.Collections.Generic.List<MissionInfo> list = Missions.For(id);
            Label(_missionsButton).text = "任務 " + Missions.DoneCount(Save, id) + "/" + list.Count;
            _missionsButton.interactable = list.Count > 0;
            _missionsTitle.text = _level != null ? "第 " + _level.levelNumber + " 關　" + _level.displayName + "　｜　通關時達成才算，可以分幾場完成" : string.Empty;
            for (int i = 0; i < MissionRows; i++)
            {
                bool used = i < list.Count;
                bool done = used && Missions.Done(Save, list[i]);
                _missionTexts[i].text = used ? list[i].Text : string.Empty;
                _missionStates[i].text = !used ? string.Empty : done ? "已完成" : "晶片 +" + Missions.RewardChips;
                _missionStates[i].color = UiKit.Hex(done ? "#5CFFA0FF" : Gold);
            }
        }

        private void RefreshArena()
        {
            bool open = ArenaMode.Unlocked(Save);
            int wave = ArenaMode.BestWave(Save);
            int rush = ArenaMode.BestRush(Save);
            _endlessStart.interactable = open;
            _rushStart.interactable = open;
            _endlessText.text = !open ? "通關第 5 關後開放"
                : "怪物不停出現，每 5 波來一隻守關者\n" + (wave > 0 ? "最高 " + wave + " 波" : "還沒有紀錄") + "，每 5 波新紀錄給 1 個晶片";
            _rushText.text = !open ? "通關第 5 關後開放"
                : "五隻 Boss 連續登場並計時\n" + (rush > 0 ? "最快 " + LevelResult.FormatTime(rush) : "第一次完成給 " + ArenaMode.RushChips + " 個晶片");
        }

        private void RefreshRules()
        {
            int count = RunRules.Count(RunRules.Selected);
            bool easy = EasyMode.IsOn(Save);
            _rulesButton.interactable = _open && !easy;
            Label(_rulesButton).text = easy ? "規則　停用" : !_open ? "規則　未開放" : count > 0 ? "規則　" + count + " 項" : "規則";
            if (_level == null)
            {
                return;
            }

            for (int i = 0; i < RunRules.All.Length; i++)
            {
                RuleInfo info = RunRules.All[i];
                bool on = (RunRules.Selected & info.Rule) != 0;
                bool claimed = RunRules.Claimed(Save, _level.levelId, info);
                _states[i].text = on ? "開" : "關";
                _states[i].color = UiKit.Hex(on ? Gold : Muted);
                _rewards[i].text = claimed ? "已領過" : "晶片 +" + info.Chips;
                _rewards[i].color = UiKit.Hex(claimed ? Muted : Gold);
            }

            _rulesTotal.text = "第 " + _level.levelNumber + " 關　帶著這些規則通關：晶片 +" +
                               RunRules.Reward(Save, _level.levelId, RunRules.Selected);
        }

        private void RefreshDaily()
        {
            SaveData save = Save;
            _plan = save != null ? DailyChallenge.For(DateTime.Now, save.HasCleared) : null;
            LevelData level = LevelOf(_plan != null ? _plan.LevelId : string.Empty);
            bool done = _plan != null && DailyChallenge.Done(save, _plan.Date);
            Label(_dailyButton).text = done ? "每日　已完成" : "每日挑戰";
            _start.interactable = level != null;
            if (level == null)
            {
                _dailyTitle.text = "還沒開放";
                _dailyText.text = "通關第 1 關之後，每天會有一個不同的挑戰";
                _dailyReward.text = string.Empty;
                return;
            }

            string rules = string.Empty;
            foreach (RuleInfo info in RunRules.All)
            {
                if ((_plan.Rules & info.Rule) != 0)
                {
                    rules += "\n" + info.Name + "：" + info.Text;
                }
            }

            int days = DailyChallenge.CompletedDays(save);
            _dailyTitle.text = (_plan.Date / 100 % 100) + " 月 " + (_plan.Date % 100) + " 日　第 " + level.levelNumber + " 關　" + level.displayName;
            _dailyText.text = "威脅等級 " + _plan.Threat + rules;
            _dailyReward.text = (done ? "今天的獎勵已經領過，仍然可以再挑戰" : "今天第一次通關：晶片 +" + DailyChallenge.RewardChips) +
                                (days > 0 ? "\n已完成 " + days + " 天" : string.Empty);
        }

        private static LevelData LevelOf(string levelId)
        {
            LevelCatalog catalog = string.IsNullOrEmpty(levelId) ? null : LevelCatalog.Load();
            if (catalog == null || catalog.levels == null)
            {
                return null;
            }

            foreach (LevelData level in catalog.levels)
            {
                if (level != null && level.implemented && level.levelId == levelId)
                {
                    return level;
                }
            }

            return null;
        }

        private static TMP_Text Label(Button button)
        {
            return button.transform.Find("Label").GetComponent<TMP_Text>();
        }
    }
}
