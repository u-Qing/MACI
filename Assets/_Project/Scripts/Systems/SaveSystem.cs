using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 存檔系統（FR-6.1、6.5、SDD §3.9），掛在 _Systems。T16 起取代 T14 的骨架，公開成員不變。
    /// - 啟動時 Load()：讀 persistentDataPath/save.json；沒有或損壞就用預設資料（損壞時寫 error.log）。
    /// - Save()：寫 save.tmp 再取代 save.json。時機：結算完成（LevelManager）、技能解鎖（SkillSystem）、
    ///   設定變更（T26）、離開遊戲（OnApplicationQuit）。
    /// - 讀寫失敗不會讓遊戲崩潰：捕捉例外、寫 error.log、觸發 SaveFailed（P2 可接 UI 提示）。
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        public SaveData Data { get; private set; }

        /// <summary>存檔所在資料夾（Application.persistentDataPath）。</summary>
        public string Directory { get; private set; }

        public string SavePath
        {
            get { return SaveFileStore.MainPath(Directory); }
        }

        public SaveReadResult LastReadResult { get; private set; }

        /// <summary>最近一次存檔是否成功。</summary>
        public bool LastSaveSucceeded { get; private set; } = true;

        /// <summary>存檔失敗時觸發，參數為錯誤訊息。</summary>
        public event Action<string> SaveFailed;

        /// <summary>每次成功存檔後觸發。</summary>
        public event Action Saved;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            Directory = Application.persistentDataPath;
            Load();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        public void Load()
        {
            SaveData data;
            string message;
            LastReadResult = SaveFileStore.Read(Directory, out data, out message);
            Data = data;
            switch (LastReadResult)
            {
                case SaveReadResult.Loaded:
                    Debug.Log("[Save] " + message + "：" + SavePath);
                    break;
                case SaveReadResult.RecoveredFromBackup:
                case SaveReadResult.ResetByVersion:
                    Debug.LogWarning("[Save] " + message);
                    break;
                case SaveReadResult.Missing:
                    Debug.Log("[Save] " + message);
                    break;
                default:
                    Debug.LogError("[Save] " + message + "：" + SavePath);
                    break;
            }
        }

        public void Save()
        {
            if (Data == null)
            {
                return;
            }

            try
            {
                SaveFileStore.Write(Directory, Data);
                LastSaveSucceeded = true;
                if (Debug.isDebugBuild)
                {
                    Debug.Log("[Save] 已存檔：核心 " + Data.playerData.energyCores + "，已通關 " +
                              Data.progress.levelsCleared + " 關，技能 " + Data.playerData.unlockedSkills.Count + " 個");
                }

                if (Saved != null)
                {
                    Saved();
                }
            }
            catch (Exception exception)
            {
                // UnauthorizedAccessException、IOException 等：不中斷遊戲，寫 error.log
                LastSaveSucceeded = false;
                string message = "存檔失敗：" + exception.Message;
                Debug.LogError("[Save] " + message);
                if (SaveFailed != null)
                {
                    SaveFailed(message);
                }
            }
        }

        /// <summary>刪除存檔並回到預設資料（測試用；選單 CyberInvasion/刪除存檔 也可以）。</summary>
        public void ResetSave()
        {
            try
            {
                SaveFileStore.Delete(Directory);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Save] 刪除存檔失敗：" + exception.Message);
            }

            Data = SaveData.CreateDefault();
            LastReadResult = SaveReadResult.Missing;
        }

        /// <summary>玩家在設定畫面清除進度（FR-9.14）：關卡、資源、技能、圖鑑、成就與劇情全部重來，設定保留。</summary>
        public void ClearProgress()
        {
            SaveData previous = Data;
            ResetSave(); // 連同備份一起刪除，之後不會又從備份復原
            Data = SaveData.CreateKeepingSettings(previous);
            Save();
        }
    }
}
