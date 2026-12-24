using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>輪到哪一種技能。</summary>
    public enum SkillKind
    {
        SmallA,
        SmallB,
        Big
    }

    /// <summary>Boss 技能的順序與場地計算（FR-13，純函式，EditMode 測試）。</summary>
    public static class BossSkillRules
    {
        public const float FirstDelay = 4f;
        public const float Gap = 4f;
        public const float BigCooldown = 8f;
        public const float HalfHp = 0.5f;
        public const float ReviewHp = 0.25f;
        public const float ReviewDamage = 0.7f;

        /// <summary>循環順序：小 A → 小 B → 大。</summary>
        public static SkillKind Next(SkillKind last)
        {
            return last == SkillKind.SmallA ? SkillKind.SmallB : last == SkillKind.SmallB ? SkillKind.Big : SkillKind.SmallA;
        }

        /// <summary>HP 降到一半時用哪一招：大技能；上一次大技能結束不到 8 秒就先出小 A。</summary>
        /// <param name="sinceBig">上一次大技能結束後幾秒；沒用過時給很大的數。</param>
        public static SkillKind AtHalf(float sinceBig)
        {
            return sinceBig < BigCooldown ? SkillKind.SmallA : SkillKind.Big;
        }

        /// <summary>這次普攻要不要用專屬的遠距離招式。沒用過的優先；只剩一種原本的招式時輪流出。</summary>
        /// <param name="sharedLeft">原本的招式還有幾種沒被封鎖。</param>
        /// <param name="roll">0–1 的亂數。</param>
        public static bool UseFar(int sharedLeft, bool lastWasFar, bool farUsed, float roll)
        {
            if (sharedLeft <= 0)
            {
                return true;
            }

            if (lastWasFar)
            {
                return false;
            }

            if (sharedLeft == 1)
            {
                return true;
            }

            return roll < (farUsed ? 1f / (sharedLeft + 1) : 0.6f);
        }

        /// <summary>場地切成 columns × rows 格，左下角是第 0 格，往右再往上數。</summary>
        public static Rect Cell(Rect arena, int columns, int rows, int index)
        {
            float width = arena.width / columns;
            float height = arena.height / rows;
            return new Rect(arena.xMin + width * (index % columns), arena.yMin + height * (index / columns), width, height);
        }

        /// <summary>兩格共用一條邊。</summary>
        public static bool Adjacent(int a, int b, int columns)
        {
            int dx = Mathf.Abs(a % columns - b % columns);
            int dy = Mathf.Abs(a / columns - b / columns);
            return dx + dy == 1;
        }

        /// <summary>每個被刪的格子旁邊都有安全格。</summary>
        public static bool HasEscape(ICollection<int> deleted, int columns, int rows)
        {
            foreach (int cell in deleted)
            {
                bool escape = false;
                for (int other = 0; other < columns * rows && !escape; other++)
                {
                    escape = !deleted.Contains(other) && Adjacent(cell, other, columns);
                }

                if (!escape)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>抽出要刪除的格子；一定符合 HasEscape。</summary>
        public static List<int> PickCells(int columns, int rows, int count, Func<int, int> random)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var pool = new List<int>();
                for (int i = 0; i < columns * rows; i++)
                {
                    pool.Add(i);
                }

                var result = new List<int>();
                while (result.Count < count && pool.Count > 1)
                {
                    int index = random(pool.Count);
                    result.Add(pool[index]);
                    pool.RemoveAt(index);
                }

                if (HasEscape(result, columns, rows))
                {
                    return result;
                }
            }

            // 棋盤狀一定安全
            var checker = new List<int>();
            for (int i = 0; i < columns * rows && checker.Count < count; i++)
            {
                if ((i % columns + i / columns) % 2 == 0)
                {
                    checker.Add(i);
                }
            }

            return checker;
        }

        /// <summary>
        /// 點在圓的哪一半：0 = 朝向 angle 的那一半，1 = 另一半，-1 = 圓外。
        /// 剛好在切線上算第 0 半，站在圓心不動也一定有結果。
        /// </summary>
        public static int HalfOf(Vector2 center, float radius, float angle, Vector2 point)
        {
            Vector2 local = VectorUtil.Rotate(point - center, -angle);
            return local.magnitude > radius ? -1 : local.x >= 0f ? 0 : 1;
        }

        /// <summary>三張票中得兩票以上的區域；沒有多數時回傳 -1。</summary>
        public static int Majority(int a, int b, int c)
        {
            return a == b || a == c ? a : b == c ? b : -1;
        }

        /// <summary>橫向擴散：缺口中心，一定整個在場內。</summary>
        public static float GapCenter(float playerY, float offset, float gap, float min, float max)
        {
            float half = gap * 0.5f;
            return max - min <= gap ? (min + max) * 0.5f : Mathf.Clamp(playerY + offset, min + half, max - half);
        }

        /// <summary>橫向擴散：這個高度有沒有子彈。</summary>
        public static bool InGap(float y, float center, float gap)
        {
            return Mathf.Abs(y - center) < gap * 0.5f;
        }

        /// <summary>事件視界結束時射出幾發。</summary>
        public static int HorizonBullets(int eaten)
        {
            return Mathf.Clamp(8 + Mathf.Max(0, eaten), 8, 24);
        }

        /// <summary>沿折線走了 ratio（0–1）時的位置；points 每兩點一段，段與段可以不相連。</summary>
        public static Vector2 Along(IList<Vector2> points, float ratio)
        {
            float total = Length(points);
            float left = Mathf.Clamp01(ratio) * total;
            for (int i = 0; i + 1 < points.Count; i += 2)
            {
                float length = Vector2.Distance(points[i], points[i + 1]);
                if (left <= length || i + 3 >= points.Count)
                {
                    return Vector2.Lerp(points[i], points[i + 1], length > 0f ? left / length : 0f);
                }

                left -= length;
            }

            return points.Count > 0 ? points[0] : Vector2.zero;
        }

        public static float Length(IList<Vector2> points)
        {
            float total = 0f;
            for (int i = 0; i + 1 < points.Count; i += 2)
            {
                total += Vector2.Distance(points[i], points[i + 1]);
            }

            return total;
        }
    }
}
