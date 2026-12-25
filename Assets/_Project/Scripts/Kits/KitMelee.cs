using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 近戰的節奏（純 C#，由 PlayerKit 每幀呼叫）：按住就一段接一段，停手 0.6 秒後從第一段重來。
    /// 破壁者解鎖「蓄力斬」後改成：點一下揮一劍，按住 0.8 秒放開則是蓄力斬。
    /// </summary>
    internal sealed class KitMelee
    {
        /// <summary>蓄力斬的段數編號。</summary>
        public const int Heavy = -1;

        public const float HeavyHold = 0.8f;

        private const float HeavySeconds = 0.6f;
        private const float HitPoint = 0.35f;
        private const float ComboGap = 0.6f;

        private readonly PlayerKit _kit;
        private float _time;
        private float _length = 1f;
        private float _gap;
        private float _hold;
        private int _next;
        private bool _struck;
        private bool _wasHeld;
        private bool _queued;
        private bool _queuedHeavy;

        public KitMelee(PlayerKit kit)
        {
            _kit = kit;
        }

        public bool Swinging { get; private set; }

        /// <summary>目前這一下是第幾段；蓄力斬是 Heavy。</summary>
        public int Step { get; private set; }

        /// <summary>這一下進行到哪裡，0–1。</summary>
        public float Progress
        {
            get { return Swinging ? Mathf.Clamp01(_time / _length) : 0f; }
        }

        /// <summary>蓄力進度，0–1；沒有在蓄力時為 0。</summary>
        public float Charge
        {
            get { return Mathf.Clamp01(_hold / HeavyHold); }
        }

        /// <summary>揮擊或蓄力中：不能開槍，移動變慢。</summary>
        public bool Busy
        {
            get { return Swinging || _hold > 0.12f; }
        }

        /// <param name="held">按著右鍵。</param>
        /// <param name="charges">解鎖了蓄力斬。</param>
        public void Tick(float dt, bool held, bool charges)
        {
            if (Swinging)
            {
                TickSwing(dt);
            }
            else
            {
                _gap -= dt;
                if (_gap <= 0f)
                {
                    _next = 0;
                }
            }

            if (charges)
            {
                TickCharge(dt, held);
            }
            else if (held && !Swinging)
            {
                Begin(_next);
            }

            _wasHeld = held;
        }

        private void TickSwing(float dt)
        {
            _time += dt;
            if (!_struck && _time >= _length * HitPoint)
            {
                _struck = true;
                _kit.SwingHits(Step);
            }

            if (_time >= _length)
            {
                Swinging = false;
                _gap = ComboGap;
                _next = Step == Heavy ? 0 : (Step + 1) % _kit.MeleeSteps;
            }
        }

        private void TickCharge(float dt, bool held)
        {
            if (held)
            {
                _hold += Swinging ? 0f : dt;
            }
            else if (_wasHeld)
            {
                _queued = true;
                _queuedHeavy = _hold >= HeavyHold;
                _hold = 0f;
            }

            if (_queued && !Swinging)
            {
                _queued = false;
                Begin(_queuedHeavy ? Heavy : _next);
            }
        }

        private void Begin(int step)
        {
            Swinging = true;
            Step = step;
            _struck = false;
            _time = 0f;
            _length = step == Heavy ? HeavySeconds : _kit.MeleeSeconds;
            _kit.SwingStarted(step);
        }

        /// <summary>閃避、受擊、施放技能時中斷。</summary>
        public void Cancel()
        {
            Swinging = false;
            _hold = 0f;
            _queued = false;
            _wasHeld = false;
        }
    }
}
