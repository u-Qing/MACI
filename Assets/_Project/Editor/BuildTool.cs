using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 選單 CyberInvasion/5、6：擴充版 v1.1 的 Windows 建置（v1.0 在 main 分支建置）。
    /// 輸出到專案根目錄的 Builds/CyberInvasion_v{版本}/CyberInvasion.exe（Builds/ 已在 .gitignore）。
    /// 選單 5 是 Development Build（除錯鍵 F2／F3／F4／F9／F10 可用、錯誤寫 error.log）；正式版用選單 6。
    /// 需要在 Unity Hub 安裝「Windows Build Support (Mono)」模組。
    /// </summary>
    public static class BuildTool
    {
        // 名稱和 v1.0 不同，存檔才會在另一個資料夾：v1.0 不認得 SS 評級，讀到擴充版的存檔會把它當成沒有評級
        private const string ProductName = "怪物討伐：賽博入侵（擴充版）";
        private const string Version = "1.1.0";
        private const string CompanyName = "FJU SE Team14";

        [MenuItem("CyberInvasion/5. 建置 Windows 擴充版 v1.1（開發版）", priority = 5)]
        public static void BuildDevelopment()
        {
            Build(Version, BuildOptions.Development, null);
        }

        [MenuItem("CyberInvasion/6. 建置 Windows 擴充版 v1.1（正式版）", priority = 6)]
        public static void BuildRelease()
        {
            Build(Version, BuildOptions.None, null);
        }

        /// <summary>
        /// 內容與開發版相同，另外加入自動測試工具（CYBER_AUTOTEST）與 Sandbox 場景，用來在建置版重跑測試、量 TC-PERF 與 TC-STB-01。
        /// 名稱不同，存檔在另一個資料夾；只供測試，不發佈。
        /// </summary>
        [MenuItem("CyberInvasion/工具/建置自動測試版", priority = 60)]
        public static void BuildAutoTest()
        {
            Build(Version, BuildOptions.Development, "CYBER_AUTOTEST");
        }

        private static void Build(string version, BuildOptions buildOptions, string testDefine)
        {
            string[] scenes = EnabledScenes(testDefine != null);
            if (scenes.Length == 0 || !scenes[0].EndsWith("/MainMenu.unity"))
            {
                EditorKit.Dialog("Build Settings 不正確",
                    "第一個場景必須是 MainMenu。請先執行選單 CyberInvasion/1（會重新排序 Build Settings）。", "確定");
                return;
            }

            // 名稱決定存檔資料夾；建置後改回編輯器原本的設定，否則編輯器會換到另一個資料夾，看起來像進度不見
            string editorProduct = PlayerSettings.productName;
            string editorCompany = PlayerSettings.companyName;
            string editorVersion = PlayerSettings.bundleVersion;
            PlayerSettings.productName = testDefine == null ? ProductName : ProductName + "（測試）";
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.bundleVersion = version;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            string name = "CyberInvasion_v" + version.Substring(0, version.LastIndexOf('.'));
            if (testDefine != null)
            {
                name += "_autotest";
            }
            else if ((buildOptions & BuildOptions.Development) != 0)
            {
                name += "_dev";
            }

            string folder = Path.Combine("Builds", name);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(folder, "CyberInvasion.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = buildOptions | BuildOptions.CompressWithLz4HC, // 圖片不失真存放，不壓縮的話整包接近 500 MB（NFR-2）
                extraScriptingDefines = testDefine != null ? new[] { testDefine } : null
            };

            BuildReport report;
            try
            {
                // 地圖圖片很多：先釋放匯入時留下的記憶體，否則同一次編輯器接著建置會當掉
                EditorUtility.UnloadUnusedAssetsImmediate();
                System.GC.Collect();
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                PlayerSettings.productName = editorProduct;
                PlayerSettings.companyName = editorCompany;
                PlayerSettings.bundleVersion = editorVersion;
                AssetDatabase.SaveAssets();
            }

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                string message = string.Format("建置完成：{0}\n大小 {1:0.0} MB，耗時 {2:0} 秒\n\n下一步：把整個資料夾壓縮成 zip（不要只拿 exe），在另一台電腦測試啟動（NFR-1）。",
                    Path.GetFullPath(folder), summary.totalSize / (1024f * 1024f), summary.totalTime.TotalSeconds);
                Debug.Log("[Build] " + message);
                if (!EditorKit.Quiet)
                {
                    EditorUtility.RevealInFinder(Path.GetFullPath(options.locationPathName));
                }

                EditorKit.Dialog("建置完成", message, "確定");
            }
            else
            {
                string message = "建置失敗（" + summary.result + "，錯誤 " + summary.totalErrors + " 個）。\n" +
                                 "常見原因：沒有安裝 Windows Build Support 模組、腳本有編譯錯誤。詳見 Console。";
                Debug.LogError("[Build] " + message);
                EditorKit.Dialog("建置失敗", message, "確定");
            }
        }

        private static string[] EnabledScenes(bool sandbox)
        {
            var result = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                // Sandbox 是測試場景，只放進自動測試版
                if (scene.enabled && (sandbox || !scene.path.EndsWith("/" + Paths.SandboxScene + ".unity")))
                {
                    result.Add(scene.path);
                }
            }

            return result.ToArray();
        }
    }
}
