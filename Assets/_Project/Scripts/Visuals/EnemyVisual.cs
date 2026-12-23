using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 一般怪物外觀：移動影格、眼睛看向玩家、出現時由白淡入、受擊閃白與抖動、死亡時像螢幕關機一樣收掉。
    /// 攻擊預兆：近戰怪靠近玩家時、遠程怪開火前（RangedShootBehaviour.IsWindingUp）換成蓄力臉。
    /// </summary>
    [RequireComponent(typeof(EnemyBase))]
    public class EnemyVisual : CharacterVisual
    {
        [SerializeField] private DeathGhost ghostPrefab;
        [Tooltip("近戰怪距離玩家多近時露出攻擊臉。")]
        [SerializeField, Min(0f)] private float meleeChargeDistance = 2.6f;

        private EnemyBase _enemy;
        private RangedShootBehaviour _shooter;
        private IChargeCue[] _cues = new IChargeCue[0];
        private bool _melee;
        private Rigidbody2D _rigidbody;
        private bool _wasWindingUp;

        protected override void Awake()
        {
            base.Awake();
            _enemy = GetComponent<EnemyBase>();
            _shooter = GetComponent<RangedShootBehaviour>();
            _cues = GetComponents<IChargeCue>();
            _melee = GetComponent<ChaseBehaviour>() != null;
            _rigidbody = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            _enemy.OnHpChanged += HandleHp;
            _enemy.OnDied += HandleDied;
            Flash(1f, 0.4f); // 出現
        }

        private void OnDisable()
        {
            _enemy.OnHpChanged -= HandleHp;
            _enemy.OnDied -= HandleDied;
        }

        private void HandleHp(int hp, int max)
        {
            Flash(0.85f, 0.09f);
            Punch(0.14f);
        }

        private void HandleDied(EnemyBase enemy)
        {
            if (ghostPrefab != null && flash != null)
            {
                DeathGhost.Play(ghostPrefab, flash);
            }
        }

        private bool AnyCue()
        {
            foreach (IChargeCue cue in _cues)
            {
                if (cue.IsCharging)
                {
                    return true;
                }
            }

            return false;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            PlayerController target = _enemy.Target;
            Vector2 toTarget = target != null ? (Vector2)target.transform.position - _enemy.Position : Vector2.zero;
            Vector2 velocity = Rb2DCompat.GetVelocity(_rigidbody);
            bool active = _enemy.IsActive;
            float speed = active && velocity.sqrMagnitude > 0.04f ? Mathf.Clamp(velocity.magnitude / 2.5f, 0.5f, 1.4f) : 0f;

            bool cue = active && AnyCue();
            bool charging;
            float tilt = -Mathf.Clamp(velocity.x, -3f, 3f) * 1.5f;
            if (_shooter != null)
            {
                charging = active && (_shooter.IsWindingUp || cue);
                if (_wasWindingUp && !charging && active)
                {
                    Punch(0.2f); // 開火的後座力
                }

                _wasWindingUp = charging;
            }
            else
            {
                charging = cue || (_melee && active && target != null && toTarget.magnitude < meleeChargeDistance);
                if (charging)
                {
                    tilt *= 2.2f; // 往前撲
                }
            }

            if (target != null && Mathf.Abs(toTarget.x) > 0.3f)
            {
                body.flipX = toTarget.x < 0f;
            }

            float shake = _enemy.StateName == "Hurt" ? 0.04f : ((_shooter != null || cue) && charging ? 0.015f : 0f);
            Animate(dt, speed, toTarget, charging, tilt, shake);
            SyncLayers(true, Color.white);
        }
    }
}
