using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 選單 CyberInvasion/2：在 Sandbox 場景放好 M1（T04–T09）的測試環境（Level1 留給正式關卡，見選單 3）。
    /// 建立（已存在就略過，不會覆蓋你改過的東西）：
    /// - Data/PlayerStats.asset、Prefabs/Player、PlayerBullet、EnemyBullet_Test、UI_Gameplay（HUD＋暫停選單）
    /// - 場景：場地與牆（Environment）、玩家、攝影機跟隨、準星、測試靶、接觸傷害假人、測試砲台、EventSystem
    /// 想重建某個東西：刪掉它（或它的 prefab）再執行一次。
    /// </summary>
    public static class TestSceneBuilder
    {
        internal const string PlayerStatsPath = Paths.Data + "/PlayerStats.asset";
        private const string PlayerPrefabPath = Paths.Prefabs + "/Player.prefab";
        private const string UIPrefabPath = Paths.Prefabs + "/UI_Gameplay.prefab";

        internal static readonly Color Neon = new Color(0.55f, 0.25f, 1f, 1f);
        internal static readonly Color Cyan = new Color(0.2f, 0.95f, 1f, 1f);

        [MenuItem("CyberInvasion/2. 建立 M1 測試場景 Sandbox（T04–T09）", priority = 2)]
        public static void Build()
        {
            if (!CheckPrerequisites())
            {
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

                PlayerStats stats = EditorKit.LoadOrCreate<PlayerStats>(PlayerStatsPath);
                Projectile playerBullet = EnsureBulletPrefab("PlayerBullet", GameLayers.PlayerBullet, Cyan, sprites.Circle, report);
                Projectile enemyBullet = EnsureBulletPrefab("EnemyBullet_Test", GameLayers.EnemyBullet,
                    new Color(1f, 0.3f, 0.75f, 1f), sprites.Circle, report);
                GameObject playerPrefab = EnsurePlayerPrefab(stats, playerBullet, sprites, report);
                GameObject uiPrefab = EnsureUIPrefab(sprites, font, report);

                AssetDatabase.SaveAssets(); // 開場景前先寫入磁碟
                Scene scene = ProjectSetup.OpenOrCreateScene(Paths.SandboxScene, report);

                // 開場景後舊的參照可能已被卸載，重新讀取（Ensure* 對已存在的資產只做載入）
                sprites = EditorKit.PlaceholderSprites();
                font = EditorKit.FindChineseFont();
                stats = EditorKit.LoadOrCreate<PlayerStats>(PlayerStatsPath);
                playerBullet = EnsureBulletPrefab("PlayerBullet", GameLayers.PlayerBullet, Cyan, sprites.Circle, report);
                enemyBullet = EnsureBulletPrefab("EnemyBullet_Test", GameLayers.EnemyBullet,
                    new Color(1f, 0.3f, 0.75f, 1f), sprites.Circle, report);
                playerPrefab = EnsurePlayerPrefab(stats, playerBullet, sprites, report);
                uiPrefab = EnsureUIPrefab(sprites, font, report);

                GameObject player = FindRoot(scene, "Player");
                if (player == null)
                {
                    player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                    player.transform.position = Vector3.zero;
                    report.AppendLine("✔ 玩家");
                }

                EnsureCamera(scene, player.transform, report);
                EnsureArena(scene, sprites, report);
                EnsureTrainingTarget(scene, sprites, report);
                EnsureContactDummy(scene, sprites, report);
                EnsureTurret(scene, sprites, enemyBullet, report);
                EnsureCrosshair(scene, sprites, report);

                if (FindRoot(scene, "UI_Gameplay") == null)
                {
                    PrefabUtility.InstantiatePrefab(uiPrefab, scene);
                    report.AppendLine("✔ HUD 與暫停選單");
                }

                EnsureEventSystem(scene, report);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Selection.activeGameObject = player;

                if (report.Length == 0)
                {
                    report.AppendLine("所有物件都已存在，沒有變更。");
                }

                if (font == null)
                {
                    report.AppendLine("\n⚠ Fonts 資料夾沒有 TMP 中文字型：中文會顯示成方框。依 README「中文字型」一節建立後，加到 TMP Settings 的 Fallback 即可，不用重建。");
                }

                Debug.Log("[CyberInvasion] Sandbox 測試場景\n" + report);
                EditorUtility.DisplayDialog("Sandbox 測試場景",
                    report + "\n按 Play 開始測試。操作：WASD 移動、滑鼠瞄準、左鍵射擊、Space 閃避、ESC 暫停、F2／F9／F10 除錯鍵。", "確定");
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("建立測試場景失敗", exception.Message, "確定");
            }
        }

        internal static bool CheckPrerequisites()
        {
            for (int i = 0; i < GameLayers.All.Length; i++)
            {
                if (LayerMask.LayerToName(GameLayers.All[i]) != GameLayers.Names[i])
                {
                    EditorUtility.DisplayDialog("請先做專案設定",
                        "圖層 " + GameLayers.All[i] + " 不是 " + GameLayers.Names[i] + "。請先執行選單 CyberInvasion/1 專案設定。", "確定");
                    return false;
                }
            }

            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("缺少 TextMeshPro 資源",
                    "請先執行 Window > TextMeshPro > Import TMP Essential Resources，再執行這個選單。", "確定");
                return false;
            }

            return true;
        }

        internal static void EnsureEventSystem(Scene scene, StringBuilder report)
        {
            if (FindRoot(scene, "EventSystem") != null)
            {
                return;
            }

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
            AddToScene(eventSystem, scene);
            report.AppendLine("✔ EventSystem");
        }

        internal static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }

        internal static void AddToScene(GameObject go, Scene scene)
        {
            if (go.scene != scene)
            {
                SceneManager.MoveGameObjectToScene(go, scene);
            }
        }

        // ---------------- Prefab ----------------

        internal static Projectile EnsureBulletPrefab(string name, int layer, Color color, Sprite sprite, StringBuilder report)
        {
            string path = Paths.Prefabs + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<Projectile>() != null)
            {
                return existing.GetComponent<Projectile>();
            }

            var go = new GameObject(name);
            go.layer = layer;
            go.transform.localScale = Vector3.one * 0.28f;
            EditorKit.AddSprite(go, sprite, color, 50);
            go.AddComponent<Projectile>();
            GameObject prefab = EditorKit.SavePrefab(go, path);
            report.AppendLine("✔ Prefab " + name);
            return prefab.GetComponent<Projectile>();
        }

        internal static GameObject EnsurePlayerPrefab(PlayerStats stats, Projectile bullet, EditorKit.Sprites sprites, StringBuilder report)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (existing != null)
            {
                return existing;
            }

            var root = new GameObject("Player");
            root.layer = GameLayers.Player;
            root.tag = "Player";
            EditorKit.AddBody(root, RigidbodyType2D.Dynamic);
            var collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.4f;

            GameObject body = EditorKit.Child(root, "Body", Vector2.zero, Vector2.one * 0.8f);
            SpriteRenderer bodyRenderer = EditorKit.AddSprite(body, sprites.Square, Cyan, 10);

            GameObject pivot = EditorKit.Child(root, "AimPivot", Vector2.zero, Vector2.one);
            GameObject gun = EditorKit.Child(pivot, "Gun", new Vector2(0.4f, 0f), new Vector2(0.5f, 0.14f));
            EditorKit.AddSprite(gun, sprites.Square, new Color(0.9f, 0.95f, 1f, 1f), 11);
            GameObject muzzle = EditorKit.Child(pivot, "Muzzle", new Vector2(0.7f, 0f), Vector2.one);

            var controller = root.AddComponent<PlayerController>();
            EditorKit.SetRef(controller, "stats", stats);
            EditorKit.SetRef(controller, "bulletPrefab", bullet);
            EditorKit.SetRef(controller, "muzzle", muzzle.transform);
            EditorKit.SetRef(controller, "aimPivot", pivot.transform);
            EditorKit.SetRef(controller, "bodyRenderer", bodyRenderer);

            GameObject prefab = EditorKit.SavePrefab(root, PlayerPrefabPath);
            report.AppendLine("✔ Prefab Player（PlayerStats 在 Data/PlayerStats.asset）");
            return prefab;
        }

        internal static GameObject EnsureUIPrefab(EditorKit.Sprites sprites, TMP_FontAsset font, StringBuilder report)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(UIPrefabPath);
            if (existing != null)
            {
                return existing;
            }

            var root = new GameObject("UI_Gameplay", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // 以高度為準（TC-UI-01：16:9、21:9）
            root.AddComponent<GraphicRaycaster>();

            // ---- HUD ----
            GameObject hudGo = UIObject(root, "HUD");
            Stretch(hudGo, 0f);
            var hud = hudGo.AddComponent<HUD>();

            Image hpBack = UIImage(hudGo, "HpBar", sprites.Square, new Color(0f, 0f, 0f, 0.6f));
            Place(hpBack.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(420f, 34f));
            Image hpFill = UIImage(hpBack.gameObject, "Fill", sprites.Square, Cyan);
            Stretch(hpFill.gameObject, 3f);
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpFill.fillAmount = 1f;
            TMP_Text hpText = UIText(hpBack.gameObject, "HpText", "100 / 100", 24f, font, TextAlignmentOptions.Center);
            Stretch(hpText.gameObject, 0f);

            TMP_Text coreText = UIText(hudGo, "CoreText", "核心 0", 30f, font, TextAlignmentOptions.Left);
            Place(coreText.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -86f), new Vector2(360f, 44f));

            GameObject skillBar = UIObject(hudGo, "SkillBar");
            Place(skillBar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(330f, 96f));
            string[] keys = { "Q", "E", "R" };
            var masks = new Object[3];
            var labels = new Object[3];
            for (int i = 0; i < keys.Length; i++)
            {
                Image slot = UIImage(skillBar, "Slot" + keys[i], sprites.Square, new Color(0.05f, 0.08f, 0.16f, 0.85f));
                Place(slot.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 117f, 0f), new Vector2(96f, 96f));
                Image mask = UIImage(slot.gameObject, "Cooldown", sprites.Square, new Color(0f, 0f, 0f, 0.65f));
                Stretch(mask.gameObject, 0f);
                mask.type = Image.Type.Filled;
                mask.fillMethod = Image.FillMethod.Radial360;
                mask.fillOrigin = (int)Image.Origin360.Top;
                mask.fillClockwise = false;
                mask.fillAmount = 0f;
                TMP_Text label = UIText(slot.gameObject, "Key", keys[i], 36f, font, TextAlignmentOptions.Center);
                Stretch(label.gameObject, 0f);
                masks[i] = mask;
                labels[i] = label;
            }

            EditorKit.SetRef(hud, "hpFill", hpFill);
            EditorKit.SetRef(hud, "hpText", hpText);
            EditorKit.SetRef(hud, "coreText", coreText);
            EditorKit.SetRefs(hud, "skillCooldownMasks", masks);
            EditorKit.SetRefs(hud, "skillLabels", labels);

            // ---- 暫停選單 ----
            GameObject pauseGo = UIObject(root, "PauseMenu");
            Stretch(pauseGo, 0f);
            var pause = pauseGo.AddComponent<PauseMenu>();
            Image panel = UIImage(pauseGo, "Panel", sprites.Square, new Color(0f, 0f, 0.02f, 0.75f));
            Stretch(panel.gameObject, 0f);
            TMP_Text title = UIText(panel.gameObject, "Title", "暫停", 80f, font, TextAlignmentOptions.Center);
            Place(title.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(600f, 110f));
            Button resume = UIButton(panel.gameObject, "Resume", "繼續", new Vector2(0f, 50f), sprites.Square, font);
            Button restart = UIButton(panel.gameObject, "Restart", "重新開始", new Vector2(0f, -50f), sprites.Square, font);
            Button back = UIButton(panel.gameObject, "LevelSelect", "返回關卡選擇", new Vector2(0f, -150f), sprites.Square, font);
            EditorKit.SetRef(pause, "panel", panel.gameObject);
            EditorKit.SetRef(pause, "resumeButton", resume);
            EditorKit.SetRef(pause, "restartButton", restart);
            EditorKit.SetRef(pause, "levelSelectButton", back);
            panel.gameObject.SetActive(false);

            GameObject prefab = EditorKit.SavePrefab(root, UIPrefabPath);
            report.AppendLine("✔ Prefab UI_Gameplay（HUD、暫停選單）");
            return prefab;
        }

        // ---------------- 場景物件 ----------------

        internal static void EnsureCamera(Scene scene, Transform target, StringBuilder report)
        {
            GameObject cameraGo = FindRoot(scene, "Main Camera");
            if (cameraGo == null)
            {
                Camera cam = ProjectSetup.CreateCamera();
                cameraGo = cam.gameObject;
                AddToScene(cameraGo, scene);
            }

            var follow = cameraGo.GetComponent<CameraFollow>();
            if (follow == null)
            {
                follow = cameraGo.AddComponent<CameraFollow>();
                report.AppendLine("✔ 攝影機跟隨");
            }

            EditorKit.SetRef(follow, "target", target);
            cameraGo.transform.position = new Vector3(target.position.x, target.position.y, -10f);

            if (FindRoot(scene, "Global Light 2D") == null)
            {
                GameObject light = ProjectSetup.CreateGlobalLight();
                if (light != null)
                {
                    AddToScene(light, scene);
                    report.AppendLine("✔ Global Light 2D");
                }
            }
        }

        private static void EnsureArena(Scene scene, EditorKit.Sprites sprites, StringBuilder report)
        {
            if (FindRoot(scene, "Arena") != null)
            {
                return;
            }

            GameObject arena = EditorKit.NewObject("Arena", GameLayers.Environment, Vector2.zero);
            GameObject floor = EditorKit.Child(arena, "Floor", Vector2.zero, new Vector2(40f, 24f));
            floor.layer = 0;
            EditorKit.AddSprite(floor, sprites.Square, new Color(0.05f, 0.06f, 0.11f, 1f), -100);

            Wall(arena, sprites, "WallTop", new Vector2(0f, 12.5f), new Vector2(41f, 1f));
            Wall(arena, sprites, "WallBottom", new Vector2(0f, -12.5f), new Vector2(41f, 1f));
            Wall(arena, sprites, "WallLeft", new Vector2(-20.5f, 0f), new Vector2(1f, 26f));
            Wall(arena, sprites, "WallRight", new Vector2(20.5f, 0f), new Vector2(1f, 26f));
            Wall(arena, sprites, "Pillar1", new Vector2(4f, -5f), new Vector2(1.5f, 1.5f));
            Wall(arena, sprites, "Pillar2", new Vector2(-4f, 5f), new Vector2(2.5f, 1f));

            AddToScene(arena, scene);
            report.AppendLine("✔ 場地 40×24 與牆（Environment）");
        }

        private static void Wall(GameObject parent, EditorKit.Sprites sprites, string name, Vector2 position, Vector2 size)
        {
            GameObject wall = EditorKit.Child(parent, name, position, size);
            wall.layer = GameLayers.Environment;
            EditorKit.AddSprite(wall, sprites.Square, Neon, -50);
            wall.AddComponent<BoxCollider2D>();
        }

        private static void EnsureTrainingTarget(Scene scene, EditorKit.Sprites sprites, StringBuilder report)
        {
            if (FindRoot(scene, "TrainingTarget") != null)
            {
                return;
            }

            GameObject target = EditorKit.NewObject("TrainingTarget", GameLayers.Enemy, new Vector2(10f, 4f));
            target.transform.localScale = Vector3.one * 1.4f;
            EditorKit.AddSprite(target, sprites.Square, new Color(1f, 0.6f, 0.15f, 1f), 5);
            target.AddComponent<BoxCollider2D>();
            target.AddComponent<TrainingTarget>();
            AddToScene(target, scene);
            report.AppendLine("✔ 測試靶 TrainingTarget（TC-AIM-02）");
        }

        private static void EnsureContactDummy(Scene scene, EditorKit.Sprites sprites, StringBuilder report)
        {
            if (FindRoot(scene, "ContactDummy") != null)
            {
                return;
            }

            GameObject dummy = EditorKit.NewObject("ContactDummy", GameLayers.Enemy, new Vector2(-8f, -5f));
            dummy.transform.localScale = Vector3.one * 1.2f;
            EditorKit.AddSprite(dummy, sprites.Circle, new Color(1f, 0.2f, 0.25f, 1f), 5);
            EditorKit.AddBody(dummy, RigidbodyType2D.Kinematic);
            var collider = dummy.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;
            dummy.AddComponent<Hitbox>(); // 預設傷害 8、只打 Player
            AddToScene(dummy, scene);
            report.AppendLine("✔ 接觸傷害假人 ContactDummy（8 傷害，TC-HIT-01）");
        }

        private static void EnsureTurret(Scene scene, EditorKit.Sprites sprites, Projectile bullet, StringBuilder report)
        {
            if (FindRoot(scene, "TestTurret") != null)
            {
                return;
            }

            GameObject turret = EditorKit.NewObject("TestTurret", GameLayers.Enemy, new Vector2(-16f, 8f));
            turret.transform.localScale = Vector3.one * 0.9f;
            EditorKit.AddSprite(turret, sprites.Square, new Color(1f, 0.3f, 0.75f, 1f), 5);
            turret.AddComponent<BoxCollider2D>();
            var component = turret.AddComponent<TestTurret>();
            EditorKit.SetRef(component, "bulletPrefab", bullet);
            AddToScene(turret, scene);
            report.AppendLine("✔ 測試砲台 TestTurret（射程 9，左上角，TC-DOD-01）");
        }

        internal static void EnsureCrosshair(Scene scene, EditorKit.Sprites sprites, StringBuilder report)
        {
            if (FindRoot(scene, "Crosshair") != null)
            {
                return;
            }

            GameObject crosshair = EditorKit.NewObject("Crosshair", 0, Vector2.zero);
            crosshair.transform.localScale = Vector3.one * 0.6f;
            EditorKit.AddSprite(crosshair, sprites.Ring, Cyan, 200);
            crosshair.AddComponent<Crosshair>();
            AddToScene(crosshair, scene);
            report.AppendLine("✔ 準星");
        }

        // ---------------- UI 小工具 ----------------

        internal static GameObject UIObject(GameObject parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.layer;
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        internal static Image UIImage(GameObject parent, string name, Sprite sprite, Color color)
        {
            GameObject go = UIObject(parent, name);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static TMP_Text UIText(GameObject parent, string name, string text, float size, TMP_FontAsset font,
            TextAlignmentOptions alignment)
        {
            GameObject go = UIObject(parent, name);
            var label = go.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                label.font = font;
            }

            label.text = text;
            label.fontSize = size;
            label.color = Color.white;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        internal static Button UIButton(GameObject parent, string name, string text, Vector2 position, Sprite sprite, TMP_FontAsset font)
        {
            Image image = UIImage(parent, name, sprite, new Color(0.08f, 0.45f, 0.65f, 0.95f));
            image.raycastTarget = true;
            Place(image.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(420f, 80f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            TMP_Text label = UIText(image.gameObject, "Text", text, 36f, font, TextAlignmentOptions.Center);
            Stretch(label.gameObject, 0f);
            return button;
        }

        internal static void Stretch(GameObject go, float padding)
        {
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        internal static void Place(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
