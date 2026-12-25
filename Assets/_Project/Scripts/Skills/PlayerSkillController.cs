using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 玩家的技能施放與被動加成（FR-3.2、3.3、SDD §3.6），掛在玩家身上。
    /// - 主動：Q 衝擊波、E 電磁護盾、R 過載。未解鎖按了沒反應（Console 提示）；冷卻中忽略。
    /// - 被動：關卡開始與解鎖時套用（裝甲強化 HP+20、能量加速 攻擊 +20%、磁吸模組 拾取 ×2）。
    /// - HUD：技能列顯示「Q 衝擊波」或「Q 未解鎖」，冷卻遮罩由 1 遞減到 0（TC-SKL-USE）。
    /// - 角色專屬戰鬥（HeroKits）啟用時，技能的效果與被動由 PlayerKit 執行，這裡只負責按鍵、解鎖、冷卻與 HUD。
    /// 技能清單來自 SkillSystem；沒有 SkillSystem（直接開 Sandbox）時技能全部視為未解鎖。
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerSkillController : MonoBehaviour
    {
        [Tooltip("衝擊波打得到的圖層（預設 Enemy）。")]
        [SerializeField] private LayerMask enemyLayers = 1 << GameLayers.Enemy;
        [SerializeField] private Color shockwaveColor = new Color(0.2f, 0.95f, 1f, 0.9f);
        [SerializeField] private Color shieldColor = new Color(0.35f, 0.6f, 1f, 0.75f);
        [SerializeField] private Color overloadColor = new Color(1f, 0.25f, 0.85f, 1f);
        [Tooltip("除錯：無視解鎖狀態，所有技能都可以用（Sandbox 測試）。")]
        [SerializeField] private bool debugUnlockAll;

        private readonly SkillCooldown[] _cooldowns = { new SkillCooldown(), new SkillCooldown(), new SkillCooldown() };
        private readonly HashSet<IDamageable> _hitBuffer = new HashSet<IDamageable>();

        private PlayerController _player;
        private ShieldAbsorber _shield;
        private RingEffect _ring;
        private SpriteRenderer _bodyRenderer;
        private Color _bodyBaseColor = Color.white;
        private float _overloadLeft;
        private float _overloadMultiplier = 1f;
        private SkillSystem _subscribed;
        private float _baseFireRate = 1f;
        private float _shockwaveRadiusBonus;
        private int _shieldBonus;
        private float _overloadBonusSeconds;
        private int _killHeal;

        /// <summary>成功施放時觸發，參數為 0 = Q、1 = E、2 = R（音效用）。</summary>
        public static event System.Action<int> Casted;

        public bool OverloadActive
        {
            get { return _overloadLeft > 0f; }
        }

        public bool DebugUnlockAll
        {
            get { return debugUnlockAll; }
            set
            {
                debugUnlockAll = value;
                RefreshLabels();
                if (_player != null && _player.Kit != null)
                {
                    ApplyPassives(); // 角色技能的進階節點大多是被動
                }
            }
        }

        /// <summary>電磁護盾。</summary>
        internal ShieldAbsorber Shield
        {
            get { return _shield; }
        }

        public float CooldownRemaining(int slot)
        {
            return slot >= 0 && slot < _cooldowns.Length ? _cooldowns[slot].Remaining : 0f;
        }

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _bodyRenderer = _player.BodyRenderer;
            if (_bodyRenderer == null)
            {
                _bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (_bodyRenderer != null)
            {
                _bodyBaseColor = _bodyRenderer.color;
            }

            _shield = GetComponent<ShieldAbsorber>();
            if (_shield == null)
            {
                _shield = gameObject.AddComponent<ShieldAbsorber>();
            }

            if (_shield.Visual == null)
            {
                _shield.Visual = CreateShieldVisual();
            }

            _player.RefreshAbsorbers();
        }

        private void Start()
        {
            _ring = RingEffect.Create("ShockwaveRing", 20);
            Subscribe();
            ApplyPassives();
            RefreshLabels();
        }

        private void OnEnable()
        {
            Subscribe();
            CombatSystem.DamageApplied += HandleDamageApplied;
        }

        private void OnDisable()
        {
            CombatSystem.DamageApplied -= HandleDamageApplied;
            if (_subscribed != null)
            {
                _subscribed.SkillsChanged -= HandleSkillsChanged;
                _subscribed = null;
            }
        }

        private void OnDestroy()
        {
            if (_ring != null)
            {
                Destroy(_ring.gameObject);
            }
        }

        private void Subscribe()
        {
            SkillSystem skills = SkillSystem.Instance;
            if (skills == null || _subscribed == skills)
            {
                return;
            }

            skills.SkillsChanged += HandleSkillsChanged;
            _subscribed = skills;
        }

        /// <summary>奈米修復：擊敗怪物時回血。</summary>
        private void HandleDamageApplied(IDamageable target, int dealt)
        {
            if (_killHeal > 0 && target is EnemyBase && !target.IsAlive)
            {
                _player.Heal(_killHeal);
            }
        }

        /// <summary>所有主動技能的冷卻多等 seconds 秒（對抗性擾動狙擊手的干擾彈）。</summary>
        public void Jam(float seconds)
        {
            for (int slot = 0; slot < _cooldowns.Length; slot++)
            {
                SkillNodeData skill = FindActive(slot);
                if (skill != null && IsUsable(skill))
                {
                    _cooldowns[slot].Extend(seconds);
                }
            }
        }

        /// <summary>所有主動技能的剩餘冷卻減少 seconds 秒（連殺加成，FR-10.7）。</summary>
        public void Recover(float seconds)
        {
            foreach (SkillCooldown cooldown in _cooldowns)
            {
                cooldown.Reduce(seconds);
            }
        }

        private void HandleSkillsChanged()
        {
            ApplyPassives();
            RefreshLabels();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _cooldowns.Length; i++)
            {
                _cooldowns[i].Tick(dt);
                if (HUD.Instance != null)
                {
                    HUD.Instance.SetSkillCooldown(i, _cooldowns[i].Ratio);
                }
            }

            TickOverload(dt);

            InputHandler input = InputHandler.Instance;
            if (input == null || !_player.IsAlive || dt <= 0f)
            {
                return;
            }

            if (input.SkillQ)
            {
                TryCast(0);
            }

            if (input.SkillE)
            {
                TryCast(1);
            }

            if (input.SkillR)
            {
                TryCast(2);
            }
        }

        /// <summary>這一格有已解鎖的主動技能（冷卻中也算）。</summary>
        public bool CanUse(int slot)
        {
            SkillNodeData skill = FindActive(slot);
            return skill != null && IsUsable(skill);
        }

        /// <summary>施放某個快捷鍵的技能，成功回傳 true。</summary>
        public bool TryCast(int slot)
        {
            SkillNodeData skill = FindActive(slot);
            if (skill == null)
            {
                return false;
            }

            if (!IsUsable(skill))
            {
                Debug.Log("[Skill] " + SkillNodeData.SlotKey(slot) + "「" + skill.displayName + "」尚未解鎖");
                return false;
            }

            if (SkillLock.IsLocked(slot))
            {
                NoticeUI.Show(SkillLock.KeyName(slot) + " 被加密，打掉金鑰才能解鎖", 1f);
                return false;
            }

            if (!_cooldowns[slot].Ready || !_player.IsAlive)
            {
                return false;
            }

            switch (skill.effect)
            {
                case SkillEffect.Shockwave:
                    CastShockwave(skill);
                    break;
                case SkillEffect.Shield:
                    _shield.Activate(Mathf.RoundToInt(skill.value) + _shieldBonus, skill.duration);
                    break;
                case SkillEffect.Overload:
                    _overloadMultiplier = Mathf.Max(1f, skill.value);
                    _overloadLeft = skill.duration + _overloadBonusSeconds;
                    _player.FireRateMultiplier = _baseFireRate * _overloadMultiplier;
                    Debug.Log("[Skill] 過載：攻速 ×" + _overloadMultiplier + "，" + _overloadLeft + " 秒");
                    break;
                case SkillEffect.Kit:
                    if (_player.Kit == null || !_player.Kit.Cast(skill))
                    {
                        return false;
                    }

                    break;
                default:
                    return false;
            }

            _cooldowns[slot].Start(SkillLevels.Cooldown(skill, LevelOf(skill)) * _player.Modifiers.SkillCooldown);
            if (Casted != null)
            {
                Casted(slot);
            }

            return true;
        }

        private void CastShockwave(SkillNodeData skill)
        {
            Vector2 center = transform.position;
            float radius = Mathf.Max(0.1f, skill.radius + _shockwaveRadiusBonus);
            int damage = Mathf.RoundToInt(SkillLevels.Value(skill, LevelOf(skill)) * _player.DamageMultiplier *
                                          _player.Modifiers.TotalDamage);
            if (_ring != null)
            {
                _ring.Play(center, radius, shockwaveColor);
            }

            if (_player.Modifiers.PurgeBullets)
            {
                BulletQuery.Purge(center, radius);
            }

            _hitBuffer.Clear();
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius, enemyLayers);

            // 同一隻 Boss 只扣一次：範圍內有未破壞的部位就打最近的部位（部位與總 HP 一起扣），否則打本體
            var bossTargets = new Dictionary<BossController, IDamageable>();
            var bossDistance = new Dictionary<BossController, float>();
            foreach (Collider2D hit in hits)
            {
                if (hit == null)
                {
                    continue;
                }

                var part = hit.GetComponentInParent<BodyPart>();
                if (part != null && part.Boss != null)
                {
                    if (!part.IsAlive)
                    {
                        continue;
                    }

                    float d = ((Vector2)hit.transform.position - center).sqrMagnitude;
                    float best;
                    IDamageable current;
                    bool hasCurrent = bossTargets.TryGetValue(part.Boss, out current);
                    if (!hasCurrent || current is BossController || !bossDistance.TryGetValue(part.Boss, out best) || d < best)
                    {
                        bossTargets[part.Boss] = part;
                        bossDistance[part.Boss] = d;
                    }

                    continue;
                }

                var boss = hit.GetComponentInParent<BossController>();
                if (boss != null)
                {
                    if (!bossTargets.ContainsKey(boss))
                    {
                        bossTargets[boss] = boss;
                    }

                    continue;
                }

                var target = hit.GetComponentInParent<IDamageable>();
                if (target != null && !(target is PlayerController))
                {
                    _hitBuffer.Add(target);
                }
            }

            int count = 0;
            foreach (IDamageable target in _hitBuffer)
            {
                if (CombatSystem.ApplyDamage(target, damage) > 0)
                {
                    count++;
                }
            }

            foreach (KeyValuePair<BossController, IDamageable> pair in bossTargets)
            {
                if (CombatSystem.ApplyDamage(pair.Value, damage) > 0)
                {
                    count++;
                }
            }

            Debug.Log("[Skill] 衝擊波 半徑 " + radius + "、傷害 " + damage + "，命中 " + count + " 個目標");
        }

        private void TickOverload(float dt)
        {
            if (_overloadLeft <= 0f)
            {
                return;
            }

            _overloadLeft -= dt;
            if (!_player.IsAlive)
            {
                // 死亡時由 PlayerController 處理外觀，這裡只收掉加成
                _overloadLeft = 0f;
                _player.FireRateMultiplier = _baseFireRate;
                return;
            }

            if (_bodyRenderer != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 20f);
                _bodyRenderer.color = Color.Lerp(_bodyBaseColor, overloadColor, 0.35f + 0.35f * pulse);
            }

            if (_overloadLeft <= 0f)
            {
                _overloadLeft = 0f;
                _player.FireRateMultiplier = _baseFireRate;
                if (_bodyRenderer != null)
                {
                    _bodyRenderer.color = _bodyBaseColor;
                }

                Debug.Log("[Skill] 過載結束");
            }
        }

        /// <summary>重新套用被動技能（關卡開始、解鎖後）。</summary>
        public void ApplyPassives()
        {
            if (_player.Kit != null)
            {
                _player.Kit.ApplyPassives();
                return;
            }

            int hpBonus = 0;
            float damage = 1f;
            float pickup = 1f;
            float fireRate = 1f;
            float moveSpeed = 1f;
            _shockwaveRadiusBonus = 0f;
            _shieldBonus = 0;
            _overloadBonusSeconds = 0f;
            _killHeal = 0;
            SkillSystem skills = SkillSystem.Instance;
            if (skills != null)
            {
                foreach (SkillNodeData skill in skills.Nodes)
                {
                    if (skill == null || skill.type != SkillType.Passive || !IsUsable(skill))
                    {
                        continue;
                    }

                    float value = SkillLevels.Value(skill, LevelOf(skill));
                    switch (skill.effect)
                    {
                        case SkillEffect.MaxHp:
                            hpBonus += Mathf.RoundToInt(value);
                            break;
                        case SkillEffect.Damage:
                            damage += value;
                            break;
                        case SkillEffect.PickupRange:
                            pickup *= Mathf.Max(1f, value);
                            break;
                        case SkillEffect.ShockwaveRadius:
                            _shockwaveRadiusBonus += value;
                            break;
                        case SkillEffect.ShieldAmount:
                            _shieldBonus += Mathf.RoundToInt(value);
                            break;
                        case SkillEffect.OverloadDuration:
                            _overloadBonusSeconds += value;
                            break;
                        case SkillEffect.KillHeal:
                            _killHeal += Mathf.RoundToInt(value);
                            break;
                        case SkillEffect.FireRate:
                            fireRate += value;
                            break;
                        case SkillEffect.MoveSpeed:
                            moveSpeed += value;
                            break;
                    }
                }
            }

            _player.SetMaxHpBonus(hpBonus);
            _player.DamageMultiplier = damage;
            _player.PickupRangeMultiplier = pickup;
            _player.MoveSpeedMultiplier = moveSpeed;
            _baseFireRate = fireRate;
            _player.FireRateMultiplier = OverloadActive ? fireRate * _overloadMultiplier : fireRate;
        }

        private void RefreshLabels()
        {
            if (HUD.Instance == null)
            {
                return;
            }

            for (int slot = 0; slot < 3; slot++)
            {
                SkillNodeData skill = FindActive(slot);
                // 按鍵由 HUD 的鍵帽顯示，這裡只寫技能名稱
                string text = skill == null ? string.Empty
                    : IsUsable(skill) ? skill.displayName : "<color=#7C87A6>未解鎖</color>";
                HUD.Instance.SetSkillLabel(slot, text);
            }
        }

        internal bool IsUsable(SkillNodeData skill)
        {
            if (debugUnlockAll)
            {
                return true;
            }

            SkillSystem skills = SkillSystem.Instance;
            return skills != null && skills.IsUnlocked(skill.id);
        }

        internal int LevelOf(SkillNodeData skill)
        {
            SkillSystem skills = SkillSystem.Instance;
            return Mathf.Max(1, skills != null ? skills.GetLevel(skill.id) : 1);
        }

        private static SkillNodeData FindActive(int slot)
        {
            SkillSystem skills = SkillSystem.Instance;
            if (skills == null)
            {
                return null;
            }

            foreach (SkillNodeData skill in skills.Nodes)
            {
                if (skill != null && skill.type == SkillType.Active && skill.slot == slot)
                {
                    return skill;
                }
            }

            return null;
        }

        private SpriteRenderer CreateShieldVisual()
        {
            var go = new GameObject("ShieldVisual");
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = RingEffect.RingSprite;
            spriteRenderer.color = shieldColor;
            spriteRenderer.sortingOrder = 15;
            spriteRenderer.enabled = false;
            return spriteRenderer;
        }
    }
}
