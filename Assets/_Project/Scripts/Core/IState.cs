namespace CyberInvasion
{
    /// <summary>
    /// 有限狀態機的狀態（SDD §3.1）。計時一律用 Tick 傳入的 deltaTime，不用協程。
    /// </summary>
    public interface IState
    {
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }
}
