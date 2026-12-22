using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 物件池（SDD §3.10、FR-4.6）：建立時預先產生 prewarm 個，不夠時自動擴充。
    /// 戰鬥中彈幕與特效一律 Get／Release，不 Instantiate／Destroy。
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _inactive = new Stack<T>();
        private readonly HashSet<T> _inPool = new HashSet<T>();
        private int _created;

        public ObjectPool(T prefab, int prewarm = 50, Transform parent = null)
        {
            if (prefab == null)
            {
                throw new System.ArgumentNullException(nameof(prefab));
            }

            _prefab = prefab;
            _parent = parent;

            for (int i = 0; i < prewarm; i++)
            {
                T item = Create();
                item.gameObject.SetActive(false);
                _inactive.Push(item);
                _inPool.Add(item);
            }
        }

        /// <summary>總共建立過幾個（含使用中）。</summary>
        public int CountAll
        {
            get { return _created; }
        }

        /// <summary>目前在池中待用的數量。</summary>
        public int CountInactive
        {
            get { return _inactive.Count; }
        }

        public T Get()
        {
            T item = null;
            while (_inactive.Count > 0)
            {
                T candidate = _inactive.Pop();
                _inPool.Remove(candidate);
                if (candidate != null)
                {
                    item = candidate;
                    break;
                }
            }

            if (item == null)
            {
                item = Create();
            }

            item.gameObject.SetActive(true);
            return item;
        }

        /// <summary>收回。重複收回同一個物件會被忽略。</summary>
        public void Release(T item)
        {
            if (item == null || _inPool.Contains(item))
            {
                return;
            }

            item.gameObject.SetActive(false);
            _inactive.Push(item);
            _inPool.Add(item);
        }

        private T Create()
        {
            T item = Object.Instantiate(_prefab, _parent);
            _created++;
            return item;
        }
    }
}
