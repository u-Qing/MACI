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
                return;
            }

            _timer = Data.abilityCooldown;
            Vector2 mine = Owner.Position;
            EnemyBase partner = FindPartner();
            if (partner != null)
            {
                Vector2 theirs = partner.Position;
                EnemyTools.Teleport(partner, mine);
                EnemyTools.Teleport(Owner, theirs);
                Flash(mine, theirs);
                return;
            }

            Decoy decoy = _decoys != null ? _decoys.AnyActive() : null;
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
            RingBurst.Play(a, 1.1f, RingColor);
            RingBurst.Play(b, 1.1f, RingColor);
            AudioManager.PlaySfx(Sfx.Blink);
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
