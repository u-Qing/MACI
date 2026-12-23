using System;
using System.Collections;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// F1 效能監看（T25、SDD §3.17、TC-PERF-01–03、TC-STB-01），掛在 _Systems，只在 Editor 與 Development Build 有效。
    /// 按一次開始、再按一次停止，結果加在 persistentDataPath/perf_log.csv 的最後一行。
    /// - 只統計 Gameplay 狀態的幀；暫停、選單、載入畫面不算。
    /// - 輸入延遲：從偵測到左鍵按下的那一幀開始，到該幀 WaitForEndOfFrame，再加一幀的顯示時間。
    /// - 例外數：量測期間的未處理例外，包含暫停與選單。
    /// - 記憶體、GC 配置、Draw Call：讀 Unity Profiler 的計數器。左下角的除錯文字每幀會配置字串，量 GC 時要先關掉（自動遊玩加 clean）。
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public class PerfMonitor : MonoBehaviour
    {
        public const string FileName = "perf_log.csv";
        public const string OldFileName = "perf_log_old.csv";

        private readonly WaitForEndOfFrame _endOfFrame = new WaitForEndOfFrame();
        private PerfStats _stats;
        private ProfilerRecorder _memory;
        private ProfilerRecorder _gc;
        private ProfilerRecorder _draws;
        private bool _skipFrame;
        private bool _wasHeld;
        private float _nextRefresh;
        private string _label = string.Empty;

        public bool Running
        {
            get { return _stats != null; }
        }

        public static string LogPath
        {
            get { return Path.Combine(Application.persistentDataPath, FileName); }
        }

        private void Update()
        {
            if (!DebugTools.Enabled)
            {
                return;
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F1))
            {
                if (Running)
                {
                    StopAndWrite();
                }
                else
                {
                    Begin();
                }

                return;
            }
#endif

            if (!Running)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (!Measuring())
            {
                _skipFrame = true; // 剛回到遊戲的第一幀含載入或暫停的時間，不列入
            }
            else if (_skipFrame)
            {
                _skipFrame = false;
            }
            else
            {
                _stats.AddFrame(dt);
                _stats.AddRender(_gc.Valid ? _gc.LastValue : 0L, _draws.Valid ? _draws.LastValue : 0L);
                if (FirePressed())
                {
                    StartCoroutine(MeasureLatency(Time.realtimeSinceStartup, dt));
                }
            }

            if (Time.unscaledTime >= _nextRefresh)
            {
                Refresh();
            }
        }

        /// <summary>這一幀開始按下射擊；自動測試時改看測試工具的輸入。</summary>
        private bool FirePressed()
        {
            if (InputHandler.Source != null)
            {
                bool held = InputHandler.Source.FireHeld;
                bool pressed = held && !_wasHeld;
                _wasHeld = held;
                return pressed;
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        private static bool Measuring()
        {
            GameStateManager states = GameStateManager.Instance;
            SceneLoader loader = SceneLoader.Instance;
            return states != null && states.State == GameState.Gameplay && (loader == null || !loader.IsLoading);
        }

        private IEnumerator MeasureLatency(float frameStart, float displaySeconds)
        {
            PerfStats stats = _stats;
            yield return _endOfFrame;
            if (stats != null)
            {
                stats.AddLatency((Time.realtimeSinceStartup - frameStart + displaySeconds) * 1000f);
            }
        }

        public void Begin()
        {
            if (Running)
            {
                return;
            }

            _stats = new PerfStats();
            _skipFrame = true;
            _nextRefresh = 0f;
            _memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            Application.logMessageReceived += HandleLog;
            Report("F1：開始效能監看（只統計戰鬥中的幀），再按一次停止並寫入 " + FileName);
        }

        public void StopAndWrite()
        {
            if (!Running)
            {
                return;
            }

            PerfStats stats = _stats;
            SampleMemory();
            _stats = null;
            Application.logMessageReceived -= HandleLog;
            StopRecorders();

            if (stats.Frames == 0)
            {
                Report("F1：沒有量到戰鬥中的幀，未寫入。請進入關卡後再量測");
                return;
            }

            string row = stats.ToCsvRow(
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                Application.version,
                Application.isEditor ? "Editor" : "Build",
                SceneManager.GetActiveScene().name,
                Screen.width + "x" + Screen.height,
                Application.targetFrameRate < 0 ? "default" : Application.targetFrameRate.ToString());
            try
            {
                KeepOldFormat();
                bool isNew = !File.Exists(LogPath);
                using (var writer = new StreamWriter(LogPath, true, new UTF8Encoding(isNew)))
                {
                    if (isNew)
                    {
                        writer.WriteLine(PerfStats.CsvHeader);
                    }

                    writer.WriteLine(row);
                }

                Report(string.Format("F1：平均 {0:F1} FPS、最低 {1:F1}、低於 30 FPS {2:F2}%、延遲平均 {3:F1} ms／最大 {4:F1} ms、記憶體峰值 {5:F0} MB、例外 {6}、" +
                                     "GC 配置平均 {7:F2} KB／幀（最大 {8:F0} KB）、Draw Call 平均 {9:F0}（最大 {10}），量測 {11:F0} 秒。已寫入 {12}",
                    stats.AverageFps, stats.MinFps, stats.SlowPercent, stats.AverageLatencyMs, stats.MaxLatencyMs,
                    stats.PeakMemoryBytes / 1048576d, stats.Exceptions, stats.AverageGcKb, stats.MaxGcBytes / 1024d,
                    stats.AverageDrawCalls, stats.MaxDrawCalls, stats.Seconds, LogPath));
            }
            catch (Exception exception)
            {
                // 檔案可能正被 Excel 開著：把結果印出來，不要遺失
                Debug.LogWarning("[Perf] 無法寫入 " + LogPath + "：" + exception.Message + "\n" + PerfStats.CsvHeader + "\n" + row);
            }
        }

        /// <summary>舊版的欄位較少，改名留著，新的紀錄從新檔案開始。</summary>
        private static void KeepOldFormat()
        {
            if (!File.Exists(LogPath))
            {
                return;
            }

            string header;
            using (var reader = new StreamReader(LogPath, Encoding.UTF8))
            {
                header = reader.ReadLine();
            }

            if (header != PerfStats.CsvHeader)
            {
                string old = Path.Combine(Application.persistentDataPath, OldFileName);
                File.Delete(old);
                File.Move(LogPath, old);
            }
        }

        private void StopRecorders()
        {
            _memory.Dispose();
            _gc.Dispose();
            _draws.Dispose();
        }

        private void HandleLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Exception && _stats != null)
            {
                _stats.AddException();
            }
        }

        private void SampleMemory()
        {
            if (_memory.Valid)
            {
                _stats.AddMemory(_memory.LastValue);
            }
        }

        /// <summary>每半秒更新一次文字，避免每幀產生字串。</summary>
        private void Refresh()
        {
            _nextRefresh = Time.unscaledTime + 0.5f;
            SampleMemory();
            _label = string.Format("[Perf] REC {0:F0}s  avg {1:F1}  min {2:F1}  <30: {3:F2}%  input {4:F1}/{5:F1} ms  mem {6:F0} MB  exc {7}",
                _stats.Seconds, _stats.AverageFps, _stats.MinFps, _stats.SlowPercent, _stats.AverageLatencyMs, _stats.MaxLatencyMs,
                _stats.PeakMemoryBytes / 1048576d, _stats.Exceptions);
        }

        private static void Report(string message)
        {
            if (DebugTools.Instance != null)
            {
                DebugTools.Instance.Show(message);
            }
            else
            {
                Debug.Log("[Perf] " + message);
            }
        }

        private void OnApplicationQuit()
        {
            StopAndWrite();
        }

        private void OnDestroy()
        {
            if (!Running)
            {
                return;
            }

            _stats = null;
            Application.logMessageReceived -= HandleLog;
            StopRecorders();
        }

        private void OnGUI()
        {
            if (Running)
            {
                GUI.Label(new Rect(10f, Screen.height - 96f, Screen.width - 20f, 22f), _label);
            }
        }
    }
}
