using System.Collections;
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
        private struct Sound
        {
            public readonly string Path;
            public readonly float Mark; // 動作發生在音檔的第幾秒；負數 = 對齊結尾
            public readonly bool Cut; // 招式中斷時要停掉

            public Sound(string path, float mark = 0f, bool cut = false)
            {
                Path = path;
                Mark = mark;
                Cut = cut;
            }
        }

        // 名稱 → FxTable 的特效名稱
        private static readonly Dictionary<string, string> SpriteFiles = new Dictionary<string, string>
        {
            { "node", "neuro_node" },
            { "key", "ransom_key" },
            { "lock", "ransom_lock" },
            { "vote_0", "byz_vote_left" },
            { "vote_1", "byz_vote_mid" },
            { "vote_2", "byz_vote_right" },
            { "ticket_mark", "ticket_mark" }
        };

        // 名稱 → 音檔（Resources）。時間點依 docs/BOSS_SFX.md、ENEMY_SFX.md
        private static readonly Dictionary<string, Sound> SoundFiles = new Dictionary<string, Sound>
        {
            { "ground_warn", new Sound("BossSfx/boss_ground_warn", -1f, true) },
            { "charge", new Sound("EnemySfx/boss_charge", -1f, true) },
            { "big_skill", new Sound("BossSfx/boss_skill_title") },
            { "break_ok", new Sound("BossSfx/boss_break_ok") },
            { "brain_wave", new Sound("BossSfx/neuro_wave") },
            { "sweep", new Sound("BossSfx/neuro_sweep") },
            { "synapse_shock", new Sound("BossSfx/neuro_synapse") },
            { "slide", new Sound("BossSfx/neuro_descent", 0.35f, true) },
            { "backprop_start", new Sound("EnemySfx/boss_charge", -1f, true) },
            { "backprop_run", new Sound("BossSfx/neuro_pulse_out", 0f, true) },
            { "backprop_back", new Sound("BossSfx/neuro_pulse_back", 0f, true) },
            { "block", new Sound("BossSfx/ransom_block") },
            { "whip", new Sound("BossSfx/ransom_chain", 0.13f, true) },
            { "cover_lock", new Sound("BossSfx/ransom_lockcover", 0.9f, true) },
            { "spread_warn", new Sound("EnemySfx/boss_charge", -1f, true) },
            { "spread", new Sound("BossSfx/ransom_wall", 0f, true) },
            { "ransom_start", new Sound("EnemySfx/boss_charge", -1f, true) },
            { "ransom_wave", new Sound("BossSfx/ransom_wave", 0f, true) },
            { "ransom_lock", new Sound("BossSfx/ransom_locked") },
            { "ransom_unlock", new Sound("BossSfx/ransom_unlock") },
            { "ransom_tick", new Sound("EnemySfx/enemy_bomb_tick") },
            { "delayed", new Sound("BossSfx/byz_delay") },
            { "delayed_go", new Sound("BossSfx/byz_delay_go", 0.12f) },
            { "ring", new Sound("BossSfx/byz_ring") },
            { "forge_start", new Sound("EnemySfx/boss_charge", -1f, true) },
            { "forge_shoot", new Sound("BossSfx/byz_forge") },
            { "fork_charge", new Sound("EnemySfx/enemy_beam_charge", -1f, true) },
            { "fork_fire", new Sound("BossSfx/byz_fork") },
            { "vote_start", new Sound("BossSfx/byz_vote", 0f, true) },
            { "vote_fuse", new Sound("EnemySfx/enemy_fuse", -1f, true) },
            { "vote_strike", new Sound("BossSfx/byz_bomb") },
            { "bent", new Sound("BossSfx/quantum_curve") },
            { "repulse", new Sound("BossSfx/quantum_push") },
            { "superposition", new Sound("BossSfx/quantum_superpose", 1.1f, true) },
            { "portal", new Sound("BossSfx/quantum_portal", -1f, true) },
            { "entangled", new Sound("EnemySfx/boss_shot") },
            { "horizon_start", new Sound("EnemySfx/boss_charge", -1f, true) },
            { "horizon_open", new Sound("BossSfx/quantum_hole", -1f, true) },
            { "horizon_end", new Sound("BossSfx/quantum_burst") },
            { "spike", new Sound("BossSfx/root_spikes", 0f, true) },
            { "slam", new Sound("BossSfx/root_slam") },
            { "kill_hold", new Sound("BossSfx/root_kill", 0.4f, true) },
            { "fork_launch", new Sound("BossSfx/root_fork") },
            { "fork_split", new Sound("BossSfx/root_split") },
            { "rm_type", new Sound("BossSfx/root_type", 0f, true) },
            { "rm_delete", new Sound("BossSfx/root_delete", 0f, true) },
            { "affix_burst", new Sound("EnemySfx/enemy_explode") },
            { "affix_shield_break", new Sound("Sfx/sfx_shield_break") },
            { "ticket_stamp", new Sound("EnemySfx/enemy_bind") },
            { "ticket_shoot", new Sound("EnemySfx/enemy_shoot") }
        };

        // 已經包含在同一招的另一個音檔裡，不另外出聲
        private static readonly HashSet<string> Silent = new HashSet<string>
        {
            "slide_stop", "cover_burst", "collapse", "kill_strike"
        };

        private static readonly HashSet<string> Varied = new HashSet<string> { "brain_wave", "fork_split" };

        private const int VoiceCount = 14;
        private const float Volume = 0.8f;

        private static SkillMedia _instance;
        private readonly AudioSource[] _voices = new AudioSource[VoiceCount];
        private readonly bool[] _cut = new bool[VoiceCount];
        private int _next;

        /// <summary>所有要讀的音檔路徑（測試檢查用）。</summary>
        public static IEnumerable<string> SoundPaths
        {
            get
            {
                foreach (Sound sound in SoundFiles.Values)
                {
                    yield return sound.Path;
                }
            }
        }

        /// <summary>所有對應的圖片名稱（測試檢查用）。</summary>
        public static IEnumerable<string> PictureKeys
        {
            get { return SpriteFiles.Values; }
        }

        public static Sprite Picture(string key)
        {
            string file;
            return SpriteFiles.TryGetValue(key, out file) ? SkillFx.Picture(file) : null;
        }

        /// <summary>立刻從頭播放。</summary>
        public static void Play(string key, Sfx fallback)
        {
            Begin(key, fallback, null);
        }

        /// <summary>讓音檔的重點時間剛好落在 lead 秒後；預告比音檔短時從中間開始，比較長時晚一點播。</summary>
        public static void Cue(string key, Sfx fallback, float lead)
        {
            Begin(key, fallback, lead);
        }

        /// <summary>招式被中斷：停掉還在播的蓄力與長音效。</summary>
        public static void StopCues()
        {
            if (_instance == null)
            {
                return;
            }

            for (int i = 0; i < VoiceCount; i++)
            {
                if (_instance._cut[i])
                {
                    _instance._cut[i] = false;
                    _instance._voices[i].Stop();
                }
            }
        }

        internal static IEnumerator Preload()
        {
            foreach (Sound sound in SoundFiles.Values)
            {
                yield return Resources.LoadAsync<AudioClip>(sound.Path);
            }
        }

        private static void Begin(string key, Sfx fallback, float? lead)
        {
            if (Silent.Contains(key))
            {
                return;
            }

            Sound sound;
            AudioClip clip = SoundFiles.TryGetValue(key, out sound) ? Resources.Load<AudioClip>(sound.Path) : null;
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

            float mark = sound.Mark < 0f ? clip.length : sound.Mark;
            float offset = lead.HasValue ? mark - lead.Value : 0f;
            _instance.PlayClip(clip, offset, sound.Cut, Varied.Contains(key));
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

        private void PlayClip(AudioClip clip, float offset, bool cut, bool varied)
        {
            int index = _next;
            _next = (_next + 1) % _voices.Length;
            AudioSource voice = _voices[index];
            _cut[index] = cut;
            voice.volume = Volume * AudioManager.Gain(AudioManager.SfxVolume) * AudioManager.Gain(AudioManager.MasterVolume);
            voice.pitch = varied ? Random.Range(0.94f, 1.06f) : 1f;
            AudioManager.StartAt(voice, clip, offset);
        }
    }
}
