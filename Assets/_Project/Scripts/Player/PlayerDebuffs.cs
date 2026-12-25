using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 玩家的負面狀態（FR-4.4）：定身、反向操作、減速，只影響移動，仍可射擊與施放技能。
    /// 定身可以用 Space 閃避掙脫（SDD §3.4 死鎖束縛）。第一次需要時自動加到玩家身上。
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerDebuffs : MonoBehaviour
    {
        private const float SlowFactor = 0.55f;

        private PlayerController _player;
        private SpriteRenderer _bindVisual;
        private SkillFx _reverse;
        private bool _wasBound;
        private float _bindLeft;
        private float _invertLeft;
        private float _slowLeft;

        public bool IsBound
        {
            get { return _bindLeft > 0f; }
        }

        public bool IsInverted
        {
            get { return _invertLeft > 0f; }
        }

        public static PlayerDebuffs For(PlayerController player)
        {
            var debuffs = player.GetComponent<PlayerDebuffs>();
            return debuffs != null ? debuffs : player.gameObject.AddComponent<PlayerDebuffs>();
        }

        /// <summary>移動倍率：定身 0、反向 -1、減速 0.55，可疊加（反向＋減速 = -0.55）。</summary>
        public static float MoveMultiplier(bool bound, bool inverted, bool slowed)
        {
            if (bound)
            {
                return 0f;
            }

            return (inverted ? -1f : 1f) * (slowed ? SlowFactor : 1f);
        }

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
        }

        /// <param name="visual">綁在玩家身上的鎖鏈圖，可為 null。</param>
        public void Bind(float seconds, Sprite visual)
        {
            if (!_player.IsAlive || _player.IsDodgeInvincible)
            {
                return;
            }

            _bindLeft = Mathf.Max(_bindLeft, seconds);
            if (visual != null && !_wasBound)
            {
                SkillFx.Play("deadlock_bind", transform.position, 0.4f, 0f, 1f, SkillFx.Above, null, transform);
            }

            _wasBound = visual != null;
            ShowBind(visual);
            NoticeUI.Show("被死鎖束縛！按 Space 掙脫", seconds);
            Apply();
        }

        public void Invert(float seconds)
        {
            if (!_player.IsAlive)
            {
                return;
            }

            _invertLeft = Mathf.Max(_invertLeft, seconds);
            NoticeUI.Show("落入釣魚陷阱：操作反轉", seconds);
            Apply();
        }

        public void Slow(float seconds)
        {
            _slowLeft = Mathf.Max(_slowLeft, seconds);
            Apply();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _bindLeft = _player.IsDodgeInvincible ? 0f : Mathf.Max(0f, _bindLeft - dt);
            _invertLeft = Mathf.Max(0f, _invertLeft - dt);
            _slowLeft = Mathf.Max(0f, _slowLeft - dt);
            Apply();
            if (_wasBound && !IsBound)
            {
                _wasBound = false;
                SkillFx.Play("deadlock_break", transform.position, 0.4f, 0f, 1f, SkillFx.Above, null, transform);
            }
        }

        private void OnDisable()
        {
            _bindLeft = 0f;
            _invertLeft = 0f;
            _slowLeft = 0f;
            Apply();
        }

        private void Apply()
        {
            _player.DebuffMoveMultiplier = MoveMultiplier(IsBound, IsInverted, _slowLeft > 0f);
            if (_bindVisual != null)
            {
                _bindVisual.enabled = IsBound;
            }

            if (IsInverted && _reverse == null)
            {
                _reverse = SkillFx.Hold("debuff_reverse", (Vector2)transform.position + Vector2.up * 1.25f, 1f, SkillFx.Above, transform);
            }

            if (_reverse != null)
            {
                _reverse.Paint(Color.white, IsInverted ? 1f : 0f);
            }
        }

        private void ShowBind(Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }

            if (_bindVisual == null)
            {
                var go = new GameObject("BindVisual");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, -0.15f, 0f);
                _bindVisual = go.AddComponent<SpriteRenderer>();
                _bindVisual.sortingOrder = 16;
            }

            _bindVisual.sprite = sprite;
        }
    }
}
