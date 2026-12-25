using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 怪物身上的暫時加成（FR-13.3、13.4）：移速、額外護盾、金色票證。需要時才加到怪物身上。
    /// EnemyBase 在受傷與設定移動速度時各問一次；沒有這個元件的怪物數值完全不變。
    /// </summary>
    [RequireComponent(typeof(EnemyBase))]
    public sealed class EnemyModifiers : MonoBehaviour
    {
        public const float TicketDamage = 0.5f;
        public const float TicketSpeed = 1.2f;
        private const float WalkMargin = 1.15f;

        private static readonly Dictionary<EnemyBase, EnemyModifiers> All = new Dictionary<EnemyBase, EnemyModifiers>();

        private EnemyBase _enemy;
        private EnemyBase _issuer;
        private float _ticketLeft;
        private SpriteRenderer _ticketMark;

        /// <summary>詞綴的移速倍率。</summary>
        public float Speed { get; set; } = 1f;

        /// <summary>額外護盾剩下多少；打完不恢復。</summary>
        public int Shield { get; set; }

        /// <summary>持有有效的金色票證；發票的怪物倒下就失效。</summary>
        public bool HasTicket
        {
            get { return _ticketLeft > 0f && _issuer != null && _issuer.IsAlive; }
        }

        public static EnemyModifiers For(EnemyBase enemy)
        {
            EnemyModifiers modifiers;
            return All.TryGetValue(enemy, out modifiers) && modifiers != null ? modifiers : enemy.gameObject.AddComponent<EnemyModifiers>();
        }

        /// <summary>受到的傷害先經過這裡，回傳真正要扣 HP 的量。</summary>
        public static int FilterDamage(EnemyBase enemy, int amount)
        {
            EnemyModifiers modifiers;
            if (amount <= 0 || All.Count == 0 || !All.TryGetValue(enemy, out modifiers) || modifiers == null)
            {
                return amount;
            }

            return modifiers.Filter(amount);
        }

        /// <summary>走路速度的加成；衝刺與撲擊（比走路快）不變。</summary>
        public static Vector2 ScaleWalk(EnemyBase enemy, Vector2 velocity, float walkSpeed)
        {
            EnemyModifiers modifiers;
            if (All.Count == 0 || !All.TryGetValue(enemy, out modifiers) || modifiers == null ||
                velocity.magnitude > walkSpeed * WalkMargin)
            {
                return velocity;
            }

            return velocity * (modifiers.Speed * (modifiers.HasTicket ? TicketSpeed : 1f));
        }

        /// <summary>移除護盾與票證（強制死亡、關卡結束）。</summary>
        public static void Clear(EnemyBase enemy)
        {
            EnemyModifiers modifiers;
            if (All.TryGetValue(enemy, out modifiers) && modifiers != null)
            {
                modifiers.Shield = 0;
                modifiers._ticketLeft = 0f;
            }
        }

        /// <summary>票證減傷：四捨五入，至少 1。</summary>
        public static int Reduce(int amount, bool ticket)
        {
            return ticket && amount > 0 ? Mathf.Max(1, Mathf.RoundToInt(amount * TicketDamage)) : amount;
        }

        public void Grant(EnemyBase issuer, float seconds)
        {
            _issuer = issuer;
            _ticketLeft = seconds;
            if (_ticketMark == null)
            {
                var go = new GameObject("TicketMark");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                _ticketMark = go.AddComponent<SpriteRenderer>();
                Sprite picture = SkillMedia.Picture("ticket_mark");
                _ticketMark.sprite = picture != null ? picture : ShapeSprites.Box;
                _ticketMark.color = picture != null ? Color.white : new Color(1f, 0.82f, 0.29f, 1f);
                _ticketMark.sortingOrder = 30;
                go.transform.localScale = picture != null
                    ? Vector3.one * (0.7f / Mathf.Max(0.01f, picture.bounds.size.x))
                    : new Vector3(0.42f, 0.24f, 1f);
            }

            _ticketMark.enabled = true;
        }

        private int Filter(int amount)
        {
            int left = Reduce(amount, HasTicket);
            if (Shield <= 0)
            {
                return left;
            }

            int blocked = Mathf.Min(Shield, left);
            Shield -= blocked;
            if (Shield <= 0)
            {
                if (SkillFx.Play("affix_shield_break", transform.position, 0.4f) == null)
                {
                    RingBurst.Play(transform.position, 1.3f, EliteAffix.ColorOf(AffixKind.Shield));
                }

                SkillMedia.Play("affix_shield_break", Sfx.PartBreak);
            }

            return left - blocked;
        }

        private void Awake()
        {
            _enemy = GetComponent<EnemyBase>();
            All[_enemy] = this;
        }

        private void Update()
        {
            if (_ticketLeft <= 0f)
            {
                return;
            }

            _ticketLeft -= Time.deltaTime;
            if (!HasTicket && _ticketMark != null)
            {
                _ticketLeft = 0f;
                _ticketMark.enabled = false;
                SkillFx.Play("forger_shatter", _ticketMark.transform.position, 0.44f);
            }
        }

        private void OnDestroy()
        {
            All.Remove(_enemy);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
        }
    }
}
