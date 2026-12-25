using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 音樂與音效（FR-7、SDD §3.12），掛在 _Systems。
    /// - BGM：選單、戰鬥、Boss、Boss 血量低於 50%（TC-AUD-02），切換時淡入淡出；暫停與結算時轉小聲。
    /// - SFX：訂閱現有事件或觀察狀態變化來播放，不需要改其他類別；同一音效有最短間隔，避免疊在一起太大聲。
    /// - 音量：滑桿值（0–1）經 Gain 換算成振幅再設給 AudioSource.volume，聽起來和滑桿成正比，0 時無聲
    ///   （FR-7.3、TC-AUD-01），不需要 AudioMixer 資產。
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int Voices = 20;
        private const float BossPhase2Ratio = 0.5f;

        [Tooltip("順序同 MusicTrack：選單、戰鬥、Boss、Boss 第二階段。")]
        [SerializeField] private AudioClip[] musicClips = new AudioClip[0];
        [Tooltip("順序同 Sfx。")]
        [SerializeField] private AudioClip[] sfxClips = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
        [SerializeField, Min(0.05f)] private float crossFade = 0.8f;
        [SerializeField, Min(0f)] private float minInterval = 0.05f;

        /// <summary>從 Resources 讀取的音效（場景用 Sfx，怪物與 Boss 用 EnemySfx）。</summary>
        private struct ExtraSound
        {
            public readonly string File;
            public readonly Sfx? Fallback; // 沒有音檔時代替；null = 不出聲
            public readonly float Interval; // 最短間隔，很多怪物同時開火時才不會太吵
            public readonly bool Varies; // 每次音高略有不同

            public ExtraSound(string file, Sfx? fallback, float interval, bool varies)
            {
                File = file;
                Fallback = fallback;
                Interval = interval;
                Varies = varies;
            }
        }

        // 第一個對應 Sfx.Blackout，順序要和 Sfx 相同（AudioTests 檢查數量與檔案）
        private static readonly ExtraSound[] ExtraSounds =
        {
            new ExtraSound("Sfx/sfx_blackout", Sfx.Gate, 0.05f, false), // Blackout
            new ExtraSound("Sfx/sfx_power_on", Sfx.Shield, 0.05f, false), // PowerOn
            new ExtraSound("Sfx/sfx_buy", Sfx.SkillUnlock, 0.05f, false), // Buy
            new ExtraSound("Sfx/sfx_equip", Sfx.SkillUnlock, 0.05f, false), // Equip
            new ExtraSound("Sfx/sfx_perfect_dodge", Sfx.Overload, 0.05f, false), // PerfectDodge
            new ExtraSound("Sfx/sfx_perk_open", Sfx.Shield, 0.05f, false), // PerkOpen
            new ExtraSound("Sfx/sfx_perk_pick", Sfx.SkillUnlock, 0.05f, false), // PerkPick
            new ExtraSound("Sfx/sfx_guardian", Sfx.Gate, 0.05f, false), // Guardian
            new ExtraSound("Sfx/sfx_route_open", Sfx.Gate, 0.05f, false), // RouteOpen
            new ExtraSound("Sfx/sfx_portal", Sfx.Shockwave, 0.05f, false), // Portal
            new ExtraSound("Sfx/sfx_streak", Sfx.Pickup, 0.05f, false), // Streak
            new ExtraSound("Sfx/sfx_mission", Sfx.Achievement, 0.05f, false), // Mission
            new ExtraSound("Sfx/sfx_record", Sfx.Achievement, 0.05f, false), // Record
            new ExtraSound("EnemySfx/enemy_shoot", null, 0.09f, true), // EnemyShoot
            new ExtraSound("EnemySfx/enemy_snipe", null, 0.09f, true), // SniperShoot
            new ExtraSound("EnemySfx/enemy_windup", null, 0.2f, false), // EnemyCharge
            new ExtraSound("EnemySfx/enemy_lunge", null, 0.12f, true), // EnemyDash
            new ExtraSound("EnemySfx/enemy_beam_charge", null, 0.2f, false), // BeamCharge
            new ExtraSound("EnemySfx/enemy_beam_fire", null, 0.05f, false), // BeamFire
            new ExtraSound("EnemySfx/enemy_bind", null, 0.05f, false), // BindHit
            new ExtraSound("EnemySfx/enemy_trap", null, 0.25f, false), // TrapPlace
            new ExtraSound("Sfx/sfx_trap_hit", null, 0.05f, false), // TrapHit
            new ExtraSound("EnemySfx/enemy_zone", null, 0.6f, false), // FieldPlace
            new ExtraSound("EnemySfx/enemy_reveal", null, 0.4f, false), // Stealth
            new ExtraSound("Sfx/sfx_decoy", null, 0.3f, false), // Decoy
            new ExtraSound("EnemySfx/enemy_split", null, 0.15f, true), // Split
            new ExtraSound("EnemySfx/enemy_blink", Sfx.Dodge, 0.15f, false), // Blink
            new ExtraSound("EnemySfx/enemy_escalate", Sfx.Overload, 0.05f, false), // Escalate
            new ExtraSound("EnemySfx/enemy_fuse", null, 0.3f, false), // Fuse
            new ExtraSound("EnemySfx/enemy_explode", Sfx.PartBreak, 0.08f, true), // Explode
            new ExtraSound("Sfx/sfx_shield_hit", null, 0.07f, true), // ShieldHit
            new ExtraSound("Sfx/sfx_shield_up", Sfx.Shield, 0.05f, false), // ShieldUp
            new ExtraSound("Sfx/sfx_shield_break", Sfx.PartBreak, 0.05f, false), // ShieldBreak
            new ExtraSound("Sfx/sfx_jam", null, 0.3f, false), // Jam
            new ExtraSound("EnemySfx/boss_charge", null, 0.05f, false), // BossCharge
            new ExtraSound("EnemySfx/boss_shot", null, 0.08f, true), // BossShoot
            new ExtraSound("EnemySfx/boss_radial", null, 0.14f, false), // BossBurst
            new ExtraSound("EnemySfx/boss_phase2", null, 0.05f, false), // BossPhase
            new ExtraSound("EnemySfx/boss_summon", null, 0.5f, false), // Summon
            new ExtraSound("Sfx/sfx_car", null, 3f, false), // Car
            new ExtraSound("Sfx/sfx_denied", null, 0.1f, false), // Denied
            new ExtraSound("Sfx/sfx_step", Sfx.Click, 0.05f, false), // Step
            new ExtraSound("Sfx/sfx_gate_close", Sfx.Gate, 0.05f, false), // GateClose
            new ExtraSound("Sfx/sfx_gate_open", Sfx.Gate, 0.05f, false), // GateOpen
            new ExtraSound("EnemySfx/boss_spread", Sfx.BossShoot, 0.08f, false), // BossSpread
            new ExtraSound("EnemySfx/boss_spiral", Sfx.BossShoot, 0.08f, false), // BossSpiral
            new ExtraSound("EnemySfx/enemy_bomb_tick", null, 0.2f, false), // BombTick
        };

        private readonly AudioClip[] _extraClips = new AudioClip[ExtraSounds.Length];
        private readonly AudioSource[] _music = new AudioSource[2];
        private readonly float[] _weight = new float[2];
        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private readonly System.Collections.Generic.Dictionary<string, AudioClip> _heroClips = new System.Collections.Generic.Dictionary<string, AudioClip>();
        private readonly System.Collections.Generic.Dictionary<string, float> _heroPlayed = new System.Collections.Generic.Dictionary<string, float>();
        private float[] _lastPlayed = new float[0];
        private readonly int[] _cues = new int[Voices];
        private int _serial;
        private int _nextVoice;
        private int _activeMusic;
        private bool _hasTrack;
        private float _duck = 1f;

        private bool _subscribed;
        private int _lastRunCores;
        private int _lastUnlocked;
        private bool _wasDodging;
        private PlayerController _player;
        private BossController _boss;
        private bool _bossWasAlive;

        public static AudioManager Instance { get; private set; }

        /// <summary>實際播放一個音效時觸發（TC-AUD-02 自動測試記錄用）。</summary>
        public static event System.Action<Sfx> SfxPlayed;

        public MusicTrack CurrentTrack { get; private set; }

        /// <summary>主音量 0–1，來自存檔設定。</summary>
        public static float MasterVolume
        {
            get
            {
                SaveSystem save = SaveSystem.Instance;
                if (save == null || save.Data == null || save.Data.settings == null)
                {
                    return 0.8f;
                }

                return Mathf.Clamp01(save.Data.settings.masterVolume);
            }
        }

        /// <summary>設定畫面的音樂音量（FR-7.4），會再乘上主音量。</summary>
        public static float MusicVolume
        {
            get
            {
                SettingsData settings = CurrentSettings;
                return settings != null ? Mathf.Clamp01(settings.musicVolume) : 1f;
            }
        }

        /// <summary>設定畫面的音效音量（FR-7.4），會再乘上主音量。</summary>
        public static float SfxVolume
        {
            get
            {
                SettingsData settings = CurrentSettings;
                return settings != null ? Mathf.Clamp01(settings.sfxVolume) : 1f;
            }
        }

        private static SettingsData CurrentSettings
        {
            get
            {
                SaveSystem save = SaveSystem.Instance;
                return save != null && save.Data != null ? save.Data.settings : null;
            }
        }

        /// <summary>滑桿值換算成振幅。響度約和振幅的 0.6 次方成正比，取倒數次方後，拉到一半聽起來就是一半（FR-7.3）。</summary>
        public static float Gain(float value)
        {
            return Mathf.Pow(Mathf.Clamp01(value), 1f / 0.6f);
        }

        /// <summary>依遊戲狀態決定要放哪首（純函式，方便測試）。</summary>
        public static MusicTrack SelectTrack(GameState state, bool bossFighting, float bossHpRatio, MusicTrack current)
        {
            switch (state)
            {
                case GameState.Gameplay:
                case GameState.Pause:
                case GameState.Upgrade:
                    if (!bossFighting)
                    {
                        return MusicTrack.Battle;
                    }

                    return bossHpRatio < BossPhase2Ratio ? MusicTrack.BossPhase2 : MusicTrack.Boss;
                case GameState.Victory:
                case GameState.GameOver:
                    return current; // 結算時維持原曲並轉小聲
                default:
                    return MusicTrack.Menu;
            }
        }

        /// <summary>Resources 裡的路徑；內建音效（sfxClips）回傳 null。</summary>
        public static string ResourcePath(Sfx sound)
        {
            int extra = (int)sound - (int)Sfx.Blackout;
            return extra >= 0 && extra < ExtraSounds.Length ? ExtraSounds[extra].File : null;
        }

        /// <summary>暫停、結算時把音樂轉小。</summary>
        public static float DuckFor(GameState state)
        {
            switch (state)
            {
                case GameState.Pause:
                case GameState.Upgrade:
                    return 0.4f;
                case GameState.Victory:
                case GameState.GameOver:
                    return 0.2f;
                default:
                    return 1f;
            }
        }

        public static void PlaySfx(Sfx sound)
        {
            if (Instance != null)
            {
                Instance.Play(sound);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            for (int i = 0; i < _music.Length; i++)
            {
                _music[i] = CreateSource(true);
            }

            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i] = CreateSource(false);
            }

            _lastPlayed = new float[(int)Sfx.Blackout + ExtraSounds.Length];
            for (int i = 0; i < ExtraSounds.Length; i++)
            {
                _extraClips[i] = Resources.Load<AudioClip>(ExtraSounds[i].File);
            }

            for (int i = 0; i < _lastPlayed.Length; i++)
            {
                _lastPlayed[i] = -10f;
            }

            gameObject.AddComponent<AmbiencePlayer>();
        }

        private AudioSource CreateSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        private void OnEnable()
        {
            CombatSystem.DamageApplied += HandleDamage;
            CombatSystem.PlayerDamaged += HandlePlayerDamaged;
            PlayerSkillController.Casted += HandleCast;
        }

        private void OnDisable()
        {
            CombatSystem.DamageApplied -= HandleDamage;
            CombatSystem.PlayerDamaged -= HandlePlayerDamaged;
            PlayerSkillController.Casted -= HandleCast;
        }

        private void Start()
        {
            // 其他系統的 Instance 在 Awake 建立，所以在 Start 訂閱。
            if (Instance != this)
            {
                return;
            }

            _subscribed = true;
            _lastUnlocked = CountUnlocked();
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged += HandleState;
            }

            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.CoresChanged += HandleCores;
            }

            if (SkillSystem.Instance != null)
            {
                SkillSystem.Instance.SkillsChanged += HandleSkills;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (!_subscribed)
            {
                return;
            }

            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleState;
            }

            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.CoresChanged -= HandleCores;
            }

            if (SkillSystem.Instance != null)
            {
                SkillSystem.Instance.SkillsChanged -= HandleSkills;
            }
        }

        private void Update()
        {
            WatchPlayer();
            WatchBoss();
            UpdateMusic(Time.unscaledDeltaTime);
        }

        // ---------------- 音效 ----------------

        public void Play(Sfx sound)
        {
            int index = (int)sound;
            AudioClip clip = ClipOf(sound);
            if (clip == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now - _lastPlayed[index] < IntervalOf(sound) || !PlayClip(clip, VariesPitch(sound)))
            {
                return;
            }

            _lastPlayed[index] = now;
            if (SfxPlayed != null)
            {
                SfxPlayed(sound);
            }
        }

        /// <summary>播放角色音效 Resources/HeroSfx/{file}（FR-12）；沒有音檔時用 fallback 代替。</summary>
        public static void PlayHero(string file, Sfx fallback)
        {
            if (Instance != null)
            {
                Instance.PlayNamed(file, fallback);
            }
        }

        /// <summary>播放蓄力或倒數的音效，結尾對齊 lead 秒後；回傳編號，中途取消時交給 StopCue。沒有播放時為 0。</summary>
        public static int PlayEnding(Sfx sound, float lead)
        {
            return Instance != null ? Instance.PlayCue(sound, lead) : 0;
        }

        /// <summary>停掉 PlayEnding 的音效；已經播完、聲道換成別的聲音時不做事。</summary>
        public static void StopCue(int cue)
        {
            if (Instance == null || cue <= 0)
            {
                return;
            }

            int voice = cue % Voices;
            if (Instance._cues[voice] == cue)
            {
                Instance._cues[voice] = 0;
                Instance._voices[voice].Stop();
            }
        }

        /// <summary>從 offset 秒開始播；負數表示晚幾秒再播。</summary>
        public static void StartAt(AudioSource voice, AudioClip clip, float offset)
        {
            voice.Stop();
            voice.clip = clip;
            if (offset < 0f)
            {
                voice.time = 0f;
                voice.PlayDelayed(-offset);
                return;
            }

            voice.time = Mathf.Min(offset, Mathf.Max(0f, clip.length - 0.02f));
            voice.Play();
        }

        private int PlayCue(Sfx sound, float lead)
        {
            AudioClip clip = ClipOf(sound);
            float now = Time.unscaledTime;
            if (clip == null || now - _lastPlayed[(int)sound] < IntervalOf(sound) || !PlayClip(clip, false, clip.length - lead))
            {
                return 0;
            }

            _lastPlayed[(int)sound] = now;
            if (SfxPlayed != null)
            {
                SfxPlayed(sound);
            }

            int voice = (_nextVoice + Voices - 1) % Voices;
            _serial++;
            _cues[voice] = _serial * Voices + voice;
            return _cues[voice];
        }

        private void PlayNamed(string file, Sfx fallback)
        {
            AudioClip clip;
            if (!_heroClips.TryGetValue(file, out clip))
            {
                clip = Resources.Load<AudioClip>("HeroSfx/" + file);
                _heroClips[file] = clip;
            }

            if (clip == null)
            {
                Play(fallback);
                return;
            }

            float last;
            float now = Time.unscaledTime;
            if ((!_heroPlayed.TryGetValue(file, out last) || now - last >= minInterval) && PlayClip(clip, true))
            {
                _heroPlayed[file] = now;
            }
        }

        /// <summary>用下一個聲道播放；音量是 0 時不播，回傳 false。</summary>
        private bool PlayClip(AudioClip clip, bool varyPitch, float offset = 0f)
        {
            float volume = sfxVolume * Gain(SfxVolume) * Gain(MasterVolume);
            if (volume <= 0f)
            {
                return false;
            }

            AudioSource voice = _voices[_nextVoice];
            _cues[_nextVoice] = 0;
            _nextVoice = (_nextVoice + 1) % _voices.Length;
            voice.volume = volume;
            voice.pitch = varyPitch ? UnityEngine.Random.Range(0.94f, 1.06f) : 1f;
            StartAt(voice, clip, offset);
            return true;
        }

        private AudioClip ClipOf(Sfx sound)
        {
            int extra = (int)sound - (int)Sfx.Blackout;
            if (extra >= 0 && extra < _extraClips.Length)
            {
                Sfx? fallback = ExtraSounds[extra].Fallback;
                return _extraClips[extra] != null || !fallback.HasValue ? _extraClips[extra] : ClipOf(fallback.Value);
            }

            int index = (int)sound;
            return index >= 0 && index < sfxClips.Length ? sfxClips[index] : null;
        }

        private float IntervalOf(Sfx sound)
        {
            int extra = (int)sound - (int)Sfx.Blackout;
            return extra >= 0 && extra < ExtraSounds.Length ? Mathf.Max(minInterval, ExtraSounds[extra].Interval) : minInterval;
        }

        private static bool VariesPitch(Sfx sound)
        {
            int extra = (int)sound - (int)Sfx.Blackout;
            if (extra >= 0 && extra < ExtraSounds.Length)
            {
                return ExtraSounds[extra].Varies;
            }

            return sound == Sfx.Shoot || sound == Sfx.Hit || sound == Sfx.EnemyDie || sound == Sfx.Pickup;
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            if (!(target is PlayerController))
            {
                Play(Sfx.Hit);
            }
        }

        private void HandlePlayerDamaged(int amount)
        {
            Play(Sfx.PlayerHurt);
        }

        private void HandleCast(int slot)
        {
            if (PlayerController.Instance != null && PlayerController.Instance.Kit != null)
            {
                return; // 角色自己的 Q、E、R 由 PlayerKit 播放
            }

            Play(slot == 0 ? Sfx.Shockwave : (slot == 1 ? Sfx.Shield : Sfx.Overload));
        }

        private void HandleState(GameState state)
        {
            if (state == GameState.Victory)
            {
                Play(Sfx.Victory);
            }
            else if (state == GameState.GameOver)
            {
                Play(Sfx.Defeat);
            }
        }

        private void HandleCores(int held, int run)
        {
            if (run > _lastRunCores)
            {
                Play(Sfx.Pickup);
            }

            _lastRunCores = run;
        }

        private void HandleSkills()
        {
            int unlocked = CountUnlocked();
            if (unlocked > _lastUnlocked)
            {
                Play(Sfx.SkillUnlock);
            }

            _lastUnlocked = unlocked;
        }

        private static int CountUnlocked()
        {
            SkillSystem system = SkillSystem.Instance;
            return system != null ? system.UnlockedCount : 0;
        }

        /// <summary>閃避沒有事件，所以觀察狀態的變化。</summary>
        private void WatchPlayer()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                _player = null;
                return;
            }

            if (player != _player)
            {
                _player = player;
                _wasDodging = false;
            }

            bool dodging = player.StateName == "Dodge";
            if (dodging && !_wasDodging)
            {
                Play(Sfx.Dodge);
            }

            _wasDodging = dodging;
        }

        private void WatchBoss()
        {
            BossController boss = BossController.Current;
            if (boss == null)
            {
                _boss = null;
                _bossWasAlive = false;
                return;
            }

            if (boss != _boss)
            {
                _boss = boss;
                _bossWasAlive = boss.IsAlive;
            }

            if (_bossWasAlive && !boss.IsAlive)
            {
                Play(Sfx.BossDie);
            }

            _bossWasAlive = boss.IsAlive;
        }

        // ---------------- 音樂 ----------------

        private void UpdateMusic(float dt)
        {
            GameState state = GameStateManager.Instance != null ? GameStateManager.Instance.State : GameState.MainMenu;
            bool fighting = _boss != null && _boss.IsActivated && _boss.IsAlive;
            float ratio = fighting && !_boss.IsGuardian && _boss.MaxHp > 0 ? (float)_boss.Hp / _boss.MaxHp : 1f;
            bool bossJustDied = state == GameState.Gameplay && _boss != null && !_boss.IsAlive;

            // Boss 死亡到結算之間維持原曲，不要切回戰鬥曲。
            MusicTrack wanted = bossJustDied && _hasTrack ? CurrentTrack : SelectTrack(state, fighting, ratio, CurrentTrack);
            if (!_hasTrack || wanted != CurrentTrack)
            {
                SwitchTo(wanted);
            }

            _duck = Mathf.MoveTowards(_duck, DuckFor(state), dt * 3f);
            float master = musicVolume * Gain(MusicVolume) * Gain(MasterVolume) * _duck;
            for (int i = 0; i < _music.Length; i++)
            {
                float target = i == _activeMusic ? 1f : 0f;
                _weight[i] = Mathf.MoveTowards(_weight[i], target, dt / crossFade);
                _music[i].volume = _weight[i] * master;
                if (target <= 0f && _weight[i] <= 0f && _music[i].isPlaying)
                {
                    _music[i].Stop();
                }
            }
        }

        private void SwitchTo(MusicTrack track)
        {
            CurrentTrack = track;
            _hasTrack = true;
            _activeMusic = 1 - _activeMusic;
            AudioSource source = _music[_activeMusic];
            int index = (int)track;
            source.Stop();
            source.clip = index < musicClips.Length ? musicClips[index] : null;
            if (source.clip != null)
            {
                source.Play();
            }
        }
    }
}
