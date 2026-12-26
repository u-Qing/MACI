#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 自動玩家（只在編輯器與測試版（CYBER_AUTOTEST））：只透過 InputHandler.Source 給移動、瞄準、射擊、閃避、技能的輸入，
    /// 不改 HP、不用除錯鍵，走的是和真人相同的程式。用於完整遊玩、30 分鐘穩定性、效能量測與錄影。
    /// 走位：對 16 個方向評估子彈、怪物、地面危害、光束與衝刺路線、牆與目標距離，選風險最低的；躲不掉或被束縛時閃避。
    /// </summary>
    [DefaultExecutionOrder(-180)]
    public class AutoPilot : MonoBehaviour, IInputSource, IKitInputSource
    {
        private const int DirectionCount = 16;
        private const float HitDistance = 0.62f;
        private const float BulletRange = 11.5f;

        private readonly List<EnemyBase> _enemies = new List<EnemyBase>();
        private readonly List<Projectile> _bullets = new List<Projectile>();
        private readonly List<CorePickup> _cores = new List<CorePickup>();
        private readonly bool[] _skills = new bool[3];
        private readonly List<HazardZone> _zones = new List<HazardZone>();
        private readonly List<Threat> _threats = new List<Threat>();
        private readonly List<RepairPickup> _repairs = new List<RepairPickup>();
        private float _senseLeft;
        private Vector2 _lastMove;
        private Vector2 _goal;
        private List<Vector2> _path;
        private float _repathLeft;
        private float _stuckTime;
        private Vector2 _stuckFrom;
        private int _cast = -1;
        private bool _dodge;

        /// <summary>一條危險的直線：已鎖定的光束、衝刺與撲擊路線。Imminent 表示快要打到了。</summary>
        private struct Threat
        {
            public Vector2 From;
            public Vector2 To;
            public float HalfWidth;
            public bool Imminent;
        }

        private static class Peek
        {
            private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

            public static readonly FieldInfo BeamTimer = typeof(BeamBehaviour).GetField("_timer", Flags);
            public static readonly FieldInfo BeamPhase = typeof(BeamBehaviour).GetField("_phase", Flags);
            public static readonly FieldInfo BeamDirection = typeof(BeamBehaviour).GetField("_direction", Flags);
            public static readonly FieldInfo BeamLock = typeof(BeamBehaviour).GetField("lockTime", Flags);
            public static readonly FieldInfo BeamWidth = typeof(BeamBehaviour).GetField("width", Flags);
            public static readonly FieldInfo DashDirection = typeof(DashBehaviour).GetField("_direction", Flags);
            public static readonly FieldInfo DashDistance = typeof(DashBehaviour).GetField("dashDistance", Flags);
            public static readonly FieldInfo LungeWindup = typeof(ChaseBehaviour).GetField("_windupLeft", Flags);
            public static readonly FieldInfo LungeDash = typeof(ChaseBehaviour).GetField("_dashLeft", Flags);
            public static readonly FieldInfo LungeDirection = typeof(ChaseBehaviour).GetField("_lungeDirection", Flags);
            public static readonly FieldInfo BlastRadius = typeof(ExplodeBehaviour).GetField("radius", Flags);
        }

        /// <summary>打 Boss 時先破壞部位；false 時只瞄準身體。</summary>
        public bool PartsFirst { get; set; } = true;

        /// <summary>false 時不會自己放技能，只放 Cast 指定的（錄影用）。</summary>
        public bool AutoSkills { get; set; } = true;

        /// <summary>準星移到目標需要的時間；0 是立刻對準，錄影時設 0.05 看起來比較自然。</summary>
        public float AimSeconds { get; set; }

        public Vector2 Move { get; private set; }

        public Vector2 AimWorld { get; private set; }

        public bool FireHeld { get; private set; }

        public bool DodgePressed { get; private set; }

        /// <summary>角色專屬戰鬥（FR-12）啟用時：怪物貼近就用近戰。</summary>
        public bool MeleeHeld { get; private set; }

        /// <summary>角色專屬戰鬥（FR-12）啟用時：圍上來或打 Boss 時用專屬技能。</summary>
        public bool ExclusivePressed { get; private set; }

        /// <summary>自動遊玩不按 ESC。</summary>
        public bool PausePressed
        {
            get { return false; }
        }

        /// <summary>下一幀施放指定的技能（0 = Q、1 = E、2 = R）。</summary>
        public void Cast(int slot)
        {
            _cast = slot;
        }

        /// <summary>可以閃避時就閃避一次（錄影示範用）。</summary>
        public void Dodge()
        {
            _dodge = true;
        }

        public bool SkillPressed(int slot)
        {
            return slot >= 0 && slot < _skills.Length && _skills[slot];
        }

        private void OnEnable()
        {
            InputHandler.Source = this;
        }

        private void OnDisable()
        {
            if (ReferenceEquals(InputHandler.Source, this))
            {
                InputHandler.Source = null;
            }
        }

        private void Update()
        {
            DodgePressed = false;
            _skills[0] = _skills[1] = _skills[2] = false;
            PlayerController player = PlayerController.Instance;
            float dt = Time.deltaTime;
            if (player == null || !player.IsAlive || dt <= 0f)
            {
                Move = Vector2.zero;
                FireHeld = false;
                MeleeHeld = false;
                ExclusivePressed = false;
                return;
            }

            Sense(dt);
            Vector2 position = player.transform.position;
            Vector2 target;
            bool isBoss;
            bool hasTarget = PickTarget(position, out target, out isBoss);
            bool visible = hasTarget && EnemyAim.HasLineOfSight(position, target);

            Vector2 aim = hasTarget ? target : position + (_lastMove.sqrMagnitude > 0.01f ? _lastMove : Vector2.right) * 4f;
            AimWorld = AimSeconds > 0f ? Vector2.Lerp(AimWorld, aim, 1f - Mathf.Exp(-dt / AimSeconds)) : aim;
            FireHeld = visible && Vector2.Distance(position, target) < BulletRange;

            Vector2 travel = Vector2.zero;
            if (!hasTarget)
            {
                travel = Travel(position, NextGoal(position), dt);
            }
            else if (!visible || Vector2.Distance(position, target) > 9f)
            {
                travel = Travel(position, target, dt);
            }
            else
            {
                _path = null;
            }

            if (travel.sqrMagnitude > 0.01f && _bullets.Count == 0 && NearestEnemy(position) > 6f)
            {
                Move = travel; // 沒有威脅時直接照路徑走
                _lastMove = travel;
            }
            else
            {
                Choose(player, position, hasTarget && visible, target, travel, isBoss);
            }

            UseSkills(player, position, isBoss);
            UseKit(player, position, target, visible, isBoss);
        }

        // ---------------- 感知 ----------------

        private void Sense(float dt)
        {
            _senseLeft -= dt;
            _bullets.Clear();
            foreach (Projectile bullet in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (bullet.IsFlying && bullet.gameObject.layer == GameLayers.EnemyBullet)
                {
                    _bullets.Add(bullet);
                }
            }

            SenseThreats();
            if (_senseLeft > 0f)
            {
                _enemies.RemoveAll(enemy => enemy == null || !enemy.IsAlive);
                return;
            }

            _senseLeft = 0.1f;
            _zones.Clear();
            _zones.AddRange(FindObjectsByType<HazardZone>(FindObjectsSortMode.None));
            _repairs.Clear();
            _repairs.AddRange(FindObjectsByType<RepairPickup>(FindObjectsSortMode.None));
            _enemies.Clear();
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (enemy.IsAlive)
                {
                    _enemies.Add(enemy);
                }
            }

            _cores.Clear();
            _cores.AddRange(FindObjectsByType<CorePickup>(FindObjectsSortMode.None));
        }

        /// <summary>收集已經鎖定方向的攻擊；還在跟著玩家轉的瞄準線躲了也沒用，不列入。</summary>
        private void SenseThreats()
        {
            _threats.Clear();
            foreach (EnemyBase enemy in _enemies)
            {
                if (enemy == null || !enemy.IsAlive)
                {
                    continue;
                }

                var beam = enemy.GetComponent<BeamBehaviour>();
                if (beam != null && beam.enabled && beam.IsCharging)
                {
                    float timer = (float)Peek.BeamTimer.GetValue(beam);
                    bool firing = (int)Peek.BeamPhase.GetValue(beam) == 2;
                    if (firing || timer <= (float)Peek.BeamLock.GetValue(beam))
                    {
                        AddThreat(enemy.Position, (Vector2)Peek.BeamDirection.GetValue(beam), enemy.Data.abilityRange + 4f,
                            (float)Peek.BeamWidth.GetValue(beam) * 0.5f + 0.35f, firing || timer < 0.08f);
                    }
                }

                var dash = enemy.GetComponent<DashBehaviour>();
                if (dash != null && (dash.IsCharging || dash.IsDashing))
                {
                    AddThreat(enemy.Position, (Vector2)Peek.DashDirection.GetValue(dash), (float)Peek.DashDistance.GetValue(dash) + 0.5f,
                        0.95f, dash.IsDashing);
                }

                var chase = enemy.GetComponent<ChaseBehaviour>();
                if (chase != null)
                {
                    bool dashing = (float)Peek.LungeDash.GetValue(chase) > 0f;
                    if (dashing || (float)Peek.LungeWindup.GetValue(chase) > 0f)
                    {
                        AddThreat(enemy.Position, (Vector2)Peek.LungeDirection.GetValue(chase), enemy.Data.moveSpeed * 1.1f + 0.5f, 0.95f, dashing);
                    }
                }
            }
        }

        private void AddThreat(Vector2 from, Vector2 direction, float length, float halfWidth, bool imminent)
        {
            _threats.Add(new Threat { From = from, To = from + direction.normalized * length, HalfWidth = halfWidth, Imminent = imminent });
        }

        private bool PickTarget(Vector2 position, out Vector2 target, out bool isBoss)
        {
            target = position;
            isBoss = false;
            float best = float.MaxValue;
            EnemyBase chosen = null;
            foreach (EnemyBase enemy in _enemies)
            {
                float score = Vector2.Distance(position, enemy.Position);
                if (!EnemyAim.HasLineOfSight(position, enemy.Position))
                {
                    score += 15f;
                }

                var bomb = enemy.GetComponent<ExplodeBehaviour>();
                if (bomb != null && bomb.FuseLeft > 0f)
                {
                    score -= 8f; // 倒數中的炸彈優先處理
                }

                if (score < best)
                {
                    best = score;
                    chosen = enemy;
                }
            }

            if (chosen != null)
            {
                target = Lead(position, chosen.Position, Rb2DCompat.GetVelocity(chosen.GetComponent<Rigidbody2D>()));
            }

            BossController boss = BossController.Current;
            if (boss == null || !boss.IsActivated || !boss.IsAlive)
            {
                return chosen != null;
            }

            // 雜兵比 Boss 近很多時先清雜兵
            if (chosen != null && best < 5f)
            {
                return true;
            }

            isBoss = true;
            Vector2 aim = boss.transform.position;
            if (PartsFirst)
            {
                float nearest = float.MaxValue;
                foreach (BodyPart part in boss.Parts)
                {
                    float distance = Vector2.Distance(position, part.transform.position);
                    if (part.IsAlive && distance < nearest)
                    {
                        nearest = distance;
                        aim = part.transform.position;
                    }
                }
            }

            // 節點、金鑰與 fork 炸彈打掉才能破解，看得到就優先打
            foreach (SkillTarget prop in SkillTarget.Active)
            {
                if (prop.IsAlive && EnemyAim.HasLineOfSight(position, prop.Position))
                {
                    target = Lead(position, prop.Position, prop.Velocity);
                    return true;
                }
            }

            target = Lead(position, aim, Rb2DCompat.GetVelocity(boss.GetComponent<Rigidbody2D>()));
            return true;
        }

        private static Vector2 Lead(Vector2 from, Vector2 target, Vector2 velocity)
        {
            float speed = PlayerController.Instance.Stats.bulletSpeed;
            return target + velocity * Mathf.Min(0.6f, Vector2.Distance(from, target) / Mathf.Max(1f, speed));
        }

        // ---------------- 走位 ----------------

        private void Choose(PlayerController player, Vector2 position, bool engaged, Vector2 target, Vector2 travel, bool isBoss)
        {
            float speed = player.Stats.moveSpeed;
            Vector2 best = Vector2.zero;
            float bestCost = float.MaxValue;
            float bestHitTime = float.MaxValue;
            for (int i = 0; i <= DirectionCount; i++)
            {
                Vector2 direction = i == DirectionCount
                    ? Vector2.zero
                    : VectorUtil.Rotate(Vector2.right, 360f * i / DirectionCount);
                float hitTime;
                float cost = Cost(position, direction, speed, engaged, target, travel, isBoss, out hitTime);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = direction;
                    bestHitTime = hitTime;
                }
            }

            // 反向操作時把方向反過來按
            bool inverted = player.DebuffMoveMultiplier < 0f;
            Move = inverted ? -best : best;
            if (best.sqrMagnitude > 0.01f)
            {
                _lastMove = best;
            }

            bool bound = Mathf.Approximately(player.DebuffMoveMultiplier, 0f);
            if (player.DodgeReady && !player.IsInvincible &&
                (_dodge || bestHitTime < 0.16f || NearestEnemy(position) < 1.15f || bound || Struck(position)))
            {
                _dodge = false;
                Vector2 escape = DodgeDirection(position);
                Move = escape;
                _lastMove = escape;
                DodgePressed = true;
            }
        }

        /// <summary>光束或衝刺馬上就會打到現在的位置。</summary>
        private bool Struck(Vector2 position)
        {
            foreach (Threat threat in _threats)
            {
                if (threat.Imminent && EnemyTools.DistanceToSegment(position, threat.From, threat.To) < threat.HalfWidth)
                {
                    return true;
                }
            }

            return false;
        }

        private float Cost(Vector2 position, Vector2 direction, float speed, bool engaged, Vector2 target, Vector2 travel,
            bool isBoss, out float hitTime)
        {
            Vector2 velocity = direction * speed;
            float cost = 0f;
            hitTime = float.MaxValue;
            foreach (Projectile bullet in _bullets)
            {
                Vector2 relative = (Vector2)bullet.transform.position - position;
                if (relative.sqrMagnitude > 100f)
                {
                    continue;
                }

                Vector2 closing = bullet.Direction * bullet.Speed - velocity;
                float time = Mathf.Clamp(-Vector2.Dot(relative, closing) / Mathf.Max(0.01f, closing.sqrMagnitude), 0f, 0.9f);
                float distance = (relative + closing * time).magnitude;
                if (distance < 0.95f)
                {
                    cost += (0.95f - distance) * (1.1f - time) * 14f;
                    if (distance < HitDistance)
                    {
                        hitTime = Mathf.Min(hitTime, time);
                    }
                }
            }

            Vector2 next = position + velocity * 0.35f;
            foreach (Threat threat in _threats)
            {
                float distance = EnemyTools.DistanceToSegment(next, threat.From, threat.To);
                float safe = threat.HalfWidth + 0.45f;
                if (distance < safe)
                {
                    cost += (safe - distance) * 10f + 2f;
                }
            }

            cost += FloorCost(position, next, ref hitTime);
            foreach (HazardZone zone in _zones)
            {
                if (zone == null)
                {
                    continue;
                }

                float distance = Vector2.Distance(next, zone.transform.position);
                float safe = zone.Radius + 0.35f;
                if (distance < safe)
                {
                    cost += (safe - distance) * 5f + 1.5f;
                }
            }

            foreach (EnemyBase enemy in _enemies)
            {
                var bomb = enemy.GetComponent<ExplodeBehaviour>();
                if (bomb != null && (bomb.IsCharging || (bomb.FuseLeft > 0f && bomb.FuseLeft < 2.5f)))
                {
                    float blast = (float)Peek.BlastRadius.GetValue(bomb) + 0.8f;
                    float away = Vector2.Distance(next, enemy.Position);
                    if (away < blast)
                    {
                        cost += (blast - away) * 6f + 3f;
                    }
                }

                float distance = Vector2.Distance(next, enemy.Position);
                bool melee = enemy.Data.bulletDamage <= 0 || enemy.GetComponent<RangedShootBehaviour>() == null;
                float keep = melee ? 4.6f : 2.5f;
                if (distance < keep)
                {
                    cost += (keep - distance) * (melee ? 1.5f : 0.8f);
                }

                if (distance < 1.4f)
                {
                    cost += (1.4f - distance) * 8f;
                }
            }

            BossController boss = BossController.Current;
            if (boss != null && boss.IsActivated && boss.IsAlive)
            {
                float distance = Vector2.Distance(next, boss.transform.position);
                if (distance < 4.5f)
                {
                    cost += (4.5f - distance) * 3f;
                }
            }

            if (direction.sqrMagnitude > 0.01f)
            {
                RaycastHit2D wall = Physics2D.CircleCast(position, 0.42f, direction, 2.5f, 1 << GameLayers.Environment);
                if (wall.collider != null)
                {
                    cost += (2.5f - wall.distance) * 0.35f + (wall.distance < 0.5f ? 4f : 0f);
                }
            }

            if (engaged)
            {
                float ideal = isBoss ? 7f : 6.5f;
                cost += Mathf.Abs(Vector2.Distance(next, target) - ideal) * 0.25f;
                cost -= Mathf.Abs(Vector2.Dot(direction, Vector2.Perpendicular((target - position).normalized))) * 0.15f;
            }

            if (travel.sqrMagnitude > 0.01f)
            {
                cost -= Vector2.Dot(direction, travel) * 1.6f;
            }

            return cost - Vector2.Dot(direction, _lastMove) * 0.12f;
        }

        /// <summary>Boss 技能的地面範圍與 fork 炸彈：越深越要離開；現在站的地方快要生效時改用閃避。</summary>
        private static float FloorCost(Vector2 position, Vector2 next, ref float hitTime)
        {
            float cost = 0f;
            foreach (FloorMark mark in FloorMark.Active)
            {
                if (!mark.Dangerous)
                {
                    continue;
                }

                float depth = mark.Area.Depth(next) + 0.4f;
                if (depth > 0f)
                {
                    cost += 4f + Mathf.Min(depth, 6f) * 5f;
                }
            }

            foreach (SkillTarget target in SkillTarget.Active)
            {
                if (target.CountsAsBullet)
                {
                    float gap = Vector2.Distance(next, target.Position) - target.Radius;
                    cost += gap < 1.4f ? (1.4f - gap) * 9f : 0f;
                    if (Vector2.Distance(position, target.Position) < target.Radius + 0.6f)
                    {
                        hitTime = Mathf.Min(hitTime, 0.1f);
                    }
                }
            }

            return cost;
        }

        private float NearestEnemy(Vector2 position)
        {
            float nearest = float.MaxValue;
            foreach (EnemyBase enemy in _enemies)
            {
                if (enemy.IsActive)
                {
                    nearest = Mathf.Min(nearest, Vector2.Distance(position, enemy.Position));
                }
            }

            return nearest;
        }

        /// <summary>閃避 3.6 單位：選前方沒有牆、離怪物與 Boss 最遠的方向。</summary>
        private Vector2 DodgeDirection(Vector2 position)
        {
            Vector2 best = Vector2.right;
            float bestScore = float.MinValue;
            for (int i = 0; i < DirectionCount; i++)
            {
                Vector2 direction = VectorUtil.Rotate(Vector2.right, 360f * i / DirectionCount);
                RaycastHit2D wall = Physics2D.CircleCast(position, 0.42f, direction, 3.6f, 1 << GameLayers.Environment);
                float travel = wall.collider != null ? wall.distance : 3.6f;
                Vector2 end = position + direction * travel;
                float score = travel * 1.2f;
                foreach (EnemyBase enemy in _enemies)
                {
                    score += Mathf.Min(5f, Vector2.Distance(end, enemy.Position)) * 0.6f;
                }

                BossController boss = BossController.Current;
                if (boss != null && boss.IsActivated && boss.IsAlive)
                {
                    score += Mathf.Min(6f, Vector2.Distance(end, boss.transform.position)) * 1.2f;
                }

                foreach (Projectile bullet in _bullets)
                {
                    Vector2 later = (Vector2)bullet.transform.position + bullet.Direction * (bullet.Speed * 0.32f);
                    score -= Mathf.Max(0f, 1.2f - Vector2.Distance(end, later)) * 2f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = direction;
                }
            }

            return best;
        }

        /// <summary>貼近時按右鍵；專屬技能在兩隻以上靠近、子彈很多或打 Boss 時用。破壁者的蓄力斬只會點按，所以每 0.2 秒放開一次。</summary>
        private void UseKit(PlayerController player, Vector2 position, Vector2 target, bool hasTarget, bool isBoss)
        {
            MeleeHeld = false;
            ExclusivePressed = false;
            PlayerKit kit = player.Kit;
            if (kit == null || !hasTarget || !AutoSkills)
            {
                return;
            }

            float distance = Vector2.Distance(position, target) - (isBoss ? 1f : 0.4f);
            MeleeHeld = distance < kit.Kit.Reach * 0.9f && Mathf.Repeat(Time.time, 0.4f) < 0.2f + (kit.Kit.Charges ? 0f : 0.2f);
            int near = 0;
            foreach (EnemyBase enemy in _enemies)
            {
                near += enemy != null && Vector2.Distance(position, enemy.Position) < 5f ? 1 : 0;
            }

            ExclusivePressed = kit.Ready > 0 && (isBoss && distance < 8f || near >= 2 || _bullets.Count >= 8);
        }

        private void UseSkills(PlayerController player, Vector2 position, bool isBoss)
        {
            if (_cast >= 0)
            {
                _skills[_cast] = true;
                _cast = -1;
                return;
            }

            PlayerSkillController skills = player.GetComponent<PlayerSkillController>();
            if (skills == null || !AutoSkills)
            {
                return;
            }

            int close = 0;
            foreach (EnemyBase enemy in _enemies)
            {
                if (Vector2.Distance(position, enemy.Position) < 3.2f)
                {
                    close++;
                }
            }

            int incoming = 0;
            foreach (Projectile bullet in _bullets)
            {
                if (Vector2.Distance(position, bullet.transform.position) < 3f)
                {
                    incoming++;
                }
            }

            _skills[0] = Usable(0) && skills.CooldownRemaining(0) <= 0f && close >= 1;
            _skills[1] = Usable(1) && skills.CooldownRemaining(1) <= 0f && (incoming >= 3 || (close >= 2 && player.Hp < player.MaxHp * 0.7f));
            _skills[2] = Usable(2) && skills.CooldownRemaining(2) <= 0f && (isBoss || _enemies.Count >= 3);
        }

        private static bool Usable(int slot)
        {
            SkillSystem system = SkillSystem.Instance;
            if (system == null)
            {
                return false;
            }

            foreach (SkillNodeData skill in system.Nodes)
            {
                if (skill != null && skill.type == SkillType.Active && skill.slot == slot && system.IsUnlocked(skill.id))
                {
                    return true;
                }
            }

            return false;
        }

        // ---------------- 找路 ----------------

        /// <summary>岔路開放時走岔路（錄影用）；平常走一般路線。</summary>
        public static bool TakeFork { get; set; }

        /// <summary>已經走到岔路的出口，接著往 Boss 區。</summary>
        private bool _leftFork;

        /// <summary>沒有敵人時：受傷先撿修復包，再撿附近的核心，然後往下一個還沒清除的區域走。</summary>
        private Vector2 NextGoal(Vector2 position)
        {
            PlayerController player = PlayerController.Instance;
            foreach (RepairPickup repair in _repairs)
            {
                if (repair != null && repair.isActiveAndEnabled && player.Hp < player.MaxHp)
                {
                    return repair.transform.position;
                }
            }

            float nearest = 7f;
            Vector2 goal = Vector2.zero;
            bool found = false;
            foreach (CorePickup core in _cores)
            {
                if (core == null || !core.isActiveAndEnabled)
                {
                    continue;
                }

                float distance = Vector2.Distance(position, core.transform.position);
                if (distance < nearest)
                {
                    nearest = distance;
                    goal = core.transform.position;
                    found = true;
                }
            }

            if (found)
            {
                return goal;
            }

            RouteFork fork = RouteFork.Instance;
            if (TakeFork && fork != null && fork.Phase == RoutePhase.Open)
            {
                return fork.Branch.GetComponent<Collider2D>().bounds.center;
            }

            if (fork != null && fork.Phase == RoutePhase.Taken && !_leftFork && fork.Contains(position))
            {
                _leftFork = Vector2.Distance(position, fork.Way.position) < 0.6f;
                return fork.Way.position;
            }

            Sector next = null;
            foreach (Sector sector in FindObjectsByType<Sector>(FindObjectsSortMode.None))
            {
                if (sector.State != Sector.Phase.Cleared && (next == null || sector.Index < next.Index))
                {
                    next = sector;
                }
            }

            return next == null ? position : (Vector2)next.GetComponent<Collider2D>().bounds.center;
        }

        private Vector2 Travel(Vector2 position, Vector2 goal, float dt)
        {
            if (Vector2.Distance(position, goal) < 0.5f)
            {
                return Vector2.zero;
            }

            // 卡住 1.5 秒就重新找路並往旁邊挪
            _stuckTime += dt;
            if (Vector2.Distance(position, _stuckFrom) > 1f)
            {
                _stuckFrom = position;
                _stuckTime = 0f;
            }

            _repathLeft -= dt;
            if (_path == null || _repathLeft <= 0f || Vector2.Distance(goal, _goal) > 1.5f || _stuckTime > 1.5f)
            {
                _path = GridPath.Find(position, goal);
                _goal = goal;
                _repathLeft = 2.5f;
                if (_stuckTime > 1.5f)
                {
                    _stuckTime = 0f;
                    return VectorUtil.Rotate((goal - position).normalized, Random.value < 0.5f ? 90f : -90f);
                }
            }

            while (_path.Count > 1 && (Vector2.Distance(position, _path[0]) < 0.45f || GridPath.IsClear(position, _path[1])))
            {
                _path.RemoveAt(0);
            }

            return _path.Count == 0 ? (goal - position).normalized : (_path[0] - position).normalized;
        }

        /// <summary>0.75 單位格子的 A*，只避開牆與關閉的閘門。</summary>
        private static class GridPath
        {
            private const float Cell = 0.75f;
            private const float Radius = 0.43f;
            private const int MaxExpanded = 9000;

            public static bool IsClear(Vector2 from, Vector2 to)
            {
                Vector2 delta = to - from;
                return Physics2D.CircleCast(from, Radius, delta.normalized, delta.magnitude, 1 << GameLayers.Environment).collider == null;
            }

            public static List<Vector2> Find(Vector2 from, Vector2 to)
            {
                Vector2Int start = Vector2Int.RoundToInt(from / Cell);
                Vector2Int goal = Vector2Int.RoundToInt(to / Cell);
                var cost = new Dictionary<Vector2Int, float> { { start, 0f } };
                var parent = new Dictionary<Vector2Int, Vector2Int>();
                var closed = new HashSet<Vector2Int>();
                var walkable = new Dictionary<Vector2Int, bool>();
                var heap = new SortedSet<Node>(new NodeComparer());
                int order = 0;
                heap.Add(new Node { Cell = start, Score = 0f, Order = order++ });
                Vector2Int best = start;
                while (heap.Count > 0 && closed.Count < MaxExpanded)
                {
                    Node node = heap.Min;
                    heap.Remove(node);
                    Vector2Int current = node.Cell;
                    if (!closed.Add(current))
                    {
                        continue;
                    }

                    if ((current - goal).sqrMagnitude < (best - goal).sqrMagnitude)
                    {
                        best = current;
                    }

                    if (current == goal)
                    {
                        break;
                    }

                    for (int x = -1; x <= 1; x++)
                    {
                        for (int y = -1; y <= 1; y++)
                        {
                            var next = new Vector2Int(current.x + x, current.y + y);
                            if ((x == 0 && y == 0) || closed.Contains(next) || !Walkable(next, walkable))
                            {
                                continue;
                            }

                            if (x != 0 && y != 0 &&
                                (!Walkable(new Vector2Int(current.x + x, current.y), walkable) ||
                                 !Walkable(new Vector2Int(current.x, current.y + y), walkable)))
                            {
                                continue;
                            }

                            float value = cost[current] + (x != 0 && y != 0 ? 1.414f : 1f);
                            float known;
                            if (cost.TryGetValue(next, out known) && known <= value)
                            {
                                continue;
                            }

                            cost[next] = value;
                            parent[next] = current;
                            heap.Add(new Node { Cell = next, Score = value + Vector2Int.Distance(next, goal), Order = order++ });
                        }
                    }
                }

                var path = new List<Vector2>();
                Vector2Int step = best;
                while (step != start)
                {
                    path.Add((Vector2)step * Cell);
                    step = parent[step];
                }

                path.Reverse();
                if (best == goal)
                {
                    path.Add(to);
                }

                return path;
            }

            private static bool Walkable(Vector2Int cell, Dictionary<Vector2Int, bool> cache)
            {
                bool result;
                if (!cache.TryGetValue(cell, out result))
                {
                    result = Physics2D.OverlapCircle((Vector2)cell * Cell, Radius, 1 << GameLayers.Environment) == null;
                    cache[cell] = result;
                }

                return result;
            }

            private struct Node
            {
                public Vector2Int Cell;
                public float Score;
                public int Order;
            }

            private sealed class NodeComparer : IComparer<Node>
            {
                public int Compare(Node a, Node b)
                {
                    int result = a.Score.CompareTo(b.Score);
                    return result != 0 ? result : a.Order.CompareTo(b.Order);
                }
            }
        }
    }
}
#endif
