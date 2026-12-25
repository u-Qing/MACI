using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>一段依 deltaTime 推進的動作，和它放到場上的東西。中斷或結束時全部收掉。不用 Unity 協程，暫停與中斷才不會漏掉。</summary>
    public sealed class SkillScope
    {
        private const int MaxSteps = 64; // 同一幀內最多進出幾層，避免寫錯時卡死

        private readonly Stack<IEnumerator> _steps = new Stack<IEnumerator>();
        private readonly List<Component> _props = new List<Component>();
        private readonly List<Action> _closing = new List<Action>();
        private bool _closed;

        /// <summary>這一幀經過的時間。</summary>
        public float Dt { get; private set; }

        public void Start(IEnumerator body)
        {
            _steps.Push(body);
        }

        /// <summary>場上的東西交給這段動作保管，結束時一起銷毀。</summary>
        public T Keep<T>(T prop) where T : Component
        {
            _props.Add(prop);
            return prop;
        }

        public void OnClose(Action action)
        {
            _closing.Add(action);
        }

        /// <summary>推進一幀；全部做完時回傳 true。</summary>
        public bool Step(float deltaTime)
        {
            Dt = deltaTime;
            for (int i = 0; i < MaxSteps && _steps.Count > 0 && !_closed; i++)
            {
                IEnumerator top = _steps.Peek();
                if (!top.MoveNext())
                {
                    _steps.Pop();
                    continue;
                }

                var inner = top.Current as IEnumerator;
                if (inner == null)
                {
                    return false;
                }

                _steps.Push(inner);
            }

            return _steps.Count == 0 || _closed;
        }

        public void Close()
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            foreach (Action action in _closing)
            {
                action();
            }

            foreach (Component prop in _props)
            {
                if (prop != null)
                {
                    UnityEngine.Object.Destroy(prop.gameObject);
                }
            }

            _props.Clear();
            _steps.Clear();
        }
    }

    /// <summary>
    /// Boss 的一招（FR-13.1、13.2）。每次施放都是新的物件，不用自己重設狀態。
    /// 內容寫在 Run：yield return null 等一幀，yield return Wait(秒) 等一段時間。
    /// </summary>
    public abstract class BossSkill
    {
        protected BossSkillRunner Runner { get; private set; }

        protected SkillScope Scope { get; private set; }

        public abstract string Id { get; }

        public virtual string Name
        {
            get { return string.Empty; }
        }

        /// <summary>前兩次遇到時顯示的提示。</summary>
        public virtual string Hint
        {
            get { return string.Empty; }
        }

        /// <summary>傷害倍率；總複習時為 0.7。</summary>
        public float DamageScale { get; set; } = 1f;

        /// <summary>一律當成第一階段（總複習）。</summary>
        public bool ForceFirstPhase { get; set; }

        /// <summary>對應的部位壞了，這一招變弱。</summary>
        public bool Weakened { get; set; }

        protected bool SecondPhase
        {
            get { return !ForceFirstPhase && Runner.Boss.PhaseIndex > 0; }
        }

        protected float Dt
        {
            get { return Scope.Dt; }
        }

        protected static PlayerController Player
        {
            get { return PlayerController.Instance; }
        }

        protected static Vector2 PlayerPosition
        {
            get { return PlayerController.Instance != null ? (Vector2)PlayerController.Instance.transform.position : Vector2.zero; }
        }

        protected Vector2 BossPosition
        {
            get { return Runner.transform.position; }
        }

        protected Vector2 ToPlayer
        {
            get { return VectorUtil.SafeNormalize(PlayerPosition - BossPosition, Vector2.down); }
        }

        internal void Begin(BossSkillRunner runner, SkillScope scope)
        {
            Runner = runner;
            Scope = scope;
            scope.Start(Run());
        }

        protected abstract IEnumerator Run();

        // ---------------- 共用動作 ----------------

        protected IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                yield return null;
            }
        }

        /// <summary>預告 seconds 秒。</summary>
        protected IEnumerator Warn(float seconds, params FloorMark[] marks)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                foreach (FloorMark mark in marks)
                {
                    mark.Warn(t / seconds);
                }

                yield return null;
            }
        }

        /// <summary>地面預告加上警示聲，結尾對齊生效。</summary>
        protected IEnumerator WarnGround(float seconds, params FloorMark[] marks)
        {
            SkillMedia.Cue("ground_warn", Sfx.BossCharge, seconds);
            return Warn(seconds, marks);
        }

        /// <summary>子彈類的蓄力。</summary>
        protected IEnumerator Charge(float seconds)
        {
            SkillMedia.Cue("charge", Sfx.BossCharge, seconds);
            return Wait(seconds);
        }

        /// <summary>範圍生效：在裡面的玩家受傷一次，然後收掉預告。回傳是否真的扣血。</summary>
        protected bool Strike(FloorMark mark, int damage, DamageWay way = DamageWay.Blast)
        {
            Vector2 point = PlayerPosition;
            bool inside = mark.Contains(point);
            mark.Dangerous = false;
            FadeMark.Play(mark);
            return inside && Hurt(damage, way);
        }

        protected bool Hurt(int damage, DamageWay way)
        {
            PlayerController player = Player;
            if (damage <= 0 || player == null || !player.IsAlive)
            {
                return false;
            }

            return CombatSystem.ApplyDamage(player, Scaled(damage), DamageSource.From(Runner, way)) > 0;
        }

        protected int Scaled(int damage)
        {
            return Mathf.Max(1, Mathf.RoundToInt(damage * DamageScale));
        }

        protected Projectile Fire(Vector2 from, Vector2 direction, float speed, int damage, float lifetime = 5f)
        {
            return PoolRegistry.FireProjectile(Runner.Boss.BulletPrefab, from, direction, speed * ThreatLevel.BulletSpeed,
                Scaled(damage), lifetime, Runner.transform);
        }

        /// <summary>從 from 往四周平均射出 count 發。</summary>
        protected void Burst(Vector2 from, int count, float speed, int damage, float offset = 0f, string look = null)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = VectorUtil.Rotate(Vector2.right, offset + 360f * i / count);
                BulletMotion.Skin(Fire(from + direction * 0.3f, direction, speed, damage), look);
            }
        }

        protected static float RandomSign()
        {
            return UnityEngine.Random.value < 0.5f ? -1f : 1f;
        }
    }

    /// <summary>範圍生效後亮一下再淡出，脫離技能獨立播放；技能被中斷時由技能直接收掉。</summary>
    public sealed class FadeMark : MonoBehaviour
    {
        private const float Seconds = 0.22f;
        private FloorMark _mark;
        private float _left;

        public static void Play(FloorMark mark)
        {
            var fade = mark.gameObject.AddComponent<FadeMark>();
            fade._mark = mark;
            fade._left = Seconds;
            mark.Strip();
            mark.Paint(Color.white, 0.85f);
        }

        private void Update()
        {
            _left -= Time.deltaTime;
            float t = Mathf.Clamp01(_left / Seconds);
            _mark.Paint(Color.Lerp(FloorMark.Danger, Color.white, t), 0.85f * t);
            if (_left <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
