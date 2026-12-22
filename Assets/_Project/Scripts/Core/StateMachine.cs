using System;

namespace CyberInvasion
{
    /// <summary>
    /// 同一時間只有一個狀態（TC-FSM-03）。切換時先 Exit 舊狀態再 Enter 新狀態。
    /// 在 Exit／Enter 裡又要求切換時，會排在這次切換完成後再執行，不會巢狀進出。
    /// </summary>
    public class StateMachine
    {
        private bool _changing;
        private IState _pending;

        public IState Current { get; private set; }
        public IState Previous { get; private set; }

        /// <summary>狀態改變後觸發：(舊狀態, 新狀態)。</summary>
        public event Action<IState, IState> StateChanged;

        public void ChangeState(IState next)
        {
            if (next == null)
            {
                throw new ArgumentNullException(nameof(next));
            }

            if (_changing)
            {
                _pending = next;
                return;
            }

            _changing = true;
            try
            {
                IState target = next;
                while (target != null)
                {
                    IState old = Current;
                    if (old != null)
                    {
                        old.Exit();
                    }

                    Previous = old;
                    Current = target;
                    target.Enter();

                    if (StateChanged != null)
                    {
                        StateChanged(old, target);
                    }

                    target = _pending;
                    _pending = null;
                }
            }
            finally
            {
                _changing = false;
                _pending = null;
            }
        }

        public void Tick(float deltaTime)
        {
            if (Current != null)
            {
                Current.Tick(deltaTime);
            }
        }
    }
}
