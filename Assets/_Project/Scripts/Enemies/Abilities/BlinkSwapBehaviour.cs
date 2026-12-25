using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 位址轉換：每 abilityCooldown 秒和場上另一隻遠程怪互換位置；沒有隊友時和自己的分身互換。換位前 abilityWindup 秒有預兆。
    /// </summary>
    public class BlinkSwapBehaviour : EnemyBehaviour, IChargeCue
    {
        private static readonly Color RingColor = new Color(0.25f, 1f, 0.7f, 0.9f);

        private DecoyCaster _decoys;
        private float _timer;
        private EnemyBase _partner;
        private Decoy _swap;
        private bool _picked;
        private BeamLine _link; // 換位前連到對象

        public bool IsCharging
        {
            get { return _timer < Data.abilityWindup; }
        }

        protected override void OnBind()
        {
            _decoys = GetComponent<DecoyCaster>();
            _timer = Data.abilityCooldown;
        }

        public override void TickBehaviour(float deltaTime)
        {
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                ShowLink();
                return;
            }

            _timer = Data.abilityCooldown;
            _picked = false;
            if (_link != null)
            {
                _link.Hide();
            }

            Vector2 mine = Owner.Position;
            EnemyBase partner = _partner != null && _partner.IsActive ? _partner : FindPartner();
            if (partner != null)
            {
                Vector2 theirs = partner.Position;
                EnemyTools.Teleport(partner, mine);
                EnemyTools.Teleport(Owner, theirs);
                Flash(mine, theirs);
                return;
            }

            Decoy decoy = _swap != null && _swap.IsAlive ? _swap : _decoys != null ? _decoys.AnyActive() : null;
            if (decoy != null)
            {
                Vector2 theirs = decoy.transform.position;
                decoy.SwapTo(mine);
                EnemyTools.Teleport(Owner, theirs);
                Flash(mine, theirs);
            }
        }

        private static void Flash(Vector2 a, Vector2 b)
        {
            if (SkillFx.Play("nat_blink", a, 0.36f) == null || SkillFx.Play("nat_blink", b, 0.36f) == null)
            {
                RingBurst.Play(a, 1.1f, RingColor);
                RingBurst.Play(b, 1.1f, RingColor);
            }

            AudioManager.PlaySfx(Sfx.Blink);
        }

        /// <summary>預兆期間先決定對象，並連一條線過去。</summary>
        private void ShowLink()
        {
            if (!IsCharging)
            {
                return;
            }

            if (!_picked)
            {
                _picked = true;
                _partner = FindPartner();
                _swap = _partner == null && _decoys != null ? _decoys.AnyActive() : null;
            }

            bool toEnemy = _partner != null && _partner.IsAlive;
            if (!toEnemy && (_swap == null || !_swap.IsAlive))
            {
                if (_link != null)
                {
                    _link.Hide();
                }

                return;
            }

            if (_link == null)
            {
                _link = BeamLine.Create(name + "_Link", 6);
            }

            bool drawn = _link.Wear("nat_link");
            _link.Show(Owner.Position, toEnemy ? _partner.Position : (Vector2)_swap.transform.position, 0.06f, drawn ? Color.white : RingColor);
        }

        private void OnDestroy()
        {
            if (_link != null)
            {
                Destroy(_link.gameObject);
            }
        }

        private EnemyBase FindPartner()
        {
            EnemyBase pick = null;
            int seen = 0;
            foreach (EnemyBase enemy in EnemyTools.SectorEnemies)
            {
                if (enemy == null || enemy == Owner || !enemy.IsActive || enemy.GetComponent<RangedShootBehaviour>() == null)
                {
                    continue;
                }

                seen++;
                if (UnityEngine.Random.Range(0, seen) == 0)
                {
                    pick = enemy;
                }
            }

            return pick;
        }
    }
}
