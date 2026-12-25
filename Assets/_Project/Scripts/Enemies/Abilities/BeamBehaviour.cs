using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 點名光束：蓄力時細線跟著玩家，最後 lockTime 秒鎖定方向，再射出貫穿光束；會被牆與掩體擋住。
    /// Damage：自主防衛巡弋者、升級後的 Root 幽靈。Bind：無限迴圈死鎖，命中後定身 abilityDuration 秒，可閃避掙脫。
    /// </summary>
    public class BeamBehaviour : EnemyBehaviour, IChargeCue
    {
        public enum BeamEffect
        {
            Damage,
            Bind
        }

        private enum Phase
        {
            Cooldown,
            Windup,
            Firing
        }

        private const float PlayerRadius = 0.35f;

        [SerializeField] private BeamEffect effect = BeamEffect.Damage;
        [SerializeField, Min(0.05f)] private float width = 0.4f;
        [SerializeField, Min(0f)] private float lockTime = 0.3f;
        [SerializeField, Min(0.05f)] private float fireTime = 0.25f;
        [SerializeField] private Color color = new Color(1f, 0.3f, 0.35f, 1f);
        [Tooltip("Bind：綁在玩家身上的圖。")]
        [SerializeField] private Sprite bindSprite;

        private Phase _phase = Phase.Cooldown;
        private BeamLine _line;
        private Vector2 _direction = Vector2.down;
        private float _timer;
        private bool _hit;
        private bool _drawn;
        private int _cue;

        public bool IsCharging
        {
            get { return _phase != Phase.Cooldown; }
        }

        protected override void OnBind()
        {
            _timer = Data.abilityCooldown * UnityEngine.Random.Range(0.4f, 0.9f);
        }

        public override void TickBehaviour(float deltaTime)
        {
            _timer -= deltaTime;
            Vector2 toTarget;
            bool hasTarget = TryGetToTarget(out toTarget);

            switch (_phase)
            {
                case Phase.Cooldown:
                    if (_timer <= 0f && hasTarget && toTarget.magnitude <= Data.abilityRange)
                    {
                        _phase = Phase.Windup;
                        _timer = Data.abilityWindup;
                        _cue = AudioManager.PlayEnding(Sfx.BeamCharge, Data.abilityWindup);
                        _direction = VectorUtil.SafeNormalize(toTarget, Vector2.down);
                    }

                    return;

                case Phase.Windup:
                    Owner.SetDesiredVelocity(Vector2.zero);
                    if (hasTarget && _timer > lockTime)
                    {
                        _direction = VectorUtil.SafeNormalize(toTarget, _direction);
                    }

                    Color aim = color;
                    bool drawn = Line().Wear(_timer > lockTime ? "beam_aim" : "beam_lock");
                    aim.a = _timer > lockTime ? (drawn ? 0.6f : 0.35f) : (drawn ? 1f : 0.75f); // 變亮 = 已鎖定，可以閃了
                    Line().Show(Owner.Position, EndPoint(), 0.07f, aim);
                    if (_timer <= 0f)
                    {
                        _phase = Phase.Firing;
                        _timer = fireTime;
                        _hit = false;
                        AudioManager.PlaySfx(Sfx.BeamFire);
                        _drawn = Line().Wear(EnemyFx.BeamOf(Owner));
                        SkillFx.Play("beam_flash", Owner.Position, 0.2f, 0f, 1f, SkillFx.Above, color);
                        SkillFx.Play("beam_flash", EndPoint(), 0.2f, 0f, 1f, SkillFx.Above, color);
                    }

                    return;

                default:
                    Owner.SetDesiredVelocity(Vector2.zero);
                    Vector2 end = EndPoint();
                    Color beam = _drawn ? Color.white : color;
                    beam.a = Mathf.Clamp01(_timer / fireTime) * 0.95f;
                    Line().Show(Owner.Position, end, width, beam);
                    TryHit(end);
                    if (_timer <= 0f)
                    {
                        Line().Hide();
                        _phase = Phase.Cooldown;
                        _timer = Data.abilityCooldown;
                    }

                    return;
            }
        }

        private void TryHit(Vector2 end)
        {
            PlayerController player = Owner.Target;
            if (_hit || player == null ||
                EnemyTools.DistanceToSegment(player.transform.position, Owner.Position, end) > width * 0.5f + PlayerRadius)
            {
                return;
            }

            if (player.IsInvincible)
            {
                player.ReportDodged(Data.abilityDamage); // 用閃避穿過光束也算精準閃避
                return;
            }

            _hit = true;
            CombatSystem.ApplyDamage(player, Data.abilityDamage, DamageSource.From(Owner, DamageWay.Beam));
            if (effect == BeamEffect.Bind)
            {
                PlayerDebuffs.For(player).Bind(Data.abilityDuration, bindSprite);
                AudioManager.PlaySfx(Sfx.BindHit);
            }
        }

        private Vector2 EndPoint()
        {
            Vector2 origin = Owner.Position;
            RaycastHit2D wall = Physics2D.Raycast(origin, _direction, Data.abilityRange + 4f,
                GameLayers.Mask(GameLayers.Environment));
            return wall.collider != null ? wall.point : origin + _direction * (Data.abilityRange + 4f);
        }

        private BeamLine Line()
        {
            if (_line == null)
            {
                _line = BeamLine.Create(name + "_Beam", 29);
            }

            return _line;
        }

        private void OnDestroy()
        {
            AudioManager.StopCue(_cue);
            if (_line != null)
            {
                Destroy(_line.gameObject);
            }
        }
    }
}
