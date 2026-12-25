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
                SkillFx lookA = Half(center, cut, radius);
                SkillFx lookB = Half(center, cut + 180f, radius);
                SkillFx iconA = Icon(center, cut, radius);
                SkillFx iconB = Icon(center, cut + 180f, radius);
                SkillMedia.Cue("superposition", Sfx.Shield, Warning);
                for (float t = 0f; t < Warning; t += Dt)
                {
                    Observe(a, t / Warning, safe, lookA, iconA);
                    Observe(b, t / Warning, safe, lookB, iconB);
                    yield return null;
                }

                int standing = BossSkillRules.HalfOf(center, radius, cut, PlayerPosition);
                int observed = BossSkillRules.HalfOf(center, radius, cut, Aim);
                a.Dangerous = false;
                b.Dangerous = false;
                Collapse(a, observed == 0); // 被觀察的一半坍縮成安全
                Collapse(b, observed == 1);
                Object.Destroy(iconA.gameObject);
                Object.Destroy(iconB.gameObject);
                lookA.Switch(observed == 0 ? "quantum_super_safe" : "quantum_super_blast");
                lookB.Switch(observed == 1 ? "quantum_super_safe" : "quantum_super_blast");
                lookA.Paint(Color.white, observed == 0 ? 0.5f : 1f);
                lookB.Paint(Color.white, observed == 1 ? 0.5f : 1f);
                if (standing >= 0 && standing != observed)
                {
                    Hurt(12, DamageWay.Blast);
                }

                SkillMedia.Play("collapse", Sfx.Shockwave);
                cut += 90f;
                yield return Wait(0.35f);
                Object.Destroy(lookA.gameObject);
                Object.Destroy(lookB.gameObject);
            }
        }

        /// <summary>半圓的圖，軸心在圓心、朝右；圖的半徑是 5。</summary>
        private SkillFx Half(Vector2 center, float angle, float radius)
        {
            SkillFx look = Scope.Keep(SkillFx.Hold("quantum_super_wait", center, radius / 5f, SkillFx.Floor));
            look.Turn(angle);
            return look;
        }

        /// <summary>「？」與「✓」，不旋轉。</summary>
        private SkillFx Icon(Vector2 center, float angle, float radius)
        {
            float scale = radius / 5f;
            return Scope.Keep(SkillFx.Hold("quantum_icon_wait", center + VectorUtil.Rotate(Vector2.right, angle) * (2.4f * scale), scale, SkillFx.Floor + 1));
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
        private static void Observe(FloorMark half, float progress, Color safe, SkillFx look, SkillFx icon)
        {
            half.Dangerous = !half.Contains(Aim);
            look.Switch(half.Dangerous ? "quantum_super_wait" : "quantum_super_safe");
            icon.Switch(half.Dangerous ? "quantum_icon_wait" : "quantum_icon_safe");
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
            var gates = new SkillFx[angles.Length];
            var spots = new Vector2[angles.Length];
            for (int i = 0; i < angles.Length; i++)
            {
                spots[i] = Steering.ClampToWall(center, center + VectorUtil.Rotate(away, angles[i]) * distance);
                portals[i] = Scope.Keep(CircleMark.Create("EntangledPortal", 21));
                gates[i] = Scope.Keep(SkillFx.Hold("quantum_portal", spots[i], 0.2f, 21));
                gates[i].Spin = 160f;
            }

            SkillMedia.Cue("portal", Sfx.Portal, 0.7f);
            var color = new Color(0.7f, 0.6f, 1f, 0.95f);
            for (float t = 0f; t < 0.7f; t += Dt)
            {
                for (int i = 0; i < portals.Length; i++)
                {
                    gates[i].Resize(Mathf.Lerp(0.2f, 1f, t / 0.7f));
                    if (!gates[i].Ready)
                    {
                        portals[i].Show(spots[i], Mathf.Lerp(0.2f, 0.9f, t / 0.7f), color);
                    }
                }

                yield return null;
            }

            int shots = Weakened ? 3 : 5;
            for (int i = 0; i < shots; i++)
            {
                BulletMotion.Skin(Fire(BossPosition, ToPlayer, 9f, 12), "quantum_bullet");
                foreach (Vector2 spot in spots)
                {
                    BulletMotion.Skin(Fire(spot, PlayerPosition - spot, 9f, 12), "quantum_bullet");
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
            SkillFx swirl = Scope.Keep(SkillFx.Hold("quantum_hole", hole, 0.1f, SkillFx.Floor));
            SkillFx rim = Scope.Keep(SkillFx.Hold("quantum_hole_rim", hole, reach / 7f, SkillFx.Floor));
            swirl.Spin = -140f;
            rim.Spin = 12f;
            bool drawn = swirl.Ready && rim.Ready;
            SkillMedia.Cue("horizon_start", Sfx.Warning, 0.8f);
            for (float t = 0f; t < 0.8f; t += Dt)
            {
                swirl.Resize(Mathf.Lerp(0.1f, 1f, t / 0.8f));
                area.Paint(new Color(0.35f, 0.2f, 0.7f, 1f), drawn ? 0f : 0.4f * t);
                core.Warn(t);
                edge.Show(hole, Mathf.Lerp(reach + 2f, reach, t / 0.8f), new Color(0.7f, 0.6f, 1f, drawn ? 0.2f : 0.5f));
                yield return null;
            }

            SkillMedia.Cue("horizon_open", Sfx.Overload, Life);
            core.Strip();
            int eaten = 0;
            float tick = 0f;
            float scan = 0f;
            for (float t = 0f; t < Life; t += Dt)
            {
                area.Paint(new Color(0.35f, 0.2f, 0.7f, 1f), drawn ? 0f : 0.4f + 0.08f * Mathf.Sin(t * 9f));
                core.Paint(Color.black, drawn ? 0f : 0.95f);
                edge.Show(hole, reach - Mathf.Repeat(t * 3f, 2f), new Color(0.7f, 0.6f, 1f, drawn ? 0.2f : 0.4f));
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
            Object.Destroy(swirl.gameObject);
            Object.Destroy(rim.gameObject);
            if (SkillFx.Play("quantum_burst", hole, 0.44f) == null)
            {
                RingBurst.Play(hole, 5f, new Color(0.7f, 0.6f, 1f, 0.9f));
            }

            Burst(hole, BossSkillRules.HorizonBullets(eaten), 7f, 14, Random.Range(0f, 45f), "quantum_bullet");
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
