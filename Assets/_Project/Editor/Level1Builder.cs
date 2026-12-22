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
    /// 選單 CyberInvasion/3：建立 M2（T10–T15）的資料、prefab 與關卡 1「高架橋」。
    /// 資料與 prefab 已存在就略過（不覆蓋你調整過的數值）；想重建就刪掉再執行。
    /// 場景：四個區域（遭遇戰、封鎖戰 2 波、遭遇戰、Boss 區）、閘門、觸發區、生成點、Boss、LevelManager、結算畫面。
    /// 若 Level1 裡還有 M1 測試物件（Arena、測試靶、假人、砲台），會先移除；M1 測試改在 Sandbox（選單 2）。
    /// </summary>
    public static class Level1Builder
    {
        internal const string EnemyDataDir = Paths.Data + "/Enemies";
        internal const string BossDataDir = Paths.Data + "/Boss";
        internal const string LevelDataDir = Paths.Data + "/Levels";
        private const string LayoutRoot = "Level1_Layout";

        private static readonly string[] M1TestObjects = { "Arena", "TrainingTarget", "ContactDummy", "TestTurret" };

        internal static readonly Color FloorColor = new Color(0.05f, 0.06f, 0.11f, 1f);
        internal static readonly Color CorridorColor = new Color(0.08f, 0.09f, 0.16f, 1f);

        internal sealed class Assets
        {
            public Projectile EnemyBullet;
            public Projectile BossBullet;
            public BurstEffect DeathFx;
            public BurstEffect PartBreakFx;
            public CorePickup Core;
            public EnemyBase Trojan;
            public EnemyBase PacketBlocker;
            public EnemyBase TestHp150;
            public GameObject BossPrefab;
            public LevelData Level1;
            public GameObject ResultPrefab;
        }

        internal struct RoomSpec
        {
            public Vector2 Center;
            public Vector2 Size;
            public bool LeftDoor;
            public bool RightDoor;

            public RoomSpec(Vector2 center, Vector2 size, bool leftDoor, bool rightDoor)
            {
                Center = center;
                Size = size;
                LeftDoor = leftDoor;
                RightDoor = rightDoor;
            }
        }

        internal const float DoorHalf = 2f;

        private static readonly RoomSpec[] Rooms =
        {
            new RoomSpec(new Vector2(0f, 0f), new Vector2(24f, 16f), false, true),
            new RoomSpec(new Vector2(26f, 0f), new Vector2(24f, 16f), true, true),
            new RoomSpec(new Vector2(52f, 0f), new Vector2(24f, 16f), true, true),
            new RoomSpec(new Vector2(81f, 0f), new Vector2(30f, 20f), true, false)
        };

        private static readonly Vector2 PlayerSpawn = new Vector2(-9f, 0f);
        private static readonly Vector2 BossPosition = new Vector2(88f, 0f);

        [MenuItem("CyberInvasion/3. 建立關卡 1（T10–T15）", priority = 3)]
        public static void Build()
        {
            if (!TestSceneBuilder.CheckPrerequisites())
            {
                return;
            }

            if (!File.Exists(Paths.Scene("Level1")))
            {
                EditorUtility.DisplayDialog("請先做專案設定", "找不到 Level1 場景。請先執行選單 CyberInvasion/1 專案設定。", "確定");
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

                PlayerStats stats = EditorKit.LoadOrCreate<PlayerStats>(TestSceneBuilder.PlayerStatsPath);
                Projectile playerBullet = TestSceneBuilder.EnsureBulletPrefab("PlayerBullet", GameLayers.PlayerBullet,
                    TestSceneBuilder.Cyan, sprites.Circle, report);
                GameObject playerPrefab = TestSceneBuilder.EnsurePlayerPrefab(stats, playerBullet, sprites, report);
                GameObject gameplayUi = TestSceneBuilder.EnsureUIPrefab(sprites, font, report);

                Assets assets = CreateAssets(sprites, font, report);
                AssetDatabase.SaveAssets(); // 開場景前先寫入磁碟

                AddHurtDummyToSandbox(assets, report);
                BuildLevelScene(assets, playerPrefab, gameplayUi, sprites, report);

                AssetDatabase.SaveAssets();
                Debug.Log("[CyberInvasion] 關卡 1\n" + report);
                EditorUtility.DisplayDialog("關卡 1", report +
                    "\n按 Play 開始。LevelManager 的 Debug Start Sector 填 3 可以直接從 Boss 區開始。", "確定");
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("建立關卡 1 失敗", exception.Message + "\n\n已完成：\n" + report, "確定");
            }
        }

        // =====================================================================
        // 資料與 prefab
        // =====================================================================

        internal static Assets CreateAssets(EditorKit.Sprites sprites, TMP_FontAsset font, StringBuilder report)
        {
            var assets = new Assets();
            assets.EnemyBullet = TestSceneBuilder.EnsureBulletPrefab("EnemyBullet", GameLayers.EnemyBullet,
                new Color(1f, 0.3f, 0.75f, 1f), sprites.Circle, report);
            assets.BossBullet = EnsureBossBullet(sprites, report);
            assets.DeathFx = EnsureBurst("FX_EnemyDeath", sprites, 10, new Color(1f, 0.6f, 0.3f, 1f), 0, Color.clear, 0.45f, 2f, 6f, report);
            assets.PartBreakFx = EnsureBurst("FX_PartBreak", sprites, 16, new Color(0.3f, 0.75f, 1f, 1f), 14,
                new Color(0.2f, 1f, 0.5f, 1f), 0.9f, 3f, 9f, report);
            assets.Core = EnsureCorePickup(sprites, report);

            EnemyData trojanData = EnsureEnemyData("EnemyData_TrojanHorse", data =>
            {
                data.id = "trojan_horse";
                data.displayName = "特洛伊木馬";
                data.maxHp = 30;
                data.moveSpeed = 2.8f;
                data.contactDamage = 8;
                data.coreDropMin = 1;
                data.coreDropMax = 2;
            }, report);

            EnemyData packetData = EnsureEnemyData("EnemyData_PacketBlocker", data =>
            {
                data.id = "packet_blocker";
                data.displayName = "阻斷封包獸";
                data.maxHp = 20;
                data.moveSpeed = 2.2f;
                data.contactDamage = 8;
                data.bulletDamage = 5;
                data.bulletSpeed = 7f;
                data.fireInterval = 1.4f;
                data.attackRange = 9f;
                data.keepDistanceMin = 4f;
                data.keepDistanceMax = 7f;
                data.coreDropMin = 1;
                data.coreDropMax = 2;
            }, report);

            EnemyData bossData = EnsureEnemyData("EnemyData_NeuronCore", data =>
            {
                data.id = "neuron_core";
                data.displayName = "神經元核心";
                data.maxHp = 1500;
                data.moveSpeed = 1.2f;
                data.contactDamage = 15;
                data.coreDropMin = 20;
                data.coreDropMax = 20;
            }, report);

            EnemyData testData = EnsureEnemyData("EnemyData_TestHP150", data =>
            {
                data.id = "test_hp150";
                data.displayName = "測試用高 HP 怪物";
                data.maxHp = 150;
                data.moveSpeed = 0f;
                data.contactDamage = 0;
                data.coreDropMin = 0;
                data.coreDropMax = 0;
            }, report);

            assets.Trojan = EnsureEnemyPrefab("Enemy_TrojanHorse", trojanData, sprites.Square, new Color(1f, 0.45f, 0.2f, 1f),
                0.8f, false, assets, report);
            assets.PacketBlocker = EnsureEnemyPrefab("Enemy_PacketBlocker", packetData, sprites.Circle,
                new Color(0.7f, 0.3f, 1f, 1f), 0.8f, true, assets, report);
            assets.TestHp150 = EnsureTestEnemy(testData, sprites, assets, report);
            assets.BossPrefab = EnsureBoss(bossData, sprites, assets, report);
            assets.Level1 = EnsureLevelData(assets, report);
            EnsureLevel2Data(report);
            assets.ResultPrefab = EnsureResultPrefab(sprites, font, report);
            return assets;
        }

        internal static EnemyData EnsureEnemyData(string fileName, System.Action<EnemyData> init, StringBuilder report)
        {
            string path = EnemyDataDir + "/" + fileName + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (existing != null)
            {
                return existing;
            }

            EnemyData data = EditorKit.LoadOrCreate<EnemyData>(path);
            init(data);
            EditorUtility.SetDirty(data);
            report.AppendLine("✔ " + fileName);
            return data;
        }

        internal static T EnsureAsset<T>(string path, System.Action<T> init, StringBuilder report) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T asset = EditorKit.LoadOrCreate<T>(path);
            init(asset);
            EditorUtility.SetDirty(asset);
            report.AppendLine("✔ " + Path.GetFileNameWithoutExtension(path));
            return asset;
        }

        private static Projectile EnsureBossBullet(EditorKit.Sprites sprites, StringBuilder report)
        {
            string path = Paths.Prefabs + "/BossBullet.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<Projectile>() != null)
            {
                return existing.GetComponent<Projectile>();
            }

            var go = new GameObject("BossBullet");
            go.layer = GameLayers.EnemyBullet;
            go.transform.localScale = Vector3.one * 0.42f;
            EditorKit.AddSprite(go, sprites.Circle, new Color(1f, 0.55f, 0.15f, 1f), 50);
            var projectile = go.AddComponent<Projectile>();
            EditorKit.SetFloat(projectile, "radius", 0.18f);
            GameObject prefab = EditorKit.SavePrefab(go, path);
            report.AppendLine("✔ Prefab BossBullet");
            return prefab.GetComponent<Projectile>();
        }

        private static BurstEffect EnsureBurst(string name, EditorKit.Sprites sprites, int sparkCount, Color sparkColor,
            int bitCount, Color bitColor, float duration, float speedMin, float speedMax, StringBuilder report)
        {
            string path = Paths.Prefabs + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<BurstEffect>() != null)
            {
                return existing.GetComponent<BurstEffect>();
            }

            var root = new GameObject(name);
            var sparks = new Object[sparkCount];
            for (int i = 0; i < sparkCount; i++)
            {
                GameObject spark = EditorKit.Child(root, "Spark" + i, Vector2.zero, new Vector2(0.35f, 0.06f));
                sparks[i] = EditorKit.AddSprite(spark, sprites.Square, sparkColor, 60);
            }

            var bits = new Object[bitCount];
            for (int i = 0; i < bitCount; i++)
            {
                GameObject bit = EditorKit.Child(root, "Bit" + i, Vector2.zero, new Vector2(0.12f, 0.12f));
                bits[i] = EditorKit.AddSprite(bit, sprites.Square, bitColor, 61);
            }

            var effect = root.AddComponent<BurstEffect>();
            EditorKit.SetRefs(effect, "sparks", sparks);
            EditorKit.SetRefs(effect, "bits", bits);
            EditorKit.SetFloat(effect, "duration", duration);
            EditorKit.SetFloat(effect, "sparkSpeedMin", speedMin);
            EditorKit.SetFloat(effect, "sparkSpeedMax", speedMax);
            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ Prefab " + name);
            return prefab.GetComponent<BurstEffect>();
        }

        private static CorePickup EnsureCorePickup(EditorKit.Sprites sprites, StringBuilder report)
        {
            string path = Paths.Prefabs + "/Pickup_Core.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<CorePickup>() != null)
            {
                return existing.GetComponent<CorePickup>();
            }

            var root = new GameObject("Pickup_Core");
            root.layer = GameLayers.Pickup;
            GameObject visual = EditorKit.Child(root, "Visual", Vector2.zero, new Vector2(0.28f, 0.28f));
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            EditorKit.AddSprite(visual, sprites.Square, new Color(1f, 0.9f, 0.2f, 1f), 30);
            var pickup = root.AddComponent<CorePickup>();
            EditorKit.SetRef(pickup, "visual", visual.transform);
            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ Prefab Pickup_Core（高能核心）");
            return prefab.GetComponent<CorePickup>();
        }

        internal static EnemyBase EnsureEnemyPrefab(string name, EnemyData data, Sprite sprite, Color color, float size,
            bool ranged, Assets assets, StringBuilder report)
        {
            string path = Paths.Prefabs + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<EnemyBase>() != null)
            {
                return existing.GetComponent<EnemyBase>();
            }

            var root = new GameObject(name);
            root.layer = GameLayers.Enemy;
            EditorKit.AddBody(root, RigidbodyType2D.Dynamic);
            var collider = root.AddComponent<CircleCollider2D>();
            collider.radius = size * 0.5f;
            GameObject body = EditorKit.Child(root, "Body", Vector2.zero, Vector2.one * size);
            SpriteRenderer renderer = EditorKit.AddSprite(body, sprite, color, 8);

            var enemy = root.AddComponent<EnemyBase>();
            EditorKit.SetRef(enemy, "data", data);
            EditorKit.SetRef(enemy, "bodyRenderer", renderer);
            EditorKit.SetRef(enemy, "corePickupPrefab", assets.Core);
            EditorKit.SetRef(enemy, "deathEffect", assets.DeathFx);
            root.AddComponent<Hitbox>();

            if (ranged)
            {
                root.AddComponent<KeepDistanceBehaviour>();
                var shooter = root.AddComponent<RangedShootBehaviour>();
                EditorKit.SetRef(shooter, "bulletPrefab", assets.EnemyBullet);
            }
            else
            {
                root.AddComponent<ChaseBehaviour>();
            }

            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ Prefab " + name + "（" + data.displayName + "）");
            return prefab.GetComponent<EnemyBase>();
        }

        private static EnemyBase EnsureTestEnemy(EnemyData data, EditorKit.Sprites sprites, Assets assets, StringBuilder report)
        {
            string path = Paths.Prefabs + "/Enemy_TestHP150.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<EnemyBase>() != null)
            {
                return existing.GetComponent<EnemyBase>();
            }

            var root = new GameObject("Enemy_TestHP150");
            root.layer = GameLayers.Enemy;
            Rigidbody2D body = EditorKit.AddBody(root, RigidbodyType2D.Dynamic);
            body.mass = 1000f;
            var collider = root.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one * 1.2f;
            GameObject visual = EditorKit.Child(root, "Body", Vector2.zero, Vector2.one * 1.2f);
            SpriteRenderer renderer = EditorKit.AddSprite(visual, sprites.Square, new Color(0.6f, 0.65f, 0.75f, 1f), 8);
            var enemy = root.AddComponent<EnemyBase>();
            EditorKit.SetRef(enemy, "data", data);
            EditorKit.SetRef(enemy, "bodyRenderer", renderer);
            EditorKit.SetRef(enemy, "deathEffect", assets.DeathFx);
            var serialized = new SerializedObject(enemy);
            serialized.FindProperty("logHurt").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ Prefab Enemy_TestHP150（TC-HIT-02 用）");
            return prefab.GetComponent<EnemyBase>();
        }

        private static GameObject EnsureBoss(EnemyData data, EditorKit.Sprites sprites, Assets assets, StringBuilder report)
        {
            string path = Paths.Prefabs + "/Boss_NeuronCore.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<BossController>() != null)
            {
                return existing;
            }

            // 招式（SDD §3.3、規格補充 E）
            BossAttackData aimed = EnsureAsset<BossAttackData>(BossDataDir + "/Attack_L1_aimed_single.asset", a =>
            {
                a.id = "aimed_single";
                a.pattern = BossAttackPattern.AimedBurst;
                a.waves = 4;
                a.bulletsPerWave = 1;
                a.waveInterval = 0.28f;
                a.damage = 15;
                a.bulletSpeed = 9f;
            }, report);
            BossAttackData spread = EnsureAsset<BossAttackData>(BossDataDir + "/Attack_L1_aimed_spread.asset", a =>
            {
                a.id = "aimed_spread";
                a.pattern = BossAttackPattern.Spread;
                a.waves = 3;
                a.bulletsPerWave = 5;
                a.spreadAngle = 50f;
                a.waveInterval = 0.4f;
                a.damage = 15;
                a.bulletSpeed = 7.5f;
            }, report);
            BossAttackData radial = EnsureAsset<BossAttackData>(BossDataDir + "/Attack_L1_radial_burst.asset", a =>
            {
                a.id = "radial_burst";
                a.pattern = BossAttackPattern.Radial;
                a.waves = 3;
                a.bulletsPerWave = 14;
                a.waveInterval = 0.45f;
                a.damage = 18;
                a.bulletSpeed = 6f;
            }, report);
            BossPhaseData phase = EnsureAsset<BossPhaseData>(BossDataDir + "/Phase_L1_1.asset", p =>
            {
                p.hpThreshold = 1f;
                p.attacks = new[] { aimed, spread, radial };
                p.attackInterval = 1.8f;
                p.moveSpeed = 1.2f;
            }, report);
            BodyPartData leftData = EnsureAsset<BodyPartData>(BossDataDir + "/Part_L1_LeftSynapse.asset", p =>
            {
                p.partId = "left_synapse";
                p.displayName = "左突觸節點";
                p.maxHp = 200;
                p.blockedAttack = "aimed_spread";
                p.staggerDuration = 1.5f;
            }, report);
            BodyPartData rightData = EnsureAsset<BodyPartData>(BossDataDir + "/Part_L1_RightSynapse.asset", p =>
            {
                p.partId = "right_synapse";
                p.displayName = "右突觸節點";
                p.maxHp = 200;
                p.blockedAttack = "radial_burst";
                p.staggerDuration = 1.5f;
            }, report);

            var root = new GameObject("Boss_NeuronCore");
            root.layer = GameLayers.Enemy;
            Rigidbody2D body = EditorKit.AddBody(root, RigidbodyType2D.Dynamic);
            body.mass = 200f;
            var collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 1.25f;
            GameObject visual = EditorKit.Child(root, "Body", Vector2.zero, Vector2.one * 2.6f);
            SpriteRenderer bodyRenderer = EditorKit.AddSprite(visual, sprites.Circle, new Color(0.25f, 0.55f, 1f, 1f), 8);
            GameObject eye = EditorKit.Child(root, "Nucleus", Vector2.zero, Vector2.one * 0.9f);
            EditorKit.AddSprite(eye, sprites.Ring, new Color(0.8f, 0.95f, 1f, 1f), 9);

            CreatePart(root, "Part_LeftSynapse", new Vector2(-1.8f, 0.5f), leftData, sprites);
            CreatePart(root, "Part_RightSynapse", new Vector2(1.8f, 0.5f), rightData, sprites);
            GameObject firePoint = EditorKit.Child(root, "FirePoint", new Vector2(0f, -0.3f), Vector2.one);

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
            report.AppendLine("✔ Prefab Boss_NeuronCore（神經元核心，HP 1500，兩個部位各 200）");
            return prefab;
        }

        internal static void CreatePart(GameObject boss, string name, Vector2 position, BodyPartData data, EditorKit.Sprites sprites)
        {
            GameObject part = EditorKit.Child(boss, name, position, Vector2.one);
            part.layer = GameLayers.Enemy;
            var collider = part.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;
            SpriteRenderer renderer = EditorKit.AddSprite(part, sprites.Circle, new Color(0.2f, 1f, 0.85f, 1f), 10);
            var component = part.AddComponent<BodyPart>();
            EditorKit.SetRef(component, "data", data);
            EditorKit.SetRef(component, "partRenderer", renderer);
        }

        internal static WaveEntry Entry(EnemyBase prefab, int count)
        {
            return new WaveEntry { prefab = prefab, count = count };
        }

        internal static WaveConfig Wave(params WaveEntry[] entries)
        {
            return new WaveConfig { entries = entries };
        }

        private static LevelData EnsureLevelData(Assets assets, StringBuilder report)
        {
            return EnsureAsset<LevelData>(LevelDataDir + "/Level1.asset", level =>
            {
                level.levelId = "level1";
                level.levelNumber = 1;
                level.displayName = "高架橋";
                level.sceneName = "Level1";
                level.implemented = true;
                level.t1 = 180f;
                level.t2 = 270f;
                level.t3 = 400f;
                level.firstClearCores = 10;
                level.sectors = new[]
                {
                    new SectorConfig
                    {
                        displayName = "匝道入口",
                        type = SectorType.Encounter,
                        waves = new[] { Wave(Entry(assets.Trojan, 4), Entry(assets.PacketBlocker, 2)) }
                    },
                    new SectorConfig
                    {
                        displayName = "收費站封鎖",
                        type = SectorType.Lockdown,
                        waves = new[]
                        {
                            Wave(Entry(assets.Trojan, 5), Entry(assets.PacketBlocker, 2)),
                            Wave(Entry(assets.Trojan, 4), Entry(assets.PacketBlocker, 4))
                        }
                    },
                    new SectorConfig
                    {
                        displayName = "斷裂橋面",
                        type = SectorType.Encounter,
                        waves = new[] { Wave(Entry(assets.Trojan, 5), Entry(assets.PacketBlocker, 3)) }
                    },
                    new SectorConfig
                    {
                        displayName = "神經元核心",
                        type = SectorType.Boss,
                        waves = new WaveConfig[0]
                    }
                };
            }, report);
        }

        private static void EnsureLevel2Data(StringBuilder report)
        {
            EnsureAsset<LevelData>(LevelDataDir + "/Level2.asset", level =>
            {
                level.levelId = "level2";
                level.levelNumber = 2;
                level.displayName = "資料核心";
                level.sceneName = "Level2";
                level.implemented = false; // T20 完成後改為 true
                level.t1 = 240f;
                level.t2 = 360f;
                level.t3 = 520f;
                level.firstClearCores = 10;
                level.sectors = new SectorConfig[0];
            }, report);
        }

        internal static GameObject EnsureResultPrefab(EditorKit.Sprites sprites, TMP_FontAsset font, StringBuilder report)
        {
            string path = Paths.Prefabs + "/UI_Result.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                return existing;
            }

            var root = new GameObject("UI_Result", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // 以高度為準（TC-UI-01：16:9、21:9）
            root.AddComponent<GraphicRaycaster>();

            GameObject holder = TestSceneBuilder.UIObject(root, "ResultUI");
            TestSceneBuilder.Stretch(holder, 0f);
            var result = holder.AddComponent<ResultUI>();

            Image panel = TestSceneBuilder.UIImage(holder, "Panel", sprites.Square, new Color(0f, 0f, 0.03f, 0.85f));
            panel.raycastTarget = true;
            TestSceneBuilder.Stretch(panel.gameObject, 0f);
            TMP_Text title = TestSceneBuilder.UIText(panel.gameObject, "Title", "關卡完成", 64f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(title.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1400f, 90f));
            TMP_Text rank = TestSceneBuilder.UIText(panel.gameObject, "Rank", "S", 220f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(rank.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(600f, 260f));
            TMP_Text detail = TestSceneBuilder.UIText(panel.gameObject, "Detail", "時間", 36f, font, TextAlignmentOptions.Center);
            TestSceneBuilder.Place(detail.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(1200f, 280f));
            Button retry = TestSceneBuilder.UIButton(panel.gameObject, "Retry", "重試", new Vector2(-240f, -360f), sprites.Square, font);
            Button back = TestSceneBuilder.UIButton(panel.gameObject, "LevelSelect", "返回關卡選擇", new Vector2(240f, -360f), sprites.Square, font);

            EditorKit.SetRef(result, "panel", panel.gameObject);
            EditorKit.SetRef(result, "titleText", title);
            EditorKit.SetRef(result, "rankText", rank);
            EditorKit.SetRef(result, "detailText", detail);
            EditorKit.SetRef(result, "retryButton", retry);
            EditorKit.SetRef(result, "levelSelectButton", back);
            panel.gameObject.SetActive(false);

            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ Prefab UI_Result（結算畫面）");
            return prefab;
        }

        // =====================================================================
        // 場景
        // =====================================================================

        private static void AddHurtDummyToSandbox(Assets assets, StringBuilder report)
        {
            if (!File.Exists(Paths.Scene(Paths.SandboxScene)))
            {
                report.AppendLine("（Sandbox 場景不存在：執行選單 2 後再跑一次選單 3，就會放入 TC-HIT-02 測試怪）");
                return;
            }

            Scene sandbox = EditorSceneManager.OpenScene(Paths.Scene(Paths.SandboxScene), OpenSceneMode.Single);
            if (TestSceneBuilder.FindRoot(sandbox, "HurtDummy_HP150") != null)
            {
                return;
            }

            // 開場景後舊的參照可能已被卸載，重新讀取
            var testPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Paths.Prefabs + "/Enemy_TestHP150.prefab");
            var dummy = (GameObject)PrefabUtility.InstantiatePrefab(testPrefab, sandbox);
            dummy.name = "HurtDummy_HP150";
            dummy.transform.position = new Vector3(10f, -5f, 0f);
            EditorSceneManager.MarkSceneDirty(sandbox);
            EditorSceneManager.SaveScene(sandbox);
            report.AppendLine("✔ Sandbox 加入 HurtDummy_HP150（TC-HIT-02）");
        }

        private static void BuildLevelScene(Assets assets, GameObject playerPrefab, GameObject gameplayUi,
            EditorKit.Sprites sprites, StringBuilder report)
        {
            Scene scene = EditorSceneManager.OpenScene(Paths.Scene("Level1"), OpenSceneMode.Single);

            // 開場景後舊的參照可能已被卸載，重新讀取（Ensure* 對已存在的資產只做載入）
            sprites = EditorKit.PlaceholderSprites();
            TMP_FontAsset font = EditorKit.FindChineseFont();
            PlayerStats stats = EditorKit.LoadOrCreate<PlayerStats>(TestSceneBuilder.PlayerStatsPath);
            Projectile playerBullet = TestSceneBuilder.EnsureBulletPrefab("PlayerBullet", GameLayers.PlayerBullet,
                TestSceneBuilder.Cyan, sprites.Circle, report);
            playerPrefab = TestSceneBuilder.EnsurePlayerPrefab(stats, playerBullet, sprites, report);
            gameplayUi = TestSceneBuilder.EnsureUIPrefab(sprites, font, report);
            assets = CreateAssets(sprites, font, report);

            var leftovers = new List<GameObject>();
            foreach (string name in M1TestObjects)
            {
                GameObject found = TestSceneBuilder.FindRoot(scene, name);
                if (found != null)
                {
                    leftovers.Add(found);
                }
            }

            if (leftovers.Count > 0)
            {
                bool remove = EditorUtility.DisplayDialog("移除 M1 測試物件",
                    "Level1 裡有 M1 的測試物件（場地、測試靶、假人、砲台）。要移除並改建正式關卡嗎？\nM1 測試請改用選單 2 建立的 Sandbox 場景。",
                    "移除並繼續", "取消");
                if (!remove)
                {
                    report.AppendLine("已取消：Level1 沒有變更");
                    return;
                }

                foreach (GameObject leftover in leftovers)
                {
                    Object.DestroyImmediate(leftover);
                }

                report.AppendLine("✔ 移除 Level1 的 M1 測試物件");
            }

            GameObject player = TestSceneBuilder.FindRoot(scene, "Player");
            if (player == null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                report.AppendLine("✔ 玩家");
            }

            player.transform.position = new Vector3(PlayerSpawn.x, PlayerSpawn.y, 0f);
            TestSceneBuilder.EnsureCamera(scene, player.transform, report);
            TestSceneBuilder.EnsureCrosshair(scene, sprites, report);
            if (TestSceneBuilder.FindRoot(scene, "UI_Gameplay") == null)
            {
                PrefabUtility.InstantiatePrefab(gameplayUi, scene);
                report.AppendLine("✔ HUD 與暫停選單");
            }

            if (TestSceneBuilder.FindRoot(scene, "UI_Result") == null)
            {
                PrefabUtility.InstantiatePrefab(assets.ResultPrefab, scene);
                report.AppendLine("✔ 結算畫面");
            }

            TestSceneBuilder.EnsureEventSystem(scene, report);

            BossController boss = null;
            GameObject bossObject = TestSceneBuilder.FindRoot(scene, "Boss_NeuronCore");
            if (bossObject == null)
            {
                bossObject = (GameObject)PrefabUtility.InstantiatePrefab(assets.BossPrefab, scene);
                bossObject.transform.position = new Vector3(BossPosition.x, BossPosition.y, 0f);
                report.AppendLine("✔ Boss 神經元核心");
            }

            boss = bossObject.GetComponent<BossController>();

            if (TestSceneBuilder.FindRoot(scene, LayoutRoot) == null)
            {
                BuildLayout(scene, sprites, boss);
                report.AppendLine("✔ 關卡配置：4 個區域、3 道閘門、觸發區（Trigger 圖層）與生成點");
            }
            else
            {
                report.AppendLine("（" + LayoutRoot + " 已存在，未重建；刪掉它再執行可重建）");
            }

            GameObject managerObject = TestSceneBuilder.FindRoot(scene, "LevelManager");
            if (managerObject == null)
            {
                managerObject = new GameObject("LevelManager");
                TestSceneBuilder.AddToScene(managerObject, scene);
                report.AppendLine("✔ LevelManager");
            }

            var manager = managerObject.GetComponent<LevelManager>();
            if (manager == null)
            {
                manager = managerObject.AddComponent<LevelManager>();
            }

            EditorKit.SetRef(manager, "level", assets.Level1);
            EditorKit.SetRef(manager, "boss", boss);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = managerObject;
        }

        private static void BuildLayout(Scene scene, EditorKit.Sprites sprites, BossController boss)
        {
            var root = new GameObject(LayoutRoot);
            TestSceneBuilder.AddToScene(root, scene);

            GameObject rooms = Group(root, "Rooms");
            for (int i = 0; i < Rooms.Length; i++)
            {
                BuildRoom(rooms, "Room" + (i + 1), Rooms[i], sprites);
            }

            // 房間之間的門口地板與閘門（門口寬 2、高 4）
            GameObject gates = Group(root, "Gates");
            var gateList = new List<Gate>();
            for (int i = 0; i < Rooms.Length - 1; i++)
            {
                float x = Rooms[i].Center.x + Rooms[i].Size.x * 0.5f + 1f;
                GameObject floor = EditorKit.Child(rooms, "Doorway" + (i + 1), new Vector2(x, 0f), new Vector2(2f, DoorHalf * 2f));
                floor.layer = 0;
                EditorKit.AddSprite(floor, sprites.Square, CorridorColor, -100);
                gateList.Add(CreateGate(gates, "Gate" + (i + 1), new Vector2(x, 0f), sprites));
            }

            GameObject sectors = Group(root, "Sectors");
            CreateSector(sectors, 0, "Sector0_匝道入口", new Vector2(3f, 0f), new Vector2(14f, 14f),
                new[] { new Vector2(6f, 5f), new Vector2(8f, -4f), new Vector2(9.5f, 2f), new Vector2(4f, -5.5f) },
                new Gate[0], null, new Vector2(-9f, 0f));
            CreateSector(sectors, 1, "Sector1_收費站封鎖", new Vector2(26f, 0f), new Vector2(20f, 13f),
                new[]
                {
                    new Vector2(20f, 5f), new Vector2(32f, 5f), new Vector2(20f, -5f),
                    new Vector2(32f, -5f), new Vector2(26f, 6f), new Vector2(26f, -6f)
                },
                new[] { gateList[0], gateList[1] }, null, new Vector2(17f, 0f));
            CreateSector(sectors, 2, "Sector2_斷裂橋面", new Vector2(52f, 0f), new Vector2(20f, 13f),
                new[] { new Vector2(56f, 5f), new Vector2(58f, -4f), new Vector2(60f, 3f), new Vector2(48f, -6f), new Vector2(47f, 5f) },
                new Gate[0], null, new Vector2(43f, 0f));
            CreateSector(sectors, 3, "Sector3_神經元核心", new Vector2(82f, 0f), new Vector2(24f, 17f),
                new Vector2[0], new[] { gateList[2] }, boss, new Vector2(70f, 0f));
        }

        internal static GameObject Group(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        internal static void BuildRoom(GameObject parent, string name, RoomSpec room, EditorKit.Sprites sprites)
        {
            GameObject group = Group(parent, name);
            float hw = room.Size.x * 0.5f;
            float hh = room.Size.y * 0.5f;
            Vector2 c = room.Center;

            GameObject floor = EditorKit.Child(group, "Floor", c, room.Size);
            EditorKit.AddSprite(floor, sprites.Square, FloorColor, -100);

            Wall(group, "WallTop", new Vector2(c.x, c.y + hh + 0.5f), new Vector2(room.Size.x + 2f, 1f), sprites);
            Wall(group, "WallBottom", new Vector2(c.x, c.y - hh - 0.5f), new Vector2(room.Size.x + 2f, 1f), sprites);
            SideWall(group, "WallLeft", c.x - hw - 0.5f, c.y, hh, room.LeftDoor, sprites);
            SideWall(group, "WallRight", c.x + hw + 0.5f, c.y, hh, room.RightDoor, sprites);
        }

        internal static void SideWall(GameObject parent, string name, float x, float centerY, float hh, bool door, EditorKit.Sprites sprites)
        {
            if (!door)
            {
                Wall(parent, name, new Vector2(x, centerY), new Vector2(1f, hh * 2f + 2f), sprites);
                return;
            }

            // 門口上下兩段，各從門邊延伸到角落
            float length = hh + 1f - DoorHalf;
            float offset = DoorHalf + length * 0.5f;
            Wall(parent, name + "Upper", new Vector2(x, centerY + offset), new Vector2(1f, length), sprites);
            Wall(parent, name + "Lower", new Vector2(x, centerY - offset), new Vector2(1f, length), sprites);
        }

        internal static void Wall(GameObject parent, string name, Vector2 position, Vector2 size, EditorKit.Sprites sprites)
        {
            GameObject wall = EditorKit.Child(parent, name, position, size);
            wall.layer = GameLayers.Environment;
            EditorKit.AddSprite(wall, sprites.Square, TestSceneBuilder.Neon, -50);
            wall.AddComponent<BoxCollider2D>();
        }

        internal static Gate CreateGate(GameObject parent, string name, Vector2 position, EditorKit.Sprites sprites)
        {
            GameObject go = EditorKit.Child(parent, name, position, new Vector2(1f, DoorHalf * 2f));
            go.layer = GameLayers.Environment;
            EditorKit.AddSprite(go, sprites.Square, new Color(0.2f, 1f, 0.7f, 0.2f), -40);
            go.AddComponent<BoxCollider2D>();
            return go.AddComponent<Gate>();
        }

        internal static void CreateSector(GameObject parent, int index, string name, Vector2 center, Vector2 size,
            Vector2[] spawns, Gate[] gates, BossController boss, Vector2 entry)
        {
            GameObject go = EditorKit.Child(parent, name, center, Vector2.one);
            go.layer = GameLayers.Trigger;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = size;
            var sector = go.AddComponent<Sector>();

            var points = new Object[spawns.Length];
            for (int i = 0; i < spawns.Length; i++)
            {
                GameObject point = EditorKit.Child(go, "Spawn" + (i + 1), spawns[i] - center, Vector2.one);
                point.layer = 0;
                points[i] = point.transform;
            }

            GameObject entryPoint = EditorKit.Child(go, "Entry", entry - center, Vector2.one);
            entryPoint.layer = 0;

            var gateObjects = new Object[gates.Length];
            for (int i = 0; i < gates.Length; i++)
            {
                gateObjects[i] = gates[i];
            }

            EditorKit.SetInt(sector, "sectorIndex", index);
            EditorKit.SetRefs(sector, "spawnPoints", points);
            EditorKit.SetRefs(sector, "lockGates", gateObjects);
            EditorKit.SetRef(sector, "entryPoint", entryPoint.transform);
            if (boss != null)
            {
                EditorKit.SetRef(sector, "boss", boss);
            }
        }
    }
}
