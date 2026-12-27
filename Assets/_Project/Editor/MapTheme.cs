using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 主題地圖的外觀與破洞（擴充版）：整張場地切成 20×20 單位的圖片、各種掩體、會掉落的破洞、關卡外的城市背景。
    /// 資料在 Data/Maps/levelN_theme.json，圖片在 Art/Game/Maps/levelN/theme 與 Resources/CityN；產圖程式見 art_source/maps。
    /// 房間、閘門與生成點仍以 levelN.txt 為準，由 MapBuilder 建立。
    /// </summary>
    internal static class MapTheme
    {
        private const float FloorPixels = 100f;
        private const float CoverPixels = 256f;
        private const int FloorOrder = -100;

        internal static MapThemeData Load(int level)
        {
            string path = Paths.Data + "/Maps/level" + level + "_theme.json";
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("找不到主題地圖資料：" + path);
            }

            return MapThemeData.Parse(File.ReadAllText(path));
        }

        internal static Sprite CoverSprite(int level, string type)
        {
            return ImportSprite(Folder(level) + "/cover_" + type + ".png", CoverPixels, false);
        }

        internal static void Build(GameObject root, int level, MapThemeData theme, Vector2 size)
        {
            GameObject floor = Level1Builder.Group(root, "Floor");
            foreach (MapThemeData.Chunk chunk in theme.chunks)
            {
                GameObject go = EditorKit.Child(floor, chunk.file, new Vector2(chunk.x, chunk.y), Vector2.one);
                EditorKit.AddSprite(go, ImportSprite(Folder(level) + "/" + chunk.file + ".png", FloorPixels, true), Color.white, FloorOrder);
            }

            if (theme.pits.Length > 0)
            {
                BuildPits(root, theme);
            }

            var edges = new List<NorthView.Edge>();
            foreach (MapThemeData.North north in theme.north)
            {
                edges.Add(new NorthView.Edge { left = north.left, right = north.right, top = north.top, bottom = north.bottom });
            }

            root.AddComponent<NorthView>().Configure(edges.ToArray());

            string city = "City" + level;
            ImportCity(city);
            GameObject background = Level1Builder.Group(root, "City");
            background.AddComponent<ParallaxCity>().Configure(city, new Rect(0f, -size.y, size.x, size.y));
            Level1Builder.Group(root, "Lights").AddComponent<MapLights>().Configure(level);
        }

        private static void BuildPits(GameObject root, MapThemeData theme)
        {
            GameObject group = Level1Builder.Group(root, "Pits");
            group.AddComponent<PitZone>();
            for (int i = 0; i < theme.pits.Length; i++)
            {
                GameObject pit = EditorKit.Child(group, "Pit" + (i + 1), Vector2.zero, Vector2.one);
                pit.layer = GameLayers.Pit;
                var shape = pit.AddComponent<PolygonCollider2D>();
                shape.isTrigger = true;
                shape.pathCount = 1;
                shape.SetPath(0, theme.pits[i].Path());
            }
        }

        private static string Folder(int level)
        {
            return Paths.Art + "/Game/Maps/level" + level + "/theme";
        }

        // ---------------- 圖片匯入 ----------------

        private static TextureImporter Importer(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new FileNotFoundException("找不到圖片：" + path);
            }

            return importer;
        }

        /// <summary>場地很大，用壓縮格式；掩體近看才細緻，不壓縮。</summary>
        private static Sprite ImportSprite(string path, float pixelsPerUnit, bool compress)
        {
            TextureImporter importer = Importer(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.textureType != TextureImporterType.Sprite || settings.spriteMode != (int)SpriteImportMode.Single ||
                !Mathf.Approximately(settings.spritePixelsPerUnit, pixelsPerUnit) || importer.crunchedCompression != compress)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.ReadTextureSettings(settings);
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spritePixelsPerUnit = pixelsPerUnit;
                settings.spriteMeshType = SpriteMeshType.FullRect; // 切塊之間不能有縫
                settings.alphaIsTransparency = true;
                settings.mipmapEnabled = !compress;
                settings.filterMode = compress ? FilterMode.Bilinear : FilterMode.Trilinear;
                settings.wrapMode = TextureWrapMode.Clamp;
                importer.SetTextureSettings(settings);
                Compress(importer, compress);
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void ImportCity(string city)
        {
            string folder = Paths.Resources + "/" + city + "/Layers";
            foreach (string file in Directory.GetFiles(folder, "*.png"))
            {
                TextureImporter importer = Importer(file.Replace('\\', '/'));
                if (importer.crunchedCompression && !importer.mipmapEnabled)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.Default;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                Compress(importer, true);
                importer.SaveAndReimport();
            }
        }

        private static void Compress(TextureImporter importer, bool compress)
        {
            importer.maxTextureSize = 4096;
            importer.textureCompression = compress ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = compress;
            importer.compressionQuality = 90;
        }

        // ---------------- 選單 ----------------

        /// <summary>只依地圖檔重建五個關卡場景，不動怪物、角色、介面與數值。</summary>
        [MenuItem("CyberInvasion/工具/只重建五關地圖", priority = 62)]
        private static void Rebuild()
        {
            if (EditorApplication.isPlaying ||
                !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var report = new StringBuilder();
            ProjectSetup.EnsurePhysics(report);
            for (int level = 1; level <= 5; level++)
            {
                P2Builder.BuildLevelScene(level, report);
            }

            ObstacleTool.Place(report);
            AssetDatabase.SaveAssets();
            Debug.Log("[Map] 五關地圖重建完成\n" + report);
        }
    }
}
