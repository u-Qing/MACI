using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>正在蓄力的行為；EnemyVisual 會換成蓄力臉提醒玩家。</summary>
    public interface IChargeCue
    {
        bool IsCharging { get; }
    }

    /// <summary>特化／菁英能力共用的小方法。</summary>
    public static class EnemyTools
    {
        private static readonly EnemyBase[] None = new EnemyBase[0];

        /// <summary>目前區域場上的怪物；不在關卡中（Sandbox）時為空。</summary>
        public static IReadOnlyList<EnemyBase> SectorEnemies
        {
            get
            {
                Sector sector = LevelManager.Instance != null ? LevelManager.Instance.CurrentSector : null;
                return sector != null ? sector.Enemies : None;
            }
        }

        /// <summary>以圓形範圍傷害玩家，回傳實際扣血。</summary>
        public static int HitPlayer(Vector2 center, float radius, int damage, DamageSource source)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null || !player.IsAlive ||
                ((Vector2)player.transform.position - center).sqrMagnitude > radius * radius)
            {
                return 0;
            }

            return CombatSystem.ApplyDamage(player, damage, source);
        }

        /// <summary>瞬間移動怪物，剛體與物件一起更新。</summary>
        public static void Teleport(EnemyBase enemy, Vector2 position)
        {
            var body = enemy.GetComponent<Rigidbody2D>();
            body.position = position;
            enemy.transform.position = new Vector3(position.x, position.y, enemy.transform.position.z);
        }

        /// <summary>點到線段的最短距離（雷射命中判定）。</summary>
        public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSq = ab.sqrMagnitude;
            float t = lengthSq < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSq);
            return Vector2.Distance(point, a + ab * t);
        }

        /// <summary>把方向對齊到 8 方位（過擬合幻影只會走固定角度）。</summary>
        public static Vector2 SnapToEight(Vector2 direction)
        {
            float angle = Mathf.Round(VectorUtil.Angle(direction) / 45f) * 45f;
            return VectorUtil.Rotate(Vector2.right, angle);
        }
    }
}
