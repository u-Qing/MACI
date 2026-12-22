using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 選單 CyberInvasion/5：Windows 建置（T21 v0.9、T29 v1.0）。
    /// 輸出到專案根目錄的 Builds/CyberInvasion_v{版本}/CyberInvasion.exe（Builds/ 已在 .gitignore）。
    /// v0.9 用 Development Build（除錯鍵 F2／F3／F4／F9／F10 可用、錯誤寫 error.log）；正式版 v1.0 改用選單 6。
    /// 需要在 Unity Hub 安裝「Windows Build Support (Mono)」模組。
    /// </summary>
    public static class BuildTool
    {
        private const string ProductName = "怪物討伐：賽博入侵";
        private const string CompanyName = "FJU SE Team14";

        [MenuItem("CyberInvasion/5. 建置 Windows v0.9（開發版，T21）", priority = 5)]
        public static void BuildDevelopment()
        {
            Build("0.9.0", true);
        }

        [MenuItem("CyberInvasion/6. 建置 Windows v1.0（正式版，T29）", priority = 6)]
        public static void BuildRelease()
        {
            Build("1.0.0", false);
        }

        private static void Build(string version, bool development)
        {
            string[] scenes = EnabledScenes();
            if (scenes.Length == 0 || !scenes[0].EndsWith("/MainMenu.unity"))
            {
                EditorUtility.DisplayDialog("Build Settings 不正確",
                    "第一個場景必須是 MainMenu。請先執行選單 CyberInvasion/1（會重新排序 Build Settings）。", "確定");
                return;
            }

            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.bundleVersion = version;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            string folder = Path.Combine("Builds", "CyberInvasion_v" + version.Substring(0, version.LastIndexOf('.')));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(folder, "CyberInvasion.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                string message = string.Format("建置完成：{0}\n大小 {1:0.0} MB，耗時 {2:0} 秒\n\n下一步：把整個資料夾壓縮成 zip（不要只拿 exe），在另一台電腦測試啟動（NFR-1）。",
                    Path.GetFullPath(folder), summary.totalSize / (1024f * 1024f), summary.totalTime.TotalSeconds);
                Debug.Log("[Build] " + message);
                EditorUtility.RevealInFinder(Path.GetFullPath(options.locationPathName));
                EditorUtility.DisplayDialog("建置完成", message, "確定");
            }
            else
            {
                string message = "建置失敗（" + summary.result + "，錯誤 " + summary.totalErrors + " 個）。\n" +
                                 "常見原因：沒有安裝 Windows Build Support 模組、腳本有編譯錯誤。詳見 Console。";
                Debug.LogError("[Build] " + message);
                EditorUtility.DisplayDialog("建置失敗", message, "確定");
            }
        }

        private static string[] EnabledScenes()
        {
            var result = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                // Sandbox 只是 M1 測試場景，不放進建置
                if (scene.enabled && !scene.path.EndsWith("/" + Paths.SandboxScene + ".unity"))
                {
                    result.Add(scene.path);
                }
            }

            return result.ToArray();
        }
    }
}
