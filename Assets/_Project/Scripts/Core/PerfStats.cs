using System.Globalization;

namespace CyberInvasion
{
    /// <summary>效能統計（SDD §3.17、規格補充 B）。只做累加，不配置記憶體，避免影響量測結果。</summary>
    public class PerfStats
    {
        /// <summary>低於 30 FPS 的判定；留 1% 誤差，幀率鎖在 30 時不會誤判。</summary>
        public const float SlowFrameSeconds = 1.01f / 30f;

        public const string CsvHeader =
            "時間,版本,環境,場景,解析度,目標幀率,量測秒數,幀數,平均FPS,最低FPS,低於30FPS比例(%),點擊次數,輸入延遲平均(ms),輸入延遲最大(ms),記憶體峰值(MB),例外數," +
            "GC配置平均(KB/幀),GC配置最大(KB),DrawCall平均,DrawCall最大";

        private double _seconds;
        private double _slowSeconds;
        private double _latencySum;
        private double _gcSum;
        private double _drawSum;
        private int _renderFrames;

        public int Frames { get; private set; }

        public float LongestFrame { get; private set; }

        public int Clicks { get; private set; }

        public float MaxLatencyMs { get; private set; }

        public long PeakMemoryBytes { get; private set; }

        public int Exceptions { get; private set; }

        public long MaxGcBytes { get; private set; }

        public long MaxDrawCalls { get; private set; }

        public double Seconds
        {
            get { return _seconds; }
        }

        public double AverageFps
        {
            get { return _seconds > 0d ? Frames / _seconds : 0d; }
        }

        public double MinFps
        {
            get { return LongestFrame > 0f ? 1d / LongestFrame : 0d; }
        }

        /// <summary>低於 30 FPS 的時間占全部時間的百分比。</summary>
        public double SlowPercent
        {
            get { return _seconds > 0d ? _slowSeconds / _seconds * 100d : 0d; }
        }

        public double AverageLatencyMs
        {
            get { return Clicks > 0 ? _latencySum / Clicks : 0d; }
        }

        /// <summary>平均每幀的 GC 配置（KB）。</summary>
        public double AverageGcKb
        {
            get { return _renderFrames > 0 ? _gcSum / _renderFrames / 1024d : 0d; }
        }

        public double AverageDrawCalls
        {
            get { return _renderFrames > 0 ? _drawSum / _renderFrames : 0d; }
        }

        public void AddFrame(float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }

            Frames++;
            _seconds += seconds;
            if (seconds > SlowFrameSeconds)
            {
                _slowSeconds += seconds;
            }

            if (seconds > LongestFrame)
            {
                LongestFrame = seconds;
            }
        }

        public void AddLatency(float milliseconds)
        {
            Clicks++;
            _latencySum += milliseconds;
            if (milliseconds > MaxLatencyMs)
            {
                MaxLatencyMs = milliseconds;
            }
        }

        public void AddMemory(long bytes)
        {
            if (bytes > PeakMemoryBytes)
            {
                PeakMemoryBytes = bytes;
            }
        }

        /// <summary>Unity Profiler 的兩個計數器：這一幀的 GC 配置與 Draw Call。</summary>
        public void AddRender(long gcBytes, long drawCalls)
        {
            _renderFrames++;
            _gcSum += gcBytes;
            _drawSum += drawCalls;
            if (gcBytes > MaxGcBytes)
            {
                MaxGcBytes = gcBytes;
            }

            if (drawCalls > MaxDrawCalls)
            {
                MaxDrawCalls = drawCalls;
            }
        }

        public void AddException()
        {
            Exceptions++;
        }

        /// <param name="prefix">前六欄（時間、版本、環境、場景、解析度、目標幀率），不可含逗號。</param>
        public string ToCsvRow(params string[] prefix)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return string.Join(",", prefix) + "," + string.Join(",",
                _seconds.ToString("F1", c),
                Frames.ToString(c),
                AverageFps.ToString("F1", c),
                MinFps.ToString("F1", c),
                SlowPercent.ToString("F2", c),
                Clicks.ToString(c),
                AverageLatencyMs.ToString("F1", c),
                MaxLatencyMs.ToString("F1", c),
                (PeakMemoryBytes / 1048576d).ToString("F0", c),
                Exceptions.ToString(c),
                AverageGcKb.ToString("F2", c),
                (MaxGcBytes / 1024d).ToString("F1", c),
                AverageDrawCalls.ToString("F0", c),
                MaxDrawCalls.ToString(c));
        }
    }
}
