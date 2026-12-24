using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 修復包（FR-9.9）：走近自動拾取，回復 HP。HP 全滿時不會被撿走，留在原地等玩家需要。
    /// 圖片在 Resources/UI/pickup_repair；數量很少（每個封鎖戰一個），直接建立，不使用物件池。
    /// </summary>
    public class RepairPickup : MonoBehaviour
    {
        public const int HealAmount = 25;
        private const float AttractRadius = 1.8f;
        private const float CollectRadius = 0.5f;
        private const float FlySpeed = 11f;

        private Transform _visual;
        private float _age;
        private float _ringLeft;
        private bool _attracting;

        /// <summary>實際回復量：不會超過最大 HP。</summary>
        public static int HealFor(int hp, int maxHp)
        {
            return Mathf.Clamp(maxHp - hp, 0, HealAmount);
        }

        public static RepairPickup Spawn(Vector2 position)
        {
            var go = new GameObject("RepairPickup");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var pickup = go.AddComponent<RepairPickup>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = Resources.Load<Sprite>("UI/pickup_repair");
            spriteRenderer.sortingOrder = 30;
            pickup._visual = visual.transform;
            return pickup;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _age += dt;
            float grow = Mathf.Clamp01(_age / 0.25f);
            _visual.localScale = Vector3.one * grow;
            _visual.localPosition = new Vector3(0f, 0.12f * Mathf.Sin(_age * 3f), 0f);
            _ringLeft -= dt;
            if (_ringLeft <= 0f)
            {
                _ringLeft = 1.4f; // 定時發出光圈，遠一點也看得到
                RingBurst.Play(transform.position, 1.1f, new Color(0.35f, 1f, 0.6f, 0.8f));
            }

            PlayerController player = PlayerController.Instance;
            if (player == null || !player.IsAlive || _age < 0.4f)
            {
                return;
            }

            int amount = HealFor(player.Hp, player.MaxHp);
            if (amount <= 0)
            {
                _attracting = false;
                return;
            }

            Vector2 position = transform.position;
            Vector2 target = player.transform.position;
            float distance = Vector2.Distance(position, target);
            if (distance <= CollectRadius)
            {
                player.Heal(amount);
                DamageNumbers.ShowHeal(target, amount);
                AudioManager.PlaySfx(Sfx.Heal);
                Destroy(gameObject);
                return;
            }

            _attracting |= distance <= AttractRadius * player.PickupRangeMultiplier;
            if (_attracting)
            {
                transform.position = Vector2.MoveTowards(position, target, FlySpeed * dt);
            }
        }
    }

    /// <summary>封鎖戰清除後，在最後一次命中怪物的地方放一個修復包；第五關改由守關者回復 HP；第 3、4 關等守關者倒下後才放。</summary>
    public class RepairDirector : MonoBehaviour
    {
        private readonly List<Vector2> _reserved = new List<Vector2>();
        private Sector[] _sectors = new Sector[0];
        private Vector2 _lastDeath;
        private bool _hasDeath;

        public static bool ShouldDrop(SectorType type, bool guardian)
        {
            return type == SectorType.Lockdown && !guardian;
        }

        private void Start()
        {
            LevelManager manager = LevelManager.Instance;
            if (manager == null)
            {
                return;
            }

            _sectors = new Sector[manager.Sectors.Count];
            for (int i = 0; i < _sectors.Length; i++)
            {
                _sectors[i] = manager.Sectors[i];
                _sectors[i].Cleared += HandleCleared;
            }

            CombatSystem.DamageApplied += HandleDamage;
        }

        private void OnDestroy()
        {
            CombatSystem.DamageApplied -= HandleDamage;
            foreach (Sector sector in _sectors)
            {
                if (sector != null)
                {
                    sector.Cleared -= HandleCleared;
                }
            }
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            var enemy = target as EnemyBase;
            var part = target as BodyPart;
            BossController boss = part != null ? part.Boss : target as BossController;
            if (enemy != null)
            {
                _lastDeath = enemy.Position;
                _hasDeath = true;
            }
            else if (boss != null && boss.IsGuardian)
            {
                _lastDeath = boss.transform.position;
                _hasDeath = true;
            }
        }

        private void HandleCleared(Sector sector)
        {
            bool guardian = sector.Config != null && sector.Config.guardian && LevelManager.Instance != null && LevelManager.Instance.GuardianHeals;
            if (!ShouldDrop(sector.Type, guardian) || RunRules.Has(RunRule.NoRepair))
            {
                return;
            }

            Vector2 desired = _hasDeath ? _lastDeath : (Vector2)sector.transform.position;
            Vector2 position = SpawnPlanner.FindFreePosition(desired, 0.45f, _reserved, SpawnPlanner.BlockingMask);
            RepairPickup.Spawn(position);
            if (LevelOverlayUI.Instance != null)
            {
                LevelOverlayUI.Instance.ShowToast("區域清除", "修復包已投下，回復 " + RepairPickup.HealAmount + " HP", 3f);
            }
        }
    }
}
