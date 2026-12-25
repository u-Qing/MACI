using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>第 3 關小 A 偽造訊息：本體和分身一起射，只有本體的子彈是真的。</summary>
    public sealed class ForgedMessage : BossSkill
    {
        public override string Id
        {
            get { return "forged_message"; }
        }

        public override string Name
        {
            get { return "偽造訊息"; }
        }

        public override string Hint
        {
            get { return "半透明的是假的"; }
        }

        protected override IEnumerator Run()
        {
            List<Decoy> decoys = Runner.TwoDecoys(Scope, 5f);
            SkillMedia.Cue("forge_start", Sfx.Shield, 0.8f);
            yield return Wait(0.8f);
            int rounds = SecondPhase ? 3 : 2;
            for (int i = 0; i < rounds; i++)
            {
                Fan(BossPosition, Weakened ? 3 : 5, true);
                foreach (Decoy decoy in decoys)
                {
                    if (decoy != null && decoy.IsAlive)
                    {
                        Fan(decoy.transform.position, 5, false);
                    }
                }

                SkillMedia.Play("forge_shoot", Sfx.Shoot);
                yield return Wait(0.7f);
            }
        }

        private void Fan(Vector2 from, int count, bool real)
        {
            Vector2 aim = PlayerPosition - from;
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = VectorUtil.Rotate(aim, -30f + 60f * i / (count - 1)).normalized;
                if (real)
                {
                    BulletMotion.Skin(Fire(from, direction, 8f, 12), "byz_bullet");
                    continue;
                }

                // 傷害 0：打到玩家只會消失
                Projectile fake = PoolRegistry.FireProjectile(Runner.Boss.BulletPrefab, from, direction, 8f * ThreatLevel.BulletSpeed,
                    0, 5f, Runner.transform);
                if (!BulletMotion.Skin(fake, "byz_bullet_fake")) // 圖本身就是半透明虛線
                {
                    BulletMotion.Tint(fake, new Color(0.75f, 0.8f, 1f, 0.35f));
                }
            }
        }
    }

    /// <summary>第 3 關小 B 分叉鏈：光束前進 6 單位後分成兩條，站在中間最安全。</summary>
    public sealed class ForkedChain : BossSkill
    {
        private const float Trunk = 6f;
        private const float Branch = 9f;
        private const float Spread = 25f;
        private const float HalfWidth = 0.35f;
        private const float PlayerRadius = 0.35f;
        private const float LockTime = 0.3f;

        private readonly List<Vector2> _segments = new List<Vector2>();
        private readonly List<BeamLine> _lines = new List<BeamLine>();

        public override string Id
        {
            get { return "forked_chain"; }
        }

        public override string Name
        {
            get { return "分叉鏈"; }
        }

        public override string Hint
        {
            get { return "站在分支中間"; }
        }

        protected override IEnumerator Run()
        {
            Vector2 direction = ToPlayer;
            const float warn = 0.9f;
            SkillMedia.Cue("fork_charge", Sfx.Shield, warn);
            for (float t = 0f; t < warn; t += Dt)
            {
                bool locked = warn - t <= LockTime;
                if (!locked)
                {
                    direction = ToPlayer;
                    Build(direction);
                }

                Draw(0.08f, new Color(1f, 0.4f, 0.75f, locked ? 0.85f : 0.4f));
                yield return null;
            }

            SkillMedia.Play("fork_fire", Sfx.Shockwave);
            bool drawn = false;
            foreach (BeamLine line in _lines)
            {
                drawn = line.Wear("byz_beam", true, 0.9f);
            }

            if (_segments.Count > 2)
            {
                SkillFx.Play("byz_beam_split", _segments[1], 0.35f, VectorUtil.Angle(direction));
            }

            bool hit = false;
            for (float t = 0f; t < 0.25f; t += Dt)
            {
                Draw(HalfWidth * 2f, new Color(1f, drawn ? 1f : 0.85f, drawn ? 1f : 0.95f, 1f - t * 2.5f));
                for (int i = 0; i + 1 < _segments.Count && !hit; i += 2)
                {
                    if (EnemyTools.DistanceToSegment(PlayerPosition, _segments[i], _segments[i + 1]) < HalfWidth + PlayerRadius)
                    {
                        hit = Hurt(14, DamageWay.Beam);
                    }
                }

                yield return null;
            }

            foreach (BeamLine line in _lines)
            {
                line.Hide();
            }

            yield return Wait(0.2f);
        }

        /// <summary>主幹與分支；碰到掩體就停，主幹被擋住時沒有分支。</summary>
        private void Build(Vector2 direction)
        {
            _segments.Clear();
            Vector2 origin = BossPosition;
            Vector2 fork;
            if (!Extend(origin, direction, Trunk, out fork) || Weakened)
            {
                return;
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 branch = VectorUtil.Rotate(direction, side * Spread);
                Vector2 end;
                if (!SecondPhase)
                {
                    Extend(fork, branch, Branch, out end);
                    continue;
                }

                if (Extend(fork, branch, Branch * 0.45f, out end))
                {
                    Vector2 tip;
                    Extend(end, VectorUtil.Rotate(branch, Spread), Branch * 0.6f, out tip);
                    Extend(end, VectorUtil.Rotate(branch, -Spread), Branch * 0.6f, out tip);
                }
            }
        }

        private bool Extend(Vector2 from, Vector2 direction, float length, out Vector2 end)
        {
            RaycastHit2D wall = Physics2D.Raycast(from, direction, length, 1 << GameLayers.Environment);
            end = wall.collider != null ? wall.point : from + direction * length;
            _segments.Add(from);
            _segments.Add(end);
            return wall.collider == null;
        }

        private void Draw(float width, Color color)
        {
            while (_lines.Count < _segments.Count / 2)
            {
                _lines.Add(Scope.Keep(BeamLine.Create("ForkedChain", 23)));
            }

            for (int i = 0; i < _lines.Count; i++)
            {
                if (i * 2 + 1 < _segments.Count)
                {
                    _lines[i].Show(_segments[i * 2], _segments[i * 2 + 1], width, color);
                }
                else
                {
                    _lines[i].Hide();
                }
            }
        }
    }

    /// <summary>第 3 關大技能 共識投票：三個身體舉牌，得兩票的區域會被轟炸；打倒投錯票的分身就中止。</summary>
    public sealed class ConsensusVote : BossSkill
    {
        private const float Countdown = 3f;

        private static readonly Color[] ZoneColors =
        {
            new Color(0.3f, 0.85f, 1f, 1f), new Color(1f, 0.82f, 0.29f, 1f), new Color(1f, 0.5f, 0.78f, 1f)
        };

        public override string Id
        {
            get { return "consensus_vote"; }
        }

        public override string Name
        {
            get { return "共識投票"; }
        }

        public override string Hint
        {
            get { return "兩票的那區會被轟炸"; }
        }

        protected override IEnumerator Run()
        {
            int rounds = SecondPhase ? 2 : 1;
            for (int i = 0; i < rounds; i++)
            {
                List<Decoy> decoys = Runner.TwoDecoys(Scope, Countdown + 2f);
                if (decoys.Count < 2)
                {
                    yield break;
                }

                int target = Random.Range(0, 3);
                int wrong = (target + Random.Range(1, 3)) % 3;
                int liar = Random.Range(0, 2);
                var zones = new FloorMark[3];
                for (int z = 0; z < 3; z++)
                {
                    Rect cell = BossSkillRules.Cell(Runner.Arena, 3, 1, z);
                    zones[z] = Scope.Keep(FloorMark.Box(cell.center, cell.size - Vector2.one * 0.2f, 0f));
                    zones[z].Paint(ZoneColors[z], 0.14f);
                    zones[z].Dangerous = z == target; // 只給自動玩家看，畫面上三區一樣亮
                    Scope.Keep(Sign(cell.center, z, -16, 2.4f));
                }

                SpriteRenderer own = Scope.Keep(Sign(BossPosition, target, 26, 1.1f));
                var signs = new SpriteRenderer[2];
                for (int d = 0; d < 2; d++)
                {
                    signs[d] = Scope.Keep(Sign(decoys[d].transform.position, d == liar ? wrong : target, 26, 1.1f));
                }

                SkillMedia.Play("vote_start", Sfx.Warning);
                float lift = SkillMedia.Picture("vote_0") != null ? 1.5f : 2.2f; // 牌子圖的軸心在下緣
                bool fuse = false;
                bool stopped = false;
                for (float t = 0f; t < Countdown && !stopped; t += Dt)
                {
                    own.transform.position = BossPosition + Vector2.up * lift;
                    for (int d = 0; d < 2; d++)
                    {
                        bool alive = decoys[d] != null && decoys[d].IsAlive;
                        signs[d].enabled = alive;
                        if (alive)
                        {
                            signs[d].transform.position = decoys[d].transform.position + Vector3.up * lift;
                        }
                    }

                    stopped = decoys[liar] == null || !decoys[liar].IsAlive;
                    if (!fuse && t >= Countdown - 1.2f)
                    {
                        fuse = true;
                        SkillMedia.Cue("vote_fuse", Sfx.Warning, Countdown - t);
                    }

                    float pulse = 0.12f + 0.06f * Mathf.Sin(t * (6f + t * 6f));
                    for (int z = 0; z < 3; z++)
                    {
                        zones[z].Paint(ZoneColors[z], pulse);
                    }

                    yield return null;
                }

                own.enabled = false;
                signs[0].enabled = false;
                signs[1].enabled = false;
                if (stopped)
                {
                    SkillMedia.StopCues();
                    NoticeUI.Show("找出偽造的一票，投票中止", 1.4f);
                    Runner.RequestStagger(1.5f);
                    yield break;
                }

                Strike(zones[target], 18);
                SkillMedia.Play("vote_strike", Sfx.PartBreak);
                foreach (FloorMark zone in zones)
                {
                    if (zone != zones[target])
                    {
                        zone.Paint(Color.white, 0f);
                    }
                }

                yield return Bomb(zones[target].Area);
            }
        }

        /// <summary>轟炸：五個爆炸相隔 0.07 秒，圖不超出這一區。</summary>
        private IEnumerator Bomb(FloorMark.Shape zone)
        {
            SkillFx floor = Scope.Keep(SkillFx.Hold("byz_zone", zone.Center, 1f, SkillFx.Floor));
            floor.Tile(zone.Size);
            float scale = Mathf.Min(1f, Mathf.Min(zone.Size.x, zone.Size.y) / 6.2f);
            Vector2 room = Vector2.Max(Vector2.zero, zone.Size * 0.5f - Vector2.one * (3f * scale));
            Vector2[] spots = { Vector2.zero, new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, -1f) };
            foreach (Vector2 spot in spots)
            {
                SkillFx.Play("byz_bomb", zone.Center + Vector2.Scale(spot, room), 0.5f, 0f, scale);
                yield return Wait(0.07f);
            }

            yield return Wait(0.25f);
            Object.Destroy(floor.gameObject);
        }

        /// <summary>牌子：顏色與形狀都不同，不靠顏色也分得出來。</summary>
        private static SpriteRenderer Sign(Vector2 position, int zone, int order, float size)
        {
            var go = new GameObject("VoteSign");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            Sprite picture = SkillMedia.Picture("vote_" + zone);
            renderer.sprite = picture != null ? picture
                : zone == 0 ? ShapeSprites.Circle : zone == 1 ? ShapeSprites.Box : ShapeSprites.Sector(0f, 60f);
            renderer.color = picture != null ? Color.white : ZoneColors[zone];
            renderer.sortingOrder = order;
            go.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, renderer.sprite.bounds.size.x));
            return renderer;
        }
    }
}
