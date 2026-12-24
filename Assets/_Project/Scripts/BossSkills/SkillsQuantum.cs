using System.Collections;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>第 4 關小 A 疊加態：圓切成兩半，準星指著的那一半安全。</summary>
    public sealed class Superposition : BossSkill
    {
        private const float Warning = 1.1f;

        public override string Id
        {
            get { return "superposition"; }
        }

        public override string Name
        {
            get { return "疊加態"; }
        }

        public override string Hint
        {
            get { return "用準星看著你站的那一邊"; }
        }

        protected override IEnumerator Run()
        {
            float radius = Weakened ? 3.5f : 5f;
            int times = SecondPhase ? 2 : 1;
            float cut = Random.Range(0f, 180f);
            var safe = new Color(0.45f, 0.95f, 1f, 1f);
            for (int i = 0; i < times; i++)
            {
                Vector2 center = PlayerPosition;
                FloorMark a = Scope.Keep(FloorMark.Sector(center, 0f, radius, cut, 180f));
                FloorMark b = Scope.Keep(FloorMark.Sector(center, 0f, radius, cut + 180f, 180f));
                SkillMedia.Play("superposition", Sfx.Shield);
                for (float t = 0f; t < Warning; t += Dt)
                {
                    Observe(a, t / Warning, safe);
                    Observe(b, t / Warning, safe);
                    yield return null;
                }

                int standing = BossSkillRules.HalfOf(center, radius, cut, PlayerPosition);
                int observed = BossSkillRules.HalfOf(center, radius, cut, Aim);
                a.Dangerous = false;
                b.Dangerous = false;
                Collapse(a, observed == 0); // 被觀察的一半坍縮成安全
                Collapse(b, observed == 1);
                if (standing >= 0 && standing != observed)
                {
                    Hurt(12, DamageWay.Blast);
                }

                SkillMedia.Play("collapse", Sfx.Shockwave);
                cut += 90f;
                yield return Wait(0.35f);
            }
        }

        private static void Collapse(FloorMark half, bool observed)
        {
            if (observed)
            {
                Object.Destroy(half.gameObject);
            }
            else
            {
                FadeMark.Play(half);
            }
        }

        private static Vector2 Aim
        {
            get { return InputHandler.Instance != null ? InputHandler.Instance.AimWorld : PlayerPosition; }
        }

        /// <summary>即時顯示結果：準星在這一半時變成安全色。</summary>
        private static void Observe(FloorMark half, float progress, Color safe)
        {
            half.Dangerous = !half.Contains(Aim);
            if (half.Dangerous)
            {
                half.Warn(progress);
            }
            else
            {
                half.Paint(safe, 0.3f);
            }
        }
    }

    /// <summary>第 4 關小 B 糾纏彈：Boss 和對面的傳送門同時射擊，往旁邊走才躲得掉。</summary>
    public sealed class EntangledShots : BossSkill
    {
        public override string Id
        {
            get { return "entangled_shots"; }
        }

        public override string Name
        {
            get { return "糾纏彈"; }
        }

        public override string Hint
        {
            get { return "往旁邊走"; }
        }

        protected override IEnumerator Run()
        {
            Vector2 center = PlayerPosition;
            Vector2 away = center - BossPosition;
            float distance = Mathf.Clamp(away.magnitude, 4f, 9f);
            away = VectorUtil.SafeNormalize(away, Vector2.up);
            float[] angles = SecondPhase ? new[] { -60f, 60f } : new[] { 0f };
            var portals = new CircleMark[angles.Length];
            var spots = new Vector2[angles.Length];
            for (int i = 0; i < angles.Length; i++)
            {
                spots[i] = Steering.ClampToWall(center, center + VectorUtil.Rotate(away, angles[i]) * distance);
                portals[i] = Scope.Keep(CircleMark.Create("EntangledPortal", 21));
            }

            SkillMedia.Play("portal", Sfx.Portal);
            var color = new Color(0.7f, 0.6f, 1f, 0.95f);
            for (float t = 0f; t < 0.7f; t += Dt)
            {
                for (int i = 0; i < portals.Length; i++)
                {
                    portals[i].Show(spots[i], Mathf.Lerp(0.2f, 0.9f, t / 0.7f), color);
                }

                yield return null;
            }

            int shots = Weakened ? 3 : 5;
            for (int i = 0; i < shots; i++)
            {
                Fire(BossPosition, ToPlayer, 9f, 12);
                foreach (Vector2 spot in spots)
                {
                    Fire(spot, PlayerPosition - spot, 9f, 12);
                }

                SkillMedia.Play("entangled", Sfx.Shoot);
                yield return Wait(0.2f);
            }

            yield return Wait(0.2f);
        }
    }

    /// <summary>第 4 關大技能 事件視界：黑洞拉人、吃掉子彈，吃得越多最後爆得越多。</summary>
    public sealed class EventHorizon : BossSkill
    {
        private const float Life = 4f;
        private const float EatRadius = 3.5f;
        private const float CoreRadius = 1f;
        private const int Quiet = 6;

        public override string Id
        {
            get { return "event_horizon"; }
        }

        public override string Name
        {
            get { return "事件視界"; }
        }

        public override string Hint
        {
            get { return "別餵它子彈"; }
        }

        protected override IEnumerator Run()
        {
            var shield = Runner.GetComponentInChildren<ShieldBlocker>(true);
            if (shield != null)
            {
                shield.Suppress(Life + 2f);
            }

            float reach = SecondPhase ? 9f : 7f;
            float pull = SecondPhase ? 3f : 2.5f;
            Vector2 toBoss = BossPosition - PlayerPosition;
            float distance = Mathf.Max(4f, toBoss.magnitude * 0.5f);
            Vector2 hole = Steering.ClampToWall(PlayerPosition, PlayerPosition + VectorUtil.SafeNormalize(toBoss, Vector2.up) * distance);
            FloorMark core = Scope.Keep(FloorMark.Circle(hole, CoreRadius));
            FloorMark area = Scope.Keep(FloorMark.Circle(hole, EatRadius));
            CircleMark edge = Scope.Keep(CircleMark.Create("HorizonEdge", 2));
            area.Dangerous = false;
            SkillMedia.Play("horizon_start", Sfx.Warning);
            for (float t = 0f; t < 0.8f; t += Dt)
            {
                area.Paint(new Color(0.35f, 0.2f, 0.7f, 1f), 0.4f * t);
                core.Warn(t);
                edge.Show(hole, Mathf.Lerp(reach + 2f, reach, t / 0.8f), new Color(0.7f, 0.6f, 1f, 0.5f));
                yield return null;
            }

            int eaten = 0;
            float tick = 0f;
            float scan = 0f;
            for (float t = 0f; t < Life; t += Dt)
            {
                area.Paint(new Color(0.35f, 0.2f, 0.7f, 1f), 0.4f + 0.08f * Mathf.Sin(t * 9f));
                core.Paint(Color.black, 0.95f);
                edge.Show(hole, reach - Mathf.Repeat(t * 3f, 2f), new Color(0.7f, 0.6f, 1f, 0.4f));
                scan -= Dt;
                if (scan <= 0f)
                {
                    scan = 0.05f;
                    eaten += Eat(hole);
                }

                tick -= Dt;
                PullPlayer(hole, reach, pull);
                if (tick <= 0f && core.Contains(PlayerPosition))
                {
                    tick = 1f;
                    Hurt(10, DamageWay.Zone);
                }

                yield return null;
            }

            core.Dangerous = false;
            core.Paint(Color.white, 0f);
            area.Paint(Color.white, 0f);
            edge.Hide();
            RingBurst.Play(hole, 5f, new Color(0.7f, 0.6f, 1f, 0.9f));
            Burst(hole, BossSkillRules.HorizonBullets(eaten), 7f, 14, Random.Range(0f, 45f));
            SkillMedia.Play("horizon_end", Sfx.PartBreak);
            yield return Wait(0.4f);
            if (eaten < Quiet)
            {
                Runner.RequestStagger(1.5f);
            }
        }

        /// <summary>不分敵我，吃掉範圍內的子彈。</summary>
        private static int Eat(Vector2 hole)
        {
            int count = 0;
            foreach (Projectile bullet in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (bullet.IsFlying && ((Vector2)bullet.transform.position - hole).sqrMagnitude < EatRadius * EatRadius)
                {
                    bullet.Despawn();
                    count++;
                }
            }

            return count;
        }

        private static void PullPlayer(Vector2 hole, float reach, float speed)
        {
            PlayerController player = Player;
            Vector2 delta = hole - PlayerPosition;
            if (player == null || delta.magnitude > reach || delta.magnitude < 0.2f || !EnemyAim.HasLineOfSight(PlayerPosition, hole))
            {
                return; // 躲在掩體後不會被拉
            }

            PlayerPush.For(player).Pull(delta.normalized * speed);
        }
    }
}
