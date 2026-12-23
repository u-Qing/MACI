using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// HUD 的輔助顯示（SDD §3.13）：血條依血量變色、低血量紅色暈影、閃避冷卻，以及技能冷卻秒數與可用外框。
    /// 只讀取玩家狀態，不影響遊戲數值；暫停時停在目前畫面。
    /// </summary>
    public class HudExtras : MonoBehaviour
    {
        public const float WarnRatio = 0.5f;
        public const float DangerRatio = 0.25f;

        [SerializeField] private Image hpFill;
        [SerializeField] private Image vignette;
        [SerializeField] private Image dodgeMask;
        [Tooltip("順序 Q、E、R。")]
        [SerializeField] private TMP_Text[] skillSeconds = new TMP_Text[0];
        [Tooltip("順序 Q、E、R、閃避。")]
        [SerializeField] private Image[] readyFrames = new Image[0];

        private static readonly Color Healthy = new Color(0.24f, 0.92f, 1f, 1f);
        private static readonly Color Warn = new Color(1f, 0.82f, 0.29f, 1f);
        private static readonly Color Danger = new Color(1f, 0.27f, 0.38f, 1f);

        private readonly bool[] _ready = { true, true, true, true };
        private readonly float[] _flash = new float[4];
        private readonly int[] _shownTenths = { -1, -1, -1 };
        private PlayerController _player;
        private PlayerSkillController _skills;
        private float _dodgeLeft;

        private void Update()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                return;
            }

            if (player != _player)
            {
                _player = player;
                _skills = player.GetComponent<PlayerSkillController>();
            }

            UpdateHealth();
            UpdateDodge();
            for (int slot = 0; slot < 3; slot++)
            {
                UpdateSkill(slot);
            }

            for (int i = 0; i < readyFrames.Length && i < _flash.Length; i++)
            {
                _flash[i] = Mathf.MoveTowards(_flash[i], 0f, Time.deltaTime * 2.2f);
                if (readyFrames[i] != null)
                {
                    readyFrames[i].color = new Color(0.62f, 0.98f, 1f, _flash[i]);
                }
            }
        }

        private void UpdateHealth()
        {
            float ratio = _player.MaxHp > 0 ? (float)_player.Hp / _player.MaxHp : 0f;
            if (hpFill != null)
            {
                hpFill.color = BarColor(ratio);
            }

            if (vignette != null)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 5f);
                vignette.color = new Color(1f, 0.1f, 0.2f, VignetteAlpha(ratio) * pulse);
            }
        }

        private void UpdateDodge()
        {
            bool ready = _player.DodgeReady;
            float cooldown = _player.Stats != null ? Mathf.Max(0.01f, _player.Stats.dodgeCooldown) : 1f;
            if (!ready && _ready[3])
            {
                _dodgeLeft = cooldown; // 剛閃避，開始倒數
            }

            _dodgeLeft = ready ? 0f : Mathf.Max(0f, _dodgeLeft - Time.deltaTime);
            if (dodgeMask != null)
            {
                dodgeMask.fillAmount = Mathf.Clamp01(_dodgeLeft / cooldown);
            }

            SetReady(3, ready);
        }

        private void UpdateSkill(int slot)
        {
            float left = _skills != null ? _skills.CooldownRemaining(slot) : 0f;
            SetReady(slot, left <= 0f);
            if (slot >= skillSeconds.Length || skillSeconds[slot] == null)
            {
                return;
            }

            int tenths = Mathf.CeilToInt(left * 10f);
            if (tenths == _shownTenths[slot])
            {
                return; // 數字沒變就不重組字串
            }

            _shownTenths[slot] = tenths;
            skillSeconds[slot].text = CooldownText(left);
        }

        private void SetReady(int index, bool ready)
        {
            if (ready && !_ready[index])
            {
                _flash[index] = 1f;
            }

            _ready[index] = ready;
        }

        /// <summary>血條顏色：高於 50% 青色、25–50% 黃色、25% 以下紅色。</summary>
        public static Color BarColor(float ratio)
        {
            return ratio > WarnRatio ? Healthy : ratio > DangerRatio ? Warn : Danger;
        }

        /// <summary>暈影不透明度：和心跳聲同一個門檻（LowHpAlert），剩三成時出現，越低越明顯，死亡時關閉。</summary>
        public static float VignetteAlpha(float ratio)
        {
            return ratio <= 0f || ratio > LowHpAlert.LowRatio ? 0f : Mathf.Lerp(0.75f, 0.25f, ratio / LowHpAlert.LowRatio);
        }

        /// <summary>3 秒以上顯示整數，以下顯示一位小數，0 不顯示。</summary>
        public static string CooldownText(float seconds)
        {
            if (seconds <= 0f)
            {
                return string.Empty;
            }

            return seconds >= 3f ? Mathf.CeilToInt(seconds).ToString()
                : (Mathf.Ceil(seconds * 10f) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
