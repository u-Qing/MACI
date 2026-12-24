#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using TMPro;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 輕鬆模式、失敗提示、停電區、隨機掩體與外觀量測（TC-RUN-19～23，只在編輯器與測試版）。Play 中從選單執行，約 1 分鐘。
    /// </summary>
    public class PolishProbe : ProbeBase
    {
        private bool _allowed;
        private bool _perks;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/輕鬆模式、停電與外觀量測（Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<PolishProbe>();
        }

        protected override string Prefix
        {
            get { return "[Polish]"; }
        }

        private static SaveData Data
        {
            get { return SaveSystem.Instance.Data; }
        }

        private void OnEnable()
        {
            _allowed = Extras.AllowInTests;
            _perks = Extras.Perks;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Extras.AllowInTests = _allowed;
            Extras.Perks = _perks;
            if (SaveSystem.Instance != null)
            {
                EasyMode.Set(Data, false);
            }
        }

        protected override IEnumerator Steps()
        {
            Extras.AllowInTests = true;
            Extras.Perks = false;
            yield return Easy();
            yield return Defeat();
            yield return Dark();
            yield return Covers();
            yield return Look();
        }

        private IEnumerator Easy()
        {
            EasyMode.Set(Data, true);
            ThreatLevel.Select(3);
            yield return Go("Level1");
            int hp = Player.Hp;
            CombatSystem.ApplyDamage(Player, 10);
            int lost = hp - Player.Hp;
            bool plain = ThreatLevel.Current == 0 && RunRules.Current == RunRule.None;
            Player.Invulnerable = true;
            yield return Win(true);
            LevelResult result = LevelManager.Instance.LastResult;
            EasyMode.Set(Data, false);
            ThreatLevel.Select(0);
            Check("TC-RUN-19", "受傷 10 → " + lost + "；威脅與規則不生效 " + plain + "；評級 " + result.Rank,
                lost == 5 && plain && result.Rank == Rank.A && result.Easy);
        }

        private IEnumerator Defeat()
        {
            yield return Go("Level2");
            CombatSystem.ApplyDamage(Player, 99999, new DamageSource("mitm_sniper", DamageWay.Bullet));
            yield return WaitState(GameState.GameOver);
            yield return new WaitForSecondsRealtime(0.3f);
            string tip = Get<TMP_Text>(FindAnyObjectByType<ResultUI>(), "tipText").text;
            Check("TC-RUN-20", "失敗提示「" + tip + "」", tip.Contains("中間人狙擊手") && tip.Contains("子彈"));
        }

        private IEnumerator Dark()
        {
            yield return Go("Level3");
            bool before = Blackout.IsDark;
            Player.Invulnerable = true;
            Sector sector = LevelManager.Instance.Sectors[Blackout.SectorOf("level3")];
            sector.Activate();
            yield return new WaitForSeconds(1.5f);
            GameObject cover = GameObject.Find("BlackoutCover");
            var image = cover != null ? cover.GetComponent<SpriteRenderer>() : null;
            bool dark = Blackout.IsDark && image != null && image.enabled && image.color.a > 0.99f;
            bool centred = cover != null && Vector2.Distance(cover.transform.position, Player.transform.position) < 0.3f;
            yield return ClearArea(sector);
            yield return new WaitForSeconds(1.2f);
            bool restored = !Blackout.IsDark && image != null && !image.enabled;
            Check("TC-RUN-21", "進場前停電 " + before + "；戰鬥中 " + dark + "，跟著玩家 " + centred + "；清光後恢復 " + restored,
                !before && dark && centred && restored);
        }

        private IEnumerator Covers()
        {
            Data.RecordClear("level3", Rank.B, 300);
            string first = null;
            bool changed = true;
            int removed = 0;
            for (int run = 0; run < 2; run++)
            {
                yield return Go("Level3");
                string hidden = string.Empty;
                Transform root = GameObject.Find("Level3_Map/Covers").transform;
                removed = 0;
                for (int i = 0; i < root.childCount; i++)
                {
                    if (!root.GetChild(i).gameObject.activeSelf)
                    {
                        hidden += i + " ";
                        removed++;
                    }
                }

                changed &= hidden != first;
                first = hidden;
            }

            Check("TC-RUN-22", "第 3 關拿掉 " + removed + " 個掩體，兩場不同 " + changed, removed > 0 && changed);
        }

        private IEnumerator Look()
        {
            if (!Cosmetics.Available)
            {
                Check("TC-RUN-23", "沒有外觀圖片（n7），不顯示外觀功能", true);
                yield break;
            }

            Cosmetic suit = Cosmetics.Suits[1];
            Cosmetic bullet = Cosmetics.Bullets[1];
            Cosmetics.Grant(Data, Cosmetics.Suit, suit);
            Cosmetics.Grant(Data, Cosmetics.Bullet, bullet);
            Cosmetics.Select(Data, Cosmetics.Suit, suit);
            Cosmetics.Select(Data, Cosmetics.Bullet, bullet);
            yield return Go("Level1");
            yield return new WaitForSecondsRealtime(0.3f);
            Sprite[] moves = HeroSkin.LoadMoves(HeroRoster.Current, suit);
            Sprite idle = HeroSkin.Load(HeroRoster.Current, suit, "player");
            Sprite shown = Player.BodyRenderer.sprite;
            bool dressed = shown != null && (shown == idle || System.Array.IndexOf(moves, shown) >= 0);
            int damage = Player.Stats.bulletDamage;
            Cosmetics.Select(Data, Cosmetics.Suit, Cosmetics.Suits[0]);
            Cosmetics.Select(Data, Cosmetics.Bullet, Cosmetics.Bullets[0]);
            Check("TC-RUN-23", "換上「" + suit.Name + "」與「" + bullet.Name + "」：角色圖 " + dressed + "；傷害仍是 " + damage,
                dressed && damage == HeroRoster.Current.BulletDamage && Cosmetics.BulletSprite(bullet) != null);
        }
    }
}
#endif
