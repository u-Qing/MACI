using UnityEngine;
using UnityEngine.EventSystems;

namespace CyberInvasion
{
    /// <summary>滑鼠移到關卡卡片上，或用鍵盤選到時，右側的預覽換成這一關。鎖定的關卡也能預覽。</summary>
    [RequireComponent(typeof(LevelCardView))]
    public class LevelCardHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            // 進入畫面時游標剛好停在卡片上不算，滑鼠真的移過來才換預覽；否則會蓋掉預設的關卡
            if (eventData.IsPointerMoving())
            {
                Show();
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            Show();
        }

        private void Show()
        {
            if (LevelPreviewUI.Instance != null)
            {
                LevelPreviewUI.Instance.Show(GetComponent<LevelCardView>());
            }
        }
    }
}
