using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>第 5 關小 A kill -9：鎖定框跟著玩家，停住 0.4 秒後打擊。框一停就閃避。</summary>
    public sealed class KillNine : BossSkill
    {
        private const float Follow = 0.8f;
        private const float Hold = 0.4f;

        public override string Id
        {
            get { return "kill_9"; }
        }

        public override string Name
        {
            get { return "kill -9"; }
        }

        public override string Hint
        {
            get { return "框停住就閃避"; }
        }

        protected override IEnumerator Run()
        {
            int count = Weakened ? 2 : SecondPhase ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                FloorMark mark = Scope.Keep(FloorMark.Circle(PlayerPosition, 1.6f));
                mark.Dangerous = false;
                SkillMedia.Play("kill_lock", Sfx.Hover);
                for (float t = 0f; t < Follow; t += Dt)
                {
                    mark.MoveTo(PlayerPosition);
                    mark.Paint(FloorMark.Danger, 0.2f);
                    yield return null;
                }

                mark.Dangerous = true;
                SkillMedia.Play("kill_hold", Sfx.Warning);
                for (float t = 0f; t < Hold; t += Dt)
                {
                    mark.Paint(FloorMark.Danger, 0.65f);
                    yield return null;
                }

                Strike(mark, 14);
                SkillMedia.Play("kill_strike", Sfx.Shockwave);
            }

            yield return Wait(0.3f);
        }
    }

    /// <summary>第 5 關小 B fork 炸彈：慢速大子彈，每 0.8 秒一分為二，趁還沒分裂打掉它。</summary>
    public sealed class ForkBomb : BossSkill
    {
        private const float Speed = 3f;
        private const float SplitTime = 0.8f;
        private const float Life = 4f;

        private readonly List<SkillTarget> _bombs = new List<SkillTarget>();

        public override string Id
        {
            get { return "fork_bomb"; }
        }

        public override string Name
        {
            get { return "fork 炸彈"; }
        }

        public override string Hint
        {
            get { return "趁還沒分裂打掉它"; }
        }

        protected override IEnumerator Run()
        {
            yield return Wait(0.5f);
            int first = SecondPhase ? 2 : 1;
            for (int i = 0; i < first; i++)
            {
                float angle = first == 1 ? 0f : -25f + 50f * i;
                Launch(BossPosition, VectorUtil.Rotate(ToPlayer, angle), 0);
            }

            int splits = Weakened ? 2 : 3;
            int done = 0;
            SkillMedia.Play("fork_launch", Sfx.Shoot);
            for (float t = 0f; t < Life && _bombs.Count > 0; t += Dt)
            {
                if (done < splits && t >= SplitTime * (done + 1))
                {
                    done++;
                    Split(done);
                }

                for (int i = _bombs.Count - 1; i >= 0; i--)
                {
                    SkillTarget bomb = _bombs[i];
                    if (bomb == null || !bomb.IsAlive)
                    {
                        _bombs.RemoveAt(i);
                        continue;
                    }

                    if (Vector2.Distance(bomb.Position, PlayerPosition) < bomb.Radius + 0.35f)
                    {
                        Hurt(10, DamageWay.Bullet);
                        bomb.Remove();
                    }
                    else if (Physics2D.OverlapCircle(bomb.Position, 0.1f, 1 << GameLayers.Environment) != null)
                    {
                        bomb.Remove();
                    }
                }

                yield return null;
            }
        }

        private void Split(int generation)
        {
            foreach (SkillTarget bomb in _bombs.ToArray())
            {
                if (bomb == null || !bomb.IsAlive)
                {
                    continue;
                }

                Vector2 aim = VectorUtil.SafeNormalize(PlayerPosition - bomb.Position, bomb.Velocity);
                Launch(bomb.Position, VectorUtil.Rotate(aim, 32f), generation);
                Launch(bomb.Position, VectorUtil.Rotate(aim, -32f), generation);
                _bombs.Remove(bomb);
                bomb.Remove();
            }

            SkillMedia.Play("fork_split", Sfx.Hover);
        }

        private void Launch(Vector2 from, Vector2 direction, int generation)
        {
            SkillTarget bomb = Scope.Keep(SkillTarget.Create("ForkBomb", from, 0.55f - 0.08f * generation, 20,
                SkillMedia.Picture("fork_bomb"), new Color(1f, 0.62f, 0.2f, 1f)));
            bomb.CountsAsBullet = true;
            bomb.Velocity = direction.normalized * (Speed * ThreatLevel.BulletSpeed);
            _bombs.Add(bomb);
        }
    }

    /// <summary>第 5 關大技能 rm -rf /：地板切成 6 格，刪掉其中幾格；跑到受保護的格子繼續戰鬥。</summary>
    public sealed class RemoveAll : BossSkill
    {
        private const int Columns = 3;
        private const int Rows = 2;
        private const float Warning = 3.5f;
        private const float Deleted = 5f;

        // 四名角色的代表色，標示受保護的格子
        private static readonly Color[] Protected =
        {
            new Color(0.18f, 0.85f, 1f, 1f), new Color(0.78f, 0.61f, 1f, 1f), new Color(1f, 0.6f, 0.24f, 1f), new Color(1f, 0.35f, 0.47f, 1f)
        };

        public override string Id
        {
            get { return "rm_rf"; }
        }

        public override string Name
        {
            get { return "rm -rf /"; }
        }

        public override string Hint
        {
            get { return "跑到受保護的格子"; }
        }

        protected override IEnumerator Run()
        {
            Rect arena = Runner.Arena;
            List<int> cells = BossSkillRules.PickCells(Columns, Rows, SecondPhase ? 4 : 3, max => Random.Range(0, max));
            SkillScope floor = Runner.Linger(); // 刪除後的地板留在場上，Boss 繼續出招
            var marks = new List<FloorMark>();
            int shown = 0;
            for (int i = 0; i < Columns * Rows; i++)
            {
                Rect cell = BossSkillRules.Cell(arena, Columns, Rows, i);
                FloorMark mark = floor.Keep(FloorMark.Box(cell.center, cell.size - Vector2.one * 0.15f, 0f));
                if (cells.Contains(i))
                {
                    marks.Add(mark);
                    continue;
                }

                mark.Dangerous = false;
                mark.Paint(Protected[shown++ % Protected.Length], 0.16f);
            }

            SkillMedia.Play("rm_type", Sfx.Warning);
            BossSkillRunner runner = Runner;
            float scale = DamageScale;
            floor.Start(Delete(floor, runner, marks, scale));
            yield return Wait(Warning);
        }

        private static IEnumerator Delete(SkillScope scope, BossSkillRunner runner, List<FloorMark> marks, float scale)
        {
            for (float t = 0f; t < Warning; t += scope.Dt)
            {
                foreach (FloorMark mark in marks)
                {
                    mark.Warn(t / Warning);
                }

                yield return null;
            }

            SkillMedia.Play("rm_delete", Sfx.PartBreak);
            float tick = 0f;
            for (float t = 0f; t < Deleted; t += scope.Dt)
            {
                tick -= scope.Dt;
                foreach (FloorMark mark in marks)
                {
                    mark.Paint(new Color(0.25f, 0f, 0.03f, 1f), 0.8f);
                    if (tick <= 0f && Player != null && mark.Contains(PlayerPosition))
                    {
                        tick = 1f;
                        CombatSystem.ApplyDamage(Player, Mathf.Max(1, Mathf.RoundToInt(10 * scale)),
                            DamageSource.From(runner, DamageWay.Zone));
                    }
                }

                yield return null;
            }
        }
    }
}
