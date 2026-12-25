#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>ManualProbe 的 Boss 技能部分（TC-SKL2-01～08）：順序與時間用自然戰鬥，單招用 BossSkillRunner.Force。</summary>
    public sealed partial class ManualProbe
    {
        private sealed class Cast
        {
            public string Id;
            public bool Skill;
            public bool Weak;
            public float Start;
            public float End;
        }

        private readonly List<Cast> _casts = new List<Cast>();
        private readonly List<string> _orderNotes = new List<string>();
        private readonly List<string> _halfNotes = new List<string>();
        private readonly List<string> _partNotes = new List<string>();
        private BossController _boss;
        private BossSkillRunner _runner;
        private BossSkillSet _set;
        private BossSkill _watching;
        private string _sharedId = string.Empty;
        private float _begun;
        private bool _staggered;
        private bool _orderGood = true;
        private bool _halfGood = true;
        private bool _partGood = true;

        private IEnumerator BossSkills()
        {
            for (int level = 1; level <= 5; level++)
            {
                yield return Order(level);
                yield return Half(level);
            }

            Check("TC-SKL2-01", string.Join("；", _orderNotes.ToArray()), _orderGood);
            Check("TC-SKL2-02", string.Join("；", _halfNotes.ToArray()), _halfGood);
            Check("TC-SKL2-03", string.Join("；", _partNotes.ToArray()), _partGood);
            yield return Breaks();
            yield return Locks();
            yield return Halves();
            yield return Deleting();
            yield return Pushing();
        }

        // ---------------- 共用 ----------------

        private IEnumerator Enter(int level)
        {
            Script.Release();
            yield return Go("Level" + level);
            Player.Invulnerable = true;
            Area(SectorType.Boss).Activate();
            _boss = LevelManager.Instance.Boss;
            float limit = 8f;
            while (!_boss.IsActivated && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            _runner = _boss.GetComponent<BossSkillRunner>();
            _set = BossSkillSet.For(_boss.Data.id);
            Stand();
            _begun = Time.time;
            _casts.Clear();
            _watching = null;
            _sharedId = string.Empty;
        }

        /// <summary>玩家站到 Boss 旁邊 5.5 單位、沒有掩體的位置。</summary>
        private void Stand()
        {
            Vector2 center = _boss.transform.position;
            Vector2 best = center + Vector2.left * 3f;
            float far = 0f;
            Rect arena = AreaOf(Area(SectorType.Boss));
            for (int i = 0; i < 12; i++)
            {
                Vector2 spot = Steering.ClampToWall(center, center + VectorUtil.Rotate(Vector2.left, 30f * i) * 5.5f);
                float distance = arena.Contains(spot) ? Vector2.Distance(spot, center) : 0f;
                if (distance > far + 0.1f)
                {
                    far = distance;
                    best = spot;
                }
            }

            Player.Teleport(best);
        }

        /// <summary>每幀呼叫：記下 Boss 出了哪些招、什麼時候開始與結束。</summary>
        private void Observe()
        {
            BossSkill current = _runner.Current;
            if (current != _watching)
            {
                if (_watching != null && _casts.Count > 0)
                {
                    _casts[_casts.Count - 1].End = Time.time;
                }

                _watching = current;
                if (current != null)
                {
                    _casts.Add(new Cast { Id = current.Id, Skill = current.Name.Length > 0, Weak = current.Weakened, Start = Time.time, End = -1f });
                }
            }

            string shared = current == null ? _boss.CurrentAttackId : string.Empty;
            if (shared != _sharedId)
            {
                _sharedId = shared;
                if (shared.Length > 0)
                {
                    _casts.Add(new Cast { Id = shared, Start = Time.time, End = Time.time });
                }
            }
        }

        private List<Cast> Skills(int from)
        {
            return _casts.GetRange(from, _casts.Count - from).FindAll(cast => cast.Skill);
        }

        private bool Casted(string id, int from)
        {
            return Skills(from).Exists(cast => cast.Id == id);
        }

        /// <summary>等 Boss 不在硬直、也沒有在出招，再放指定的技能；先清掉場上的子彈。</summary>
        private IEnumerator Force(BossSkill skill, bool big)
        {
            float limit = 6f;
            while (_boss.StateName != "Active" && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            Player.Heal(999);
            _runner.Force(skill, big);
            BulletQuery.Purge(_boss.transform.position, 80f);
            yield return null;
        }

        private IEnumerator WaitStagger(float seconds)
        {
            _staggered = _boss.StateName == "Stagger";
            for (float left = seconds; left > 0f && !_staggered; left -= Time.deltaTime)
            {
                yield return null;
                _staggered = _boss.StateName == "Stagger";
            }
        }

        private static int Props
        {
            get { return FloorMark.Active.Count + SkillTarget.Active.Count; }
        }

        private static bool AnyLocked
        {
            get
            {
                for (int slot = 0; slot < SkillLock.Slots; slot++)
                {
                    if (SkillLock.IsLocked(slot))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private static void BreakTargets()
        {
            foreach (SkillTarget target in new List<SkillTarget>(SkillTarget.Active))
            {
                CombatSystem.ApplyDamage(target, 999);
            }
        }

        // ---------------- 順序、部位、半血與中斷（TC-SKL2-01～03）----------------

        private IEnumerator Order(int level)
        {
            yield return Enter(level);
            string a = _set.SmallA().Id;
            string b = _set.SmallB().Id;
            string big = _set.Big().Id;
            for (float left = 90f; left > 0f && (Skills(0).Count < 4 || _runner.IsRunning); left -= Time.deltaTime)
            {
                Observe();
                yield return null;
            }

            Observe();
            List<Cast> skills = Skills(0);
            bool order = skills.Count >= 4 && skills[0].Id == a && skills[1].Id == b && skills[2].Id == big && skills[3].Id == a;
            float first = skills.Count > 0 ? skills[0].Start - _begun : -1f;
            float shortest = 99f;
            bool between = true;
            for (int i = 1; i < skills.Count && i < 4; i++)
            {
                shortest = Mathf.Min(shortest, skills[i].Start - skills[i - 1].End);
                int from = _casts.IndexOf(skills[i - 1]);
                int to = _casts.IndexOf(skills[i]);
                between &= to - from > 1;
            }

            bool good = order && between && first >= 3.8f && first <= 7f && shortest >= 3.8f;
            _orderGood &= good;
            _orderNotes.Add("第 " + level + " 關 " + (good ? "正確" : "不正確") + "：第一個技能 " + first.ToString("F1") + " 秒，順序小A小B大小A " + order +
                            "，最短間隔 " + shortest.ToString("F1") + " 秒，中間有普攻 " + between);

            // 破壞左右部位：小技能變弱但還會出現，大技能不變弱
            foreach (BodyPart part in _boss.Parts)
            {
                CombatSystem.ApplyDamage(part, 9999);
            }

            int mark = _casts.Count;
            for (float left = 75f; left > 0f && !(Casted(a, mark) && Casted(b, mark) && Casted(big, mark)); left -= Time.deltaTime)
            {
                Observe();
                yield return null;
            }

            List<Cast> weak = Skills(mark);
            bool small = Casted(a, mark) && Casted(b, mark) && weak.TrueForAll(cast => cast.Weak == (cast.Id == a || cast.Id == b));
            int spirals = 0;
            var phases = Get<BossPhaseData[]>(_boss, "phases");
            var spiralIds = new List<string>();
            foreach (BossPhaseData phase in phases)
            {
                foreach (BossAttackData attack in phase.attacks)
                {
                    if (attack != null && attack.pattern == BossAttackPattern.Spiral)
                    {
                        spiralIds.Add(attack.id);
                    }
                }
            }

            foreach (Cast cast in _casts)
            {
                spirals += !cast.Skill && spiralIds.Contains(cast.Id) ? 1 : 0;
            }

            bool parts = small && (level == 5 || spirals == 0);
            _partGood &= parts;
            _partNotes.Add("第 " + level + " 關 " + (parts ? "正確" : "不正確") + "：部位壞了之後小A、小B 仍出現而且變弱 " + small + "，螺旋彈幕 " + spirals + " 次");
        }

        private IEnumerator Half(int level)
        {
            // 小 A 之後打到半血：照順序是小 B，要改出大技能
            yield return Enter(level);
            string a = _set.SmallA().Id;
            string big = _set.Big().Id;
            for (float left = 30f; left > 0f && !(Casted(a, 0) && !_runner.IsRunning); left -= Time.deltaTime)
            {
                Observe();
                yield return null;
            }

            int mark = _casts.Count;
            CombatSystem.ApplyDamage(_boss, _boss.Hp - Mathf.FloorToInt(_boss.MaxHp * 0.49f));
            float start = Time.time;
            for (float left = 12f; left > 0f && Skills(mark).Count == 0; left -= Time.deltaTime)
            {
                Observe();
                yield return null;
            }

            List<Cast> next = Skills(mark);
            float wait = Time.time - start;
            bool jumped = next.Count > 0 && next[0].Id == big && wait <= 4f; // 正在出的普攻要先打完

            // 三個技能各中斷一次，場上不能留東西
            var makers = new[] { _set.SmallA, _set.SmallB, _set.Big };
            var left3 = new List<string>();
            bool clean = true;
            for (int i = 0; i < makers.Length; i++)
            {
                Player.GetComponent<PlayerSkillController>().DebugUnlockAll = true;
                BossSkill skill = makers[i]();
                Stand();
                yield return Force(skill, i == 2);
                if (skill is RansomLock)
                {
                    for (float limit = 5f; limit > 0f && !AnyLocked; limit -= Time.deltaTime)
                    {
                        yield return null;
                    }

                    yield return new WaitForSeconds(0.3f);
                }
                else
                {
                    yield return new WaitForSeconds(0.75f);
                }

                int during = Props;
                bool active = _runner.IsRunning || during > 0;
                _boss.StaggerFor(0.6f);
                yield return Frames(3);
                bool ended = active && !_runner.IsRunning && Props == 0 && !AnyLocked;
                clean &= ended;
                left3.Add(skill.Name + " " + during + "→" + Props + (ended ? string.Empty : "（沒有清掉）"));
                yield return new WaitForSeconds(0.7f);
            }

            _halfGood &= jumped && clean;
            _halfNotes.Add("第 " + level + " 關 " + (jumped && clean ? "正確" : "不正確") + "：半血後 " + wait.ToString("F1") + " 秒出「" +
                           (next.Count > 0 ? next[0].Id : "沒有") + "」；中斷時場上物件 " + string.Join("、", left3.ToArray()));
        }

        // ---------------- 破解獎勵（TC-SKL2-04）----------------

        private IEnumerator Breaks()
        {
            // 反向傳播：打掉三個節點
            yield return Enter(1);
            yield return Force(new Backpropagation(), true);
            yield return new WaitForSeconds(1.3f);
            int nodes = SkillTarget.Active.Count;
            BreakTargets();
            yield return WaitStagger(2f);
            bool node = nodes == 3 && _staggered;

            // 共識投票：打倒投對的分身沒有用，打倒投錯的就中止
            yield return Enter(3);
            yield return Force(new ConsensusVote(), true);
            yield return new WaitForSeconds(0.4f);
            Decoy liar;
            Decoy honest;
            bool read = ReadVotes(out liar, out honest);
            bool vote = false;
            bool wrong = false;
            if (read)
            {
                CombatSystem.ApplyDamage(honest, 9999);
                yield return WaitStagger(0.5f);
                wrong = !_staggered;
                CombatSystem.ApplyDamage(liar, 9999);
                yield return WaitStagger(1.5f);
                vote = _staggered;
            }

            // 事件視界：沒餵子彈會硬直，餵 8 發不會
            yield return Enter(4);
            var hole = new bool[2];
            for (int i = 0; i < 2; i++)
            {
                Stand();
                yield return Force(new EventHorizon(), true);
                yield return new WaitForSeconds(1.2f);
                Vector2 center = Hole();
                for (int k = 0; i == 1 && k < 8; k++)
                {
                    Vector2 direction = VectorUtil.Rotate(Vector2.right, 45f * k);
                    PoolRegistry.FireProjectile(_boss.BulletPrefab, center + direction * 1.5f, direction, 0.5f, 1, 2f, _boss.transform);
                }

                for (float left = 8f; left > 0f && _runner.IsRunning; left -= Time.deltaTime)
                {
                    yield return null;
                }

                yield return WaitStagger(0.8f);
                hole[i] = _staggered;
                yield return new WaitForSeconds(2f);
            }

            // 勒索加密的金鑰在 Locks 一起測
            yield return Enter(2);
            yield return LockOnce(true);
            int keys = SkillTarget.Active.Count;
            bool locked = AnyLocked;
            BreakTargets();
            yield return Frames(3);
            _keyUnlocks = locked && keys == 1 && !AnyLocked;
            yield return WaitStagger(1.5f);
            bool key = _keyUnlocks && _staggered;
            Check("TC-SKL2-04", "打掉 " + nodes + " 個節點硬直 " + node + "；打掉金鑰硬直 " + key + "；打倒投對的分身沒有反應 " + wrong + "、投錯的硬直 " + vote +
                                "；黑洞沒餵子彈硬直 " + hole[0] + "、餵 8 發不硬直 " + !hole[1],
                node && key && wrong && vote && hole[0] && !hole[1]);
        }

        /// <summary>和玩家一樣看牌子：三張牌子中圖不同的那一張，最靠近它的分身就是投錯票的。</summary>
        private static bool ReadVotes(out Decoy liar, out Decoy honest)
        {
            liar = null;
            honest = null;
            var signs = new List<SpriteRenderer>();
            foreach (SpriteRenderer sign in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (sign.name == "VoteSign" && sign.sortingOrder == 26)
                {
                    signs.Add(sign);
                }
            }

            var decoys = new List<Decoy>();
            foreach (Decoy decoy in FindObjectsByType<Decoy>(FindObjectsSortMode.None))
            {
                if (decoy.IsAlive)
                {
                    decoys.Add(decoy);
                }
            }

            if (signs.Count != 3 || decoys.Count != 2)
            {
                return false;
            }

            SpriteRenderer odd = signs.Find(sign => signs.FindAll(other => other.sprite == sign.sprite).Count == 1);
            if (odd == null)
            {
                return false;
            }

            Vector2 at = odd.transform.position;
            bool first = Vector2.Distance(decoys[0].transform.position, at) < Vector2.Distance(decoys[1].transform.position, at);
            liar = first ? decoys[0] : decoys[1];
            honest = first ? decoys[1] : decoys[0];
            return true;
        }

        private static Vector2 Hole()
        {
            foreach (FloorMark mark in FloorMark.Active)
            {
                if (!mark.Area.IsBox && Near(mark.Area.Outer, 3.5f, 0.01f))
                {
                    return mark.Area.Center;
                }
            }

            return Vector2.zero;
        }

        // ---------------- 技能鎖定（TC-SKL2-05）----------------

        private bool _keyUnlocks;

        /// <summary>站著讓波掃到，直到有技能被鎖住。</summary>
        private IEnumerator LockOnce(bool stand)
        {
            Player.GetComponent<PlayerSkillController>().DebugUnlockAll = true;
            if (stand)
            {
                Stand();
            }

            yield return Force(new RansomLock(), true);
            for (float limit = 6f; limit > 0f && !AnyLocked; limit -= Time.deltaTime)
            {
                yield return null;
            }

            yield return null;
        }

        private IEnumerator Locks()
        {
            // 逾時：8 秒後解開並扣 5 核心
            yield return Enter(2);
            ResourceSystem.Instance.AddRunCores(10);
            yield return LockOnce(true);
            bool locked = AnyLocked;
            int cores = ResourceSystem.Instance.RunCores;
            float start = Time.time;
            while (AnyLocked && Time.time - start < 12f)
            {
                yield return null;
            }

            float seconds = Time.time - start;
            yield return null;
            int paid = cores - ResourceSystem.Instance.RunCores;
            bool timeout = locked && Near(seconds, 8f, 0.6f) && paid == 5;

            // 過關
            yield return LockOnce(true);
            locked = AnyLocked;
            CombatSystem.ApplyDamage(_boss, 99999);
            yield return Frames(5);
            bool win = locked && !AnyLocked;
            yield return WaitState(GameState.Victory);

            // 死亡
            yield return Enter(2);
            yield return LockOnce(true);
            locked = AnyLocked;
            Player.Invulnerable = false;
            for (float limit = 5f; Player.IsAlive && limit > 0f; limit -= Time.unscaledDeltaTime)
            {
                CombatSystem.ApplyDamage(Player, 9999);
                yield return null;
            }

            yield return Frames(5);
            bool death = locked && !AnyLocked;
            yield return WaitState(GameState.GameOver);

            // 還鎖著時重試
            yield return Enter(2);
            yield return LockOnce(true);
            locked = AnyLocked;
            SceneLoader.ReloadCurrent();
            yield return WaitScene("Level2");
            yield return Frames(3);
            bool retry = locked && !AnyLocked;
            Check("TC-SKL2-05", "打掉金鑰解開 " + _keyUnlocks + "；逾時 " + seconds.ToString("F1") + " 秒解開、扣 " + paid + " 核心 " + timeout + "；過關解開 " + win +
                                "；死亡解開 " + death + "；重試解開 " + retry,
                _keyUnlocks && timeout && win && death && retry);
        }

        // ---------------- 疊加態（TC-SKL2-06）----------------

        private IEnumerator Halves()
        {
            yield return Enter(4);
            var lost = new int[3]; // 準星在自己這一半、在另一半、在圓外
            for (int i = 0; i < 3; i++)
            {
                Stand();
                yield return Force(new Superposition(), false);
                FloorMark half = null;
                foreach (FloorMark mark in FloorMark.Active)
                {
                    if (half == null && Near(mark.Area.Arc, 180f, 0.1f))
                    {
                        half = mark;
                    }
                }

                if (half == null)
                {
                    lost[i] = -1;
                    continue;
                }

                Vector2 center = half.Area.Center;
                Vector2 side = VectorUtil.Rotate(Vector2.right, half.Area.Angle);
                Player.Teleport(center + side * 0.8f);
                Script.Aim = center + side * (i == 0 ? 2f : i == 1 ? -2f : 12f);
                yield return new WaitForSeconds(0.2f);
                Player.Invulnerable = false;
                int hp = Player.Hp;
                while (_runner.IsRunning)
                {
                    yield return null;
                }

                lost[i] = hp - Player.Hp;
                Player.Invulnerable = true;
            }

            Script.Release();
            Script.Aim = null;
            Check("TC-SKL2-06", "站著不動，準星在自己這一半扣 " + lost[0] + "、在另一半扣 " + lost[1] + "、在圓外扣 " + lost[2],
                lost[0] == 0 && lost[1] == 12 && lost[2] == 12);
        }

        // ---------------- rm -rf /（TC-SKL2-07）----------------

        private readonly List<int> _deleted = new List<int>();

        private void ReadCells()
        {
            _deleted.Clear();
            for (int i = 0; i < 6; i++)
            {
                Vector2 center = BossSkillRules.Cell(_runner.Arena, 3, 2, i).center;
                foreach (FloorMark mark in FloorMark.Active)
                {
                    if (mark.Area.IsBox && mark.Dangerous && Vector2.Distance(mark.Area.Center, center) < 0.1f)
                    {
                        _deleted.Add(i);
                        break;
                    }
                }
            }
        }

        private IEnumerator Deleting()
        {
            yield return Enter(5);
            var notes = new List<string>();
            bool good = true;
            for (int phase = 0; phase < 2; phase++)
            {
                if (phase == 1)
                {
                    CombatSystem.ApplyDamage(_boss, _boss.Hp - Mathf.FloorToInt(_boss.MaxHp * 0.45f));
                    yield return new WaitForSeconds(1f);
                }

                Stand();
                yield return Force(new RemoveAll(), true);
                yield return null;
                ReadCells();
                bool escape = BossSkillRules.HasEscape(_deleted, 3, 2);
                int safeCell = 0;
                while (_deleted.Contains(safeCell) && safeCell < 5)
                {
                    safeCell++;
                }

                bool counts = _deleted.Count == (phase == 0 ? 3 : 4);
                yield return new WaitForSeconds(3.8f); // 預告 3.5 秒
                bool attacks = false;
                bool burned = false;
                bool safeBurned = false;
                Player.Invulnerable = false;
                for (int step = 0; step < 2 && _deleted.Count > 0; step++)
                {
                    Player.Teleport(BossSkillRules.Cell(_runner.Arena, 3, 2, step == 0 ? _deleted[0] : safeCell).center);
                    yield return new WaitForFixedUpdate();
                    CombatSystem.LastHit = default(DamageSource);
                    for (float t = 0f; t < 1.7f; t += Time.deltaTime)
                    {
                        Player.Heal(999);
                        bool zone = CombatSystem.LastHit.Way == DamageWay.Zone && CombatSystem.LastHit.Id == _boss.Data.id;
                        burned |= step == 0 && zone;
                        safeBurned |= step == 1 && zone;
                        attacks |= _boss.CurrentAttackId.Length > 0;
                        yield return null;
                    }
                }

                Player.Invulnerable = true;
                good &= escape && counts && attacks && burned && !safeBurned;
                notes.Add("第 " + (phase + 1) + " 階段刪除 " + _deleted.Count + " 格、旁邊都有安全格 " + escape + "、刪除期間 Boss 繼續出招 " + attacks +
                          "、站在紅格受傷 " + burned + "、安全格不受傷 " + !safeBurned);
                yield return new WaitForSeconds(2f);
            }

            Check("TC-SKL2-07", string.Join("；", notes.ToArray()), good);
        }

        // ---------------- 斥力場與黑洞（TC-SKL2-08）----------------

        private void PlaceBoss(Vector2 position)
        {
            _boss.transform.position = new Vector3(position.x, position.y, _boss.transform.position.z);
            _boss.GetComponent<Rigidbody2D>().position = position;
        }

        private IEnumerator Pushing()
        {
            yield return Enter(4);
            Rect arena = _runner.Arena;
            List<WallSpot> spots = FindWalls(arena, 0.4f, 3f, 2.6f, 6);
            int stayed = 0;
            float pushed = 0f;
            foreach (WallSpot spot in spots)
            {
                yield return Force(new RepulsionField(), false);
                PlaceBoss(spot.From - spot.Direction * 2.6f);
                _runner.Force(new RepulsionField(), false); // 範圍以 Boss 的新位置重畫
                Player.Teleport(spot.From);
                for (float limit = 3f; limit > 0f && _runner.IsRunning; limit -= Time.deltaTime)
                {
                    yield return null;
                }

                yield return new WaitForSeconds(0.15f);
                stayed += StayedOutside(spot.From) ? 1 : 0;
                pushed = Mathf.Max(pushed, Vector2.Distance(spot.From, Player.transform.position));
            }

            // 黑洞：看不到黑洞時不會被拉，看得到時會
            float hidden = -1f;
            float open = -1f;
            for (int attempt = 0; attempt < 6 && (hidden < 0f || open < 0f); attempt++)
            {
                Vector2 corner = new Vector2(Mathf.Lerp(arena.xMin + 2f, arena.xMax - 2f, attempt % 3 / 2f), attempt < 3 ? arena.yMin + 2f : arena.yMax - 2f);
                Player.Teleport(SpawnPlanner.FindFreePosition(corner, 0.5f, new List<Vector2>(), SpawnPlanner.BlockingMask));
                yield return Force(new EventHorizon(), true);
                yield return new WaitForSeconds(1f);
                Vector2 hole = Hole();
                Vector2 cover = Vector2.zero;
                Vector2 clear = Vector2.zero;
                bool hasCover = false;
                bool hasClear = false;
                for (int i = 0; i < 24 * 9; i++)
                {
                    Vector2 spot = hole + VectorUtil.Rotate(Vector2.right, 15f * (i % 24)) * (2.4f + 0.5f * (i / 24));
                    if (!arena.Contains(spot) || !Free(spot, 0.5f))
                    {
                        continue;
                    }

                    bool sees = EnemyAim.HasLineOfSight(spot, hole);
                    if (!sees && !hasCover)
                    {
                        hasCover = true;
                        cover = spot;
                    }
                    else if (sees && Vector2.Distance(spot, hole) > 4.5f && !hasClear)
                    {
                        hasClear = true;
                        clear = spot;
                    }
                }

                if (hasCover && hasClear)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 from = i == 0 ? cover : clear;
                        Player.Teleport(from);
                        yield return new WaitForSeconds(0.8f);
                        float moved = Vector2.Distance(from, Player.transform.position);
                        hidden = i == 0 ? moved : hidden;
                        open = i == 1 ? moved : open;
                    }
                }

                _runner.Cancel();
                yield return null;
            }

            Check("TC-SKL2-08", "斥力場推向牆與掩體 " + spots.Count + " 次，" + stayed + " 次停在外面，最遠推 " + pushed.ToString("F1") + "；黑洞 0.8 秒內，掩體後移動 " +
                                hidden.ToString("F2") + "、沒有遮擋移動 " + open.ToString("F2"),
                spots.Count >= 4 && stayed == spots.Count && pushed > 0.3f && hidden >= 0f && hidden < 0.1f && open > 1.2f);
        }
    }
}
#endif
