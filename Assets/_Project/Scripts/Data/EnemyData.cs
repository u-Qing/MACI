using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 怪物數值（SDD §3.15）。預設值依 SRS §3：一般怪近戰 HP 30、遠程 HP 20、接觸傷害 8、彈幕 5；
    /// 受擊硬直 0.2 秒、硬直冷卻 1.0 秒。Boss 也用這份資料（HP 1500／1500／1800／2100／2700、掉落核心 20）。
    /// 行為由 prefab 上的行為元件（Chase、KeepDistance、RangedShoot）決定。
    /// </summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Enemy Data", fileName = "EnemyData")]
    public class EnemyData : ScriptableObject
    {
        public string id = "enemy";
        public string displayName = "怪物";

        [Header("基本")]
        [Min(1)] public int maxHp = 30;
        [Min(0f)] public float moveSpeed = 2.5f;
        [Min(0)] public int contactDamage = 8;

        [Header("遠程（RangedShoot、KeepDistance 使用）")]
        [Min(0)] public int bulletDamage = 5;
        [Min(0.1f)] public float bulletSpeed = 7f;
        [Min(0.1f)] public float fireInterval = 1.5f;
        [Min(0f)] public float attackRange = 9f;
        [Min(0f)] public float keepDistanceMin = 4f;
        [Min(0f)] public float keepDistanceMax = 7f;

        [Header("特化／菁英能力（P2：衝刺、陷阱、雷射、自爆…的共用數值）")]
        [Min(0)] public int abilityDamage = 10;
        [Min(0.1f)] public float abilityCooldown = 4f;
        [Tooltip("出手前的預兆時間（秒）。")]
        [Min(0f)] public float abilityWindup = 0.5f;
        [Tooltip("效果持續時間（秒）：定身、反向操作、危害區…")]
        [Min(0f)] public float abilityDuration = 1f;
        [Min(0f)] public float abilityRange = 6f;

        [Header("掉落高能核心（FR-3.4：普通怪 1–2、特化／菁英 5、Boss 20）")]
        [Min(0)] public int coreDropMin = 1;
        [Min(0)] public int coreDropMax = 2;

        [Header("受擊（Boss 不會進入 Hurt）")]
        [Min(0f)] public float hurtDuration = 0.2f;
        [Min(0f)] public float hurtCooldown = 1f;
    }
}
