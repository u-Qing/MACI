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
                    Mark().Show(Owner.Position, radius, hint);
                }

                if (!near && (fuseSeconds <= 0f || _fuseLeft > Data.abilityWindup))
                {
                    return;
                }

                _lit = true;
                _windupLeft = Data.abilityWindup;
                AudioManager.PlaySfx(Sfx.Fuse);
            }

            Owner.SetDesiredVelocity(Vector2.zero);
            _windupLeft -= deltaTime;
            Color warn = color;
            warn.a = Mathf.Repeat(_windupLeft * 8f, 1f) > 0.5f ? 0.95f : 0.35f;
            Mark().Show(Owner.Position, radius, warn);
            if (_windupLeft <= 0f)
            {
                Explode();
            }
        }

        private void Explode()
        {
            Vector2 center = Owner.Position;
            RingBurst.Play(center, radius, color);
            AudioManager.PlaySfx(Sfx.Explode);
            EnemyTools.HitPlayer(center, radius + 0.2f, Data.abilityDamage);
            Owner.Kill();
        }

        private CircleMark Mark()
        {
            if (_mark == null)
            {
                _mark = CircleMark.Create(name + "_Blast", 1);
            }

            return _mark;
        }

        private void OnDestroy()
        {
            if (_mark != null)
            {
                Destroy(_mark.gameObject);
            }
        }
    }
}
