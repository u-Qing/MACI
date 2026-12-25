using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 怪物行為元件的基底（SDD §3.4）。和 EnemyBase 放在同一個物件上，
    /// EnemyBase 只在 Active 狀態時每幀呼叫 TickBehaviour；Hurt、Spawn、Die 時不會執行。
    /// 移動類行為每幀呼叫 Owner.SetDesiredVelocity；一隻怪物只放一個移動類行為。
    /// </summary>
    [RequireComponent(typeof(EnemyBase))]
    public abstract class EnemyBehaviour : MonoBehaviour
    {
        protected EnemyBase Owner { get; private set; }

        protected EnemyData Data
        {
            get { return Owner.Data; }
        }

        internal void Bind(EnemyBase owner)
        {
            Owner = owner;
            OnBind();
        }

        protected virtual void OnBind()
        {
        }

        public abstract void TickBehaviour(float deltaTime);

        /// <summary>到玩家的向量；沒有玩家時回傳 false。幻影的分身在場上時，改成到分身的向量。</summary>
        protected bool TryGetToTarget(out Vector2 toTarget)
        {
            PlayerController target = Owner.Target;
            if (target == null)
            {
                toTarget = Vector2.zero;
                return false;
            }

            toTarget = (Lure.Active ? Lure.Position : (Vector2)target.transform.position) - Owner.Position;
            return true;
        }
    }
}
