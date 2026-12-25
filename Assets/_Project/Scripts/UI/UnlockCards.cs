using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>結算視窗上方的「新開放」卡片（FR-10.22），最多兩張並排；只是說明，不擋按鈕。</summary>
    public static class UnlockCards
    {
        private const string RootName = "Unlocks";
        private const float Width = 470f; // 兩張並排時不會蓋到左上的核心、晶片與右上的小地圖
        private const float Height = 88f;
        private const float Gap = 20f;

        // 結算視窗的上緣在 420，畫面上緣在 540，卡片放在中間
        private const float CenterY = 478f;

        /// <param name="panel">結算畫面的根節點，座標與 Editor/UIBuilder 的 ResultLayout 相同。</param>
        public static void Show(Transform panel, IReadOnlyList<Unlock> unlocks)
        {
            Transform old = panel.Find(RootName);
            if (old != null)
            {
                old.name = RootName + "Old"; // Destroy 要到這一幀結束才生效
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }

            if (unlocks.Count == 0)
            {
                return;
            }

            RectTransform root = UiKit.Node(panel, RootName, UiKit.MC, 0f, CenterY, 1420f, Height);
            float step = Width + Gap;
            for (int i = 0; i < unlocks.Count; i++)
            {
                Card(root, unlocks[i], (i - (unlocks.Count - 1) * 0.5f) * step);
            }
        }

        private static void Card(Transform root, Unlock unlock, float x)
        {
            RectTransform card = UiKit.Panel(root, unlock.Id, UiKit.MC, x, 0f, Width, Height, "#0A1228F5", unlock.Color + "FF");
            Image icon = UiKit.Pic(card, "Icon", string.Empty, UiKit.ML, 18f, 0f, 64f, 64f, (unlock.TintIcon ? unlock.Color : "#FFFFFF") + "FF");
            icon.sprite = unlock.Icon;
            icon.enabled = unlock.Icon != null;
            UiKit.Txt(card, "Title", unlock.Title, 27f, UiKit.ML, 98f, 17f, 284f, 38f, "LB", "#EAF4FFFF");
            UiKit.Txt(card, "Detail", unlock.Detail, 21f, UiKit.ML, 98f, -19f, 350f, 32f, "L", "#9DB0D6FF");
            UiKit.Txt(card, "Tag", "新開放", 20f, UiKit.MR, -16f, 17f, 70f, 34f, "RB", unlock.Color + "FF");
        }
    }
}
