using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>地圖動態光效的座標（Resources/CityN/lights.json）：100 = 1 單位、y 往下，和設計稿相同。</summary>
    [Serializable]
    public sealed class MapLightData
    {
        /// <summary>範圍（單位）與這一區的城市色調。</summary>
        [Serializable]
        public sealed class Zone
        {
            public float left;
            public float top;
            public float right;
            public float bottom;
            public Color tint;
        }

        [Serializable]
        public sealed class Shape
        {
            public string name;
            public float[] v;
        }

        public Zone[] zones = new Zone[0];
        public Shape[] shapes = new Shape[0];

        public static MapLightData Parse(string json)
        {
            return JsonUtility.FromJson<MapLightData>(json);
        }

        /// <summary>同名的全部圖形，依檔案順序。</summary>
        public float[][] All(string name)
        {
            int count = 0;
            foreach (Shape shape in shapes)
            {
                count += shape.name == name ? 1 : 0;
            }

            var result = new float[count][];
            count = 0;
            foreach (Shape shape in shapes)
            {
                if (shape.name == name)
                {
                    result[count++] = shape.v;
                }
            }

            return result;
        }
    }
}
