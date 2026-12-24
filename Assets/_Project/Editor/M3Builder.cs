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
    /// 選單 CyberInvasion/4：建立 M3（T16–T21）的內容。先執行過選單 1–3。
    /// - 技能：6 個 SkillNodeData（Data/Skills）＋ Resources/SkillDatabase；_Systems 補上 SkillSystem；Player 補上技能元件與護盾外觀。
    /// - 關卡：Resources/LevelCatalog；關卡 2「資料核心」的怪物、Boss、LevelData 與場景。
    /// - 選單：MainMenu（主選單＋製作群）、LevelSelect（關卡選擇＋技能樹）。
    /// - HUD v2：UI_Gameplay 加上 Boss 血條；技能列顯示技能名稱與冷卻。
    /// 已存在的資產與場景物件會略過，不覆蓋你調整過的內容；想重建就刪掉再執行。
    /// </summary>
    public static class M3Builder
    {
        private const string SkillDir = Paths.Data + "/Skills";
        private const string SkillDatabasePath = Paths.Resources + "/SkillDatabase.asset";
        private const string CatalogPath = Paths.Resources + "/LevelCatalog.asset";
        private const string CreditsPath = Paths.Data + "/Credits.asset";
        private const string PlayerPrefabPath = Paths.Prefabs + "/Player.prefab";
        private const string UIPrefabPath = Paths.Prefabs + "/UI_Gameplay.prefab";
        private const string Level2Layout = "Level2_Layout";

        private static readonly Color L2Floor = new Color(0.03f, 0.08f, 0.09f, 1f);
        private static readonly Color L2Wall = new Color(0.1f, 0.85f, 0.65f, 1f);
        private static readonly Color L2Pillar = new Color(0.15f, 0.45f, 0.95f, 1f);
        // 必須完全不透明：Linear 色彩空間下 0.96 仍會透出後面的亮色文字
        private static readonly Color PanelColor = new Color(0.02f, 0.03f, 0.08f, 1f);

        private static readonly Level1Builder.RoomSpec[] L2Rooms =
        {
            new Level1Builder.RoomSpec(new Vector2(0f, 0f), new Vector2(20f, 14f), false, true),
            new Level1Builder.RoomSpec(new Vector2(26f, 0f), new Vector2(28f, 18f), true, true),
            new Level1Builder.RoomSpec(new Vector2(53f, 0f), new Vector2(22f, 14f), true, true),
            new Level1Builder.RoomSpec(new Vector2(82f, 0f), new Vector2(32f, 22f), true, false)
        };

        private static readonly Vector2 L2PlayerSpawn = new Vector2(-7f, 0f);
        private static readonly Vector2 L2BossPosition = new Vector2(90f, 0f);

        private sealed class Level2Assets
        {
            public EnemyBase Zombie;
            public EnemyBase Sniper;
            public GameObject Boss;
            public LevelData Level;
        }

        [MenuItem("CyberInvasion/4. 建立 M3 內容（T16–T21）", priority = 4)]
        public static void Build()
        {
            if (!TestSceneBuilder.CheckPrerequisites())
            {
                return;
            }

            if (!File.Exists(Paths.Scene("Level1")) || !File.Exists(Paths.Scene("MainMenu")))
            {
                EditorKit.Dialog("請先執行選單 1–3", "找不到 MainMenu 或 Level1 場景。請依序執行選單 CyberInvasion/1、2、3。", "確定");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var report = new StringBuilder();
            try
            {
                EditorKit.Sprites sprites = EditorKit.PlaceholderSprites();
                TMP_FontAsset font = EditorKit.FindChineseFont();

                ProjectSetup.EnsureSystemsPrefab(report);
                PlayerStats stats = EditorKit.LoadOrCreate<PlayerStats>(TestSceneBuilder.PlayerStatsPath);
                Projectile playerBullet = TestSceneBuilder.EnsureBulletPrefab("PlayerBullet", GameLayers.PlayerBullet,
                    TestSceneBuilder.Cyan, sprites.Circle, report);
                GameObject playerPrefab = TestSceneBuilder.EnsurePlayerPrefab(stats, playerBullet, sprites, report);
                GameObject gameplayUi = TestSceneBuilder.EnsureUIPrefab(sprites, font, report);
                Level1Builder.Assets assets = Level1Builder.CreateAssets(sprites, font, report);

                EnsureSkills(report);
                PatchPlayerPrefab(sprites, report);
                PatchGameplayUI(sprites, font, report);
                PatchCanvasMatch(UIPrefabPath, report);
                PatchCanvasMatch(Paths.Prefabs + "/UI_Result.prefab", report);

                Level2Assets level2 = EnsureLevel2Assets(assets, sprites, report);
                EnsureCatalog(new[] { assets.Level1, level2.Level }, report);
                CreditsData credits = EnsureCredits(report);
                AssetDatabase.SaveAssets(); // 開場景前先寫入磁碟

                BuildMainMenu(credits, sprites, font, report);
                BuildLevelSelect(sprites, font, report);
                BuildLevel2Scene(assets, level2, playerPrefab, gameplayUi, sprites, report);

                AssetDatabase.SaveAssets();
                EditorSceneManager.OpenScene(Paths.Scene("MainMenu"), OpenSceneMode.Single);
                Debug.Log("[CyberInvasion] M3 內容\n" + report);
                EditorKit.Dialog("M3 內容", report +
                    "\n開啟 MainMenu 場景按 Play：開始遊戲 → 關卡選擇 → 技能樹／關卡 1。\n除錯：F3 核心 +50、F4 所有技能可用。", "確定");
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorKit.Dialog("建立 M3 內容失敗", exception.Message + "\n\n已完成：\n" + report, "確定");
            }
        }

        // =====================================================================
        // 技能（T17–T18）
        // =====================================================================

        private static SkillNodeData Skill(string file, System.Action<SkillNodeData> init, StringBuilder report)
        {
            return Level1Builder.EnsureAsset(SkillDir + "/" + file + ".asset", init, report);
        }

        private static void EnsureSkills(StringBuilder report)
        {
            SkillNodeData shockwave = Skill("Skill_Shockwave", s =>
            {
                s.id = "skill_shockwave";
                s.displayName = "衝擊波";
                s.description = "以自身為中心釋放衝擊波，對半徑 3 內的敵人造成 30 傷害";
                s.type = SkillType.Active;
                s.effect = SkillEffect.Shockwave;
                s.slot = 0;
                s.cost = 20;
                s.cooldown = 5f;
                s.value = 30f;
                s.radius = 3f;
            }, report);
            SkillNodeData shield = Skill("Skill_Shield", s =>
            {
                s.id = "skill_shield";
                s.displayName = "電磁護盾";
                s.description = "護盾 3 秒，最多吸收 30 傷害";
                s.type = SkillType.Active;
                s.effect = SkillEffect.Shield;
                s.slot = 1;
                s.cost = 30;
                s.cooldown = 8f;
                s.value = 30f;
                s.duration = 3f;
                s.radius = 0f;
            }, report);
            SkillNodeData overload = Skill("Skill_Overload", s =>
            {
                s.id = "skill_overload";
                s.displayName = "過載";
                s.description = "5 秒內攻擊速度 ×1.5";
                s.type = SkillType.Active;
                s.effect = SkillEffect.Overload;
                s.slot = 2;
                s.cost = 40;
                s.cooldown = 15f;
                s.value = 1.5f;
                s.duration = 5f;
                s.radius = 0f;
            }, report);
            SkillNodeData armor = Skill("Skill_Armor", s =>
            {
                s.id = "skill_armor";
                s.displayName = "裝甲強化";
                s.description = "最大 HP +20";
                s.type = SkillType.Passive;
                s.effect = SkillEffect.MaxHp;
                s.cost = 20;
                s.cooldown = 0f;
                s.value = 20f;
                s.radius = 0f;
            }, report);
            SkillNodeData power = Skill("Skill_Power", s =>
            {
                s.id = "skill_power";
                s.displayName = "能量加速";
                s.description = "攻擊力 +20%（子彈與衝擊波）";
                s.type = SkillType.Passive;
                s.effect = SkillEffect.Damage;
                s.cost = 30;
                s.cooldown = 0f;
                s.value = 0.2f;
                s.radius = 0f;
            }, report);
            SkillNodeData magnet = Skill("Skill_Magnet", s =>
            {
                s.id = "skill_magnet";
                s.displayName = "磁吸模組";
                s.description = "高能核心的吸附範圍 ×2";
                s.type = SkillType.Passive;
                s.effect = SkillEffect.PickupRange;
                s.cost = 20;
                s.cooldown = 0f;
                s.value = 2f;
                s.radius = 0f;
            }, report);

            SkillDatabase database = EditorKit.LoadOrCreate<SkillDatabase>(SkillDatabasePath);
            if (database.skills == null || database.skills.Length == 0)
            {
                database.skills = new[] { shockwave, shield, overload, armor, power, magnet };
                EditorUtility.SetDirty(database);
                report.AppendLine("✔ Resources/SkillDatabase（Q 衝擊波、E 電磁護盾、R 過載＋3 個被動，共 80 核心）");
            }
        }

        private static void PatchPlayerPrefab(EditorKit.Sprites sprites, StringBuilder report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                if (root.GetComponent<PlayerSkillController>() != null)
                {
                    return;
                }

                GameObject visual = EditorKit.Child(root, "ShieldVisual", Vector2.zero, new Vector2(1.6f, 1.6f));
                visual.layer = root.layer;
                SpriteRenderer ring = EditorKit.AddSprite(visual, sprites.Ring, new Color(0.35f, 0.6f, 1f, 0.75f), 15);
                ring.enabled = false;
                var shield = root.AddComponent<ShieldAbsorber>();
                EditorKit.SetRef(shield, "visual", ring);
                root.AddComponent<PlayerSkillController>();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                report.AppendLine("✔ Player 加上 PlayerSkillController、ShieldAbsorber（護盾光圈）");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // =====================================================================
        // HUD v2（T21）
        // =====================================================================

        private static void PatchGameplayUI(EditorKit.Sprites sprites, TMP_FontAsset font, StringBuilder report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(UIPrefabPath);
            try
            {
                if (root.GetComponentInChildren<BossHealthBar>(true) != null)
                {
                    return;
                }

                Transform hudTransform = root.transform.Find("HUD");
                GameObject hud = hudTransform != null ? hudTransform.gameObject : root;

                GameObject bar = TestSceneBuilder.UIObject(hud, "BossBar");
                TestSceneBuilder.Place(bar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(960f, 84f));
                var group = bar.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
                var health = bar.AddComponent<BossHealthBar>();

                TMP_Text nameText = TestSceneBuilder.UIText(bar, "Name", "Boss", 32f, font, TextAlignmentOptions.Left);
                TestSceneBuilder.Place(nameText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(640f, 44f));
                TMP_Text partsText = TestSceneBuilder.UIText(bar, "Parts", "部位破壞 0 / 2", 24f, font, TextAlignmentOptions.Right);
                TestSceneBuilder.Place(partsText.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(320f, 44f));

                Image back = TestSceneBuilder.UIImage(bar, "Back", sprites.Square, new Color(0f, 0f, 0f, 0.7f));
                TestSceneBuilder.Place(back.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(960f, 30f));
                Image trail = FilledImage(back.gameObject, "Trail", sprites.Square, new Color(1f, 1f, 1f, 0.85f));
                Image fill = FilledImage(back.gameObject, "Fill", sprites.Square, new Color(1f, 0.2f, 0.45f, 1f));

                EditorKit.SetRef(health, "group", group);
                EditorKit.SetRef(health, "fill", fill);
                EditorKit.SetRef(health, "trail", trail);
                EditorKit.SetRef(health, "nameText", nameText);
                EditorKit.SetRef(health, "partsText", partsText);

                PrefabUtility.SaveAsPrefabAsset(root, UIPrefabPath);
                report.AppendLine("✔ UI_Gameplay 加上 Boss 血條（HUD v2，關卡 1、2 共用）");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>舊的 UI prefab 以寬高各半縮放，21:9 時上下會被裁切；改為以高度為準（TC-UI-01）。</summary>
        private static void PatchCanvasMatch(string path, StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                foreach (CanvasScaler scaler in root.GetComponentsInChildren<CanvasScaler>(true))
                {
                    if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && scaler.matchWidthOrHeight < 0.99f)
                    {
                        scaler.matchWidthOrHeight = 1f;
                        changed = true;
                    }
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine("✔ " + Path.GetFileName(path) + "：Canvas 改以高度縮放（21:9 不裁切）");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Image FilledImage(GameObject parent, string name, Sprite sprite, Color color)
        {
            Image image = TestSceneBuilder.UIImage(parent, name, sprite, color);
            TestSceneBuilder.Stretch(image.gameObject, 3f);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 1f;
            return image;
        }

        // =====================================================================
        // 關卡 2「資料核心」（T20）
        // =====================================================================

        private static Level2Assets EnsureLevel2Assets(Level1Builder.Assets assets, EditorKit.Sprites sprites, StringBuilder report)
        {
            var result = new Level2Assets();

            EnemyData zombieData = Level1Builder.EnsureEnemyData("EnemyData_ZombieProcess", data =>
            {
                data.id = "zombie_process";
                data.displayName = "殭屍行程";
                data.maxHp = 30;
                data.moveSpeed = 2.0f;
                data.contactDamage = 8;
                data.coreDropMin = 1;
                data.coreDropMax = 2;
            }, report);

            EnemyData sniperData = Level1Builder.EnsureEnemyData("EnemyData_MitmSniper", data =>
            {
                data.id = "mitm_sniper";
                data.displayName = "中間人狙擊手";
                data.maxHp = 20;
                data.moveSpeed = 1.8f;
                data.contactDamage = 8;
                data.bulletDamage = 5;
                data.bulletSpeed = 13f;
                data.fireInterval = 2.2f;
                data.attackRange = 15f;
                data.keepDistanceMin = 8f;
                data.keepDistanceMax = 12f;
                data.coreDropMin = 2;
                data.coreDropMax = 2;
            }, report);

            EnemyData bossData = Level1Builder.EnsureEnemyData("EnemyData_RansomMother", data =>
            {
                data.id = "ransom_mother";
                data.displayName = "加密勒索母體";
                data.maxHp = 1500;
                data.moveSpeed = 1.0f;
                data.contactDamage = 15;
                data.coreDropMin = 20;
                data.coreDropMax = 20;
            }, report);

            result.Zombie = Level1Builder.EnsureEnemyPrefab("Enemy_ZombieProcess", zombieData, sprites.Square,
                new Color(0.45f, 1f, 0.35f, 1f), 0.9f, false, assets, report);

            Projectile sniperBullet = TestSceneBuilder.EnsureBulletPrefab("SniperBullet", GameLayers.EnemyBullet,
                new Color(1f, 0.85f, 0.2f, 1f), sprites.Circle, report);
            Projectile normalBullet = assets.EnemyBullet;
            assets.EnemyBullet = sniperBullet;
            try
            {
                result.Sniper = Level1Builder.EnsureEnemyPrefab("Enemy_MitmSniper", sniperData, sprites.Circle,
                    new Color(1f, 0.85f, 0.2f, 1f), 0.75f, true, assets, report);
            }
            finally
            {
                assets.EnemyBullet = normalBullet;
            }

            result.Boss = EnsureLevel2Boss(bossData, sprites, assets, report);
            result.Level = EnsureLevel2Data(result, report);
            return result;
        }

        private static GameObject EnsureLevel2Boss(EnemyData data, EditorKit.Sprites sprites, Level1Builder.Assets assets, StringBuilder report)
        {
            string path = Paths.Prefabs + "/Boss_RansomMother.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<BossController>() != null)
            {
                return existing;
            }

            string dir = Level1Builder.BossDataDir;
            BossAttackData aimed = Level1Builder.EnsureAsset<BossAttackData>(dir + "/Attack_L2_aimed_single.asset", a =>
            {
                a.id = "aimed_single";
                a.pattern = BossAttackPattern.AimedBurst;
                a.waves = 5;
                a.bulletsPerWave = 1;
                a.waveInterval = 0.22f;
                a.damage = 16;
                a.bulletSpeed = 10f;
            }, report);
            BossAttackData spread = Level1Builder.EnsureAsset<BossAttackData>(dir + "/Attack_L2_aimed_spread.asset", a =>
            {
                a.id = "aimed_spread";
                a.pattern = BossAttackPattern.Spread;
                a.waves = 3;
                a.bulletsPerWave = 6;
                a.spreadAngle = 60f;
                a.waveInterval = 0.38f;
                a.damage = 16;
                a.bulletSpeed = 8f;
            }, report);
            BossAttackData radial = Level1Builder.EnsureAsset<BossAttackData>(dir + "/Attack_L2_radial_burst.asset", a =>
            {
                a.id = "radial_burst";
                a.pattern = BossAttackPattern.Radial;
                a.waves = 3;
                a.bulletsPerWave = 16;
                a.waveInterval = 0.4f;
                a.damage = 18;
                a.bulletSpeed = 6.5f;
            }, report);
            BossPhaseData phase = Level1Builder.EnsureAsset<BossPhaseData>(dir + "/Phase_L2_1.asset", p =>
            {
                p.hpThreshold = 1f;
                p.attacks = new[] { aimed, spread, radial };
                p.attackInterval = 1.6f;
                p.moveSpeed = 1.0f;
            }, report);
            BodyPartData leftData = Level1Builder.EnsureAsset<BodyPartData>(dir + "/Part_L2_LeftLock.asset", p =>
            {
                p.partId = "left_lock";
                p.displayName = "左加密鎖";
                p.maxHp = 200;
                p.blockedAttack = "aimed_spread";
                p.staggerDuration = 1.5f;
            }, report);
            BodyPartData rightData = Level1Builder.EnsureAsset<BodyPartData>(dir + "/Part_L2_RightLock.asset", p =>
            {
                p.partId = "right_lock";
                p.displayName = "右加密鎖";
                p.maxHp = 200;
                p.blockedAttack = "radial_burst";
                p.staggerDuration = 1.5f;
            }, report);

            var root = new GameObject("Boss_RansomMother");
            root.layer = GameLayers.Enemy;
            Rigidbody2D body = EditorKit.AddBody(root, RigidbodyType2D.Dynamic);
            body.mass = 200f;
            var collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 1.35f;
            GameObject visual = EditorKit.Child(root, "Body", Vector2.zero, Vector2.one * 2.4f);
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            SpriteRenderer bodyRenderer = EditorKit.AddSprite(visual, sprites.Square, new Color(0.85f, 0.15f, 0.25f, 1f), 8);
            GameObject core = EditorKit.Child(root, "Cipher", Vector2.zero, Vector2.one * 1.1f);
            EditorKit.AddSprite(core, sprites.Ring, new Color(1f, 0.85f, 0.3f, 1f), 9);

            Level1Builder.CreatePart(root, "Part_LeftLock", new Vector2(-2.1f, 0.6f), leftData, sprites);
            Level1Builder.CreatePart(root, "Part_RightLock", new Vector2(2.1f, 0.6f), rightData, sprites);
            foreach (string partName in new[] { "Part_LeftLock", "Part_RightLock" })
            {
                Transform part = root.transform.Find(partName);
                SpriteRenderer partRenderer = part != null ? part.GetComponent<SpriteRenderer>() : null;
                if (partRenderer != null)
                {
                    partRenderer.color = new Color(1f, 0.8f, 0.2f, 1f);
                }
            }

            GameObject firePoint = EditorKit.Child(root, "FirePoint", new Vector2(0f, -0.4f), Vector2.one);

            var boss = root.AddComponent<BossController>();
            EditorKit.SetRef(boss, "data", data);
            EditorKit.SetRefs(boss, "phases", new Object[] { phase });
            EditorKit.SetRef(boss, "bulletPrefab", assets.BossBullet);
            EditorKit.SetRef(boss, "firePoint", firePoint.transform);
            EditorKit.SetRef(boss, "bodyRenderer", bodyRenderer);
            EditorKit.SetRef(boss, "partBreakEffect", assets.PartBreakFx);
            EditorKit.SetRef(boss, "deathEffect", assets.PartBreakFx);
            EditorKit.SetRef(boss, "corePickupPrefab", assets.Core);
            root.AddComponent<Hitbox>();

            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ Prefab Boss_RansomMother（加密勒索母體，HP 1500，兩個加密鎖各 200）");
            return prefab;
        }

        private static LevelData EnsureLevel2Data(Level2Assets l2, StringBuilder report)
        {
            string path = Level1Builder.LevelDataDir + "/Level2.asset";
            LevelData level = EditorKit.LoadOrCreate<LevelData>(path);

            // 選單 3 建的是「未實作」的佔位資料（沒有 Sector）；只在這種情況下填入，不覆蓋你調過的內容
            if (level.implemented && level.sectors != null && level.sectors.Length > 0)
            {
                return level;
            }

            level.levelId = "level2";
            level.levelNumber = 2;
            level.displayName = "資料核心";
            level.sceneName = "Level2";
            level.implemented = true;
            level.t1 = 240f;
            level.t2 = 360f;
            level.t3 = 520f;
            level.firstClearCores = 10;
            level.sectors = new[]
            {
                new SectorConfig
                {
                    displayName = "外部節點",
                    type = SectorType.Encounter,
                    waves = new[] { Level1Builder.Wave(Level1Builder.Entry(l2.Zombie, 4), Level1Builder.Entry(l2.Sniper, 2)) }
                },
                new SectorConfig
                {
                    displayName = "資料交換區",
                    type = SectorType.Lockdown,
                    waves = new[]
                    {
                        Level1Builder.Wave(Level1Builder.Entry(l2.Zombie, 5), Level1Builder.Entry(l2.Sniper, 2)),
                        Level1Builder.Wave(Level1Builder.Entry(l2.Zombie, 4), Level1Builder.Entry(l2.Sniper, 3)),
                        Level1Builder.Wave(Level1Builder.Entry(l2.Zombie, 6), Level1Builder.Entry(l2.Sniper, 3))
                    }
                },
                new SectorConfig
                {
                    displayName = "加密通道",
                    type = SectorType.Encounter,
                    waves = new[] { Level1Builder.Wave(Level1Builder.Entry(l2.Zombie, 5), Level1Builder.Entry(l2.Sniper, 3)) }
                },
                new SectorConfig
                {
                    displayName = "加密勒索母體",
                    type = SectorType.Boss,
                    waves = new WaveConfig[0]
                }
            };
            EditorUtility.SetDirty(level);
            report.AppendLine("✔ Level2.asset：資料核心（遭遇戰、封鎖戰 3 波、遭遇戰、Boss；T 240／360／520，標記為已實作）");
            return level;
        }

        private static void EnsureCatalog(LevelData[] levels, StringBuilder report)
        {
            LevelCatalog catalog = EditorKit.LoadOrCreate<LevelCatalog>(CatalogPath);
            var list = new List<LevelData>(catalog.levels ?? new LevelData[0]);
            bool changed = false;
            foreach (LevelData level in levels)
            {
                if (level != null && !list.Contains(level))
                {
                    list.Add(level);
                    changed = true;
                }
            }

            if (changed)
            {
                list.RemoveAll(level => level == null);
                list.Sort((a, b) => a.levelNumber.CompareTo(b.levelNumber));
                catalog.levels = list.ToArray();
                EditorUtility.SetDirty(catalog);
                report.AppendLine("✔ Resources/LevelCatalog（關卡 1、2；之後的關卡加進清單並勾 implemented 即可）");
            }
        }

        private static void BuildLevel2Scene(Level1Builder.Assets assets, Level2Assets l2, GameObject playerPrefab,
            GameObject gameplayUi, EditorKit.Sprites sprites, StringBuilder report)
        {
            Scene scene = ProjectSetup.OpenOrCreateScene("Level2", report);

            // 開場景後舊的參照可能已被卸載，重新讀取
            sprites = EditorKit.PlaceholderSprites();
            TMP_FontAsset font = EditorKit.FindChineseFont();
            PlayerStats stats = EditorKit.LoadOrCreate<PlayerStats>(TestSceneBuilder.PlayerStatsPath);
            Projectile playerBullet = TestSceneBuilder.EnsureBulletPrefab("PlayerBullet", GameLayers.PlayerBullet,
                TestSceneBuilder.Cyan, sprites.Circle, report);
            playerPrefab = TestSceneBuilder.EnsurePlayerPrefab(stats, playerBullet, sprites, report);
            gameplayUi = TestSceneBuilder.EnsureUIPrefab(sprites, font, report);
            assets = Level1Builder.CreateAssets(sprites, font, report);
            l2 = EnsureLevel2Assets(assets, sprites, report);

            GameObject player = TestSceneBuilder.FindRoot(scene, "Player");
            if (player == null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                player.transform.position = new Vector3(L2PlayerSpawn.x, L2PlayerSpawn.y, 0f);
                report.AppendLine("✔ 關卡 2：玩家");
            }

            TestSceneBuilder.EnsureCamera(scene, player.transform, report);
            TestSceneBuilder.EnsureCrosshair(scene, sprites, report);
            if (TestSceneBuilder.FindRoot(scene, "UI_Gameplay") == null)
            {
                PrefabUtility.InstantiatePrefab(gameplayUi, scene);
            }

            if (TestSceneBuilder.FindRoot(scene, "UI_Result") == null)
            {
                PrefabUtility.InstantiatePrefab(assets.ResultPrefab, scene);
            }

            TestSceneBuilder.EnsureEventSystem(scene, report);

            GameObject bossObject = TestSceneBuilder.FindRoot(scene, "Boss_RansomMother");
            if (bossObject == null)
            {
                bossObject = (GameObject)PrefabUtility.InstantiatePrefab(l2.Boss, scene);
                bossObject.transform.position = new Vector3(L2BossPosition.x, L2BossPosition.y, 0f);
                report.AppendLine("✔ 關卡 2：Boss 加密勒索母體");
            }

            var boss = bossObject.GetComponent<BossController>();
            if (TestSceneBuilder.FindRoot(scene, Level2Layout) == null)
            {
                BuildLevel2Layout(scene, sprites, boss);
                report.AppendLine("✔ 關卡 2 配置：4 個區域、伺服器機櫃掩體、3 道閘門、觸發區與生成點");
            }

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

            EditorKit.SetRef(manager, "level", l2.Level);
            EditorKit.SetRef(manager, "boss", boss);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("✔ 場景 Level2");
        }

        private static void BuildLevel2Layout(Scene scene, EditorKit.Sprites sprites, BossController boss)
        {
            var root = new GameObject(Level2Layout);
            TestSceneBuilder.AddToScene(root, scene);

            GameObject rooms = Level1Builder.Group(root, "Rooms");
            for (int i = 0; i < L2Rooms.Length; i++)
            {
                Level1Builder.BuildRoom(rooms, "Room" + (i + 1), L2Rooms[i], sprites);
            }

            GameObject gates = Level1Builder.Group(root, "Gates");
            var gateList = new List<Gate>();
            for (int i = 0; i < L2Rooms.Length - 1; i++)
            {
                float x = L2Rooms[i].Center.x + L2Rooms[i].Size.x * 0.5f + 1f;
                GameObject floor = EditorKit.Child(rooms, "Doorway" + (i + 1), new Vector2(x, 0f),
                    new Vector2(2f, Level1Builder.DoorHalf * 2f));
                floor.layer = 0;
                EditorKit.AddSprite(floor, sprites.Square, Level1Builder.CorridorColor, -100);
                gateList.Add(Level1Builder.CreateGate(gates, "Gate" + (i + 1), new Vector2(x, 0f), sprites));
            }

            // 伺服器機櫃（掩體，擋子彈；狙擊手的射線會被擋住）
            GameObject cover = Level1Builder.Group(root, "ServerRacks");
            Vector2[] racks =
            {
                new Vector2(21f, 3.5f), new Vector2(21f, -3.5f), new Vector2(31f, 3.5f), new Vector2(31f, -3.5f),
                new Vector2(53f, 0f),
                new Vector2(74f, 6f), new Vector2(74f, -6f)
            };
            for (int i = 0; i < racks.Length; i++)
            {
                Level1Builder.Wall(cover, "Rack" + (i + 1), racks[i], new Vector2(1.5f, 3f), sprites);
            }

            GameObject sectors = Level1Builder.Group(root, "Sectors");
            Level1Builder.CreateSector(sectors, 0, "Sector0_外部節點", new Vector2(3f, 0f), new Vector2(12f, 12f),
                new[] { new Vector2(4f, 4f), new Vector2(6f, -4f), new Vector2(8f, 1f), new Vector2(2f, -5f) },
                new Gate[0], null, L2PlayerSpawn);
            Level1Builder.CreateSector(sectors, 1, "Sector1_資料交換區", new Vector2(26f, 0f), new Vector2(24f, 15f),
                new[]
                {
                    new Vector2(17f, 6f), new Vector2(35f, 6f), new Vector2(17f, -6f), new Vector2(35f, -6f),
                    new Vector2(26f, 7f), new Vector2(26f, -7f), new Vector2(37f, 0f)
                },
                new[] { gateList[0], gateList[1] }, null, new Vector2(15f, 0f));
            Level1Builder.CreateSector(sectors, 2, "Sector2_加密通道", new Vector2(53f, 0f), new Vector2(18f, 13f),
                new[]
                {
                    new Vector2(57f, 5f), new Vector2(60f, -4f), new Vector2(61f, 2f),
                    new Vector2(48f, -5f), new Vector2(47f, 5f), new Vector2(55f, -6f)
                },
                new Gate[0], null, new Vector2(44f, 0f));
            Level1Builder.CreateSector(sectors, 3, "Sector3_加密勒索母體", new Vector2(83f, 0f), new Vector2(26f, 19f),
                new Vector2[0], new[] { gateList[2] }, boss, new Vector2(69f, 0f));

            // 換成關卡 2 的配色（青綠牆面、深青地板、藍色機櫃）
            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.transform.IsChildOf(cover.transform))
                {
                    renderer.color = L2Pillar;
                }
                else if (renderer.gameObject.layer == GameLayers.Environment && renderer.GetComponent<Gate>() == null)
                {
                    renderer.color = L2Wall;
                }
                else if (renderer.gameObject.name == "Floor")
                {
                    renderer.color = L2Floor;
                }
            }
        }

        // =====================================================================
        // 主選單與製作群（T19）
        // =====================================================================

        private static CreditsData EnsureCredits(StringBuilder report)
        {
            return Level1Builder.EnsureAsset<CreditsData>(CreditsPath, c =>
            {
                c.title = "怪物討伐：賽博入侵";
                c.subtitle = "輔仁大學 軟體工程概論 第 14 組";
                c.sections = new[]
                {
                    new CreditsSection { heading = "企劃・程式・美術・測試", lines = new[] { "羅雨涵" } },
                    new CreditsSection
                    {
                        heading = "AI 協助",
                        lines = new[]
                        {
                            "Claude（AI）協助程式、美術、音樂、音效、測試與文件",
                            "擴充內容全程由 AI 協助完成：",
                            "精準閃避、三選一強化、威脅等級、",
                            "活動障礙物、Boss 智能與血量",
                            "方向與收錄範圍由組員決定"
                        }
                    },
                    new CreditsSection
                    {
                        heading = "素材（名稱｜作者｜來源｜授權）",
                        lines = new[]
                        {
                            "Noto Sans TC（中文字型）｜Google、Adobe｜fonts.google.com/noto/specimen/Noto+Sans+TC｜SIL Open Font License 1.1",
                            "Liberation Sans（TMP 預設英數字型）｜Red Hat｜Unity TextMeshPro 套件｜SIL Open Font License 1.1",
                            "幾何佔位圖形（方塊、圓、圓環）｜第 14 組｜程式產生（EditorKit.cs）｜自製",
                            "衝擊波與護盾光圈｜第 14 組｜程式產生（RingEffect.cs）｜自製"
                        }
                    },
                    new CreditsSection
                    {
                        heading = "使用工具",
                        lines = new[] { "Unity 6000.7.1f1（Universal Render Pipeline 2D）", "TextMeshPro", "Git／GitHub" }
                    },
                    new CreditsSection { heading = "", lines = new[] { "完整素材清單見 docs/ASSETS.md　感謝遊玩！" } }
                };
            }, report);
        }

        private static GameObject NewCanvas(Scene scene, string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // 以高度為準：16:9 與 21:9 都保持 1080 高，不裁切上下（TC-UI-01）
            root.AddComponent<GraphicRaycaster>();
            TestSceneBuilder.AddToScene(root, scene);
            return root;
        }

        private static void BuildMainMenu(CreditsData credits, EditorKit.Sprites sprites, TMP_FontAsset font, StringBuilder report)
        {
            Scene scene = ProjectSetup.OpenOrCreateScene("MainMenu", report);
            sprites = EditorKit.PlaceholderSprites();
            font = EditorKit.FindChineseFont();
            credits = EnsureCredits(report);
            if (TestSceneBuilder.FindRoot(scene, "UI_MainMenu") != null)
            {
                return;
            }

            GameObject root = NewCanvas(scene, "UI_MainMenu", 0);
            Image background = TestSceneBuilder.UIImage(root, "Background", sprites.Square, new Color(0.02f, 0.02f, 0.06f, 1f));
            TestSceneBuilder.Stretch(background.gameObject, 0f);
            Image stripe = TestSceneBuilder.UIImage(root, "Stripe", sprites.Square, new Color(0.55f, 0.25f, 1f, 0.35f));
            TestSceneBuilder.Place(stripe.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1920f, 4f));

            TMP_Text title = TestSceneBuilder.UIText(root, "Title", "怪物討伐", 140f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(title.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1400f, 180f));
            title.color = new Color(0.2f, 0.95f, 1f, 1f);
            TMP_Text subtitle = TestSceneBuilder.UIText(root, "Subtitle", "賽博入侵　CYBER INVASION", 54f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(subtitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1400f, 80f));
            subtitle.color = new Color(0.75f, 0.55f, 1f, 1f);

            GameObject menuGo = TestSceneBuilder.UIObject(root, "MainMenu");
            TestSceneBuilder.Stretch(menuGo, 0f);
            var menu = menuGo.AddComponent<MainMenuUI>();
            Button start = TestSceneBuilder.UIButton(menuGo, "Start", "開始遊戲", new Vector2(0f, -10f), sprites.Square, font);
            Button creditsButton = TestSceneBuilder.UIButton(menuGo, "Credits", "製作群", new Vector2(0f, -110f), sprites.Square, font);
            Button quit = TestSceneBuilder.UIButton(menuGo, "Quit", "離開遊戲", new Vector2(0f, -210f), sprites.Square, font);
            TMP_Text version = TestSceneBuilder.UIText(menuGo, "Version", "v0.9", 24f, font, TextAlignmentOptions.BottomRight);
            TestSceneBuilder.Place(version.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 20f), new Vector2(600f, 40f));
            version.color = new Color(0.6f, 0.65f, 0.8f, 1f);
            TMP_Text hint = TestSceneBuilder.UIText(menuGo, "Hint", "WASD 移動　滑鼠瞄準射擊　Space 閃避　Q／E／R 技能　ESC 暫停", 26f, font,
                TextAlignmentOptions.Bottom);
            TestSceneBuilder.Place(hint.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1600f, 40f));
            hint.color = new Color(0.6f, 0.65f, 0.8f, 1f);

            CreditsUI creditsUi = BuildCreditsPanel(root, credits, sprites, font);

            EditorKit.SetRef(menu, "startButton", start);
            EditorKit.SetRef(menu, "creditsButton", creditsButton);
            EditorKit.SetRef(menu, "quitButton", quit);
            EditorKit.SetRef(menu, "credits", creditsUi);
            EditorKit.SetRef(menu, "versionText", version);

            TestSceneBuilder.EnsureEventSystem(scene, report);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("✔ 場景 MainMenu：開始遊戲、製作群、離開遊戲");
        }

        private static CreditsUI BuildCreditsPanel(GameObject canvas, CreditsData credits, EditorKit.Sprites sprites, TMP_FontAsset font)
        {
            GameObject holder = TestSceneBuilder.UIObject(canvas, "Credits");
            TestSceneBuilder.Stretch(holder, 0f);
            var ui = holder.AddComponent<CreditsUI>();

            Image panel = TestSceneBuilder.UIImage(holder, "Panel", sprites.Square, PanelColor);
            panel.raycastTarget = true;
            TestSceneBuilder.Stretch(panel.gameObject, 0f);

            Image viewport = TestSceneBuilder.UIImage(panel.gameObject, "Viewport", sprites.Square, new Color(0f, 0f, 0f, 0.01f));
            viewport.raycastTarget = true;
            TestSceneBuilder.Place(viewport.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(1300f, 820f));
            viewport.gameObject.AddComponent<RectMask2D>();

            TMP_Text body = TestSceneBuilder.UIText(viewport.gameObject, "Content", "製作群", 36f, font, TextAlignmentOptions.Top);
            var contentRect = (RectTransform)body.transform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 820f);
            var fitter = body.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            body.lineSpacing = 12f;

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.content = contentRect;
            scroll.viewport = (RectTransform)viewport.transform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            Button back = TestSceneBuilder.UIButton(panel.gameObject, "Back", "返回", new Vector2(0f, -440f), sprites.Square, font);

            EditorKit.SetRef(ui, "panel", panel.gameObject);
            EditorKit.SetRef(ui, "data", credits);
            EditorKit.SetRef(ui, "bodyText", body);
            EditorKit.SetRef(ui, "scroll", scroll);
            EditorKit.SetRef(ui, "backButton", back);
            panel.gameObject.SetActive(false);
            return ui;
        }

        // =====================================================================
        // 關卡選擇與技能樹（T19）
        // =====================================================================

        private static void BuildLevelSelect(EditorKit.Sprites sprites, TMP_FontAsset font, StringBuilder report)
        {
            Scene scene = ProjectSetup.OpenOrCreateScene("LevelSelect", report);
            sprites = EditorKit.PlaceholderSprites();
            font = EditorKit.FindChineseFont();
            if (TestSceneBuilder.FindRoot(scene, "UI_LevelSelect") != null)
            {
                return;
            }

            GameObject root = NewCanvas(scene, "UI_LevelSelect", 0);
            Image background = TestSceneBuilder.UIImage(root, "Background", sprites.Square, new Color(0.02f, 0.02f, 0.06f, 1f));
            TestSceneBuilder.Stretch(background.gameObject, 0f);

            GameObject selectGo = TestSceneBuilder.UIObject(root, "LevelSelect");
            TestSceneBuilder.Stretch(selectGo, 0f);
            var select = selectGo.AddComponent<LevelSelectUI>();

            TMP_Text title = TestSceneBuilder.UIText(selectGo, "Title", "選擇關卡", 72f, font, TextAlignmentOptions.Left);
            TestSceneBuilder.Place(title.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -50f), new Vector2(800f, 100f));
            TMP_Text cores = TestSceneBuilder.UIText(selectGo, "Cores", "高能核心 0", 40f, font, TextAlignmentOptions.Right);
            TestSceneBuilder.Place(cores.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -60f), new Vector2(600f, 60f));
            cores.color = new Color(1f, 0.9f, 0.3f, 1f);

            GameObject list = TestSceneBuilder.UIObject(selectGo, "List");
            TestSceneBuilder.Place(list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-260f, -20f), new Vector2(1000f, 640f));
            var layout = list.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            LevelCardView card = BuildLevelCard(list, sprites, font);

            Button skillTreeButton = TestSceneBuilder.UIButton(selectGo, "SkillTree", "技能樹", new Vector2(620f, 100f), sprites.Square, font);
            Button back = TestSceneBuilder.UIButton(selectGo, "Back", "返回主選單", new Vector2(620f, -10f), sprites.Square, font);
            TMP_Text message = TestSceneBuilder.UIText(selectGo, "Message", "", 28f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(message.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(1600f, 50f));

            SkillTreeUI skillTree = BuildSkillTree(root, sprites, font);

            EditorKit.SetRef(select, "listRoot", list.transform);
            EditorKit.SetRef(select, "cardTemplate", card);
            EditorKit.SetRef(select, "coreText", cores);
            EditorKit.SetRef(select, "messageText", message);
            EditorKit.SetRef(select, "skillTreeButton", skillTreeButton);
            EditorKit.SetRef(select, "backButton", back);
            EditorKit.SetRef(select, "skillTree", skillTree);

            TestSceneBuilder.EnsureEventSystem(scene, report);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("✔ 場景 LevelSelect：關卡卡片（評級、最佳時間、鎖定）、技能樹、返回主選單");
        }

        private static LevelCardView BuildLevelCard(GameObject list, EditorKit.Sprites sprites, TMP_FontAsset font)
        {
            Image background = TestSceneBuilder.UIImage(list, "CardTemplate", sprites.Square, new Color(0.06f, 0.12f, 0.24f, 0.95f));
            background.raycastTarget = true;
            ((RectTransform)background.transform).sizeDelta = new Vector2(1000f, 160f);
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.75f, 0.95f, 1f, 1f);
            colors.selectedColor = new Color(0.75f, 0.95f, 1f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.8f);
            button.colors = colors;

            TMP_Text title = TestSceneBuilder.UIText(background.gameObject, "Title", "第 1 關　高架橋", 44f, font, TextAlignmentOptions.Left);
            TestSceneBuilder.Place(title.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -22f), new Vector2(760f, 60f));
            TMP_Text detail = TestSceneBuilder.UIText(background.gameObject, "Detail", "尚未通關", 28f, font, TextAlignmentOptions.Left);
            TestSceneBuilder.Place(detail.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 22f), new Vector2(800f, 50f));
            detail.color = new Color(0.75f, 0.8f, 0.95f, 1f);
            TMP_Text rank = TestSceneBuilder.UIText(background.gameObject, "Rank", "-", 96f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(rank.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(140f, 140f));

            var view = background.gameObject.AddComponent<LevelCardView>();
            EditorKit.SetRef(view, "button", button);
            EditorKit.SetRef(view, "background", background);
            EditorKit.SetRef(view, "titleText", title);
            EditorKit.SetRef(view, "detailText", detail);
            EditorKit.SetRef(view, "rankText", rank);
            background.gameObject.SetActive(false);
            return view;
        }

        private static SkillTreeUI BuildSkillTree(GameObject canvas, EditorKit.Sprites sprites, TMP_FontAsset font)
        {
            GameObject holder = TestSceneBuilder.UIObject(canvas, "SkillTree");
            TestSceneBuilder.Stretch(holder, 0f);
            var ui = holder.AddComponent<SkillTreeUI>();

            Image panel = TestSceneBuilder.UIImage(holder, "Panel", sprites.Square, PanelColor);
            panel.raycastTarget = true;
            TestSceneBuilder.Stretch(panel.gameObject, 0f);

            TMP_Text title = TestSceneBuilder.UIText(panel.gameObject, "Title", "技能樹", 72f, font, TextAlignmentOptions.Left);
            TestSceneBuilder.Place(title.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -50f), new Vector2(800f, 100f));
            TMP_Text cores = TestSceneBuilder.UIText(panel.gameObject, "Cores", "高能核心 0", 40f, font, TextAlignmentOptions.Right);
            TestSceneBuilder.Place(cores.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -60f), new Vector2(600f, 60f));
            cores.color = new Color(1f, 0.9f, 0.3f, 1f);

            GameObject list = TestSceneBuilder.UIObject(panel.gameObject, "Grid");
            TestSceneBuilder.Place(list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1680f, 460f));
            var grid = list.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(540f, 210f);
            grid.spacing = new Vector2(30f, 30f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;

            SkillNodeView node = BuildSkillNode(list, sprites, font);

            TMP_Text message = TestSceneBuilder.UIText(panel.gameObject, "Message", "", 30f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(message.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(1600f, 50f));
            Button close = TestSceneBuilder.UIButton(panel.gameObject, "Close", "返回", new Vector2(0f, -440f), sprites.Square, font);

            EditorKit.SetRef(ui, "panel", panel.gameObject);
            EditorKit.SetRef(ui, "listRoot", list.transform);
            EditorKit.SetRef(ui, "nodeTemplate", node);
            EditorKit.SetRef(ui, "coreText", cores);
            EditorKit.SetRef(ui, "messageText", message);
            EditorKit.SetRef(ui, "closeButton", close);
            panel.gameObject.SetActive(false);
            return ui;
        }

        private static SkillNodeView BuildSkillNode(GameObject list, EditorKit.Sprites sprites, TMP_FontAsset font)
        {
            Image background = TestSceneBuilder.UIImage(list, "NodeTemplate", sprites.Square, new Color(0.06f, 0.1f, 0.2f, 0.95f));
            TMP_Text name = TestSceneBuilder.UIText(background.gameObject, "Name", "衝擊波", 38f, font, TextAlignmentOptions.Left);
            TestSceneBuilder.Place(name.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(490f, 52f));
            TMP_Text description = TestSceneBuilder.UIText(background.gameObject, "Description", "說明", 24f, font, TextAlignmentOptions.TopLeft);
            TestSceneBuilder.Place(description.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -74f), new Vector2(490f, 64f));
            description.color = new Color(0.8f, 0.85f, 0.95f, 1f);
            TMP_Text status = TestSceneBuilder.UIText(background.gameObject, "Status", "花費 10 核心", 26f, font, TextAlignmentOptions.Left);
            TestSceneBuilder.Place(status.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(320f, 44f));

            Button unlock = TestSceneBuilder.UIButton(background.gameObject, "Unlock", "解鎖", Vector2.zero, sprites.Square, font);
            TestSceneBuilder.Place(unlock.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 14f), new Vector2(170f, 60f));
            TMP_Text unlockLabel = unlock.GetComponentInChildren<TMP_Text>();
            if (unlockLabel != null)
            {
                unlockLabel.fontSize = 30f;
            }

            var view = background.gameObject.AddComponent<SkillNodeView>();
            EditorKit.SetRef(view, "background", background);
            EditorKit.SetRef(view, "nameText", name);
            EditorKit.SetRef(view, "descriptionText", description);
            EditorKit.SetRef(view, "statusText", status);
            EditorKit.SetRef(view, "unlockButton", unlock);
            background.gameObject.SetActive(false);
            return view;
        }

        // =====================================================================
        // 工具
        // =====================================================================

        [MenuItem("CyberInvasion/工具/刪除存檔", priority = 50)]
        public static void DeleteSave()
        {
            string directory = Application.persistentDataPath;
            if (!EditorKit.Dialog("刪除存檔", "刪除 " + SaveFileStore.MainPath(directory) + "？\n（核心、技能、通關紀錄都會清空）", "刪除", "取消"))
            {
                return;
            }

            SaveFileStore.Delete(directory);
            if (Application.isPlaying && SaveSystem.Instance != null)
            {
                SaveSystem.Instance.ResetSave();
                if (SkillSystem.Instance != null)
                {
                    SkillSystem.Instance.Reload();
                }
            }

            Debug.Log("[CyberInvasion] 已刪除存檔");
        }

        [MenuItem("CyberInvasion/工具/開啟存檔資料夾", priority = 51)]
        public static void OpenSaveFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }
    }
}
