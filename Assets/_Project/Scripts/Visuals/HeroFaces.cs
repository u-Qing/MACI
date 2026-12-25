using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 五官跟著頭移動：待機、走路、開槍的每一格，頭比平常移動多少（x、y，單位）與轉幾度（z）。
    /// 由 art_source/frames.py 的 facecs 產生，圖改了要一起重新產生，不要手動修改。
    /// </summary>
    public static class HeroFaces
    {
        private static readonly Dictionary<HeroAct, Vector3[]> Front = new Dictionary<HeroAct, Vector3[]>
        {
            { HeroAct.Idle, new[] { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) } },
            { HeroAct.Shoot, new[] { new Vector3(0, -0.019f, 0), new Vector3(0, 0, 0) } },
            { HeroAct.Move, new[] { new Vector3(0, 0.004f, 0), new Vector3(0.0013f, 0.036f, -1.59f), new Vector3(0.0013f, 0.032f, -1.59f), new Vector3(0, 0.004f, 0), new Vector3(-0.0013f, 0.036f, 1.59f), new Vector3(-0.0013f, 0.032f, 1.59f) } },
            { HeroAct.ShootUp, new[] { new Vector3(0, -0.019f, 0), new Vector3(0, 0, 0) } },
            { HeroAct.Run, new[] { new Vector3(0, 0, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0.0252f, 0) } },
            { HeroAct.ShootDown, new[] { new Vector3(0, -0.019f, 0), new Vector3(0, 0, 0) } },
            { HeroAct.RunUp, new[] { new Vector3(0, 0, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0.0252f, 0) } },
            { HeroAct.RunDown, new[] { new Vector3(0, 0, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0, 0), new Vector3(0, 0.0252f, 0), new Vector3(0, 0.0252f, 0) } },
            { HeroAct.Special, new[] { new Vector3(0, -0.019f, 0), new Vector3(0, -0.019f, 0) } }
        };

        private static readonly Dictionary<HeroAct, Vector3[]> Side = new Dictionary<HeroAct, Vector3[]>
        {
            { HeroAct.Idle, new[] { new Vector3(0, 0, 0), new Vector3(0, -0.0051f, 0), new Vector3(0, -0.0101f, 0), new Vector3(0, -0.0051f, 0) } },
            { HeroAct.Shoot, new[] { new Vector3(-0.0462f, -0.021f, 5), new Vector3(0, 0, 0) } },
            { HeroAct.Move, new[] { new Vector3(0.0646f, -0.0039f, -7), new Vector3(0.0646f, 0.0289f, -7), new Vector3(0.0646f, 0.0289f, -7), new Vector3(0.0646f, -0.0039f, -7), new Vector3(0.0646f, 0.0289f, -7), new Vector3(0.0646f, 0.0289f, -7) } },
            { HeroAct.ShootUp, new[] { new Vector3(-0.0462f, -0.021f, 5), new Vector3(0, 0, 0) } },
            { HeroAct.Run, new[] { new Vector3(0.0462f, -0.002f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, -0.002f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, 0.0287f, -5) } },
            { HeroAct.ShootDown, new[] { new Vector3(-0.0462f, -0.021f, 5), new Vector3(0, 0, 0) } },
            { HeroAct.RunUp, new[] { new Vector3(0.0462f, -0.002f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, -0.002f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, 0.0287f, -5) } },
            { HeroAct.RunDown, new[] { new Vector3(0.0462f, -0.002f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, -0.002f, -5), new Vector3(0.0462f, 0.0287f, -5), new Vector3(0.0462f, 0.0287f, -5) } },
            { HeroAct.Special, new[] { new Vector3(-0.1163f, -0.0186f, 14), new Vector3(-0.037f, -0.0203f, 4) } }
        };

        public static int CountOf(HeroAct act, bool side)
        {
            Vector3[] frames;
            return (side ? Side : Front).TryGetValue(act, out frames) ? frames.Length : 0;
        }

        /// <param name="flip">身體左右翻轉時，位移與角度也要翻。</param>
        public static Vector3 At(HeroAct act, int frame, bool side, bool flip)
        {
            Vector3[] frames;
            if (!(side ? Side : Front).TryGetValue(act, out frames))
            {
                return Vector3.zero;
            }

            Vector3 offset = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
            return flip ? new Vector3(-offset.x, offset.y, -offset.z) : offset;
        }
    }
}
