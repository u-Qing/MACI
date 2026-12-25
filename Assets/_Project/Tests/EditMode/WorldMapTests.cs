using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>世界地圖的單元測試：進度狀態、座標、路線與圖檔是否齊全。</summary>
    public class WorldMapTests
    {
        [Test]
        public void State_FollowsUnlockAndClear()
        {
            Assert.AreEqual(WorldMapState.Locked, WorldMapUI.StateOf(false, false));
            Assert.AreEqual(WorldMapState.Current, WorldMapUI.StateOf(true, false));
            Assert.AreEqual(WorldMapState.Cleared, WorldMapUI.StateOf(true, true));
        }

        [Test]
        public void Layers_AllHaveSprites()
        {
            foreach (string name in WorldMapLayout.Layers.Keys)
            {
                Assert.IsNotNull(Resources.Load<Sprite>("WorldMap/" + name), name);
            }
        }

        [Test]
        public void Sites_ConnectToTheNextLevel()
        {
            Assert.AreEqual(5, WorldMapLayout.Sites.Length);
            for (int i = 0; i + 1 < 4; i++)
            {
                Vector2[] path = WorldMapLayout.Sites[i].Path;
                Assert.AreEqual(path[path.Length - 1], WorldMapLayout.Sites[i + 1].Path[0], "第 " + (i + 1) + " 關");
            }
        }

        [Test]
        public void PointAt_WalksAlongThePath()
        {
            var path = new[] { new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 20f) };
            Assert.AreEqual(30f, WorldMapLayout.Length(path), 0.001f);
            Assert.AreEqual(new Vector2(5f, 0f), WorldMapLayout.PointAt(path, 5f));
            Assert.AreEqual(new Vector2(10f, 5f), WorldMapLayout.PointAt(path, 15f));
            Assert.AreEqual(new Vector2(10f, 20f), WorldMapLayout.PointAt(path, 99f));
        }

        [Test]
        public void Frame_CentersTheFocusInTheRegion()
        {
            float scale;
            Vector2 position;
            var center = new Vector2(-450f, 18f);
            foreach (WorldMapSite site in WorldMapLayout.Sites)
            {
                WorldMapLayout.Frame(site.Focus, center, new Vector2(880f, 740f), 1.25f, out scale, out position);
                Vector2 shown = position + scale * WorldMapLayout.ToLocal(site.Focus.center);
                Assert.AreEqual(0f, Vector2.Distance(center, shown), 0.01f);
                Assert.LessOrEqual(site.Focus.width * scale, 880.01f);
                Assert.LessOrEqual(site.Focus.height * scale, 740.01f);
            }
        }
    }
}
