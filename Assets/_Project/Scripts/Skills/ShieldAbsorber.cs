using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 電磁護盾（E，FR-3.2）：吸收 30 傷害、持續 3 秒，先於 HP 扣除。
    /// 掛在玩家身上（PlayerSkillController 會自動加上並呼叫 RefreshAbsorbers）。
    /// 全部吸收時玩家仍進入受擊無敵（規格補充 D，由 PlayerController 處理）。
    /// </summary>
    public class ShieldAbsorber : MonoBehaviour, IDamageAbsorber
    {
        [Tooltip("護盾外觀（可留空，PlayerSkillController 會建立預設的藍色光圈）。")]
        [SerializeField] private SpriteRenderer visual;

        private readonly ShieldMeter _meter = new ShieldMeter();

        /// <summary>時間到而結束時觸發，參數為剩下的吸收量；被打完時不觸發。</summary>
        public event System.Action<int> Expired;

        public bool Active
        {
            get { return _meter.Active; }
        }

        public int Remaining
        {
            get { return _meter.Remaining; }
        }

        public SpriteRenderer Visual
        {
            get { return visual; }
            set { visual = value; }
        }

        public void Activate(int amount, float duration)
        {
            _meter.Activate(amount, duration);
            RefreshVisual();
            Debug.Log("[Skill] 電磁護盾啟動：吸收 " + amount + "，" + duration.ToString("0.#") + " 秒");
        }

        public int Absorb(int amount)
        {
            if (!_meter.Active)
            {
                return amount;
            }

            int left = _meter.Absorb(amount);
            Debug.Log("[Skill] 護盾吸收 " + (amount - left) + "，護盾剩 " + _meter.Remaining);
            RefreshVisual();
            return left;
        }

        private void Update()
        {
            if (!_meter.Active)
            {
                return;
            }

            int left = _meter.Remaining;
            _meter.Tick(Time.deltaTime);
            if (!_meter.Active)
            {
                RefreshVisual();
                if (Expired != null)
                {
                    Expired(left);
                }

                return;
            }

            if (visual != null)
            {
                // 最後 0.75 秒閃爍提醒快消失
                bool blink = _meter.TimeLeft < 0.75f && Mathf.Repeat(_meter.TimeLeft, 0.16f) < 0.08f;
                visual.enabled = !blink;
            }
        }

        private void OnDisable()
        {
            _meter.Clear();
            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (visual != null)
            {
                visual.enabled = _meter.Active;
            }
        }
    }
}
