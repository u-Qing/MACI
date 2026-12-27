using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 靠近北側邊界時，鏡頭往上移一點，看得到遠方的城市與入口招牌。CameraFollow 每幀詢問要移多少。
    /// </summary>
    public sealed class NorthView : MonoBehaviour
    {
        [Serializable]
        public struct Edge
        {
            public float left;
            public float right;
            public float top;
            public float bottom;
        }

        [Tooltip("最多往上移幾單位；畫面高度是 14。太大會看不到南邊的怪物")]
        [SerializeField, Min(0f)] private float maxShift = 2.5f;
        [Tooltip("離北側多近開始移動")]
        [SerializeField, Min(1f)] private float range = 7f;
        [SerializeField] private Edge[] edges = new Edge[0];

        private static NorthView _current;

        public void Configure(Edge[] value)
        {
            edges = value;
        }

        private void OnEnable()
        {
            _current = this;
        }

        private void OnDisable()
        {
            if (_current == this)
            {
                _current = null;
            }
        }

        /// <summary>目標在 position 時鏡頭往上移的距離；沒有這個元件的場景是 0。</summary>
        public static float Shift(Vector2 position)
        {
            return _current != null ? Shift(position, _current.edges, _current.range, _current.maxShift) : 0f;
        }

        public static float Shift(Vector2 position, Edge[] edges, float range, float maxShift)
        {
            foreach (Edge edge in edges)
            {
                if (position.x >= edge.left && position.x <= edge.right && position.y <= edge.top && position.y >= edge.bottom)
                {
                    return maxShift * Mathf.SmoothStep(1f, 0f, (edge.top - position.y) / range);
                }
            }

            return 0f;
        }
    }
}
