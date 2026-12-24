using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// 資源系統（FR-3.4、1.10、SDD §3.7），掛在 _Systems。
    /// 持有的高能核心存在 SaveSystem.Data.playerData.energyCores；本次拾取先進緩衝 RunCores。
    /// - 通關：CommitRun 併入持有數（首次通關另加 LevelData.firstClearCores，只給一次）。
    /// - 失敗、重新開始、返回關卡選擇、關閉遊戲：緩衝丟棄（換場景時自動丟棄，規格補充 G）。
    /// </summary>
    public class ResourceSystem : MonoBehaviour
    {
        private readonly CoreWallet _wallet = new CoreWallet();
        private readonly CoreWallet _chips = new CoreWallet(); // 賽博晶片，規則和核心相同

        public static ResourceSystem Instance { get; private set; }

        /// <summary>(持有數, 本次緩衝)。</summary>
        public event Action<int, int> CoresChanged;

        /// <summary>持有的高能核心（已存檔的部分）。</summary>
        public int EnergyCores
        {
            get
            {
                SyncFromSave();
                return _wallet.Held;
            }
        }

        /// <summary>持有的賽博晶片（FR-3.5）。</summary>
        public int CyberChips
        {
            get
            {
                SyncFromSave();
                return _chips.Held;
            }
        }

        /// <summary>本次關卡獲得、尚未結算的晶片。</summary>
        public int RunChips
        {
            get { return _chips.Run; }
        }

        /// <summary>本次關卡拾取、尚未結算的核心。</summary>
        public int RunCores
        {
            get { return _wallet.Run; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }

        public void AddRunCores(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            _wallet.AddRun(amount);
            Notify();
        }

        /// <summary>扣掉這一場撿到的核心（勒索加密的贖金）；不夠時不扣，回傳 false。不會動到已經存檔的核心。</summary>
        public bool TakeRunCores(int amount)
        {
            if (!_wallet.TakeRun(amount))
            {
                return false;
            }

            Notify();
            return true;
        }

        public void AddRunChips(int amount)
        {
            if (amount > 0)
            {
                _chips.AddRun(amount);
                Notify();
            }
        }

        /// <summary>直接增加持有的晶片（除錯 F5 用）。</summary>
        public void GrantChips(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            SyncFromSave();
            _chips.Held += amount;
            SyncToSave();
            Notify();
        }

        /// <summary>花費晶片（技能升級）。不夠時回傳 false。</summary>
        public bool SpendChips(int cost)
        {
            SyncFromSave();
            if (!_chips.Spend(cost))
            {
                return false;
            }

            SyncToSave();
            Notify();
            return true;
        }

        /// <summary>通關結算，回傳這次獲得的核心（緩衝＋首次通關獎勵）。</summary>
        public int CommitRun(LevelData level, bool firstClear)
        {
            SyncFromSave();
            int bonus = firstClear && level != null ? level.firstClearCores : 0;
            int gained = _wallet.Commit(bonus);
            _chips.Commit(0);
            SyncToSave();
            Notify();
            return gained;
        }

        public void DiscardRun()
        {
            _chips.DiscardRun();
            if (_wallet.Run == 0)
            {
                Notify();
                return;
            }

            Debug.Log("[Resource] 丟棄本次拾取的核心 " + _wallet.Run);
            _wallet.DiscardRun();
            Notify();
        }

        /// <summary>直接增加持有的核心（除錯 F3 用；正常流程只透過 CommitRun 增加）。</summary>
        public void GrantCores(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            SyncFromSave();
            _wallet.Held += amount;
            SyncToSave();
            Notify();
        }

        /// <summary>花費持有的核心（技能解鎖）。不夠時回傳 false。</summary>
        public bool Spend(int cost)
        {
            SyncFromSave();
            if (!_wallet.Spend(cost))
            {
                return false;
            }

            SyncToSave();
            Notify();
            return true;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && (_wallet.Run > 0 || _chips.Run > 0))
            {
                DiscardRun();
            }
        }

        private void SyncFromSave()
        {
            SaveSystem save = SaveSystem.Instance;
            if (save != null && save.Data != null)
            {
                _wallet.Held = save.Data.playerData.energyCores;
                _chips.Held = save.Data.playerData.cyberChips;
            }
        }

        private void SyncToSave()
        {
            SaveSystem save = SaveSystem.Instance;
            if (save != null && save.Data != null)
            {
                save.Data.playerData.energyCores = _wallet.Held;
                save.Data.playerData.cyberChips = _chips.Held;
            }
        }

        private void Notify()
        {
            int held = EnergyCores;
            if (CoresChanged != null)
            {
                CoresChanged(held, _wallet.Run);
            }

            if (HUD.Instance != null)
            {
                HUD.Instance.SetCores(held, _wallet.Run);
            }
        }
    }
}
