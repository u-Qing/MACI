using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Boss 外觀：觸手／爪子影格、眼睛盯著玩家、出招時換成蓄力眼並微微放大、部位破壞硬直時抖動、
    /// 血量低於一半時出現裂痕並加快動作（和 Boss 第二首 BGM 同時）、擊敗後傾倒。顏色閃爍仍由 BossController 控制。
    /// </summary>
    [RequireComponent(typeof(BossController))]
    public class BossVisual : CharacterVisual
    {
        [SerializeField] private SpriteRenderer cracks;
        [SerializeField, Range(0f, 1f)] private float lowHpRatio = 0.5f;

        private BossController _boss;
        private string _lastAttack = string.Empty;
        private float _crackTime;
        private int _lastHp;

        protected override void Awake()
        {
            base.Awake();
            _boss = GetComponent<BossController>();
            if (cracks != null)
            {
                cracks.enabled = false;
            }
        }

        private void OnEnable()
        {
            _boss.OnHpChanged += HandleHp;
            _lastHp = int.MaxValue;
        }

        private void OnDisable()
        {
            _boss.OnHpChanged -= HandleHp;
        }

        private void HandleHp(int hp, int max)
        {
            if (hp < _lastHp)
            {
                Flash(0.22f, 0.06f); // Boss 一直被打，閃白要淡，裂痕與蓄力眼才看得到
            }

            _lastHp = hp;
        }

        private void LateUpdate()
        {
            // 擊敗後進入結算，timeScale 為 0，傾倒動畫改用實際時間
            bool alive = _boss.IsAlive;
            float dt = alive ? Time.deltaTime : Time.unscaledDeltaTime;
            PlayerController player = PlayerController.Instance;
            Vector2 toPlayer = player != null ? (Vector2)(player.transform.position - transform.position) : Vector2.down;
            bool activated = _boss.IsActivated;
            bool staggered = _boss.StateName == "Stagger";
            bool low = _boss.MaxHp > 0 && _boss.Hp < _boss.MaxHp * lowHpRatio;

            string attack = _boss.CurrentAttackId;
            bool attacking = !string.IsNullOrEmpty(attack);
            if (attacking && attack != _lastAttack)
            {
                Punch(-0.07f); // 起手：拉高一下，提醒玩家
            }

            _lastAttack = attack;

            float speed = !alive || staggered ? 0f : (!activated ? 0.35f : (low ? 1.5f : 1f));
            Animate(dt, speed, activated ? toPlayer : Vector2.zero, attacking, alive ? 0f : -14f, staggered ? 0.07f : 0f);
            SyncLayers(alive, activated ? Color.white : new Color(0.45f, 0.45f, 0.55f, 1f));

            if (cracks != null)
            {
                _crackTime += dt;
                cracks.enabled = alive && low;
                cracks.color = new Color(1f, 1f, 1f, 0.7f + 0.3f * Mathf.Sin(_crackTime * 7f));
            }
        }
    }
}
