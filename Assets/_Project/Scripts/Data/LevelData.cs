using System;
using UnityEngine;

namespace CyberInvasion
{
    public enum SectorType
    {
        /// <summary>遭遇戰：1 波 5–8 隻，不關閘門。</summary>
        Encounter,

        /// <summary>封鎖戰：2–3 波、每波 6–10 隻，關閘門直到清光（FR-1.4）。</summary>
        Lockdown,

        /// <summary>Boss 區：只有 Boss，進入後關閘門。</summary>
        Boss
    }

    [Serializable]
    public class WaveEntry
    {
        public EnemyBase prefab;
        [Min(1)] public int count = 1;
    }

    [Serializable]
    public class WaveConfig
    {
        public WaveEntry[] entries = new WaveEntry[0];

        public int TotalCount
        {
            get
            {
                int total = 0;
                if (entries == null)
                {
                    return 0;
                }

                foreach (WaveEntry entry in entries)
                {
                    if (entry != null && entry.prefab != null)
                    {
                        total += entry.count;
                    }
                }

                return total;
            }
        }
    }

    [Serializable]
    public class SectorConfig
    {
        public string displayName = "Sector";
        public SectorType type = SectorType.Encounter;
        public WaveConfig[] waves = new WaveConfig[0];
        [Tooltip("清光所有波次後出現一隻守關者，從 guardianPool 隨機抽選（第五關，FR-1.3）。")]
        public bool guardian;
    }

    /// <summary>
    /// 關卡資料（SDD §3.5、§3.15）：Sector 與波次、時間門檻 T₁／T₂／T₃、首次通關核心、是否已實作。
    /// 生成點與閘門是場景物件，放在場景裡的 Sector 元件上，用 sectorIndex 對應這裡的 sectors。
    /// </summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Level Data", fileName = "LevelData")]
    public class LevelData : ScriptableObject
    {
        public string levelId = "level1";
        [Min(1)] public int levelNumber = 1;
        public string displayName = "高架橋";
        public string sceneName = "Level1";
        [Tooltip("未實作的關卡不會出現在關卡選擇（FR-1.9）。")]
        public bool implemented = true;

        [Header("評級時間門檻（秒，FR-5.2）")]
        [Min(1f)] public float t1 = 180f;
        [Min(1f)] public float t2 = 270f;
        [Min(1f)] public float t3 = 400f;

        [Header("資源")]
        [Min(0)] public int firstClearCores = 10;

        [Header("Sector（3–4 個）")]
        public SectorConfig[] sectors = new SectorConfig[0];

        [Header("第五關完整版（FR-1.3）")]
        [Tooltip("守關者的抽選池：前四關 Boss 的菁英版 prefab。其他關卡留空。")]
        public BossController[] guardianPool = new BossController[0];
        [Tooltip("同時存在的地面危害區上限；0 = 使用預設值。")]
        [Min(0)] public int maxHazardZones;

        public SectorConfig GetSector(int index)
        {
            if (sectors == null || index < 0 || index >= sectors.Length)
            {
                return null;
            }

            return sectors[index];
        }
    }
}
