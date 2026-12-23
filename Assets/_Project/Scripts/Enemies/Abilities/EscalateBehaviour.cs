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

            RingBurst.Play(Owner.Position, 2.5f, tint);
            AudioManager.PlaySfx(Sfx.Overload);
            NoticeUI.Show(Data.displayName + " 取得 Root 權限！", 1.6f);
        }
    }
}
