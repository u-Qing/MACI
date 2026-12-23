using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>Boss 血條的部位圖示與第二階段刻度。完整的部位是亮色，破壞後換成裂開的外框。</summary>
    public class BossBarExtras : MonoBehaviour
    {
        [SerializeField] private Image[] pips = new Image[0];
        [SerializeField] private Sprite intact;
        [SerializeField] private Sprite broken;
        [SerializeField] private Image phaseMark;

        private static readonly Color Alive = new Color(0.24f, 0.92f, 1f, 1f);
        private static readonly Color Broken = new Color(1f, 0.6f, 0.3f, 1f);

        private void Update()
        {
            BossController boss = BossController.Current;
            IReadOnlyList<BodyPart> parts = boss != null ? boss.Parts : null;
            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] == null)
                {
                    continue;
                }

                bool used = parts != null && i < parts.Count && parts[i] != null;
                pips[i].enabled = used;
                if (used)
                {
                    bool isBroken = parts[i].IsBroken;
                    pips[i].sprite = isBroken ? broken : intact;
                    pips[i].color = isBroken ? Broken : Alive;
                }
            }

            if (phaseMark != null)
            {
                // 守關者只有第一階段；已進入第二階段也不再需要刻度
                phaseMark.enabled = boss != null && !boss.IsGuardian && boss.PhaseIndex == 0;
            }
        }
    }
}
