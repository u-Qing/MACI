#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 角色與岔路量測（FR-11，只在編輯器與測試版）：四名角色的數值與外觀、關卡 1–4 兩條路線各走一次、
    /// 以及自動測試預設不開岔路。Play 中從選單執行，約 2 分鐘。
    /// </summary>
    public class HeroRouteProbe : ProbeBase
    {
        private bool _allowed;
        private bool _perks;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/角色與岔路量測（Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<HeroRouteProbe>();
        }

        protected override string Prefix
        {
            get { return "[HeroRoute]"; }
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
            HeroRoster.TestHero = null;
        }

        private static PlayerController Actor
        {
            get { return PlayerController.Instance; }
        }

        protected override IEnumerator Steps()
        {
            foreach (Hero hero in HeroRoster.All)
            {
                yield return CheckHero(hero);
            }

            HeroRoster.TestHero = null;
            Extras.AllowInTests = false;
            yield return Go("Level1");
            Actor.Invulnerable = true;
            yield return ClearArea(LevelManager.Instance.Sectors[0]);
            yield return ClearArea(LevelManager.Instance.Sectors[1]);
            yield return new WaitForSeconds(0.3f);
            Check("TC-RTE-01", "自動測試預設不開岔路", RouteFork.Instance.Phase == RoutePhase.Closed && LevelManager.Instance.Sectors.Count == 4);

            Extras.AllowInTests = true;
            Extras.Perks = false; // 強化另外由 RunProbe 量測
            for (int level = 1; level <= 4; level++)
            {
                yield return TakeRoute("Level" + level);
                yield return SkipRoute("Level" + level);
            }
        }

        private IEnumerator CheckHero(Hero hero)
        {
            Extras.AllowInTests = true;
            HeroRoster.TestHero = hero;
            yield return Go("Level1");
            PlayerStats stats = Actor.Stats;
            bool numbers = Actor.Hp == hero.MaxHp && Actor.MaxHp == hero.MaxHp && stats.bulletDamage == hero.BulletDamage &&
                           Mathf.Approximately(stats.moveSpeed, hero.MoveSpeed) && Mathf.Approximately(stats.fireRate, hero.FireRate) &&
                           Actor.Modifiers.Pellets == hero.Pellets && Actor.Modifiers.Pierce == hero.Pierce;
            Check("TC-HER-01", hero.Name + "：HP " + Actor.Hp + "，數值與設定相同", numbers);

            Vector2 start = Actor.transform.position;
            Script.Aim = start + Vector2.right * 8f;
            Script.Fire = true;
            yield return new WaitForSeconds(0.15f);
            int bullets = 0;
            foreach (Projectile bullet in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                bullets += bullet.isActiveAndEnabled ? 1 : 0;
            }

            Script.Fire = false;
            Script.Aim = null;
            Check("TC-HER-02", hero.Name + "：一次射出 " + bullets + " 顆", bullets == 1 + hero.Pellets * 2);
            bool look = hero == HeroRoster.Default || Actor.BodyRenderer.sprite != null && HeroSkin.LoadMoves(hero, null) != null;
            Check("TC-HER-03", hero.Name + "：圖片齊全", look);
        }

        private IEnumerator OpenFork(string scene)
        {
            yield return Go(scene);
            Actor.Invulnerable = true;
            yield return ClearArea(LevelManager.Instance.Sectors[0]);
            yield return ClearArea(LevelManager.Instance.Sectors[1]);
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator TakeRoute(string scene)
        {
            yield return OpenFork(scene);
            RouteFork fork = RouteFork.Instance;
            Sector main = LevelManager.Instance.Sectors[fork.ReplacedIndex];
            Sector boss = Area(SectorType.Boss);
            Check("TC-RTE-02", scene + " 清光封鎖戰後岔路開放", fork.Phase == RoutePhase.Open);

            Actor.Teleport(fork.Branch.transform.position);
            yield return new WaitForSeconds(0.3f);
            Check("TC-RTE-03", scene + " 走進岔路後，一般路線關閉",
                fork.Fighting && main.State == Sector.Phase.Cleared && LevelManager.Instance.CurrentSector == fork.Branch);

            int chips = Actor.Modifiers.BonusChips;
            yield return ClearArea(fork.Branch);
            yield return null;
            RouteConfig config = LevelManager.Instance.Level.route;
            Check("TC-RTE-04", scene + " 清光岔路：晶片 +" + (Actor.Modifiers.BonusChips - chips) + "、修復包",
                Actor.Modifiers.BonusChips - chips == config.bonusChips && FindAnyObjectByType<RepairPickup>() != null);

            Actor.Teleport(fork.Way.position);
            yield return new WaitForSeconds(0.3f);
            if (boss.State == Sector.Phase.Waiting)
            {
                // 穿過出口：往 Boss 房間的方向再走 3 單位
                Vector2 way = (Vector2)fork.Way.position;
                Vector2 side = fork.Way.right * Mathf.Sign(Vector2.Dot(fork.Way.right, (Vector2)boss.transform.position - way));
                Script.Direction = side.normalized;
                yield return new WaitForSeconds(1.2f);
                Script.Direction = Vector2.zero;
            }

            Check("TC-RTE-05", scene + " 從岔路走到 Boss 區", boss.State == Sector.Phase.Running);
            yield return Win(false);
            Check("TC-RTE-06", scene + " 走岔路可以通關，額外晶片 " + LevelManager.Instance.LastResult.ChipsFromExtras,
                LevelManager.Instance.LastResult.Victory && LevelManager.Instance.LastResult.ChipsFromExtras >= config.bonusChips);
        }

        private IEnumerator SkipRoute(string scene)
        {
            yield return OpenFork(scene);
            RouteFork fork = RouteFork.Instance;
            LevelManager.Instance.Sectors[fork.ReplacedIndex].Activate();
            yield return new WaitForSeconds(0.2f);
            Check("TC-RTE-07", scene + " 走一般路線後，岔路關閉",
                fork.Phase == RoutePhase.Skipped && !fork.Entry.IsOpen && LevelManager.Instance.Sectors[fork.ReplacedIndex].State != Sector.Phase.Waiting);
        }
    }
}
#endif
