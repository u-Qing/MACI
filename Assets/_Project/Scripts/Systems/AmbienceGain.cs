using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 放在環境音 AudioSource 的同一個物件上，當作獨立的音量級。
    /// 不改 AudioSource.volume，所以不會和 AmbiencePlayer 的音量設定互相蓋掉。
    /// 由 AmbienceMix 自動加上，不用手動掛。
    /// </summary>
    [DisallowMultipleComponent]
    public class AmbienceGain : MonoBehaviour
    {
        // 主執行緒寫入、音訊執行緒讀取
        volatile float target = 1f;
        float current = 1f;

        /// <summary>目標振幅倍率（0–1）。每個音訊區塊內線性過渡，不會爆音。</summary>
        public float Target
        {
            get { return target; }
            set { target = Mathf.Clamp01(value); }
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (data == null || channels <= 0) return;
            int frames = data.Length / channels;
            if (frames <= 0) return;

            float goal = target;
            float gain = current;
            float step = (goal - gain) / frames;
            int k = 0;
            for (int i = 0; i < frames; i++)
            {
                gain += step;
                for (int c = 0; c < channels; c++)
                {
                    data[k] *= gain;
                    k++;
                }
            }
            current = goal;
        }
    }
}
