using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 自爆：爆炸前用圓圈標出範圍。爆炸後自己也會死亡，仍算擊敗。
    /// - triggerDistance &gt; 0：靠近玩家就點燃（野蠻指標錯誤）。
    /// - fuseSeconds &gt; 0：出現後倒數，時間到就引爆；在那之前打掉就沒事（邏輯炸彈引爆者）。
    /// </summary>
    public class ExplodeBehaviour : EnemyBehaviour, IChargeCue
    {
        [SerializeField, Min(0f)] private float triggerDistance;
        [SerializeField, Min(0f)] private float fuseSeconds;
        [SerializeField, Min(0.5f)] private float radius = 1.9f;
        [SerializeField] private Color color = new Color(1f, 0.35f, 0.3f, 1f);

        private CircleMark _mark;
        private float _fuseLeft;
        private float _windupLeft;
        private bool _lit;
        private int _cue;
        private int _seconds;
        private SkillFx _zone; // 邏輯炸彈的範圍與每秒亮一格；野蠻指標錯誤的警示圖

        public bool IsCharging
        {
            get { return _lit; }
        }

        /// <summary>倒數剩餘秒數（沒有倒數時為 0）。</summary>
        public float FuseLeft
        {
            get { return Mathf.Max(0f, _fuseLeft); }
        }

        protected override void OnBind()
        {
            _fuseLeft = fuseSeconds;
            _seconds = 0;
        }

        public override void TickBehaviour(float deltaTime)
        {
            if (!_lit)
            {
                Vector2 toTarget;
                bool near = triggerDistance > 0f && TryGetToTarget(out toTarget) && toTarget.magnitude <= triggerDistance;
                if (fuseSeconds > 0f)
                {
                    _fuseLeft -= deltaTime;
                    Color hint = color;
                    hint.a = 0.15f + 0.25f * (1f - Mathf.Clamp01(_fuseLeft / fuseSeconds));
                    Countdown();
                    if (!_zone.Ready)
                    {
                        Mark().Show(Owner.Position, radius, hint);
                    }
                }

                if (!near && (fuseSeconds <= 0f || _fuseLeft > Data.abilityWindup))
                {
                    return;
                }

                _lit = true;
                _windupLeft = Data.abilityWindup;
                _cue = AudioManager.PlayEnding(Sfx.Fuse, _windupLeft);
                if (fuseSeconds <= 0f)
                {
                    _zone = SkillFx.Hold("null_fuse", Owner.Position, 1f, 3, transform);
                }
            }

            Owner.SetDesiredVelocity(Vector2.zero);
            _windupLeft -= deltaTime;
            Color warn = color;
            warn.a = Mathf.Repeat(_windupLeft * 8f, 1f) > 0.5f ? 0.95f : 0.35f;
            Mark().Show(Owner.Position, radius, warn);
            if (_zone != null && fuseSeconds <= 0f)
            {
                _zone.Paint(Color.white, warn.a);
            }
            if (_windupLeft <= 0f)
            {
                Explode();
            }
        }

        private void Explode()
        {
            Vector2 center = Owner.Position;
            if (SkillFx.Play(fuseSeconds > 0f ? "bomb_explode" : "null_explode", center, fuseSeconds > 0f ? 0.6f : 0.4f) == null)
            {
                RingBurst.Play(center, radius, color);
            }

            AudioManager.PlaySfx(Sfx.Explode);
            EnemyTools.HitPlayer(center, radius + 0.2f, Data.abilityDamage, DamageSource.From(Owner, DamageWay.Blast));
            Owner.Kill();
        }

        private CircleMark Mark()
        {
            if (_mark == null)
            {
                _mark = CircleMark.Create(name + "_Blast", 1);
                _mark.Wear("tele_circle", 1f);
            }

            return _mark;
        }

        /// <summary>邏輯炸彈：每過 1 秒響一下、多亮一格（共 9 格）。</summary>
        private void Countdown()
        {
            if (_zone == null)
            {
                _zone = SkillFx.Hold("bomb_zone", Owner.Position, radius / 5.5f, 1, transform);
            }

            int passed = Mathf.FloorToInt(fuseSeconds - _fuseLeft);
            while (_seconds < passed)
            {
                SkillFx cell = SkillFx.Hold("bomb_zone_tick", Owner.Position, radius / 5.5f, 1, transform);
                cell.Turn(-40f * _seconds);
                _seconds++;
                AudioManager.PlaySfx(Sfx.BombTick);
            }
        }

        private void OnDestroy()
        {
            AudioManager.StopCue(_cue);
            if (_mark != null)
            {
                Destroy(_mark.gameObject);
            }
        }
    }
}
