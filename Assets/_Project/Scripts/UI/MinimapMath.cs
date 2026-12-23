using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>小地圖的純計算（TC-LVL-06 單元測試）。</summary>
    public static class MinimapMath
    {
        /// <summary>
        /// 目前的目標：最後進入的區域；清除後為下一區。
        /// 遭遇戰不關門，玩家可以不清光就往前走，所以不能用「第一個沒清除的區域」。
        /// </summary>
        public static int CurrentIndex(IReadOnlyList<Sector.Phase> states)
        {
            for (int i = states.Count - 1; i >= 0; i--)
            {
                if (states[i] != Sector.Phase.Waiting)
                {
                    return states[i] == Sector.Phase.Running ? i : Mathf.Min(i + 1, states.Count - 1);
                }
            }

            return 0;
        }

        /// <summary>箭頭角度（度）：圖示原本朝上，回傳 z 軸旋轉。</summary>
        public static float ArrowAngle(Vector2 from, Vector2 to)
        {
            return VectorUtil.Angle(to - from) - 90f;
        }
    }
}
