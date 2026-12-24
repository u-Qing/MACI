using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 依文字地圖建立關卡地圖：Data/Maps/levelN.txt，一個字 = 2×2 單位。
    /// 圖例：. 關卡外、# 牆、0–3 該區地板、a–d 該區生成點、e–h 該區守關者位置、_ 不屬於任何區的地板、X 掩體、G 閘門、P 玩家、B Boss；
    /// 岔路（RouteBuilder）：4 地板、i 生成點、R 岔路閘門、T 傳送點。
    /// 地板與牆畫在 Tilemap（可以用 Tile Palette 微調外觀）；碰撞用合併過的 BoxCollider2D，子彈與怪物才不會卡在磁磚接縫。
    /// 修改文字檔後重跑選單 7，地圖會依檔案重建。
    /// </summary>
    internal static class MapBuilder
    {
        private const float Cell = 2f;
        private const int OutsidePadding = 9; // 21:9 時畫面邊緣仍看得到背景
        private const string MapDir = Paths.Data + "/Maps";

        private static readonly Color[] CameraColors =
        {
            new Color(0.027f, 0.039f, 0.102f), new Color(0.012f, 0.047f, 0.055f), new Color(0.055f, 0.024f, 0.09f),
            new Color(0.016f, 0.031f, 0.102f), new Color(0.07f, 0.016f, 0.024f)
        };

        private sealed class Map
        {
            public string[] Rows;
            public int Width;

            public int Height
            {
                get { return Rows.Length; }
            }

            public char At(int x, int y)
            {
                return y >= 0 && y < Rows.Length && x >= 0 && x < Rows[y].Length ? Rows[y][x] : '.';
            }

            public Vector2 Find(char symbol)
            {
                for (int y = 0; y < Height; y++)
                {
                    int x = Rows[y].IndexOf(symbol);
                    if (x >= 0)
                    {
                        return Center(x, y);
                    }
                }

                throw new InvalidDataException("地圖缺少「" + symbol + "」");
            }
        }

        private sealed class Door
        {
            public Vector2 Position;
            public bool Vertical;
            public int SideA;
            public int SideB;
            public Gate Gate;

            public bool Connects(int sector)
            {
                return SideA == sector || SideB == sector;
            }
        }

        private static Vector2 Center(int x, int y)
        {
            return new Vector2(x * Cell + Cell * 0.5f, -(y * Cell + Cell * 0.5f));
        }

        /// <summary>這一格屬於第幾區；-1 = 不屬於任何區的地板，-2 = 不是地板。</summary>
        private static int RegionOf(char symbol)
        {
            if (symbol >= '0' && symbol <= '3')
            {
                return symbol - '0';
            }

            if (symbol >= 'a' && symbol <= 'd')
            {
                return symbol - 'a';
            }

            if (symbol >= 'e' && symbol <= 'h')
            {
                return symbol - 'e';
            }

            if (symbol == '4' || symbol == 'i' || symbol == 'T')
            {
                return RouteBuilder.Region;
            }

            return symbol == '_' ? -1 : -2;
        }

        private static Map Load(int level)
        {
            string path = MapDir + "/level" + level + ".txt";
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("找不到地圖檔：" + path);
            }

            var rows = new List<string>();
            foreach (string line in File.ReadAllLines(path))
            {
                string row = line.TrimEnd();
                if (row.Length > 0)
                {
                    rows.Add(row);
                }
            }

            var map = new Map { Rows = rows.ToArray() };
            foreach (string row in map.Rows)
            {
                map.Width = Mathf.Max(map.Width, row.Length);
            }

            return map;
        }

        /// <summary>在目前開啟的場景建立第 level 關的地圖，並把玩家、Boss、攝影機放到地圖標示的位置。</summary>
        internal static void Build(Scene scene, int level, LevelData data, GameObject player, GameObject bossObject)
        {
            Map map = Load(level);
            foreach (string old in new[] { "Level" + level + "_Layout", "Level" + level + "_Map" })
            {
                GameObject existing = TestSceneBuilder.FindRoot(scene, old);
                if (existing != null)
                {
                    Object.DestroyImmediate(existing);
                }
            }

            var root = new GameObject("Level" + level + "_Map");
            TestSceneBuilder.AddToScene(root, scene);

            player.transform.position = map.Find('P');
            bossObject.transform.position = map.Find('B');

            PaintTiles(root, map, level);
            BuildWalls(root, map);
            BuildCovers(root, map, level);
            List<Door> doors = BuildDoors(root, map);
            BuildSectors(root, map, data, doors, bossObject.GetComponent<BossController>(), player.transform.position);
            RouteBuilder.Build(root, map.Rows, data);

            GameObject cameraObject = TestSceneBuilder.FindRoot(scene, "Main Camera");
            if (cameraObject != null)
            {
                Vector3 p = player.transform.position;
                cameraObject.transform.position = new Vector3(p.x, p.y, -10f);
                cameraObject.GetComponent<Camera>().backgroundColor = CameraColors[level - 1];
            }
        }

        // ---------------- 磁磚 ----------------

        private static TileBase LoadTile(int level, string name)
        {
            string path = MapDir + "/Tiles/L" + level + "_" + name + ".asset";
            // 每單位 127.5 像素：磁磚略大於格子，避免縮放時出現細縫
            Sprite sprite = ArtInstaller.Import(Paths.Art + "/Game/Maps/level" + level + "/" + name + ".png", 127.5f);
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                EditorKit.EnsureFolder(MapDir + "/Tiles");
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }

            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Tilemap Layer(GameObject parent, string name, int order)
        {
            GameObject go = Level1Builder.Group(parent, name);
            var tilemap = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            return tilemap;
        }

        private static void PaintTiles(GameObject root, Map map, int level)
        {
            GameObject gridObject = Level1Builder.Group(root, "Tiles");
            gridObject.AddComponent<Grid>().cellSize = new Vector3(Cell, Cell, 1f);
            Tilemap outside = Layer(gridObject, "Outside", -120);
            Tilemap ground = Layer(gridObject, "Ground", -100);
            Tilemap walls = Layer(gridObject, "Walls", -50);

            TileBase[] floors = { LoadTile(level, "floor_0"), LoadTile(level, "floor_1"), LoadTile(level, "floor_2") };
            TileBase door = LoadTile(level, "door");
            TileBase wall = LoadTile(level, "wall");
            TileBase wallFront = LoadTile(level, "wall_front");
            TileBase empty = LoadTile(level, "void");

            for (int y = -OutsidePadding; y < map.Height + OutsidePadding; y++)
            {
                for (int x = -OutsidePadding; x < map.Width + OutsidePadding; x++)
                {
                    var cell = new Vector3Int(x, -y - 1, 0);
                    switch (map.At(x, y))
                    {
                        case '.':
                            outside.SetTile(cell, empty);
                            break;
                        case '#':
                            char below = map.At(x, y + 1);
                            walls.SetTile(cell, below != '#' && below != '.' ? wallFront : wall); // 南邊是地板時看得到牆的正面
                            break;
                        case 'G':
                        case 'R':
                            ground.SetTile(cell, door);
                            break;
                        default:
                            ground.SetTile(cell, floors[FloorVariant(x, y, level)]);
                            break;
                    }
                }
            }
        }

        /// <summary>地板花樣：固定由座標決定，重建後長得一樣。高架橋每 4 列畫一條車道線。</summary>
        internal static int FloorVariant(int x, int y, int level)
        {
            int roll = ((x * 73856093) ^ (y * 19349663)) & 0x7fffffff;
            roll %= 100;
            if (level == 1)
            {
                return y % 4 == 2 ? 1 : (roll < 6 ? 2 : 0);
            }

            return roll < 9 ? 1 : (roll < 17 ? 2 : 0);
        }

        // ---------------- 碰撞 ----------------

        /// <summary>把相鄰的牆合併成大矩形，數量少、沒有接縫。</summary>
        private static void BuildWalls(GameObject root, Map map)
        {
            GameObject group = Level1Builder.Group(root, "WallColliders");
            var used = new bool[map.Width, map.Height];
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (used[x, y] || map.At(x, y) != '#')
                    {
                        continue;
                    }

                    int width = 1;
                    while (x + width < map.Width && map.At(x + width, y) == '#' && !used[x + width, y])
                    {
                        width++;
                    }

                    int height = 1;
                    while (y + height < map.Height && RowIsWall(map, used, x, y + height, width))
                    {
                        height++;
                    }

                    for (int j = 0; j < height; j++)
                    {
                        for (int i = 0; i < width; i++)
                        {
                            used[x + i, y + j] = true;
                        }
                    }

                    Vector2 center = (Center(x, y) + Center(x + width - 1, y + height - 1)) * 0.5f;
                    GameObject wall = EditorKit.Child(group, "Wall", center, Vector2.one);
                    wall.layer = GameLayers.Environment;
                    wall.AddComponent<BoxCollider2D>().size = new Vector2(width * Cell, height * Cell);
                }
            }
        }

        private static bool RowIsWall(Map map, bool[,] used, int x, int y, int width)
        {
            for (int i = 0; i < width; i++)
            {
                if (map.At(x + i, y) != '#' || used[x + i, y])
                {
                    return false;
                }
            }

            return true;
        }

        private static void BuildCovers(GameObject root, Map map, int level)
        {
            GameObject group = Level1Builder.Group(root, "Covers");
            Sprite sprite = ArtInstaller.Import(Paths.Art + "/Game/Maps/level" + level + "/cover.png", 128f);
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.At(x, y) != 'X')
                    {
                        continue;
                    }

                    GameObject cover = EditorKit.Child(group, "Cover", Center(x, y), Vector2.one);
                    cover.layer = GameLayers.Environment;
                    var box = cover.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(1.8f, 1.6f);
                    box.offset = new Vector2(0f, -0.15f);

                    // 圖高 2.5 單位，底部對齊格子，上半部會遮住站在後面的角色
                    GameObject visual = EditorKit.Child(cover, "Visual", new Vector2(0f, 0.25f), Vector2.one);
                    EditorKit.AddSprite(visual, sprite, Color.white, 5);
                    EditorKit.SetFloat(visual.AddComponent<YSort>(), "footOffset", -1.2f);
                }
            }
        }

        // ---------------- 閘門與區域 ----------------

        private static List<Door> BuildDoors(GameObject root, Map map)
        {
            GameObject group = Level1Builder.Group(root, "Gates");
            Sprite sprite = ArtInstaller.Import(Paths.Art + "/Game/Level/gate.png", 128f, 0f, true);
            var doors = new List<Door>();
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    // 每個門寬 2 格，只從左上那一格開始處理
                    if (map.At(x, y) != 'G' || map.At(x - 1, y) == 'G' || map.At(x, y - 1) == 'G')
                    {
                        continue;
                    }

                    bool vertical = map.At(x, y + 1) == 'G'; // 門的兩格上下相鄰 = 左右通行
                    var door = new Door
                    {
                        Vertical = vertical,
                        Position = (Center(x, y) + (vertical ? Center(x, y + 1) : Center(x + 1, y))) * 0.5f,
                        SideA = RegionOf(vertical ? map.At(x - 1, y) : map.At(x, y - 1)),
                        SideB = RegionOf(vertical ? map.At(x + 1, y) : map.At(x, y + 1))
                    };

                    GameObject go = EditorKit.Child(group, "Gate" + (doors.Count + 1), door.Position, Vector2.one);
                    go.layer = GameLayers.Environment;
                    go.transform.localRotation = Quaternion.Euler(0f, 0f, vertical ? 0f : 90f);
                    SpriteRenderer renderer = EditorKit.AddSprite(go, sprite, new Color(0.2f, 1f, 0.7f, 0.2f), -40);
                    renderer.drawMode = SpriteDrawMode.Sliced;
                    renderer.size = new Vector2(1f, Cell * 2f);
                    go.AddComponent<BoxCollider2D>().size = new Vector2(1f, Cell * 2f);
                    door.Gate = go.AddComponent<Gate>();
                    go.AddComponent<GateSfx>();
                    doors.Add(door);
                }
            }

            return doors;
        }

        private static void BuildSectors(GameObject root, Map map, LevelData data, List<Door> doors, BossController boss, Vector2 player)
        {
            GameObject group = Level1Builder.Group(root, "Sectors");
            for (int index = 0; index < data.sectors.Length; index++)
            {
                SectorConfig config = data.sectors[index];
                var spawns = new List<Vector2>();
                Vector2? guard = null;
                int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
                for (int y = 0; y < map.Height; y++)
                {
                    for (int x = 0; x < map.Width; x++)
                    {
                        char symbol = map.At(x, y);
                        if (RegionOf(symbol) != index)
                        {
                            continue;
                        }

                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                        if (symbol >= 'e' && symbol <= 'h')
                        {
                            guard = Center(x, y);
                        }
                        else if (symbol >= 'a' && symbol <= 'd')
                        {
                            spawns.Add(Center(x, y));
                        }
                    }
                }

                if (maxX < minX)
                {
                    throw new InvalidDataException("地圖沒有第 " + index + " 區");
                }

                // 往內縮 1 格：玩家完全通過門口後才關閘門
                Vector2 low = Center(minX, maxY) + Vector2.one * (Cell * 0.5f);
                Vector2 high = Center(maxX, minY) - Vector2.one * (Cell * 0.5f);

                Door entryDoor = null;
                Door exitDoor = null;
                var locks = new List<Gate>();
                foreach (Door door in doors)
                {
                    if (!door.Connects(index))
                    {
                        continue;
                    }

                    if (door.Connects(index + 1))
                    {
                        exitDoor = door;
                    }
                    else
                    {
                        entryDoor = door;
                    }

                    if (config.type != SectorType.Encounter)
                    {
                        locks.Add(door.Gate);
                    }
                }

                if (entryDoor == null && exitDoor != null)
                {
                    CutBehindPlayer(ref low, ref high, player, exitDoor.Position);
                }

                Vector2 center = (low + high) * 0.5f;
                Vector2 entry = center;
                if (entryDoor != null)
                {
                    Vector2 inward = entryDoor.Vertical
                        ? new Vector2(Mathf.Sign(center.x - entryDoor.Position.x), 0f)
                        : new Vector2(0f, Mathf.Sign(center.y - entryDoor.Position.y));
                    entry = entryDoor.Position + inward * 3.5f;
                }

                string name = "Sector" + index + "_" + config.displayName;
                Level1Builder.CreateSector(group, index, name, center, high - low, spawns.ToArray(), locks.ToArray(),
                    config.type == SectorType.Boss ? boss : null, entry);
                var sector = group.transform.Find(name).GetComponent<Sector>();
                if (exitDoor != null)
                {
                    EditorKit.SetRef(sector, "exitPoint", exitDoor.Gate.transform);
                }

                if (config.guardian)
                {
                    if (guard == null)
                    {
                        throw new InvalidDataException("地圖第 " + index + " 區缺少守關者位置（e–h）");
                    }

                    GameObject point = EditorKit.Child(sector.gameObject, "GuardPoint", guard.Value - center, Vector2.one);
                    point.layer = 0;
                    EditorKit.SetRef(sector, "guardPoint", point.transform);
                }
            }
        }

        /// <summary>第一區：觸發範圍從玩家前方 5 單位開始，玩家走幾步才遇敵。</summary>
        private static void CutBehindPlayer(ref Vector2 low, ref Vector2 high, Vector2 player, Vector2 exit)
        {
            Vector2 delta = exit - player;
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
            {
                if (delta.x > 0f)
                {
                    low.x = Mathf.Min(player.x + 5f, high.x - 2f);
                }
                else
                {
                    high.x = Mathf.Max(player.x - 5f, low.x + 2f);
                }
            }
            else if (delta.y > 0f)
            {
                low.y = Mathf.Min(player.y + 5f, high.y - 2f);
            }
            else
            {
                high.y = Mathf.Max(player.y - 5f, low.y + 2f);
            }
        }
    }
}
