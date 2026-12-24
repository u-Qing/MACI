using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 岔路（FR-11.3）的關卡資料與場景物件，由選單 7 執行。
    /// 地圖檔的符號：4 = 岔路地板、i = 生成點、R = 岔路閘門（兩格一組）、T = 傳送點。關卡 5 沒有岔路：三隻守關者都要打（FR-1.3）。
    /// </summary>
    internal static class RouteBuilder
    {
        /// <summary>MapBuilder.RegionOf 給岔路的編號；不在 LevelData.sectors 裡。</summary>
        internal const int Region = 4;
        private const float Cell = 2f;

        private static readonly Color OpenColor = new Color(1f, 0.65f, 0.25f, 0.25f);
        private static readonly Color ClosedColor = new Color(0.7f, 0.36f, 0.2f, 1f);

        // ---------------- 關卡資料 ----------------

        /// <summary>還沒有岔路時才寫入，不蓋掉之後調整過的波次。</summary>
        internal static void EnsureData(StringBuilder report)
        {
            Fill(1, "翻覆貨櫃場", report,
                Wave(Mob("TrojanHorse", 5), Mob("PacketBlocker", 2), Mob("PhishingPacket", 1)),
                Wave(Mob("TrojanHorse", 4), Mob("PacketBlocker", 2), Mob("PhishingPacket", 1), Mob("OverfitPhantom", 1)));
            Fill(2, "廢棄備援線", report,
                Wave(Mob("ZombieProcess", 5), Mob("MitmSniper", 2), Mob("FirewallStalker", 1)),
                Wave(Mob("ZombieProcess", 4), Mob("MitmSniper", 2), Mob("FirewallStalker", 1), Mob("DeadlockStalker", 1)));
            Fill(3, "維修豎井", report,
                Wave(Mob("NullPointer", 5), Mob("HashSpecter", 2), Mob("NatPhantom", 1)),
                Wave(Mob("NullPointer", 4), Mob("HashSpecter", 2), Mob("NatPhantom", 1), Mob("RootGhost", 1)));
            Fill(4, "量子裂隙", report,
                Wave(Mob("ZeroDay", 5), Mob("AdversarialSniper", 2), Mob("LogicBomb", 1)),
                Wave(Mob("ZeroDay", 4), Mob("AdversarialSniper", 2), Mob("LogicBomb", 1), Mob("AptStalker", 1)));
        }

        private static WaveEntry Mob(string prefab, int count)
        {
            return Level1Builder.Entry(MonsterFactory.LoadEnemy("Enemy_" + prefab), count);
        }

        private static WaveConfig Wave(params WaveEntry[] entries)
        {
            return Level1Builder.Wave(entries);
        }

        private static void Fill(int number, string displayName, StringBuilder report, params WaveConfig[] waves)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(Level1Builder.LevelDataDir + "/Level" + number + ".asset");
            if (level == null)
            {
                throw new InvalidOperationException("找不到 Level" + number + ".asset。請先執行選單 CyberInvasion/3、4。");
            }

            if (level.route != null && level.route.Exists)
            {
                return;
            }

            level.route = new RouteConfig
            {
                sector = new SectorConfig { displayName = displayName, type = SectorType.Lockdown, waves = waves }
            };
            EditorUtility.SetDirty(level);
            report.AppendLine("✔ Level" + number + " 岔路「" + displayName + "」");
        }

        // ---------------- 場景 ----------------

        private static char At(string[] rows, int x, int y)
        {
            return y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length ? rows[y][x] : '.';
        }

        private static Vector2 Center(int x, int y)
        {
            return new Vector2(x * Cell + Cell * 0.5f, -(y * Cell + Cell * 0.5f));
        }

        private static bool InRoute(char symbol)
        {
            return symbol == '4' || symbol == 'i' || symbol == 'T';
        }

        /// <summary>地圖有岔路而且關卡資料也有設定時，建立房間的區域、閘門與傳送點。要在 MapBuilder 建好其他區域之後呼叫。</summary>
        internal static void Build(GameObject root, string[] rows, LevelData data)
        {
            var spawns = new List<Vector2>();
            Vector2? portal = null;
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char symbol = rows[y][x];
                    if (!InRoute(symbol))
                    {
                        continue;
                    }

                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                    if (symbol == 'i')
                    {
                        spawns.Add(Center(x, y));
                    }
                    else if (symbol == 'T')
                    {
                        portal = Center(x, y);
                    }
                }
            }

            if (maxX < minX)
            {
                return; // 這張地圖沒有岔路
            }

            if (data.route == null || !data.route.Exists)
            {
                throw new InvalidDataException(data.name + " 的地圖有岔路，但 LevelData.route 沒有波次");
            }

            int replaces = data.route.replaces;
            GameObject group = Level1Builder.Group(root, "Route");
            Gate entry = null;
            Gate exit = null;
            Vector2 entryPosition = Vector2.zero;
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (At(rows, x, y) != 'R' || At(rows, x - 1, y) == 'R' || At(rows, x, y - 1) == 'R')
                    {
                        continue;
                    }

                    bool vertical = At(rows, x, y + 1) == 'R';
                    char a = vertical ? At(rows, x - 1, y) : At(rows, x, y - 1);
                    char b = vertical ? At(rows, x + 1, y) : At(rows, x, y + 1);
                    char other = InRoute(a) ? b : a;
                    Vector2 position = (Center(x, y) + (vertical ? Center(x, y + 1) : Center(x + 1, y))) * 0.5f;
                    if (other == (char)('0' + replaces + 1) || other == (char)('a' + replaces + 1))
                    {
                        exit = CreateGate(group, "RouteExit", position, vertical);
                    }
                    else
                    {
                        entry = CreateGate(group, "RouteEntry", position, vertical);
                        entryPosition = position;
                    }
                }
            }

            if (entry == null || exit == null && portal == null)
            {
                throw new InvalidDataException(data.name + " 的岔路缺少入口（R）或出口（R 或 T）");
            }

            // 往內縮 1 格：玩家完全通過門口後才關閘門
            Vector2 low = Center(minX, maxY) + Vector2.one * (Cell * 0.5f);
            Vector2 high = Center(maxX, minY) - Vector2.one * (Cell * 0.5f);
            Vector2 center = (low + high) * 0.5f;
            var gates = new List<Gate> { entry };
            if (exit != null)
            {
                gates.Add(exit);
            }

            Level1Builder.CreateSector(group, Region, "RouteSector", center, high - low, spawns.ToArray(), gates.ToArray(), null, entryPosition);
            GameObject branch = group.transform.Find("RouteSector").gameObject;
            SetBool(branch.GetComponent<Sector>(), "isRoute", true);

            Transform sectors = root.transform.Find("Sectors");
            var fork = group.AddComponent<RouteFork>();
            EditorKit.SetRef(fork, "before", FindSector(sectors, replaces - 1));
            EditorKit.SetRef(fork, "main", FindSector(sectors, replaces));
            EditorKit.SetRef(fork, "next", FindSector(sectors, replaces + 1));
            EditorKit.SetRef(fork, "branch", branch.GetComponent<Sector>());
            EditorKit.SetRef(fork, "entry", entry);
            if (exit != null)
            {
                EditorKit.SetRef(fork, "exit", exit);
            }

            if (portal != null)
            {
                GameObject point = EditorKit.Child(group, "RoutePortal", portal.Value, Vector2.one);
                EditorKit.SetRef(fork, "portal", point.AddComponent<RoutePortal>());
            }

            branch.SetActive(false); // 開門前不算區域
        }

        private static Sector FindSector(Transform sectors, int index)
        {
            foreach (Sector sector in sectors.GetComponentsInChildren<Sector>(true))
            {
                if (sector.Index == index)
                {
                    return sector;
                }
            }

            throw new InvalidDataException("岔路找不到第 " + index + " 區");
        }

        private static Gate CreateGate(GameObject group, string name, Vector2 position, bool vertical)
        {
            GameObject go = EditorKit.Child(group, name, position, Vector2.one);
            go.layer = GameLayers.Environment;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, vertical ? 0f : 90f);
            Sprite sprite = ArtInstaller.Import(Paths.Art + "/Game/Level/gate.png", 128f, 0f, true);
            SpriteRenderer renderer = EditorKit.AddSprite(go, sprite, ClosedColor, -40);
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(1f, Cell * 2f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(1f, Cell * 2f);
            var gate = go.AddComponent<Gate>();
            go.AddComponent<GateSfx>();
            SetBool(gate, "startOpen", false);
            SetColor(gate, "openColor", OpenColor);
            SetColor(gate, "closedColor", ClosedColor);
            return gate;
        }

        private static void SetBool(UnityEngine.Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(UnityEngine.Object target, string field, Color value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
