using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// 怪物與 Boss 的圖片特效（FxTable、Resources/BossFx、EnemyFx）。只負責外觀，不影響判定。
    /// - Play：播一次就收回共用池；沒有圖時回傳 null，呼叫端保留原本程式畫的圖形。
    /// - Hold：放著不動或循環播放，由呼叫端銷毀（Boss 技能交給 SkillScope.Keep）。
    /// </summary>
    public sealed class SkillFx : MonoBehaviour
    {
        /// <summary>圖層：角色在 2–28，子彈在 50。</summary>
        public const int Floor = -16;
        public const int Under = 1;
        public const int Above = 45;

        private const int Capacity = 64;
        private static readonly Sprite[] None = new Sprite[0];
        private static readonly Dictionary<string, FxTable.Entry> Index = new Dictionary<string, FxTable.Entry>();
        private static readonly Dictionary<string, Sprite[]> Cache = new Dictionary<string, Sprite[]>();
        private static readonly List<SkillFx> Pool = new List<SkillFx>();
        private static int _next;

        private SpriteRenderer _renderer;
        private Sprite[] _frames = None;
        private Transform _follow;
        private Color _tint = Color.white;
        private bool _held;
        private bool _reverse;
        private bool _lash;
        private float _age;
        private float _seconds = 1f;
        private float _scale = 1f;

        /// <summary>循環播放每秒幾張；0 為停在第一張。</summary>
        public float Fps { get; set; }

        /// <summary>每秒轉幾度。</summary>
        public float Spin { get; set; }

        /// <summary>有圖可以顯示。</summary>
        public bool Ready
        {
            get { return _frames.Length > 0; }
        }

        // ---------------- 讀圖 ----------------

        /// <summary>一種特效的全部影格；沒有圖時為空陣列。</summary>
        public static Sprite[] Frames(string key)
        {
            Sprite[] frames;
            if (Cache.TryGetValue(key, out frames))
            {
                return frames;
            }

            FxTable.Entry entry;
            frames = None;
            if (Find(key, out entry))
            {
                frames = new Sprite[entry.Frames];
                for (int i = 0; i < frames.Length; i++)
                {
                    frames[i] = Resources.Load<Sprite>(PathOf(entry, i));
                    if (frames[i] == null)
                    {
                        frames = None; // 少一張就整組不用
                        break;
                    }
                }
            }

            Cache[key] = frames;
            return frames;
        }

        public static Sprite Picture(string key)
        {
            Sprite[] frames = Frames(key);
            return frames.Length > 0 ? frames[0] : null;
        }

        public static string PathOf(FxTable.Entry entry, int frame)
        {
            return entry.Folder + "/" + entry.Key + (entry.Frames > 1 ? "_" + frame : string.Empty);
        }

        private static bool Find(string key, out FxTable.Entry entry)
        {
            if (Index.Count == 0)
            {
                foreach (FxTable.Entry item in FxTable.All)
                {
                    Index[item.Key] = item;
                }
            }

            return Index.TryGetValue(key, out entry);
        }

        // ---------------- 播一次 ----------------

        public static SkillFx Play(string key, Vector2 position, float seconds, float angle = 0f, float scale = 1f, int order = Above,
            Color? tint = null, Transform follow = null, bool flip = false, bool reverse = false)
        {
            return Begin(Frames(key), position, seconds, angle, scale, order, tint, follow, flip, reverse);
        }

        /// <summary>只播其中幾張（分裂前、分裂後）。</summary>
        public static SkillFx PlayRange(string key, int from, int count, Vector2 position, float seconds, Transform follow = null)
        {
            Sprite[] all = Frames(key);
            if (all.Length < from + count)
            {
                return null;
            }

            var part = new Sprite[count];
            System.Array.Copy(all, from, part, 0, count);
            return Begin(part, position, seconds, 0f, 1f, Above, null, follow, false, false);
        }

        /// <summary>甩出去再收回（鎖鏈）：0.08 秒伸長、最後 0.16 秒收回。</summary>
        public static SkillFx Lash(string key, Vector2 position, float angle)
        {
            SkillFx effect = Play(key, position, 0.32f, angle);
            if (effect != null)
            {
                effect._lash = true;
                effect.Apply();
            }

            return effect;
        }

        private static SkillFx Begin(Sprite[] frames, Vector2 position, float seconds, float angle, float scale, int order,
            Color? tint, Transform follow, bool flip, bool reverse)
        {
            if (frames.Length == 0)
            {
                return null;
            }

            SkillFx effect = Next();
            effect.transform.position = new Vector3(position.x, position.y, 0f);
            effect.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            effect._frames = frames;
            effect._follow = follow;
            effect._tint = tint.HasValue ? tint.Value : Color.white;
            effect._reverse = reverse;
            effect._lash = false;
            effect._age = 0f;
            effect._seconds = Mathf.Max(0.02f, seconds);
            effect._scale = scale;
            effect._renderer.sortingOrder = order;
            effect._renderer.flipY = flip;
            effect._renderer.enabled = true;
            effect.Apply();
            return effect;
        }

        private static SkillFx Next()
        {
            Pool.RemoveAll(item => item == null); // 換場景後舊的已被銷毀
            foreach (SkillFx item in Pool)
            {
                if (!item._renderer.enabled)
                {
                    return item;
                }
            }

            if (Pool.Count < Capacity)
            {
                SkillFx created = Create("SkillFx");
                Pool.Add(created);
                return created;
            }

            _next = (_next + 1) % Pool.Count;
            return Pool[_next];
        }

        private static SkillFx Create(string objectName)
        {
            var go = new GameObject(objectName);
            var effect = go.AddComponent<SkillFx>();
            effect._renderer = go.AddComponent<SpriteRenderer>();
            effect._renderer.enabled = false;
            return effect;
        }

        // ---------------- 放著 ----------------

        /// <summary>一直顯示到被銷毀。沒有圖時物件仍會建立，但 Ready 為 false、不顯示。</summary>
        /// <param name="parent">跟著移動與銷毀；大小不受 parent 縮放影響。</param>
        public static SkillFx Hold(string key, Vector2 position, float scale = 1f, int order = Floor, Transform parent = null)
        {
            SkillFx effect = Create("Fx_" + key);
            effect._held = true;
            effect._renderer.sortingOrder = order;
            effect.transform.position = new Vector3(position.x, position.y, 0f);
            if (parent != null)
            {
                effect.transform.SetParent(parent, true);
            }

            effect.Resize(scale);
            effect.Switch(key);
            return effect;
        }

        /// <summary>換成另一種圖。</summary>
        public void Switch(string key)
        {
            _frames = Frames(key);
            _renderer.sprite = Ready ? _frames[0] : null;
            _renderer.enabled = Ready;
        }

        public void Resize(float scale)
        {
            Vector3 outer = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(scale / Mathf.Max(0.001f, Mathf.Abs(outer.x)), scale / Mathf.Max(0.001f, Mathf.Abs(outer.y)), 1f);
        }

        public void MoveTo(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
        }

        public void Turn(float angle)
        {
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void Paint(Color color, float alpha)
        {
            color.a = alpha;
            _renderer.color = color;
        }

        /// <summary>重複鋪滿 size 的範圍。</summary>
        public void Tile(Vector2 size)
        {
            _renderer.drawMode = SpriteDrawMode.Tiled;
            _renderer.size = size;
        }

        // ---------------- 每幀 ----------------

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !_renderer.enabled)
            {
                return;
            }

            _age += dt;
            if (_held)
            {
                if (Spin != 0f)
                {
                    transform.Rotate(0f, 0f, Spin * dt);
                }

                if (Fps > 0f && _frames.Length > 1)
                {
                    _renderer.sprite = _frames[Mathf.FloorToInt(_age * Fps) % _frames.Length];
                }

                return;
            }

            if (_age >= _seconds)
            {
                _renderer.enabled = false;
                _follow = null;
                return;
            }

            Apply();
        }

        private void Apply()
        {
            if (_follow != null)
            {
                transform.position = _follow.position;
            }

            float t = Mathf.Clamp01(_age / _seconds);
            int index = Mathf.Min(_frames.Length - 1, Mathf.FloorToInt(t * _frames.Length));
            _renderer.sprite = _frames[_reverse ? _frames.Length - 1 - index : index];
            Color color = _tint;
            // 只有一張的慢慢淡出；多張的影格本身會散開，只在最後收掉
            color.a *= _frames.Length == 1 ? 1f - t * t : Mathf.Clamp01((1f - t) * 5f);
            _renderer.color = _lash ? _tint : color;
            float length = 1f;
            if (_lash)
            {
                length = Mathf.Min(Mathf.Clamp01(_age / 0.08f + 0.15f), Mathf.Clamp01((_seconds - _age) / 0.16f));
            }

            transform.localScale = new Vector3(_scale * length, _scale, 1f);
        }

        // ---------------- 預先讀取 ----------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Pool.Clear();
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        /// <summary>進關卡時分批讀取，第一次出招才不會卡一下。</summary>
        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (LevelManager.Instance == null)
            {
                return;
            }

            var go = new GameObject("[FxPreload]");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<FxPreload>();
        }

        /// <summary>這一關會用到的圖。第五關有四種守關者與總複習，全部都要。</summary>
        public static bool UsedIn(FxTable.Entry entry, int level)
        {
            string[] owners = { "neuro_", "ransom_", "byz_", "quantum_", "root_" };
            string key = entry.Key.StartsWith("title_") ? entry.Key.Substring(6) + "_" : entry.Key;
            for (int i = 0; i < owners.Length; i++)
            {
                if (key.StartsWith(owners[i]))
                {
                    return level == i + 1 || level >= 5;
                }
            }

            return true;
        }

        private sealed class FxPreload : MonoBehaviour
        {
            private IEnumerator Start()
            {
                yield return null;
                LevelData level = LevelManager.Instance != null ? LevelManager.Instance.Level : null;
                int number = level != null ? level.levelNumber : 5;
                foreach (FxTable.Entry entry in FxTable.All)
                {
                    if (!UsedIn(entry, number) || Cache.ContainsKey(entry.Key))
                    {
                        continue;
                    }

                    for (int i = 0; i < entry.Frames; i++)
                    {
                        yield return Resources.LoadAsync<Sprite>(PathOf(entry, i));
                    }

                    Frames(entry.Key); // 已經在記憶體裡，只是記到表中
                }

                yield return SkillMedia.Preload();
                Destroy(gameObject);
            }
        }
    }
}
