using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>關卡卡片的外觀：地圖縮圖（Resources/LevelMaps/{levelId}）、鎖頭，以及目前預覽的外框。</summary>
    public class LevelMapThumb : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private Image lockIcon;
        [SerializeField] private Image outline;
        [SerializeField] private TMP_Text rankText;

        private static readonly Color Normal = new Color(0.24f, 0.92f, 1f, 0.45f);
        private static readonly Color Locked = new Color(0.45f, 0.5f, 0.62f, 0.35f);
        private static readonly Color Selected = new Color(1f, 0.82f, 0.29f, 1f);

        private bool _unlocked = true;
        private bool _selected;

        private void Start()
        {
            var card = GetComponent<LevelCardView>();
            if (card == null || card.Level == null)
            {
                return;
            }

            _unlocked = card.Unlocked;
            if (image != null)
            {
                var sprite = Resources.Load<Sprite>("LevelMaps/" + card.Level.levelId);
                image.enabled = sprite != null;
                image.sprite = sprite;
                image.color = _unlocked ? Color.white : new Color(0.35f, 0.35f, 0.4f, 1f);
            }

            if (lockIcon != null)
            {
                lockIcon.enabled = !_unlocked;
                if (!_unlocked && rankText != null)
                {
                    rankText.text = string.Empty; // 用鎖頭圖示代替「鎖」字
                }
            }

            UpdateOutline();
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            UpdateOutline();
        }

        private void UpdateOutline()
        {
            if (outline != null)
            {
                outline.color = _selected ? Selected : _unlocked ? Normal : Locked;
            }
        }
    }
}
