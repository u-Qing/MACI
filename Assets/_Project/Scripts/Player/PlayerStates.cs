using UnityEngine;

namespace CyberInvasion
{
    /// <summary>玩家狀態的共同基底。狀態只存自己的計時，其餘透過 PlayerController 的 internal 方法。</summary>
    internal abstract class PlayerState : IState
    {
        protected readonly PlayerController Player;
        private readonly string _name;

        protected PlayerState(PlayerController player, string name)
        {
            Player = player;
            _name = name;
        }

        public virtual void Enter()
        {
        }

        public virtual void Tick(float deltaTime)
        {
        }

        public virtual void Exit()
        {
        }

        public override string ToString()
        {
            return _name;
        }
    }

    internal sealed class PlayerIdleState : PlayerState
    {
        public PlayerIdleState(PlayerController player) : base(player, "Idle")
        {
        }

        public override void Tick(float deltaTime)
        {
            Player.TickLocomotion(this);
        }
    }

    internal sealed class PlayerMoveState : PlayerState
    {
        public PlayerMoveState(PlayerController player) : base(player, "Move")
        {
        }

        public override void Tick(float deltaTime)
        {
            Player.TickLocomotion(this);
        }
    }

    /// <summary>按住左鍵射擊；同時可移動（SDD §3.1）。放開左鍵回到 Idle／Move。</summary>
    internal sealed class PlayerAttackState : PlayerState
    {
        public PlayerAttackState(PlayerController player) : base(player, "Attack")
        {
        }

        public override void Tick(float deltaTime)
        {
            Player.TickLocomotion(this);
        }
    }

    /// <summary>
    /// 閃避：往移動方向（沒有移動輸入時往準星方向）衝刺 dodgeDuration 秒，期間無敵。
    /// 計時用 deltaTime，暫停時跟著凍結；Exit（正常結束或被打斷）一律恢復受擊判定（TC-DOD-03）。
    /// </summary>
    internal sealed class PlayerDodgeState : PlayerState
    {
        private float _timeLeft;
        private Vector2 _direction;

        public PlayerDodgeState(PlayerController player) : base(player, "Dodge")
        {
        }

        public override void Enter()
        {
            Vector2 move = Player.MoveInput;
            _direction = move.sqrMagnitude > 0.0001f ? move.normalized : Player.AimDirection;
            _timeLeft = Player.Stats.dodgeDuration;
            Player.BeginDodge();
            Player.SetVelocity(_direction * Player.Stats.dodgeSpeed);
        }

        public override void Tick(float deltaTime)
        {
            Player.SetVelocity(_direction * Player.Stats.dodgeSpeed);
            _timeLeft -= deltaTime;
            if (_timeLeft <= 0f)
            {
                Player.ChangeState(Player.LocomotionState());
            }
        }

        public override void Exit()
        {
            _timeLeft = 0f;
            Player.EndDodge();
            Player.SetVelocity(Vector2.zero);
        }
    }

    /// <summary>受擊硬直 0.2 秒，期間不能移動與射擊，結束後回到 Idle。</summary>
    internal sealed class PlayerHurtState : PlayerState
    {
        private float _timeLeft;

        public PlayerHurtState(PlayerController player) : base(player, "Hurt")
        {
        }

        public override void Enter()
        {
            _timeLeft = Player.Stats.hurtDuration;
            Player.SetVelocity(Vector2.zero);
        }

        public override void Tick(float deltaTime)
        {
            Player.SetVelocity(Vector2.zero);
            _timeLeft -= deltaTime;
            if (_timeLeft <= 0f)
            {
                Player.ChangeState(Player.Idle);
            }
        }
    }

    /// <summary>終止狀態：輸入立即停止（TC-FSM-01）。</summary>
    internal sealed class PlayerDieState : PlayerState
    {
        public PlayerDieState(PlayerController player) : base(player, "Die")
        {
        }

        public override void Enter()
        {
            Player.HandleDeath();
        }
    }
}
