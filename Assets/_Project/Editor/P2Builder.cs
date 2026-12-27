using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// P2 內容，由選單 CyberInvasion/7 呼叫：
    /// - 24 種怪物（MonsterFactory）；關卡 1、2 的波次加入特化與菁英怪（FR-4.4）
    /// - 五關地圖（MapBuilder）；關卡 3、4 與第五關（FR-1.2、1.3；第五關的守關者由 P3Builder 建立）
    /// - 小地圖（FR-1.8）、技能樹分支與升級（FR-3.3、3.5）、晶片顯示、關卡選擇縮圖
    /// - Sandbox 加入怪物測試場（TC-ENM-02）
    /// 數值資產已存在就不覆蓋；地圖每次依 Data/Maps 的文字檔重建。
    /// </summary>
    internal static class P2Builder
    {
        private const string Game = Paths.Art + "/Game";
        private const string SkillDir = Paths.Data + "/Skills";

        internal static readonly string[] BossPrefabs =
        {
            "Boss_NeuronCore", "Boss_RansomMother", "Boss_ByzantineCore", "Boss_QuantumMother", "Boss_RootGenesis"
        };

        // 每關：近戰、遠程、特化、菁英
        private static readonly string[] EnemyPrefabs =
        {
            "Enemy_TrojanHorse", "Enemy_PacketBlocker", "Enemy_PhishingPacket", "Enemy_OverfitPhantom",
            "Enemy_ZombieProcess", "Enemy_MitmSniper", "Enemy_FirewallStalker", "Enemy_DeadlockStalker",
            "Enemy_NullPointer", "Enemy_HashSpecter", "Enemy_NatPhantom", "Enemy_RootGhost",
            "Enemy_ZeroDay", "Enemy_AdversarialSniper", "Enemy_LogicBomb", "Enemy_AptStalker",
            "Enemy_ReplicatingWorm", "Enemy_Sentinel", "Enemy_GarbageCollector", "Enemy_TicketForger"
        };

        internal static void Build(StringBuilder report)
        {
            foreach (string name in new[] { "Player", "UI_Gameplay", "UI_Result", "Enemy_MitmSniper", "Boss_RansomMother" })
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(Paths.Prefabs + "/" + name + ".prefab") == null)
                {
                    throw new InvalidOperationException("找不到 prefab「" + name + "」。請先依序執行選單 CyberInvasion/1、2、3、4。");
                }
            }

            EnsureSkills(report);
            MonsterFactory.EnsureAll(report);
            EnsureLevels(report);
            RouteBuilder.EnsureData(report);
            HeroInstaller.Import(report);
            ExtraArtInstaller.Import(report);
            AssetDatabase.SaveAssets();

            ArtInstaller.EditPrefabAt(Paths.Prefabs + "/UI_Gameplay.prefab", "UI_Gameplay（小地圖、晶片）", report, AddMinimap);
            for (int level = 1; level <= BossPrefabs.Length; level++)
            {
                BuildLevelScene(level, report);
            }

            ArtInstaller.EditScene("LevelSelect", report, scene =>
            {
                GameObject ui = TestSceneBuilder.FindRoot(scene, "UI_LevelSelect");
                if (ui == null)
                {
                    return false;
                }

                TMP_FontAsset font = EditorKit.FindChineseFont();
                EditorKit.Sprites sprites = EditorKit.PlaceholderSprites();
                FitLevelCards(ui, font);
                BuildSkillTree(ui, sprites, font);
                return true;
            });
            ArtInstaller.EditScene(Paths.SandboxScene, report, AddMonsterLab);
            report.AppendLine("✔ 怪物共 " + (EnemyPrefabs.Length + BossPrefabs.Length) + " 種（近戰 5、遠程 5、特化 5、菁英 5、Boss 5）");
        }

        // =====================================================================
        // 技能分支（FR-3.3）：6 個基礎節點各接 1 個進階節點，花費 40
        // =====================================================================

        private static void EnsureSkills(StringBuilder report)
        {
            var database = AssetDatabase.LoadAssetAtPath<SkillDatabase>(Paths.Resources + "/SkillDatabase.asset");
            if (database == null)
            {
                throw new InvalidOperationException("找不到 Resources/SkillDatabase。請先執行選單 CyberInvasion/4。");
            }

            var nodes = new List<SkillNodeData>();
            foreach (string id in new[] { "skill_shockwave", "skill_shield", "skill_overload", "skill_armor", "skill_power", "skill_magnet" })
            {
                SkillNodeData node = database.Find(id);
                if (node == null)
                {
                    throw new InvalidOperationException("SkillDatabase 缺少 " + id);
                }

                nodes.Add(node);
            }

            nodes.Add(Advanced("Skill_Aftershock", "skill_aftershock", "餘震", "衝擊波半徑 +1.5", SkillEffect.ShockwaveRadius, 1.5f, nodes[0], report));
            nodes.Add(Advanced("Skill_Barrier", "skill_barrier", "強化護盾", "電磁護盾多吸收 20 傷害", SkillEffect.ShieldAmount, 20f, nodes[1], report));
            nodes.Add(Advanced("Skill_Overclock", "skill_overclock", "超頻核心", "過載時間 +2 秒", SkillEffect.OverloadDuration, 2f, nodes[2], report));
            nodes.Add(Advanced("Skill_Nanites", "skill_nanites", "奈米修復", "每擊敗一隻怪物回復 2 HP", SkillEffect.KillHeal, 2f, nodes[3], report));
            nodes.Add(Advanced("Skill_Rapid", "skill_rapid", "高速彈匣", "射速 +15%", SkillEffect.FireRate, 0.15f, nodes[4], report));
            nodes.Add(Advanced("Skill_Light", "skill_light", "輕量化", "移動速度 +10%", SkillEffect.MoveSpeed, 0.1f, nodes[5], report));

            if (database.skills.Length < nodes.Count)
            {
                database.skills = nodes.ToArray();
                EditorUtility.SetDirty(database);
                report.AppendLine("✔ 技能樹：6 個基礎＋6 個進階節點");
            }
        }

        private static SkillNodeData Advanced(string file, string id, string displayName, string description, SkillEffect effect,
            float value, SkillNodeData prerequisite, StringBuilder report)
        {
            return Level1Builder.EnsureAsset<SkillNodeData>(SkillDir + "/" + file + ".asset", s =>
            {
                s.id = id;
                s.displayName = displayName;
                s.description = description;
                s.type = SkillType.Passive;
                s.effect = effect;
                s.cost = 40;
                s.cooldown = 0f;
                s.value = value;
                s.radius = 0f;
                s.prerequisite = prerequisite;
            }, report);
        }

        // =====================================================================
        // 關卡資料
        // =====================================================================

        private static WaveEntry Mob(string prefab, int count)
        {
            return Level1Builder.Entry(MonsterFactory.LoadEnemy(prefab), count);
        }

        private static SectorConfig Zone(string name, SectorType type, params WaveConfig[] waves)
        {
            return new SectorConfig { displayName = name, type = type, waves = waves };
        }

        /// <summary>封鎖戰，清光波次後還有一隻守關者（第五關）。</summary>
        private static SectorConfig Guarded(string name, params WaveConfig[] waves)
        {
            return new SectorConfig { displayName = name, type = SectorType.Lockdown, waves = waves, guardian = true };
        }

        /// <summary>已建立的第五關：「根目錄前廳」最後一波用黃金票證偽造者換掉 1 隻核心垃圾回收器，總隻數不變（FR-13.4）。</summary>
        private static void AddForger(LevelData level, StringBuilder report)
        {
            EnemyBase forger = MonsterFactory.LoadEnemy("Enemy_TicketForger");
            EnemyBase collector = MonsterFactory.LoadEnemy("Enemy_GarbageCollector");
            foreach (SectorConfig sector in level.sectors)
            {
                if (sector.displayName != "根目錄前廳" || sector.waves.Length == 0)
                {
                    continue;
                }

                WaveConfig wave = sector.waves[sector.waves.Length - 1];
                WaveEntry swap = Array.Find(wave.entries, entry => entry.prefab == collector);
                if (Array.Exists(wave.entries, entry => entry.prefab == forger) || swap == null || swap.count < 2)
                {
                    return; // 已經換過，或自己調整過波次
                }

                swap.count--;
                var entries = new List<WaveEntry>(wave.entries) { Mob("Enemy_TicketForger", 1) };
                wave.entries = entries.ToArray();
                EditorUtility.SetDirty(level);
                report.AppendLine("✔ 第五關「根目錄前廳」加入黃金票證偽造者");
                return;
            }
        }

        /// <summary>第 3、4 關：封鎖戰清光後多一隻守關者（FR-10.8）；抽選池由 P3Builder 設定。</summary>
        private static void GuardLockdown(LevelData level, StringBuilder report)
        {
            foreach (SectorConfig sector in level.sectors)
            {
                if (sector.type == SectorType.Lockdown && !sector.guardian)
                {
                    sector.guardian = true;
                    EditorUtility.SetDirty(level);
                    report.AppendLine("✔ " + level.displayName + "「" + sector.displayName + "」加上守關者");
                }
            }
        }

        private static WaveConfig Wave(params WaveEntry[] entries)
        {
            return Level1Builder.Wave(entries);
        }

        private static void EnsureLevels(StringBuilder report)
        {
            // 波次數量依 SRS §3：遭遇戰 1 波 5–8 隻；封鎖戰 2–3 波、每波 6–10 隻
            AddSpecials("Level1", "Enemy_PhishingPacket", new[]
            {
                Zone("匝道入口", SectorType.Encounter, Wave(Mob("Enemy_TrojanHorse", 4), Mob("Enemy_PacketBlocker", 2))),
                Zone("收費站封鎖", SectorType.Lockdown,
                    Wave(Mob("Enemy_TrojanHorse", 5), Mob("Enemy_PacketBlocker", 2)),
                    Wave(Mob("Enemy_TrojanHorse", 4), Mob("Enemy_PacketBlocker", 3), Mob("Enemy_PhishingPacket", 1))),
                Zone("斷裂橋面", SectorType.Encounter,
                    Wave(Mob("Enemy_TrojanHorse", 4), Mob("Enemy_PacketBlocker", 2), Mob("Enemy_OverfitPhantom", 1))),
                Zone("神經元核心", SectorType.Boss)
            }, report);
            AddSpecials("Level2", "Enemy_FirewallStalker", new[]
            {
                Zone("外部節點", SectorType.Encounter, Wave(Mob("Enemy_ZombieProcess", 4), Mob("Enemy_MitmSniper", 2))),
                Zone("資料交換區", SectorType.Lockdown,
                    Wave(Mob("Enemy_ZombieProcess", 5), Mob("Enemy_MitmSniper", 2)),
                    Wave(Mob("Enemy_ZombieProcess", 4), Mob("Enemy_MitmSniper", 2), Mob("Enemy_FirewallStalker", 1)),
                    Wave(Mob("Enemy_ZombieProcess", 5), Mob("Enemy_MitmSniper", 2), Mob("Enemy_FirewallStalker", 2))),
                Zone("加密通道", SectorType.Encounter,
                    Wave(Mob("Enemy_ZombieProcess", 4), Mob("Enemy_MitmSniper", 2), Mob("Enemy_DeadlockStalker", 1))),
                Zone("加密勒索母體", SectorType.Boss)
            }, report);

            LevelData level3 = NewLevel(3, "伺服器塔", 300f, 420f, 600f, new[]
            {
                Zone("底層機房", SectorType.Encounter, Wave(Mob("Enemy_NullPointer", 4), Mob("Enemy_HashSpecter", 2))),
                Zone("冷卻樓層", SectorType.Lockdown,
                    Wave(Mob("Enemy_NullPointer", 5), Mob("Enemy_HashSpecter", 2)),
                    Wave(Mob("Enemy_NullPointer", 4), Mob("Enemy_HashSpecter", 3), Mob("Enemy_NatPhantom", 1)),
                    Wave(Mob("Enemy_NullPointer", 5), Mob("Enemy_HashSpecter", 2), Mob("Enemy_NatPhantom", 2))),
                Zone("權限閘道", SectorType.Encounter,
                    Wave(Mob("Enemy_NullPointer", 4), Mob("Enemy_HashSpecter", 2), Mob("Enemy_RootGhost", 1))),
                Zone("拜占庭崩解體", SectorType.Boss)
            }, report);
            LevelData level4 = NewLevel(4, "奇點主機", 320f, 450f, 640f, new[]
            {
                Zone("外環通道", SectorType.Encounter, Wave(Mob("Enemy_ZeroDay", 4), Mob("Enemy_AdversarialSniper", 2))),
                Zone("量子艙室", SectorType.Lockdown,
                    Wave(Mob("Enemy_ZeroDay", 4), Mob("Enemy_AdversarialSniper", 2), Mob("Enemy_LogicBomb", 1)),
                    Wave(Mob("Enemy_ZeroDay", 5), Mob("Enemy_AdversarialSniper", 3)),
                    Wave(Mob("Enemy_ZeroDay", 4), Mob("Enemy_AdversarialSniper", 2), Mob("Enemy_LogicBomb", 2))),
                Zone("潛伏走廊", SectorType.Encounter,
                    Wave(Mob("Enemy_ZeroDay", 4), Mob("Enemy_AdversarialSniper", 2), Mob("Enemy_AptStalker", 1))),
                Zone("後量子奇點母體", SectorType.Boss)
            }, report);
            GuardLockdown(level3, report);
            GuardLockdown(level4, report);
            SectorConfig[] finale =
            {
                Guarded("權限外環",
                    Wave(Mob("Enemy_ReplicatingWorm", 4), Mob("Enemy_Sentinel", 2))),
                Guarded("記憶體迴廊",
                    Wave(Mob("Enemy_ReplicatingWorm", 5), Mob("Enemy_Sentinel", 2)),
                    Wave(Mob("Enemy_ReplicatingWorm", 4), Mob("Enemy_Sentinel", 2), Mob("Enemy_GarbageCollector", 1))),
                Guarded("根目錄前廳",
                    Wave(Mob("Enemy_ReplicatingWorm", 4), Mob("Enemy_Sentinel", 3), Mob("Enemy_GarbageCollector", 1)),
                    Wave(Mob("Enemy_ReplicatingWorm", 5), Mob("Enemy_Sentinel", 2), Mob("Enemy_GarbageCollector", 1), Mob("Enemy_TicketForger", 1))),
                Zone("Root Genesis Behemoth", SectorType.Boss)
            };
            LevelData level5 = NewLevel(5, "終局核心", 450f, 630f, 900f, finale, report);
            if (level5.sectors.Length < finale.Length) // 較早的簡化版只有 Boss 區，改成完整版
            {
                level5.sectors = finale;
                level5.t1 = 450f;
                level5.t2 = 630f;
                level5.t3 = 900f;
                report.AppendLine("✔ 第五關改為完整版");
            }

            AddForger(level5, report);
            if (level5.maxHazardZones == 0)
            {
                level5.maxHazardZones = 8; // 雷射、彈幕與地面危害同時出現，數量要比其他關少（SRS §4.4）
            }

            EditorUtility.SetDirty(level5);

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(Paths.Resources + "/LevelCatalog.asset");
            if (catalog == null)
            {
                throw new InvalidOperationException("找不到 Resources/LevelCatalog。請先執行選單 CyberInvasion/4。");
            }

            var all = new List<LevelData>(catalog.levels ?? new LevelData[0]);
            foreach (LevelData level in new[] { level3, level4, level5 })
            {
                if (!all.Contains(level))
                {
                    all.Add(level);
                }
            }

            all.RemoveAll(level => level == null);
            all.Sort((a, b) => a.levelNumber.CompareTo(b.levelNumber));
            catalog.levels = all.ToArray();
            EditorUtility.SetDirty(catalog);
            report.AppendLine("✔ LevelCatalog：" + all.Count + " 關");
        }

        /// <summary>關卡 1、2：波次裡還沒有特化怪時才改寫，不蓋掉之後調整過的波次。</summary>
        private static void AddSpecials(string file, string marker, SectorConfig[] sectors, StringBuilder report)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(Level1Builder.LevelDataDir + "/" + file + ".asset");
            if (level == null)
            {
                throw new InvalidOperationException("找不到 " + file + ".asset。請先執行選單 CyberInvasion/3、4。");
            }

            EnemyBase special = MonsterFactory.LoadEnemy(marker);
            foreach (SectorConfig sector in level.sectors)
            {
                foreach (WaveConfig wave in sector.waves)
                {
                    foreach (WaveEntry entry in wave.entries)
                    {
                        if (entry.prefab == special)
                        {
                            return;
                        }
                    }
                }
            }

            level.sectors = sectors;
            EditorUtility.SetDirty(level);
            report.AppendLine("✔ " + file + "：加入特化與菁英怪");
        }

        private static LevelData NewLevel(int number, string displayName, float t1, float t2, float t3, SectorConfig[] sectors, StringBuilder report)
        {
            return Level1Builder.EnsureAsset<LevelData>(Level1Builder.LevelDataDir + "/Level" + number + ".asset", level =>
            {
                level.levelId = "level" + number;
                level.levelNumber = number;
                level.displayName = displayName;
                level.sceneName = "Level" + number;
                level.implemented = true;
                level.t1 = t1;
                level.t2 = t2;
                level.t3 = t3;
                level.firstClearCores = 10;
                level.sectors = sectors;
            }, report);
        }

        // =====================================================================
        // 關卡場景
        // =====================================================================

        private static GameObject Prefab(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Paths.Prefabs + "/" + name + ".prefab");
            if (prefab == null)
            {
                throw new InvalidOperationException("找不到 prefab：" + name);
            }

            return prefab;
        }

        private static GameObject EnsureInstance(Scene scene, string name)
        {
            GameObject existing = TestSceneBuilder.FindRoot(scene, name);
            return existing != null ? existing : (GameObject)PrefabUtility.InstantiatePrefab(Prefab(name), scene);
        }

        internal static void BuildLevelScene(int number, StringBuilder report)
        {
            // 開啟場景會釋放沒有被引用的資產，所以全部在開啟之後才載入
            Scene scene = ProjectSetup.OpenOrCreateScene("Level" + number, report);
            var quiet = new StringBuilder();
            EditorKit.Sprites sprites = EditorKit.PlaceholderSprites();
            var data = AssetDatabase.LoadAssetAtPath<LevelData>(Level1Builder.LevelDataDir + "/Level" + number + ".asset");

            GameObject player = EnsureInstance(scene, "Player");
            TestSceneBuilder.EnsureCamera(scene, player.transform, quiet);
            TestSceneBuilder.EnsureCrosshair(scene, sprites, quiet);
            EnsureInstance(scene, "UI_Gameplay");
            EnsureInstance(scene, "UI_Result");
            TestSceneBuilder.EnsureEventSystem(scene, quiet);
            GameObject boss = EnsureInstance(scene, BossPrefabs[number - 1]);
            MapBuilder.Build(scene, number, data, player, boss);

            GameObject managerObject = TestSceneBuilder.FindRoot(scene, "LevelManager");
            if (managerObject == null)
            {
                managerObject = new GameObject("LevelManager");
                TestSceneBuilder.AddToScene(managerObject, scene);
            }

            var manager = managerObject.GetComponent<LevelManager>();
            if (manager == null)
            {
                manager = managerObject.AddComponent<LevelManager>();
            }

            EditorKit.SetRef(manager, "level", data);
            EditorKit.SetRef(manager, "boss", boss.GetComponent<BossController>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("✔ 關卡 " + number + "「" + data.displayName + "」地圖");
        }

        private static bool AddMonsterLab(Scene scene)
        {
            GameObject go = TestSceneBuilder.FindRoot(scene, "MonsterLab");
            if (go == null)
            {
                go = new GameObject("MonsterLab");
                TestSceneBuilder.AddToScene(go, scene);
            }

            var lab = go.GetComponent<MonsterLab>();
            if (lab == null)
            {
                lab = go.AddComponent<MonsterLab>();
            }

            var enemies = new Object[EnemyPrefabs.Length];
            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i] = Prefab(EnemyPrefabs[i]).GetComponent<EnemyBase>();
            }

            var bosses = new Object[BossPrefabs.Length];
            for (int i = 0; i < bosses.Length; i++)
            {
                bosses[i] = Prefab(BossPrefabs[i]).GetComponent<BossController>();
            }

            EditorKit.SetRefs(lab, "enemies", enemies);
            EditorKit.SetRefs(lab, "bosses", bosses);
            return true;
        }

        // =====================================================================
        // 介面
        // =====================================================================

        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        private static void AddMinimap(GameObject root)
        {
            Transform hud = root.transform.Find("HUD");
            if (hud == null)
            {
                throw new InvalidOperationException("UI_Gameplay 找不到 HUD");
            }

            TMP_FontAsset font = EditorKit.FindChineseFont();
            if (hud.Find("ChipText") == null)
            {
                TMP_Text chips = TestSceneBuilder.UIText(hud.gameObject, "ChipText", "晶片 0", 26f, font, TextAlignmentOptions.Left);
                TestSceneBuilder.Place(chips.gameObject, TopLeft, TopLeft, new Vector2(40f, -130f), new Vector2(360f, 40f));
                chips.color = new Color(0.75f, 0.6f, 1f, 1f);
                chips.gameObject.AddComponent<ChipLabel>();
            }

            Transform existing = hud.Find("Minimap");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            Image panel = TestSceneBuilder.UIImage(hud.gameObject, "Minimap", null, new Color(0.02f, 0.04f, 0.1f, 0.6f));
            TestSceneBuilder.Place(panel.gameObject, TopRight, TopRight, new Vector2(-30f, -30f), new Vector2(390f, 142f));
            ArtInstaller.AddFrame(panel.transform, 3f, true);

            GameObject nodes = TestSceneBuilder.UIObject(panel.gameObject, "Nodes");
            TestSceneBuilder.Place(nodes, TopCenter, Middle, new Vector2(0f, -32f), new Vector2(300f, 40f));
            TMP_Text label = TestSceneBuilder.UIText(panel.gameObject, "Label", "區域 1/4", 20f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(label.gameObject, TopCenter, TopCenter, new Vector2(0f, -56f), new Vector2(376f, 30f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 20f;

            Image arrow = TestSceneBuilder.UIImage(panel.gameObject, "Arrow",
                ArtInstaller.Import(Game + "/UI/ui_arrow.png", 100f), Color.white);
            TestSceneBuilder.Place(arrow.gameObject, TopCenter, Middle, new Vector2(-76f, -111f), new Vector2(42f, 42f));
            TMP_Text distance = TestSceneBuilder.UIText(panel.gameObject, "Distance", "下一區", 22f, font, TextAlignmentOptions.Left);
            TestSceneBuilder.Place(distance.gameObject, TopCenter, new Vector2(0f, 0.5f), new Vector2(-44f, -111f), new Vector2(200f, 34f));

            var minimap = panel.gameObject.AddComponent<MinimapUI>();
            EditorKit.SetRef(minimap, "nodeRoot", nodes.transform);
            EditorKit.SetRef(minimap, "label", label);
            EditorKit.SetRef(minimap, "arrow", arrow.transform);
            EditorKit.SetRef(minimap, "distanceText", distance);
        }

        /// <summary>關卡選擇：卡片縮小到放得下 5 關，加上地圖縮圖與晶片數。</summary>
        private static void FitLevelCards(GameObject ui, TMP_FontAsset font)
        {
            Transform select = ui.transform.Find("LevelSelect");
            Transform list = select != null ? select.Find("List") : null;
            Transform card = list != null ? list.Find("CardTemplate") : null;
            if (card == null)
            {
                throw new InvalidOperationException("LevelSelect 找不到 List/CardTemplate");
            }

            TestSceneBuilder.Place(list.gameObject, Middle, Middle, new Vector2(-260f, -20f), new Vector2(1000f, 700f));
            list.GetComponent<VerticalLayoutGroup>().spacing = 14f;
            ((RectTransform)card).sizeDelta = new Vector2(1000f, 124f);

            foreach (string file in Directory.GetFiles(Paths.Resources + "/LevelMaps", "*.png"))
            {
                ArtInstaller.Import(file.Replace('\\', '/'), 100f);
            }

            Transform thumb = card.Find("MapThumb");
            Image image = thumb != null ? thumb.GetComponent<Image>()
                : TestSceneBuilder.UIImage(card.gameObject, "MapThumb", null, Color.white);
            image.preserveAspect = true;
            TestSceneBuilder.Place(image.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(185f, 104f));
            var map = card.GetComponent<LevelMapThumb>();
            if (map == null)
            {
                map = card.gameObject.AddComponent<LevelMapThumb>();
            }

            EditorKit.SetRef(map, "image", image);

            TestSceneBuilder.Place(card.Find("Title").gameObject, TopLeft, TopLeft, new Vector2(216f, -16f), new Vector2(630f, 50f));
            card.Find("Title").GetComponent<TMP_Text>().fontSize = 36f;
            TestSceneBuilder.Place(card.Find("Detail").gameObject, Vector2.zero, Vector2.zero, new Vector2(216f, 14f), new Vector2(630f, 40f));
            card.Find("Detail").GetComponent<TMP_Text>().fontSize = 24f;
            TestSceneBuilder.Place(card.Find("Rank").gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(120f, 110f));
            card.Find("Rank").GetComponent<TMP_Text>().fontSize = 72f;

            if (select.Find("Chips") == null)
            {
                TMP_Text chips = TestSceneBuilder.UIText(select.gameObject, "Chips", "晶片 0", 32f, font, TextAlignmentOptions.Right);
                TestSceneBuilder.Place(chips.gameObject, TopRight, TopRight, new Vector2(-80f, -116f), new Vector2(600f, 46f));
                chips.color = new Color(0.75f, 0.6f, 1f, 1f);
                chips.gameObject.AddComponent<ChipLabel>();
            }
        }

        /// <summary>技能樹改為 6 欄 2 排：上排基礎、下排進階，同一欄是同一條分支。</summary>
        private static void BuildSkillTree(GameObject ui, EditorKit.Sprites sprites, TMP_FontAsset font)
        {
            Transform old = ui.transform.Find("SkillTree");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            GameObject holder = TestSceneBuilder.UIObject(ui, "SkillTree");
            TestSceneBuilder.Stretch(holder, 0f);
            var tree = holder.AddComponent<SkillTreeUI>();
            Image panel = TestSceneBuilder.UIImage(holder, "Panel", sprites.Square, new Color(0.02f, 0.03f, 0.08f, 1f));
            panel.raycastTarget = true;
            TestSceneBuilder.Stretch(panel.gameObject, 0f);

            TMP_Text title = TestSceneBuilder.UIText(panel.gameObject, "Title", "技能樹", 64f, font, TextAlignmentOptions.Left);
            TestSceneBuilder.Place(title.gameObject, TopLeft, TopLeft, new Vector2(80f, -36f), new Vector2(700f, 90f));
            TMP_Text cores = TestSceneBuilder.UIText(panel.gameObject, "Cores", "高能核心 0", 36f, font, TextAlignmentOptions.Right);
            TestSceneBuilder.Place(cores.gameObject, TopRight, TopRight, new Vector2(-80f, -30f), new Vector2(600f, 50f));
            cores.color = new Color(1f, 0.9f, 0.3f, 1f);
            TMP_Text chips = TestSceneBuilder.UIText(panel.gameObject, "Chips", "賽博晶片 0", 36f, font, TextAlignmentOptions.Right);
            TestSceneBuilder.Place(chips.gameObject, TopRight, TopRight, new Vector2(-80f, -80f), new Vector2(600f, 50f));
            chips.color = new Color(0.75f, 0.6f, 1f, 1f);

            // 每一欄一條連接線，畫在卡片後面
            const float width = 280f;
            const float gap = 16f;
            const float height = 336f;
            const float rowGap = 34f;
            GameObject lines = TestSceneBuilder.UIObject(panel.gameObject, "Branches");
            TestSceneBuilder.Place(lines, Middle, Middle, new Vector2(0f, 10f), new Vector2(1760f, 720f));
            for (int i = 0; i < 6; i++)
            {
                Image line = TestSceneBuilder.UIImage(lines, "Branch" + (i + 1), sprites.Square, new Color(0.3f, 0.75f, 1f, 0.8f));
                TestSceneBuilder.Place(line.gameObject, Middle, Middle, new Vector2((i - 2.5f) * (width + gap), 0f), new Vector2(6f, rowGap + 12f));
            }

            GameObject grid = TestSceneBuilder.UIObject(panel.gameObject, "Grid");
            TestSceneBuilder.Place(grid, Middle, Middle, new Vector2(0f, 10f), new Vector2(1780f, height * 2f + rowGap));
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(width, height);
            layout.spacing = new Vector2(gap, rowGap);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 6;
            layout.childAlignment = TextAnchor.MiddleCenter;
            SkillNodeView node = BuildNode(grid, sprites, font);

            TMP_Text message = TestSceneBuilder.UIText(panel.gameObject, "Message", "", 28f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(message.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(1600f, 44f));
            Button close = TestSceneBuilder.UIButton(panel.gameObject, "Close", "返回", new Vector2(0f, -470f), sprites.Square, font);

            EditorKit.SetRef(tree, "panel", panel.gameObject);
            EditorKit.SetRef(tree, "listRoot", grid.transform);
            EditorKit.SetRef(tree, "nodeTemplate", node);
            EditorKit.SetRef(tree, "coreText", cores);
            EditorKit.SetRef(tree, "chipText", chips);
            EditorKit.SetRef(tree, "messageText", message);
            EditorKit.SetRef(tree, "closeButton", close);
            panel.gameObject.SetActive(false);

            var select = ui.GetComponentInChildren<LevelSelectUI>(true);
            EditorKit.SetRef(select, "skillTree", tree);
        }

        private static SkillNodeView BuildNode(GameObject grid, EditorKit.Sprites sprites, TMP_FontAsset font)
        {
            Image card = TestSceneBuilder.UIImage(grid, "NodeTemplate", sprites.Square, new Color(0.06f, 0.1f, 0.2f, 0.95f));
            Image icon = TestSceneBuilder.UIImage(card.gameObject, "Icon", null, Color.white);
            icon.preserveAspect = true;
            TestSceneBuilder.Place(icon.gameObject, TopCenter, TopCenter, new Vector2(0f, -12f), new Vector2(92f, 92f));

            TMP_Text name = NodeText(card, "Name", -106f, 64f, 27f, font);
            TMP_Text description = NodeText(card, "Description", -174f, 66f, 18f, font);
            description.color = new Color(0.8f, 0.85f, 0.95f, 1f);
            TMP_Text status = NodeText(card, "Status", -242f, 30f, 18f, font);
            status.enableAutoSizing = true;
            status.fontSizeMin = 12f;
            status.fontSizeMax = 18f;

            Button unlock = TestSceneBuilder.UIButton(card.gameObject, "Unlock", "解鎖", Vector2.zero, sprites.Square, font);
            TestSceneBuilder.Place(unlock.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(180f, 48f));
            var label = unlock.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.fontSize = 24f;
            }

            var view = card.gameObject.AddComponent<SkillNodeView>();
            EditorKit.SetRef(view, "background", card);
            EditorKit.SetRef(view, "nameText", name);
            EditorKit.SetRef(view, "descriptionText", description);
            EditorKit.SetRef(view, "statusText", status);
            EditorKit.SetRef(view, "unlockButton", unlock);
            EditorKit.SetRef(card.gameObject.AddComponent<SkillIconView>(), "icon", icon);
            ArtInstaller.AddFrame(card.transform, 1f, true);
            card.gameObject.SetActive(false);
            return view;
        }

        private static TMP_Text NodeText(Image card, string name, float y, float height, float size, TMP_FontAsset font)
        {
            TMP_Text text = TestSceneBuilder.UIText(card.gameObject, name, name, size, font, TextAlignmentOptions.Top);
            TestSceneBuilder.Place(text.gameObject, TopCenter, TopCenter, new Vector2(0f, y), new Vector2(256f, height));
            return text;
        }
    }
}
