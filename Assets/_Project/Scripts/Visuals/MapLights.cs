using TMPro;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 畫在場地上的動態光效（擴充版）：入口箭頭、掃描光、火星、轉子、光束等，只影響畫面。
    /// 座標在 Resources/CityN/lights.json（100 = 1 單位、y 往下），只畫鏡頭附近的區域。
    /// 不用白色圓點與紅色直線，避免被當成子彈或雷射。另外依所在區域替城市背景染上淡淡的顏色。
    /// </summary>
    public sealed class MapLights : MonoBehaviour
    {
        private const float Unit = 0.01f;
        private const int FloorOrder = -95; // 場地 -100 的上面，閘門與標記的下面
        private const int TintOrder = -110; // 城市的上面、場地的下面
        private const float TintAlpha = 0.06f;
        private const float MarginX = 15f;
        private const float MarginY = 9f;
        private const int SparkCount = 46;
        private const float Tau = Mathf.PI * 2f;

        [SerializeField, Range(1, 5)] private int level = 1;

        private struct Spark
        {
            public float A;
            public float B;
            public float C;
            public float D;
        }

        private readonly Spark[] _sparks = new Spark[SparkCount];
        private MapLightData.Zone[] _zones;
        private GlowMesh _floor;
        private GlowMesh _tint;
        private Camera _camera;
        private Vector2 _view; // 鏡頭中心，y 往下
        private Color _tone;
        private bool _hasTone;
        private float _started;
        private TextMeshPro _terminal;
        private int _typed = -1;
        private readonly int[] _clock = new int[3];

        private float[][] _a, _b, _c, _d, _e, _f, _g, _h, _arch;

        /// <summary>最近一幀畫了幾個頂點（量測用）。</summary>
        public int Vertices { get; private set; }

        public int ZoneCount
        {
            get { return _zones == null ? 0 : _zones.Length; }
        }

        /// <summary>某一區的中心，世界座標。</summary>
        public Vector2 ZoneCenter(int zone)
        {
            MapLightData.Zone area = _zones[zone];
            return new Vector2((area.left + area.right) * 0.5f, -(area.top + area.bottom) * 0.5f);
        }

        public void Configure(int mapLevel)
        {
            level = mapLevel;
        }

        private void Awake()
        {
            var json = Resources.Load<TextAsset>("City" + level + "/lights");
            _floor = json == null ? null : GlowMesh.Create(transform, "Glow", Unit, FloorOrder);
            if (_floor == null)
            {
                Debug.LogWarning("[Lights] 關卡 " + level + " 沒有動態光效");
                enabled = false;
                return;
            }

            _tint = GlowMesh.Create(transform, "CityTone", 1f, TintOrder);
            MapLightData data = MapLightData.Parse(json.text);
            _zones = data.zones;
            _started = Time.time;
            Load(data);

            var random = new System.Random(level * 97);
            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i] = new Spark
                {
                    A = (float)random.NextDouble(), B = (float)random.NextDouble(),
                    C = (float)random.NextDouble(), D = (float)random.NextDouble()
                };
            }
        }

        private void Load(MapLightData data)
        {
            switch (level)
            {
                case 1:
                    _a = data.All("chev");
                    _b = data.All("cable");
                    break;
                case 2:
                    _a = data.All("net");
                    _b = data.All("belt");
                    _c = data.All("hub");
                    _d = data.All("lock");
                    _e = data.All("vault");
                    _f = data.All("chain");
                    _g = data.All("timer");
                    _h = data.All("reel");
                    break;
                case 3:
                    _a = data.All("fans");
                    _b = data.All("lift");
                    _c = data.All("rotor");
                    _d = data.All("finger");
                    _e = data.All("vote");
                    _f = data.All("gear");
                    _g = data.All("ladder");
                    _h = data.All("pulley");
                    break;
                case 4:
                    _a = data.All("orbit");
                    _b = data.All("key");
                    _c = data.All("wave");
                    _d = data.All("eye");
                    _e = data.All("sing");
                    _f = data.All("ring");
                    _g = data.All("portal");
                    _h = data.All("crack");
                    _arch = data.All("arch");
                    break;
                default:
                    _a = data.All("rings");
                    _b = data.All("mem");
                    _c = data.All("tree");
                    _d = data.All("root");
                    _e = data.All("beam");
                    _f = data.All("term");
                    break;
            }
        }

        private void OnDestroy()
        {
            if (_floor != null)
            {
                _floor.Destroy();
            }

            if (_tint != null)
            {
                _tint.Destroy();
            }
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null)
                {
                    return;
                }
            }

            Vector3 position = _camera.transform.position;
            _view = new Vector2(position.x, -position.y);
            float time = Time.time - _started;
            _floor.Begin();
            switch (level)
            {
                case 1:
                    Bridge(time);
                    break;
                case 2:
                    DataCore(time);
                    break;
                case 3:
                    Tower(time);
                    break;
                case 4:
                    Singularity(time);
                    break;
                default:
                    Terminal(time);
                    break;
            }

            _floor.End();
            Vertices = _floor.VertexCount;
            Tone(position);
        }

        private bool Near(int zone)
        {
            MapLightData.Zone area = _zones[zone];
            return _view.x > area.left - MarginX && _view.x < area.right + MarginX &&
                   _view.y > area.top - MarginY && _view.y < area.bottom + MarginY;
        }

        private void ClipTo(int zone)
        {
            MapLightData.Zone area = _zones[zone];
            _floor.Clip(area.left * 100f, area.top * 100f, area.right * 100f, area.bottom * 100f);
        }

        // ---------------- 城市色調 ----------------

        private void Tone(Vector3 position)
        {
            float nearest = float.MaxValue;
            Color target = _tone;
            foreach (MapLightData.Zone area in _zones)
            {
                float x = Mathf.Max(0f, Mathf.Max(area.left - _view.x, _view.x - area.right));
                float y = Mathf.Max(0f, Mathf.Max(area.top - _view.y, _view.y - area.bottom));
                if (x + y < nearest)
                {
                    nearest = x + y;
                    target = area.tint;
                }
            }

            _tone = _hasTone ? Color.Lerp(_tone, target, Mathf.Min(1f, Time.deltaTime * 2f)) : target;
            _hasTone = true;
            float height = _camera.orthographicSize * 2f + 1f;
            float width = height * _camera.aspect + 1f;
            _tint.Begin();
            _tint.Additive = false;
            _tint.Rect(position.x - width * 0.5f, -position.y - height * 0.5f, width, height, _tone, TintAlpha);
            _tint.End();
        }

        // ---------------- 工具 ----------------

        private static Color Rgb(int hex)
        {
            return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
        }

        private static float Cycle(float value)
        {
            return value - Mathf.Floor(value);
        }

        /// <summary>0 → 1 → 0 的淡入淡出。</summary>
        private static float Bump(float value)
        {
            return Mathf.Sin(value * Mathf.PI);
        }

        /// <summary>折線上走到 0–1 的位置；頂點是 x、y 交錯。</summary>
        private static Vector2 Along(float[] path, float ratio)
        {
            float total = 0f;
            for (int i = 2; i < path.Length; i += 2)
            {
                total += Vector2.Distance(new Vector2(path[i], path[i + 1]), new Vector2(path[i - 2], path[i - 1]));
            }

            float left = Mathf.Clamp01(ratio) * total;
            for (int i = 2; i < path.Length; i += 2)
            {
                var from = new Vector2(path[i - 2], path[i - 1]);
                var to = new Vector2(path[i], path[i + 1]);
                float length = Vector2.Distance(from, to);
                if (left <= length)
                {
                    return length > 0f ? Vector2.Lerp(from, to, left / length) : from;
                }

                left -= length;
            }

            return new Vector2(path[path.Length - 2], path[path.Length - 1]);
        }

        /// <summary>沿著折線跑的一小段亮線。</summary>
        private void Pulse(float[] path, float start, float step, int points, Color color, float width, float alpha)
        {
            _floor.MoveTo(Along(path, start));
            for (int i = 1; i < points; i++)
            {
                _floor.LineTo(Along(path, start + i * step));
            }

            _floor.Stroke(color, width, alpha);
        }

        private void Blades(float x, float y, float radius, int count, Color color, float alpha, float turn)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = turn + i * Tau / count;
                _floor.Triangle(GlowMesh.Point(x, y, radius * 0.2f, angle), GlowMesh.Point(x, y, radius * 0.92f, angle + 0.14f),
                    GlowMesh.Point(x, y, radius * 0.92f, angle + 0.5f), color, alpha);
            }
        }

        private void Chevron(float x, float y, float half, float rise, Color color, float width, float alpha)
        {
            _floor.MoveTo(new Vector2(x - half, y + rise));
            _floor.LineTo(new Vector2(x, y));
            _floor.LineTo(new Vector2(x + half, y + rise));
            _floor.Stroke(color, width, alpha);
        }

        // ---------------- 第 1 關　高架橋 ----------------

        private void Bridge(float t)
        {
            if (Near(0))
            {
                Color arrow = Rgb(0x2fd8ff);
                for (int i = 0; i < _a.Length; i++)
                {
                    float alpha = Mathf.Max(0f, 1f - Mathf.Abs(Mathf.Repeat(t * 3.2f - i, 8f) - 1f)) * 0.3f;
                    if (alpha <= 0f)
                    {
                        continue;
                    }

                    var at = new Vector2(_a[i][0], _a[i][1]);
                    _floor.Quad(at, at + new Vector2(130f, 0f), at + new Vector2(300f, 200f), at + new Vector2(170f, 200f), arrow, alpha);
                    _floor.Quad(at + new Vector2(170f, 200f), at + new Vector2(300f, 200f), at + new Vector2(130f, 400f), at + new Vector2(0f, 400f), arrow, alpha);
                }
            }

            if (Near(1))
            {
                float x = 3300f + (Mathf.Sin(t * 0.7f) * 0.5f + 0.5f) * 1900f;
                _floor.BandX(x, 130f, 1860f, 1480f, Rgb(0xffb03a), 0.15f);
            }

            if (Near(2))
            {
                foreach (Spark s in _sparks)
                {
                    float life = Cycle(s.A + t * (0.1f + s.B * 0.16f));
                    float size = 6f + s.B * 12f;
                    _floor.Rect(4470f + s.C * 400f + Mathf.Sin(t * 1.6f + s.D * 9f) * 50f, 1700f - life * 2100f, size, size,
                        s.D > 0.5f ? Rgb(0xff9a3c) : Rgb(0xff5a3a), (1f - life) * 0.9f);
                }

                _floor.Halo(4660f, 800f, 60f, 950f, Rgb(0xff3a2a), 0.1f + 0.08f * Mathf.Sin(t * 5f));
            }

            if (Near(3))
            {
                Color nerve = Rgb(0xe04a9c);
                for (int i = 0; i < _b.Length; i++)
                {
                    for (int half = 0; half < 2; half++)
                    {
                        float from = 1f - Cycle(t * 0.42f + i * 0.13f + half * 0.5f);
                        _floor.MoveTo(Bezier(_b[i], from));
                        for (int j = 1; j < 8; j++)
                        {
                            _floor.LineTo(Bezier(_b[i], Mathf.Min(1f, from + j * 0.03f)));
                        }

                        _floor.Stroke(nerve, 15f, 0.5f);
                    }
                }

                Color core = Rgb(0xff7ac8);
                for (int i = 0; i < 3; i++)
                {
                    float life = Cycle(t * 0.35f + i / 3f);
                    _floor.Circle(7400f, 1300f, 120f + life * 600f, core, 12f, (1f - life) * 0.5f);
                }

                _floor.Halo(7400f, -60f, 40f, 620f, core, 0.16f + 0.12f * Mathf.Sin(t * 2.4f));
            }

            if (Near(4))
            {
                for (int i = 0; i < 6; i++)
                {
                    float blink = Mathf.Sin(t * 1.3f + i * 1.1f);
                    if (blink > 0.3f)
                    {
                        _floor.Rect(5720f + i * 440f, i % 2 != 0 ? 2850f : 3240f, 380f, 330f, Rgb(0x4dffa0), (blink - 0.3f) * 0.16f);
                    }
                }

                float run = Mathf.Repeat(t * 180f, 2800f);
                for (int i = 0; i < 2; i++)
                {
                    float y = i == 0 ? 2720f : 3650f;
                    _floor.MoveTo(new Vector2(5600f + run, y));
                    _floor.LineTo(new Vector2(Mathf.Min(8400f, 5760f + run), y));
                    _floor.Stroke(Rgb(0x7ab8a4), 16f, 0.4f * Bump(run / 2800f));
                }
            }
        }

        private static Vector2 Bezier(float[] p, float t)
        {
            float u = 1f - t;
            float a = u * u * u;
            float b = 3f * u * u * t;
            float c = 3f * u * t * t;
            float d = t * t * t;
            return new Vector2(a * p[0] + b * p[2] + c * p[4] + d * p[6], a * p[1] + b * p[3] + c * p[5] + d * p[7]);
        }

        // ---------------- 第 2 關　資料核心 ----------------

        private void DataCore(float t)
        {
            if (Near(0))
            {
                for (int i = 0; i < _a.Length; i++)
                {
                    float u = Cycle(t * 0.32f + i * 0.23f);
                    Pulse(_a[i], u - 0.1f, 0.03f, 7, Rgb(0x3a8ae0), 12f, 0.6f * Bump(u));
                }

                _floor.Additive = false;
                foreach (Spark s in _sparks)
                {
                    float life = Cycle(s.A + t * (0.08f + s.B * 0.1f));
                    float size = 7f + s.B * 13f;
                    _floor.Rect(900f + s.C * 440f + Mathf.Sin(t + s.D * 9f) * 40f + life * (s.C - 0.5f) * 300f, -260f + life * 560f, size, size,
                        s.D > 0.4f ? Rgb(0xff9a3c) : Rgb(0xc85a1e), (1f - life) * 0.8f);
                }

                _floor.Additive = true;
            }

            if (Near(1))
            {
                foreach (float[] belt in _b)
                {
                    float width = belt[2] - belt[0];
                    for (int i = 0; i < 9; i++)
                    {
                        float u = Mathf.Repeat(t * 230f + i * width / 9f, width);
                        float x = belt[3] > 0f ? belt[0] + u : belt[2] - u;
                        float alpha = 0.34f * Mathf.Min(1f, Mathf.Min(u / 160f, (width - u) / 160f));
                        _floor.Rect(x - 46f, belt[1] - 34f, 92f, 68f, i % 3 != 0 ? Rgb(0x2ab8a8) : Rgb(0x3a86cc), alpha);
                        _floor.Rect(x - 30f, belt[1] - 18f, 44f, 8f, Rgb(0x8affea), alpha * 0.9f);
                        _floor.Rect(x - 30f, belt[1] + 2f, 26f, 8f, Rgb(0x8affea), alpha * 0.9f);
                    }
                }

                Color hub = Rgb(0x3dffd8);
                _floor.Ring(_c[0][0], _c[0][1], 330f, hub, 30f, 0.34f, 4, t * 0.7f, 0.55f);
                _floor.Ring(_c[0][0], _c[0][1], 222f, hub, 9f, 0.5f, 3, -t * 1.1f, 0.8f);
                for (int i = 0; i < 3; i++)
                {
                    _floor.Ellipse(3800f, -70f, 560f, 250f, t * 0.5f + i * Tau / 3f, 0.6f, hub, 12f, 0.4f);
                }
            }

            if (Near(2))
            {
                Cipher(t);
                _floor.Circle(_d[0][0], _d[0][1], 470f, Rgb(0xff5a8a), 22f, 0.2f + 0.14f * Mathf.Sin(t * 2.2f));
            }

            if (Near(3))
            {
                Color gold = Rgb(0xffc94a);
                for (int i = 0; i < _f.Length; i++)
                {
                    float u = 1f - Cycle(t * 0.38f + i * 0.21f);
                    Pulse(_f[i], u, 0.16f, 2, gold, 16f, 0.5f * Bump(u));
                }

                _floor.Ring(_e[0][0], _e[0][1], 372f, gold, 18f, 0.32f, 8, t * 0.35f, 0.3f);
                _floor.Ring(_e[0][0], _e[0][1], 694f, gold, 10f, 0.36f, 4, -t * 0.2f, 0.5f);
                Countdown(t);
            }

            if (Near(4))
            {
                Color tape = Rgb(0x9ae04a);
                for (int i = 0; i < _h.Length; i++)
                {
                    float x = _h[i][0];
                    float y = _h[i][1];
                    float radius = _h[i].Length > 2 ? _h[i][2] : 398f;
                    float turn = t * (i < 2 ? 0.35f : 0.9f) * (i % 2 != 0 ? -1f : 1f) + Mathf.Sin(t * 3f) * 0.03f;
                    for (int j = 0; j < 3; j++)
                    {
                        float angle = turn + j * Tau / 3f;
                        _floor.Quad(GlowMesh.Point(x, y, radius * 0.3f, angle - 0.4f), GlowMesh.Point(x, y, radius * 0.94f, angle - 0.24f),
                            GlowMesh.Point(x, y, radius * 0.94f, angle), GlowMesh.Point(x, y, radius * 0.3f, angle), tape, 0.13f);
                        _floor.Quad(GlowMesh.Point(x, y, radius * 0.3f, angle), GlowMesh.Point(x, y, radius * 0.94f, angle),
                            GlowMesh.Point(x, y, radius * 0.94f, angle + 0.24f), GlowMesh.Point(x, y, radius * 0.3f, angle + 0.4f), tape, 0.13f);
                    }
                }
            }
        }

        /// <summary>滿地密文：一行行往下跑的十六進位數字。</summary>
        private void Cipher(float t)
        {
            Color color = Rgb(0xff5a8a);
            for (int column = 0; column < 23; column++)
            {
                int head = Mathf.FloorToInt(Mathf.Repeat(t * (3 + column * 7 % 5) + column * 5, 32f));
                for (int j = 0; j < 5; j++)
                {
                    int row = head - j;
                    if (row < 0 || row > 21)
                    {
                        continue;
                    }

                    int value = (column * 31 + row * 17 + Mathf.FloorToInt(t * 6f + j)) % 256;
                    float alpha = (1f - j / 5f) * 0.55f;
                    float x = 2670f + column * 92f - 25f;
                    float y = 2280f + row * 62f - 32f;
                    _floor.Digit(value >> 4, x, y, 21f, 32f, 4.5f, color, alpha);
                    _floor.Digit(value & 15, x + 28f, y, 21f, 32f, 4.5f, color, alpha);
                }
            }
        }

        /// <summary>勒索倒數，從 23:59:41 開始。</summary>
        private void Countdown(float t)
        {
            int left = Mathf.Max(0, 86381 - Mathf.FloorToInt(t));
            Color color = left % 2 != 0 ? Rgb(0xffb42a) : Rgb(0xffd070);
            int[] parts = _clock;
            parts[0] = left / 3600;
            parts[1] = left / 60 % 60;
            parts[2] = left % 60;
            const float Width = 56f;
            const float Height = 88f;
            const float Step = 73f;
            float x = _g[0][0] - Step * 4f + (Step - Width) * 0.5f;
            float y = _g[0][1] - Height;
            _floor.Additive = false;
            for (int i = 0; i < 3; i++)
            {
                _floor.Digit(parts[i] / 10, x, y, Width, Height, 14f, color, 1f);
                _floor.Digit(parts[i] % 10, x + Step, y, Width, Height, 14f, color, 1f);
                if (i < 2)
                {
                    _floor.Rect(x + Step * 2f + 21f, y + 22f, 14f, 14f, color, 1f);
                    _floor.Rect(x + Step * 2f + 21f, y + 54f, 14f, 14f, color, 1f);
                }

                x += Step * 3f;
            }

            _floor.Additive = true;
        }

        // ---------------- 第 3 關　伺服器塔 ----------------

        private void Tower(float t)
        {
            foreach (float[] fan in _a)
            {
                if (Mathf.Abs(fan[0] * Unit - _view.x) < 24f && Mathf.Abs(fan[1] * Unit - _view.y) < 16f)
                {
                    Blades(fan[0], fan[1], fan[2], 7, Rgb(0xa884e8), 0.2f, t * 2.4f);
                }
            }

            if (Near(0))
            {
                float x = _b[0][0];
                float y = _b[0][1];
                _floor.Ring(x, y, 428f, Rgb(0xa07cff), 18f, 0.45f, 4, t * 0.6f, 0.5f);
                for (int i = 0; i < 3; i++)
                {
                    float life = Cycle(t * 0.6f + i / 3f);
                    Chevron(x, y + 20f - life * 330f, 120f, 100f, Rgb(0xc8b0ff), 14f, 0.35f * Bump(life));
                }
            }

            if (Near(1))
            {
                Color lime = Rgb(0xc8ff3d);
                Blades(_c[0][0], _c[0][1], 592f, 8, lime, 0.1f, t * 1.5f);
                _floor.Ring(_c[0][0], _c[0][1], 618f, lime, 11f, 0.5f, 3, -t * 0.5f, 0.6f);
                foreach (Spark s in _sparks)
                {
                    float life = Cycle(s.A + t * 0.14f * (0.6f + s.B));
                    float size = 6f + s.B * 12f;
                    _floor.Rect(700f + s.C * 2600f + Mathf.Sin(t + s.D * 9f) * 40f, 5450f - life * 1300f, size, size,
                        s.D < 0.5f ? Rgb(0x4a6a2a) : Rgb(0x3a5a30), (1f - life) * 0.5f);
                }
            }

            if (Near(2))
            {
                Scan(_d[0][0], _d[0][1], 500f, Mathf.Sin(t * 1.1f) * 430f, 90f, Rgb(0xff965a), 0.3f);
                _floor.Ring(_d[0][0], _d[0][1], 510f, Rgb(0xff6a5a), 12f, 0.45f, 3, t * 0.4f, 0.5f);
            }

            if (Near(3))
            {
                int active = Mathf.FloorToInt(t / 1.4f) % 3;
                for (int i = 0; i < _e.Length; i++)
                {
                    bool on = i == active;
                    Color color = i == 0 ? Rgb(0xff5ad0) : i == 1 ? Rgb(0xc8ff3d) : Rgb(0xa07cff);
                    _floor.Ring(_e[i][0], _e[i][1], 366f, color, 16f, on ? 0.75f : 0.25f, 3, t * (on ? 1.2f : 0.3f), 0.7f);
                    if (on)
                    {
                        _floor.Disc(_e[i][0], _e[i][1], 350f, color, 0.12f);
                    }
                }
            }

            if (Near(4) || Near(5))
            {
                _floor.Ring(_f[0][0], _f[0][1], 496f, Rgb(0xffc860), 120f, 0.1f, 12, t * 0.35f, 0.2f);
                _floor.Ring(_f[0][0], _f[0][1], 400f, Rgb(0xffb83a), 14f, 0.45f, 3, -t * 0.6f, 0.5f);
                float[] ladder = _g[0];
                for (int i = 0; i < 4; i++)
                {
                    float life = Cycle(t * 0.22f + i / 4f);
                    Chevron(ladder[0], ladder[2] - life * (ladder[2] - ladder[1]), 190f, 50f, Rgb(0xffc860), 20f, 0.55f * Bump(life));
                }

                _floor.Ring(_h[0][0], _h[0][1], 168f, Rgb(0xffe0a0), 14f, 0.4f, 6, t * 1.4f, 0.25f);
            }
        }

        /// <summary>圓形範圍內上下移動的掃描光。</summary>
        private void Scan(float x, float y, float radius, float offset, float half, Color color, float alpha)
        {
            const int Rows = 10;
            for (int i = 0; i < Rows; i++)
            {
                float from = -1f + 2f * i / Rows;
                float to = -1f + 2f * (i + 1) / Rows;
                float top = offset + from * half;
                float bottom = offset + to * half;
                float wideTop = Mathf.Sqrt(Mathf.Max(0f, radius * radius - top * top));
                float wideBottom = Mathf.Sqrt(Mathf.Max(0f, radius * radius - bottom * bottom));
                _floor.Strip(new Vector2(x - wideTop, y + top), new Vector2(x + wideTop, y + top),
                    new Vector2(x - wideBottom, y + bottom), new Vector2(x + wideBottom, y + bottom), color,
                    alpha * (1f - Mathf.Abs(from)), alpha * (1f - Mathf.Abs(to)));
            }
        }

        // ---------------- 第 4 關　奇點主機 ----------------

        private void Singularity(float t)
        {
            if (Near(0))
            {
                Color ice = Rgb(0x8ff0ff);
                float[] orbit = _a[0];
                ClipTo(0);
                for (int i = 0; i < 3; i++)
                {
                    _floor.Arc(orbit[0], orbit[1], orbit[2 + i], t * (0.5f - i * 0.13f) + i * 2f - 0.35f, 0.35f, ice, 12f, 0.55f);
                }

                _floor.Unclip();
                _floor.Disc(_b[0][0], _b[0][1], 190f, ice, 0.1f + 0.09f * Mathf.Sin(t * 2f));
            }

            if (Near(1))
            {
                ClipTo(1);
                for (int i = 0; i < _c.Length; i++)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        float life = Cycle(t * 0.22f + j / 5f);
                        _floor.Circle(_c[i][0], _c[i][1], 120f + life * 1150f, i > 0 ? Rgb(0xc08aff) : Rgb(0x8ff0ff), 16f, 0.55f * (1f - life));
                    }
                }

                _floor.Unclip();
            }

            if (Near(2))
            {
                float x = _d[0][0];
                float y = _d[0][1];
                ClipTo(2);
                _floor.Beam(x, y, 260f, 1300f, t * 0.7f, 0.55f, Rgb(0x6a8cff), 0.3f);
                _floor.Unclip();
                Color eye = Rgb(0x8aa8ff);
                _floor.Ring(x, y, 262f, eye, 10f, 0.4f, 3, t * 0.5f, 0.6f);
                _floor.Additive = false;
                Pupil(x, y, 112f, 90f, eye);
                Pupil(5000f, 265f, 62f, 58f, eye);
                _floor.Additive = true;
            }

            if (Near(3))
            {
                float x = _e[0][0];
                float y = _e[0][1];
                ClipTo(3);
                for (int i = 0; i < 9; i++)
                {
                    float life = Cycle(t * 0.16f + i / 9f);
                    _floor.Arc(x, y, 1150f * (1f - life) + 215f, t * 0.5f + i * 2.4f + 3f * life * life, 0.9f,
                        i % 2 != 0 ? Rgb(0xc090ff) : Rgb(0xffb05a), 12f, 0.45f * Bump(life));
                }

                _floor.Unclip();
                _floor.Ring(x, y, 330f, Rgb(0xff9a5a), 26f, 0.35f, 2, t * 1.1f, 1.1f);
                _floor.Ring(x, y, 280f, Rgb(0xffd08a), 18f, 0.4f, 2, t * 1.6f, 0.9f);
                _floor.Ring(_f[0][0], _f[0][1], 300f, Rgb(0xc0a0ff), 16f, 0.5f, 4, -t * 0.8f, 0.35f);
                _floor.Ring(_f[0][0], _f[0][1], 190f, Rgb(0xffd08a), 12f, 0.5f, 2, t * 2f, 1f);
            }

            if (Near(4))
            {
                float x = _g[0][0];
                float y = _g[0][1];
                _floor.Ring(x, y, 214f, Rgb(0xff6ad8), 18f, 0.55f, 2, t * 1.2f, 1.1f);
                _floor.Ring(x, y, 172f, Rgb(0xc08aff), 18f, 0.55f, 2, -t * 1.6f, 1.1f);
                _floor.Ring(x, y, 130f, Rgb(0x8ff0ff), 18f, 0.55f, 2, t * 2.1f, 1.1f);
                _floor.Ring(x, y, 88f, Rgb(0xffd0f4), 18f, 0.55f, 2, -t * 2.6f, 1.1f);
                Color rift = Rgb(0xff9ae4);
                for (int i = 0; i < 3; i++)
                {
                    float life = Cycle(t * 0.5f + i / 3f);
                    _floor.Circle(x, y, 420f - life * 200f, rift, 12f, 0.4f * Bump(life));
                }

                for (int i = 0; i < _h.Length; i++)
                {
                    float u = 1f - Cycle(t * 0.3f + i * 0.19f);
                    Pulse(_h[i], u, 0.02f, 8, rift, 14f, 0.6f * Bump(u));
                }

                _floor.Ring(_arch[0][0], _arch[0][1], 250f, Rgb(0xff6ad8), 14f, 0.5f, 2, t, 1f);
                _floor.Ring(_arch[0][0], _arch[0][1], 140f, Rgb(0x8ff0ff), 12f, 0.5f, 2, -t * 1.6f, 1f);
            }
        }

        /// <summary>看著玩家的瞳孔。</summary>
        private void Pupil(float x, float y, float radius, float reach, Color color)
        {
            PlayerController player = PlayerController.Instance;
            Vector2 target = player != null ? (Vector2)player.transform.position : new Vector2(_view.x, -_view.y);
            float angle = Mathf.Atan2(-target.y * 100f - y, target.x * 100f - x);
            _floor.Disc(x + Mathf.Cos(angle) * reach, y + Mathf.Sin(angle) * reach * 0.7f, radius * 0.42f, color, 1f);
        }

        // ---------------- 第 5 關　終局核心 ----------------

        private static readonly string[] Commands = { "rm -rf / --no", "grant root --all", "kill -9 agent" };

        private void Terminal(float t)
        {
            if (Near(0))
            {
                Color gold = Rgb(0xffc72e);
                for (int i = 0; i < 3; i++)
                {
                    _floor.Ring(_a[0][0], _a[0][1], 800f - i * 200f, gold, 13f, 0.4f, 3 + i, t * (i % 2 != 0 ? -1f : 1f) * (0.18f + i * 0.08f), 0.45f);
                    float life = Cycle(t * 0.5f + i / 3f);
                    _floor.Circle(500f, 3700f, 60f + life * 220f, Rgb(0xff9a5a), 11f, 0.45f * (1f - life));
                }
            }

            if (Near(1))
            {
                for (int i = 0; i < _b.Length; i++)
                {
                    float blink = Mathf.Sin(t * 1.7f + i * 2.4f);
                    if (blink > 0.72f)
                    {
                        _floor.Rect(_b[i][0], _b[i][1], 166f, 144f, Rgb(0xa050e0), (blink - 0.72f) * 1.5f);
                    }
                }

                _floor.Ring(1600f, 1600f, 296f, Rgb(0xc070ff), 15f, 0.5f, 3, t * 0.6f, 0.6f);
            }

            bool hall = Near(2);
            if (hall)
            {
                Color root = Rgb(0x6dff9a);
                for (int i = 0; i < _c.Length; i++)
                {
                    float u = Cycle(t * 0.4f + i * 0.27f);
                    Pulse(_c[i], u - 0.09f, 0.03f, 7, root, 13f, 0.6f * Bump(u));
                }

                _floor.Ring(4600f, 1560f, 296f, root, 14f, 0.45f, 3, t * 0.4f, 0.6f);
            }

            Type(t, hall);
            if (Near(3))
            {
                for (int i = 0; i < _e.Length; i++)
                {
                    float u = Cycle(t * 0.35f + i * 0.25f);
                    Color color = i == 0 ? Rgb(0x2fd8ff) : i == 1 ? Rgb(0xc79bff) : i == 2 ? Rgb(0xff9a3c) : Rgb(0xff5a7a);
                    for (int j = 0; j < 8; j++)
                    {
                        float v = Mathf.Min(0.86f, Mathf.Max(0f, u - 0.08f + j * 0.022f));
                        float w = 1f - v;
                        float[] b = _e[i];
                        var point = new Vector2(w * w * b[0] + 2f * w * v * b[2] + v * v * b[4], w * w * b[1] + 2f * w * v * b[3] + v * v * b[5]);
                        if (j == 0)
                        {
                            _floor.MoveTo(point);
                        }
                        else
                        {
                            _floor.LineTo(point);
                        }
                    }

                    _floor.Stroke(color, 20f, 0.6f * Bump(u));
                }

                _floor.Ring(_d[0][0], _d[0][1], 470f, Rgb(0xffc72e), 16f, 0.45f, 3, t * 0.3f, 0.6f);
                _floor.Halo(6800f, 2300f, 40f, 560f, Rgb(0xff902a), 0.12f + 0.08f * Mathf.Sin(t * 2.2f));
            }

            Embers(t);
        }

        /// <summary>整個畫面緩緩上升的火星。</summary>
        private void Embers(float t)
        {
            float height = _camera.orthographicSize * 200f;
            float width = height * _camera.aspect;
            _floor.Additive = false;
            foreach (Spark s in _sparks)
            {
                float life = Cycle(s.A + t * (0.05f + s.B * 0.07f));
                float size = 5f + s.B * 9f;
                float x = Mathf.Repeat(s.C * 1.3f - _view.x * 0.02f + Mathf.Sin(t * 0.7f + s.D * 9f) * 0.02f, 1f);
                _floor.Rect(_view.x * 100f + (x - 0.5f) * width, _view.y * 100f + (0.5f - life) * height, size, size,
                    s.D > 0.5f ? Rgb(0xff9a3c) : Rgb(0xe0602a), (1f - life) * 0.7f);
            }

            _floor.Additive = true;
        }

        /// <summary>5-3 北牆的終端機：一個字一個字打出指令。</summary>
        private void Type(float t, bool visible)
        {
            if (_terminal == null)
            {
                if (!visible)
                {
                    return;
                }

                var go = new GameObject("Terminal");
                go.transform.SetParent(transform, false);
                _terminal = go.AddComponent<TextMeshPro>();
                TMP_FontAsset font = UiKit.SceneFont();
                if (font != null)
                {
                    _terminal.font = font;
                }

                _terminal.rectTransform.pivot = new Vector2(0f, 1f);
                _terminal.rectTransform.sizeDelta = new Vector2(10f, 2.4f);
                _terminal.alignment = TextAlignmentOptions.TopLeft;
                _terminal.fontSize = 6.4f;
                _terminal.fontStyle = FontStyles.Bold;
                _terminal.richText = true;
                _terminal.color = Rgb(0x6dff9a);
                _terminal.GetComponent<MeshRenderer>().sortingOrder = FloorOrder + 1;
                go.transform.position = new Vector3(_f[0][0] * Unit, -(_f[0][1] - 80f) * Unit, 0f);
            }

            _terminal.enabled = visible;
            if (!visible)
            {
                return;
            }

            float step = Mathf.Repeat(t, 6f);
            string command = Commands[Mathf.FloorToInt(t / 6f) % 3];
            int length = Mathf.Min(command.Length, Mathf.FloorToInt(step * 7f));
            bool cursor = Mathf.FloorToInt(t * 2f) % 2 != 0;
            bool granted = step > 3.2f;
            int key = Mathf.FloorToInt(t / 6f) % 3 * 1000 + length * 4 + (cursor ? 2 : 0) + (granted ? 1 : 0);
            if (key == _typed)
            {
                return; // 內容沒變就不重排文字
            }

            _typed = key;
            _terminal.text = "> " + command.Substring(0, length) + (cursor ? "_" : string.Empty) +
                             (granted ? "\n<color=#ffb05a>permission: ROOT</color>" : string.Empty);
        }
    }
}
