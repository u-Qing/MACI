using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 近戰與範圍技能的命中判定。規則和原本的衝擊波相同：同一隻 Boss 只算一次，範圍內有沒壞的部位就打最近的部位，否則打本體。
    /// 近戰另外會被正面的盾擋下：盾比怪物近就只打到盾。
    /// </summary>
    internal static class KitHits
    {
        private static readonly Dictionary<BossController, float> BossDistance = new Dictionary<BossController, float>();
        private static readonly Dictionary<BossController, IDamageable> BossTarget = new Dictionary<BossController, IDamageable>();
        private static readonly Dictionary<EnemyBase, float> EnemyDistance = new Dictionary<EnemyBase, float>();
        private static readonly Dictionary<EnemyBase, float> Guarded = new Dictionary<EnemyBase, float>();

        /// <summary>圓形範圍內的目標；盾擋不住。</summary>
        public static void Circle(Vector2 center, float radius, List<IDamageable> result)
        {
            Collect(center, Vector2.right, radius, 360f, false, result);
        }

        /// <summary>扇形範圍內的目標，會被盾擋下。</summary>
        /// <param name="angle">總角度；360 是一整圈。</param>
        public static void Arc(Vector2 center, Vector2 direction, float radius, float angle, List<IDamageable> result)
        {
            Collect(center, direction, radius, angle, true, result);
        }

        private static void Collect(Vector2 center, Vector2 direction, float radius, float angle, bool blockable, List<IDamageable> result)
        {
            result.Clear();
            BossDistance.Clear();
            BossTarget.Clear();
            EnemyDistance.Clear();
            Guarded.Clear();
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, radius, GameLayers.Mask(GameLayers.Enemy)))
            {
                if (hit == null)
                {
                    continue;
                }

                Vector2 offset = hit.ClosestPoint(center) - center;
                Vector2 middle = (Vector2)hit.bounds.center - center;
                if (!KitRules.InArc(offset, direction, radius, angle) && Vector2.Angle(direction, middle) > angle * 0.5f)
                {
                    continue;
                }

                float distance = offset.magnitude;
                var shield = hit.GetComponentInParent<ShieldBlocker>();
                if (shield != null)
                {
                    AddShield(shield, distance, blockable, result);
                    continue;
                }

                var part = hit.GetComponentInParent<BodyPart>();
                if (part != null && part.Boss != null)
                {
                    AddPart(part, distance);
                    continue;
                }

                var boss = hit.GetComponentInParent<BossController>();
                if (boss != null)
                {
                    if (!BossTarget.ContainsKey(boss))
                    {
                        BossTarget[boss] = boss;
                    }

                    continue;
                }

                var target = hit.GetComponentInParent<IDamageable>();
                if (target == null || target is PlayerController || result.Contains(target))
                {
                    continue;
                }

                result.Add(target);
                var enemy = target as EnemyBase;
                if (enemy != null)
                {
                    EnemyDistance[enemy] = distance;
                }
            }

            foreach (KeyValuePair<EnemyBase, float> guard in Guarded)
            {
                float distance;
                if (EnemyDistance.TryGetValue(guard.Key, out distance) && guard.Value < distance)
                {
                    result.Remove(guard.Key);
                }
            }

            foreach (IDamageable target in BossTarget.Values)
            {
                result.Add(target);
            }
        }

        private static void AddShield(ShieldBlocker shield, float distance, bool blockable, List<IDamageable> result)
        {
            if (!shield.IsUp || result.Contains(shield))
            {
                return;
            }

            var owner = shield.GetComponentInParent<EnemyBase>();
            if (owner == null && !blockable)
            {
                return; // Boss 的整圈護盾不受範圍技能影響
            }

            result.Add(shield);
            if (owner != null && blockable)
            {
                Guarded[owner] = distance;
            }
        }

        private static void AddPart(BodyPart part, float distance)
        {
            if (!part.IsAlive)
            {
                return;
            }

            float best;
            if (!BossDistance.TryGetValue(part.Boss, out best) || distance < best)
            {
                BossDistance[part.Boss] = distance;
                BossTarget[part.Boss] = part;
            }
        }

        /// <summary>目標邊緣到 from 的距離。</summary>
        public static float Distance(IDamageable target, Vector2 from)
        {
            var component = target as Component;
            if (component == null)
            {
                return float.MaxValue;
            }

            var shape = component.GetComponent<Collider2D>();
            return shape != null && shape.enabled ? Vector2.Distance(shape.ClosestPoint(from), from)
                : Vector2.Distance(component.transform.position, from);
        }

        public static Vector2 PositionOf(IDamageable target)
        {
            var component = target as Component;
            return component != null ? (Vector2)component.transform.position : Vector2.zero;
        }

        /// <summary>目標還在場上而且活著；被銷毀的物件也算不在。</summary>
        public static bool Alive(IDamageable target)
        {
            var component = target as Component;
            return component != null && target.IsAlive;
        }

        /// <summary>目標剩下的 HP 比例；部位以 Boss 的總 HP 計算。</summary>
        public static float HpRatio(IDamageable target)
        {
            var enemy = target as EnemyBase;
            if (enemy != null)
            {
                return (float)enemy.Hp / Mathf.Max(1, enemy.MaxHp);
            }

            var part = target as BodyPart;
            BossController boss = part != null ? part.Boss : target as BossController;
            return boss != null ? (float)boss.Hp / Mathf.Max(1, boss.MaxHp) : 1f;
        }

        public static bool IsBoss(IDamageable target)
        {
            return target is BodyPart || target is BossController;
        }
    }
}
