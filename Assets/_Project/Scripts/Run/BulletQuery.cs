using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>找出飛行中的敵方子彈。子彈沒有碰撞體，不能用 Physics2D 查，所以由 Projectile 自己登記；可以每幀呼叫。</summary>
    public static class BulletQuery
    {
        public static void Collect(List<Projectile> result)
        {
            result.Clear();
            foreach (Projectile bullet in Projectile.Hostile)
            {
                if (bullet != null && bullet.IsFlying)
                {
                    result.Add(bullet);
                }
            }
        }

        /// <summary>清掉範圍內的敵方子彈，回傳數量。</summary>
        public static int Purge(Vector2 center, float radius)
        {
            var bullets = new List<Projectile>();
            Collect(bullets);
            int count = SkillTarget.Purge(center, radius); // fork 炸彈也算子彈
            foreach (Projectile bullet in bullets)
            {
                if (((Vector2)bullet.transform.position - center).sqrMagnitude <= radius * radius)
                {
                    bullet.Despawn();
                    count++;
                }
            }

            return count;
        }
    }
}
