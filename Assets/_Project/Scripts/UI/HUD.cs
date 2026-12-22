using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 戰鬥 HUD v1（SDD §3.13、T09）：左上血條與核心數，底部技能列留位（Q／E／R）。
    /// 核心數由 ResourceSystem 呼叫 SetCores(持有, 本次)；技能冷卻由 T18／T21 呼叫 SetSkillCooldown。
    /// Canvas 用 Scale With Screen Size 1920×1080、Match 0.5（TC-UI-01）。
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [SerializeField] private Image hpFill;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private TMP_Text coreText;
        [Tooltip("技能冷卻遮罩（Image Type = Filled），順序 Q、E、R。")]
        [SerializeField] private Image[] skillCooldownMasks = new Image[3];
        [SerializeField] private TMP_Text[] skillLabels = new TMP_Text[3];

        private PlayerController _player;

        public static HUD Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            for (int i = 0; i < skillCooldownMasks.Length; i++)
            {
                SetSkillCooldown(i, 0f);
            }
        }

        private void Start()
        {
            Bind(PlayerController.Instance);
            ResourceSystem resources = ResourceSystem.Instance;
            if (resources != null)
            {
                SetCores(resources.EnergyCores, resources.RunCores);
            }
            else
            {
                SetCores(0);
            }
        }

        private void OnDestroy()
        {
            Unbind();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>改綁定的玩家（重生或換場景時用）。</summary>
        public void Bind(PlayerController player)
        {
            Unbind();
            _player = player;
            if (_player == null)
            {
                return;
            }

            _player.OnHpChanged += HandleHpChanged;
            HandleHpChanged(_player.Hp, _player.MaxHp);
        }

        public void SetCores(int value)
        {
            if (coreText != null)
            {
                coreText.text = "核心 " + value;
            }
        }

        /// <summary>持有數＋本次拾取（尚未結算的部分以「+n」顯示）。</summary>
        public void SetCores(int held, int run)
        {
            if (coreText != null)
            {
                coreText.text = run > 0 ? "核心 " + held + "  +" + run : "核心 " + held;
            }
        }

        /// <param name="slot">0 = Q、1 = E、2 = R</param>
        /// <param name="remainingRatio">剩餘冷卻比例，1 = 剛施放、0 = 可用。</param>
        public void SetSkillCooldown(int slot, float remainingRatio)
        {
            if (slot < 0 || slot >= skillCooldownMasks.Length || skillCooldownMasks[slot] == null)
            {
                return;
            }

            skillCooldownMasks[slot].fillAmount = Mathf.Clamp01(remainingRatio);
        }

        /// <summary>技能列文字（例如鎖定時顯示「未解鎖」）。</summary>
        public void SetSkillLabel(int slot, string text)
        {
            if (slot < 0 || slot >= skillLabels.Length || skillLabels[slot] == null)
            {
                return;
            }

            skillLabels[slot].text = text;
        }

        private void Unbind()
        {
            if (_player != null)
            {
                _player.OnHpChanged -= HandleHpChanged;
            }

            _player = null;
        }

        private void HandleHpChanged(int hp, int maxHp)
        {
            if (hpFill != null)
            {
                hpFill.fillAmount = maxHp > 0 ? (float)hp / maxHp : 0f;
            }

            if (hpText != null)
            {
                hpText.text = hp + " / " + maxHp;
            }
        }
    }
}
