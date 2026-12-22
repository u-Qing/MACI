using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 玩家數值（SDD §3.15）。預設值依 SRS v5.2 §3 參數表；執行期不寫回。
    /// moveSpeed、dodgeSpeed、子彈速度與壽命是 SRS 沒有規定的手感數值，可自行調整。
    /// </summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Player Stats", fileName = "PlayerStats")]
    public class PlayerStats : ScriptableObject
    {
        [Header("生命")]
        [Min(1)] public int maxHp = 100;

        [Header("移動")]
        [Min(0f)] public float moveSpeed = 5f;

        [Header("射擊：每發 10、每秒 4 發")]
        [Min(0)] public int bulletDamage = 10;
        [Min(0.1f)] public float fireRate = 4f;
        [Min(0.1f)] public float bulletSpeed = 18f;
        [Min(0.1f)] public float bulletLifetime = 0.7f;

        [Header("閃避：無敵 0.3 秒、冷卻 1.0 秒")]
        [Min(0.05f)] public float dodgeDuration = 0.3f;
        [Min(0f)] public float dodgeSpeed = 12f;
        [Min(0f)] public float dodgeCooldown = 1f;

        [Header("受擊：硬直 0.2 秒、受擊無敵 0.5 秒（含硬直）")]
        [Min(0f)] public float hurtDuration = 0.2f;
        [Min(0f)] public float hitInvincibleTime = 0.5f;
    }
}
