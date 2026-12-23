using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>護衛：站到最近的遠程怪前面幫忙擋子彈；沒有隊友需要保護時改為追擊玩家。防火牆穿透者使用。</summary>
    public class GuardBehaviour : EnemyBehaviour
    {
        [SerializeField, Min(0.5f)] private float guardDistance = 1.6f;

        public override void TickBehaviour(float deltaTime)
        {
            Vector2 toTarget;
            if (!TryGetToTarget(out toTarget))
            {
                Owner.SetDesiredVelocity(Vector2.zero);
                return;
            }

            Vector2 player = Owner.Position + toTarget;
            Vector2 goal = player;
            EnemyBase ally = FindAlly();
            if (ally != null && toTarget.magnitude > Data.abilityRange)
            {
                Vector2 toPlayer = VectorUtil.SafeNormalize(player - ally.Position, Vector2.down);
                goal = ally.Position + toPlayer * guardDistance;
            }

            Vector2 delta = goal - Owner.Position;
            if (delta.magnitude < 0.25f)
            {
                Owner.SetDesiredVelocity(Vector2.zero);
                return;
            }

            Owner.SetDesiredVelocity(Steering.Around(Owner.Position, delta, delta.magnitude, GetHashCode()) * Data.moveSpeed);
        }

        private EnemyBase FindAlly()
        {
            EnemyBase best = null;
            float bestDistance = float.MaxValue;
            IReadOnlyList<EnemyBase> enemies = EnemyTools.SectorEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase enemy = enemies[i];
                if (enemy == null || enemy == Owner || !enemy.IsAlive || enemy.GetComponent<RangedShootBehaviour>() == null)
                {
                    continue;
                }

                float distance = (enemy.Position - Owner.Position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = enemy;
                }
            }

            return best;
        }
    }
}
