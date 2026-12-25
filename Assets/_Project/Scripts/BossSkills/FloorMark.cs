using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 地面範圍（FR-13.1）：預告與命中判定共用同一個形狀，看到的範圍就是會受傷的範圍。
    /// 形狀的計算是純函式（Shape），EditMode 可以直接測。自動玩家用 Active 清單閃避。
    /// </summary>
    public sealed class FloorMark : MonoBehaviour
    {
        /// <summary>圓、圓環、扇形或長方形。</summary>
        public struct Shape
        {
            public bool IsBox;
            public Vector2 Center;
            public float Angle;
            public float Inner;
            public float Outer;
            public float Arc;
            public Vector2 Size;

            /// <summary>點在範圍內多深；0 以下表示在外面。</summary>
            public float Depth(Vector2 point)
            {
                Vector2 local = VectorUtil.Rotate(point - Center, -Angle);
                if (IsBox)
                {
                    return Mathf.Min(Size.x * 0.5f - Mathf.Abs(local.x), Size.y * 0.5f - Mathf.Abs(local.y));
                }

                float distance = local.magnitude;
                float depth = Outer - distance;
                if (Inner > 0f)
                {
                    depth = Mathf.Min(depth, distance - Inner);
                }

                if (Arc < 360f)
                {
                    float side = Arc * 0.5f - Mathf.Abs(VectorUtil.Angle(local));
                    depth = Mathf.Min(depth, side * Mathf.Deg2Rad * distance);
                }

                return depth;
            }
        }

        /// <summary>地面預告的危險色（claude/Boss技能設計.md §7）。</summary>
        public static readonly Color Danger = new Color(1f, 0.353f, 0.29f, 1f);

        private static readonly List<FloorMark> Marks = new List<FloorMark>();

        private SpriteRenderer _renderer;
        private SpriteRenderer _fill; // 由小長到滿，表示還剩多少時間
        private Shape _shape;
        private bool _art; // 用特效圖，不是程式畫的圖形
        private bool _lane;
        private float _turn;

        /// <summary>場上所有的地面範圍。</summary>
        public static IReadOnlyList<FloorMark> Active
        {
            get { return Marks; }
        }

        public Shape Area
        {
            get { return _shape; }
        }

        /// <summary>這塊範圍會受傷；安全區與說明用的標示為 false。</summary>
        public bool Dangerous { get; set; }

        public static FloorMark Circle(Vector2 center, float radius)
        {
            return Sector(center, 0f, radius, 0f, 360f);
        }

        public static FloorMark Ring(Vector2 center, float inner, float outer)
        {
            return Sector(center, inner, outer, 0f, 360f);
        }

        /// <param name="angle">扇形中央朝向的角度（度）。</param>
        public static FloorMark Sector(Vector2 center, float inner, float outer, float angle, float arc)
        {
            FloorMark mark = Create();
            mark._renderer.sprite = ShapeSprites.Sector(outer > 0f ? inner / outer : 0f, arc);
            mark.WearSector(outer > 0f ? inner / outer : 0f, arc);
            mark.Set(new Shape { Center = center, Inner = inner, Outer = outer, Angle = angle, Arc = arc });
            return mark;
        }

        /// <param name="lane">直線攻擊：用箭頭的預告圖。</param>
        public static FloorMark Box(Vector2 center, Vector2 size, float angle, bool lane = false)
        {
            FloorMark mark = Create();
            mark._renderer.sprite = ShapeSprites.Box;
            if (lane && SkillFx.Picture("tele_lane") != null)
            {
                mark._renderer.sprite = SkillFx.Picture("tele_lane");
                mark._art = true;
                mark._lane = true;
                mark.AddFill();
            }

            mark.Set(new Shape { IsBox = true, Center = center, Size = size, Angle = angle });
            return mark;
        }

        private static FloorMark Create()
        {
            var go = new GameObject("FloorMark");
            var mark = go.AddComponent<FloorMark>();
            mark._renderer = go.AddComponent<SpriteRenderer>();
            mark._renderer.sortingOrder = -18; // 在地板與危害區上面、角色下面
            mark.Dangerous = true;
            return mark;
        }

        private void Set(Shape shape)
        {
            _shape = shape;
            transform.position = new Vector3(shape.Center.x, shape.Center.y, 0f);
            if (_lane)
            {
                // 圖的軸心在左端
                transform.position -= (Vector3)(VectorUtil.Rotate(Vector2.right, shape.Angle) * (shape.Size.x * 0.5f));
            }

            transform.rotation = Quaternion.Euler(0f, 0f, shape.Angle + _turn);
            Fit();
            Paint(Danger, 0.25f);
        }

        /// <summary>依圖的大小換算倍率，畫出來的範圍和判定相同。</summary>
        private void Fit()
        {
            Vector2 size = _renderer.sprite.bounds.size;
            transform.localScale = _shape.IsBox
                ? new Vector3(_shape.Size.x / size.x, _shape.Size.y / size.y, 1f)
                : new Vector3(_shape.Outer * 2f / size.x, _shape.Outer * 2f / size.y, 1f);
        }

        private void WearSector(float ratio, float arc)
        {
            bool ring = Mathf.Abs(ratio - 0.49f) < 0.02f;
            string key = arc >= 360f ? (ratio <= 0f ? "tele_circle" : ring ? "tele_ring" : null)
                : ratio > 0f ? null
                : Mathf.Approximately(arc, 140f) ? "tele_arc140"
                : Mathf.Approximately(arc, 180f) ? "tele_half"
                : Mathf.Approximately(arc, 90f) ? "tele_quarter" : null;
            Sprite picture = key != null ? SkillFx.Picture(key) : null;
            if (picture == null)
            {
                return;
            }

            _renderer.sprite = picture;
            _art = true;
            _turn = arc < 135f ? -45f : 0f; // 四分之一圓的圖是 0–90 度
            if (ratio <= 0f)
            {
                AddFill();
            }
        }

        private void AddFill()
        {
            var go = new GameObject("Fill");
            go.transform.SetParent(transform, false);
            _fill = go.AddComponent<SpriteRenderer>();
            _fill.sprite = _renderer.sprite;
            _fill.sortingOrder = _renderer.sortingOrder;
            _fill.enabled = false;
        }

        /// <summary>方形範圍換成整張的圖（地板格），照範圍拉伸；之後用 Paint(白色) 顯示原本的顏色。</summary>
        public bool Wear(string key)
        {
            Sprite picture = SkillFx.Picture(key);
            if (picture == null || !_shape.IsBox)
            {
                return false;
            }

            _renderer.sprite = picture;
            Fit();
            return true;
        }

        /// <summary>疊在範圍上的標記，跟著範圍移動；範圍生效時一起消失。</summary>
        public SkillFx Decorate(string key, float scale = 1f, float spin = 0f)
        {
            SkillFx art = SkillFx.Hold(key, transform.position, scale, SkillFx.Floor, transform);
            art.Spin = spin;
            return art;
        }

        /// <summary>收掉標記與倒數的填色，只留範圍本身。</summary>
        internal void Strip()
        {
            foreach (SkillFx art in GetComponentsInChildren<SkillFx>())
            {
                Destroy(art.gameObject);
            }

            if (_fill != null)
            {
                _fill.enabled = false;
            }
        }

        public void MoveTo(Vector2 center)
        {
            _shape.Center = center;
            transform.position = new Vector3(center.x, center.y, 0f);
        }

        public bool Contains(Vector2 point)
        {
            return _shape.Depth(point) > 0f;
        }

        public void Paint(Color color, float alpha)
        {
            color.a = _art && alpha > 0f ? Mathf.Clamp01(alpha * 1.6f + 0.12f) : alpha; // 圖的內部比較透明
            _renderer.color = color;
        }

        /// <summary>預告：越接近生效越亮，最後閃爍。</summary>
        /// <param name="progress">0 = 剛出現，1 = 生效。</param>
        public void Warn(float progress)
        {
            float t = Mathf.Clamp01(progress);
            float blink = t > 0.7f ? 0.12f * Mathf.Sin(Time.time * 40f) : 0f;
            Paint(Danger, Mathf.Lerp(0.18f, 0.5f, t) + blink);
            if (_fill != null)
            {
                _fill.enabled = true;
                _fill.color = new Color(Danger.r, Danger.g, Danger.b, 0.4f);
                _fill.transform.localScale = _lane ? new Vector3(t, 1f, 1f) : new Vector3(t, t, 1f);
            }
        }

        private void OnEnable()
        {
            Marks.Add(this);
        }

        private void OnDisable()
        {
            Marks.Remove(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Marks.Clear();
        }
    }
}
