#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 測試用的存檔備份與還原（只在編輯器有作用，不會進建置版）。都要在停止 Play 時執行。
    /// 測試前備份 → 任意測試、重開 → 測試後還原，遊玩進度不受影響。
    /// </summary>
    public static class SaveGuard
    {
        private const string BackupFile = "save_test_backup.json";

        private static string MainPath
        {
            get { return SaveFileStore.MainPath(Application.persistentDataPath); }
        }

        private static string BackupPath
        {
            get { return Path.Combine(Application.persistentDataPath, BackupFile); }
        }

        [MenuItem("CyberInvasion/工具/存檔測試：備份", false, 1100)]
        private static void Backup()
        {
            if (!File.Exists(MainPath))
            {
                Debug.LogWarning("[SaveGuard] 沒有存檔可以備份");
                return;
            }

            if (File.Exists(BackupPath))
            {
                Debug.LogWarning("[SaveGuard] 已有備份，請先還原，避免蓋掉原本的進度");
                return;
            }

            File.Copy(MainPath, BackupPath);
            Debug.Log("[SaveGuard] 已備份到 " + BackupPath);
        }

        [MenuItem("CyberInvasion/工具/存檔測試：弄壞存檔", false, 1101)]
        private static void Corrupt()
        {
            if (!File.Exists(BackupPath))
            {
                Debug.LogWarning("[SaveGuard] 請先備份再弄壞");
                return;
            }

            File.WriteAllText(MainPath, "{ \"saveVersion\": \"1.0.0\", 亂碼");
            Debug.Log("[SaveGuard] 已把 save.json 改成損壞的內容，按 Play 測試");
        }

        [MenuItem("CyberInvasion/工具/存檔測試：還原", false, 1102)]
        private static void Restore()
        {
            if (!File.Exists(BackupPath))
            {
                Debug.LogWarning("[SaveGuard] 沒有備份");
                return;
            }

            File.Copy(BackupPath, MainPath, true);
            File.Delete(BackupPath);
            Debug.Log("[SaveGuard] 已還原備份：" + File.ReadAllText(MainPath));
        }

        [MenuItem("CyberInvasion/工具/存檔測試：備份", true)]
        [MenuItem("CyberInvasion/工具/存檔測試：弄壞存檔", true)]
        [MenuItem("CyberInvasion/工具/存檔測試：還原", true)]
        private static bool NotPlaying()
        {
            return !Application.isPlaying;
        }
    }
}
#endif
