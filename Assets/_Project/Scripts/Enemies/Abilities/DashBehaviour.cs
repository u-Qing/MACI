using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 衝刺：玩家進入 abilityRange 後蓄力 abilityWindup 秒（顯示路徑），沿鎖定的方向直線衝出，靠接觸傷害攻擊，之後停頓。
    /// 過擬合幻影：連衝 3 次且只走 8 方位，方向鎖定後不會修正，抓到規律就能躲。防火牆穿透者：短距離穿刺。零日突擊兵：現身突刺。
    /// 必須放在移動類行為之後，衝刺時覆寫移動速度。
    /// </summary>
    public class DashBehaviour : EnemyBehaviour, IChargeCue
    {
        private enum Phase
        {
            Ready,
            Windup,
            Dashing,
            Recover
        }

        [SerializeField, Min(0.5f)] private float dashDistance = 5f;
        [SerializeField, Min(1f)] private float dashSpeed = 14f;
        [SerializeField, Min(1)] private int dashCount = 1;
        [Tooltip("方向對齊 8 方位（過擬合幻影）。")]
        [SerializeField] private bool snapToEight;
        [SerializeField, Min(0f)] private float recoverTime = 0.8f;
        [SerializeField] private Color lineColor = new Color(1f, 0.3f, 0.5f, 0.45f);

        private Phase _phase = Phase.Ready;
        private BeamLine _line;
        private Vector2 _direction;
        private float _timer;
        private float _left;
        private int _dashesLeft;

        public bool IsCharging
        {
            get { return _phase == Phase.Windup; }
        }

        public bool IsDashing
        {
            get { return _phase == Phase.Dashing; }
        }

        protected override void OnBind()
        {
            _timer = Data.abilityCooldown * UnityEngine.Random.Range(0.3f, 0.8f);
        }

        public override void TickBehaviour(float deltaTime)
        {
            _timer -= deltaTime;
            switch (_phase)
            {
                case Phase.Ready:
                    Vector2 toTarget;
                    if (_timer <= 0f && TryGetToTarget(out toTarget) && toTarget.magnitude <= Data.abilityRange)
                    {
                        _dashesLeft = dashCount;
                        BeginWindup(toTarget);
                    }

                    break;

                case Phase.Windup:
                    Owner.SetDesiredVelocity(Vector2.zero);
                    ShowLine();
                    if (_timer <= 0f)
                    {
                        HideLine();
                        _left = dashDistance;
                        _phase = Phase.Dashing;
                        AudioManager.PlaySfx(Sfx.EnemyDash);
                    }

                    break;

                case Phase.Dashing:
                    Owner.SetDesiredVelocity(_direction * dashSpeed);
                    _left -= dashSpeed * deltaTime;
                    if (_left <= 0f || !Steering.IsClear(Owner.Position, _direction, 0.3f))
                    {
                        EndDash();
                    }

                    break;

                case Phase.Recover:
                    Owner.SetDesiredVelocity(Vector2.zero);
                    if (_timer <= 0f)
                    {
                        _phase = Phase.Ready;
                        _timer = Data.abilityCooldown;
                    }

                    break;
            }
        }

        private void BeginWindup(Vector2 toTarget)
        {
            _direction = snapToEight ? EnemyTools.SnapToEight(toTarget) : VectorUtil.SafeNormalize(toTarget, Vector2.down);
            _phase = Phase.Windup;
            _timer = Data.abilityWindup;
            AudioManager.PlaySfx(Sfx.EnemyCharge);
            Owner.SetDesiredVelocity(Vector2.zero);
        }

        private void EndDash()
        {
            Owner.SetDesiredVelocity(Vector2.zero);
            _dashesLeft--;
            Vector2 toTarget;
            if (_dashesLeft > 0 && TryGetToTarget(out toTarget))
            {
                BeginWindup(toTarget);
                return;
            }

            _phase = Phase.Recover;
            _timer = recoverTime;
        }

        private void ShowLine()
        {
            if (_line == null)
            {
                _line = BeamLine.Create(name + "_DashLine", 2);
            }

            Vector2 origin = Owner.Position;
            _line.Show(origin, origin + _direction * dashDistance, 0.35f, lineColor);
        }

        private void HideLine()
        {
            if (_line != null)
            {
                _line.Hide();
            }
        }

        private void OnDestroy()
        {
            if (_line != null)
            {
                Destroy(_line.gameObject);
            }
        }
    }
}
