namespace CyberInvasion
{
    /// <summary>傷害來自哪一種攻擊。</summary>
    internal enum HitKind
    {
        Bullet,
        Melee,
        Skill
    }

    /// <summary>角色決定子彈的加成、轉向與穿透（FR-12）；由 PlayerKit 實作，Projectile 在飛行與命中時呼叫。</summary>
    internal interface IShotRules
    {
        void Fly(Projectile bullet, KitShot shot, float deltaTime);

        /// <summary>命中前換算傷害。</summary>
        int Damage(IDamageable target, int amount, KitShot shot);

        /// <param name="dealt">實際扣血；0 表示被護盾或無敵擋下。</param>
        void AfterHit(IDamageable target, int dealt, KitShot shot);

        /// <summary>打穿 target 後繼續飛。</summary>
        bool PassThrough(IDamageable target, KitShot shot);
    }

    /// <summary>一顆子彈的特別效果。沒有特別效果的子彈共用 Normal。</summary>
    internal sealed class KitShot
    {
        public static readonly KitShot Normal = new KitShot();

        /// <summary>獵手的瞄準彈。</summary>
        public bool Aimed;

        /// <summary>打穿所有小怪與護盾。</summary>
        public bool Piercing;

        /// <summary>每打穿一個，傷害增加的比例。</summary>
        public float GainPerPass;

        /// <summary>已經打穿幾個。</summary>
        public int Passed;

        /// <summary>清掉飛行路線旁邊的敵方子彈。</summary>
        public bool Purge;

        /// <summary>自己找最近的敵人追蹤（殘影飛刃）。</summary>
        public bool Homing;

        /// <summary>殘影飛刃：擊敗怪物時還能再生幾枚，同一次施放的飛刃共用。</summary>
        public BladeChain Chain;
    }

    internal sealed class BladeChain
    {
        public int Left;
        public float Damage;
    }

    /// <summary>被動技能的合計，套用到 PlayerController 的倍率。</summary>
    internal sealed class KitBonus
    {
        public int MaxHp;
        public float Damage = 1f;
        public float Pickup = 1f;
        public float MoveSpeed = 1f;
    }

    /// <summary>近戰的數值；Damage 的長度就是連擊的段數。</summary>
    internal sealed class MeleeSpec
    {
        public float[] Damage;

        /// <summary>每一下幾秒。</summary>
        public float Interval;
        public float Range;
        public float Angle;

        /// <summary>武器圖的倍率。</summary>
        public float WeaponScale = 1f;

        /// <summary>往前刺出，不是揮動（幻影的踢擊）。</summary>
        public bool Thrust;

        /// <summary>揮擊特效（Resources/Fx）的檔名，以及圖中弧線的半徑（單位）。</summary>
        public string Swing;
        public float SwingRadius;
    }
}
