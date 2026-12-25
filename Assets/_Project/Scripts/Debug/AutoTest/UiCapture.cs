#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// TC-UI-01 量測（只在編輯器與測試版）：以目前解析度走過每一個畫面，截圖並檢查文字與按鈕有沒有被裁切或超出畫面。
    /// 截圖存到 Logs/ui/寬x高/（編輯器）。使用測試存檔，不影響玩家自己的進度。
    /// </summary>
    public class UiCapture : MonoBehaviour
    {
        private readonly HashSet<string> _known = new HashSet<string>();
        private string _folder;
        private int _shots;
        private int _problems;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/介面截圖（TC-UI-01，Play 中執行）")]
#endif
        public static void Run()
        {
            if (!Application.isPlaying || SaveSystem.Instance == null)
            {
                Debug.LogWarning("[UI] 請先按 Play");
                return;
            }

            var go = new GameObject("UiCapture");
            DontDestroyOnLoad(go);
            var capture = go.AddComponent<UiCapture>();
            capture.StartCoroutine(capture.Walk());
        }

        private IEnumerator Walk()
        {
            TestSave.Use(true);
            yield return Go(GameStateManager.MainMenuScene); // 換解析度後第一個畫面還是舊的大小，先等一次載入
            _folder = "Logs/ui/" + Screen.width + "x" + Screen.height;
            Directory.CreateDirectory(_folder);
            Debug.Log("[UI] 開始 " + Screen.width + "x" + Screen.height);

            yield return Go(GameStateManager.MainMenuScene);
            yield return Shot("01_主選單");
            AutoPlay.Press("開始");
            yield return Shot("02_劇情", 1.2f);
            if (SceneManager.GetActiveScene().name == GameStateManager.MainMenuScene)
            {
                AutoPlay.Press("略過");
                yield return WaitScene(GameStateManager.LevelSelectScene);
                yield return Go(GameStateManager.MainMenuScene);
            }

            foreach (string label in new[] { "設定", "怪物圖鑑", "角色", "製作群" })
            {
                if (AutoPlay.Press(label))
                {
                    yield return Shot("02_" + label);
                    foreach (string tab in label == "怪物圖鑑" ? new[] { "成就", "劇情" }
                        : label == "角色" ? new[] { "幻影", "破壁者", "獵手" } : new string[0])
                    {
                        if (AutoPlay.Press(tab))
                        {
                            yield return Shot("02_" + label + "_" + tab);
                        }
                    }

                    if (!AutoPlay.Press("返回"))
                    {
                        AutoPlay.Press("關閉");
                    }

                    yield return new WaitForSecondsRealtime(0.3f);
                }
            }

            yield return Go(GameStateManager.LevelSelectScene);
            ResourceSystem.Instance.GrantCores(75);
            yield return Shot("03_關卡選擇");
            var select = FindAnyObjectByType<LevelSelectUI>();
            select.OpenSkillTree();
            yield return Shot("04_技能樹");
            AutoPlay.Press("解鎖");
            yield return new WaitForSecondsRealtime(0.2f);
            AutoPlay.Press("解鎖");
            yield return Shot("05_技能樹_已解鎖");
            FindAnyObjectByType<SkillTreeUI>().Close();

            yield return Go("Level1");
            yield return Shot("06_進場", 0.8f);
            yield return Shot("07_戰鬥", 2.5f);
            GameStateManager.Instance.Pause();
            yield return Shot("08_暫停");
            GameStateManager.Instance.Resume();
            yield return new WaitForSecondsRealtime(0.2f);
            yield return EnterBoss();
            LevelManager.Instance.Boss.Parts[0].TakeDamage(9999);
            PlayerController.Instance.Heal(999);
            yield return Shot("09_Boss", 0.8f);
            yield return KillBoss();
            yield return Shot("10_通關結算", 1.5f);
            FindAnyObjectByType<ResultUI>().Retry();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("11_載入中", 0f);
            yield return WaitScene("Level1");
            yield return new WaitForSecondsRealtime(0.5f);
            CombatSystem.ApplyDamage(PlayerController.Instance, 99999);
            while (GameStateManager.Instance.State != GameState.GameOver)
            {
                yield return null;
            }

            yield return Shot("12_失敗結算", 1.5f);
            yield return Replay();
            yield return Extra();
            yield return Kits();
            Debug.Log("[UI] 完成 " + Screen.width + "x" + Screen.height + "：" + _shots + " 張，問題 " + _problems + " 項");
            TestSave.Restore();
            Destroy(gameObject);
        }

        /// <summary>世界地圖：點一關放大，等動畫播完。</summary>
        private static IEnumerator OpenOnMap(string plate)
        {
            Transform site = WorldMapUI.Instance != null ? WorldMapUI.Instance.transform.Find("WorldMap/" + plate) : null;
            if (site != null)
            {
                site.GetComponent<Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(1.5f);
            }
        }

        /// <summary>重玩玩法（FR-10）：第一關已經通關，可以選威脅等級 1；三選一直接打開，不必真的清完一區。</summary>
        private IEnumerator Replay()
        {
            yield return Go(GameStateManager.LevelSelectScene);
            yield return new WaitForSecondsRealtime(0.3f);
            ThreatLevel.Select(1);
            foreach (LevelCardView card in FindObjectsByType<LevelCardView>(FindObjectsSortMode.None))
            {
                if (card.Level != null && card.Level.levelId == "level1")
                {
                    LevelPreviewUI.Instance.Show(card);
                }
            }

            yield return OpenOnMap("Level1");
            yield return Shot("13_威脅等級");
            yield return OpenOnMap("Level3");
            yield return Shot("13_地圖_鎖住的關卡");
            yield return Go("Level1");
            yield return Shot("14_進場_威脅", 0.8f);
            MethodInfo open = typeof(PerkPicker).GetMethod("Open", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int i = 0; i < 3; i++)
            {
                open.Invoke(PerkPicker.Instance, new object[] { PlayerController.Instance });
                yield return Shot("15_三選一_" + (i + 1), 0.8f);
                PerkPicker.Instance.Choose(i);
                yield return new WaitForSecondsRealtime(0.5f);
            }

            yield return Shot("16_強化圖示");
            yield return EnterBoss();
            yield return KillBoss();
            yield return Shot("17_通關結算_威脅", 1.5f);
            foreach (string levelId in new[] { "level3", "level5" }) // 第 1 關的在 10_通關結算
            {
                FindAnyObjectByType<ResultUI>().ShowUnlocks(levelId);
                yield return Shot("17_新開放_" + levelId, 0.3f);
            }

            ThreatLevel.Select(0);
        }

        /// <summary>角色專屬戰鬥（FR-12）：選擇角色、四棵技能樹、每名角色在關卡中的技能列、揮擊與專屬技能。</summary>
        private IEnumerator Kits()
        {
            HeroKits.AllowInTests = true;
            SkillSystem.Instance.Reload();
            ResourceSystem.Instance.GrantCores(200);
            ResourceSystem.Instance.GrantChips(10);
            yield return Go(GameStateManager.LevelSelectScene);
            HeroPicker.Instance.Open();
            yield return Shot("40_選擇角色_專屬", 0.3f);
            HeroPicker.Instance.Close();
            FindAnyObjectByType<LevelSelectUI>().OpenSkillTree();
            HeroSkillTree tree = FindAnyObjectByType<SkillTreeUI>().Heroes;
            SkillSystem.Instance.TryUnlock("agent_pulse");
            SkillSystem.Instance.TryUnlock("agent_backup");
            SkillSystem.Instance.TryUnlock("agent_armor");
            foreach (Hero hero in HeroRoster.All)
            {
                tree.Show(hero);
                yield return Shot("41_技能樹_" + hero.Name, 0.3f);
            }

            FindAnyObjectByType<SkillTreeUI>().Close();
            foreach (Hero hero in HeroRoster.All)
            {
                HeroRoster.Select(SaveSystem.Instance.Data, hero);
                yield return Go("Level1");
                PlayerKit kit = PlayerController.Instance.Kit;
                yield return Shot("42_進場_" + hero.Name, 1.5f);
                kit.Melee.Tick(0f, true, false); // 揮一下，之後由 PlayerKit 接著播完
                yield return Shot("43_近戰_" + hero.Name, kit.MeleeSeconds * 0.4f);
                yield return new WaitForSecondsRealtime(kit.MeleeSeconds);
                kit.TryExclusive();
                yield return Shot("44_專屬技能_" + hero.Name, 0.15f);
            }

            HeroRoster.Select(SaveSystem.Instance.Data, HeroRoster.Default);
            HeroKits.AllowInTests = false;
            SkillSystem.Instance.Reload();
        }

        /// <summary>n2–n7 新增的畫面：挑戰視窗、角色、外觀、輕鬆模式、岔路、停電區、失敗原因與競技場。</summary>
        private IEnumerator Extra()
        {
            SaveData save = SaveSystem.Instance.Data;
            for (int level = 1; level <= 5; level++)
            {
                save.RecordClear("level" + level, Rank.A, 200 + level * 20);
            }

            ResourceSystem.Instance.GrantChips(20);
            yield return Go(GameStateManager.LevelSelectScene);
            yield return Shot("18_關卡選擇_全部開放");
            ChallengeUI challenge = ChallengeUI.Instance;
            challenge.OpenMissions();
            yield return Shot("19_任務", 0.3f);
            challenge.OpenRules();
            challenge.Toggle(RunRule.NoRepair);
            challenge.Toggle(RunRule.Fragile);
            yield return Shot("20_規則", 0.3f);
            challenge.OpenDaily();
            yield return Shot("21_每日挑戰", 0.3f);
            challenge.OpenArena();
            yield return Shot("22_競技場", 0.3f);
            challenge.CloseWindow();
            yield return Shot("23_規則已選", 0.3f);
            RunRules.Select(RunRule.None);
            challenge.ToggleEasy();
            yield return Shot("24_輕鬆模式", 0.3f);
            challenge.ToggleEasy();

            HeroPicker.Instance.Open();
            yield return Shot("25_選擇角色", 0.3f);
            if (Cosmetics.Available)
            {
                var shop = FindAnyObjectByType<CosmeticShop>(FindObjectsInactive.Include);
                shop.Open();
                yield return Shot("26_外觀", 0.3f);
                Click(shop, "suit_crimson");
                yield return Shot("27_外觀_確認購買", 0.3f);
                Click(shop, "suit_crimson");
                Click(shop, "bullet_ember");
                Click(shop, "bullet_ember");
                yield return Shot("28_外觀_已購買", 0.3f);
                shop.Close();
            }

            HeroRoster.Select(save, HeroRoster.Find("breaker"));
            yield return Go("Level1");
            PlayerController.Instance.Invulnerable = true;
            for (int i = 0; i < 2; i++)
            {
                LevelManager.Instance.Sectors[i].ForceClear();
            }

            yield return new WaitForSecondsRealtime(0.5f);
            if (RouteFork.Instance != null)
            {
                Vector2 door = RouteFork.Instance.Entry.transform.position;
                Vector2 room = LevelManager.Instance.Sectors[1].transform.position;
                PlayerController.Instance.Teleport(Vector2.Lerp(door, room, 0.45f));
            }

            yield return Shot("29_岔路", 1.8f);

            yield return Go("Level3");
            PlayerController.Instance.Invulnerable = true;
            LevelManager.Instance.Sectors[0].Activate();
            yield return Shot("30_停電區", 2.5f);
            PlayerController.Instance.Invulnerable = false;
            CombatSystem.ApplyDamage(PlayerController.Instance, 99999, new DamageSource("adversarial_sniper", DamageWay.Bullet));
            while (GameStateManager.Instance.State != GameState.GameOver)
            {
                yield return null;
            }

            yield return Shot("31_失敗原因", 1.5f);

            foreach (ArenaKind kind in new[] { ArenaKind.Endless, ArenaKind.BossRush })
            {
                yield return Go(GameStateManager.LevelSelectScene);
                ChallengeUI.Instance.StartArena(kind);
                yield return WaitScene("Level5");
                PlayerController.Instance.Invulnerable = true;
                yield return Shot("32_競技場_" + kind, 5f);
                PlayerController.Instance.Invulnerable = false;
                CombatSystem.ApplyDamage(PlayerController.Instance, 99999);
                while (GameStateManager.Instance.State != GameState.GameOver)
                {
                    yield return null;
                }

                yield return Shot("33_競技場結算_" + kind, 1.5f);
            }

            HeroRoster.Select(save, HeroRoster.Default);
        }

        private static void Click(Component root, string button)
        {
            Transform target = root.transform.Find(button);
            if (target != null)
            {
                target.GetComponent<Button>().onClick.Invoke();
            }
        }

        private static IEnumerator EnterBoss()
        {
            JumpToBoss();
            BossController boss = LevelManager.Instance.Boss;
            float limit = 8f;
            while (!boss.IsActivated && limit > 0f)
            {
                limit -= Time.unscaledDeltaTime;
                yield return null;
            }

            yield return new WaitForSecondsRealtime(1.5f);
        }

        private static IEnumerator KillBoss()
        {
            LevelManager.Instance.Boss.TakeDamage(99999);
            while (GameStateManager.Instance.State != GameState.Victory)
            {
                yield return null;
            }
        }

        private static void JumpToBoss()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            foreach (Sector sector in FindObjectsByType<Sector>(FindObjectsSortMode.None))
            {
                if (sector.Type == SectorType.Boss)
                {
                    typeof(LevelManager).GetField("debugStartSector", flags).SetValue(LevelManager.Instance, sector.Index);
                    typeof(LevelManager).GetMethod("ApplyDebugStart", flags).Invoke(LevelManager.Instance, null);
                    PlayerController.Instance.Teleport(sector.GetComponent<Collider2D>().bounds.center + Vector3.left * 6f);
                }
            }
        }

        private static IEnumerator Go(string scene)
        {
            SceneLoader.Load(scene);
            yield return WaitScene(scene);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private static IEnumerator WaitScene(string scene)
        {
            yield return null;
            while (SceneLoader.Instance.IsLoading || SceneManager.GetActiveScene().name != scene)
            {
                yield return null;
            }
        }

        private IEnumerator Shot(string label, float delay = 0.6f)
        {
            if (delay > 0f)
            {
                yield return new WaitForSecondsRealtime(delay);
            }

            Inspect(label);
            InspectToast(label);
            _shots++;
            ScreenCapture.CaptureScreenshot(_folder + "/" + label + ".png");
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(0.15f);
        }

        /// <summary>找出被截斷、溢出或超出畫面的文字與按鈕。捲動區裡的內容不檢查。</summary>
        private void Inspect(string label)
        {
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            foreach (TextMeshProUGUI text in FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
            {
                if (string.IsNullOrWhiteSpace(text.text) || Hidden(text.transform))
                {
                    continue;
                }

                text.ForceMeshUpdate();
                Bounds bounds = text.textBounds;
                Rect rect = text.rectTransform.rect;
                float margin = text.fontSize * 0.5f; // 行高比框略高不會被裁切，只抓真正超出的
                if (text.isTextTruncated || bounds.min.x < rect.xMin - margin || bounds.max.x > rect.xMax + margin ||
                    bounds.min.y < rect.yMin - margin || bounds.max.y > rect.yMax + margin)
                {
                    Report(label, text.transform, "文字放不下：" + text.text);
                }

                Vector3 min = text.transform.TransformPoint(bounds.min);
                Vector3 max = text.transform.TransformPoint(bounds.max);
                if (Outside(min, max))
                {
                    Report(label, text.transform, "文字超出畫面：" + text.text);
                }
            }

            foreach (Button button in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (Hidden(button.transform))
                {
                    continue;
                }

                ((RectTransform)button.transform).GetWorldCorners(corners);
                if (Outside(corners[0], corners[2]))
                {
                    Report(label, button.transform, "按鈕超出畫面");
                }
            }
        }

        /// <summary>成就提示隨時可能跳出，不可以蓋住按鈕或文字。暫停與角色技能樹不顯示，所以不檢查。</summary>
        private void InspectToast(string label)
        {
            GameObject toast = GameObject.Find("AchievementToast");
            if (toast == null || ProgressTracker.ToastHeld)
            {
                return;
            }

            var corners = new Vector3[4];
            ((RectTransform)toast.transform.Find("Panel")).GetWorldCorners(corners);
            Rect area = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            foreach (Button button in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                if (!Hidden(button.transform) && area.Overlaps(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y)))
                {
                    Report(label, button.transform, "按鈕會被成就提示蓋住");
                }
            }

            foreach (TextMeshProUGUI text in FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
            {
                if (string.IsNullOrWhiteSpace(text.text) || Hidden(text.transform) || text.transform.IsChildOf(toast.transform))
                {
                    continue;
                }

                Vector3 min = text.transform.TransformPoint(text.textBounds.min);
                Vector3 max = text.transform.TransformPoint(text.textBounds.max);
                if (area.Overlaps(Rect.MinMaxRect(min.x, min.y, max.x, max.y)))
                {
                    Report(label, text.transform, "文字會被成就提示蓋住：" + text.text);
                }
            }
        }

        private static bool Outside(Vector3 min, Vector3 max)
        {
            return min.x < -1f || min.y < -1f || max.x > Screen.width + 1f || max.y > Screen.height + 1f;
        }

        private static bool Hidden(Transform target)
        {
            if (target.GetComponentInParent<RectMask2D>() != null || target.GetComponentInParent<Mask>() != null)
            {
                return true;
            }

            var canvas = target.GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.enabled || canvas.rootCanvas.renderMode == RenderMode.WorldSpace)
            {
                return true;
            }

            foreach (CanvasGroup group in target.GetComponentsInParent<CanvasGroup>())
            {
                if (group.alpha < 0.01f)
                {
                    return true;
                }
            }

            return false;
        }

        private void Report(string label, Transform target, string problem)
        {
            string path = target.name;
            for (Transform parent = target.parent; parent != null; parent = parent.parent)
            {
                path = parent.name + "/" + path;
            }

            if (_known.Add(path + problem))
            {
                _problems++;
                Debug.LogWarning("[UI] " + label + "：" + problem.Replace("\n", "↵") + "（" + path + "）");
            }
        }
    }
}
#endif
