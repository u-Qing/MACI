using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 血條下方的小字列：威脅等級、挑戰規則與這一場拿到的強化（FR-10.2、10.3），第二列是連殺數（FR-10.7）。沒有時不顯示。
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
        private TMP_Text _streak;
        private int _streakShown;

        private void Start()
        {
            var canvas = new GameObject("RunHud", typeof(RectTransform));
            canvas.transform.SetParent(transform, false);
            UiKit.CreateCanvas(canvas, CanvasOrder);
            _row = canvas.transform;
            _streak = UiKit.Txt(_row, "Streak", string.Empty, 28f, UiKit.TL, 28f, -330f, 420f, 40f, "LB", "#FFD24AFF");
            int threat = ThreatLevel.Current;
            if (threat > 0)
            {
                Transform tag = UiKit.Panel(_row, "Threat", UiKit.TL, 24f, -276f, 130f, Size, "#2A0B14E6", "#FF5C8ACC");
                UiKit.Txt(tag, "Text", "威脅 " + threat, 26f, UiKit.MC, 0f, 0f, 120f, 40f, "CB", "#FF8FB0FF");
                _start = 142f;
            }

            if (EasyMode.Active)
            {
                Transform tag = UiKit.Panel(_row, "Easy", UiKit.TL, 24f, -276f, 130f, Size, "#0B2A1AE6", "#5CFFA0CC");
                UiKit.Txt(tag, "Text", "輕鬆", 26f, UiKit.MC, 0f, 0f, 120f, 40f, "CB", "#9DFFC4FF");
                _start = 142f;
            }

            int rules = RunRules.Count(RunRules.Current);
            if (rules > 0)
            {
                Transform tag = UiKit.Panel(_row, "Rules", UiKit.TL, 24f + _start, -276f, 130f, Size, "#2A190BE6", "#FFB37ACC");
                UiKit.Txt(tag, "Text", "規則 " + rules, 26f, UiKit.MC, 0f, 0f, 120f, 40f, "CB", "#FFC79EFF");
                _start += 142f;
            }
        }

        private void Update()
        {
            ShowStreak();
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

        private void ShowStreak()
        {
            int streak = RunStats.Instance != null && RunStats.BonusEnabled ? RunStats.Instance.Tally.Streak : 0;
            streak = streak >= RunTally.BonusStreak ? streak : 0;
            if (streak != _streakShown)
            {
                _streakShown = streak;
                _streak.text = streak > 0 ? "連殺 " + streak + "　技能冷卻加快" : string.Empty;
            }
        }
    }
}
