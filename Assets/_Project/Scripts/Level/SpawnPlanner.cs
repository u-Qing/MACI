using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 生成防重疊（FR-1.6、規格補充 F、TC-LVL-03）：從期望位置開始，一圈一圈往外找空位。
    /// 同時檢查 Physics2D.OverlapCircle 與「這一波已決定的位置」，
    /// 因為同一幀剛生成的碰撞體還不一定偵測得到。
    /// </summary>
    public static class SpawnPlanner
    {
        public const int DefaultMaxRings = 6;

        /// <summary>生成時要避開的圖層：玩家、怪物、牆。</summary>
        public static int BlockingMask
        {
            get { return GameLayers.Mask(GameLayers.Player) | GameLayers.Mask(GameLayers.Enemy) | GameLayers.Mask(GameLayers.Environment); }
        }

        /// <summary>找一個空位並加入 reserved；找不到時退回期望位置。</summary>
        public static Vector2 FindFreePosition(Vector2 desired, float radius, List<Vector2> reserved, int blockingMask,
            int maxRings = DefaultMaxRings)
        {
            float step = Mathf.Max(0.1f, radius * 2.2f);
            for (int ring = 0; ring <= maxRings; ring++)
            {
                int count = CandidateCount(ring);
                for (int i = 0; i < count; i++)
                {
                    Vector2 candidate = Candidate(desired, ring, i, step);
                    if (IsReserved(candidate, radius, reserved))
                    {
                        continue;
                    }

                    if (Physics2D.OverlapCircle(candidate, radius, blockingMask) != null)
                    {
                        continue;
                    }

                    reserved.Add(candidate);
                    return candidate;
                }
            }

            reserved.Add(desired);
            return desired;
        }

        /// <summary>第 ring 圈的候選點數：中心 1 個，之後每圈 8×ring 個。</summary>
        public static int CandidateCount(int ring)
        {
            return ring <= 0 ? 1 : ring * 8;
        }

        /// <summary>第 ring 圈第 index 個候選點；每圈角度錯開，避免排成直線。</summary>
        public static Vector2 Candidate(Vector2 center, int ring, int index, float step)
        {
            if (ring <= 0)
            {
                return center;
            }

            int count = CandidateCount(ring);
            float angle = 360f * index / count + ring * 11f;
            return center + VectorUtil.Rotate(Vector2.right, angle) * (ring * step);
        }

        /// <summary>和已決定的位置距離小於兩個半徑就算重疊。</summary>
        public static bool IsReserved(Vector2 point, float radius, IList<Vector2> reserved)
        {
            if (reserved == null)
            {
                return false;
            }

            float minDistance = radius * 2f;
            float minSq = minDistance * minDistance;
            for (int i = 0; i < reserved.Count; i++)
            {
                if ((reserved[i] - point).sqrMagnitude < minSq)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
