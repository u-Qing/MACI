using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    // 10 種專屬普攻（FR-13.1，claude/Boss技能設計.md §4）。每隻 Boss 一種遠距離、一種近身。
    // 近身與地面攻擊預告 0.7 秒；子彈類蓄力 0.5 秒。

    /// <summary>專屬普攻的共同數值。</summary>
    public abstract class BossBasic : BossSkill
    {
        protected const float GroundWarn = 0.7f;
        protected const float Windup = 0.5f;
    }

    /// <summary>1 遠：腦波彈。兩條子彈左右擺動、互相交叉前進。</summary>
    public sealed class BrainWave : BossBasic
    {
        public override string Id
        {
            get { return "brain_wave"; }
        }

        protected override IEnumerator Run()
        {
            yield return Charge(Windup);
            int pairs = SecondPhase ? 8 : 6;
            for (int i = 0; i < pairs; i++)
            {
                Vector2 direction = ToPlayer;
                for (int side = -1; side <= 1; side += 2)
                {
                    Projectile bullet = Fire(BossPosition, direction, 8f, 15);
                    BulletMotion.Weave(bullet, side);
                    BulletMotion.Skin(bullet, "neuro_bullet_wave");
                }

                SkillMedia.Play("brain_wave", Sfx.Shoot);
                yield return Wait(0.18f);
            }
        }
    }

    /// <summary>1 近：樹突橫掃。前方 140° 的扇形；第二階段連續兩次。</summary>
    public sealed class DendriteSweep : BossBasic
    {
        public override string Id
        {
            get { return "dendrite_sweep"; }
        }

        protected override IEnumerator Run()
        {
            int times = SecondPhase ? 2 : 1;
            for (int i = 0; i < times; i++)
            {
                FloorMark mark = Scope.Keep(FloorMark.Sector(BossPosition, 0f, 3.5f, VectorUtil.Angle(ToPlayer), 140f));
                yield return WarnGround(GroundWarn, mark);
                Strike(mark, 15);
                SkillFx.Play("neuro_sweep", mark.Area.Center, 0.32f, mark.Area.Angle, 1f, SkillFx.Above, null, null, i % 2 == 1);
                SkillMedia.Play("sweep", Sfx.Shockwave);
                yield return Wait(0.2f);
            }
        }
    }

    /// <summary>2 遠：區塊彈。3×3 的方陣，後面的比較快，會追上前面的。</summary>
    public sealed class BlockCipher : BossBasic
    {
        private const float Spacing = 0.5f;

        public override string Id
        {
            get { return "block_cipher"; }
        }

        protected override IEnumerator Run()
        {
            yield return Charge(Windup);
            int blocks = SecondPhase ? 4 : 3;
            for (int i = 0; i < blocks; i++)
            {
                Vector2 forward = ToPlayer;
                Vector2 side = new Vector2(-forward.y, forward.x);
                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        BulletMotion.Skin(Fire(BossPosition + (forward * x + side * y) * Spacing, forward, 6f + 2f * i, 16), "ransom_bullet_block");
                    }
                }

                SkillMedia.Play("block", Sfx.Shoot);
                yield return Wait(0.45f);
            }
        }
    }

    /// <summary>2 近：鎖鏈甩擊。左前、右前各一下，正中間反而安全；第二階段最後補正前方。</summary>
    public sealed class ChainWhip : BossBasic
    {
        private const float Reach = 5.5f;
        private const float Width = 1.1f;

        public override string Id
        {
            get { return "chain_whip"; }
        }

        protected override IEnumerator Run()
        {
            float forward = VectorUtil.Angle(ToPlayer);
            float first = RandomSign() * 30f;
            FloorMark a = Lash(forward + first);
            FloorMark b = Lash(forward - first);
            SkillMedia.Cue("whip", Sfx.Shockwave, GroundWarn);
            yield return WarnGround(GroundWarn, a, b);
            Hit(a);
            SkillMedia.Cue("whip", Sfx.Shockwave, 0.35f);
            yield return Warn(0.35f, b);
            Hit(b);
            if (SecondPhase)
            {
                FloorMark c = Lash(forward);
                SkillMedia.Cue("whip", Sfx.Shockwave, GroundWarn);
                yield return WarnGround(GroundWarn, c);
                Hit(c);
            }

            yield return Wait(0.2f);
        }

        private FloorMark Lash(float angle)
        {
            Vector2 direction = VectorUtil.Rotate(Vector2.right, angle);
            return Scope.Keep(FloorMark.Box(BossPosition + direction * (Reach * 0.5f), new Vector2(Reach, Width), angle, true));
        }

        private void Hit(FloorMark mark)
        {
            SkillFx.Lash("ransom_chain", BossPosition, mark.Area.Angle);
            if (Strike(mark, 16))
            {
                PlayerDebuffs.For(Player).Slow(1f);
            }
        }
    }

    /// <summary>3 遠：延遲彈。飛出去停一下，再轉向玩家射出。</summary>
    public sealed class DelayedPackets : BossBasic
    {
        public override string Id
        {
            get { return "delayed_packets"; }
        }

        protected override IEnumerator Run()
        {
            yield return Charge(Windup);
            int count = SecondPhase ? 12 : 8;
            float start = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = VectorUtil.Rotate(Vector2.right, start + 360f * i / count);
                Projectile bullet = Fire(BossPosition, direction, 8f, 16, 6f);
                BulletMotion.Pause(bullet, 4f, 0.8f, 10f * ThreatLevel.BulletSpeed);
                BulletMotion.Skin(bullet, "byz_bullet");
            }

            SkillMedia.Play("delayed", Sfx.Shoot);
            yield return Wait(1.4f);
        }
    }

    /// <summary>3 近：崩解環。貼近或退遠都安全；第二階段再往外接一圈。</summary>
    public sealed class CollapseRing : BossBasic
    {
        public override string Id
        {
            get { return "collapse_ring"; }
        }

        protected override IEnumerator Run()
        {
            Vector2 center = BossPosition;
            FloorMark ring = Scope.Keep(FloorMark.Ring(center, 2.2f, 4.5f));
            yield return WarnGround(GroundWarn, ring);
            Strike(ring, 16);
            SkillFx.Play("byz_ring", center, 0.44f);
            SkillMedia.Play("ring", Sfx.Shockwave);
            if (SecondPhase)
            {
                FloorMark outer = Scope.Keep(FloorMark.Ring(center, 4.5f, 6.8f));
                yield return WarnGround(GroundWarn, outer);
                Strike(outer, 16);
                SkillMedia.Play("ring", Sfx.Shockwave);
            }

            yield return Wait(0.2f);
        }
    }

    /// <summary>4 遠：引力彎彈。第一輪往一邊彎，第二輪往另一邊。</summary>
    public sealed class BentBullets : BossBasic
    {
        private const int Count = 6;
        private const float Turn = 38f;

        public override string Id
        {
            get { return "bent_bullets"; }
        }

        protected override IEnumerator Run()
        {
            yield return Charge(Windup);
            int rounds = SecondPhase ? 3 : 2;
            float side = RandomSign();
            for (int r = 0; r < rounds; r++)
            {
                // 往反方向偏開再彎回來，弧線才會經過玩家附近
                Vector2 aim = VectorUtil.Rotate(ToPlayer, -side * 25f);
                for (int i = 0; i < Count; i++)
                {
                    Vector2 direction = VectorUtil.Rotate(aim, -35f + 70f * i / (Count - 1));
                    Projectile bullet = Fire(BossPosition, direction, 7f, 16);
                    BulletMotion.Curve(bullet, side * Turn);
                    BulletMotion.Skin(bullet, "quantum_bullet");
                }

                SkillMedia.Play("bent", Sfx.Shoot);
                side = -side;
                yield return Wait(0.6f);
            }
        }
    }

    /// <summary>4 近：斥力場。受傷並被推開 5 單位。</summary>
    public sealed class RepulsionField : BossBasic
    {
        public override string Id
        {
            get { return "repulsion"; }
        }

        protected override IEnumerator Run()
        {
            FloorMark mark = Scope.Keep(FloorMark.Circle(BossPosition, SecondPhase ? 4.5f : 3.5f));
            yield return WarnGround(GroundWarn, mark);
            bool inside = mark.Contains(PlayerPosition);
            Vector2 away = ToPlayer;
            Strike(mark, 12);
            SkillFx.Play("quantum_push", mark.Area.Center, 0.4f, 0f, mark.Area.Outer / 3.5f);
            SkillMedia.Play("repulse", Sfx.Shockwave);
            if (inside && Player != null && !Player.IsDodgeInvincible)
            {
                PlayerPush.For(Player).Shove(away * 5f);
            }

            yield return Wait(0.3f);
        }
    }

    /// <summary>5 遠：根系穿刺。尖刺沿直線往玩家延伸，會穿過掩體；第二階段三個方向。</summary>
    public sealed class RootSpikes : BossBasic
    {
        private const int Count = 7;
        private const float Spacing = 1.6f;

        public override string Id
        {
            get { return "root_spikes"; }
        }

        protected override IEnumerator Run()
        {
            Vector2 origin = BossPosition;
            Vector2 forward = ToPlayer;
            var rows = new List<FloorMark[]>();
            var all = new List<FloorMark>();
            float[] angles = SecondPhase ? new[] { -20f, 0f, 20f } : new[] { 0f };
            for (int i = 0; i < Count; i++)
            {
                var row = new FloorMark[angles.Length];
                for (int k = 0; k < angles.Length; k++)
                {
                    row[k] = Scope.Keep(FloorMark.Circle(origin + VectorUtil.Rotate(forward, angles[k]) * (2f + Spacing * i), 0.9f));
                    all.Add(row[k]);
                }

                rows.Add(row);
            }

            yield return WarnGround(GroundWarn, all.ToArray());
            bool hit = false;
            SkillMedia.Play("spike", Sfx.PartBreak); // 七根合播一次
            foreach (FloorMark[] row in rows)
            {
                foreach (FloorMark mark in row)
                {
                    hit |= Strike(mark, hit ? 0 : 16);
                    SkillFx.Play("root_spike", mark.Area.Center + Vector2.down * 0.3f, 0.5f);
                }

                yield return Wait(0.07f);
            }

            yield return Wait(0.2f);
        }
    }

    /// <summary>5 近：巨臂重擊。左右兩半先後砸下；第二階段最後補一整圈。</summary>
    public sealed class ArmSlam : BossBasic
    {
        private const float Radius = 4.5f;

        public override string Id
        {
            get { return "arm_slam"; }
        }

        protected override IEnumerator Run()
        {
            Vector2 center = BossPosition;
            float forward = VectorUtil.Angle(ToPlayer);
            float side = RandomSign();
            FloorMark first = Scope.Keep(FloorMark.Sector(center, 0f, Radius, forward + side * 45f, 90f));
            yield return WarnGround(GroundWarn, first);
            Strike(first, 18);
            Smash(center, forward + side * 45f);
            SkillMedia.Play("slam", Sfx.Shockwave);
            FloorMark second = Scope.Keep(FloorMark.Sector(center, 0f, Radius, forward - side * 45f, 90f));
            yield return WarnGround(0.5f, second);
            Strike(second, 18);
            Smash(center, forward - side * 45f);
            SkillMedia.Play("slam", Sfx.Shockwave);
            if (SecondPhase)
            {
                FloorMark ring = Scope.Keep(FloorMark.Circle(center, Radius));
                yield return WarnGround(GroundWarn, ring);
                Strike(ring, 18);
                for (int i = 0; i < 4; i++)
                {
                    Smash(center, 45f + 90f * i);
                }

                SkillMedia.Play("slam", Sfx.Shockwave);
            }

            yield return Wait(0.3f);
        }

        /// <summary>圖是 0–90 度的四分之一圓，轉到以 angle 為中央。</summary>
        private static void Smash(Vector2 center, float angle)
        {
            SkillFx.Play("root_slam", center, 0.36f, angle - 45f);
        }
    }
}
