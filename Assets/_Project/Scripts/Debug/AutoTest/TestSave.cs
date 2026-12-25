#if UNITY_EDITOR || CYBER_AUTOTEST
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 自動測試用的獨立存檔（只在編輯器與測試版（CYBER_AUTOTEST））：把 SaveSystem 換到 persistentDataPath/autotest，
    /// 測試的通關、核心、技能都寫在那裡，玩家自己的存檔不受影響。
    /// </summary>
    public static class TestSave
    {
        public const string FolderName = "autotest";

        public static string Folder
        {
            get { return Path.Combine(Application.persistentDataPath, FolderName); }
        }

        /// <summary>改用測試存檔；fresh 為 true 時從全新存檔開始。</summary>
        public static void Use(bool fresh)
        {
            Directory.CreateDirectory(Folder);
            if (fresh)
            {
                foreach (string file in Directory.GetFiles(Folder, "save*.*"))
                {
                    File.Delete(file);
                }
            }

            Switch(Folder);
        }

        /// <summary>測試途中清空測試存檔重新開始。</summary>
        public static void Reset()
        {
            if (SaveSystem.Instance == null || SaveSystem.Instance.Directory != Folder)
            {
                return; // 只能清測試存檔
            }

            SaveSystem.Instance.ResetSave();
            if (SkillSystem.Instance != null)
            {
                SkillSystem.Instance.Reload();
            }
        }

        /// <summary>換回玩家自己的存檔。</summary>
        public static void Restore()
        {
            Switch(Application.persistentDataPath);
        }

        private static void Switch(string directory)
        {
            SaveSystem save = SaveSystem.Instance;
            if (save == null || save.Directory == directory)
            {
                return;
            }

            HeroKits.Testing = directory == Folder; // 測試存檔預設使用共用的技能樹
            typeof(SaveSystem).GetProperty("Directory", BindingFlags.Instance | BindingFlags.Public)
                .GetSetMethod(true).Invoke(save, new object[] { directory });
            save.Load();
            if (SkillSystem.Instance != null)
            {
                SkillSystem.Instance.Reload();
            }
        }
    }
}
#endif
