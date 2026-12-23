using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Assembly = System.Reflection.Assembly;

namespace CyberInvasion.AgentTools
{
    /// <summary>
    /// 背景測試工具（只在本機使用，不提交到 repo，全部測完後刪除）。
    /// 讀 Logs/agent/command.txt，只能執行下面這份固定清單，結果寫到 Logs/agent/。
    ///   unzip 檔名｜refresh｜resolve｜open 場景名｜play｜stop｜menu CyberInvasion/…｜auto 計畫｜tests｜res 寬 高｜shot 名稱｜
    ///   zip 目標.zip 來源…（把專案資料夾或建置打包到 Logs/agent/out 或 Builds）｜
    ///   run 秒 Builds/…exe 參數（只能執行 Builds 裡的建置，逾時結束自己啟動的程式）｜wait 秒｜until 秒 文字｜cleanup（刪除這個工具自己）
    /// </summary>
    [InitializeOnLoad]
    public static class TestAgent
    {
        private const string Folder = "Logs/agent";
        private const string CommandPath = Folder + "/command.txt";
        private const string StatusPath = Folder + "/status.txt";
        private const string AlivePath = Folder + "/alive.txt";
        private const string DoneKey = "TestAgent.Done";
        private const string BatchKey = "TestAgent.Batch";
        private const string LineKey = "TestAgent.Line";
        private const string WaitKey = "TestAgent.WaitUntil";
        private const string QuietKey = "CyberInvasion.Quiet";

        private static readonly object LogLock = new object();
        private static readonly StringBuilder Recent = new StringBuilder();
        private static readonly StringBuilder Pending = new StringBuilder();
        private static double _nextPoll;
        private static double _nextAlive;
        private static string _untilText;
        private static double _untilDeadline;
        private static string _waitState = string.Empty;
        private static System.Diagnostics.Process _process;
        private static double _processDeadline;
        private static System.Diagnostics.Process _side;
        private static double _sideDeadline;

        static TestAgent()
        {
            Directory.CreateDirectory(Folder);
            EditorApplication.update += Tick;
            Application.logMessageReceivedThreaded += OnLog;
            CompilationPipeline.assemblyCompilationFinished += OnCompiled;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        private static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < _nextPoll)
            {
                return;
            }

            if (_side != null && (_side.HasExited || now > _sideDeadline))
            {
                Status("  並行的建置結束：" + (_side.HasExited ? "代碼 " + _side.ExitCode : "逾時，已關閉"));
                if (!_side.HasExited)
                {
                    _side.Kill();
                }

                _side = null;
            }

            _nextPoll = now + 0.2;
            Flush();
            if (now >= _nextAlive)
            {
                _nextAlive = now + 5;
                TryWrite(AlivePath, DateTime.Now.ToString("HH:mm:ss") + " playing=" + EditorApplication.isPlaying +
                    " paused=" + EditorApplication.isPaused + " compiling=" + EditorApplication.isCompiling +
                    " scene=" + SceneManager.GetActiveScene().name + " done=" + SessionState.GetString(DoneKey, "-"));
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            string batch = SessionState.GetString(BatchKey, string.Empty);
            if (batch.Length == 0)
            {
                Poll();
                return;
            }

            try
            {
                Step(batch, now);
            }
            catch (Exception exception)
            {
                Finish(batch, "錯誤：" + exception);
            }
        }

        private static void Poll()
        {
            if (!File.Exists(CommandPath))
            {
                return;
            }

            string text;
            try
            {
                text = File.ReadAllText(CommandPath).Replace("\r\n", "\n").Trim();
            }
            catch (IOException)
            {
                return;
            }

            if (!text.StartsWith("#") || !text.EndsWith("END"))
            {
                return;
            }

            string id = text.Substring(1, text.IndexOf('\n') - 1).Trim();
            if (id == SessionState.GetString(DoneKey, string.Empty))
            {
                return;
            }

            // 重新開啟 Unity 後不要重跑舊的指令
            if (File.Exists(StatusPath) && File.ReadAllText(StatusPath).Contains("[" + id + "] 結束"))
            {
                SessionState.SetString(DoneKey, id);
                return;
            }

            lock (LogLock)
            {
                Recent.Length = 0;
            }

            SessionState.SetString(BatchKey, text);
            SessionState.SetInt(LineKey, 1);
            SessionState.SetFloat(WaitKey, 0f);
            SessionState.SetBool(QuietKey, true);
            Status("[" + id + "] 開始");
        }

        private static void Step(string batch, double now)
        {
            string[] lines = batch.Split('\n');
            string id = lines[0].Substring(1).Trim();
            if (_untilText != null)
            {
                bool found;
                lock (LogLock)
                {
                    string recent = Recent.ToString();
                    int position = recent.IndexOf(_untilText, StringComparison.Ordinal);
                    found = position >= 0;
                    if (found)
                    {
                        Recent.Remove(0, position + _untilText.Length); // 下一個 until 只看之後的訊息
                    }
                }

                if (!found && now < _untilDeadline)
                {
                    return;
                }

                Status("[" + id + "]   " + (found ? "找到" : "逾時") + "：" + _untilText);
                _untilText = null;
            }

            if (now < SessionState.GetFloat(WaitKey, 0f))
            {
                return;
            }

            if (_process != null)
            {
                bool exited = _process.HasExited;
                if (!exited && now < _processDeadline)
                {
                    return;
                }

                if (!exited)
                {
                    _process.Kill();
                }

                Status("[" + id + "]   " + (exited ? "程式結束，代碼 " + _process.ExitCode : "逾時，已結束程式"));
                _process.Dispose();
                _process = null;
            }

            if (_waitState == "play" && !EditorApplication.isPlaying)
            {
                return;
            }

            if (_waitState == "stop" && (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                return;
            }

            _waitState = string.Empty;
            int index = SessionState.GetInt(LineKey, 1);
            string next = index < lines.Length ? lines[index].Trim() : string.Empty;
            // 編譯失敗時仍可解壓修正檔並重新整理，其他指令不執行
            if (EditorUtility.scriptCompilationFailed && !next.StartsWith("unzip") && next != "refresh")
            {
                Finish(batch, "編譯失敗，後面的指令不執行");
                return;
            }

            if (index >= lines.Length || lines[index].Trim() == "END")
            {
                Finish(batch, "結束");
                return;
            }

            string line = lines[index].Trim();
            SessionState.SetInt(LineKey, index + 1);
            if (line.Length == 0)
            {
                return;
            }

            Status("[" + id + "] " + line);
            int space = line.IndexOf(' ');
            string verb = space < 0 ? line : line.Substring(0, space);
            string argument = space < 0 ? string.Empty : line.Substring(space + 1).Trim();
            Execute(verb, argument, now);
        }

        private static void Execute(string verb, string argument, double now)
        {
            switch (verb)
            {
                case "unzip":
                    Unzip(argument);
                    break;
                case "zip":
                    Zip(argument);
                    break;
                case "auto":
                    FindType("CyberInvasion.AutoPlay").GetMethod("Begin", BindingFlags.Static | BindingFlags.Public)
                        .Invoke(null, new object[] { argument });
                    break;
                case "resolve":
                    Wait(now, 3.0);
                    UnityEditor.PackageManager.Client.Resolve();
                    break;
                case "run":
                    RunBuild(argument, now);
                    break;
                case "start": // 不等它結束，編輯器可以同時做別的事；到時間仍會關閉
                    RunBuild(argument, now);
                    _side = _process;
                    _sideDeadline = _processDeadline;
                    _process = null;
                    break;
                case "cleanup":
                    File.Delete("docs/ART_AUDIO.md"); // 內容已併入 docs/ASSETS.md 與 docs/TESTS_M4.md
                    File.Delete("docs/preview_ui.png"); // 改用實際畫面 docs/images/
                    AssetDatabase.DeleteAsset("Assets/_Project/Editor/Agent");
                    break;
                case "refresh":
                    Wait(now, 2.0);
                    AssetDatabase.Refresh();
                    break;
                case "open":
                    Open(argument);
                    break;
                case "play":
                    _waitState = "play";
                    EditorApplication.isPaused = false;
                    EditorApplication.EnterPlaymode();
                    Wait(now, 1.0);
                    break;
                case "stop":
                    if (EditorApplication.isPlaying)
                    {
                        EditorApplication.isPaused = false;
                        _waitState = "stop";
                        EditorApplication.ExitPlaymode();
                    }

                    Wait(now, 1.0);
                    break;
                case "menu":
                    if (!argument.StartsWith("CyberInvasion/") || argument.Contains("刪除存檔"))
                    {
                        throw new InvalidOperationException("不在允許的選單範圍：" + argument);
                    }

                    if (!EditorApplication.ExecuteMenuItem(argument))
                    {
                        throw new InvalidOperationException("選單無法執行：" + argument);
                    }

                    Wait(now, 0.5);
                    break;
                case "tests":
                    RunTests();
                    break;
                case "res":
                    SetResolution(argument);
                    Wait(now, 0.5);
                    break;
                case "shot":
                    Directory.CreateDirectory(Folder + "/shots");
                    ScreenCapture.CaptureScreenshot(Folder + "/shots/" + argument + ".png");
                    Wait(now, 0.7);
                    break;
                case "wait":
                    Wait(now, double.Parse(argument, System.Globalization.CultureInfo.InvariantCulture));
                    break;
                case "until":
                    int split = argument.IndexOf(' ');
                    _untilDeadline = now + double.Parse(argument.Substring(0, split), System.Globalization.CultureInfo.InvariantCulture);
                    _untilText = argument.Substring(split + 1).Trim();
                    break;
                default:
                    throw new InvalidOperationException("不認識的指令：" + verb);
            }
        }

        private static void RunBuild(string argument, double now)
        {
            string[] parts = argument.Split(new[] { ' ' }, 3);
            string path = Path.GetFullPath(parts[1]);
            if (!path.StartsWith(Path.GetFullPath("Builds") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                !path.EndsWith(".exe") || !File.Exists(path))
            {
                throw new InvalidOperationException("只能執行 Builds 裡的建置：" + parts[1]);
            }

            _processDeadline = now + double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            _process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path, parts.Length > 2 ? parts[2] : string.Empty)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetFullPath(".")
            });
        }

        private static void Wait(double now, double seconds)
        {
            SessionState.SetFloat(WaitKey, (float)(now + seconds));
        }

        private static void Open(string scene)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    throw new InvalidOperationException("場景有未儲存的修改：" + SceneManager.GetSceneAt(i).name);
                }
            }

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + scene + ".unity");
        }

        private static void SetResolution(string argument)
        {
            string[] parts = argument.Split(' ');
            Type window = typeof(EditorWindow).Assembly.GetType("UnityEditor.PlayModeWindow");
            MethodInfo method = window != null ? window.GetMethod("SetCustomRenderingResolution", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
            if (method == null)
            {
                throw new InvalidOperationException("這個版本沒有 PlayModeWindow.SetCustomRenderingResolution");
            }

            method.Invoke(null, new object[] { uint.Parse(parts[0]), uint.Parse(parts[1]), "Agent " + parts[0] + "x" + parts[1] });
        }

        /// <summary>測試執行器放在另一個組件（需要 Test Framework），用反射呼叫。</summary>
        private static void RunTests()
        {
            FindType("CyberInvasion.AgentTools.TestAgentRunner").GetMethod("Run", BindingFlags.Static | BindingFlags.Public)
                .Invoke(null, null);
        }

        private static Type FindType(string name)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(name);
                if (type != null)
                {
                    return type;
                }
            }

            throw new InvalidOperationException("找不到 " + name);
        }

        /// <summary>把 Logs/agent/inbox 裡的 zip 解到專案；只允許這幾個資料夾，其他路徑一律拒絕。</summary>
        private static void Unzip(string name)
        {
            string root = Path.GetFullPath(".") + Path.DirectorySeparatorChar;
            int count = 0;
            using (ZipArchive archive = ZipFile.OpenRead(Folder + "/inbox/" + Path.GetFileName(name)))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (entry.FullName.EndsWith("/"))
                    {
                        continue;
                    }

                    string target = Path.GetFullPath(entry.FullName);
                    bool allowed = false;
                    foreach (string folder in new[] { "Assets", "docs", "art_source", "audio_source" })
                    {
                        allowed |= target.StartsWith(root + folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
                    }

                    if (!allowed && target != root + "README.md" && target != root + "ROADMAP.md")
                    {
                        throw new InvalidOperationException("不允許的路徑：" + entry.FullName);
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using (Stream source = entry.Open())
                    using (FileStream output = File.Create(target))
                    {
                        source.CopyTo(output);
                    }

                    count++;
                }
            }

            Debug.Log("[Agent] 解壓 " + name + "：" + count + " 個檔案");
        }

        /// <summary>打包專案資料夾（交回雲端比對）或建置（發佈用）；不含這個工具自己與不該發佈的除錯資料夾。</summary>
        private static void Zip(string argument)
        {
            string[] parts = argument.Split(' ');
            string target = (parts[0].StartsWith("Builds/") ? "Builds/" : Folder + "/out/") + Path.GetFileName(parts[0]);
            string[] sources = { "Assets", "ProjectSettings", "Packages", "docs", "art_source", "audio_source", "Builds", "README.md", "ROADMAP.md" };
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Delete(target);
            int count = 0;
            using (ZipArchive archive = ZipFile.Open(target, ZipArchiveMode.Create))
            {
                for (int i = 1; i < parts.Length; i++)
                {
                    string source = parts[i].Trim('/');
                    if (Array.IndexOf(sources, source.Split('/')[0]) < 0 || source.Contains(".."))
                    {
                        throw new InvalidOperationException("不允許的來源：" + source);
                    }

                    string[] files = File.Exists(source) ? new[] { source } : Directory.GetFiles(source, "*", SearchOption.AllDirectories);
                    foreach (string file in files)
                    {
                        string path = file.Replace('\\', '/');
                        if (path.Contains("/Editor/Agent") || path.Contains("DoNotShip") || path.Contains("DontShipItWithYourGame"))
                        {
                            continue;
                        }

                        archive.CreateEntryFromFile(file, path.StartsWith("Builds/") ? path.Substring(7) : path, System.IO.Compression.CompressionLevel.Optimal);
                        count++;
                    }
                }
            }

            Debug.Log("[Agent] 壓縮 " + target + "：" + count + " 個檔案，" + (new FileInfo(target).Length / 1048576f).ToString("F1") + " MB");
        }

        /// <summary>背景執行時視窗沒有焦點：讓遊戲繼續跑，並取消失焦自動暫停（PAU-02 由量測工具另外測）。</summary>
        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                AudioListener.volume = 1f;
            }

            if (change != PlayModeStateChange.EnteredPlayMode || SessionState.GetString(BatchKey, string.Empty).Length == 0)
            {
                return;
            }

            AudioListener.volume = 0f; // 背景測試不要發出聲音

            Application.runInBackground = true;
            Type type = FindType("CyberInvasion.GameStateManager");
            object instance = type.GetProperty("Instance").GetValue(null);
            if (instance != null)
            {
                type.GetField("pauseOnFocusLost", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, false);
                type.GetMethod("Resume").Invoke(instance, null);
            }
        }

        private static void Finish(string batch, string result)
        {
            string id = batch.Substring(1, batch.IndexOf('\n') - 1).Trim();
            _untilText = null;
            _waitState = string.Empty;
            SessionState.SetString(DoneKey, id);
            SessionState.SetString(BatchKey, string.Empty);
            SessionState.SetBool(QuietKey, false);
            Flush();
            Status("[" + id + "] 結束" + (result == "結束" ? string.Empty : "，" + result));
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            string first = string.Empty;
            if (type != LogType.Log && type != LogType.Warning && !string.IsNullOrEmpty(stack))
            {
                first = "\n    " + stack.Replace("\n", "\n    ").Trim();
            }

            lock (LogLock)
            {
                string line = DateTime.Now.ToString("HH:mm:ss.f") + (type == LogType.Log ? " " : " <" + type + "> ") + message + first + "\n";
                Recent.Append(line);
                Pending.Append(line);
                if (Recent.Length > 400000)
                {
                    Recent.Remove(0, 200000);
                }
            }
        }

        private static void OnCompiled(string assembly, CompilerMessage[] messages)
        {
            foreach (CompilerMessage message in messages)
            {
                if (message.type == CompilerMessageType.Error)
                {
                    lock (LogLock)
                    {
                        Pending.Append("<編譯錯誤> " + message.message + "\n");
                    }
                }
            }
        }

        private static void Flush()
        {
            string text;
            lock (LogLock)
            {
                if (Pending.Length == 0)
                {
                    return;
                }

                text = Pending.ToString();
                Pending.Length = 0;
            }

            try
            {
                File.AppendAllText(Folder + "/log.txt", text);
            }
            catch (IOException)
            {
                lock (LogLock)
                {
                    Pending.Insert(0, text);
                }
            }
        }

        private static void Status(string text)
        {
            try
            {
                File.AppendAllText(StatusPath, DateTime.Now.ToString("HH:mm:ss") + " " + text + "\n");
            }
            catch (IOException)
            {
            }
        }

        private static void TryWrite(string path, string text)
        {
            try
            {
                File.WriteAllText(path, text);
            }
            catch (IOException)
            {
            }
        }
    }
}
