using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 精準閃避（FR-10.1）：子彈或怪物快打中時才閃避，或用閃避的無敵時間穿過攻擊，就觸發短暫慢動作與反擊加成。
    /// 反擊期間傷害 ×1.5，持續 2 秒，腳下有一圈會縮小的金色光環。每次閃避最多觸發一次；閃避本身的無敵與冷卻不變。
    /// 由 LevelExtras 在正式關卡自動建立，Sandbox 沒有。
    /// </summary>
    public class PerfectDodge : MonoBehaviour
    {
        public const string SeenKey = "perfect_dodge";

        private const float SlowScale = 0.3f;
        private const float SlowSeconds = 0.35f;
        private const float SlowInterval = 2f; // 彈幕很密時不要一直慢動作
        private const float LabelSeconds = 0.75f;

        private static readonly Color Gold = new Color(1f, 0.82f, 0.3f, 1f);

        private readonly List<Projectile> _bullets = new List<Projectile>();
        private PlayerController _player;
        private CircleMark _ring;
        private TextMeshPro _label;
        private float _labelLeft;
        private float _counterLeft;
        private float _slowReadyAt;
        private bool _rewarded;

        public static PerfectDodge Instance { get; private set; }

        /// <summary>精準閃避成功時觸發（幻影的「連續破解」）。</summary>
        public static event System.Action Rewarded;

        /// <summary>這一場成功的次數。</summary>
        public int Count { get; private set; }

        private static bool Enabled
        {
            get { return Extras.PerfectDodge && Extras.Active; }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _player = PlayerController.Instance;
            if (_player == null)
            {
                enabled = false;
                return;
            }

            _player.DodgeStarted += HandleDodge;
            _player.HitDodged += HandleHit;
            _ring = CircleMark.Create("CounterRing", 5);
            _label = CreateLabel();
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.DodgeStarted -= HandleDodge;
                _player.HitDodged -= HandleHit;
            }

            if (_ring != null)
            {
                Destroy(_ring.gameObject);
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private TextMeshPro CreateLabel()
        {
            var go = new GameObject("PerfectDodgeLabel");
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<TextMeshPro>();
            TMP_FontAsset font = UiKit.SceneFont();
            if (font != null)
            {
                text.font = font;
            }

            text.rectTransform.sizeDelta = new Vector2(6f, 1.2f);
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 5.2f;
            text.fontStyle = FontStyles.Bold;
            text.text = "精準閃避！";
            go.GetComponent<MeshRenderer>().sortingOrder = 125;
            go.SetActive(false);
            return text;
        }

        // ---------------- 判定 ----------------

        private void HandleDodge()
        {
            _rewarded = false;
            if (Enabled && Threatened())
            {
                Reward();
            }
        }

        /// <summary>閃避期間真的有攻擊打到身上，被無敵擋下。</summary>
        private void HandleHit(int amount)
        {
            if (Enabled && !_rewarded)
            {
                Reward();
            }
        }

        private bool Threatened()
        {
            Vector2 position = _player.transform.position;
            float window = PerfectDodgeRules.Window + (_player.Kit != null ? _player.Kit.DodgeWindow : 0f);
            BulletQuery.Collect(_bullets);
            foreach (Projectile bullet in _bullets)
            {
                if (PerfectDodgeRules.WillHit((Vector2)bullet.transform.position - position, bullet.Direction * bullet.Speed,
                        PerfectDodgeRules.BulletReach, window))
                {
                    return true;
                }
            }

            Sector sector = LevelManager.Instance != null ? LevelManager.Instance.CurrentSector : null;
            if (sector == null)
            {
                return false;
            }

            foreach (EnemyBase enemy in sector.Enemies)
            {
                if (enemy == null || !enemy.IsActive)
                {
                    continue;
                }

                Vector2 velocity = Rb2DCompat.GetVelocity(enemy.GetComponent<Rigidbody2D>());
                if (PerfectDodgeRules.WillHit(enemy.Position - position, velocity, PerfectDodgeRules.BodyReach, window))
                {
                    return true;
                }
            }

            return false;
        }

        // ---------------- 獎勵 ----------------

        private void Reward()
        {
            _rewarded = true;
            Count++;
            if (Debug.isDebugBuild)
            {
                Debug.Log("[Dodge] 精準閃避，這一場第 " + Count + " 次");
            }

            RunModifiers modifiers = _player.Modifiers;
            BeginCounter();
            if (Time.unscaledTime >= _slowReadyAt)
            {
                _slowReadyAt = Time.unscaledTime + SlowInterval;
                TimeFx.Slow(SlowScale, SlowSeconds);
            }

            Vector2 position = _player.transform.position;
            RingBurst.Play(position, 2.2f, Gold);
            AudioManager.PlaySfx(Sfx.PerfectDodge);
            _labelLeft = LabelSeconds;
            _label.transform.position = new Vector3(position.x, position.y + 0.9f, 0f);
            _label.gameObject.SetActive(true);
            ExplainOnce(modifiers);
            if (Rewarded != null)
            {
                Rewarded();
            }
        }

        /// <summary>進入反擊狀態（傷害加成與腳下的光環）；幻影的「相位反擊」也會呼叫。</summary>
        public void BeginCounter()
        {
            if (_player == null || !Enabled)
            {
                return;
            }

            _player.Modifiers.Countering = true;
            _counterLeft = _player.Modifiers.CounterSeconds;
        }

        /// <summary>第一次成功時說明效果。教學正在用提示列時先不顯示，留到下一次。</summary>
        private static void ExplainOnce(RunModifiers modifiers)
        {
            SaveSystem save = SaveSystem.Instance;
            LevelOverlayUI overlay = LevelOverlayUI.Instance;
            if (overlay == null || overlay.HintBusy || save == null || save.Data == null || save.Data.HasSeen(SeenKey))
            {
                return;
            }

            save.Data.MarkSeen(SeenKey); // 跟著下一次存檔寫入
            overlay.ShowHint("hint_dodge", "精準閃避：" + Mathf.RoundToInt(modifiers.CounterSeconds) + " 秒內傷害 +" +
                Mathf.RoundToInt((modifiers.CounterDamage - 1f) * 100f) + "%", string.Empty, 3.5f);
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f)
            {
                return; // 暫停中
            }

            UpdateLabel(Time.unscaledDeltaTime); // 慢動作時文字照常消失
            if (_counterLeft <= 0f)
            {
                return;
            }

            _counterLeft -= Time.deltaTime;
            if (_counterLeft <= 0f || !_player.IsAlive)
            {
                _counterLeft = 0f;
                _player.Modifiers.Countering = false;
                _ring.Hide();
                return;
            }

            float ratio = Mathf.Clamp01(_counterLeft / Mathf.Max(0.1f, _player.Modifiers.CounterSeconds));
            Color color = Gold;
            color.a = 0.45f + 0.4f * ratio;
            _ring.Show(_player.transform.position, Mathf.Lerp(0.55f, 1.05f, ratio), color);
        }

        private void UpdateLabel(float dt)
        {
            if (_labelLeft <= 0f)
            {
                return;
            }

            _labelLeft -= dt;
            if (_labelLeft <= 0f)
            {
                _label.gameObject.SetActive(false);
                return;
            }

            float t = 1f - _labelLeft / LabelSeconds;
            _label.transform.position += new Vector3(0f, 0.9f * dt, 0f);
            _label.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, Mathf.Clamp01(t * 5f));
            Color color = Gold;
            color.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            _label.color = color;
        }
    }
}
