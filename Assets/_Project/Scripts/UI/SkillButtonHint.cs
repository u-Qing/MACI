using TMPro;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>關卡選擇的「技能樹」按鈕：有技能可以解鎖或升級時，顯示數量並換成金色（FR-9.15）。</summary>
    public class SkillButtonHint : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        private static readonly Color Highlight = new Color(1f, 0.85f, 0.3f, 1f);

        private SkillSystem _skills;
        private Color _normal = Color.white;

        private void Start()
        {
            if (label != null)
            {
                _normal = label.color;
            }

            _skills = SkillSystem.Instance;
            if (_skills != null)
            {
                _skills.SkillsChanged += Refresh;
            }

            Refresh();
        }

        private void OnDestroy()
        {
            if (_skills != null)
            {
                _skills.SkillsChanged -= Refresh;
            }
        }

        private void Refresh()
        {
            if (label == null)
            {
                return;
            }

            int count = SkillHints.CountAvailable(_skills);
            label.text = SkillHints.ButtonLabel(count);
            label.color = count > 0 ? Highlight : _normal;
        }
    }
}
