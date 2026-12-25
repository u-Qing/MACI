using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>世界地圖上的一關：代表色、放大範圍、可點範圍、名牌、鎖頭、入口與路線。座標是 2560×1440 的地圖座標，左上角為原點，y 往下。</summary>
    public sealed class WorldMapSite
    {
        public string Color;
        public Rect Focus;
        public Rect Hit;
        public Vector2 Label;
        public Vector2 Lock;
        public Vector2 Entry;
        public Vector2[] Path;
    }

    /// <summary>
    /// 世界地圖的座標表與純計算（EditMode 測試 WorldMapTests）。
    /// 座標表由 art_source/worldmap/gen_cs.py 產生；改圖後要重新產生，不要手改。
    /// </summary>
    public static class WorldMapLayout
    {
        public const float Width = 2560f;
        public const float Height = 1440f;

        /// <summary>依關卡編號排列，第 1 關在索引 0。</summary>
        public static readonly WorldMapSite[] Sites =
        {
            new WorldMapSite
            {
                Color = "#C79BFFFF",
                Focus = new Rect(0f, 570f, 900f, 370f),
                Hit = new Rect(0f, 700f, 840f, 235f),
                Label = new Vector2(60f, 590f),
                Lock = new Vector2(560f, 690f),
                Entry = new Vector2(130f, 880f),
                Path = new[] { new Vector2(-840f, 880f), new Vector2(330f, 880f), new Vector2(450f, 740f), new Vector2(880f, 740f) }
            },
            new WorldMapSite
            {
                Color = "#3DFFD8FF",
                Focus = new Rect(850f, 440f, 700f, 500f),
                Hit = new Rect(860f, 512f, 620f, 420f),
                Label = new Vector2(1130f, 470f),
                Lock = new Vector2(1160f, 800f),
                Entry = new Vector2(935f, 740f),
                Path = new[] { new Vector2(880f, 740f), new Vector2(1260f, 740f), new Vector2(1260f, 860f), new Vector2(1540f, 860f) }
            },
            new WorldMapSite
            {
                Color = "#FF5AD0FF",
                Focus = new Rect(1530f, 320f, 730f, 620f),
                Hit = new Rect(1540f, 336f, 350f, 596f),
                Label = new Vector2(1890f, 610f),
                Lock = new Vector2(1700f, 620f),
                Entry = new Vector2(1700f, 860f),
                Path = new[] { new Vector2(1540f, 860f), new Vector2(1700f, 860f), new Vector2(1700f, 330f) }
            },
            new WorldMapSite
            {
                Color = "#8FF0FFFF",
                Focus = new Rect(930f, 10f, 1150f, 325f),
                Hit = new Rect(940f, 20f, 1130f, 310f),
                Label = new Vector2(1230f, 218f),
                Lock = new Vector2(1640f, 185f),
                Entry = new Vector2(1800f, 255f),
                Path = new[] { new Vector2(1700f, 330f), new Vector2(1700f, 255f), new Vector2(1960f, 255f), new Vector2(1960f, 140f), new Vector2(1225f, 140f) }
            },
            new WorldMapSite
            {
                Color = "#FFC72EFF",
                Focus = new Rect(785f, 975f, 1245f, 450f),
                Hit = new Rect(790f, 985f, 1000f, 435f),
                Label = new Vector2(1660f, 1000f),
                Lock = new Vector2(1260f, 1180f),
                Entry = new Vector2(1080f, 1275f),
                Path = new[] { new Vector2(1080f, 1300f), new Vector2(1080f, 1150f), new Vector2(1460f, 1150f), new Vector2(1460f, 1290f) }
            }
        };

        /// <summary>每張圖（Resources/WorldMap）在地圖上的位置與大小。</summary>
        public static readonly Dictionary<string, Rect> Layers = new Dictionary<string, Rect>
        {
            { "base_l", new Rect(-800f, 0f, 2400f, 1440f) },
            { "base_r", new Rect(1600f, 0f, 2400f, 1440f) },
            { "lv1_on", new Rect(-842f, 692f, 1724f, 248f) },
            { "lv1_off", new Rect(-842f, 692f, 1724f, 248f) },
            { "line1", new Rect(-842f, 729f, 1736f, 164f) },
            { "now1", new Rect(108f, 704f, 720f, 200f) },
            { "done1", new Rect(108f, 704f, 720f, 200f) },
            { "vein1", new Rect(191f, 791f, 720f, 260f) },
            { "lv2_on", new Rect(845f, 439f, 708f, 500f) },
            { "lv2_off", new Rect(845f, 439f, 708f, 500f) },
            { "line2", new Rect(869f, 729f, 684f, 144f) },
            { "now2", new Rect(913f, 718f, 536f, 180f) },
            { "done2", new Rect(913f, 718f, 536f, 180f) },
            { "vein2", new Rect(951f, 881f, 460f, 120f) },
            { "lv3_on", new Rect(1535f, 331f, 356f, 608f) },
            { "lv3_off", new Rect(1535f, 331f, 356f, 608f) },
            { "line3", new Rect(1529f, 319f, 184f, 552f) },
            { "now3", new Rect(1664f, 354f, 72f, 528f) },
            { "done3", new Rect(1664f, 354f, 72f, 528f) },
            { "vein3", new Rect(1471f, 491f, 384f, 508f) },
            { "lv4_on", new Rect(933f, 18f, 1144f, 320f) },
            { "lv4_off", new Rect(933f, 18f, 1144f, 320f) },
            { "line4", new Rect(1214f, 129f, 760f, 212f) },
            { "now4", new Rect(1254f, 104f, 728f, 176f) },
            { "done4", new Rect(1254f, 104f, 728f, 176f) },
            { "vein4", new Rect(1770f, 176f, 300f, 476f) },
            { "lv5_on", new Rect(783f, 978f, 1016f, 444f) },
            { "lv5_off", new Rect(783f, 978f, 1016f, 444f) },
            { "line5", new Rect(1069f, 1139f, 404f, 172f) },
            { "now5", new Rect(1058f, 1128f, 440f, 188f) },
            { "done5", new Rect(1058f, 1128f, 440f, 188f) },
            { "beam", new Rect(0f, 0f, 56f, 16f) },
            { "lock", new Rect(0f, 0f, 96f, 96f) },
            { "arrow", new Rect(0f, 0f, 60f, 72f) },
            { "ring", new Rect(0f, 0f, 96f, 96f) },
            { "plate", new Rect(0f, 0f, 360f, 76f) },
            { "dot", new Rect(0f, 0f, 16f, 16f) }
        };

        /// <summary>讓 focus 剛好放進畫面上的 region（以畫面中央為原點、y 往上），求地圖的縮放與位置。</summary>
        public static void Frame(Rect focus, Vector2 regionCenter, Vector2 regionSize, float maxScale, out float scale, out Vector2 position)
        {
            scale = Mathf.Min(maxScale, Mathf.Min(regionSize.x / focus.width, regionSize.y / focus.height));
            position = regionCenter - scale * ToLocal(focus.center);
        }

        /// <summary>地圖座標換成以地圖中央為原點、y 往上的座標。</summary>
        public static Vector2 ToLocal(Vector2 point)
        {
            return new Vector2(point.x - Width * 0.5f, Height * 0.5f - point.y);
        }

        public static float Length(Vector2[] path)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++)
            {
                total += Vector2.Distance(path[i - 1], path[i]);
            }

            return total;
        }

        /// <summary>沿路線走 distance 後的位置；超過終點就停在終點。</summary>
        public static Vector2 PointAt(Vector2[] path, float distance)
        {
            for (int i = 1; i < path.Length; i++)
            {
                float step = Vector2.Distance(path[i - 1], path[i]);
                if (distance <= step)
                {
                    return step > 0f ? Vector2.Lerp(path[i - 1], path[i], distance / step) : path[i];
                }

                distance -= step;
            }

            return path[path.Length - 1];
        }
    }
}
