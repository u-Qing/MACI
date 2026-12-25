using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 逾時升級（Root 幽靈）：存活超過 escalateSeconds 秒就提權，體型變大、變紅，並啟用原本停用的 BeamBehaviour。
    /// 在那之前打倒就不會遇到雷射。
    /// </summary>
    public class EscalateBehaviour : EnemyBehaviour, IChargeCue
    {
        [SerializeField, Min(1f)] private float escalateSeconds = 12f;
        [SerializeField, Min(1f)] private float scale = 1.2f;
        [SerializeField] private Color tint = new Color(1f, 0.55f, 0.5f, 1f);

        private float _left;
        private int _lit;
        private SkillFx _dial; // 腳邊的倒數圈，每秒亮一格

        public bool Escalated { get; private set; }

        public bool IsCharging
        {
            get { return !Escalated && _left < 1.5f; }
        }

        protected override void OnBind()
        {
            _left = escalateSeconds;
        }

        public override void TickBehaviour(float deltaTime)
        {
            if (Escalated)
            {
                return;
            }

            _left -= deltaTime;
            ShowDial();
            if (_left > 0f)
            {
                return;
            }

            Escalated = true;
            Owner.transform.localScale *= scale;
            var visual = GetComponent<CharacterVisual>();
            if (visual != null)
            {
                visual.Tint = tint;
            }

            var beam = GetComponent<BeamBehaviour>();
            if (beam != null)
            {
                beam.enabled = true;
            }

            if (_dial != null)
            {
                Destroy(_dial.gameObject);
            }

            Vector2 foot = Owner.Position + Vector2.down * EnemyFx.RadiusOf(Owner);
            SkillFx.Hold("rootghost_aura", foot, 1f, -4, transform).Fps = 9f;
            if (SkillFx.Play("rootghost_escalate", Owner.Position, 0.6f) == null)
            {
                RingBurst.Play(Owner.Position, 2.5f, tint);
            }

            AudioManager.PlaySfx(Sfx.Escalate);
            NoticeUI.Show(Data.displayName + " 取得 Root 權限！", 1.6f);
        }

        private void ShowDial()
        {
            const int Cells = 12;
            if (_dial == null)
            {
                _dial = SkillFx.Hold("rootghost_dial", Owner.Position, 1f, -5, transform);
            }

            int passed = Mathf.Min(Cells, Mathf.FloorToInt((1f - _left / escalateSeconds) * Cells));
            while (_lit < passed)
            {
                SkillFx cell = SkillFx.Hold("rootghost_dial_tick", Owner.Position, 1f, -5, _dial.transform);
                cell.Turn(-30f * _lit);
                if (_lit >= Cells - 3)
                {
                    cell.Paint(new Color(1f, 0.54f, 0.42f, 1f), 1f);
                }

                _lit++;
            }
        }
    }
}
