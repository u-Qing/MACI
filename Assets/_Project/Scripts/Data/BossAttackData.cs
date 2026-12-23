using UnityEngine;

namespace CyberInvasion
{
    public enum BossAttackPattern
    {
        /// <summary>瞄準玩家連射（每輪 1 發）。</summary>
        AimedBurst,

        /// <summary>朝玩家的扇形散射。</summary>
        Spread,

        /// <summary>360° 環狀彈幕。</summary>
        Radial,

        /// <summary>旋轉的多臂彈幕（關卡 3–5 的 Boss）。</summary>
        Spiral
    }

    /// <summary>
    /// Boss 招式（SDD §3.3）。id 與 BodyPartData.blockedAttack 對應，用來判斷部位破壞後封鎖哪一招。
    /// 關卡 1：aimed_single 4 輪×1 發、間隔 0.28 秒、傷害 15、不可封鎖；
    /// aimed_spread 3 輪×5 發、50°、傷害 15；radial_burst 3 輪×14 發、傷害 18。
    /// 關卡 2 用另一組資產（扇形 6 發、環狀 16 發），id 相同。
    /// </summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Boss Attack", fileName = "BossAttack")]
    public class BossAttackData : ScriptableObject
    {
        public string id = "aimed_single";
        public BossAttackPattern pattern = BossAttackPattern.AimedBurst;
        [Min(1)] public int waves = 4;
        [Min(1)] public int bulletsPerWave = 1;
        [Tooltip("扇形總角度（Spread 使用）。")]
        [Range(0f, 360f)] public float spreadAngle = 50f;
        [Min(0.01f)] public float waveInterval = 0.28f;
        [Min(0)] public int damage = 15;
        [Min(0.1f)] public float bulletSpeed = 8f;
        [Min(0.1f)] public float bulletLifetime = 4f;
        [Header("出招前蓄力（秒）")]
        [Min(0f)] public float windupMin = 0.4f;
        [Min(0f)] public float windupMax = 0.6f;
    }
}
