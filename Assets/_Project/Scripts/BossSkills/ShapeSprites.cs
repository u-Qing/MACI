using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>程式產生的實心圖形（直徑或邊長 1 單位、白色）：圓、圓環、扇形、方塊。沒有美術圖時地面預告用這些。</summary>
    public static class ShapeSprites
    {
        private const int Size = 256;
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Sprite _box;

        public static Sprite Box
        {
            get
            {
                if (_box == null)
                {
                    Texture2D texture = Texture2D.whiteTexture;
                    _box = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
                }

                return _box;
            }
        }

        public static Sprite Circle
        {
            get { return Sector(0f, 360f); }
        }

        /// <param name="innerRatio">內圈半徑佔外圈的比例，0 為實心。</param>
        /// <param name="arc">角度，以右方（0°）為中心；360 為整圈。</param>
        public static Sprite Sector(float innerRatio, float arc)
        {
            int inner = Mathf.RoundToInt(Mathf.Clamp01(innerRatio) * 100f);
            int degrees = Mathf.RoundToInt(Mathf.Clamp(arc, 1f, 360f));
            string key = inner + "/" + degrees;
            Sprite sprite;
            if (!Cache.TryGetValue(key, out sprite) || sprite == null)
            {
                sprite = Create(inner / 100f, degrees);
                Cache[key] = sprite;
            }

            return sprite;
        }

        private static Sprite Create(float innerRatio, float arc)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            float center = (Size - 1) * 0.5f;
            float outer = Size * 0.5f - 1f;
            float inner = outer * innerRatio;
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(outer - distance);
                    if (inner > 0f)
                    {
                        alpha = Mathf.Min(alpha, Mathf.Clamp01(distance - inner));
                    }

                    float edge = Mathf.Min(outer - distance, inner > 0f ? distance - inner : float.MaxValue);
                    if (arc < 360f)
                    {
                        float side = (arc * 0.5f - Mathf.Abs(Mathf.Atan2(dy, dx)) * Mathf.Rad2Deg) * Mathf.Deg2Rad * distance;
                        alpha = Mathf.Min(alpha, Mathf.Clamp01(side));
                        edge = Mathf.Min(edge, side);
                    }

                    // 邊緣較亮，範圍的界線才看得清楚
                    float body = edge < 5f ? 1f : 0.55f;
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(alpha * body * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
