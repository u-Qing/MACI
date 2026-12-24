namespace CyberInvasion
{
    /// <summary>
    /// 高能核心的帳本（純邏輯，EditMode 測試）：持有數 Held（存檔）＋本次拾取緩衝 Run（只在記憶體）。
    /// 通關時把緩衝與首次通關獎勵併入持有數；失敗或離開關卡時緩衝丟棄（FR-1.10、SDD §3.7）。
    /// </summary>
    public class CoreWallet
    {
        public int Held { get; set; }

        public int Run { get; private set; }

        public void AddRun(int amount)
        {
            if (amount > 0)
            {
                Run += amount;
            }
        }

        /// <summary>結算：緩衝＋獎勵併入持有數，回傳這次總共獲得多少。</summary>
        public int Commit(int bonus)
        {
            int gained = Run + (bonus > 0 ? bonus : 0);
            Held += gained;
            Run = 0;
            return gained;
        }

        /// <summary>扣掉這一場撿到的核心；不夠時不扣，回傳 false。</summary>
        public bool TakeRun(int amount)
        {
            if (amount <= 0 || Run < amount)
            {
                return false;
            }

            Run -= amount;
            return true;
        }

        public void DiscardRun()
        {
            Run = 0;
        }

        /// <summary>花費（解鎖技能）。不夠時回傳 false，不扣除；解鎖不可退還。</summary>
        public bool Spend(int cost)
        {
            if (cost < 0 || cost > Held)
            {
                return false;
            }

            Held -= cost;
            return true;
        }
    }
}
