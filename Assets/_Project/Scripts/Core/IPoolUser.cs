namespace CyberInvasion
{
    /// <summary>會用到物件池的元件：關卡開始時由 LevelManager 對 prefab 呼叫，先把池建好（FR-4.6）。</summary>
    public interface IPoolUser
    {
        void PrewarmPools();
    }
}
