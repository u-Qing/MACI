using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>主題地圖資料的單元測試：掩體、破洞、圖片與地圖文字檔一致。</summary>
    public class MapThemeTests
    {
        private const string Maps = "Assets/_Project/Data/Maps/level";

        private static MapThemeData Theme(int level)
        {
            return MapThemeData.Parse(File.ReadAllText(Maps + level + "_theme.json"));
        }

        private static string[] Rows(int level)
        {
            return File.ReadAllLines(Maps + level + ".txt");
        }

        private static Vector2 Center(int x, int y)
        {
            return new Vector2(x * 2f + 1f, -(y * 2f + 1f));
        }

        private static bool InPit(MapThemeData theme, Vector2 point)
        {
            foreach (MapThemeData.Pit pit in theme.pits)
            {
                if (pit.Contains(point))
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void Covers_MatchTheMapFile()
        {
            for (int level = 1; level <= 5; level++)
            {
                MapThemeData theme = Theme(level);
                string[] rows = Rows(level);
                int count = 0;
                for (int y = 0; y < rows.Length; y++)
                {
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        if (rows[y][x] != 'X')
                        {
                            continue;
                        }

                        count++;
                        MapThemeData.Cover cover = theme.CoverAt(x, y);
                        Assert.IsNotNull(cover, "關卡 " + level + " 欄 " + x + " 列 " + y);
                        Assert.IsTrue(File.Exists("Assets/_Project/Art/Game/Maps/level" + level + "/theme/cover_" + cover.type + ".png"), cover.type);
                    }
                }

                Assert.AreEqual(count, theme.covers.Length, "關卡 " + level);
            }
        }

        [Test]
        public void Pits_AreOnlyWhereDesigned()
        {
            int[] expected = { 7, 0, 0, 6, 3 }; // 第 1 關的斷橋被臨時通道分成上下兩段
            for (int level = 1; level <= 5; level++)
            {
                Assert.AreEqual(expected[level - 1], Theme(level).pits.Length, "關卡 " + level);
            }
        }

        [Test]
        public void Pits_StayAwayFromSpawnsAndDoors()
        {
            for (int level = 1; level <= 5; level++)
            {
                MapThemeData theme = Theme(level);
                string[] rows = Rows(level);
                for (int y = 0; y < rows.Length; y++)
                {
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        if ("abcdefghiPBTGRX".IndexOf(rows[y][x]) < 0)
                        {
                            continue;
                        }

                        for (int i = 0; i < 9; i++)
                        {
                            Vector2 point = Center(x, y) + new Vector2(i % 3 - 1, i / 3 - 1) * 0.45f;
                            Assert.IsFalse(InPit(theme, point), "關卡 " + level + "「" + rows[y][x] + "」" + x + "," + y);
                        }
                    }
                }
            }
        }

        [Test]
        public void BrokenBridge_LeavesTheTemporaryPath()
        {
            MapThemeData theme = Theme(1);
            for (float y = -6.2f; y >= -10.6f; y -= 0.4f)
            {
                Assert.IsFalse(InPit(theme, new Vector2(49f, y)), "通道 y " + y);
            }

            Assert.IsTrue(InPit(theme, new Vector2(49f, -4f)));
            Assert.IsTrue(InPit(theme, new Vector2(49f, -13f)));
        }

        [Test]
        public void Pictures_Exist()
        {
            for (int level = 1; level <= 5; level++)
            {
                MapThemeData theme = Theme(level);
                Assert.Greater(theme.chunks.Length, 10);
                var used = new HashSet<string>();
                foreach (MapThemeData.Chunk chunk in theme.chunks)
                {
                    Assert.IsTrue(used.Add(chunk.file), chunk.file);
                    Assert.IsTrue(File.Exists("Assets/_Project/Art/Game/Maps/level" + level + "/theme/" + chunk.file + ".png"), chunk.file);
                }

                string city = "Assets/_Project/Resources/City" + level;
                Assert.IsTrue(File.Exists(city + "/layers.json"));
                Assert.Greater(Directory.GetFiles(city + "/Layers", "*.png").Length, 40);
            }
        }

        [Test]
        public void Lights_CoverEveryZone()
        {
            string[] needed = { "chev,cable", "net,belt,hub,lock,vault,chain,timer,reel", "fans,lift,rotor,finger,vote,gear,ladder,pulley", "orbit,key,wave,eye,sing,ring,portal,crack,arch", "rings,mem,tree,root,beam,term" };
            for (int level = 1; level <= 5; level++)
            {
                MapLightData data = MapLightData.Parse(File.ReadAllText("Assets/_Project/Resources/City" + level + "/lights.json"));
                Assert.GreaterOrEqual(data.zones.Length, 4);
                foreach (MapLightData.Zone zone in data.zones)
                {
                    Assert.Greater(zone.right, zone.left);
                    Assert.Greater(zone.bottom, zone.top);
                    Assert.AreEqual(1f, zone.tint.a, 0.001f);
                }

                foreach (string name in needed[level - 1].Split(','))
                {
                    float[][] shapes = data.All(name);
                    Assert.Greater(shapes.Length, 0, "關卡 " + level + " " + name);
                    foreach (float[] shape in shapes)
                    {
                        Assert.GreaterOrEqual(shape.Length, 2, name);
                    }
                }
            }

            Assert.IsNotNull(Resources.Load<Shader>("Shaders/MapGlow"));
        }

        [Test]
        public void PitLayer_TouchesNothing()
        {
            foreach (int layer in GameLayers.All)
            {
                Assert.IsFalse(GameLayers.ShouldCollide(GameLayers.Pit, layer), "Pit vs " + layer);
            }

            Assert.AreNotEqual(0, GameLayers.Unwalkable & GameLayers.Mask(GameLayers.Pit));
            Assert.AreNotEqual(0, GameLayers.Unwalkable & GameLayers.Mask(GameLayers.Environment));
        }

        [Test]
        public void NorthView_MovesOnlyNearTheEdge()
        {
            var edges = new[] { new NorthView.Edge { left = 0f, right = 10f, top = 0f, bottom = -20f } };
            Assert.AreEqual(2.5f, NorthView.Shift(new Vector2(5f, 0f), edges, 7f, 2.5f), 0.001f);
            Assert.AreEqual(0f, NorthView.Shift(new Vector2(5f, -8f), edges, 7f, 2.5f), 0.001f);
            Assert.AreEqual(0f, NorthView.Shift(new Vector2(20f, -1f), edges, 7f, 2.5f), 0.001f);
        }
    }
}
