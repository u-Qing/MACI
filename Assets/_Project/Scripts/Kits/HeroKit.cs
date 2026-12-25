using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 一名角色的戰鬥方式（FR-12）：遠攻、近戰、專屬技能、Q／E／R 與被動。每名角色一個子類別，由 PlayerKit 建立與呼叫。
    /// 數值以 claude/角色技能設計.md 為準；技能樹的數值從 HeroSkills 讀取。
    /// </summary>
    internal abstract class HeroKit
    {
        protected readonly PlayerKit Host;

        protected HeroKit(PlayerKit host)
        {
            Host = host;
        }

        public static HeroKit Create(PlayerKit host, Hero hero)
        {
            switch (hero.Id)
            {
                case "phantom":
                    return new PhantomKit(host);
                case "breaker":
                    return new BreakerKit(host);
                case "hunter":
                    return new HunterKit(host);
                default:
                    return new AgentKit(host);
            }
        }

        protected PlayerController Player
        {
            get { return Host.Player; }
        }

        protected Vector2 Position
        {
            get { return Player.transform.position; }
        }

        protected Vector2 Aim
        {
            get { return Player.AimDirection; }
        }

        protected bool Perk(KitPerk perk)
        {
            return (Player.Modifiers.KitPerks & perk) != 0;
        }

        // ---------------- 數值 ----------------

        public abstract MeleeSpec Melee { get; }

        /// <summary>每顆子彈的基本傷害（主彈）。</summary>
        public abstract float BulletDamage { get; }

        /// <summary>近戰距離，含技能加成。</summary>
        public virtual float Reach
        {
            get { return Melee.Range; }
        }

        /// <summary>近戰傷害的技能加成。</summary>
        public virtual float MeleeDamage
        {
            get { return 1f; }
        }

        public virtual float MeleeSpeed
        {
            get { return 1f; }
        }

        /// <summary>按住右鍵是蓄力，不是連擊。</summary>
        public virtual bool Charges
        {
            get { return false; }
        }

        public virtual float MoveSpeed
        {
            get { return 1f; }
        }

        public virtual float FireRate
        {
            get { return 1f; }
        }

        /// <summary>現在不能開槍也不能近戰。</summary>
        public virtual bool Pacified
        {
            get { return false; }
        }

        /// <summary>身體的透明度。</summary>
        public virtual float Alpha
        {
            get { return 1f; }
        }

        /// <summary>專屬技能進行中，武器要拿在手上。</summary>
        public virtual bool HoldsWeapon
        {
            get { return false; }
        }

        // ---------------- 流程 ----------------

        public virtual void Begin()
        {
        }

        public virtual void End()
        {
        }

        public virtual void Tick(float dt)
        {
        }

        public virtual void Passives(KitBonus bonus)
        {
        }

        /// <param name="power">子彈的傷害倍率，要乘上基本傷害。</param>
        public abstract void Fire(Vector2 origin, Vector2 direction, float power);

        /// <summary>揮擊打中的瞬間；step 是第幾段，或 KitMelee.Heavy。</summary>
        public abstract void Swing(int step);

        /// <summary>施放 Q、E、R；value 是目前等級的數值。</summary>
        public abstract bool Cast(int slot, float value);

        /// <summary>專屬技能（F）；沒有發動時回傳 false，不進入冷卻。</summary>
        public abstract bool Exclusive();

        /// <summary>專屬技能進行中再按一次 F；有反應時回傳 true。</summary>
        public virtual bool Again()
        {
            return false;
        }

        // ---------------- 命中與受傷 ----------------

        /// <summary>命中前的傷害倍率，所有攻擊都會經過。</summary>
        public virtual float Bonus(IDamageable target, HitKind kind)
        {
            return 1f;
        }

        /// <param name="shot">子彈的特別效果；近戰與技能為 null。</param>
        public virtual void Hit(IDamageable target, int dealt, HitKind kind, KitShot shot)
        {
        }

        public virtual void Killed(IDamageable target, HitKind kind, KitShot shot)
        {
        }

        /// <summary>受到的傷害倍率。</summary>
        public virtual float Taken
        {
            get { return 1f; }
        }

        /// <summary>這一下會致命時，要不要留下 1 HP。</summary>
        public virtual bool PreventDeath()
        {
            return false;
        }

        public virtual void Damaged(int amount)
        {
        }

        public virtual void Dodged()
        {
        }

        public virtual void PerfectDodged()
        {
        }

        /// <summary>子彈飛行中，每幀一次。</summary>
        public virtual void Fly(Projectile bullet, KitShot shot, float dt)
        {
        }

        // ---------------- 共用 ----------------

        /// <summary>扇形近戰，回傳打中幾個目標。</summary>
        protected int Slash(float range, float angle, float damage, float shove = 0f)
        {
            List<IDamageable> hits = Host.Arc(Position, Aim, range, angle);
            int count = hits.Count;
            Host.StrikeAll(hits, damage, HitKind.Melee, Position, shove);
            return count;
        }

        /// <summary>圓形範圍技能；purge 為 true 或拿了「淨化」時清掉範圍內的敵方子彈。</summary>
        protected void Blast(Vector2 center, float radius, float damage, float stun, float shove, Color color, bool purge)
        {
            RingBurst.Play(center, radius, color);
            if (purge)
            {
                BulletQuery.Purge(center, radius);
            }

            List<IDamageable> hits = Host.Circle(center, radius);
            foreach (IDamageable target in hits)
            {
                EnemyStatus status = stun > 0f && target is EnemyBase ? EnemyStatus.For(target) : null;
                if (status != null)
                {
                    status.Stun(stun);
                }
            }

            Host.StrikeAll(hits, damage, HitKind.Skill, center, shove);
        }

        /// <summary>揮擊特效，大小配合實際距離。</summary>
        protected void SwingFx(string file, float artRadius, float reach, bool flip)
        {
            KitFx.Play(file, Position, VectorUtil.Angle(Aim), reach / artRadius, 0.2f, 0.08f, flip);
        }
    }
}
