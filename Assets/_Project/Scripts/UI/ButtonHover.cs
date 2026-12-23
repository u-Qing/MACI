using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>滑鼠移到按鈕上或用鍵盤選到時略微放大，離開後恢復。停用的按鈕不動。</summary>
    [RequireComponent(typeof(Selectable))]
    public class ButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField, Min(1f)] private float scale = 1.04f;
        [SerializeField, Min(1f)] private float speed = 14f;

        private Selectable _selectable;
        private bool _pointer;
        private bool _selected;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        private void OnDisable()
        {
            _pointer = false;
            _selected = false;
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _pointer = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pointer = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
        }

        private void Update()
        {
            bool active = (_pointer || _selected) && _selectable.IsInteractable();
            float current = transform.localScale.x;
            float next = Mathf.MoveTowards(current, active ? scale : 1f, (scale - 1f) * speed * Time.unscaledDeltaTime);
            if (!Mathf.Approximately(current, next))
            {
                transform.localScale = new Vector3(next, next, 1f);
            }
        }
    }
}
