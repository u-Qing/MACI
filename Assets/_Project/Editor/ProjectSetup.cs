using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 選單 CyberInvasion/1：一次完成 T01–T02 的編輯器設定。可以重複執行，已完成的項目會略過。
    /// 1. 資料夾結構　2. Asset Serialization = Force Text、1920×1080、Active Input Handling = Both
    /// 3. 圖層 6–12 與碰撞矩陣（規格補充 A）　4. Sorting Layers
    /// 5. 場景 MainMenu、LevelSelect、Level1、Level2（攝影機、Global Light 2D；關卡加 Bloom、Vignette）
    /// 6. Build Settings　7. Resources/_Systems.prefab
    /// </summary>
    public static class ProjectSetup
    {
        private const string VolumeProfilePath = Paths.Settings + "/CyberVolumeProfile.asset";
        private const string SystemsPrefabPath = Paths.Resources + "/_Systems.prefab";
        private const int BothInputHandlers = 2;

        private static readonly string[] SortingLayerNames =
            { "Background", "Ground", "Pickups", "Characters", "Projectiles", "VFX", "Foreground" };

        private static readonly string[] Folders =
        {
            Paths.Scenes, Paths.Prefabs, Paths.Data, Paths.Placeholder, Paths.Audio, Paths.Fonts,
            Paths.Settings, Paths.Resources,
            Paths.Root + "/Scripts/Core", Paths.Root + "/Scripts/Player", Paths.Root + "/Scripts/Combat",
            Paths.Root + "/Scripts/Enemies", Paths.Root + "/Scripts/Boss", Paths.Root + "/Scripts/Level",
            Paths.Root + "/Scripts/Systems", Paths.Root + "/Scripts/UI", Paths.Root + "/Scripts/Data"
        };

        [MenuItem("CyberInvasion/1. 專案設定（T01–T02）", priority = 1)]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var report = new StringBuilder();
            try
            {
                foreach (string folder in Folders)
                {
                    EditorKit.EnsureFolder(folder);
                }

                report.AppendLine("✔ 資料夾結構");

                bool needRestart = ConfigurePlayerSettings(report);
                EnsureLayers(report);
                ApplyCollisionMatrix(report);
                EnsureSortingLayers(report);
                VolumeProfile profile = EnsureVolumeProfile(report);
                EnsureScenes(profile, report);
                UpdateBuildSettings(report);
                EnsureSystemsPrefab(report);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                if (File.Exists(Paths.Scene("Level1")))
                {
                    EditorSceneManager.OpenScene(Paths.Scene("Level1"), OpenSceneMode.Single);
                }

                Debug.Log("[CyberInvasion] 專案設定完成\n" + report);
                string message = report.ToString();
                if (needRestart)
                {
                    message += "\n⚠ Active Input Handling 已改為 Both，請關閉並重新開啟 Unity 後再按 Play。";
                }

                message += "\n下一步：選單 CyberInvasion/2 建立 Level1 測試場景。";
                EditorKit.Dialog("CyberInvasion 專案設定", message, "確定");
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorKit.Dialog("CyberInvasion 專案設定失敗", exception.Message + "\n\n已完成：\n" + report, "確定");
            }
        }

        [MenuItem("CyberInvasion/開啟存檔與 error.log 資料夾", priority = 20)]
        public static void OpenPersistentDataFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        // ---------------- Player Settings ----------------

        /// <summary>回傳是否需要重新啟動 Unity（改了輸入設定）。</summary>
        private static bool ConfigurePlayerSettings(StringBuilder report)
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            PlayerSettings.companyName = "Group14";
            PlayerSettings.productName = "Cyber Invasion";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            report.AppendLine("✔ Force Text、預設解析度 1920×1080、視窗可縮放");

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                report.AppendLine("⚠ 讀不到 ProjectSettings.asset，請手動把 Active Input Handling 設為 Both");
                return false;
            }

            var serialized = new SerializedObject(assets[0]);
            SerializedProperty inputHandler = serialized.FindProperty("activeInputHandler");
            if (inputHandler == null)
            {
                report.AppendLine("⚠ 找不到 activeInputHandler，請手動到 Player > Other Settings 設為 Both");
                return false;
            }

            if (inputHandler.intValue == BothInputHandlers)
            {
                report.AppendLine("✔ Active Input Handling = Both");
                return false;
            }

            inputHandler.intValue = BothInputHandlers;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("✔ Active Input Handling 改為 Both（需要重新啟動 Unity）");
            return true;
        }

        // ---------------- 圖層與碰撞 ----------------

        private static SerializedObject TagManager()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                throw new System.InvalidOperationException("找不到 ProjectSettings/TagManager.asset");
            }

            return new SerializedObject(assets[0]);
        }

        /// <summary>只更新圖層與碰撞規則（新增圖層之後），不動其他設定。</summary>
        internal static void EnsurePhysics(StringBuilder report)
        {
            EnsureLayers(report);
            ApplyCollisionMatrix(report);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureLayers(StringBuilder report)
        {
            SerializedObject tagManager = TagManager();
            SerializedProperty layers = tagManager.FindProperty("layers");
            var wanted = new Dictionary<int, string>();
            for (int i = 0; i < GameLayers.All.Length; i++)
            {
                wanted[GameLayers.All[i]] = GameLayers.Names[i];
            }

            // 同名圖層放在別的編號時先清掉，避免 NameToLayer 找錯
            for (int index = 6; index < layers.arraySize; index++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(index);
                if (!wanted.ContainsKey(index) && wanted.ContainsValue(slot.stringValue))
                {
                    report.AppendLine("⚠ 圖層 " + index + "「" + slot.stringValue + "」與規格編號衝突，已清除");
                    slot.stringValue = string.Empty;
                }
            }

            foreach (KeyValuePair<int, string> pair in wanted)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(pair.Key);
                if (slot.stringValue == pair.Value)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(slot.stringValue))
                {
                    report.AppendLine("⚠ 圖層 " + pair.Key + " 原本是「" + slot.stringValue + "」，已改成「" + pair.Value + "」");
                }

                slot.stringValue = pair.Value;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("✔ 圖層 Player(6)、Enemy(7)、PlayerBullet(8)、EnemyBullet(9)、Environment(10)、Pickup(11)、Trigger(12)、Pit(13)");
        }

        private static void ApplyCollisionMatrix(StringBuilder report)
        {
            foreach (int a in GameLayers.All)
            {
                foreach (int b in GameLayers.All)
                {
                    if (b >= a)
                    {
                        Physics2D.IgnoreLayerCollision(a, b, !GameLayers.ShouldCollide(a, b));
                    }
                }
            }

            Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset");
            if (settings != null && settings.Length > 0)
            {
                EditorUtility.SetDirty(settings[0]);
            }

            int wrong = 0;
            foreach (int a in GameLayers.All)
            {
                foreach (int b in GameLayers.All)
                {
                    if (Physics2D.GetIgnoreLayerCollision(a, b) == GameLayers.ShouldCollide(a, b))
                    {
                        wrong++;
                    }
                }
            }

            report.AppendLine(wrong == 0
                ? "✔ Layer Collision Matrix（Project Settings > Physics 2D 可檢查）"
                : "⚠ 碰撞矩陣有 " + wrong + " 格不符，請到 Project Settings > Physics 2D 手動檢查");
        }

        private static void EnsureSortingLayers(StringBuilder report)
        {
            SerializedObject tagManager = TagManager();
            SerializedProperty list = tagManager.FindProperty("m_SortingLayers");
            if (list == null)
            {
                report.AppendLine("⚠ 找不到 Sorting Layers 設定，請手動建立");
                return;
            }

            int added = 0;
            foreach (string name in SortingLayerNames)
            {
                bool exists = false;
                for (int i = 0; i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name)
                    {
                        exists = true;
                        break;
                    }
                }

                if (exists)
                {
                    continue;
                }

                list.InsertArrayElementAtIndex(list.arraySize);
                SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
                entry.FindPropertyRelative("name").stringValue = name;
                entry.FindPropertyRelative("uniqueID").intValue = StableId(name);
                added++;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("✔ Sorting Layers（新增 " + added + " 個）");
        }

        private static int StableId(string text)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in text)
                {
                    hash ^= c;
                    hash *= 16777619;
                }

                int id = (int)(hash & 0x7FFFFFFF);
                return id == 0 ? 1 : id;
            }
        }

        // ---------------- 後處理 ----------------

        private static VolumeProfile EnsureVolumeProfile(StringBuilder report)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile != null)
            {
                report.AppendLine("✔ 後處理設定檔已存在");
                return profile;
            }

            EditorKit.EnsureFolder(Paths.Settings);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(1.2f);
            bloom.threshold.Override(0.85f);
            bloom.scatter.Override(0.7f);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.4f);

            foreach (VolumeComponent component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            report.AppendLine("✔ 後處理設定檔 Bloom＋Vignette（Settings/CyberVolumeProfile）");
            return profile;
        }

        // ---------------- 場景 ----------------

        private static void EnsureScenes(VolumeProfile profile, StringBuilder report)
        {
            foreach (string name in Paths.SceneNames)
            {
                string path = Paths.Scene(name);
                if (File.Exists(path))
                {
                    report.AppendLine("✔ 場景 " + name + " 已存在（未變更）");
                    continue;
                }

                CreateScene(name, profile);
                report.AppendLine("✔ 建立場景 " + name);
            }
        }

        private static Scene CreateScene(string name, VolumeProfile profile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateGlobalLight();
            if (Paths.IsGameplayScene(name))
            {
                CreateGlobalVolume(profile);
            }

            EditorSceneManager.SaveScene(scene, Paths.Scene(name));
            return scene;
        }

        /// <summary>開啟場景；不存在就建立（攝影機、Global Light 2D、關卡加後處理）並加入 Build Settings。</summary>
        internal static Scene OpenOrCreateScene(string name, StringBuilder report)
        {
            string path = Paths.Scene(name);
            if (File.Exists(path))
            {
                return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }

            EditorKit.EnsureFolder(Paths.Scenes);
            Scene scene = CreateScene(name, EnsureVolumeProfile(new StringBuilder()));
            UpdateBuildSettings(new StringBuilder());
            report.AppendLine("✔ 建立場景 " + name);
            return scene;
        }

        public static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.06f, 1f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            go.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();

            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
            }

            return cam;
        }

        /// <summary>
        /// URP 2D 的 Sprite 沒有光源會是黑的，所以每個場景放一盞 Global Light 2D。
        /// Light2D 在不同 URP 版本放在不同組件，所以用反射尋找，找不到就略過。
        /// </summary>
        public static GameObject CreateGlobalLight()
        {
            System.Type lightType = FindType("UnityEngine.Rendering.Universal.Light2D");
            if (lightType == null)
            {
                Debug.LogWarning("找不到 Light2D（專案不是 URP 2D？），略過 Global Light 2D。");
                return null;
            }

            var go = new GameObject("Global Light 2D");
            Component light = ObjectFactory.AddComponent(go, lightType);
            var serialized = new SerializedObject(light);
            SerializedProperty type = serialized.FindProperty("m_LightType");
            if (type != null)
            {
                type.intValue = 4; // Light2D.LightType.Global
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return go;
        }

        private static System.Type FindType(string fullName)
        {
            foreach (System.Reflection.Assembly assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                System.Type type = assembly.GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static void CreateGlobalVolume(VolumeProfile profile)
        {
            var go = new GameObject("Global Volume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void UpdateBuildSettings(StringBuilder report)
        {
            var ours = new List<string>();
            foreach (string name in Paths.SceneNames)
            {
                ours.Add(Paths.Scene(name));
            }

            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in ours)
            {
                if (File.Exists(path))
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            // 範本的 SampleScene 等其他場景保留但不打包
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (!ours.Contains(existing.path))
                {
                    scenes.Add(new EditorBuildSettingsScene(existing.path, false));
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            report.AppendLine("✔ Build Settings：MainMenu、LevelSelect、Level1、Level2、Sandbox（測試用）");
        }

        // ---------------- _Systems ----------------

        internal static void EnsureSystemsPrefab(StringBuilder report)
        {
            if (!File.Exists(SystemsPrefabPath))
            {
                var temp = new GameObject("_Systems");
                temp.AddComponent<InputHandler>();
                temp.AddComponent<GameStateManager>();
                temp.AddComponent<DebugTools>();
                temp.AddComponent<SaveSystem>();
                temp.AddComponent<ResourceSystem>();
                temp.AddComponent<SkillSystem>();
                temp.AddComponent<RankSystem>();
                temp.AddComponent<SceneLoader>();
                EditorKit.SavePrefab(temp, SystemsPrefabPath);
                report.AppendLine("✔ 建立 Resources/_Systems.prefab（輸入、狀態、除錯、存檔、資源、技能、評級、場景載入）");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(SystemsPrefabPath);
            try
            {
                bool changed = AddIfMissing<InputHandler>(root);
                changed |= AddIfMissing<GameStateManager>(root);
                changed |= AddIfMissing<DebugTools>(root);
                changed |= AddIfMissing<SaveSystem>(root);
                changed |= AddIfMissing<ResourceSystem>(root);
                changed |= AddIfMissing<SkillSystem>(root);
                changed |= AddIfMissing<RankSystem>(root);
                changed |= AddIfMissing<SceneLoader>(root);
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, SystemsPrefabPath);
                }

                report.AppendLine(changed ? "✔ _Systems.prefab 補上缺少的元件" : "✔ _Systems.prefab 已完整");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool AddIfMissing<T>(GameObject go) where T : Component
        {
            if (go.GetComponent<T>() != null)
            {
                return false;
            }

            go.AddComponent<T>();
            return true;
        }
    }
}
