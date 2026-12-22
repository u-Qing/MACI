using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 全域例外紀錄（SDD §3.14、SRS NFR-4）。訂閱 Application.logMessageReceivedThreaded，
    /// 把 Exception、Error、Assert 寫進 persistentDataPath/error.log（時間、類型、訊息、堆疊）。
    /// 檔案超過 1 MB 時改名為 error_old.log 再重新開始（輪替）。
    /// 這個類別裡不呼叫 Debug.Log，避免遞迴。
    /// </summary>
    public static class ErrorLogger
    {
        public const long MaxBytes = 1024 * 1024;
        public const string FileName = "error.log";
        public const string OldFileName = "error_old.log";

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly object FileLock = new object();
        private static bool _initialized;

        public static string LogPath { get; private set; }

        public static void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            LogPath = Path.Combine(Application.persistentDataPath, FileName);
            Application.logMessageReceivedThreaded += OnLogMessage;
        }

        /// <summary>檔案超過 maxBytes 就改名成同資料夾的 error_old.log（舊的會被取代）。回傳是否有輪替。</summary>
        public static bool RotateIfNeeded(string path, long maxBytes)
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length < maxBytes)
            {
                return false;
            }

            string oldPath = Path.Combine(info.DirectoryName ?? string.Empty, OldFileName);
            if (File.Exists(oldPath))
            {
                File.Delete(oldPath);
            }

            File.Move(path, oldPath);
            return true;
        }

        /// <summary>把一筆紀錄寫入指定檔案（測試也會呼叫）。</summary>
        public static void Write(string path, LogType type, string message, string stackTrace)
        {
            lock (FileLock)
            {
                RotateIfNeeded(path, MaxBytes);
                string entry = string.Format(
                    "[{0:yyyy-MM-dd HH:mm:ss}] {1}: {2}\n{3}\n",
                    DateTime.Now, type, message, stackTrace);
                File.AppendAllText(path, entry, Utf8NoBom);
            }
        }

        private static void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert)
            {
                return;
            }

            try
            {
                Write(LogPath, type, condition, stackTrace);
            }
            catch (Exception)
            {
                // 寫檔失敗時不能再拋例外或記錄，否則會遞迴。
            }
        }
    }
}
