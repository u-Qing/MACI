using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 停電區（FR-10.19）：第 3 關「底層機房」與第 4 關「潛伏走廊」戰鬥時停電，只看得到自己周圍，清光後恢復。
    /// 黑幕是跟著玩家的一張圖，畫在怪物與掩體之上、子彈之下，所以彈幕、傷害數字與準星在暗處仍然看得到。
    /// 只影響畫面，怪物的行為與數值不變。由 LevelExtras 在正式關卡自動建立。
    /// </summary>
    public class Blackout : MonoBehaviour
    {
        public const float ClearRadius = 4f;
        public const float DarkRadius = 7.5f;
        public const float Darkness = 0.94f;

        private const int Order = 40;       // 角色 2–28、光束 29、拾取物 30；子彈 50
        private const float Size = 80f;     // 比 21:9 的畫面大，玩家靠近地圖邊緣時也蓋得滿
        private const int Pixels = 512;
        private const float FadeSeconds = 0.9f;
        private const float FlickerSeconds = 0.6f;

        private Sector _sector;
        private SpriteRenderer _cover;
        private Texture2D _texture;
        private float _alpha;
        private float _age;
        private bool _dark;

        /// <summary>目前正在停電。</summary>
        public static bool IsDark { get; private set; }

        /// <summary>這一關停電的區域；沒有時為 -1。</summary>
        public static int SectorOf(string levelId)
        {
            return levelId == "level3" ? 0 : levelId == "level4" ? 2 : -1;
        }

        /// <summary>離玩家這麼遠的地方有多暗。</summary>
        public static float AlphaAt(float distance)
        {
            return Darkness * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClearRadius, DarkRadius, distance));
        }

        private void Start()
        {
            LevelManager manager = LevelManager.Instance;
            int index = manager != null && manager.Level != null ? SectorOf(manager.Level.levelId) : -1;
            if (!Extras.Blackout || !Extras.Active || ArenaMode.Active || index < 0 || index >= manager.Sectors.Count)
            {
                enabled = false;
                return;
            }

            _sector = manager.Sectors[index];
        }

        private void OnDestroy()
        {
            IsDark = false;
            if (_cover != null)
            {
                Destroy(_cover.sprite);
            }

            if (_texture != null)
            {
                Destroy(_texture);
            }
        }

        private void LateUpdate()
        {
            PlayerController player = PlayerController.Instance;
            bool dark = player != null && player.IsAlive && _sector.State == Sector.Phase.Running && !LevelManager.Instance.Ended;
            if (dark != _dark)
            {
                Switch(dark);
            }

            if (_cover == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            _age += dt;
            _alpha = Mathf.MoveTowards(_alpha, _dark ? 1f : 0f, dt / FadeSeconds);
            bool flicker = _dark && _age < FlickerSeconds && Mathf.Repeat(_age * 9f, 1f) < 0.45f;
            _cover.enabled = _alpha > 0f && !flicker;
            _cover.color = new Color(1f, 1f, 1f, _alpha);
            if (player != null)
            {
                Vector3 p = player.transform.position;
                _cover.transform.position = new Vector3(p.x, p.y, 0f);
            }
        }

        private void Switch(bool dark)
        {
            _dark = dark;
            IsDark = dark;
            _age = 0f;
            if (dark && _cover == null)
            {
                Create();
            }

            if (dark)
            {
                NoticeUI.Show("停電了！只看得到自己周圍，子彈仍然會發光", 3f);
                AudioManager.PlaySfx(Sfx.Blackout);
            }
            else if (_sector.State == Sector.Phase.Cleared)
            {
                NoticeUI.Show("電力恢復", 1.6f);
                AudioManager.PlaySfx(Sfx.PowerOn);
            }

            Debug.Log("[Blackout] 「" + _sector.DisplayName + "」" + (dark ? "停電" : "恢復供電"));
        }

        /// <summary>黑幕用程式產生：中間透明、外圍變暗。</summary>
        private void Create()
        {
            _texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false);
            _texture.wrapMode = TextureWrapMode.Clamp;
            _texture.filterMode = FilterMode.Bilinear;
            var colors = new Color32[Pixels * Pixels];
            float unit = Size / Pixels;
            for (int y = 0; y < Pixels; y++)
            {
                for (int x = 0; x < Pixels; x++)
                {
                    float dx = (x + 0.5f - Pixels * 0.5f) * unit;
                    float dy = (y + 0.5f - Pixels * 0.5f) * unit;
                    colors[y * Pixels + x] = new Color(0.008f, 0.012f, 0.035f, AlphaAt(Mathf.Sqrt(dx * dx + dy * dy)));
                }
            }

            _texture.SetPixels32(colors);
            _texture.Apply(false, true);

            var go = new GameObject("BlackoutCover");
            go.transform.SetParent(transform, false);
            _cover = go.AddComponent<SpriteRenderer>();
            _cover.sprite = Sprite.Create(_texture, new Rect(0f, 0f, Pixels, Pixels), new Vector2(0.5f, 0.5f), Pixels / Size, 0, SpriteMeshType.FullRect);
            _cover.sortingOrder = Order;
            _cover.enabled = false;
        }
    }
}
