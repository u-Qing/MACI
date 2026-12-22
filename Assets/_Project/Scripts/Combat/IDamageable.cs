namespace CyberInvasion
{
    /// <summary>可受傷的物件（玩家、怪物、Boss 部位、測試靶）。</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        /// <summary>回傳實際扣除的 HP；無敵、或傷害全被護盾吸收時回傳 0。</summary>
        int TakeDamage(int amount);
    }

    /// <summary>
    /// 傷害吸收（例如 T18 的電磁護盾）。掛在玩家身上即可，PlayerController 會先讓它吸收。
    /// 回傳吸收後剩下的傷害。
    /// </summary>
    public interface IDamageAbsorber
    {
        int Absorb(int amount);
    }
}
