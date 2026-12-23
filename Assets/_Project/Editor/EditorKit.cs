using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CyberInvasion.EditorTools
{
    /// <summary>專案路徑。</summary>
    internal static class Paths
    {
        public const string Root = "Assets/_Project";
        public const string Scenes = Root + "/Scenes";
        public const string Prefabs = Root + "/Prefabs";
        public const string Data = Root + "/Data";
        public const string Art = Root + "/Art";
        public const string Placeholder = Art + "/Placeholder";
        public const string Audio = Root + "/Audio";
        public const string Fonts = Root + "/Fonts";
        public const string Settings = Root + "/Settings";
        public const string Resources = Root + "/Resources";

        public const string SandboxScene = "Sandbox";

        /// <summary>Build Settings 的順序；Sandbox 是 M1 測試場景，放最後。</summary>
        public static readonly string[] SceneNames = { "MainMenu", "LevelSelect", "Level1", "Level2", "Level3", "Level4", "Level5", SandboxScene };

        public static bool IsGameplayScene(string name)
        {
            return (name.StartsWith("Level") && name != "LevelSelect") || name == SandboxScene;
        }

        public static string Scene(string name)
        {
            return Scenes + "/" + name + ".unity";
        }
    }

    /// <summary>編輯器工具共用的小方法。</summary>
    internal static class EditorKit
    {
        public sealed class Sprites
        {
            public Sprite Square;
            public Sprite Circle;
            public Sprite Ring;
        }

        /// <summary>背景執行（自動測試）時設為 true：對話框改寫到 Console，兩個按鈕的詢問一律選「取消」。</summary>
        public const string QuietKey = "CyberInvasion.Quiet";

        public static bool Quiet
        {
            get { return SessionState.GetBool(QuietKey, false); }
        }

        public static bool Dialog(string title, string message, string ok, string cancel = null)
        {
            if (Quiet)
            {
                Debug.Log("[Dialog] " + title + "\n" + message);
                return cancel == null;
            }

            return cancel == null
                ? EditorUtility.DisplayDialog(title, message, ok)
                : EditorUtility.DisplayDialog(title, message, ok, cancel);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        public static Sprites PlaceholderSprites()
        {
            EnsureFolder(Paths.Placeholder);
            return new Sprites
            {
                Square = CreateSprite(Paths.Placeholder + "/square.png", 32, SquareAlpha),
                Circle = CreateSprite(Paths.Placeholder + "/circle.png", 64, CircleAlpha),
                Ring = CreateSprite(Paths.Placeholder + "/ring.png", 64, RingAlpha)
            };
        }

        /// <summary>找 Assets/_Project/Fonts 裡的 TMP 字型（Noto Sans TC，規格補充 H）。沒有就回傳 null。</summary>
        public static TMP_FontAsset FindChineseFont()
        {
            if (!AssetDatabase.IsValidFolder(Paths.Fonts))
            {
                return null;
            }

            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { Paths.Fonts });
            foreach (string guid in guids)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (font != null)
                {
                    return font;
                }
            }

            return null;
        }

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>把場景外的暫存物件存成 prefab，然後刪掉暫存物件。</summary>
        public static GameObject SavePrefab(GameObject temp, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            bool success;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path, out success);
            Object.DestroyImmediate(temp);
            if (!success || prefab == null)
            {
                throw new InvalidOperationException("無法儲存 Prefab：" + path);
            }

            return prefab;
        }

        public static GameObject NewObject(string name, int layer, Vector2 position)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.position = new Vector3(position.x, position.y, 0f);
            return go;
        }

        public static GameObject Child(GameObject parent, string name, Vector2 localPosition, Vector2 scale)
        {
            var go = new GameObject(name);
            go.layer = parent.layer;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            return go;
        }

        public static SpriteRenderer AddSprite(GameObject go, Sprite sprite, Color color, int order)
        {
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        public static Rigidbody2D AddBody(GameObject go, RigidbodyType2D type)
        {
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = type;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            return body;
        }

        /// <summary>設定元件的序列化欄位（含 private [SerializeField]）。</summary>
        public static void SetRef(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Find(serialized, field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRefs(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Find(serialized, field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetInt(Object target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            Find(serialized, field).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            Find(serialized, field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject serialized, string field)
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new InvalidOperationException(serialized.targetObject.GetType().Name + " 找不到欄位 " + field);
            }

            return property;
        }

        // ---------------- 佔位圖 ----------------

        private static float SquareAlpha(int x, int y, int size)
        {
            return 1f;
        }

        private static float CircleAlpha(int x, int y, int size)
        {
            float radius = size * 0.5f;
            float dx = x + 0.5f - radius;
            float dy = y + 0.5f - radius;
            return Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
        }

        private static float RingAlpha(int x, int y, int size)
        {
            float radius = size * 0.5f;
            float dx = x + 0.5f - radius;
            float dy = y + 0.5f - radius;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            float outer = Mathf.Clamp01(radius - distance);
            float inner = Mathf.Clamp01(distance - (radius - 5f));
            float cross = (Mathf.Abs(dx) < 1.5f || Mathf.Abs(dy) < 1.5f) && distance < radius * 0.35f ? 1f : 0f;
            return Mathf.Max(Mathf.Min(outer, inner), cross);
        }

        /// <summary>產生白色佔位圖並設成 Sprite（1 張 = 1 單位寬）。已存在就直接讀取。</summary>
        private static Sprite CreateSprite(string path, int size, Func<int, int, int, float> alpha)
        {
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y, size)) * 255f);
                        pixels[y * size + x] = new Color32(255, 255, 255, a);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null &&
                (importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(importer.spritePixelsPerUnit, size)))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("無法建立 Sprite：" + path);
            }

            return sprite;
        }
    }
}
