using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// 共用物件池（SDD §3.10：每種彈幕、特效各一個池）。以 prefab 為鍵，第一次用到或 Prewarm 時建立，
    /// 池裡的物件放在目前場景的 [Pools] 底下，換場景時一起清掉。
    /// 怪物彈幕、Boss 彈幕、特效、拾取物都從這裡取用；玩家子彈由 PlayerController 自己的池管理。
    /// </summary>
    public static class PoolRegistry
    {
        private interface IEntry
        {
        }

        private sealed class Entry<T> : IEntry where T : Component
        {
            public ObjectPool<T> Pool;
            public System.Action<T> Release;
        }

        private static readonly Dictionary<Component, IEntry> Entries = new Dictionary<Component, IEntry>();
        private static Transform _root;
        private static bool _hooked;

        /// <summary>預先建立（關卡開始時呼叫，避免戰鬥中第一次發射才產生）。</summary>
        public static void Prewarm<T>(T prefab, int count = 50) where T : Component
        {
            if (prefab != null)
            {
                GetEntry(prefab, count);
            }
        }

        /// <summary>從池中取出並啟用；release 用來在結束時收回。</summary>
        public static T Get<T>(T prefab, out System.Action<T> release, int prewarm = 50) where T : Component
        {
            Entry<T> entry = GetEntry(prefab, prewarm);
            release = entry.Release;
            return entry.Pool.Get();
        }

        /// <summary>發射一顆池中的子彈。</summary>
        public static Projectile FireProjectile(Projectile prefab, Vector2 position, Vector2 direction, float speed,
            int damage, float lifetime, Transform owner)
        {
            if (prefab == null)
            {
                return null;
            }

            System.Action<Projectile> release;
            Projectile bullet = Get(prefab, out release);
            bullet.Launch(position, direction, speed, damage, lifetime, owner, release);
            return bullet;
        }

        public static void Clear()
        {
            Entries.Clear();
            _root = null;
        }

        private static Entry<T> GetEntry<T>(T prefab, int prewarm) where T : Component
        {
            if (prefab == null)
            {
                throw new System.ArgumentNullException(nameof(prefab));
            }

            Hook();
            if (_root == null)
            {
                // 根物件已隨場景銷毀，舊的池全部失效
                Entries.Clear();
                var rootObject = new GameObject("[Pools]");
                _root = rootObject.transform;
            }

            IEntry existing;
            if (Entries.TryGetValue(prefab, out existing))
            {
                var typed = existing as Entry<T>;
                if (typed != null)
                {
                    return typed;
                }
            }

            var entry = new Entry<T>();
            entry.Pool = new ObjectPool<T>(prefab, prewarm, _root);
            ObjectPool<T> pool = entry.Pool;
            entry.Release = item => pool.Release(item);
            Entries[prefab] = entry;
            return entry;
        }

        private static void Hook()
        {
            if (_hooked)
            {
                return;
            }

            _hooked = true;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            if (_root == null || _root.gameObject.scene == scene)
            {
                Clear();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Clear();
        }
    }
}
