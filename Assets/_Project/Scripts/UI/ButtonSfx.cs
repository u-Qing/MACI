using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>按鈕的滑過與按下音效（FR-7.2），掛在 Button 上；按鈕停用時不出聲。</summary>
    [RequireComponent(typeof(Selectable))]
    public class ButtonSfx : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISubmitHandler
    {
        private Selectable _selectable;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            PlayIfEnabled(Sfx.Hover);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                PlayIfEnabled(Sfx.Click);
            }
        }

        public void OnSubmit(BaseEventData eventData)
        {
            PlayIfEnabled(Sfx.Click);
        }

        private void PlayIfEnabled(Sfx sound)
        {
            if (_selectable != null && _selectable.IsInteractable())
            {
                AudioManager.PlaySfx(sound);
            }
        }
    }
}
