using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>找出飛行中的敵方子彈。子彈沒有碰撞體，不能用 Physics2D 查；只在閃避與施放技能的瞬間呼叫，不每幀執行。</summary>
    public static class BulletQuery
    {
        public static void Collect(List<Projectile> result)
        {
            result.Clear();
            foreach (Projectile bullet in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (bullet.IsFlying && bullet.gameObject.layer == GameLayers.EnemyBullet)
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
