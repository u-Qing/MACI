using UnityEngine;

namespace CyberInvasion
{
    /// <summary>自我複製（蠕蟲）：每 abilityCooldown 秒複製一隻小蠕蟲，最多 maxCopies 隻；小蠕蟲不會再複製。複製出來的也要清光。</summary>
    public class SplitBehaviour : EnemyBehaviour, IChargeCue
    {
        private const int SectorLimit = 16; // 同一區的怪物上限，避免拖慢幀率

        [SerializeField] private EnemyBase copyPrefab;
        [SerializeField, Min(1)] private int maxCopies = 2;

        private float _timer;
        private int _made;
        private bool _warned;

        public bool IsCharging
        {
            get { return _made < maxCopies && _timer < Data.abilityWindup; }
        }

        protected override void OnBind()
        {
            _timer = Data.abilityCooldown;
        }

        public override void TickBehaviour(float deltaTime)
        {
            if (_made >= maxCopies || copyPrefab == null)
            {
                return;
            }

            _timer -= deltaTime;
            if (!_warned && _timer < 0.35f && EnemyTools.SectorEnemies.Count < SectorLimit)
            {
                _warned = true;
                SkillFx.PlayRange("worm_split", 0, 2, Owner.Position, 0.35f, Owner.transform);
            }

            if (_timer > 0f)
            {
                return;
            }

            _warned = false;

            _timer = Data.abilityCooldown;
            if (EnemyTools.SectorEnemies.Count >= SectorLimit)
            {
                return;
            }

            _made++;
            Vector2 side = VectorUtil.Rotate(Vector2.right, UnityEngine.Random.Range(0f, 360f)) * 0.9f;
            Vector2 position = Steering.ClampToWall(Owner.Position, Owner.Position + side);
            EnemyBase copy = Instantiate(copyPrefab, new Vector3(position.x, position.y, 0f), Quaternion.identity);
            if (SkillFx.PlayRange("worm_split", 2, 2, position, 0.25f) == null)
            {
                RingBurst.Play(position, 1f, new Color(0.7f, 1f, 0.2f, 0.9f));
            }

            AudioManager.PlaySfx(Sfx.Split);
            Sector sector = LevelManager.Instance != null ? LevelManager.Instance.CurrentSector : null;
            if (sector != null)
            {
                sector.Adopt(copy);
            }
        }
    }
}
