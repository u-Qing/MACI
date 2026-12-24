using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 血條下方的小字列：威脅等級與這一場拿到的強化（FR-10.2、10.3）。兩者都沒有時不顯示。
    /// 由 LevelExtras 在正式關卡自動建立。
    /// </summary>
    public class RunHud : MonoBehaviour
    {
        private const int CanvasOrder = 5; // 比 UI_Gameplay（10）低，暫停與結算畫面才會蓋住這一列
        private const float Size = 46f;
        private const float Spacing = 54f;

        private readonly List<GameObject> _icons = new List<GameObject>();
        private Transform _row;
        private float _start;
        private int _shown = -1;

        private void Start()
        {
            var canvas = new GameObject("RunHud", typeof(RectTransform));
            canvas.transform.SetParent(transform, false);
            UiKit.CreateCanvas(canvas, CanvasOrder);
            _row = canvas.transform;
            int threat = ThreatLevel.Current;
            if (threat > 0)
            {
                Transform tag = UiKit.Panel(_row, "Threat", UiKit.TL, 24f, -276f, 130f, Size, "#2A0B14E6", "#FF5C8ACC");
                UiKit.Txt(tag, "Text", "威脅 " + threat, 26f, UiKit.MC, 0f, 0f, 120f, 40f, "CB", "#FF8FB0FF");
                _start = 142f;
            }
        }

        private void Update()
        {
            IReadOnlyList<Perk> taken = PerkPicker.Instance != null ? PerkPicker.Instance.Taken : null;
            int count = taken != null ? taken.Count : 0;
            if (count == _shown)
            {
                return;
            }

            _shown = count;
            foreach (GameObject icon in _icons)
            {
                Destroy(icon);
            }

            _icons.Clear();
            for (int i = 0; i < count; i++)
            {
                Color color = PerkPicker.KindColor(taken[i].Kind);
                RectTransform box = UiKit.Panel(_row, "Perk" + i, UiKit.TL, 24f + _start + i * Spacing, -276f, Size, Size, "#0A1228E0", "#FFFFFFFF");
                box.Find("Line").GetComponent<Image>().color = color;
                Image icon = UiKit.Pic(box, "Icon", "", UiKit.MC, 0f, 0f, 34f, 34f, "#FFFFFFFF");
                icon.sprite = PerkPicker.IconOf(taken[i]);
                icon.enabled = icon.sprite != null;
                _icons.Add(box.gameObject);
            }
        }
    }
}
