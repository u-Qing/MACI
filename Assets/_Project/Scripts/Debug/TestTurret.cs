using System;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 測試砲台：玩家進入射程時，定時朝玩家發射怪物彈幕（EnemyBullet 圖層，傷害 5）。
    /// 用來測閃避無敵（TC-DOD-01）與受擊流程；T11 的正式遠程怪完成後可以刪掉。
    /// </summary>
    public class TestTurret : MonoBehaviour
    {
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField] private bool firing = true;
        [SerializeField, Min(0.05f)] private float interval = 0.6f;
        [SerializeField, Min(0.1f)] private float bulletSpeed = 7f;
        [SerializeField, Min(0)] private int damage = 5;
        [SerializeField, Min(0.5f)] private float range = 9f;
        [SerializeField, Min(0.1f)] private float bulletLifetime = 3f;

        private ObjectPool<Projectile> _pool;
        private Action<Projectile> _release;
        private float _timer;

        private void Awake()
        {
            if (bulletPrefab == null)
            {
                Debug.LogWarning("TestTurret 沒有指定子彈 Prefab。");
                return;
            }

            var root = new GameObject(name + " Bullets").transform;
            _pool = new ObjectPool<Projectile>(bulletPrefab, 20, root);
            _release = ReleaseBullet;
        }

        private void Update()
        {
            if (!firing || _pool == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _timer -= dt;
            if (_timer > 0f)
            {
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null || !player.IsAlive)
            {
                return;
            }

            Vector2 from = transform.position;
            Vector2 toPlayer = (Vector2)player.transform.position - from;
            if (toPlayer.magnitude > range)
            {
                return;
            }

            _timer = interval;
            Projectile bullet = _pool.Get();
            bullet.Launch(from, toPlayer, bulletSpeed, damage, bulletLifetime, transform, _release);
        }

        private void ReleaseBullet(Projectile bullet)
        {
            _pool.Release(bullet);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.6f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}
