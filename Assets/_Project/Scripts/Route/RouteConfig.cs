using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 岔路的設定（FR-11.3），放在 LevelData。沒有波次表示這一關沒有岔路。
    /// 岔路和第 replaces 區二選一，兩條路最後都通往下一區；岔路不算在 sectors 裡，區域總數不變。
    /// </summary>
    [Serializable]
    public class RouteConfig
    {
        public SectorConfig sector = new SectorConfig { waves = new WaveConfig[0] };
        [Tooltip("走岔路時跳過哪一區（sectors 的索引）。")]
        [Min(1)] public int replaces = 2;
        [Tooltip("清光岔路後，通關時多得的晶片。")]
        [Min(0)] public int bonusChips = 3;

        public bool Exists
        {
            get { return sector != null && sector.waves != null && sector.waves.Length > 0; }
        }
    }
}
