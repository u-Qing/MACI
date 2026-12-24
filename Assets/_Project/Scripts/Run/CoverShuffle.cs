using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 隨機掩體（FR-10.20）：通關過的關卡，每次進關每一區拿掉 1–2 個掩體，和上一場拿掉的不同。
    /// 只拿掉、不移動也不新增，所以不會擋路，也不會和生成點重疊；掩體少於 2 個的區域不變。
    /// 第一次通關之前照地圖檔的位置，驗收案例不受影響。岔路與活動障礙物不參與。
    /// </summary>
    public static class CoverShuffle
    {
        private const int DailyStream = 7;
        private const float Margin = 2f;

        private static readonly Dictionary<string, List<int>> Last = new Dictionary<string, List<int>>();

        /// <summary>這一區要拿掉幾個：三分之一，至少 1、最多 2；少於 2 個掩體時不拿。</summary>
        public static int RemoveCount(int covers)
        {
            return covers < 2 ? 0 : Mathf.Clamp(covers / 3, 1, 2);
        }

        /// <summary>抽出要拿掉的編號：不重複，而且盡量不選上一場拿掉的。</summary>
        /// <param name="previous">上一場拿掉的編號；沒有時為 null。</param>
        /// <param name="random">傳入 n，回傳 0 到 n−1 的亂數。</param>
        public static List<int> Pick(int covers, ICollection<int> previous, Func<int, int> random)
        {
            var fresh = new List<int>();
            var used = new List<int>();
            for (int i = 0; i < covers; i++)
            {
                (previous != null && previous.Contains(i) ? used : fresh).Add(i);
            }

            var result = new List<int>();
            for (int left = RemoveCount(covers); left > 0; left--)
            {
                List<int> pool = fresh.Count > 0 ? fresh : used;
                int k = random(pool.Count);
                result.Add(pool[k]);
                pool.RemoveAt(k);
            }

            return result;
        }

        /// <summary>關卡開始時由 LevelManager 呼叫，回傳拿掉的數量。</summary>
        public static int Apply(LevelData level, SaveData save, IList<Sector> sectors)
        {
            if (!Extras.CoverShuffle || !Extras.Active || ArenaMode.Active || level == null || save == null || !save.HasCleared(level.levelId))
            {
                return 0;
            }

            GameObject root = GameObject.Find("Level" + level.levelNumber + "_Map/Covers");
            if (root == null)
            {
                return 0;
            }

            Func<int, int> random = DailyChallenge.Active ? DailyChallenge.Random(DailyStream) : max => UnityEngine.Random.Range(0, max);
            Sprite mark = Resources.Load<Sprite>("Fx/cover_mark");
            int removed = 0;
            for (int s = 0; s < sectors.Count; s++)
            {
                var covers = new List<Transform>();
                foreach (Transform cover in root.transform)
                {
                    if (Contains(sectors[s], cover.position))
                    {
                        covers.Add(cover);
                    }
                }

                string key = level.levelId + "/" + s;
                List<int> previous = null;
                if (!DailyChallenge.Active)
                {
                    Last.TryGetValue(key, out previous);
                }

                List<int> picked = Pick(covers.Count, previous, random);
                if (!DailyChallenge.Active)
                {
                    Last[key] = picked;
                }

                foreach (int index in picked)
                {
                    Remove(covers[index], root.transform, mark);
                    removed++;
                }
            }

            Debug.Log("[Cover] 這一場拿掉 " + removed + " 個掩體");
            return removed;
        }

        private static bool Contains(Sector sector, Vector2 position)
        {
            var box = sector.GetComponent<BoxCollider2D>();
            if (box == null)
            {
                return false;
            }

            Vector2 offset = position - (Vector2)sector.transform.position - box.offset;
            return Mathf.Abs(offset.x) <= box.size.x * 0.5f + Margin && Mathf.Abs(offset.y) <= box.size.y * 0.5f + Margin;
        }

        /// <summary>隱藏掩體，地上留下底座的痕跡；沒有圖片時只隱藏。</summary>
        private static void Remove(Transform cover, Transform root, Sprite mark)
        {
            cover.gameObject.SetActive(false);
            if (mark == null)
            {
                return;
            }

            var go = new GameObject("CoverMark");
            go.transform.SetParent(root.parent, false);
            go.transform.position = cover.position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = mark;
            renderer.sortingOrder = -30;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Last.Clear();
        }
    }
}
