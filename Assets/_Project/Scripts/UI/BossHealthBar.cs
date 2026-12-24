using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// HUD v2 的 Boss 血條（FR-4.9、SDD §3.13、T21）：畫面上方中央，Boss 啟動後出現、死亡後淡出。
    /// 顯示名稱、總 HP（含延遲的白色殘影）、部位破壞數。輪詢 BossController.Current，不需要在場景裡連線。
    /// </summary>
    public class BossHealthBar : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image fill;
        [SerializeField] private Image trail;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text partsText;
        [SerializeField, Min(0.1f)] private float trailSpeed = 0.6f;
        [SerializeField, Min(0.1f)] private float fadeSpeed = 3f;

        private float _trailAmount = 1f;
        private BossController _boss;

        private void Awake()
        {
            if (group != null)
            {
                group.alpha = 0f;
            }
        }

        private void Update()
        {
            BossController boss = BossController.Current;
            if (boss != _boss)
            {
                _boss = boss;
                _trailAmount = 1f;
            }

            bool visible = _boss != null && _boss.IsActivated && _boss.IsAlive;
            float dt = Time.unscaledDeltaTime;
            if (group != null)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * dt);
            }

            if (_boss == null)
            {
                return;
            }

            float ratio = _boss.MaxHp > 0 ? Mathf.Clamp01((float)_boss.Hp / _boss.MaxHp) : 0f;
            if (fill != null)
            {
                fill.fillAmount = ratio;
            }

            _trailAmount = _trailAmount < ratio ? ratio : Mathf.MoveTowards(_trailAmount, ratio, trailSpeed * dt);
            if (trail != null)
            {
                trail.fillAmount = _trailAmount;
            }

            if (nameText != null)
            {
                string displayName = _boss.Data != null && !string.IsNullOrEmpty(_boss.Data.displayName) ? _boss.Data.displayName : _boss.name;
                string stagger = _boss.StateName != "Stagger" ? string.Empty
                    : BossController.StaggerBonusEnabled ? "　<color=#FFD24A>硬直 傷害 +50%</color>" : "　<color=#FFD24A>硬直</color>";
                nameText.text = displayName + stagger;
            }

            if (partsText != null)
            {
                partsText.text = _boss.TotalParts > 0 ? "部位破壞 " + _boss.PartsBroken + " / " + _boss.TotalParts : string.Empty;
            }
        }
    }
}
