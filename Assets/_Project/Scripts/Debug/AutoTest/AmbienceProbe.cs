#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 環境音讓位的量測（只在編輯器與測試版）：AmbienceMix 有沒有接管、封鎖戰與 Boss 戰中有沒有變小變悶、
    /// 主音量與音效滑桿對環境音有沒有作用（TC-AUD-01）、五關各放自己的環境音。
    /// </summary>
    public class AmbienceProbe : ProbeBase
    {
        /// <summary>接在濾波器後面，量環境音實際輸出的大小；High 是相鄰取樣差，反映高頻多寡。</summary>
        private sealed class Meter : MonoBehaviour
        {
            private readonly object _lock = new object();
            private double _sum;
            private double _high;
            private long _count;
            private float _last;

            public void Clear()
            {
                lock (_lock)
                {
                    _sum = _high = 0;
                    _count = 0;
                }
            }

            public void Read(out float level, out float high)
            {
                lock (_lock)
                {
                    level = Db(_sum / System.Math.Max(1, _count));
                    high = Db(_high / System.Math.Max(1, _count));
                }
            }

            private static float Db(double power)
            {
                return (float)(10.0 * System.Math.Log10(System.Math.Max(power, 1e-12)));
            }

            private void OnAudioFilterRead(float[] data, int channels)
            {
                lock (_lock)
                {
                    for (int i = 0; i < data.Length; i += channels)
                    {
                        float x = data[i];
                        _sum += x * x;
                        _high += (x - _last) * (x - _last);
                        _last = x;
                        _count++;
                    }
                }
            }
        }

        /// <summary>背景測試時總音量是 0，Unity 會略過音訊處理而量不到；量測時改用幾乎聽不到的音量。</summary>
        private const float Quiet = 0.01f;

        private readonly List<string> _warnings = new List<string>();

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/環境音讓位量測（Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<AmbienceProbe>();
        }

        protected override string Prefix
        {
            get { return "[Mix]"; }
        }

        private static float Gain
        {
            get { return AmbienceMix.Instance.Source.GetComponent<AmbienceGain>().Target; }
        }

        private static float Cutoff
        {
            get { return AmbienceMix.Instance.Source.GetComponent<AudioLowPassFilter>().cutoffFrequency; }
        }

        private void Listen(string message, string stack, LogType type)
        {
            if (message.StartsWith("[AmbienceMix]"))
            {
                _warnings.Add(message);
            }
        }

        protected override IEnumerator Steps()
        {
            Application.logMessageReceived += Listen;
            yield return Go("Level2");
            yield return new WaitForSecondsRealtime(4f);
            AmbienceMix mix = AmbienceMix.Instance;
            bool attached = mix != null && mix.Source != null;
            Check("接管", attached ? "Source＝" + mix.Source.name + "，音檔 " + mix.Source.clip.name + "，AmbienceGain " +
                (mix.Source.GetComponent<AmbienceGain>() != null) + "，AudioLowPassFilter " + (mix.Source.GetComponent<AudioLowPassFilter>() != null) : "Source 是 null",
                attached && mix.Source.clip.name == "amb_level2" && mix.Source.isPlaying &&
                mix.Source.GetComponent<AmbienceGain>() != null && mix.Source.GetComponent<AudioLowPassFilter>() != null);
            if (attached)
            {
                yield return Fight(mix);
                yield return Sliders(mix);
                yield return Levels(mix);
            }

            Application.logMessageReceived -= Listen;
            Check("警告", "[AmbienceMix] 警告 " + _warnings.Count + " 個", _warnings.Count == 0);
        }

        private IEnumerator Fight(AmbienceMix mix)
        {
            float calmGain = Db(mix.baseDb);
            float fightGain = Db(mix.baseDb + mix.combatDuckDb);
            float hearing = AudioListener.volume;
            AudioListener.volume = Quiet;
            yield return null;
            var meter = mix.Source.gameObject.AddComponent<Meter>();
            meter.Clear();
            yield return new WaitForSecondsRealtime(3f);
            float calm, calmHigh, fight, fightHigh;
            meter.Read(out calm, out calmHigh);
            Check("平時", "倍率 " + Gain.ToString("F3") + "，低通 " + Cutoff.ToString("F0") + " Hz，輸出 " + calm.ToString("F1") + " dB",
                !mix.InCombat && Mathf.Abs(Gain - calmGain) < 0.01f && Cutoff > 21000f && calm > -100f);

            Sector area = Area(SectorType.Lockdown);
            area.Activate();
            float time = 0f;
            while (time < 3f && (Cutoff > mix.combatCutoffHz * 1.01f || Gain > fightGain + 0.01f))
            {
                yield return null;
                time += Time.unscaledDeltaTime;
            }

            meter.Clear();
            yield return new WaitForSecondsRealtime(3f);
            meter.Read(out fight, out fightHigh);
            Check("封鎖戰", time.ToString("F2") + " 秒後到位，倍率 " + Gain.ToString("F3") + "，低通 " + Cutoff.ToString("F0") + " Hz；實際輸出 " +
                (fight - calm).ToString("F1") + " dB，高頻 " + (fightHigh - calmHigh).ToString("F1") + " dB",
                mix.InCombat && time > 0.2f && time < 0.7f && fight - calm < -4f && fightHigh - calmHigh < -8f);

            yield return ClearArea(area);
            time = 0f;
            while (time < 5f && (Cutoff < 21900f || Gain < calmGain - 0.01f))
            {
                yield return null;
                time += Time.unscaledDeltaTime;
            }

            Check("清完", time.ToString("F2") + " 秒後恢復，倍率 " + Gain.ToString("F3"), !mix.InCombat && time > 1f && time < 2f);

            Area(SectorType.Boss).Activate();
            yield return new WaitForSecondsRealtime(1f);
            Check("Boss 戰", "倍率 " + Gain.ToString("F3") + "，低通 " + Cutoff.ToString("F0") + " Hz",
                mix.InCombat && Mathf.Abs(Gain - fightGain) < 0.01f && Cutoff < mix.combatCutoffHz * 1.01f);
            Destroy(meter);
            AudioListener.volume = hearing;
        }

        private IEnumerator Sliders(AmbienceMix mix)
        {
            yield return Go("Level2");
            yield return new WaitForSecondsRealtime(3f);
            var settings = SaveSystem.Instance.Data.settings;
            float full = 0f;
            bool good = true;
            string text = string.Empty;
            foreach (float value in new[] { 1f, 0.5f, 0f })
            {
                settings.masterVolume = value;
                yield return new WaitForSecondsRealtime(0.5f);
                full = value >= 1f ? mix.Source.volume : full;
                good &= Mathf.Abs(mix.Source.volume - full * AudioManager.Gain(value)) < 0.005f;
                text += "主音量 " + (value * 100f).ToString("F0") + "%→" + mix.Source.volume.ToString("F3") + "；";
            }

            settings.masterVolume = 1f;
            settings.sfxVolume = 0f;
            yield return new WaitForSecondsRealtime(0.5f);
            Check("TC-AUD-01", "環境音 " + text + "音效滑桿 0%→" + mix.Source.volume.ToString("F3"), good && full > 0f && mix.Source.volume <= 0f);
            settings.sfxVolume = 1f;
        }

        private IEnumerator Levels(AmbienceMix mix)
        {
            bool good = true;
            string text = string.Empty;
            for (int level = 1; level <= 5; level++)
            {
                yield return Go("Level" + level);
                yield return new WaitForSecondsRealtime(4f);
                AudioSource source = mix.Source;
                string clip = source != null && source.clip != null ? source.clip.name : "無";
                good &= clip == "amb_level" + level && source.isPlaying && source.volume > 0f && Mathf.Abs(Gain - Db(mix.baseDb)) < 0.01f;
                text += clip + " ";
            }

            Check("五關", text, good);
        }

        private static float Db(float decibels)
        {
            return Mathf.Pow(10f, decibels / 20f);
        }
    }
}
#endif
