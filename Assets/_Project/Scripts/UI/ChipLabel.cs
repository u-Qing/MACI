using TMPro;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>顯示持有的賽博晶片；關卡中另外顯示本次獲得的數量（FR-3.5）。</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class ChipLabel : MonoBehaviour
    {
        private TMP_Text _text;
        private int _held = -1;
        private int _run = -1;

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
        }

        private void Update()
        {
            ResourceSystem resources = ResourceSystem.Instance;
            int held = resources != null ? resources.CyberChips : 0;
            int run = resources != null ? resources.RunChips : 0;
            if (held == _held && run == _run)
            {
                return;
            }

            _held = held;
            _run = run;
            _text.text = run > 0 ? "晶片 " + held + "  +" + run : "晶片 " + held;
        }
    }
}
