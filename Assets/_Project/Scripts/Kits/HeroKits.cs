using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>一名角色的三種攻擊：名稱與說明（選擇角色、技能樹與提示用）。圖示在 Resources/SkillIcons。</summary>
    public sealed class KitInfo
    {
        public string GunName;
        public string GunText;
        public string MeleeName;
        public string MeleeText;

        /// <summary>專屬技能（F）。</summary>
        public string SkillId;
        public string SkillName;
        public string SkillText;

        /// <summary>音檔名稱（Resources/HeroSfx）。</summary>
        public string SkillSound;
        public float Cooldown;

        /// <summary>全部命中時，遠攻與近戰每秒的傷害。</summary>
        public float GunPower;
        public float MeleePower;
    }

    /// <summary>
    /// 角色專屬戰鬥（FR-12）的總開關：每人自己的遠攻、近戰（右鍵）、專屬技能（F）與技能樹。
    /// 把 Extras.Kits 改成 false 就整項關閉，回到所有角色共用的射擊與技能樹。
    /// 原本的自動測試不受影響：使用測試存檔或腳本操作時預設關閉，測試計畫加上 kits 才會啟用。
    /// </summary>
    public static class HeroKits
    {
        private static readonly Dictionary<string, KitInfo> Infos = new Dictionary<string, KitInfo>
        {
            {
                "agent", new KitInfo
                {
                    GunName = "同步光束槍", GunText = "單發直射，每第 5 發是較強的同步彈",
                    MeleeName = "方塊鎚", MeleeText = "三段連擊，第三下砸地並讓小怪暈眩",
                    SkillId = "agent_override", SkillName = "權限接管", SkillText = "張開半徑 3 的接管場：清掉子彈、減速、受傷 +15%",
                    SkillSound = "agent_takeover", Cooldown = 18f, GunPower = 44.0f, MeleePower = 50.9f
                }
            },
            {
                "phantom", new KitInfo
                {
                    GunName = "雙管光束槍", GunText = "並排射出 2 發，越近越容易全中",
                    MeleeName = "相位踢", MeleeText = "三段連踢，第三下踢開周圍的小怪",
                    SkillId = "phantom_backdoor", SkillName = "後門", SkillText = "瞬移 5 並留下分身，期間再按一次可以換回去",
                    SkillSound = "phantom_backdoor", Cooldown = 12f, GunPower = 44.0f, MeleePower = 49.5f
                }
            },
            {
                "breaker", new KitInfo
                {
                    GunName = "五管散彈槍", GunText = "一次 5 顆，貼近時把小怪推開",
                    MeleeName = "破牆大劍", MeleeText = "兩段重擊，劈開護盾並清掉揮過的子彈",
                    SkillId = "breaker_open", SkillName = "開門", SkillText = "往前衝 5，撞到的敵人受 80 傷害，受傷減半",
                    SkillSound = "breaker_opendoor", Cooldown = 14f, GunPower = 62.7f, MeleePower = 67.8f
                }
            },
            {
                "hunter", new KitInfo
                {
                    GunName = "狙擊光束槍", GunText = "停火 1.2 秒後，下一發是瞄準彈；對 Boss 傷害 +10%",
                    MeleeName = "雙刀", MeleeText = "一次兩刀，對 HP 低於 30% 的敵人更痛",
                    SkillId = "hunter_lock", SkillName = "鎖定", SkillText = "鎖定準星旁的敵人，子彈會轉向它、傷害 +25%",
                    SkillSound = "hunter_lockon", Cooldown = 16f, GunPower = 40.5f, MeleePower = 57.8f
                }
            }
        };

        /// <summary>自動測試期間也啟用。</summary>
        public static bool AllowInTests { get; set; }

        /// <summary>目前使用測試存檔（TestSave 設定）。</summary>
        public static bool Testing { get; set; }

        public static bool Active
        {
            get { return Extras.Kits && (AllowInTests || !Testing && Application.isPlaying && InputHandler.Source == null); }
        }

        /// <summary>技能樹要顯示的角色：關卡中是正在使用的，選單中是存檔選的。</summary>
        public static Hero Hero
        {
            get
            {
#if UNITY_EDITOR || CYBER_AUTOTEST
                if (HeroRoster.TestHero != null)
                {
                    return HeroRoster.TestHero;
                }
#endif
                return PlayerController.Instance != null ? HeroRoster.Current
                    : HeroRoster.Selected(SaveSystem.Instance != null ? SaveSystem.Instance.Data : null);
            }
        }

        public static KitInfo InfoOf(Hero hero)
        {
            KitInfo info;
            return hero != null && Infos.TryGetValue(hero.Id, out info) ? info : null;
        }

        /// <summary>技能、遠攻與近戰的圖示；沒有圖片時回傳 null。</summary>
        public static Sprite Icon(string id)
        {
            return Resources.Load<Sprite>("SkillIcons/" + id);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllowInTests = false;
            Testing = false;
        }
    }
}
