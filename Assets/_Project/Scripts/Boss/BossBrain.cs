using UnityEngine;

namespace CyberInvasion
{
    /// <summary>瞄準連射的打法。招式、子彈數與傷害都不變，只改每一發瞄哪裡。</summary>
    public enum BurstStyle
    {
        /// <summary>追擊：預判與直射交替，對付一直往同方向跑的玩家。</summary>
        Chase,

        /// <summary>包夾：中間與兩側輪流，對付來回晃動的玩家。</summary>
        Bracket,

        /// <summary>掃射：從玩家身後往前掃，逼玩家改變方向。</summary>
        Sweep
    }

    /// <summary>Boss 挑招時看到的戰況。</summary>
    public struct BossSense
    {
        /// <summary>與玩家的距離。</summary>
        public float Distance;

        /// <summary>玩家橫向移動的程度：0 = 站著或直直靠近，1 = 全速橫移。</summary>
        public float Sideways;

        /// <summary>玩家跑動方向前方的空間：0 = 貼著牆，1 = 空曠。</summary>
        public float Room;

        /// <summary>看得到玩家。</summary>
        public bool Visible;
    }

    /// <summary>Boss 往某個方向走一步後的狀況。</summary>
    public struct HeadingView
    {
        /// <summary>這個方向能走多遠。</summary>
        public float Clear;

        /// <summary>走過去之後與玩家的距離。</summary>
        public float Distance;

        /// <summary>走過去之後看得到玩家。</summary>
        public bool Visible;

        /// <summary>現在看不到玩家，但往這個方向走遠一點就看得到。</summary>
        public bool OpensView;
    }

    /// <summary>
    /// Boss 的決策規則（SDD §3.3，純函式，EditMode 測試）：選哪一招、瞄哪裡、往哪走。
    /// 不改招式的傷害、子彈數、間隔與蓄力範圍；被封鎖的招式由 BossController 先濾掉。
    /// 權重依五關 Boss 房間的模擬結果決定。
    /// </summary>
    public static class BossBrain
    {
        /// <summary>蓄力完成後看不到玩家時，最多忍住幾秒不開火。</summary>
        public const float MaxHold = 4f;

        /// <summary>打完一招後，用較快的速度換位幾秒。</summary>
        public const float RepositionTime = 0.6f;

        /// <summary>選方向時往前看多遠；看不到玩家時看得更遠，才找得到繞出掩體的路。</summary>
        public const float Look = 1.5f;

        public const float FarLook = 3.5f;

        private static readonly float[] BracketOffsets = { 0f, 0.55f, -0.55f, 0.9f };

        // ---------------- 聰明程度 ----------------

        /// <summary>聰明程度 0–1：關卡越後面越高；守關者固定 0.6，和第一關的 Boss 相同。</summary>
        public static float Intellect(int levelNumber, bool guardian)
        {
            return guardian ? 0.6f : Mathf.Clamp(0.6f + 0.1f * (levelNumber - 1), 0.6f, 1f);
        }

        /// <summary>每次修正預判的幅度。</summary>
        public static float LearnRate(float intellect)
        {
            return Mathf.Lerp(0.15f, 0.4f, intellect);
        }

        /// <summary>挑招時的隨機程度；太準會讓玩家背出順序。</summary>
        public static float Noise(float intellect)
        {
            return Mathf.Lerp(0.6f, 0.15f, intellect);
        }

        // ---------------- 時機 ----------------

        /// <summary>部位破壞的硬直結束後隔幾秒反擊，不會比原本的招式間隔長。</summary>
        public static float RetaliateDelay(float interval, float intellect)
        {
            return Mathf.Min(interval, Mathf.Lerp(1.2f, 0.6f, intellect));
        }

        /// <summary>蓄力時間，一定在 min 與 max 之間：玩家不能閃避時用最短的，否則取較長的那一半。</summary>
        /// <param name="roll">0–1 的亂數。</param>
        public static float Windup(float min, float max, bool canDodge, float roll)
        {
            float low = Mathf.Min(min, max);
            float high = Mathf.Max(min, max);
            return canDodge ? Mathf.Lerp(low, high, 0.5f + 0.5f * roll) : low;
        }

        // ---------------- 挑招 ----------------

        /// <summary>這一招在目前戰況下有多合適，越高越好。</summary>
        public static float Score(BossAttackPattern pattern, BossSense sense)
        {
            float near = 1f - Mathf.Clamp01((sense.Distance - 3f) / 4f);
            float far = Mathf.Clamp01((sense.Distance - 4f) / 4f);
            float middle = 1f - Mathf.Clamp01(Mathf.Abs(sense.Distance - 5.5f) / 4f);
            switch (pattern)
            {
                case BossAttackPattern.Spread: // 橫移或被逼到牆邊時最難躲
                    return 0.55f + 0.3f * middle + 0.25f * sense.Sideways + 0.25f * (1f - sense.Room);
                case BossAttackPattern.Radial: // 貼身時最難躲
                    return 0.25f + near;
                case BossAttackPattern.Spiral: // 玩家躲著時封住出路
                    return 0.45f + 0.25f * middle + (sense.Visible ? 0f : 0.5f);
                default:
                    return 0.4f + 0.35f * far + 0.2f * (1f - sense.Sideways);
            }
        }

        /// <summary>依走位習慣選連射的打法：一直同方向偏追擊，來回晃動偏包夾；不容易連續用同一種。</summary>
        /// <param name="habit">AimHabit.Value。</param>
        /// <param name="last">上一次的打法（BurstStyle），還沒用過為 -1。</param>
        /// <param name="roll">0–1 的亂數。</param>
        public static BurstStyle PickBurst(float habit, int last, bool allowSweep, float roll)
        {
            float steady = Mathf.Clamp01(habit);
            float chase = Weight(0.3f + steady, last == (int)BurstStyle.Chase);
            float bracket = Weight(1.1f - steady, last == (int)BurstStyle.Bracket);
            float sweep = allowSweep ? Weight(0.6f, last == (int)BurstStyle.Sweep) : 0f;
            float pick = Mathf.Clamp01(roll) * (chase + bracket + sweep);
            if (pick < chase)
            {
                return BurstStyle.Chase;
            }

            return pick < chase + bracket || !allowSweep ? BurstStyle.Bracket : BurstStyle.Sweep;
        }

        private static float Weight(float weight, bool repeated)
        {
            return repeated ? weight * 0.35f : weight;
        }

        // ---------------- 瞄準 ----------------

        /// <summary>子彈以 speed 飛行，幾秒後會碰上等速移動的目標；追不上或太久時回傳 maxTime。</summary>
        public static float InterceptTime(Vector2 toTarget, Vector2 velocity, float speed, float maxTime)
        {
            float a = velocity.sqrMagnitude - speed * speed;
            if (a > -0.001f)
            {
                return maxTime;
            }

            float b = 2f * Vector2.Dot(toTarget, velocity);
            float root = Mathf.Sqrt(b * b - 4f * a * toTarget.sqrMagnitude);
            return Mathf.Clamp((-b - root) / (2f * a), 0f, maxTime);
        }

        /// <summary>玩家全速橫移時需要的預判角度（度）。</summary>
        public static float FullLead(float moveSpeed, float bulletSpeed)
        {
            return Mathf.Asin(Mathf.Clamp(moveSpeed / Mathf.Max(0.1f, bulletSpeed), 0f, 0.95f)) * Mathf.Rad2Deg;
        }

        /// <summary>連射第 wave 發相對於直射方向的角度（度，逆時針為正）。</summary>
        /// <param name="learned">依走位習慣修正後的預判角度。</param>
        /// <param name="full">全速橫移的預判角度，正負號為玩家移動的方向。</param>
        public static float BurstAngle(BurstStyle style, int wave, int waves, float learned, float full)
        {
            switch (style)
            {
                case BurstStyle.Bracket:
                    return BracketOffsets[wave % BracketOffsets.Length] * full;
                case BurstStyle.Sweep:
                    return Mathf.Lerp(-0.35f, 1.15f, waves > 1 ? (float)wave / (waves - 1) : 0f) * full;
                default:
                    return wave % 2 == 0 ? learned : 0f;
            }
        }

        // ---------------- 走位 ----------------

        /// <summary>往這個方向走有多好：保持距離、不頂著牆、看得到玩家。</summary>
        public static float HeadingScore(HeadingView view, bool seesNow, float minDistance, float maxDistance)
        {
            float score = -(Look - Mathf.Min(view.Clear, Look)) * 0.9f;
            if (view.Distance < minDistance)
            {
                score -= (minDistance - view.Distance) * 0.6f;
            }
            else if (view.Distance > maxDistance)
            {
                score -= (view.Distance - maxDistance) * 0.6f;
            }

            if (!view.Visible)
            {
                score -= 1f;
            }
            else if (!seesNow)
            {
                score += 0.6f;
            }

            return view.OpensView ? score + 0.8f : score;
        }

        /// <summary>方向偏好：繞著玩家走、用身體擋住受損部位、不要一直換方向。</summary>
        public static float HeadingBias(Vector2 direction, Vector2 circle, Vector2 guard, Vector2 current)
        {
            return 0.35f * Vector2.Dot(direction, circle) + 0.3f * Vector2.Dot(direction, guard) +
                   0.25f * Vector2.Dot(direction, current);
        }

        /// <summary>移動速度倍率：找視線 1.5、剛打完一招換位 2、保持距離時放慢到 0.7。</summary>
        public static float MoveFactor(bool sees, bool repositioning, bool inRange)
        {
            if (!sees)
            {
                return 1.5f;
            }

            if (repositioning)
            {
                return 2f;
            }

            return inRange ? 0.7f : 1f;
        }
    }
}
