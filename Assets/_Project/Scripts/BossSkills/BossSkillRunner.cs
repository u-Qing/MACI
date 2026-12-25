using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 決定 Boss 什麼時候用專屬普攻與技能（FR-13，claude/Boss技能設計.md §3），由 BossController 在 Active 狀態推進。
    /// - 開戰 4 秒後第一個技能，之後小 A → 小 B → 大循環，兩個技能之間隔 4 秒而且至少出一次普攻。
    /// - HP 降到一半時立刻用大技能；第五關 HP 低於 25% 時用一次前四隻的大技能。
    /// - 硬直（部位破壞或破解技能）會中斷進行中的技能，留在場上的東西一起收掉。
    /// 守關者不使用。
    /// </summary>
    [RequireComponent(typeof(BossController))]
    public sealed class BossSkillRunner : MonoBehaviour
    {
        private const float NearRange = 3.5f;
        private const float NearDelay = 0.6f;
        private const float NearCooldown = 5f;
        private const int HintTimes = 2;

        private static readonly Dictionary<string, int> HintsShown = new Dictionary<string, int>();

        private readonly HashSet<string> _used = new HashSet<string>();
        private readonly List<SkillScope> _lingering = new List<SkillScope>();
        private BossSkillSet _set;
        private SkillScope _scope;
        private bool _currentIsSkill;
        private SkillKind _currentKind;
        private SkillKind _last = SkillKind.Big;
        private float _gapLeft = BossSkillRules.FirstDelay;
        private bool _needsBasic;
        private float _bigEndedAt = -100f;
        private bool _halfDone;
        private bool _halfPending;
        private bool _reviewDone;
        private bool _reviewPending;
        private bool _reviewing;
        private bool _lastWasFar;
        private float _nearTime;
        private float _nearCooldownLeft;
        private float _staggerRequest;

        public BossController Boss { get; private set; }

        /// <summary>正在施放的招式（普攻或技能）；沒有時為 null。</summary>
        public BossSkill Current { get; private set; }

        public bool IsRunning
        {
            get { return Current != null; }
        }

        /// <summary>剛結束的是技能（不是普攻）。</summary>
        public bool LastWasSkill { get; private set; }

        /// <summary>招式期間 Boss 要移動的速度；大多數招式站著不動。</summary>
        public Vector2 Velocity { get; set; }

        /// <summary>第 3、4 關不再使用螺旋彈幕，由技能補上。</summary>
        public bool KeepsSpiral
        {
            get { return _set.KeepsSpiral; }
        }

        /// <summary>符合條件時加到 Boss 身上；守關者、自動測試與沒有技能表的 Boss 回傳 null。</summary>
        public static BossSkillRunner Attach(BossController boss)
        {
            if (boss == null || boss.IsGuardian || !CombatExtras.BossSkillsActive || boss.Data == null)
            {
                return null;
            }

            BossSkillSet set = BossSkillSet.For(boss.Data.id);
            if (set == null)
            {
                return null;
            }

            var runner = boss.gameObject.AddComponent<BossSkillRunner>();
            runner.Boss = boss;
            runner._set = set;
            boss.OnHpChanged += runner.HandleHp;
            boss.OnDied += runner.Cancel;
            return runner;
        }

        /// <summary>場地範圍：Boss 所在的區域；不在關卡中時用 Boss 周圍 24×14。</summary>
        public Rect Arena
        {
            get
            {
                Sector sector = LevelManager.Instance != null ? LevelManager.Instance.CurrentSector : null;
                var area = sector != null ? sector.GetComponent<Collider2D>() : null;
                if (area == null)
                {
                    return new Rect((Vector2)transform.position - new Vector2(12f, 7f), new Vector2(24f, 14f));
                }

                Bounds bounds = area.bounds;
                return new Rect(bounds.min, bounds.size);
            }
        }

        // ---------------- 由 BossController 呼叫 ----------------

        /// <summary>推進一幀；正在施放（或剛開始施放）時回傳 true，BossController 就不移動也不出原本的招式。</summary>
        /// <param name="busy">原本的招式正在進行，要等它結束。</param>
        public bool Tick(float deltaTime, PlayerController target, bool busy)
        {
            Velocity = Vector2.zero;
            if (IsRunning)
            {
                if (_scope.Step(deltaTime))
                {
                    Finish();
                    return false;
                }

                return true;
            }

            float distance = Vector2.Distance(transform.position, target.transform.position);
            _nearTime = distance <= NearRange ? _nearTime + deltaTime : 0f;
            _nearCooldownLeft -= deltaTime;
            _gapLeft -= deltaTime;
            if (busy)
            {
                return false;
            }

            if (_halfPending)
            {
                _halfPending = false;
                return BeginSkill(BossSkillRules.AtHalf(Time.time - _bigEndedAt));
            }

            if (_reviewPending)
            {
                _reviewPending = false;
                return BeginReview();
            }

            if (_gapLeft <= 0f && !_needsBasic)
            {
                return BeginSkill(BossSkillRules.Next(_last));
            }

            return false;
        }

        /// <summary>輪到普攻時先問這裡；要用專屬普攻就開始並回傳 true。</summary>
        /// <param name="sharedLeft">原本的招式還有幾種可用。</param>
        public bool TryBasic(int sharedLeft)
        {
            if (_nearTime >= NearDelay && _nearCooldownLeft <= 0f)
            {
                _nearCooldownLeft = NearCooldown;
                return BeginBasic(_set.Near());
            }

            if (BossSkillRules.UseFar(sharedLeft, _lastWasFar, _used.Contains("far"), UnityEngine.Random.value))
            {
                _lastWasFar = true;
                _used.Add("far");
                return BeginBasic(_set.Far());
            }

            return false;
        }

        /// <summary>這場還沒出過的招式加分，讓玩家每種都看得到。</summary>
        public float FreshBonus(string attackId)
        {
            return _used.Contains(attackId) ? 0f : 0.5f;
        }

        /// <summary>原本的招式出了一次。</summary>
        public void NoteShared(string attackId)
        {
            _used.Add(attackId);
            _lastWasFar = false;
            _needsBasic = false;
        }

        /// <summary>中斷：硬直、Boss 或玩家死亡、換場景。留在場上的東西一起收掉。</summary>
        public void Cancel()
        {
            if (IsRunning || _lingering.Count > 0)
            {
                SkillMedia.StopCues();
            }

            if (IsRunning)
            {
                Finish();
            }

            foreach (SkillScope scope in _lingering)
            {
                scope.Close();
            }

            _lingering.Clear();
            Velocity = Vector2.zero;
        }

        // ---------------- 由技能呼叫 ----------------

        /// <summary>招式結束後還要留在場上一陣子的部分（鎖定倒數、被刪除的地板）。</summary>
        public SkillScope Linger()
        {
            var scope = new SkillScope();
            _lingering.Add(scope);
            return scope;
        }

        /// <summary>破解獎勵：Boss 硬直。到下一次 Update 才執行，技能自己的程式不會執行到一半被收掉。</summary>
        public void RequestStagger(float seconds)
        {
            _staggerRequest = Mathf.Max(_staggerRequest, seconds);
        }

        /// <summary>Boss 往 to 移動時，在牆與掩體前停下的位置。</summary>
        public Vector2 ClampBoss(Vector2 to)
        {
            Vector2 from = transform.position;
            Vector2 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 0.01f)
            {
                return from;
            }

            RaycastHit2D hit = Physics2D.CircleCast(from, 1.4f, delta / distance, distance, 1 << GameLayers.Environment);
            return hit.collider == null ? to : from + delta / distance * Mathf.Max(0f, hit.distance - 0.1f);
        }

        /// <summary>Boss 的兩個分身；不是拜占庭崩解體時（總複習）臨時建立。</summary>
        public List<Decoy> TwoDecoys(SkillScope scope, float lifetime)
        {
            var result = new List<Decoy>();
            var caster = GetComponent<DecoyCaster>();
            if (caster != null)
            {
                caster.Refill(lifetime);
                result.AddRange(caster.Decoys);
                return result;
            }

            var visual = GetComponent<CharacterVisual>();
            for (int i = 0; visual != null && i < 2; i++)
            {
                Decoy decoy = scope.Keep(Decoy.Create(visual, 1.3f));
                decoy.Appear(90f + 180f * i, 5f, 60, lifetime);
                result.Add(decoy);
            }

            return result;
        }

        // ---------------- 內部 ----------------

        private bool BeginSkill(SkillKind kind)
        {
            BossSkill skill = kind == SkillKind.SmallA ? _set.SmallA() : kind == SkillKind.SmallB ? _set.SmallB() : _set.Big();
            int part = kind == SkillKind.SmallA ? 0 : kind == SkillKind.SmallB ? 1 : -1;
            skill.Weakened = part >= 0 && PartBroken(part);
            _last = kind;
            _currentKind = kind;
            Announce(skill, kind == SkillKind.Big);
            return Begin(skill, true);
        }

        private bool BeginReview()
        {
            BossSkill skill = BossSkillSet.Review(UnityEngine.Random.Range(0, 4));
            skill.DamageScale = BossSkillRules.ReviewDamage;
            skill.ForceFirstPhase = true;
            _currentKind = SkillKind.Big;
            _reviewing = true;
            Announce(skill, true);
            return Begin(skill, true);
        }

        private bool BeginBasic(BossSkill skill)
        {
            _needsBasic = false;
            return Begin(skill, false);
        }

#if UNITY_EDITOR || CYBER_AUTOTEST
        /// <summary>立刻放指定的招式（量測工具用）。</summary>
        internal void Force(BossSkill skill, bool big)
        {
            Cancel();
            _currentKind = big ? SkillKind.Big : SkillKind.SmallA;
            Announce(skill, big);
            Begin(skill, true);
        }
#endif

        private bool Begin(BossSkill skill, bool isSkill)
        {
            Current = skill;
            _currentIsSkill = isSkill;
            _scope = new SkillScope();
            skill.Begin(this, _scope);
            Debug.Log("[Boss] " + (isSkill ? "技能「" + skill.Name + "」" : "專屬普攻 " + skill.Id));
            return true;
        }

        private void Finish()
        {
            SkillScope scope = _scope;
            LastWasSkill = _currentIsSkill;
            Current = null;
            _scope = null;
            Velocity = Vector2.zero;
            if (scope != null)
            {
                scope.Close();
            }

            if (!_currentIsSkill)
            {
                return;
            }

            _gapLeft = BossSkillRules.Gap;
            _needsBasic = true;
            if (_currentKind == SkillKind.Big && !_reviewing)
            {
                _bigEndedAt = Time.time;
            }

            _reviewing = false;
        }

        /// <summary>左部位（第 0 個）對應小 A，右部位對應小 B。</summary>
        private bool PartBroken(int side)
        {
            BodyPart chosen = null;
            foreach (BodyPart part in Boss.Parts)
            {
                float x = part.transform.localPosition.x;
                if (side == 0 ? x < 0f : x >= 0f)
                {
                    chosen = part;
                }
            }

            return chosen != null && chosen.IsBroken;
        }

        private static void Announce(BossSkill skill, bool big)
        {
            int shown;
            HintsShown.TryGetValue(skill.Id, out shown);
            bool hint = shown < HintTimes;
            HintsShown[skill.Id] = shown + 1;
            if (big)
            {
                if (!SkillTitle.Show(skill.Id, skill.Name))
                {
                    NoticeUI.Show(hint ? skill.Name + "　" + skill.Hint : skill.Name, 2.2f);
                }
                else if (hint)
                {
                    NoticeUI.Show(skill.Hint, 2.2f);
                }

                SkillMedia.Play("big_skill", Sfx.Warning);
            }
            else if (hint)
            {
                NoticeUI.Show(skill.Hint, 1.8f);
            }
        }

        private void HandleHp(int hp, int maxHp)
        {
            if (hp <= 0 || maxHp <= 0)
            {
                return;
            }

            float ratio = (float)hp / maxHp;
            if (!_halfDone && ratio < BossSkillRules.HalfHp)
            {
                _halfDone = true;
                _halfPending = true;
            }

            if (_set.Reviews && !_reviewDone && ratio < BossSkillRules.ReviewHp)
            {
                _reviewDone = true;
                _reviewPending = true;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            PlayerController player = PlayerController.Instance;
            bool ended = LevelManager.Instance != null && LevelManager.Instance.Ended;
            if (ended || player == null || !player.IsAlive || !Boss.IsAlive)
            {
                Cancel();
                return;
            }

            if (_staggerRequest > 0f)
            {
                float seconds = _staggerRequest;
                _staggerRequest = 0f;
                Boss.StaggerFor(seconds);
                SkillMedia.Play("break_ok", Sfx.PartBreak);
            }

            for (int i = _lingering.Count - 1; i >= 0; i--)
            {
                if (i < _lingering.Count && _lingering[i].Step(dt))
                {
                    SkillScope scope = _lingering[i];
                    _lingering.RemoveAt(i);
                    scope.Close();
                }
            }
        }

        private void OnDestroy()
        {
            Cancel();
            if (Boss != null)
            {
                Boss.OnHpChanged -= HandleHp;
                Boss.OnDied -= Cancel;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            HintsShown.Clear();
        }
    }
}
