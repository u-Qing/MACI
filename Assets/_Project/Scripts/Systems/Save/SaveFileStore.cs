using System;
using System.IO;
using System.Text;

namespace CyberInvasion
{
    public enum SaveReadResult
    {
        /// <summary>讀取成功。</summary>
        Loaded,

        /// <summary>沒有存檔（第一次執行），使用預設資料。</summary>
        Missing,

        /// <summary>存檔損壞，已另存為 save_corrupt.json，使用預設資料。</summary>
        Corrupt,

        /// <summary>讀檔失敗（權限、IO），使用預設資料。</summary>
        Failed,

        /// <summary>主檔損壞或遺失，已改用 save_backup.json（FR-6.3）。</summary>
        RecoveredFromBackup,

        /// <summary>版本無法升級，已另存原檔並重置為預設資料（FR-6.2）。</summary>
        ResetByVersion
    }

    /// <summary>
    /// 存檔的檔案讀寫（SDD §3.9，純 C#，EditMode 測試用暫存資料夾）。
    /// 寫入：序列化 → 寫 save.tmp → 舊主檔改名為 save_backup.json → save.tmp 取代 save.json，寫到一半斷電也不會留下半份主檔。
    /// 讀取：解析 save.json；不存在或損壞時回傳預設資料（損壞的檔案另存，避免下次存檔覆蓋掉證據）。
    /// 主檔損壞或遺失時改讀備份；版本較舊由 SaveMigration 升級，無法升級則重置（FR-6.2、6.3）。
    /// </summary>
    public static class SaveFileStore
    {
        public const string MainFile = "save.json";
        public const string TempFile = "save.tmp";
        public const string CorruptFile = "save_corrupt.json";
        public const string BackupFile = "save_backup.json";

        private const int ReadAttempts = 5;

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string MainPath(string directory)
        {
            return Path.Combine(directory, MainFile);
        }

        /// <summary>寫入存檔；失敗時丟出例外（呼叫端負責捕捉與提示）。</summary>
        public static void Write(string directory, SaveData data)
        {
            Directory.CreateDirectory(directory);
            string json = SaveSerializer.ToJson(data);
            string temp = Path.Combine(directory, TempFile);
            string main = MainPath(directory);
            string backup = Path.Combine(directory, BackupFile);

            File.WriteAllText(temp, json, Utf8NoBom);
            if (File.Exists(main))
            {
                try
                {
                    File.Replace(temp, main, backup); // 舊主檔成為備份
                    return;
                }
                catch (Exception)
                {
                    // 部分平台或檔案系統不支援 Replace（PlatformNotSupportedException、IOException），改用複製
                }

                File.Copy(main, backup, true);
                File.Copy(temp, main, true);
                File.Delete(temp);
                return;
            }

            File.Move(temp, main);
        }

        public static SaveReadResult Read(string directory, out SaveData data, out string message)
        {
            string main = MainPath(directory);
            string backup = Path.Combine(directory, BackupFile);
            string error;
            SaveReadResult result = ReadOne(main, out data, out error);
            if (result == SaveReadResult.Loaded)
            {
                message = "已讀取存檔";
                return result;
            }

            if (result == SaveReadResult.Missing && !File.Exists(backup))
            {
                message = "沒有存檔，建立預設資料";
                return result;
            }

            if (result == SaveReadResult.Corrupt || result == SaveReadResult.ResetByVersion)
            {
                KeepCorruptCopy(main, directory);
            }

            // 版本太新是刻意重置，不用備份蓋回來
            if (result == SaveReadResult.ResetByVersion)
            {
                message = error + "，原檔另存為 " + CorruptFile + "，重置為預設資料";
                return result;
            }

            SaveData fromBackup;
            string backupError;
            if (ReadOne(backup, out fromBackup, out backupError) == SaveReadResult.Loaded)
            {
                data = fromBackup;
                message = "主檔無法使用（" + error + "），已改用備份 " + BackupFile;
                return SaveReadResult.RecoveredFromBackup;
            }

            message = "存檔無法使用（" + error + "），使用預設資料";
            return result;
        }

        /// <summary>讀一個檔案，不處理備份。失敗時 data 為預設資料。</summary>
        private static SaveReadResult ReadOne(string path, out SaveData data, out string error)
        {
            data = SaveData.CreateDefault();
            error = string.Empty;
            if (!File.Exists(path))
            {
                error = "檔案不存在";
                return SaveReadResult.Missing;
            }

            string json;
            try
            {
                json = ReadText(path);
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return SaveReadResult.Failed;
            }

            try
            {
                data = SaveSerializer.FromJson(json);
                return SaveReadResult.Loaded;
            }
            catch (SaveVersionException exception)
            {
                data = SaveData.CreateDefault();
                error = exception.Message;
                return SaveReadResult.ResetByVersion;
            }
            catch (Exception exception)
            {
                // FormatException（JSON 格式錯誤）或其他解析錯誤一律視為損壞
                data = SaveData.CreateDefault();
                error = exception.Message;
                return SaveReadResult.Corrupt;
            }
        }

        /// <summary>防毒或同步軟體可能短暫鎖住檔案，等一下再試，避免誤當成讀不到而從預設資料開始。</summary>
        private static string ReadText(string path)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return File.ReadAllText(path, Utf8NoBom);
                }
                catch (IOException)
                {
                    if (attempt >= ReadAttempts)
                    {
                        throw;
                    }

                    System.Threading.Thread.Sleep(100);
                }
            }
        }

        private static void KeepCorruptCopy(string path, string directory)
        {
            try
            {
                File.Copy(path, Path.Combine(directory, CorruptFile), true);
            }
            catch (Exception)
            {
                // 另存失敗不影響遊戲
            }
        }

        /// <summary>刪除存檔（測試或重新開始用）。</summary>
        public static void Delete(string directory)
        {
            string main = MainPath(directory);
            if (File.Exists(main))
            {
                File.Delete(main);
            }

            foreach (string name in new[] { TempFile, BackupFile })
            {
                string path = Path.Combine(directory, name);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}
