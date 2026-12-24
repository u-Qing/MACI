using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 執行一招 Boss 招式（SDD §3.3）：蓄力 → 依 waveInterval 發射 waves 輪，全部用 deltaTime 推進、不用協程。
    /// Boss 進入 Stagger 時呼叫 Cancel 中斷。
    /// </summary>
    public sealed class BossAttackRunner
    {
        private const float HeldWindup = 0.2f; // 忍住不開火時保留的蓄力，玩家露頭後還有這段時間反應

        private float _windupLeft;
        private float _waveTimer;
        private int _wave;

        public BossAttackData Current { get; private set; }

        public bool IsRunning
        {
            get { return Current != null; }
        }

        public bool InWindup
        {
            get { return Current != null && _windupLeft > 0f; }
        }

        /// <summary>蓄力快完成，但被要求先不要發射。</summary>
        public bool Holding { get; private set; }

        /// <summary>已發射的輪數。</summary>
        public int WavesFired
        {
            get { return _wave; }
        }

        public void Begin(BossAttackData attack)
        {
            if (attack == null)
            {
                return;
            }

            float min = Mathf.Min(attack.windupMin, attack.windupMax);
            float max = Mathf.Max(attack.windupMin, attack.windupMax);
            Begin(attack, UnityEngine.Random.Range(min, max));
        }

        /// <summary>指定蓄力時間。</summary>
        public void Begin(BossAttackData attack, float windup)
        {
            Current = attack;
            Holding = false;
            _windupLeft = Mathf.Max(0f, windup);
            _waveTimer = 0f;
            _wave = 0;
        }

        public void Cancel()
        {
            Current = null;
            Holding = false;
            _windupLeft = 0f;
            _wave = 0;
        }

        /// <summary>推進 deltaTime；到了發射時間就呼叫 fire(招式, 第幾輪)。回傳 true 表示這招剛結束。</summary>
        /// <param name="hold">先不要發射：蓄力停在最後 0.2 秒，直到 hold 變回 false。已經開始發射就不受影響。</param>
        public bool Tick(float deltaTime, System.Action<BossAttackData, int> fire, bool hold = false)
        {
            Holding = false;
            if (Current == null)
            {
                return false;
            }

            if (_windupLeft > 0f)
            {
                _windupLeft -= deltaTime;
                if (hold && _windupLeft < HeldWindup)
                {
                    _windupLeft = HeldWindup;
                    Holding = true;
                }

                if (_windupLeft > 0f)
                {
                    return false;
                }

                _waveTimer = 0f;
            }
            else
            {
                _waveTimer -= deltaTime;
            }

            BossAttackData attack = Current;
            while (_waveTimer <= 0f && _wave < attack.waves)
            {
                if (fire != null)
                {
                    fire(attack, _wave);
                }

                _wave++;
                _waveTimer += attack.waveInterval;

                // fire 裡可能把招式中斷（例如這一輪剛好讓 Boss 死亡）
                if (Current != attack)
                {
                    return false;
                }
            }

            if (_wave >= attack.waves)
            {
                Current = null;
                return true;
            }

            return false;
        }
    }

    /// <summary>Boss 彈幕方向計算（純函式，EditMode 測試）。</summary>
    public static class BossAttackMath
    {
        /// <summary>螺旋彈幕每一輪轉多少度。</summary>
        public const float SpiralStep = 13f;

        /// <summary>
        /// 一輪子彈的方向（單位向量）。
        /// AimedBurst：全部朝 aim；Spread：以 aim 為中心平均分布在 spreadAngle 內；
        /// Radial：360° 平均分布，奇數輪錯開半格，讓玩家有縫可鑽。
        /// </summary>
        public static Vector2[] WaveDirections(BossAttackPattern pattern, Vector2 aim, int bullets, float spreadAngle, int waveIndex)
        {
            Vector2 forward = VectorUtil.SafeNormalize(aim, Vector2.down);
            int count = Mathf.Max(1, bullets);
            var result = new Vector2[count];

            switch (pattern)
            {
                case BossAttackPattern.Spread:
                    if (count == 1)
                    {
                        result[0] = forward;
                        break;
                    }

                    for (int i = 0; i < count; i++)
                    {
                        float angle = -spreadAngle * 0.5f + spreadAngle * i / (count - 1);
                        result[i] = VectorUtil.Rotate(forward, angle);
                    }

                    break;

                case BossAttackPattern.Radial:
                    float step = 360f / count;
                    float offset = VectorUtil.Angle(forward) + (waveIndex % 2 == 1 ? step * 0.5f : 0f);
                    for (int i = 0; i < count; i++)
                    {
                        result[i] = VectorUtil.Rotate(Vector2.right, offset + step * i);
                    }

                    break;

                case BossAttackPattern.Spiral:
                    float armStep = 360f / count;
                    for (int i = 0; i < count; i++)
                    {
                        result[i] = VectorUtil.Rotate(Vector2.right, waveIndex * SpiralStep + armStep * i);
                    }

                    break;

                default:
                    for (int i = 0; i < count; i++)
                    {
                        result[i] = forward;
                    }

                    break;
            }

            return result;
        }
    }
}
