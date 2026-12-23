using NUnit.Framework;

namespace CyberInvasion.Tests
{
    /// <summary>F1 效能監看的計算（TC-PERF-01、03 的數字來源）。</summary>
    public class PerfStatsTests
    {
        [Test]
        public void Average_IsFramesOverTime_NotMeanOfFps()
        {
            var stats = new PerfStats();
            stats.AddFrame(0.01f); // 100 FPS
            stats.AddFrame(0.03f); // 33 FPS
            Assert.AreEqual(50d, stats.AverageFps, 0.01d);
            Assert.AreEqual(1d / 0.03d, stats.MinFps, 0.01d);
        }

        [Test]
        public void SlowPercent_CountsTimeBelow30Fps()
        {
            var stats = new PerfStats();
            for (int i = 0; i < 90; i++)
            {
                stats.AddFrame(0.01f); // 共 0.9 秒
            }

            stats.AddFrame(0.1f); // 10 FPS，占 10% 的時間
            Assert.AreEqual(10d, stats.SlowPercent, 0.01d);
        }

        [Test]
        public void SlowPercent_LockedAt30Fps_IsZero()
        {
            var stats = new PerfStats();
            stats.AddFrame(1f / 30f);
            Assert.AreEqual(0d, stats.SlowPercent);
        }

        [Test]
        public void Latency_TracksAverageAndMax()
        {
            var stats = new PerfStats();
            stats.AddLatency(20f);
            stats.AddLatency(40f);
            Assert.AreEqual(30d, stats.AverageLatencyMs, 0.001d);
            Assert.AreEqual(40f, stats.MaxLatencyMs);
        }

        [Test]
        public void Render_TracksAverageAndMax()
        {
            var stats = new PerfStats();
            stats.AddRender(1024, 40);
            stats.AddRender(3072, 60);
            Assert.AreEqual(2d, stats.AverageGcKb, 0.001d);
            Assert.AreEqual(3072, stats.MaxGcBytes);
            Assert.AreEqual(50d, stats.AverageDrawCalls, 0.001d);
            Assert.AreEqual(60, stats.MaxDrawCalls);
        }

        [Test]
        public void CsvRow_HasSameColumnsAsHeader()
        {
            string row = new PerfStats().ToCsvRow("t", "v", "Editor", "Level1", "1920x1080", "60");
            Assert.AreEqual(PerfStats.CsvHeader.Split(',').Length, row.Split(',').Length);
        }
    }
}
