using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 每幀重畫的向量圖形（一個 Mesh、一次 Draw Call），給地圖動態光效與背景飛車使用。
    /// 座標沿用設計稿：100 = 1 單位、y 往下；放進 Mesh 時才換成世界座標。
    /// </summary>
    public sealed class GlowMesh
    {
        /// <summary>設計稿在 sRGB 疊加、遊戲在線性空間疊加，透明度要壓低才會一樣亮。</summary>
        private const float GlowCurve = 1.55f;
        private const float MaxStep = 0.13f; // 圓弧每一段最多幾弧度

        private static readonly Vector4 Everywhere = new Vector4(-99999f, -99999f, 99999f, 99999f);

        private readonly List<Vector3> _vertices = new List<Vector3>(4096);
        private readonly List<Color> _colors = new List<Color>(4096);
        private readonly List<Vector4> _areas = new List<Vector4>(4096);
        private readonly List<int> _triangles = new List<int>(8192);
        private readonly List<Vector2> _path = new List<Vector2>(64);
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly float _scale;
        private Vector4 _area = Everywhere;

        /// <summary>true = 發光疊加；false = 蓋住底圖。</summary>
        public bool Additive = true;

        public int VertexCount
        {
            get { return _vertices.Count; }
        }

        private GlowMesh(GameObject owner, Shader shader, float scale, int order)
        {
            _scale = scale;
            _mesh = new Mesh { name = owner.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            _material = new Material(shader);
            owner.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var view = owner.AddComponent<MeshRenderer>();
            view.sharedMaterial = _material;
            view.sortingOrder = order;
        }

        /// <param name="scale">設計稿的 1 等於幾個世界單位。</param>
        /// <returns>找不到著色器時回傳 null，遊戲照常進行，只是沒有光效。</returns>
        public static GlowMesh Create(Transform parent, string name, float scale, int order)
        {
            var shader = Resources.Load<Shader>("Shaders/MapGlow");
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("[Glow] 找不到著色器 Shaders/MapGlow");
                return null;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return new GlowMesh(go, shader, scale, order);
        }

        public void Begin()
        {
            _vertices.Clear();
            _colors.Clear();
            _areas.Clear();
            _triangles.Clear();
            _area = Everywhere;
            Additive = true;
        }

        public void End()
        {
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetUVs(0, _areas);
            _mesh.SetTriangles(_triangles, 0, false);
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
        }

        public void Destroy()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_material);
        }

        /// <summary>之後的圖形只在這個範圍內顯示（設計稿座標）。</summary>
        public void Clip(float left, float top, float right, float bottom)
        {
            _area = new Vector4(left * _scale, -bottom * _scale, right * _scale, -top * _scale);
        }

        public void Unclip()
        {
            _area = Everywhere;
        }

        // ---------------- 基本圖形 ----------------

        private int Vertex(float x, float y, Color color, float alpha)
        {
            Color linear = color.linear;
            float strength = Additive ? Mathf.Pow(Mathf.Clamp01(alpha), GlowCurve) : Mathf.Clamp01(alpha);
            _vertices.Add(new Vector3(x * _scale, -y * _scale, 0f));
            _colors.Add(new Color(linear.r * strength, linear.g * strength, linear.b * strength, Additive ? 0f : strength));
            _areas.Add(_area);
            return _vertices.Count - 1;
        }

        private void Triangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, float alpha)
        {
            int first = Vertex(a.x, a.y, color, alpha);
            Vertex(b.x, b.y, color, alpha);
            Vertex(c.x, c.y, color, alpha);
            Vertex(d.x, d.y, color, alpha);
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }

        public void Rect(float x, float y, float width, float height, Color color, float alpha)
        {
            Quad(new Vector2(x, y), new Vector2(x + width, y), new Vector2(x + width, y + height), new Vector2(x, y + height), color, alpha);
        }

        public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color, float alpha)
        {
            int first = Vertex(a.x, a.y, color, alpha);
            Vertex(b.x, b.y, color, alpha);
            Vertex(c.x, c.y, color, alpha);
            Triangle(first, first + 1, first + 2);
        }

        /// <summary>左右兩側淡出的直條。</summary>
        public void BandX(float x, float half, float top, float height, Color color, float alpha)
        {
            Strip(new Vector2(x - half, top), new Vector2(x - half, top + height), new Vector2(x, top), new Vector2(x, top + height), color, 0f, alpha);
            Strip(new Vector2(x, top), new Vector2(x, top + height), new Vector2(x + half, top), new Vector2(x + half, top + height), color, alpha, 0f);
        }

        /// <summary>第一條邊（a、b）到第二條邊（c、d）的漸層。</summary>
        public void Strip(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, float from, float to)
        {
            int first = Vertex(a.x, a.y, color, from);
            Vertex(b.x, b.y, color, from);
            Vertex(c.x, c.y, color, to);
            Vertex(d.x, d.y, color, to);
            Triangle(first, first + 1, first + 3);
            Triangle(first, first + 3, first + 2);
        }

        public void Disc(float x, float y, float radius, Color color, float alpha)
        {
            Halo(x, y, radius, radius, color, alpha);
        }

        /// <summary>中間 core 以內全亮，往外到 radius 淡出。</summary>
        public void Halo(float x, float y, float core, float radius, Color color, float alpha)
        {
            const int Steps = 36;
            int center = Vertex(x, y, color, alpha);
            for (int i = 0; i <= Steps; i++)
            {
                float angle = i * Mathf.PI * 2f / Steps;
                Vertex(x + Mathf.Cos(angle) * core, y + Mathf.Sin(angle) * core, color, alpha);
                Vertex(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius, color, 0f);
                if (i == 0)
                {
                    continue;
                }

                int now = center + 1 + i * 2;
                Triangle(center, now - 2, now);
                if (radius > core)
                {
                    Triangle(now - 2, now - 1, now + 1);
                    Triangle(now - 2, now + 1, now);
                }
            }
        }

        /// <summary>扇形，core 以內全亮，往外淡出。</summary>
        public void Beam(float x, float y, float core, float radius, float angle, float spread, Color color, float alpha)
        {
            int steps = Mathf.CeilToInt(spread / MaxStep);
            for (int i = 0; i < steps; i++)
            {
                float from = angle + spread * i / steps;
                float to = angle + spread * (i + 1) / steps;
                Triangle(new Vector2(x, y), Point(x, y, core, from), Point(x, y, core, to), color, alpha);
                Strip(Point(x, y, core, from), Point(x, y, core, to), Point(x, y, radius, from), Point(x, y, radius, to), color, alpha, 0f);
            }
        }

        public static Vector2 Point(float x, float y, float radius, float angle)
        {
            return new Vector2(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius);
        }

        // ---------------- 線 ----------------

        public void MoveTo(Vector2 point)
        {
            _path.Clear();
            _path.Add(point);
        }

        public void LineTo(Vector2 point)
        {
            // 同一點重複會讓方向變成 0
            if ((_path[_path.Count - 1] - point).sqrMagnitude > 1e-9f)
            {
                _path.Add(point);
            }
        }

        public void Stroke(Color color, float width, float alpha)
        {
            if (_path.Count < 2 || alpha <= 0f)
            {
                return;
            }

            float half = width * 0.5f;
            int first = _vertices.Count;
            for (int i = 0; i < _path.Count; i++)
            {
                Vector2 before = i > 0 ? (_path[i] - _path[i - 1]).normalized : Vector2.zero;
                Vector2 after = i < _path.Count - 1 ? (_path[i + 1] - _path[i]).normalized : Vector2.zero;
                Vector2 along = before + after;
                along = along.sqrMagnitude > 0.0001f ? along.normalized : before;
                var side = new Vector2(-along.y, along.x);
                // 轉角處加寬，線才不會變細；太尖的角限制在 1.6 倍
                float bend = i > 0 && i < _path.Count - 1 ? Mathf.Max(0.625f, Mathf.Abs(Vector2.Dot(side, new Vector2(-before.y, before.x)))) : 1f;
                Vector2 offset = side * (half / bend);
                Vertex(_path[i].x + offset.x, _path[i].y + offset.y, color, alpha);
                Vertex(_path[i].x - offset.x, _path[i].y - offset.y, color, alpha);
                if (i > 0)
                {
                    int now = first + i * 2;
                    Triangle(now - 2, now - 1, now + 1);
                    Triangle(now - 2, now + 1, now);
                }
            }
        }

        public void Arc(float x, float y, float radius, float angle, float length, Color color, float width, float alpha)
        {
            Ellipse(x, y, radius, radius, angle, length, color, width, alpha);
        }

        public void Ellipse(float x, float y, float radiusX, float radiusY, float angle, float length, Color color, float width, float alpha)
        {
            int steps = Mathf.Max(2, Mathf.CeilToInt(length / MaxStep));
            for (int i = 0; i <= steps; i++)
            {
                float a = angle + length * i / steps;
                var point = new Vector2(x + Mathf.Cos(a) * radiusX, y + Mathf.Sin(a) * radiusY);
                if (i == 0)
                {
                    MoveTo(point);
                }
                else
                {
                    LineTo(point);
                }
            }

            Stroke(color, width, alpha);
        }

        public void Circle(float x, float y, float radius, Color color, float width, float alpha)
        {
            Arc(x, y, radius, 0f, Mathf.PI * 2f, color, width, alpha);
        }

        /// <summary>平均分布、會旋轉的幾段圓弧。</summary>
        public void Ring(float x, float y, float radius, Color color, float width, float alpha, int count, float turn, float length)
        {
            for (int i = 0; i < count; i++)
            {
                Arc(x, y, radius, turn + i * Mathf.PI * 2f / count, length, color, width, alpha);
            }
        }

        // ---------------- 七段數字 ----------------

        // 上、右上、右下、下、左下、左上、中
        private static readonly int[] Segments = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111, 119, 124, 57, 94, 121, 113 };

        /// <param name="digit">0–15。</param>
        public void Digit(int digit, float x, float y, float width, float height, float line, Color color, float alpha)
        {
            int on = Segments[digit & 15];
            float middle = y + (height - line) * 0.5f;
            float upper = (height - line) * 0.5f;
            if ((on & 1) != 0) { Rect(x, y, width, line, color, alpha); }
            if ((on & 2) != 0) { Rect(x + width - line, y + line, line, upper - line, color, alpha); }
            if ((on & 4) != 0) { Rect(x + width - line, middle + line, line, upper - line, color, alpha); }
            if ((on & 8) != 0) { Rect(x, y + height - line, width, line, color, alpha); }
            if ((on & 16) != 0) { Rect(x, middle + line, line, upper - line, color, alpha); }
            if ((on & 32) != 0) { Rect(x, y + line, line, upper - line, color, alpha); }
            if ((on & 64) != 0) { Rect(x, middle, width, line, color, alpha); }
        }
    }
}
