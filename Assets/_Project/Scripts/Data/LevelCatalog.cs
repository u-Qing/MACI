using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 全部關卡的清單（Resources/LevelCatalog.asset）。關卡選擇只顯示 implemented = true 的關卡（FR-1.9），
    /// 之後新增第 3–5 關只要建 LevelData、加進這份清單並勾 implemented，不用改程式（NFR-7）。
    /// </summary>
    [CreateAssetMenu(menuName = "CyberInvasion/Level Catalog", fileName = "LevelCatalog")]
    public class LevelCatalog : ScriptableObject
    {
        public const string ResourceName = "LevelCatalog";

        public LevelData[] levels = new LevelData[0];

        public static LevelCatalog Load()
        {
            var catalog = Resources.Load<LevelCatalog>(ResourceName);
            if (catalog == null)
            {
                Debug.LogWarning("找不到 Resources/LevelCatalog：請執行選單 CyberInvasion/4 建立 M3 內容。");
            }

            return catalog;
        }
    }
}
