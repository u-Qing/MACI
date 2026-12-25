using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 每隔 abilityCooldown 秒在地上放一個危害區，停留 lifetime 秒。
    /// NearPlayer：玩家附近的走位空間（釣魚包）；AtPlayer：玩家腳下（APT 幽靈特工）；Trail：自己走過的地方（核心垃圾回收器）。
    /// </summary>
    public class ZoneLayerBehaviour : EnemyBehaviour, IPoolUser, IChargeCue
    {
        public enum Placement
        {
            NearPlayer,
            AtPlayer,
            Trail
        }

        [SerializeField] private HazardZone zonePrefab;
        [SerializeField] private Placement placement = Placement.NearPlayer;
        [SerializeField, Min(0.5f)] private float lifetime = 8f;

        private float _timer;

        public bool IsCharging
        {
            get { return placement != Placement.Trail && _timer < 0.4f; }
        }

        public void PrewarmPools()
        {
            PoolRegistry.Prewarm(zonePrefab, 10);
        }

        protected override void OnBind()
        {
            _timer = Data.abilityCooldown * UnityEngine.Random.Range(0.4f, 1f);
        }

        public override void TickBehaviour(float deltaTime)
        {
            _timer -= deltaTime;
            Vector2 toTarget;
            if (_timer > 0f || !TryGetToTarget(out toTarget) || toTarget.magnitude > Data.abilityRange)
            {
                return;
            }

            Vector2 target = Owner.Position + toTarget;
            Vector2 position = target;
            if (placement == Placement.Trail)
            {
                position = Owner.Position;
            }
            else if (placement == Placement.NearPlayer)
            {
                Vector2 offset = VectorUtil.Rotate(Vector2.right, UnityEngine.Random.Range(0f, 360f)) * UnityEngine.Random.Range(1.4f, 2.6f);
                position = Steering.ClampToWall(target, target + offset);
            }

            bool placed = HazardZone.Place(zonePrefab, position, Data.abilityDamage, lifetime, Data.abilityDuration, Owner);
            _timer = placed ? Data.abilityCooldown : 0.5f;
            if (placed)
            {
                AudioManager.PlaySfx(placement == Placement.NearPlayer ? Sfx.TrapPlace : Sfx.FieldPlace);
            }
        }
    }
}
