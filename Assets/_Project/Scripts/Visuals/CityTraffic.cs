using UnityEngine;

namespace CyberInvasion
{
    /// <summary>城市背景裡來回穿梭的飛行車，隨 ParallaxCity 的鏡頭一起移動，畫在正面大樓的前面。</summary>
    internal sealed class CityTraffic
    {
        private const float Span = 16f;

        private static readonly Color Outline = Rgb(0x070812);

        /// <summary>每一關兩種車，各三個顏色：車身、車頂、燈。</summary>
        private static readonly int[] Paint =
        {
            0x5b6aa8, 0x8fa2dc, 0x2fd8ff, 0x7a5a9c, 0xb08cd8, 0xc79bff,
            0x1f6a74, 0x6adcd8, 0x3dffd8, 0x2a5c94, 0x7bc4ff, 0x4aa8ff,
            0x5a4090, 0xb498e0, 0xc8ff3d, 0x7a3a78, 0xffa0e4, 0xff5ad0,
            0x30509a, 0x98c0f8, 0x8ff0ff, 0x4a3c9c, 0xb0a0ff, 0xc08aff,
            0x5a3430, 0xc08060, 0xff9a3c, 0x7a5420, 0xffe090, 0xffc72e
        };

        // 深度、高度、速度、起點、方向、大小
        private static readonly float[,] Cars =
        {
            { 24f, -3.2f, 3.2f, -9f, 1f, 0.5f },
            { 30f, 1.7f, 2.4f, 8f, -1f, 0.5f },
            { 44f, 4.4f, 4f, 0f, 1f, 0.5f },
            { 17f, -7f, 3.6f, 6f, -1f, 0.42f }
        };

        private readonly GlowMesh _mesh;
        private readonly int _paint;
        private Vector2 _at;
        private float _size;
        private float _facing;

        private CityTraffic(GlowMesh mesh, int level)
        {
            _mesh = mesh;
            _paint = Mathf.Clamp(level - 1, 0, 4) * 6;
        }

        public static CityTraffic Create(Transform parent, int level, int order)
        {
            GlowMesh mesh = GlowMesh.Create(parent, "Traffic", 1f, order);
            return mesh == null ? null : new CityTraffic(mesh, level);
        }

        public void Destroy()
        {
            _mesh.Destroy();
        }

        /// <param name="shift">背景鏡頭的位移。</param>
        /// <param name="unit">產圖時的 1 像素等於幾個世界單位。</param>
        public void Draw(float time, Vector2 shift, float unit, float height, float focal, float horizon)
        {
            _mesh.Begin();
            _mesh.Additive = false;
            for (int i = 0; i < Cars.GetLength(0); i++)
            {
                float near = focal / Cars[i, 0];
                float along = Mathf.Repeat(Cars[i, 3] + Cars[i, 4] * Cars[i, 2] * time, Span * 2f) - Span;
                _facing = Cars[i, 4];
                _size = near * Cars[i, 5] / 60f * unit;
                _at = new Vector2(near * (along - shift.x) * unit, (horizon - near * (Cars[i, 1] - shift.y)) * unit - height * 0.5f);
                Car(_paint + i % 2 * 3);
            }

            _mesh.End();
        }

        private void Car(int paint)
        {
            Color light = Rgb(Paint[paint + 2]);
            _mesh.Quad(P(-60f, -20f), P(10f, -50f), P(80f, -20f), P(80f, 34f), Rgb(Paint[paint]), 1f);
            _mesh.Quad(P(-60f, -20f), P(80f, 34f), P(10f, 62f), P(-60f, 34f), Rgb(Paint[paint]), 1f);
            _mesh.Quad(P(-60f, -20f), P(10f, 10f), P(80f, -20f), P(10f, -50f), Rgb(Paint[paint + 1]), 1f);
            _mesh.MoveTo(P(-60f, -20f));
            _mesh.LineTo(P(10f, -50f));
            _mesh.LineTo(P(80f, -20f));
            _mesh.LineTo(P(80f, 34f));
            _mesh.LineTo(P(10f, 62f));
            _mesh.LineTo(P(-60f, 34f));
            _mesh.LineTo(P(-60f, -20f));
            _mesh.Stroke(Outline, 9f * _size, 1f);
            _mesh.Quad(P(7f, 10f), P(13f, 10f), P(13f, 62f), P(7f, 62f), Outline, 1f);
            Line(-70f, -4f, -230f, -4f, light, 9f, 0.7f);
            Line(-70f, 20f, -180f, 20f, light, 9f, 0.7f);
            Line(-44f, 8.5f, -6f, 8.5f, light, 9f, 1f);
            Line(26f, 10.5f, 64f, 10.5f, light, 9f, 1f);
        }

        private void Line(float x0, float y0, float x1, float y1, Color color, float width, float alpha)
        {
            _mesh.Quad(P(x0, y0 - width * 0.5f), P(x1, y1 - width * 0.5f), P(x1, y1 + width * 0.5f), P(x0, y0 + width * 0.5f), color, alpha);
        }

        private Vector2 P(float x, float y)
        {
            return new Vector2(_at.x + x * _facing * _size, _at.y + y * _size);
        }

        private static Color Rgb(int hex)
        {
            return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
        }
    }
}
