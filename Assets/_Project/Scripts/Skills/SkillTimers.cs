using UnityEngine;

namespace CyberInvasion
{
    /// <summary>技能冷卻計時（純 C#，deltaTime 驅動，暫停時 timeScale = 0 自然停止）。</summary>
    public class SkillCooldown
    {
        public float Duration { get; private set; }

        public float Remaining { get; private set; }

        public bool Ready
        {
            get { return Remaining <= 0f; }
        }

        /// <summary>剩餘比例 1 → 0，給 HUD 的冷卻遮罩。</summary>
        public float Ratio
        {
            get { return Duration > 0f ? Mathf.Clamp01(Remaining / Duration) : 0f; }
        }

        public void Start(float duration)
        {
            Duration = Mathf.Max(0f, duration);
            Remaining = Duration;
        }

        /// <summary>多等 seconds 秒（技能被干擾）；可用中的技能也會進入冷卻。</summary>
        public void Extend(float seconds)
        {
            if (seconds > 0f)
            {
                Remaining += seconds;
                Duration = Mathf.Max(Duration, Remaining);
            }
        }

        /// <summary>提早 seconds 秒冷卻完（連殺加成）。</summary>
        public void Reduce(float seconds)
        {
            if (seconds > 0f)
            {
                Remaining = Mathf.Max(0f, Remaining - seconds);
            }
        }

        public void Tick(float deltaTime)
        {
            if (Remaining > 0f && deltaTime > 0f)
            {
                Remaining = Mathf.Max(0f, Remaining - deltaTime);
            }
        }

        public void Reset()
        {
            Remaining = 0f;
        }
    }

    /// <summary>
    /// 電磁護盾的數值（純 C#，TC-SKL-USE 的單元測試）：吸收量用完或時間到就消失。
    /// </summary>
    public class ShieldMeter
    {
        public int Remaining { get; private set; }

        public float TimeLeft { get; private set; }

        public bool Active
        {
            get { return Remaining > 0 && TimeLeft > 0f; }
        }

        public void Activate(int amount, float duration)
        {
            Remaining = Mathf.Max(0, amount);
            TimeLeft = Mathf.Max(0f, duration);
        }

        /// <summary>吸收傷害，回傳剩下要扣 HP 的量。</summary>
        public int Absorb(int amount)
        {
            if (!Active || amount <= 0)
            {
                return amount;
            }

            int absorbed = Mathf.Min(amount, Remaining);
            Remaining -= absorbed;
            if (Remaining <= 0)
            {
                Clear();
            }

            return amount - absorbed;
        }

        public void Tick(float deltaTime)
        {
            if (!Active || deltaTime <= 0f)
            {
                return;
            }

            TimeLeft -= deltaTime;
            if (TimeLeft <= 0f)
            {
                Clear();
            }
        }

        public void Clear()
        {
            Remaining = 0;
            TimeLeft = 0f;
        }
    }
}
