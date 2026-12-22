using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    public class ObjectPoolTests
    {
        private GameObject _prefab;
        private GameObject _parent;

        [SetUp]
        public void SetUp()
        {
            _prefab = new GameObject("PoolPrefab");
            _parent = new GameObject("PoolParent");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_parent);
            Object.DestroyImmediate(_prefab);
        }

        [Test]
        public void Prewarm_CreatesInactiveObjects()
        {
            var pool = new ObjectPool<Transform>(_prefab.transform, 5, _parent.transform);

            Assert.AreEqual(5, pool.CountAll);
            Assert.AreEqual(5, pool.CountInactive);
            Assert.AreEqual(5, _parent.transform.childCount);
            foreach (Transform child in _parent.transform)
            {
                Assert.IsFalse(child.gameObject.activeSelf);
            }
        }

        [Test]
        public void GetAndRelease_ReusesSameObject()
        {
            var pool = new ObjectPool<Transform>(_prefab.transform, 1, _parent.transform);

            Transform first = pool.Get();
            Assert.IsTrue(first.gameObject.activeSelf);
            pool.Release(first);
            Assert.IsFalse(first.gameObject.activeSelf);

            Transform second = pool.Get();
            Assert.AreSame(first, second);
            Assert.AreEqual(1, pool.CountAll);
        }

        [Test]
        public void Get_ExpandsWhenEmpty()
        {
            var pool = new ObjectPool<Transform>(_prefab.transform, 2, _parent.transform);

            pool.Get();
            pool.Get();
            Transform third = pool.Get();

            Assert.IsNotNull(third);
            Assert.AreEqual(3, pool.CountAll);
            Assert.AreEqual(0, pool.CountInactive);
        }

        [Test]
        public void Release_Twice_IsIgnored()
        {
            var pool = new ObjectPool<Transform>(_prefab.transform, 0, _parent.transform);
            Transform item = pool.Get();

            pool.Release(item);
            pool.Release(item);

            Assert.AreEqual(1, pool.CountInactive);
        }

        [Test]
        public void Get_SkipsDestroyedObjects()
        {
            var pool = new ObjectPool<Transform>(_prefab.transform, 1, _parent.transform);
            Transform item = pool.Get();
            pool.Release(item);
            Object.DestroyImmediate(item.gameObject);

            Transform next = pool.Get();

            Assert.IsTrue(next != null);
            Assert.AreEqual(2, pool.CountAll);
        }
    }
}
