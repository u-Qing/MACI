using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 技能樹節點的圖示：依同一物件上 SkillNodeView 的技能 id，讀取 Resources/SkillIcons/{id}。
    /// 找不到圖片時隱藏圖示，不影響其他功能。由選單 CyberInvasion/7 掛到節點樣板上。
    /// </summary>
    [RequireComponent(typeof(SkillNodeView))]
    public class SkillIconView : MonoBehaviour
    {
        [SerializeField] private Image icon;

        private SkillNodeView _view;
        private SkillNodeData _shown;

        private void Awake()
        {
            _view = GetComponent<SkillNodeView>();
            if (icon != null)
            {
                icon.enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (icon == null || _view.Node == _shown)
            {
                return;
            }

            _shown = _view.Node;
            Sprite sprite = _shown != null ? Resources.Load<Sprite>("SkillIcons/" + _shown.id) : null;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
    }
}
