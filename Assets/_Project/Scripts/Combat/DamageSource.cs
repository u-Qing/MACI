using UnityEngine;

namespace CyberInvasion
{
    /// <summary>受傷的方式，失敗提示用。</summary>
    public enum DamageWay
    {
        Unknown,
        Bullet,
        Touch,
        Zone,
        Beam,
        Blast
    }

    /// <summary>這次傷害是哪一種怪物、用什麼方式造成的（FR-10.18）。只記 id，怪物之後被銷毀也沒關係。</summary>
    public struct DamageSource
    {
        private const string SmallSuffix = "_small"; // 自我複製蠕蟲分裂出來的小蠕蟲

        public readonly string Id;
        public readonly DamageWay Way;

        public DamageSource(string id, DamageWay way)
        {
            Id = id;
            Way = way;
        }

        /// <summary>從怪物身上（或子物件）找出是哪一種；不是怪物時 Id 為 null。</summary>
        public static DamageSource From(Component owner, DamageWay way)
        {
            if (owner == null)
            {
                return new DamageSource(null, way);
            }

            var enemy = owner.GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                return new DamageSource(enemy.Data != null ? enemy.Data.id : null, way);
            }

            var boss = owner.GetComponentInParent<BossController>();
            return new DamageSource(boss != null && boss.Data != null ? boss.Data.id : null, way);
        }

        /// <summary>圖鑑裡的資料；分裂出來的小怪算原本那一種。不知道是誰時為 null。</summary>
        public BestiaryEntry Entry
        {
            get
            {
                bool small = Id != null && Id.EndsWith(SmallSuffix, System.StringComparison.Ordinal);
                return Bestiary.Find(small ? Id.Substring(0, Id.Length - SmallSuffix.Length) : Id);
            }
        }

        /// <summary>失敗畫面的提示：被誰、用什麼方式擊倒，以及圖鑑裡的破解方式。不知道是誰時回傳 null。</summary>
        public string Tip()
        {
            BestiaryEntry entry = Entry;
            return entry != null ? "提示：被「" + entry.Name + "」" + WayName(Way) + "擊倒。" + entry.Counter : null;
        }

        public static string WayName(DamageWay way)
        {
            switch (way)
            {
                case DamageWay.Bullet:
                    return "的子彈";
                case DamageWay.Touch:
                    return "撞擊";
                case DamageWay.Zone:
                    return "的地面陷阱";
                case DamageWay.Beam:
                    return "的光束";
                case DamageWay.Blast:
                    return "的爆炸";
                default:
                    return string.Empty;
            }
        }
    }
}
