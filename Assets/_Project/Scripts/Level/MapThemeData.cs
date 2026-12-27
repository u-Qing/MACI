using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 主題地圖資料（Data/Maps/levelN_theme.json）：場地切塊、掩體種類、破洞形狀與北側邊界。
    /// 座標都是世界單位（y 往上）；掩體是地圖文字檔的欄與列。建立地圖時由 MapBuilder 讀取。
    /// </summary>
    [Serializable]
    public sealed class MapThemeData
    {
        [Serializable]
        public sealed class Chunk
        {
            public string file;
            public float x;
            public float y;
        }

        [Serializable]
        public sealed class Cover
        {
            public int x;
            public int y;
            public string type;
            public bool flip;
        }

        [Serializable]
        public sealed class Pit
        {
            /// <summary>x、y 交錯排列的頂點。</summary>
            public float[] points;

            public Vector2[] Path()
            {
                var path = new Vector2[points.Length / 2];
                for (int i = 0; i < path.Length; i++)
                {
                    path[i] = new Vector2(points[i * 2], points[i * 2 + 1]);
                }

                return path;
            }

            /// <summary>點是否在洞裡（射線法）。</summary>
            public bool Contains(Vector2 point)
            {
                Vector2[] path = Path();
                bool inside = false;
                for (int i = 0, j = path.Length - 1; i < path.Length; j = i++)
                {
                    if (path[i].y > point.y != path[j].y > point.y &&
                        point.x < (path[j].x - path[i].x) * (point.y - path[i].y) / (path[j].y - path[i].y) + path[i].x)
                    {
                        inside = !inside;
                    }
                }

                return inside;
            }
        }

        [Serializable]
        public sealed class North
        {
            public float left;
            public float right;
            public float top;
            public float bottom;
        }

        public Chunk[] chunks = new Chunk[0];
        public Cover[] covers = new Cover[0];
        public Pit[] pits = new Pit[0];
        public North[] north = new North[0];

        public static MapThemeData Parse(string json)
        {
            return JsonUtility.FromJson<MapThemeData>(json);
        }

        public Cover CoverAt(int x, int y)
        {
            foreach (Cover cover in covers)
            {
                if (cover.x == x && cover.y == y)
                {
                    return cover;
                }
            }

            return null;
        }
    }
}
