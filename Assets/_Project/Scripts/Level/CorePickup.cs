using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 高能核心拾取物（FR-3.4、SDD §3.7）：怪物死亡時噴出，玩家走近就被吸過去並自動拾取，
    /// 拾取先進 ResourceSystem 的本次緩衝。吸附範圍 × PlayerController.PickupRangeMultiplier（磁吸模組，T18）。
    /// Boss 死亡時 LevelManager 會呼叫 CollectAll，把場上剩下的全部收進緩衝（規格補充 G、TC-RES-06）。
    /// </summary>
    public class CorePickup : MonoBehaviour
    {
        private static readonly List<CorePickup> Active = new List<CorePickup>();

        [SerializeField, Min(0f)] private float attractRadius = 1.6f;
        [SerializeField, Min(0.05f)] private float collectRadius = 0.4f;
        [SerializeField, Min(0.1f)] private float flySpeed = 12f;
        [SerializeField, Min(0f)] private float scatterSpeed = 2.5f;
        [SerializeField] private Transform visual;

        private System.Action<CorePickup> _release;
        private Vector2 _scatter;
        private float _settleTime;
        private bool _attracting;
        private bool _alive;

        public int Value { get; private set; }

        /// <summary>目前場上的核心數量（拾取物個數）。</summary>
        public static int ActiveCount
        {
            get { return Active.Count; }
        }

        public static void Spawn(CorePickup prefab, Vector2 position, int value)
        {
            if (prefab == null || value <= 0)
            {
                return;
            }

            System.Action<CorePickup> release;
            CorePickup pickup = PoolRegistry.Get(prefab, out release, 20);
            pickup.Begin(position, value, release);
        }

        /// <summary>把場上所有核心收進緩衝，回傳總值。</summary>
        public static int CollectAll()
        {
            int total = 0;
            var copy = new List<CorePickup>(Active);
            foreach (CorePickup pickup in copy)
            {
                if (pickup != null && pickup._alive)
                {
                    total += pickup.Value;
                    pickup.Collect();
                }
            }

            return total;
        }

        public void Begin(Vector2 position, int value, System.Action<CorePickup> release)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            Value = value;
            _release = release;
            _scatter = UnityEngine.Random.insideUnitCircle * scatterSpeed;
            _settleTime = 0.25f;
            _attracting = false;
            _alive = true;
            float size = value >= 10 ? 1.8f : (value >= 2 ? 1.2f : 1f);
            transform.localScale = Vector3.one * size;
            if (!Active.Contains(this))
            {
                Active.Add(this);
            }
        }

        private void Update()
        {
            if (!_alive)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (visual != null)
            {
                visual.Rotate(0f, 0f, 180f * dt);
            }

            Vector2 position = transform.position;
            if (_settleTime > 0f)
            {
                _settleTime -= dt;
                position += _scatter * dt;
                _scatter *= Mathf.Clamp01(1f - 6f * dt);
                transform.position = position;
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null || !player.IsAlive)
            {
                return;
            }

            Vector2 target = player.transform.position;
            float distance = Vector2.Distance(position, target);
            if (distance <= collectRadius)
            {
                Collect();
                return;
            }

            if (!_attracting && distance <= attractRadius * player.PickupRangeMultiplier)
            {
                _attracting = true;
            }

            if (_attracting)
            {
                transform.position = Vector2.MoveTowards(position, target, flySpeed * dt);
            }
        }

        public void Collect()
        {
            if (!_alive)
            {
                return;
            }

            _alive = false;
            Active.Remove(this);
            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.AddRunCores(Value);
            }

            if (_release != null)
            {
                _release(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            _alive = false;
            Active.Remove(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active.Clear();
        }
    }
}
