#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 擴充版展示影片的素材：新主選單、角色頁、世界地圖、技能樹，以及四名角色輪流打五關（專屬技能、Boss 大招、岔路）。
    /// 測試存檔直接設成五關都通關，角色、詞綴與挑戰才會全部開放。檔名用 x 開頭，和 v1.0 的素材分開。
    /// </summary>
    public partial class DemoFilm
    {
        private static readonly string[] TourHeroes = { "agent", "phantom", "breaker", "hunter", "agent" };

        private static bool _tour;

        [UnityEditor.MenuItem("CyberInvasion/工具/錄製擴充版展示影片（Play 中執行）")]
        private static void RunTour()
        {
            _only = null;
            _tour = true;
            Launch<DemoFilm>();
        }

        private IEnumerator Tour()
        {
            HeroKits.AllowInTests = true;
            SaveData save = SaveSystem.Instance.Data;
            for (int i = 1; i <= 5; i++)
            {
                save.playerData.bestRank["level" + i] = "A";
                save.playerData.bestTimeSec["level" + i] = 150;
            }

            save.progress.levelsCleared = 5;
            SkillSystem.Instance.Reload();
            ResourceSystem.Instance.GrantCores(4000);
            ResourceSystem.Instance.GrantChips(60);

            yield return TourMenu();
            yield return TourMap();
            yield return TourTree();
            for (int i = 0; i < TourHeroes.Length; i++)
            {
                yield return TourLevel(i + 1, HeroRoster.Find(TourHeroes[i]));
            }

            HeroRoster.TestHero = null;
            HeroKits.AllowInTests = false;
        }

        private IEnumerator TourMenu()
        {
            yield return Go(GameStateManager.MainMenuScene);
            HideDevelopmentLabel();
            yield return new WaitForSecondsRealtime(0.7f);
            Roll("x1_menu");
            yield return Hold(5f);
            Debug.Log("[Film] 角色頁");
            yield return Click(Find("角色"));
            yield return Hold(2.5f);
            Button[] tabs = Get<Button[]>(FindAnyObjectByType<CharactersUI>(), "tabs");
            for (int i = 1; tabs != null && i < tabs.Length; i++)
            {
                yield return Click(tabs[i]);
                yield return Hold(2.2f);
            }

            yield return Click(Find("返回"));
            yield return Hold(1f);
            Cut();
        }

        private IEnumerator TourMap()
        {
            yield return Go(GameStateManager.LevelSelectScene);
            Roll("x2_map");
            yield return Hold(3f);
            foreach (string plate in new[] { "Level2", "Level5" })
            {
                Transform site = WorldMapUI.Instance != null ? WorldMapUI.Instance.transform.Find("WorldMap/" + plate) : null;
                Debug.Log("[Film] 世界地圖 " + plate);
                yield return Click(site != null ? site.GetComponent<Button>() : null);
                yield return Hold(3f);
                WorldMapUI.Instance.ShowOverview();
                yield return Hold(1.2f);
            }

            Debug.Log("[Film] 選擇角色");
            yield return Click(HeroPicker.Instance.GetComponent<Button>());
            yield return Hold(4f);
            yield return Click(Find("完成"));
            yield return Hold(0.6f);
            Debug.Log("[Film] 競技場");
            yield return Click(Find("競技場"));
            yield return Hold(4f);
            Cut();
        }

        /// <summary>四棵技能樹；翻頁時把每一棵都解鎖，後面的關卡才看得到完整的招式。</summary>
        private IEnumerator TourTree()
        {
            yield return Go(GameStateManager.LevelSelectScene);
            Roll("x3_tree");
            yield return Hold(0.6f);
            yield return Click(Find("技能樹"));
            _pointer.Show(false);
            yield return Hold(1f);
            HeroSkillTree tree = FindAnyObjectByType<SkillTreeUI>().Heroes;
            foreach (Hero hero in HeroRoster.All)
            {
                Debug.Log("[Film] 技能樹 " + hero.Name);
                tree.Show(hero);
                yield return Hold(1.2f);
                for (int pass = 0; pass < 2; pass++) // 進階技能要先有基礎
                {
                    foreach (SkillNodeData node in HeroSkills.NodesOf(hero))
                    {
                        if (SkillSystem.Instance.TryUnlock(node.id))
                        {
                            yield return Hold(0.08f);
                        }
                    }
                }

                yield return Hold(1.4f);
            }

            Cut();
        }

        private IEnumerator TourLevel(int number, Hero hero)
        {
            HeroRoster.TestHero = hero;
            SkillSystem.Instance.Reload();
            yield return Go("Level" + number);
            Roll("x" + (number + 3) + "_level" + number);
            Debug.Log("[Film] " + hero.Name + " 關卡 " + number);
            yield return Battle(false, false, -1);
            yield return Hold(5f);
            Cut();
        }
    }
}
#endif
