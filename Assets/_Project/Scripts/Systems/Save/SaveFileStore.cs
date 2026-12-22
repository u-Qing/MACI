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
        Failed
    }

    /// <summary>
    /// 存檔的檔案讀寫（SDD §3.9，純 C#，EditMode 測試用暫存資料夾）。
    /// 寫入：序列化 → 寫 save.tmp → 以 save.tmp 取代 save.json，寫到一半斷電也不會留下半份主檔。
    /// 讀取：解析 save.json；不存在或損壞時回傳預設資料（損壞的檔案另存，避免下次存檔覆蓋掉證據）。
    /// 備份 save_backup.json 與版本升級為 P2（FR-6.2、6.3）。
    /// </summary>
    public static class SaveFileStore
    {
        public const string MainFile = "save.json";
        public const string TempFile = "save.tmp";
        public const string CorruptFile = "save_corrupt.json";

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

            File.WriteAllText(temp, json, Utf8NoBom);
            if (File.Exists(main))
            {
                try
                {
                    File.Replace(temp, main, null);
                    return;
                }
                catch (Exception)
                {
                    // 部分平台或檔案系統不支援 Replace（PlatformNotSupportedException、IOException），改用複製
                }

                File.Copy(temp, main, true);
                File.Delete(temp);
                return;
            }

            File.Move(temp, main);
        }

        public static SaveReadResult Read(string directory, out SaveData data, out string message)
        {
            data = SaveData.CreateDefault();
            message = string.Empty;
            string main = MainPath(directory);
            if (!File.Exists(main))
            {
                message = "沒有存檔，建立預設資料";
                return SaveReadResult.Missing;
            }

            string json;
            try
            {
                json = File.ReadAllText(main, Utf8NoBom);
            }
            catch (Exception exception)
            {
                message = "讀取存檔失敗：" + exception.Message;
                return SaveReadResult.Failed;
            }

            try
            {
                data = SaveSerializer.FromJson(json);
                message = "已讀取存檔";
                return SaveReadResult.Loaded;
            }
            catch (Exception exception)
            {
                // FormatException（JSON 格式錯誤）或其他解析錯誤一律視為損壞
                data = SaveData.CreateDefault();
                message = "存檔損壞（" + exception.Message + "），已另存為 " + CorruptFile + " 並使用預設資料";
                try
                {
                    File.Copy(main, Path.Combine(directory, CorruptFile), true);
                }
                catch (Exception)
                {
                    // 另存失敗不影響遊戲
                }

                return SaveReadResult.Corrupt;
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

            string temp = Path.Combine(directory, TempFile);
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }
}
