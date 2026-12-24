using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// Boss 技能與菁英的圖片、音效入口。程式只用自己的名稱（例如 node、key），對應的檔案寫在下面兩張表；
    /// 沒有檔案時圖片回傳 null（呼叫端改用程式畫的圖形），音效改播原本就有的音效。
    /// </summary>
    public sealed class SkillMedia : MonoBehaviour
    {
        // 名稱 → Resources 路徑（不含副檔名）。素材包 n11–n14 裝好後在這裡補上，其他程式不用改。
        private static readonly Dictionary<string, string> SpriteFiles = new Dictionary<string, string>
        {
        };

        private static readonly Dictionary<string, string> SoundFiles = new Dictionary<string, string>
        {
        };

        private const int VoiceCount = 6;
        private const float Volume = 0.8f;

        private static SkillMedia _instance;
        private readonly AudioSource[] _voices = new AudioSource[VoiceCount];
        private int _next;

        public static Sprite Picture(string key)
        {
            string path;
            return SpriteFiles.TryGetValue(key, out path) ? Resources.Load<Sprite>(path) : null;
        }

        public static void Play(string key, Sfx fallback)
        {
            string path;
            AudioClip clip = SoundFiles.TryGetValue(key, out path) ? Resources.Load<AudioClip>(path) : null;
            if (clip == null)
            {
                AudioManager.PlaySfx(fallback);
                return;
            }

            if (_instance == null)
            {
                var go = new GameObject("SkillMedia");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SkillMedia>();
            }

            _instance.PlayClip(clip);
        }

        private void Awake()
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 0f;
            }
        }

        private void PlayClip(AudioClip clip)
        {
            AudioSource voice = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            voice.Stop();
            voice.clip = clip;
            voice.volume = Volume * AudioManager.Gain(AudioManager.SfxVolume) * AudioManager.Gain(AudioManager.MasterVolume);
            voice.Play();
        }
    }
}
