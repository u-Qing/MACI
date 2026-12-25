using UnityEngine;

namespace CyberInvasion
{
    /// <summary>只改變某一名角色攻擊方式的強化（FR-12.5）。</summary>
    [System.Flags]
    public enum KitPerk
    {
        None = 0,

        /// <summary>權限接管可以存 2 次。</summary>
        DoubleOverride = 1,

        /// <summary>每 4 發就有同步彈。</summary>
        HighSync = 2,

        /// <summary>分身的爆炸傷害加倍，半徑 +1。</summary>
        GhostPacket = 4,

        /// <summary>「開門」多衝 3 單位，途中可以轉彎一次。</summary>
        DoubleDoor = 8,

        /// <summary>同時鎖定 2 個目標。</summary>
        DoubleLock = 16,

        /// <summary>瞄準彈擊敗怪物後，下一發也是瞄準彈。</summary>
        ColdShot = 32
    }

    /// <summary>
    /// 只在這一場有效的玩家加成（FR-10.1、10.2），由三選一強化與精準閃避修改。
    /// 和技能樹的倍率分開相乘，離開關卡就消失；沒有強化時全部是 1 或 0，數值和原本完全相同。
    /// </summary>
    public sealed class RunModifiers
    {
        public const float BaseCounterDamage = 1.5f;
        public const float BaseCounterSeconds = 2f;

        /// <summary>所有傷害（子彈與衝擊波）。</summary>
        public float Damage { get; set; } = 1f;

        /// <summary>只影響子彈的傷害。</summary>
        public float BulletDamage { get; set; } = 1f;

        public float FireRate { get; set; } = 1f;

        public float MoveSpeed { get; set; } = 1f;

        public float DamageTaken { get; set; } = 1f;

        public float DodgeCooldown { get; set; } = 1f;

        public float SkillCooldown { get; set; } = 1f;

        /// <summary>子彈的大小與判定半徑。</summary>
        public float BulletSize { get; set; } = 1f;

        /// <summary>每一側多射幾發側彈。</summary>
        public int SideShots { get; set; }

        /// <summary>側彈傷害相對於主彈的比例。</summary>
        public float SideDamage { get; set; }

        /// <summary>角色的散彈：每一側幾顆，以及相對於主彈的傷害（FR-11.1）。和強化的側彈分開計算。</summary>
        public int Pellets { get; set; }

        public float PelletDamage { get; set; }

        /// <summary>子彈可以打穿幾隻小怪；Boss、護盾與掩體打不穿。</summary>
        public int Pierce { get; set; }

        /// <summary>衝擊波同時清掉範圍內的敵方子彈。</summary>
        public bool PurgeBullets { get; set; }

        /// <summary>近戰的傷害與速度（FR-12）。</summary>
        public float MeleeDamage { get; set; } = 1f;

        public float MeleeSpeed { get; set; } = 1f;

        /// <summary>專屬技能（F）的冷卻。</summary>
        public float ExclusiveCooldown { get; set; } = 1f;

        /// <summary>拿到的角色專屬強化。</summary>
        public KitPerk KitPerks { get; set; }

        /// <summary>通關時多得的晶片。</summary>
        public int BonusChips { get; set; }

        /// <summary>精準閃避後的傷害倍率與持續秒數。</summary>
        public float CounterDamage { get; set; } = BaseCounterDamage;

        public float CounterSeconds { get; set; } = BaseCounterSeconds;

        /// <summary>反擊加成目前是否生效，由 PerfectDodge 控制。</summary>
        public bool Countering { get; set; }

        /// <summary>強化與反擊合計的傷害倍率（子彈與衝擊波共用）。</summary>
        public float TotalDamage
        {
            get { return Damage * (Countering ? CounterDamage : 1f); }
        }

        /// <summary>玩家實際要承受的傷害；至少 1。</summary>
        public int ScaleTaken(int amount)
        {
            if (amount <= 0 || Mathf.Approximately(DamageTaken, 1f))
            {
                return amount;
            }

            return Mathf.Max(1, Mathf.RoundToInt(amount * DamageTaken));
        }
    }
}
