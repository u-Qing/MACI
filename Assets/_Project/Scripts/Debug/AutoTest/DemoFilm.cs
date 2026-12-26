#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 錄製展示影片的素材（只在編輯器，T30）：從全新的測試存檔開始，依序錄五關、技能樹、暫停、資料庫、設定、製作群與威脅等級，
    /// 每段一支 MP4，存到 Logs/demo/；同名的 .txt 是該段重要事件的時間，剪輯時對照用。
    /// 精準閃避與三選一強化和正式遊玩一樣開啟，強化由畫面上的游標點選。
    /// 戰鬥由 AutoPilot 操作，選單移動畫面上的游標再按按鈕。
    /// </summary>
    public partial class DemoFilm : ProbeBase
    {
        private const string Folder = "Logs/demo";
        private static readonly string[] Marks = { "[Rec]", "[Film]", "[Perk]", "[Dodge]", "[Threat]", "[Kit]", "[Boss]", "[Route]", "[Affix]" };

        private static string[] _only;

        private readonly StringBuilder _marks = new StringBuilder();
        private VideoCapture _film;
        private DemoPointer _pointer;
        private string _clip;

        [UnityEditor.MenuItem("CyberInvasion/工具/錄製展示影片（Play 中執行）")]
        private static void RunAllClips()
        {
            Run(null);
        }

        /// <param name="only">只錄這些段落；null 是全部。沒有錄的關卡仍會先玩過，後面的段落才有進度。</param>
        public static void Run(string[] only)
        {
            _only = only;
            _tour = false;
            Launch<DemoFilm>();
        }

        protected override string Prefix
        {
            get { return "[Film]"; }
        }

        private void OnEnable()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= HandleLog;
        }

        /// <summary>實際的滑鼠不影響畫面：錄影時使用電腦的人移動滑鼠，關卡預覽會跟著變。按鈕由 Click 直接送事件。</summary>
        private void Update()
        {
            BaseInputModule module = EventSystem.current != null ? EventSystem.current.currentInputModule : null;
            if (module != null && !(module.inputOverride is NoMouse))
            {
                module.inputOverride = module.gameObject.AddComponent<NoMouse>();
            }
        }

        private sealed class NoMouse : BaseInput
        {
            public override bool mousePresent
            {
                get { return false; }
            }
        }

        private void HandleLog(string message, string stack, LogType type)
        {
            if (_film != null && Array.Exists(Marks, message.StartsWith))
            {
                _marks.AppendFormat("{0,6:F1}  {1}\n", _film.Seconds, message);
            }
        }

        protected override IEnumerator Steps()
        {
            if (DebugTools.Instance != null)
            {
                DebugTools.Instance.enabled = false; // 左下角的除錯文字
            }

            _pointer = gameObject.AddComponent<DemoPointer>();
            Extras.AllowInTests = true;
            TestSave.Reset();
            if (_tour)
            {
                yield return Tour();
                Extras.AllowInTests = false;
                yield break;
            }

            yield return Go(GameStateManager.MainMenuScene);
            yield return new WaitForSecondsRealtime(1f);

            yield return Opening();
            yield return Tree("02_tree", "skill_shockwave", "skill_shield");
            yield return Level("03_level2", "level2", true, -1);
            yield return Tree("04_upgrade", "skill_overload", "skill_shockwave", "skill_armor");
            yield return Level("05_level3", "level3", false, 3);
            yield return Level("06_level4", "level4", false, -1);
            yield return Level("07_level5", "level5", false, -1);
            yield return Ending();
            yield return Menus();
            yield return Threat();
            Extras.AllowInTests = false;
        }

        // ---------------- 段落 ----------------

        /// <summary>主選單、開場劇情、關卡選擇與第一關（含教學、故意受傷一次、Boss 與結算）。</summary>
        private IEnumerator Opening()
        {
            HideDevelopmentLabel();
            Roll("01_level1");
            yield return Hold(3.5f);
            yield return Click(Find("開始遊戲"));
            yield return Hold(3.5f);
            foreach (string next in new[] { "下一頁", "下一頁", "下一頁", "出發" })
            {
                yield return Click(Find(next));
                yield return Hold(next == "出發" ? 0f : 3f);
            }

            yield return WaitScene(GameStateManager.LevelSelectScene);
            yield return Enter("level1");
            yield return Battle(true, false, -1);
            yield return Hold(5f);
            Cut();
        }

        private IEnumerator Level(string clip, string id, bool pause, int skillArea)
        {
            Roll(clip);
            Button next = Find("下一關");
            if (next != null) // 還在上一關的結算畫面：直接按「下一關」
            {
                yield return Hold(0.6f);
                yield return Click(next, 0.8f);
                _pointer.Show(false);
                yield return WaitScene("L" + id.Substring(1));
            }
            else
            {
                yield return Hold(1f);
                yield return Enter(id);
            }

            yield return Battle(false, pause, skillArea);
            yield return Hold(4f);
            Cut();
        }

        /// <summary>第五關結算的「觀看結局」：三頁劇情，接著是製作群。</summary>
        private IEnumerator Ending(string clip = "08_ending")
        {
            Button ending = Find("觀看結局");
            if (ending == null)
            {
                Debug.LogWarning("[Film] 不在第五關的結算畫面，跳過結局");
                yield break;
            }

            Roll(clip);
            yield return Hold(0.5f);
            yield return Click(ending);
            yield return WaitScene(GameStateManager.MainMenuScene);
            HideDevelopmentLabel();
            yield return Hold(3.5f);
            foreach (string next in new[] { "下一頁", "下一頁", "結束" })
            {
                yield return Click(Find(next));
                yield return Hold(next == "結束" ? 10f : 3f);
            }

            Cut();
        }

        /// <summary>回到關卡選擇、開技能樹，依序按指定的技能（未解鎖就解鎖，已解鎖就升級）。</summary>
        private IEnumerator Tree(string clip, params string[] ids)
        {
            Roll(clip);
            yield return Click(Find("返回關卡選擇"));
            yield return WaitScene(GameStateManager.LevelSelectScene);
            yield return Hold(1f);
            yield return Click(Find("技能樹"));
            yield return Hold(1.2f);
            foreach (string id in ids)
            {
                foreach (SkillNodeView view in FindObjectsByType<SkillNodeView>(FindObjectsSortMode.None))
                {
                    if (view.Node != null && view.Node.id == id && view.UnlockButton.interactable)
                    {
                        Debug.Log("[Film] 按下技能「" + view.Node.displayName + "」");
                        yield return Click(view.UnlockButton);
                        yield return Hold(1.2f);
                        break;
                    }
                }
            }

            yield return Hold(0.6f);
            Cut();

            // 其餘買得起的也買，後面的關卡用得到，不必錄下來
            for (int i = 0; i < 20; i++)
            {
                SkillNodeView affordable = null;
                foreach (SkillNodeView view in FindObjectsByType<SkillNodeView>(FindObjectsSortMode.None))
                {
                    affordable = view.UnlockButton != null && view.UnlockButton.interactable ? view : affordable;
                }

                if (affordable == null)
                {
                    break;
                }

                affordable.UnlockButton.onClick.Invoke();
                yield return null;
            }

            FindAnyObjectByType<SkillTreeUI>().Close();
            yield return Hold(0.5f);
        }

        /// <summary>資料庫（怪物、成就）與設定。</summary>
        private IEnumerator Menus()
        {
            yield return Go(GameStateManager.MainMenuScene);
            HideDevelopmentLabel();
            Roll("09_menus");
            yield return Hold(1.5f);
            yield return Click(Find("怪物圖鑑"));
            yield return Hold(2f);
            var database = FindAnyObjectByType<DatabaseUI>();
            Button[] cells = Get<Button[]>(database, "cells");
            foreach (int index in new[] { 4, 9, 13 })
            {
                if (cells != null && index < cells.Length)
                {
                    yield return Click(cells[index]);
                    yield return Hold(1.6f);
                }
            }

            yield return Click(Get<Button[]>(database, "tabs")[1]);
            yield return Hold(3f);
            yield return Click(Find("返回"));
            yield return Hold(0.6f);
            yield return Click(Find("設定"));
            yield return Hold(1f);
            var settings = FindAnyObjectByType<SettingsUI>();
            yield return Drag(Get<Slider>(settings, "musicSlider"), 0.5f);
            yield return Drag(Get<Slider>(settings, "musicSlider"), 0.9f);
            yield return Hold(1f);
            yield return Click(Find("返回"));
            yield return Hold(1f);
            Cut();
        }

        /// <summary>重玩：在關卡選擇把第一關調到威脅等級 1，進場打一小段。</summary>
        private IEnumerator Threat()
        {
            yield return Go(GameStateManager.LevelSelectScene);
            Roll("10_threat");
            yield return Hold(1f);
            foreach (LevelCardView view in FindObjectsByType<LevelCardView>(FindObjectsSortMode.None))
            {
                if (view.Level != null && view.Level.levelId == "level1")
                {
                    yield return Hover(view.Button);
                }
            }

            yield return Hold(1f);
            yield return Click(Get<Button>(FindAnyObjectByType<ThreatPicker>(), "_more"));
            yield return Hold(2f);
            yield return Click(Find("進入關卡"));
            _pointer.Show(false);
            yield return WaitScene("Level1");
            var pilot = new GameObject("AutoPilot").AddComponent<AutoPilot>();
            pilot.AimSeconds = 0.05f;
            yield return Hold(15f);
            Destroy(pilot.gameObject);
            Cut();
            ThreatLevel.Select(0);
        }

        // ---------------- 戰鬥 ----------------

        private IEnumerator Enter(string id)
        {
            yield return Hold(1.2f);
            foreach (LevelCardView view in FindObjectsByType<LevelCardView>(FindObjectsSortMode.None))
            {
                if (view.Level != null && view.Level.levelId == id)
                {
                    string scene = view.Level.sceneName;
                    yield return Click(view.Button, 1.2f);
                    _pointer.Show(false);
                    yield return WaitScene(scene);
                    yield break;
                }
            }
        }

        /// <param name="takeHit">第一關的第 1 區：照教學閃避一次，再故意站著受傷一次。</param>
        /// <param name="pause">第一區打到一半按暫停，調整音量後繼續。</param>
        /// <param name="skillArea">在第幾區依序施放 Q、E、R；-1 是由 AutoPilot 自己決定。</param>
        private IEnumerator Battle(bool takeHit, bool pause, int skillArea)
        {
            LevelRecorder.Attach();
            var pilot = new GameObject("AutoPilot").AddComponent<AutoPilot>();
            pilot.AimSeconds = 0.05f;
            LevelManager level = LevelManager.Instance;
            PerkPicker.Instance.AutoPick = false;
            int area = -1;
            float areaTime = 0f;
            int cast = 0;
            bool dodge = takeHit;
            while (level.LastResult == null || GameStateManager.Instance.State == GameState.Gameplay)
            {
                if (PerkPicker.Instance.IsOpen)
                {
                    yield return PickPerk();
                }

                Sector active = null;
                foreach (Sector sector in level.Sectors)
                {
                    active = sector.State == Sector.Phase.Running ? sector : active;
                }

                areaTime = active != null && active.Index == area ? areaTime + Time.deltaTime : 0f;
                area = active != null ? active.Index : area;
                bool fighting = active != null && active.Type != SectorType.Boss;
                pilot.AutoSkills = skillArea < 0 || area + 1 != skillArea;

                if (dodge && fighting && areaTime > 1.5f)
                {
                    dodge = false;
                    pilot.Dodge(); // 教學第 3 步
                }

                if (takeHit && fighting && areaTime > 3.2f)
                {
                    takeHit = false;
                    yield return StandStill(pilot);
                }

                if (pause && fighting && areaTime > 5f)
                {
                    pause = false;
                    yield return PauseMenuDemo();
                }

                if (!pilot.AutoSkills && fighting && cast < 3 && areaTime > 3f + cast * 3.5f && (cast != 0 || Near(3.2f) != null || areaTime > 8f))
                {
                    Debug.Log("[Film] 施放技能 " + "QER"[cast]);
                    pilot.Cast(cast++);
                }

                yield return null;
            }

            Destroy(pilot.gameObject);
            if (!level.LastResult.Victory)
            {
                Debug.LogWarning("[Film] 沒有通關，重來一次");
                yield return Hold(1f);
                FindAnyObjectByType<ResultUI>().Retry();
                yield return WaitScene(level.Level.sceneName);
                yield return Battle(false, false, skillArea);
            }
        }

        /// <summary>三選一強化：停一下讓觀眾看清楚，再點第一個攻擊類；沒有就點中間。</summary>
        private IEnumerator PickPerk()
        {
            PerkPicker picker = PerkPicker.Instance;
            int choice = Mathf.Min(1, picker.Offered.Count - 1);
            for (int i = picker.Offered.Count - 1; i >= 0; i--)
            {
                choice = picker.Offered[i].Kind == PerkKind.Attack ? i : choice;
            }

            yield return Hold(1.6f);
            yield return Click(picker.transform.Find("PerkPicker/Card" + choice).GetComponent<Button>(), 0.6f);
            _pointer.Show(false);
        }

        private static EnemyBase Near(float distance)
        {
            Vector2 player = PlayerController.Instance.transform.position;
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (enemy.IsAlive && Vector2.Distance(player, enemy.Position) < distance)
                {
                    return enemy;
                }
            }

            return null;
        }

        /// <summary>放開方向鍵站著，直到受傷一次，展示血條、閃爍與畫面震動。</summary>
        private IEnumerator StandStill(AutoPilot pilot)
        {
            pilot.enabled = false;
            Script.Release();
            InputHandler.Source = Script;
            PlayerController player = PlayerController.Instance;
            int hp = player.Hp;
            float limit = 7f;
            while (player.Hp == hp && limit > 0f)
            {
                limit -= Time.deltaTime;
                EnemyBase enemy = Near(8f);
                Script.Aim = enemy != null ? enemy.Position : (Vector2?)null;
                yield return null;
            }

            Debug.Log("[Film] 受傷示範：HP " + hp + " → " + player.Hp);
            yield return Hold(0.3f);
            Script.Aim = null;
            pilot.enabled = true;
        }

        private IEnumerator PauseMenuDemo()
        {
            GameStateManager.Instance.Pause();
            Debug.Log("[Film] 暫停選單");
            yield return Hold(1.2f);
            Slider master = Get<Slider>(FindAnyObjectByType<VolumePanel>(), "masterSlider");
            yield return Drag(master, 0.4f);
            yield return Drag(master, 0.8f);
            yield return Hold(0.4f);
            yield return Click(Find("繼續"));
            _pointer.Show(false);
        }

        // ---------------- 游標與按鈕 ----------------

        private static Button Find(string label)
        {
            foreach (Button button in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                var text = button.GetComponentInChildren<TMPro.TMP_Text>();
                string shown = text != null && text.text != null ? text.text.Trim() : string.Empty;
                bool same = shown == label || shown.StartsWith(label + "（"); // 「技能樹（可強化 5）」
                if (button.isActiveAndEnabled && button.interactable && same)
                {
                    return button;
                }
            }

            return null;
        }

        private static PointerEventData Pointer()
        {
            return new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                delta = Vector2.one // 關卡卡片只在滑鼠移動時換預覽
            };
        }

        /// <summary>只移過去，不按。</summary>
        private IEnumerator Hover(Button button)
        {
            yield return _pointer.MoveTo((RectTransform)button.transform, 0.5f, 0.6f);
            ExecuteEvents.Execute(button.gameObject, Pointer(), ExecuteEvents.pointerEnterHandler);
            yield return Hold(0.4f);
            ExecuteEvents.Execute(button.gameObject, Pointer(), ExecuteEvents.pointerExitHandler);
        }

        private IEnumerator Click(Button button, float pause = 0.35f)
        {
            if (button == null)
            {
                Debug.LogWarning("[Film] 找不到按鈕");
                yield break;
            }

            yield return _pointer.MoveTo((RectTransform)button.transform, 0.5f, 0.6f);
            if (button == null)
            {
                yield break;
            }

            PointerEventData data = Pointer();
            GameObject target = button.gameObject;
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerEnterHandler);
            yield return Hold(pause);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
            yield return Hold(0.1f);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerExitHandler);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
            yield return null;
        }

        private IEnumerator Drag(Slider slider, float value)
        {
            if (slider == null)
            {
                Debug.LogWarning("[Film] 找不到滑桿");
                yield break;
            }

            var area = (RectTransform)slider.transform;
            yield return _pointer.MoveTo(area, slider.normalizedValue, 0.4f);
            float from = slider.normalizedValue;
            for (int i = 1; i <= 15; i++)
            {
                slider.normalizedValue = Mathf.Lerp(from, value, i / 15f);
                _pointer.Place(area, slider.normalizedValue);
                yield return null;
            }

            yield return Hold(0.3f);
        }

        // ---------------- 錄影 ----------------

        /// <summary>編輯器的主選單版本號會多顯示「Development」，正式版沒有，影片要和正式版一樣。</summary>
        private static void HideDevelopmentLabel()
        {
            foreach (var text in FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
            {
                if (text.text != null && text.text.EndsWith("Development"))
                {
                    text.text = _tour ? "v1.1.0" : text.text.Replace("Development", string.Empty).Trim();
                }
            }
        }

        private void Roll(string clip)
        {
            _clip = clip;
            _marks.Length = 0;
            _film = _only == null || Array.IndexOf(_only, clip) >= 0 ? VideoCapture.Begin(Folder + "/" + clip + ".mp4") : null;
        }

        private void Cut()
        {
            _pointer.Show(false);
            if (_film == null)
            {
                return;
            }

            _film.Finish();
            _film = null;
            File.WriteAllText(Folder + "/" + _clip + ".txt", _marks.ToString());
        }

        /// <summary>以影片時間等待（一次 Update 是一格）。</summary>
        private static IEnumerator Hold(float seconds)
        {
            for (int left = Mathf.RoundToInt(seconds * VideoCapture.Fps); left > 0; left--)
            {
                yield return null;
            }
        }
    }

    /// <summary>錄影用的游標：畫面擷取不包含系統游標，所以自己畫一個。</summary>
    internal sealed class DemoPointer : MonoBehaviour
    {
        private RectTransform _arrow;
        private Vector2 _position;

        private void Awake()
        {
            var host = new GameObject("DemoPointer");
            host.transform.SetParent(transform, false);
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var image = new GameObject("Arrow").AddComponent<Image>();
            image.transform.SetParent(host.transform, false);
            image.sprite = Draw();
            image.raycastTarget = false;
            image.SetNativeSize();
            _arrow = image.rectTransform;
            _arrow.anchorMin = _arrow.anchorMax = Vector2.zero;
            _arrow.pivot = new Vector2(0f, 1f);
            _position = new Vector2(Screen.width * 0.62f, Screen.height * 0.35f);
            Show(false);
        }

        public void Show(bool visible)
        {
            _arrow.gameObject.SetActive(visible);
        }

        public void Place(RectTransform target, float along)
        {
            _position = Point(target, along);
            _arrow.anchoredPosition = _position;
        }

        /// <param name="along">停在目標寬度的哪個位置（0 是左緣、1 是右緣）。</param>
        public IEnumerator MoveTo(RectTransform target, float along, float seconds)
        {
            Show(true);
            Vector2 from = _position;
            int frames = Mathf.Max(1, Mathf.RoundToInt(seconds * VideoCapture.Fps));
            for (int i = 1; i <= frames && target != null; i++)
            {
                _position = Vector2.Lerp(from, Point(target, along), Mathf.SmoothStep(0f, 1f, i / (float)frames));
                _arrow.anchoredPosition = _position;
                yield return null;
            }
        }

        private static Vector2 Point(RectTransform target, float along)
        {
            Canvas canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            Camera view = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Rect rect = target.rect;
            var local = new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, along), rect.center.y, 0f);
            return RectTransformUtility.WorldToScreenPoint(view, target.TransformPoint(local));
        }

        private static Sprite Draw()
        {
            const int width = 34;
            const int height = 50;
            Vector2[] shape =
            {
                new Vector2(2f, 2f), new Vector2(2f, 38f), new Vector2(10.5f, 30.5f), new Vector2(17f, 45f),
                new Vector2(22.5f, 42.5f), new Vector2(16f, 28.5f), new Vector2(28f, 28f)
            };
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var point = new Vector2(x + 0.5f, y + 0.5f);
                    float edge = float.MaxValue;
                    bool inside = false;
                    for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
                    {
                        Vector2 a = shape[i];
                        Vector2 b = shape[j];
                        float t = Mathf.Clamp01(Vector2.Dot(point - a, b - a) / (b - a).sqrMagnitude);
                        edge = Mathf.Min(edge, Vector2.Distance(point, a + (b - a) * t));
                        inside ^= a.y > point.y != b.y > point.y && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x;
                    }

                    float outline = inside ? 1f : Mathf.Clamp01(2.2f - edge);
                    float fill = inside ? Mathf.Clamp01(edge) : 0f;
                    texture.SetPixel(x, height - 1 - y, new Color(fill, fill, fill, outline));
                }
            }

            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0f, 1f), 100f);
        }
    }
}
#endif
