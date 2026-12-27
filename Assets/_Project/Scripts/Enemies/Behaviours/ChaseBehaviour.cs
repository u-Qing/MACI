using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 追擊（特洛伊木馬、殭屍行程）：靠接觸傷害（Hitbox）攻擊。
    /// 直線被場景擋住時以格子 A* 繞路；距離夠近時停頓蓄力，再朝鎖定方向撲擊（可側移或閃避躲開）。
    /// 已有自己的衝刺或自爆能力的怪物（過擬合幻影、零日突擊兵、野蠻指標錯誤）只追擊、不撲擊。
    /// </summary>
    public class ChaseBehaviour : EnemyBehaviour, IChargeCue
    {
        [Tooltip("距離玩家小於這個值就停下（貼身時不再推擠）。")]
        [SerializeField, Min(0f)] private float stopDistance = 0.2f;

        [Header("撲擊")]
        [SerializeField, Min(0f)] private float lungeRange = 4f;
        [SerializeField, Min(0f)] private float lungeWindup = 0.4f;
        [SerializeField, Min(0f)] private float lungeDuration = 0.3f;
        [SerializeField, Min(1f)] private float lungeSpeedMultiplier = 3.5f;
        [SerializeField, Min(0f)] private float lungeCooldown = 2.5f;

        private const float CastRadius = 0.46f;
        private const float CellSize = 0.75f;

        // 都從腳底量，而且格子 > 直線（Footing.FootRadius）> 洞邊，走直線才不會被當成貼著洞邊而一直後退
        private const float PitMargin = 0.3f;
        private const float PitEdge = 0.1f;
        private const int MaxExpanded = 700;
        private const float RepathInterval = 0.3f;

        private Transform _visual;
        private Vector3 _visualScale;
        private Vector2 _lungeDirection;
        private float _windupLeft;
        private float _dashLeft;
        private float _cooldownLeft;
        private float _repathLeft;
        private Vector2 _waypoint;
        private bool _canLunge;
        private int _cue;

        /// <summary>撲擊前的蓄力，外觀換成蓄力臉。</summary>
        public bool IsCharging
        {
            get { return _windupLeft > 0f; }
        }

        protected override void OnBind()
        {
            _canLunge = GetComponent<DashBehaviour>() == null && GetComponent<ExplodeBehaviour>() == null;
            _visual = transform.Find("Body");
            if (_visual != null)
            {
                _visualScale = _visual.localScale;
            }

            _cooldownLeft = Random.Range(0.5f, lungeCooldown);
        }

        public override void TickBehaviour(float deltaTime)
        {
            _cooldownLeft -= deltaTime;
            _repathLeft -= deltaTime;

            if (_windupLeft > 0f)
            {
                _windupLeft -= deltaTime;
                Owner.SetDesiredVelocity(Vector2.zero);
                if (_windupLeft <= 0f)
                {
                    SetSwell(1f);
                    _dashLeft = lungeDuration;
                    AudioManager.PlaySfx(Sfx.EnemyDash);
                    EnemyFx.Trail(Owner, _lungeDirection, lungeDuration + 0.12f);
                }

                return;
            }

            if (_dashLeft > 0f)
            {
                _dashLeft -= deltaTime;
                Owner.SetDesiredVelocity(_lungeDirection * Data.moveSpeed * lungeSpeedMultiplier);
                return;
            }

            Vector2 toTarget;
            if (!TryGetToTarget(out toTarget) || toTarget.magnitude <= stopDistance)
            {
                Owner.SetDesiredVelocity(Vector2.zero);
                return;
            }

            Vector2 from = Owner.Position;
            bool clear = IsClear(from, from + toTarget);
            if (_canLunge && clear && _cooldownLeft <= 0f && toTarget.magnitude <= lungeRange)
            {
                _lungeDirection = toTarget.normalized;
                _windupLeft = lungeWindup;
                _cooldownLeft = lungeCooldown + lungeWindup + lungeDuration;
                SetSwell(1.35f);
                _cue = AudioManager.PlayEnding(Sfx.EnemyCharge, lungeWindup);
                Owner.SetDesiredVelocity(Vector2.zero);
                return;
            }

            Vector2 direction = toTarget;
            if (!clear)
            {
                if (_repathLeft <= 0f || (_waypoint - from).sqrMagnitude < 0.04f)
                {
                    _waypoint = FindWaypoint(from, from + toTarget);
                    _repathLeft = RepathInterval + Random.Range(0f, 0.1f);
                }

                direction = _waypoint - from;
            }

            Owner.SetDesiredVelocity(direction.normalized * Data.moveSpeed);
        }

        private void OnDestroy()
        {
            AudioManager.StopCue(_cue); // 蓄力中倒下
        }

        private void SetSwell(float factor)
        {
            if (_visual != null)
            {
                _visual.localScale = _visualScale * factor;
            }
        }

        private static bool IsClear(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            return Physics2D.CircleCast(from, CastRadius, delta.normalized, delta.magnitude,
                       GameLayers.Mask(GameLayers.Environment)).collider == null && Footing.IsLineSafe(from, to);
        }

        /// <summary>A* 找路，回傳路徑上最遠、且能直線走到的點。找不到完整路徑時走向最接近玩家的格子。</summary>
        internal static Vector2 FindWaypoint(Vector2 from, Vector2 to)
        {
            Vector2 ground;
            if (IsAtPitEdge(from) && TryStepBack(from, out ground))
            {
                return ground;
            }

            Vector2Int start = Vector2Int.RoundToInt(from / CellSize);
            Vector2Int goal = Vector2Int.RoundToInt(to / CellSize);
            var open = new List<Vector2Int> { start };
            var cost = new Dictionary<Vector2Int, float> { { start, 0f } };
            var parent = new Dictionary<Vector2Int, Vector2Int>();
            var closed = new HashSet<Vector2Int>();
            Vector2Int best = start;

            while (open.Count > 0 && closed.Count < MaxExpanded)
            {
                int index = 0;
                for (int i = 1; i < open.Count; i++)
                {
                    if (cost[open[i]] + Vector2Int.Distance(open[i], goal) <
                        cost[open[index]] + Vector2Int.Distance(open[index], goal))
                    {
                        index = i;
                    }
                }

                Vector2Int current = open[index];
                open.RemoveAt(index);
                if (!closed.Add(current))
                {
                    continue;
                }

                if (Vector2Int.Distance(current, goal) < Vector2Int.Distance(best, goal))
                {
                    best = current;
                }

                if (Vector2Int.Distance(current, goal) <= 1f)
                {
                    best = current;
                    break;
                }

                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        Vector2Int next = current + new Vector2Int(x, y);
                        if ((x == 0 && y == 0) || closed.Contains(next) || !IsWalkable(next))
                        {
                            continue;
                        }

                        // 斜走時兩側都要能走，避免卡在牆角
                        if (x != 0 && y != 0 &&
                            (!IsWalkable(current + new Vector2Int(x, 0)) || !IsWalkable(current + new Vector2Int(0, y))))
                        {
                            continue;
                        }

                        float nextCost = cost[current] + (x != 0 && y != 0 ? 1.414f : 1f);
                        float known;
                        if (!cost.TryGetValue(next, out known) || nextCost < known)
                        {
                            cost[next] = nextCost;
                            parent[next] = current;
                            open.Add(next);
                        }
                    }
                }
            }

            Vector2Int node = best;
            while (node != start)
            {
                Vector2 point = (Vector2)node * CellSize;
                if (IsClear(from, point))
                {
                    return point;
                }

                Vector2Int previous = parent[node];
                if (previous == start)
                {
                    return point;
                }

                node = previous;
            }

            return to;
        }

        private static bool IsAtPitEdge(Vector2 position)
        {
            return !Footing.IsSafe(position, PitEdge);
        }

        /// <summary>貼著洞邊時四周的格子大多不能走，先退到最近的完整地板再找路。</summary>
        private static bool TryStepBack(Vector2 from, out Vector2 ground)
        {
            Vector2Int center = Vector2Int.RoundToInt(from / CellSize);
            float nearest = float.MaxValue;
            ground = from;
            for (int x = -2; x <= 2; x++)
            {
                for (int y = -2; y <= 2; y++)
                {
                    Vector2 point = (Vector2)(center + new Vector2Int(x, y)) * CellSize;
                    float distance = (point - from).sqrMagnitude;
                    if (distance < nearest && IsWalkable(center + new Vector2Int(x, y)) && IsClear(from, point))
                    {
                        nearest = distance;
                        ground = point;
                    }
                }
            }

            return nearest < float.MaxValue;
        }

        private static bool IsWalkable(Vector2Int cell)
        {
            Vector2 point = (Vector2)cell * CellSize;
            return Physics2D.OverlapCircle(point, CastRadius, GameLayers.Mask(GameLayers.Environment)) == null &&
                   Footing.IsSafe(point, PitMargin);
        }
    }
}
