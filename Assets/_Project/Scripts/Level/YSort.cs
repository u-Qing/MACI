using UnityEngine;

namespace CyberInvasion
{
    /// <summary>掩體依底部的 y 和角色一起排前後：角色走到掩體後面會被遮住，走到前面則蓋住掩體。</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class YSort : MonoBehaviour
    {
        [Tooltip("底部相對於物件中心的 y。")]
        [SerializeField] private float footOffset = -0.9f;

        private SpriteRenderer _renderer;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            _renderer.sortingOrder = VisualMath.SortingOrder(transform.position.y + footOffset - CharacterVisual.ReferenceY);
        }
    }
}
