#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 擴充版展示影片的素材：從全新的測試存檔開始，照正常流程玩到結局，核心與晶片都是實際打到的。
    /// 五關依序由特務、幻影、破壁者、獵手、特務出場；第 2、4 關走岔路，其他走一般路線。
    /// 通關後再錄任務、挑戰規則、每日挑戰、外觀、無盡模式、威脅等級與主選單的各個畫面。檔名用 y 開頭。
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
            HeroRoster.TestHero = null;
            SkillSystem.Instance.Reload();
            yield return Go(GameStateManager.MainMenuScene);
            HideDevelopmentLabel();
            yield return new WaitForSecondsRealtime(0.7f);

            Roll("y01_start");
            yield return Hold(4f);
            yield return Click(Named("Start"));
            yield return Hold(3.5f);
            foreach (string next in new[] { "下一頁", "下一頁", "下一頁", "出發" })
            {
                yield return Click(Find(next));
                yield return Hold(next == "出發" ? 0f : 3f);
            }

            yield return WaitScene(GameStateManager.LevelSelectScene);
            yield return Hold(2.5f);
            yield return EnterOnMap(1);
            Cut();

            for (int number = 1; number <= 5; number++)
            {
                if (number > 1)
                {
                    yield return Between(number, HeroRoster.Find(TourHeroes[number - 1]));
                }

                AutoPilot.TakeFork = number == 2 || number == 4;
                Roll("y" + number + "2_level" + number);
                Debug.Log("[Film] " + TourHeroes[number - 1] + " 關卡 " + number);
                yield return Battle(number == 1, number == 2, -1);
                AutoPilot.TakeFork = false;
                yield return Hold(5f);
                Cut();
            }

            yield return Ending("y60_ending");
            yield return AfterEnding();
            yield return Endless();
            yield return MenuPages();
            HeroKits.AllowInTests = false;
        }

        // ---------------- 關卡之間 ----------------

        /// <summary>回世界地圖看解鎖過程、換角色、解鎖技能，再從地圖進下一關。第一次多示範重置。</summary>
        private IEnumerator Between(int number, Hero hero)
        {
            Roll("y" + (number - 1) + "8_between");
            yield return Hold(0.3f);
            yield return Click(Find("返回關卡選擇"));
            _pointer.Show(false);
            yield return WaitScene(GameStateManager.LevelSelectScene);
            Debug.Log("[Film] 世界地圖");
            yield return Hold(4f);
            if (number == 2)
            {
                yield return OpenTree();
                yield return BuySkills(1);
                Debug.Log("[Film] 重置");
                Button reset = Get<Button>(FindAnyObjectByType<SkillTreeUI>().Heroes, "_reset");
                yield return Click(reset);
                yield return Hold(1.4f);
                yield return Click(reset);
                yield return Hold(1.6f);
                yield return Click(Find("返回"));
                yield return Hold(0.6f);
            }

            Debug.Log("[Film] 選擇角色");
            yield return Click(HeroPicker.Instance.GetComponent<Button>());
            yield return Hold(1.6f);
            yield return Click(Named("Hero_" + hero.Id));
            yield return Hold(1.4f);
            yield return Click(Find("完成"));
            yield return Hold(0.6f);
            yield return OpenTree();
            yield return BuySkills(7);
            yield return Hold(1f);
            yield return Click(Find("返回"));
            yield return Hold(0.6f);
            yield return EnterOnMap(number);
            Cut();
        }

        private IEnumerator OpenTree()
        {
            Debug.Log("[Film] 技能樹");
            yield return Click(Named("SkillTree"));
            yield return Hold(1.2f);
        }

        /// <summary>依序按買得起的「解鎖」，最多按幾個；先 Q、E、R，再近戰與被動，最後是進階。</summary>
        private IEnumerator BuySkills(int most)
        {
            HeroSkillTree tree = FindAnyObjectByType<SkillTreeUI>().Heroes;
            var cards = Get<IList>(tree, "_cards");
            for (int i = 0; cards != null && i < cards.Count && most > 0; i++)
            {
                object card = cards[i];
                var node = card.GetType().GetField("Node").GetValue(card) as SkillNodeData;
                var button = card.GetType().GetField("Button").GetValue(card) as Button;
                if (node != null && SkillSystem.Instance.CheckUnlock(node.id) == UnlockCheck.Ok)
                {
                    Debug.Log("[Film] 解鎖 " + node.displayName);
                    yield return Click(button, 0.2f);
                    yield return Hold(0.6f);
                    most--;
                }
            }
        }

        private IEnumerator EnterOnMap(int number)
        {
            yield return FocusOnMap(number);
            yield return Hold(1.2f);
            yield return Click(Find("進入關卡"));
            _pointer.Show(false);
            yield return WaitScene("Level" + number);
        }

        private IEnumerator FocusOnMap(int number)
        {
            Transform site = WorldMapUI.Instance != null ? WorldMapUI.Instance.transform.Find("WorldMap/Level" + number) : null;
            Debug.Log("[Film] 地圖點第 " + number + " 關");
            yield return Click(site != null ? site.GetComponent<Button>() : null);
            yield return Hold(1.6f);
        }

        // ---------------- 通關之後 ----------------

        private IEnumerator AfterEnding()
        {
            yield return Go(GameStateManager.LevelSelectScene);
            yield return new WaitForSecondsRealtime(1f);
            Roll("y70_challenge");
            yield return Hold(1.5f);
            yield return Click(HeroPicker.Instance.GetComponent<Button>());
            yield return Hold(1f);
            Debug.Log("[Film] 外觀");
            yield return Click(Find("外觀"));
            yield return Hold(3f);
            yield return Click(Find("返回"));
            yield return Hold(0.4f);
            yield return Click(Find("完成"));
            yield return Hold(0.4f);
            foreach (string name in new[] { "Missions", "Rules", "Daily" })
            {
                Debug.Log("[Film] 視窗 " + name);
                yield return Click(Named(name));
                yield return Hold(3f);
                yield return Click(Named("Close"));
                yield return Hold(0.4f);
            }

            Debug.Log("[Film] 威脅等級");
            yield return FocusOnMap(1);
            yield return Click(Get<Button>(FindAnyObjectByType<ThreatPicker>(), "_more"));
            yield return Hold(2.2f);
            yield return Click(Find("進入關卡"));
            _pointer.Show(false);
            yield return WaitScene("Level1");
            var pilot = new GameObject("AutoPilot").AddComponent<AutoPilot>();
            pilot.AimSeconds = 0.05f;
            PerkPicker.Instance.AutoPick = true;
            yield return Hold(16f);
            Destroy(pilot.gameObject);
            Cut();
            ThreatLevel.Select(0);
        }

        private IEnumerator Endless()
        {
            yield return Go(GameStateManager.LevelSelectScene);
            yield return new WaitForSecondsRealtime(1f);
            Roll("y80_endless");
            yield return Hold(0.8f);
            yield return Click(Named("Arena"));
            yield return Hold(3f);
            yield return Click(Named("Start", "Endless"));
            _pointer.Show(false);
            yield return WaitScene("Level5");
            Debug.Log("[Film] 無盡模式");
            var pilot = new GameObject("AutoPilot").AddComponent<AutoPilot>();
            pilot.AimSeconds = 0.05f;
            yield return Hold(30f);
            Destroy(pilot.gameObject);
            Cut();
        }

        private IEnumerator MenuPages()
        {
            yield return Go(GameStateManager.MainMenuScene);
            HideDevelopmentLabel();
            yield return new WaitForSecondsRealtime(0.7f);
            Roll("y90_menus");
            yield return Hold(2f);
            Debug.Log("[Film] 角色頁");
            yield return Click(Find("角色"));
            yield return Hold(2.5f);
            Button[] tabs = Get<Button[]>(FindAnyObjectByType<CharactersUI>(), "tabs");
            for (int i = 1; tabs != null && i < tabs.Length; i++)
            {
                yield return Click(tabs[i]);
                yield return Hold(2f);
            }

            yield return Click(Find("返回"));
            yield return Hold(0.6f);
            Debug.Log("[Film] 圖鑑");
            yield return Click(Find("怪物圖鑑"));
            yield return Hold(1.6f);
            Button[] cells = Get<Button[]>(FindAnyObjectByType<DatabaseUI>(), "cells");
            foreach (int index in new[] { 4, 13, 20 })
            {
                if (cells != null && index < cells.Length)
                {
                    yield return Click(cells[index]);
                    yield return Hold(1.5f);
                }
            }

            yield return Click(Find("返回"));
            yield return Hold(0.6f);
            Debug.Log("[Film] 成就");
            yield return Click(Find("成就"));
            yield return Hold(3.2f);
            yield return Click(Find("返回"));
            yield return Hold(0.6f);
            Debug.Log("[Film] 設定");
            yield return Click(Find("設定"));
            yield return Hold(1f);
            yield return Drag(Get<Slider>(FindAnyObjectByType<SettingsUI>(), "musicSlider"), 0.5f);
            yield return Drag(Get<Slider>(FindAnyObjectByType<SettingsUI>(), "musicSlider"), 0.9f);
            yield return Hold(1f);
            yield return Click(Find("返回"));
            yield return Hold(1f);
            Cut();
        }

        /// <summary>用物件名稱找畫面上可以按的按鈕；同名時用上一層的名稱區分。</summary>
        private static Button Named(string name, string parent = null)
        {
            foreach (Button button in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (button.name == name && button.isActiveAndEnabled && button.interactable && (parent == null || button.transform.parent.name == parent))
                {
                    return button;
                }
            }

            return null;
        }
    }
}
#endif
