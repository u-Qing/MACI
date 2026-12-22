using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 閘門（SDD §3.5）：封鎖戰與 Boss 區進入時關閉，清光後打開。
    /// 關閉時碰撞體（Environment 圖層）擋住玩家與子彈，打開時只留半透明標示。
    /// </summary>
    public class Gate : MonoBehaviour
    {
        [SerializeField] private Collider2D blocker;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private bool startOpen = true;
        [SerializeField] private Color closedColor = new Color(1f, 0.25f, 0.4f, 1f);
        [SerializeField] private Color openColor = new Color(0.2f, 1f, 0.7f, 0.2f);

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (blocker == null)
            {
                blocker = GetComponent<Collider2D>();
            }

            if (visual == null)
            {
                visual = GetComponentInChildren<SpriteRenderer>();
            }

            SetOpen(startOpen);
        }

        public void Open()
        {
            SetOpen(true);
        }

        public void Close()
        {
            SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            if (blocker != null)
            {
                blocker.enabled = !open;
            }

            if (visual != null)
            {
                visual.color = open ? openColor : closedColor;
            }
        }
    }
}
