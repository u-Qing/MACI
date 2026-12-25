using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>第 1 關小 A 連環突觸：沿著玩家走過的位置放圈，往同一個方向走就躲得掉。</summary>
    public sealed class SynapseChain : BossSkill
    {
        private const float Interval = 0.35f;
        private const float Fuse = 0.9f;

        public override string Id
        {
            get { return "synapse_chain"; }
        }

        public override string Name
        {
            get { return "連環突觸"; }
        }

        public override string Hint
        {
            get { return "別回頭"; }
        }

        protected override IEnumerator Run()
        {
            int count = Weakened ? 2 : SecondPhase ? 6 : 4;
            var marks = new List<FloorMark>();
            float time = 0f;
            int fired = 0;
            while (fired < count)
            {
                if (marks.Count < count && time >= marks.Count * Interval)
                {
                    FloorMark circle = Scope.Keep(FloorMark.Circle(PlayerPosition, 1.4f));
                    circle.Decorate("neuro_synapse_mark", 1f, 60f);
                    marks.Add(circle);
                    SkillMedia.Play("synapse_place", Sfx.Hover);
                }

                for (int i = fired; i < marks.Count; i++)
                {
                    float age = time - i * Interval;
                    if (age < Fuse)
                    {
                        marks[i].Warn(age / Fuse);
                    }
                    else if (i == fired)
                    {
                        Strike(marks[i], 10);
                        SkillFx.Play("neuro_synapse_hit", marks[i].Area.Center, 0.34f);
                        SkillMedia.Play("synapse_shock", Sfx.Hit);
                        fired++;
                    }
                }

                yield return null;
                time += Dt;
            }
        }
    }

    /// <summary>第 1 關小 B 梯度下降：滑行三次，一次比一次短。</summary>
    public sealed class GradientDescent : BossSkill
    {
        private const float Slide = 0.4f;
        private static readonly float[] Steps = { 7f, 3.5f, 1.75f };

        public override string Id
        {
            get { return "gradient_descent"; }
        }

        public override string Name
        {
            get { return "梯度下降"; }
        }

        public override string Hint
        {
            get { return "步伐會越來越短"; }
        }

        protected override IEnumerator Run()
        {
            int count = Weakened ? 2 : Steps.Length;
            for (int i = 0; i < count; i++)
            {
                Vector2 goal = Runner.ClampBoss(BossPosition + ToPlayer * Steps[i]);
                FloorMark mark = Scope.Keep(FloorMark.Circle(goal, 2f));
                mark.Decorate("neuro_descent_mark");
                yield return WarnGround(0.9f - Slide, mark);
                SkillMedia.Cue("slide", Sfx.Dodge, Slide);
                for (float t = 0f; t < Slide; t += Dt)
                {
                    mark.Warn(1f - (Slide - t) * 0.5f);
                    // 每幀依剩下的距離與時間算速度，剛好在時間到時停在落點
                    Runner.Velocity = (goal - BossPosition) / Mathf.Max(0.05f, Slide - t);
                    yield return null;
                }

                Runner.Velocity = Vector2.zero;
                Strike(mark, 12);
                SkillFx.Play("neuro_descent_hit", mark.Area.Center, 0.36f);
                SkillMedia.Play("slide_stop", Sfx.Shockwave);
                if (SecondPhase && i == count - 1)
                {
                    Burst(BossPosition, 8, 7f, 12, Random.Range(0f, 45f));
                }

                yield return Wait(0.15f);
            }
        }
    }

    /// <summary>第 1 關大技能 反向傳播：電流沿節點之間的線跑一圈，停一下，再原路跑回來。打掉全部節點就中止。</summary>
    public sealed class Backpropagation : BossSkill
    {
        private const float Radius = 4f;
        private const float HeadRadius = 0.75f;
        private const float HeadSpeed = 17.3f; // 三角形一圈 20.8 單位跑 1.2 秒

        private readonly List<SkillTarget> _nodes = new List<SkillTarget>();
        private readonly List<int> _edges = new List<int>();
        private readonly List<BeamLine> _lines = new List<BeamLine>();
        private readonly List<Vector2> _spots = new List<Vector2>();
        private SkillFx _pulse;
        private bool _drawn;

        public override string Id
        {
            get { return "backpropagation"; }
        }

        public override string Name
        {
            get { return "反向傳播"; }
        }

        public override string Hint
        {
            get { return "電流會原路跑回來"; }
        }

        private bool AllBroken
        {
            get { return _nodes.TrueForAll(node => node == null || !node.IsAlive); }
        }

        protected override IEnumerator Run()
        {
            int count = SecondPhase ? 4 : 3;
            Vector2 center = PlayerPosition;
            float start = Random.Range(0f, 360f);
            var color = new Color(1f, 0.45f, 0.85f, 1f);
            for (int i = 0; i < count; i++)
            {
                Vector2 spot = Steering.ClampToWall(center, center + VectorUtil.Rotate(Vector2.right, start + 360f * i / count) * Radius);
                _spots.Add(spot);
                SkillTarget node = Scope.Keep(SkillTarget.Create("BackpropNode", spot, 0.45f, 30, SkillMedia.Picture("node"), color));
                node.Broken += broken =>
                {
                    SkillFx.Play("neuro_node_broken", broken.Position, 0.8f);
                    SkillFx.Play("neuro_synapse_hit", broken.Position, 0.34f, 0f, 0.7f);
                };
                _nodes.Add(node);
                _edges.Add(i);
                _edges.Add((i + 1) % count);
            }

            if (count == 4)
            {
                _edges.AddRange(new[] { 0, 2, 1, 3 });
            }

            for (int i = 0; i < _edges.Count; i += 2)
            {
                BeamLine line = Scope.Keep(BeamLine.Create("BackpropLine", 3));
                _drawn = line.Wear("neuro_link");
                _lines.Add(line);
            }

            SkillMedia.Cue("backprop_start", Sfx.Shield, 1f);
            for (float t = 0f; t < 1f; t += Dt)
            {
                DrawLines(0.25f + 0.35f * t, color);
                yield return null;
            }

            var path = new List<Vector2>();
            foreach (int edge in _edges)
            {
                path.Add(_spots[edge]);
            }

            BeamLine tail = Scope.Keep(BeamLine.Create("BackpropHead", 24));
            FloorMark head = Scope.Keep(FloorMark.Circle(path[0], HeadRadius));
            _pulse = Scope.Keep(SkillFx.Hold("neuro_pulse", path[0], 1f, SkillFx.Above));
            _pulse.Paint(Color.white, 0f);
            yield return Travel(path, head, tail, false, color);
            head.Dangerous = false;
            tail.Hide();
            for (float t = 0f; t < 0.8f && !AllBroken; t += Dt)
            {
                DrawLines(0.35f + 0.25f * Mathf.Sin(t * 30f), color);
                yield return null;
            }

            yield return Travel(path, head, tail, true, color);
            if (AllBroken)
            {
                NoticeUI.Show("反向傳播中斷", 1.2f);
                Runner.RequestStagger(1.5f);
            }
        }

        /// <summary>電流頭跑完整條路徑；碰到就受傷，每一趟最多一次。節點被打掉後，連到它的線不會傷人。</summary>
        private IEnumerator Travel(List<Vector2> path, FloorMark head, BeamLine tail, bool backwards, Color color)
        {
            float duration = BossSkillRules.Length(path) / HeadSpeed;
            bool hit = false;
            head.Dangerous = true;
            SkillMedia.Play(backwards ? "backprop_back" : "backprop_run", Sfx.Streak);
            Vector2 previous = BossSkillRules.Along(path, backwards ? 1f : 0f);
            for (float t = 0f; t < duration && !AllBroken; t += Dt)
            {
                float ratio = backwards ? 1f - t / duration : t / duration;
                Vector2 position = BossSkillRules.Along(path, ratio);
                bool live = EdgeAlive(path, ratio);
                head.MoveTo(position);
                head.Dangerous = live;
                head.Paint(Color.white, live && !_pulse.Ready ? 0.9f : 0f);
                _pulse.MoveTo(position);
                _pulse.Paint(Color.white, live ? 1f : 0f);
                if ((position - previous).sqrMagnitude > 0.0001f)
                {
                    _pulse.Turn(VectorUtil.Angle(position - previous));
                }

                if (live && Vector2.Distance(previous, position) < 2f)
                {
                    tail.Show(previous, position, 0.35f, _pulse.Ready ? Color.clear : Color.white);
                    if (!hit && EnemyTools.DistanceToSegment(PlayerPosition, previous, position) < HeadRadius)
                    {
                        hit = Hurt(12, DamageWay.Beam);
                    }
                }
                else
                {
                    tail.Hide();
                }

                previous = position;
                DrawLines(0.6f, color);
                yield return null;
            }

            head.Paint(Color.white, 0f);
            _pulse.Paint(Color.white, 0f);
        }

        private bool EdgeAlive(List<Vector2> path, float ratio)
        {
            float left = ratio * BossSkillRules.Length(path);
            for (int i = 0; i + 1 < path.Count; i += 2)
            {
                float length = Vector2.Distance(path[i], path[i + 1]);
                if (left <= length || i + 3 >= path.Count)
                {
                    return NodeAlive(_edges[i]) && NodeAlive(_edges[i + 1]);
                }

                left -= length;
            }

            return false;
        }

        private bool NodeAlive(int index)
        {
            return _nodes[index] != null && _nodes[index].IsAlive;
        }

        private void DrawLines(float alpha, Color color)
        {
            color = _drawn ? Color.white : color;
            color.a = _drawn ? Mathf.Clamp01(0.2f + alpha * 1.3f) : alpha; // 預告約 0.5，通電後 1
            for (int i = 0; i < _lines.Count; i++)
            {
                int a = _edges[i * 2];
                int b = _edges[i * 2 + 1];
                if (NodeAlive(a) && NodeAlive(b))
                {
                    _lines[i].Show(_spots[a], _spots[b], 0.1f, color);
                }
                else
                {
                    _lines[i].Hide();
                }
            }
        }
    }
}
