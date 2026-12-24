using System;

namespace CyberInvasion
{
    /// <summary>
    /// 傷害流程的唯一入口（SDD §3.2）。所有子彈、接觸傷害、技能都呼叫 ApplyDamage。
    /// 目標是玩家且實際扣血 &gt; 0 時觸發 PlayerDamaged；RankSystem（T14）訂閱它記錄受傷量，
    /// 護盾吸收的部分不算（TC-RNK-07）。
    /// </summary>
    public static class CombatSystem
    {
        /// <summary>玩家實際扣血時觸發，參數為扣除量。</summary>
        public static event Action<int> PlayerDamaged;

        /// <summary>任何目標實際扣血時觸發（之後的命中特效、傷害數字可用）。</summary>
        public static event Action<IDamageable, int> DamageApplied;

        /// <summary>玩家這一場最後一次實際扣血的來源（失敗提示用，FR-10.18）；LevelManager 在關卡開始時清空。</summary>
        public static DamageSource LastHit { get; set; }

        /// <param name="source">是誰、用什麼方式造成的；只有打到玩家時會記錄。</param>
        public static int ApplyDamage(IDamageable target, int amount, DamageSource source = default(DamageSource))
        {
            if (target == null || amount <= 0)
            {
                return 0;
            }

            // 已被銷毀的 Unity 物件
            var unityObject = target as UnityEngine.Object;
            if (!ReferenceEquals(unityObject, null) && unityObject == null)
            {
                return 0;
            }

            if (!target.IsAlive)
            {
                return 0;
            }

            int dealt = target.TakeDamage(amount);
            if (dealt <= 0)
            {
                return 0;
            }

            if (DamageApplied != null)
            {
                DamageApplied(target, dealt);
            }

            if (target is PlayerController)
            {
                LastHit = source;
                if (PlayerDamaged != null)
                {
                    PlayerDamaged(dealt);
                }
            }

            return dealt;
        }
    }
}
