using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 隱形：離玩家遠時幾乎透明，只剩影子；靠近到 revealDistance、蓄力或衝刺時現身，受擊後也會現形 1 秒。
    /// 零日突擊兵、APT 幽靈特工。只改外觀，碰撞與受傷照常。
    /// </summary>
    public class StealthBehaviour : EnemyBehaviour
    {
        [SerializeField, Min(0f)] private float revealDistance = 3.2f;
        [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0.12f;

        private CharacterVisual _visual;
        private DashBehaviour _dash;
        private float _revealLeft;
        private bool _hidden;

        protected override void OnBind()
        {
            _visual = GetComponent<CharacterVisual>();
            _dash = GetComponent<DashBehaviour>();
            Owner.OnHpChanged += HandleHpChanged;
        }

        private void OnDestroy()
        {
            if (Owner != null)
            {
                Owner.OnHpChanged -= HandleHpChanged;
            }
        }

        private void HandleHpChanged(int hp, int max)
        {
            _revealLeft = 1f;
        }

        public override void TickBehaviour(float deltaTime)
        {
            _revealLeft -= deltaTime;
            Vector2 toTarget;
            bool near = TryGetToTarget(out toTarget) && toTarget.magnitude <= revealDistance;
            bool attacking = _dash != null && (_dash.IsCharging || _dash.IsDashing);
            float goal = near || attacking || _revealLeft > 0f ? 1f : hiddenAlpha;
            if (_visual != null)
            {
                if (goal >= 1f && _hidden)
                {
                    _hidden = false;
                    AudioManager.PlaySfx(Sfx.Stealth);
                    EnemyFx.Reveal(Owner);
                }
                else if (goal < 1f && _visual.Alpha <= hiddenAlpha + 0.05f)
                {
                    _hidden = true;
                }

                _visual.Alpha = Mathf.MoveTowards(_visual.Alpha, goal, deltaTime * (goal > _visual.Alpha ? 8f : 1.5f));
            }
        }
    }
}
