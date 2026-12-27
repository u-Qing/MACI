#if UNITY_EDITOR || CYBER_AUTOTEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 自動完整遊玩（只在編輯器與測試版）：主選單 → 關卡選擇 → 關卡 → 結算 → 返回關卡選擇，
    /// 全部透過畫面上的按鈕事件切換，戰鬥交給 AutoPilot，使用獨立的測試存檔（TestSave）。
    /// 計畫以空白分隔：fresh（全新存檔）、levelN（打到通關）、levelN:body（只打 Boss 身體）、buy（到技能樹買得起的都買）、
    /// tries:N（每關最多嘗試次數）、soak:秒 或 soak:秒:level4,level5（連續遊玩，TC-STB-01、TC-PERF-01）、
    /// probe:P1、P2、P3、Enm、Collision、Run、Hero、Polish、Kit、Fx、Mix、Man（執行量測工具）、perf（開始／停止 F1 效能監看）、uncap（關閉垂直同步，不限幀率）、back（把測試版的視窗放到最後面）、
    /// extras（之後的關卡也啟用精準閃避、三選一強化與威脅等級，預設關閉）、threat:N（之後的關卡使用這個威脅等級，不受解鎖限制）、hero:agent|phantom|breaker|hunter（之後使用這名角色）、
    /// clean（隱藏左下角的除錯文字，錄影與截圖用）、film 或 film:段落,段落（錄製展示影片，只在編輯器）、quit（結束程式，測試版用）。
    /// 測試版以命令列參數 -autotest "計畫" 啟動。
    /// </summary>
    public class AutoPlay : MonoBehaviour
    {
        private const float AttemptLimit = 900f;

        private string[] _plan;
        private int _tries = 6;
        private int _exceptions;
        private bool _lastVictory;
        private readonly StringBuilder _summary = new StringBuilder();

        public static AutoPlay Current { get; private set; }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/自動遊玩五關（全新測試存檔，Play 中執行）")]
        private static void PlayAllLevels()
        {
            if (!Application.isPlaying || SaveSystem.Instance == null)
            {
                Debug.LogWarning("[Auto] 請先按 Play");
                return;
            }

            Begin("fresh level1 buy level2 buy level3 buy level4 buy level5");
        }
#endif

        public static void Begin(string plan)
        {
            if (Current != null)
            {
                Destroy(Current.gameObject);
            }

            var go = new GameObject("AutoPlay");
            DontDestroyOnLoad(go);
            Current = go.AddComponent<AutoPlay>();
            Current._plan = plan.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Current.StartCoroutine(Current.Run());
        }

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartFromCommandLine()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-autotest");
            if (index >= 0 && index + 1 < arguments.Length)
            {
                Application.runInBackground = true;
                AudioListener.volume = 0f;
                typeof(GameStateManager).GetField("pauseOnFocusLost", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(GameStateManager.Instance, false);
                Begin(arguments[index + 1]);
            }
        }
#endif

        private void OnEnable()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private void HandleLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Assert)
            {
                _exceptions++;
            }
        }

        private void OnDestroy()
        {
            Extras.AllowInTests = false;
            HeroKits.AllowInTests = false;
            ThreatLevel.TestLevel = -1;
            HeroRoster.TestHero = null;
            if (Current == this)
            {
                Current = null;
            }
        }

        private IEnumerator Run()
        {
            bool fresh = Array.IndexOf(_plan, "fresh") >= 0;
            TestSave.Use(fresh);
            Debug.Log("[Auto] 開始：" + string.Join(" ", _plan) + "，測試存檔 " + SaveSystem.Instance.SavePath);
            yield return Go(GameStateManager.MainMenuScene);
            yield return new WaitForSecondsRealtime(1f);
            bool back = Array.IndexOf(_plan, "back") >= 0;
            if (back)
            {
                SendToBack();
            }

            if (Array.IndexOf(_plan, "clean") >= 0 && DebugTools.Instance != null)
            {
                DebugTools.Instance.enabled = false;
            }

            yield return StartGame();

            foreach (string step in _plan)
            {
                string[] parts = step.Split(':');
                if (parts[0] == "tries")
                {
                    _tries = int.Parse(parts[1]);
                }
                else if (parts[0] == "buy")
                {
                    yield return Buy();
                }
                else if (parts[0] == "soak")
                {
                    yield return Soak(float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture),
                        parts.Length > 2 ? parts[2].Split(',') : null);
                }
                else if (parts[0] == "probe")
                {
                    yield return Probe(parts[1]);
                }
#if UNITY_EDITOR
                else if (parts[0] == "film")
                {
                    DemoFilm.Run(parts.Length > 1 ? parts[1].Split(',') : null);
                    yield return WaitProbe();
                }
#endif
                else if (parts[0] == "extras")
                {
                    Extras.AllowInTests = true;
                }
                else if (parts[0] == "kits")
                {
                    HeroKits.AllowInTests = true; // 角色專屬戰鬥（FR-12）
                    SkillSystem.Instance.Reload();
                }
                else if (parts[0] == "threat")
                {
                    ThreatLevel.TestLevel = int.Parse(parts[1]);
                }
                else if (parts[0] == "hero")
                {
                    HeroRoster.TestHero = HeroRoster.Find(parts[1]);
                    Note("角色 " + HeroRoster.TestHero.Name);
                }
                else if (parts[0] == "perf")
                {
                    TogglePerf();
                }
                else if (parts[0] == "uncap")
                {
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                }
                else if (parts[0].StartsWith("level"))
                {
                    yield return Play(parts[0], parts.Length > 1 && parts[1] == "body", _tries);
                    if (!_lastVictory)
                    {
                        Note(parts[0] + " 沒有通關，停止");
                        break;
                    }
                }

                if (back)
                {
                    SendToBack(); // 量測工具切換全螢幕後，視窗會回到最前面
                }
            }

            Debug.Log("[Auto] 完成：例外 " + _exceptions + " 次" + _summary);
            TestSave.Restore();
            if (Array.IndexOf(_plan, "quit") >= 0)
            {
                Application.Quit();
            }

            Destroy(gameObject);
        }

        /// <summary>執行量測工具並等它結束；工具結束時會換回玩家的存檔，所以要再切到測試存檔。</summary>
        private static IEnumerator Probe(string id)
        {
            string[] parts = id.Split('-'); // probe:Man-Chips-Affix：只跑指定的段落
            switch (parts[0])
            {
                case "P1":
                    CoreProbe.Run();
                    break;
                case "P2":
                    yield return Go(GameStateManager.MainMenuScene);
                    P2Probe.Run();
                    break;
                case "P3":
                    FeelProbe.Run();
                    break;
                case "Enm":
                    yield return Go("Sandbox");
                    MonsterProbe.Run();
                    break;
                case "Collision":
                    yield return Go("Level1");
                    CollisionProbe.Run();
                    break;
                case "Run":
                    RunProbe.Run();
                    break;
                case "Hero":
                    HeroRouteProbe.Run();
                    break;
                case "Polish":
                    PolishProbe.Run();
                    break;
                case "Kit":
                    KitProbe.Run();
                    break;
                case "Fx":
                    FxProbe.Run();
                    break;
                case "Map":
                    MapProbe.Run();
                    break;
                case "Mix":
                    AmbienceProbe.Run();
                    break;
                case "Man":
                    if (parts.Length > 1)
                    {
                        ManualProbe.RunOnly(parts);
                    }
                    else
                    {
                        ManualProbe.Run();
                    }

                    break;
                default:
                    Debug.LogWarning("[Auto] 沒有這個量測工具：" + id);
                    break;
            }

            yield return WaitProbe();
            TestSave.Use(false);
            yield return Go(GameStateManager.LevelSelectScene);
        }

        private static IEnumerator WaitProbe()
        {
            yield return null;
            while (FindAnyObjectByType<ProbeBase>() != null || FindAnyObjectByType<MonsterProbe>() != null ||
                   FindAnyObjectByType<CollisionProbe>() != null)
            {
                yield return null;
            }
        }

        private static void TogglePerf()
        {
            PerfMonitor monitor = Bootstrap.Systems.GetComponent<PerfMonitor>();
            if (monitor.Running)
            {
                monitor.StopAndWrite();
            }
            else
            {
                monitor.Begin();
            }
        }

        /// <summary>把測試版的視窗放到最後面，焦點還給原本的視窗，不干擾正在使用電腦的人。</summary>
        private static void SendToBack()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            const uint next = 2;                                  // GW_HWNDNEXT
            const uint keepPlaceAndFocus = 0x0001 | 0x0002 | 0x0010; // SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE
            IntPtr window = GetActiveWindow();
            if (window == IntPtr.Zero)
            {
                return; // 本來就不在前景
            }

            IntPtr previous = GetWindow(window, next);
            while (previous != IntPtr.Zero && !IsWindowVisible(previous))
            {
                previous = GetWindow(previous, next);
            }

            SetWindowPos(window, new IntPtr(1), 0, 0, 0, 0, keepPlaceAndFocus); // HWND_BOTTOM
            if (previous != IntPtr.Zero)
            {
                SetForegroundWindow(previous);
            }
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr window, uint command);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);
#endif

        private void Note(string text)
        {
            _summary.Append("；").Append(text);
            Debug.Log("[Auto] " + text);
        }

        // ---------------- 流程 ----------------

        private static IEnumerator Go(string scene)
        {
            while (SceneLoader.Instance.IsLoading)
            {
                yield return null;
            }

            SceneLoader.Load(scene);
            yield return WaitScene(scene);
        }

        private static IEnumerator WaitScene(string scene)
        {
            yield return null;
            while (SceneLoader.Instance.IsLoading || SceneManager.GetActiveScene().name != scene)
            {
                yield return null;
            }

            yield return null;
        }

        /// <summary>主選單的「開始遊戲」；第一次開始有劇情時按略過。</summary>
        private static IEnumerator StartGame()
        {
            FindAnyObjectByType<MainMenuUI>().StartGame();
            float wait = 0f;
            while (SceneManager.GetActiveScene().name != GameStateManager.LevelSelectScene || SceneLoader.Instance.IsLoading)
            {
                wait += Time.unscaledDeltaTime;
                if (wait > 1.5f)
                {
                    wait = 0f;
                    Press("略過");
                }

                yield return null;
            }

            yield return null;
        }

        /// <summary>按下畫面上顯示這段文字的按鈕。</summary>
        public static bool Press(string label)
        {
            foreach (Button button in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                var text = button.GetComponentInChildren<TMPro.TMP_Text>();
                if (button.isActiveAndEnabled && button.interactable && text != null && text.text.Contains(label))
                {
                    button.onClick.Invoke();
                    return true;
                }
            }

            return false;
        }

        private IEnumerator Play(string levelId, bool bodyOnly, int tries)
        {
            _lastVictory = false;
            if (SceneManager.GetActiveScene().name != GameStateManager.LevelSelectScene)
            {
                yield return Go(GameStateManager.LevelSelectScene);
            }

            yield return new WaitForSecondsRealtime(0.5f);
            LevelCardView card = null;
            foreach (LevelCardView view in FindObjectsByType<LevelCardView>(FindObjectsSortMode.None))
            {
                if (view.Level != null && view.Level.levelId == levelId)
                {
                    card = view;
                }
            }

            if (card == null || !card.Unlocked)
            {
                Note(levelId + (card == null ? " 不在關卡選擇" : " 還沒解鎖"));
                yield break;
            }

            string scene = card.Level.sceneName;
            card.Button.onClick.Invoke();
            yield return WaitScene(scene);

            for (int attempt = 1; attempt <= tries; attempt++)
            {
                yield return Fight(levelId, bodyOnly, attempt);
                if (_lastVictory)
                {
                    break;
                }

                if (attempt < tries)
                {
                    FindAnyObjectByType<ResultUI>().Retry();
                    yield return WaitScene(scene);
                }
            }

            FindAnyObjectByType<ResultUI>().BackToLevelSelect();
            yield return WaitScene(GameStateManager.LevelSelectScene);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        private IEnumerator Fight(string levelId, bool bodyOnly, int attempt)
        {
            LevelRecorder.Attach();
            var pilot = new GameObject("AutoPilot").AddComponent<AutoPilot>();
            pilot.PartsFirst = !bodyOnly;
            float played = 0f;
            LevelManager level = LevelManager.Instance;
            while (level.LastResult == null || GameStateManager.Instance.State == GameState.Gameplay)
            {
                if (GameStateManager.Instance.State == GameState.Pause)
                {
                    GameStateManager.Instance.Resume();
                }

                played += Time.deltaTime;
                if (played > AttemptLimit)
                {
                    Note(levelId + " 第 " + attempt + " 次超過 " + AttemptLimit + " 秒，視為卡關");
                    PlayerController.Instance.TakeDamage(99999);
                    played = float.MinValue;
                }

                yield return null;
            }

            Destroy(pilot.gameObject);
            LevelResult result = level.LastResult;
            _lastVictory = result.Victory;
            Note(levelId + (bodyOnly ? "（只打身體）" : string.Empty) + " 第 " + attempt + " 次：" +
                 (result.Victory ? "通關 " + result.Rank : "失敗") + "，" + LevelResult.FormatTime(result.Seconds) +
                 "，傷害比 " + result.DamageRatio.ToString("P0") + "，部位 " + result.PartsBroken + "/" + result.TotalParts +
                 (result.Victory ? string.Empty : "，擊倒者 " + (result.KilledBy.Id ?? "不明") + "（" + result.KilledBy.Way + "）") + ExtrasNote(result));
            yield return new WaitForSecondsRealtime(2f);
        }

        /// <summary>這一場的威脅等級、精準閃避次數與拿到的強化；沒有啟用時為空字串。</summary>
        private static string ExtrasNote(LevelResult result)
        {
            if (!Extras.AllowInTests)
            {
                return string.Empty;
            }

            var names = new List<string>();
            foreach (Perk perk in PerkPicker.Instance.Taken)
            {
                names.Add(perk.Name);
            }

            return "，威脅 " + result.Threat + "，精準閃避 " + PerfectDodge.Instance.Count + " 次，強化 " + string.Join("、", names.ToArray()) +
                   (result.Tally != null ? "，" + result.Tally.Describe() : string.Empty);
        }

        /// <summary>技能樹：按鈕可以按的都按，直到買不起。</summary>
        private static IEnumerator Buy()
        {
            if (HeroKits.Active)
            {
                BuyHeroSkills();
                yield break;
            }

            if (SceneManager.GetActiveScene().name != GameStateManager.LevelSelectScene)
            {
                yield return Go(GameStateManager.LevelSelectScene);
            }

            FindAnyObjectByType<LevelSelectUI>().OpenSkillTree();
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0; i < 40; i++)
            {
                SkillNodeView next = null;
                foreach (SkillNodeView view in FindObjectsByType<SkillNodeView>(FindObjectsSortMode.None))
                {
                    Button button = view.UnlockButton;
                    if (button != null && button.isActiveAndEnabled && button.interactable &&
                        (next == null || view.Node.cost < next.Node.cost))
                    {
                        next = view;
                    }
                }

                if (next == null)
                {
                    break;
                }

                next.UnlockButton.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.15f);
            }

            FindAnyObjectByType<SkillTreeUI>().Close();
            Debug.Log("[Auto] 技能樹：剩餘核心 " + ResourceSystem.Instance.EnergyCores);
            yield return null;
        }

        /// <summary>角色技能樹：目前角色的技能由便宜到貴，買到買不起為止。</summary>
        private static void BuyHeroSkills()
        {
            SkillSystem skills = SkillSystem.Instance;
            bool bought = true;
            while (bought)
            {
                bought = false;
                SkillNodeData best = null;
                foreach (SkillNodeData node in skills.Nodes)
                {
                    if (skills.CheckUnlock(node.id) == UnlockCheck.Ok && (best == null || node.cost < best.cost))
                    {
                        best = node;
                    }
                }

                if (best != null)
                {
                    bought = skills.TryUnlock(best.id);
                }
            }

            Debug.Log("[Auto] 角色技能樹：" + HeroKits.Hero.Name + " " + HeroSkills.CountUnlocked(SaveSystem.Instance.Data, HeroKits.Hero) +
                      " 個技能，剩餘核心 " + ResourceSystem.Instance.EnergyCores);
        }

        private IEnumerator Soak(float seconds, string[] only)
        {
            float start = Time.realtimeSinceStartup;
            var unlocked = new List<string>();
            int index = 0;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                if (SceneManager.GetActiveScene().name != GameStateManager.LevelSelectScene)
                {
                    yield return Go(GameStateManager.LevelSelectScene);
                }

                yield return new WaitForSecondsRealtime(0.5f);
                unlocked.Clear();
                foreach (LevelCardView view in FindObjectsByType<LevelCardView>(FindObjectsSortMode.None))
                {
                    if (view.Unlocked && (only == null || Array.IndexOf(only, view.Level.levelId) >= 0))
                    {
                        unlocked.Add(view.Level.levelId);
                    }
                }

                unlocked.Sort();
                yield return Play(unlocked[index++ % unlocked.Count], false, 1);
                yield return Buy();
            }

            Note(string.Format("連續遊玩 {0:F0} 分鐘，例外 {1} 次", (Time.realtimeSinceStartup - start) / 60f, _exceptions));
        }
    }
}
#endif
