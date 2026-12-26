using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 所有角色與目前的選擇（FR-11.1、11.2）。第一名「特務」的數值與 SRS §3.1 相同，也是預設角色。
    /// 開放條件由通關紀錄推算；選擇存在 SaveData.playerData.seen 的 hero，舊存檔不需要升級。
    /// 自動測試操作玩家時一律使用特務，驗收數值不受影響。
    /// </summary>
    public static class HeroRoster
    {
        private const string Key = "hero";

        // 存檔記的是位置，新角色只能加在最後面
        private static readonly Hero[] Heroes =
        {
            new Hero
            {
                Id = "agent", Name = "特務", Role = "標準型・控場", Color = "#3DEBFF",
                Bio = "陸澄，值班工程師，最後一個還能登入的人。話少、可靠。",
                Quote = "權限，我一關一關拿回來。",
                Trait = "什麼距離都能打，適合第一次進入關卡"
            },
            new Hero
            {
                Id = "phantom", Name = "幻影", Role = "閃避型・擾敵", Color = "#C79BFF", UnlockLevel = 1,
                Bio = "季遙，滲透測試員，專找沒人注意的漏洞。調皮、愛冒險。",
                Quote = "打得到我，再說。",
                Trait = "精準閃避後傷害 +80%，持續 2.5 秒",
                MaxHp = 75, MoveSpeed = 5.8f, BulletDamage = 9, FireRate = 4.4f, DodgeCooldown = 0.75f,
                CounterDamage = 1.8f, CounterSeconds = 2.5f
            },
            new Hero
            {
                Id = "breaker", Name = "破壁者", Role = "近距離重裝", Color = "#FF9A3C", UnlockLevel = 2,
                Bio = "石磊，機房搶修員，門打不開就拆。豪爽，總是走在最前面。",
                Quote = "防火牆？我來開門。",
                Trait = "一次射出 5 顆散彈，越近越痛，射程較短",
                MaxHp = 140, MoveSpeed = 4.3f, BulletDamage = 9, FireRate = 1.9f, BulletLifetime = 0.5f, DodgeCooldown = 1.3f,
                Pellets = 2, PelletDamage = 0.7f
            },
            new Hero
            {
                Id = "hunter", Name = "獵手", Role = "遠距離狙擊", Color = "#FF5A78", UnlockLevel = 3,
                Bio = "殷朔，威脅獵捕分析師，從日誌追蹤入侵者。冷靜、有耐心。",
                Quote = "找到你的紀錄了。",
                Trait = "射程長，子彈可以打穿 1 隻小怪",
                MaxHp = 100, MoveSpeed = 4.8f, BulletDamage = 27, FireRate = 1.5f, BulletSpeed = 24f, DodgeCooldown = 1.1f,
                Pierce = 1
            }
        };

        private static PlayerStats _stats;

        public static IReadOnlyList<Hero> All
        {
            get { return Heroes; }
        }

        public static Hero Default
        {
            get { return Heroes[0]; }
        }

        /// <summary>這一場使用的角色；由 Equip 決定。</summary>
        public static Hero Current { get; private set; } = Heroes[0];

#if UNITY_EDITOR || CYBER_AUTOTEST
        /// <summary>自動測試指定的角色，不受開放條件限制；null 表示沒有指定。</summary>
        public static Hero TestHero { get; set; }
#endif

        public static Hero Find(string id)
        {
            foreach (Hero hero in Heroes)
            {
                if (hero.Id == id)
                {
                    return hero;
                }
            }

            return null;
        }

        // ---------------- 開放與選擇 ----------------

        public static bool IsUnlocked(SaveData save, Hero hero)
        {
            return hero != null && (hero.UnlockLevel <= 0 || save != null && save.HasCleared("level" + hero.UnlockLevel));
        }

        /// <summary>存檔中選的角色；沒選過、資料不合理或尚未開放時是特務。</summary>
        public static Hero Selected(SaveData save)
        {
            int index;
            if (save == null || save.playerData.seen == null || !save.playerData.seen.TryGetValue(Key, out index) ||
                index < 0 || index >= Heroes.Length || !IsUnlocked(save, Heroes[index]))
            {
                return Default;
            }

            return Heroes[index];
        }

        /// <summary>選擇角色；尚未開放時不變並回傳 false。呼叫端負責存檔。</summary>
        public static bool Select(SaveData save, Hero hero)
        {
            int index = System.Array.IndexOf(Heroes, hero);
            if (save == null || index < 0 || !IsUnlocked(save, hero))
            {
                return false;
            }

            if (save.playerData.seen == null)
            {
                save.playerData.seen = new Dictionary<string, int>();
            }

            save.playerData.seen[Key] = index;
            return true;
        }

        // ---------------- 套用 ----------------

        /// <summary>
        /// 玩家出現時由 PlayerController 呼叫：決定這一場的角色，並回傳要使用的數值。
        /// 特務直接使用原本的 PlayerStats；其他角色使用複製品，不會改到資產。
        /// </summary>
        public static PlayerStats Equip(PlayerStats original, RunModifiers modifiers)
        {
            if (_stats != null)
            {
                Object.Destroy(_stats);
                _stats = null;
            }

            Current = Extras.Heroes && Extras.Active ? Selected(SaveSystem.Instance != null ? SaveSystem.Instance.Data : null) : Default;
#if UNITY_EDITOR || CYBER_AUTOTEST
            if (TestHero != null)
            {
                Current = TestHero;
            }
#endif
            if (Current == Default)
            {
                return original;
            }

            _stats = Object.Instantiate(original);
            Apply(Current, _stats, modifiers);
            Debug.Log("[Hero] 使用角色「" + Current.Name + "」");
            return _stats;
        }

        /// <summary>把角色的數值寫進 stats 與 modifiers。</summary>
        public static void Apply(Hero hero, PlayerStats stats, RunModifiers modifiers)
        {
            stats.maxHp = hero.MaxHp;
            stats.moveSpeed = hero.MoveSpeed;
            stats.bulletDamage = hero.BulletDamage;
            stats.fireRate = hero.FireRate;
            stats.bulletSpeed = hero.BulletSpeed;
            stats.bulletLifetime = hero.BulletLifetime;
            stats.dodgeCooldown = hero.DodgeCooldown;
            modifiers.Pellets = hero.Pellets;
            modifiers.PelletDamage = hero.PelletDamage;
            modifiers.Pierce = hero.Pierce;
            modifiers.CounterDamage = hero.CounterDamage;
            modifiers.CounterSeconds = hero.CounterSeconds;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = Default;
            _stats = null;
#if UNITY_EDITOR || CYBER_AUTOTEST
            TestHero = null;
#endif
        }
    }
}
