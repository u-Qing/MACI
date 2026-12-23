using System;
using System.Collections;
using System.Collections.Generic;

namespace CyberInvasion
{
    /// <summary>存檔版本無法升級（來自更新的版本，或版本號看不懂）。</summary>
    public class SaveVersionException : Exception
    {
        public SaveVersionException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// 存檔版本升級（FR-6.2、SDD §3.9，TC-SAV-04）：解析 JSON 之後、讀取欄位之前，依序把舊版資料改成目前格式。
    /// 之後改存檔格式時：提高 SaveData.CurrentVersion，並在 Steps 最後加一個步驟。
    /// </summary>
    public static class SaveMigration
    {
        private sealed class Step
        {
            public Version Target;
            public string To;
            public Action<Dictionary<string, object>> Apply;
        }

        // 存檔版本低於 Target 時執行，依順序套用。
        private static readonly Step[] Steps =
        {
            new Step { Target = new Version(1, 0, 0), To = "1.0.0", Apply = From09To10 }
        };

        public static void Upgrade(Dictionary<string, object> root)
        {
            object raw;
            string text = root.TryGetValue("saveVersion", out raw) ? raw as string : SaveData.CurrentVersion;
            Version version;
            if (string.IsNullOrEmpty(text) || !Version.TryParse(text, out version))
            {
                throw new SaveVersionException("看不懂的存檔版本「" + text + "」");
            }

            if (version > new Version(SaveData.CurrentVersion))
            {
                throw new SaveVersionException("存檔版本 " + text + " 比遊戲新");
            }

            foreach (Step step in Steps)
            {
                if (version < step.Target)
                {
                    step.Apply(root);
                    version = step.Target;
                    root["saveVersion"] = step.To;
                }
            }
        }

        /// <summary>
        /// 0.9（開發測試版）→ 1.0：核心、技能放在最外層，技能只記 id 清單、沒有等級。
        /// 改成 playerData 底下，技能改為 id → 等級 1。
        /// </summary>
        private static void From09To10(Dictionary<string, object> root)
        {
            object value;
            var player = root.TryGetValue("playerData", out value) ? value as Dictionary<string, object> : null;
            if (player == null)
            {
                player = new Dictionary<string, object>();
                root["playerData"] = player;
            }

            foreach (string key in new[] { "energyCores", "cyberChips", "unlockedSkills", "bestRank", "bestTimeSec" })
            {
                if (!player.ContainsKey(key) && root.TryGetValue(key, out value))
                {
                    player[key] = value;
                    root.Remove(key);
                }
            }

            var list = player.TryGetValue("unlockedSkills", out value) && !(value is string) && !(value is IDictionary)
                ? value as IEnumerable : null;
            if (list == null)
            {
                return;
            }

            var levels = new Dictionary<string, object>();
            foreach (object item in list)
            {
                var id = item as string;
                if (!string.IsNullOrEmpty(id))
                {
                    levels[id] = 1d;
                }
            }

            player["unlockedSkills"] = levels;
        }
    }
}
