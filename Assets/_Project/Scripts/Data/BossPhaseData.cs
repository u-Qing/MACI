using UnityEngine;

namespace CyberInvasion
{
    /// <summary>Boss 階段（SDD §3.15）。P1 只有第一階段；第二階段（HP &lt; 50%）為 P2。</summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Boss Phase", fileName = "BossPhase")]
    public class BossPhaseData : ScriptableObject
    {
        [Tooltip("總 HP 比例低於這個值時進入此階段；第一階段填 1。")]
        [Range(0f, 1f)] public float hpThreshold = 1f;
        public BossAttackData[] attacks = new BossAttackData[0];
        [Tooltip("招式之間的間隔（秒）。")]
        [Min(0.1f)] public float attackInterval = 1.8f;
        [Min(0f)] public float moveSpeed = 1.2f;
        [Tooltip("第二階段 BGM（P2）。")]
        public AudioClip bgm;
    }
}
