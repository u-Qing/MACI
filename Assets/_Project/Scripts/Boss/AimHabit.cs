using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Boss 學玩家的走位習慣（SDD §3.3）。每次瞄準時記下玩家的方位與預判角度；等子彈該飛到玩家的距離時，
    /// 看玩家實際跑到哪個方位，反推這次應該預判幾成，再用移動平均更新。只在這場戰鬥有效，不寫入存檔。
    /// Value：1 = 一直往同方向跑，0 = 停下或來回晃，負值 = 習慣突然反向。
    /// </summary>
    public sealed class AimHabit
    {
        private struct Sample
        {
            public Vector2 Origin;
            public float Bearing;
            public float Lead;
            public float Speed;
            public float Time;
        }

        private const int Capacity = 8;
        private const float MinGap = 0.4f; // 同一輪連射的子彈太接近，不重複取樣
        private const float MinLead = 6f; // 玩家幾乎沒橫移，看不出習慣
        private const float MaxAge = 2f;
        private const float Lowest = -0.5f;
        private const float Highest = 1.3f;

        private readonly List<Sample> _samples = new List<Sample>(Capacity);
        private readonly float _rate;
        private float _nextSample;

        public AimHabit(float rate, float start = 0.7f)
        {
            _rate = Mathf.Clamp01(rate);
            Value = start;
        }

        public float Value { get; private set; }

        /// <param name="toPlayer">從發射點到玩家。</param>
        /// <param name="lead">完全預判的角度（度，逆時針為正）。</param>
        public void Observe(Vector2 origin, Vector2 toPlayer, float lead, float bulletSpeed, float now)
        {
            if (Mathf.Abs(lead) < MinLead || now < _nextSample || _samples.Count >= Capacity)
            {
                return;
            }

            _nextSample = now + MinGap;
            _samples.Add(new Sample
            {
                Origin = origin,
                Bearing = VectorUtil.Angle(toPlayer),
                Lead = lead,
                Speed = bulletSpeed,
                Time = now
            });
        }

        /// <summary>每幀呼叫：檢查哪些樣本的子彈已經飛到玩家的距離。</summary>
        public void Resolve(Vector2 player, float now)
        {
            for (int i = _samples.Count - 1; i >= 0; i--)
            {
                Sample sample = _samples[i];
                float age = now - sample.Time;
                Vector2 offset = player - sample.Origin;
                if (sample.Speed * age >= offset.magnitude)
                {
                    float moved = Mathf.DeltaAngle(sample.Bearing, VectorUtil.Angle(offset));
                    Value = Mathf.Lerp(Value, Mathf.Clamp(moved / sample.Lead, Lowest, Highest), _rate);
                    _samples.RemoveAt(i);
                }
                else if (age > MaxAge)
                {
                    _samples.RemoveAt(i);
                }
            }
        }
    }
}
