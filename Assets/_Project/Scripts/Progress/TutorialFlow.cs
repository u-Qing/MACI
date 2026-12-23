namespace CyberInvasion
{
    /// <summary>教學的基本步驟（FR-9.5）。</summary>
    public enum TutorialStep
    {
        Move,
        Fire,
        Dodge,
        Advance,
        Done
    }

    /// <summary>
    /// 教學流程（純邏輯，方便測試）：每一步做到才換下一步；做過的動作會先記住，不會要求玩家重做。
    /// </summary>
    public sealed class TutorialFlow
    {
        public const float MoveSeconds = 0.8f;
        public const float FireSeconds = 0.6f;

        private float _moved;
        private float _fired;
        private bool _dodged;

        public TutorialStep Step { get; private set; }

        /// <summary>每幀呼叫一次。回傳 true 表示換到下一步。</summary>
        public bool Tick(float deltaTime, bool moving, bool firing, bool dodging, bool enteredSector)
        {
            if (Step == TutorialStep.Done)
            {
                return false;
            }

            _moved += moving ? deltaTime : 0f;
            _fired += firing ? deltaTime : 0f;
            _dodged |= dodging;

            bool complete;
            switch (Step)
            {
                case TutorialStep.Move:
                    complete = _moved >= MoveSeconds;
                    break;
                case TutorialStep.Fire:
                    complete = _fired >= FireSeconds;
                    break;
                case TutorialStep.Dodge:
                    complete = _dodged;
                    break;
                default:
                    complete = enteredSector;
                    break;
            }

            if (complete)
            {
                Step++;
            }

            return complete;
        }

        public static string Text(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Move:
                    return "用 W、A、S、D 移動";
                case TutorialStep.Fire:
                    return "滑鼠瞄準，按住左鍵連射";
                case TutorialStep.Dodge:
                    return "按 Space 閃避，衝刺時不會受傷";
                case TutorialStep.Advance:
                    return "跟著右上角的箭頭走到下一區";
                default:
                    return string.Empty;
            }
        }

        public static string Icon(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Move:
                    return "hint_move";
                case TutorialStep.Fire:
                    return "hint_fire";
                case TutorialStep.Dodge:
                    return "hint_dodge";
                default:
                    return "hint_arrow";
            }
        }
    }
}
