using UnityEngine;

namespace CyberInvasion
{
    /// <summary>Boss 破壞部位（SDD §3.15）：HP 200，破壞後硬直 1.5 秒並封鎖 blockedAttack。</summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Body Part", fileName = "BodyPart")]
    public class BodyPartData : ScriptableObject
    {
        public string partId = "part";
        public string displayName = "部位";
        [Min(1)] public int maxHp = 200;
        [Tooltip("破壞後封鎖的招式 id；空白表示不封鎖。")]
        public string blockedAttack = string.Empty;
        [Min(0f)] public float staggerDuration = 1.5f;
    }
}
