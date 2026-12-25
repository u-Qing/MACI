using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 環境音的混音。
    /// 1. 環境音整體壓低（五關一起），退到戰鬥音樂後面。
    /// 2. 戰鬥中（區域封鎖戰、Boss 戰）再降並加低通，像退到遠處，不和音樂旋律搶中頻；戰鬥結束後淡回。
    /// 掛在 _Systems（在 Bootstrap 的 EnsureComponent 清單加一行）。
    /// 不修改 AmbiencePlayer：自動找到環境音的 AudioSource，在同一個物件加上 AmbienceGain 與 AudioLowPassFilter。
    /// Play 時可在 Inspector 直接調整數值，調好後把數字改成下面欄位的預設值。
    /// </summary>
    [DisallowMultipleComponent]
    public class AmbienceMix : MonoBehaviour
    {
        public static AmbienceMix Instance { get; private set; }

        [Header("音量（dB）")]
        [Tooltip("環境音整體，五關一起。0 = 原本音量")]
        [Range(-24f, 0f)] public float baseDb = -6f;
        [Tooltip("戰鬥中再降多少")]
        [Range(-24f, 0f)] public float combatDuckDb = -6f;

        [Header("戰鬥中低通")]
        [Tooltip("戰鬥中的低通截止頻率；戰鬥間為 22000 Hz（等於不濾）")]
        [Range(300f, 22000f)] public float combatCutoffHz = 1500f;

        [Header("切換時間（秒）")]
        [Min(0f)] public float enterCombatSeconds = 0.4f;
        [Min(0f)] public float leaveCombatSeconds = 1.5f;

        [Header("尋找環境音")]
        [Tooltip("播放環境音的元件類別名稱")]
        public string playerTypeName = "AmbiencePlayer";
        [Tooltip("音檔名稱開頭；用來從多個 AudioSource 裡挑出環境音")]
        public string clipNamePrefix = "amb_";

        const float CalmCutoffHz = 22000f;
        const float SearchInterval = 0.2f;
        const float RejectedRetry = 5f;
        const float DbPerSecond = 24f;

        AudioSource source;
        AmbienceGain gain;
        AudioLowPassFilter lowPass;
        float combatMix;      // 0 = 戰鬥間，1 = 戰鬥中
        float appliedDb;
        float searchTimer;
        bool warned;

        /// <summary>目前是否判定為戰鬥中。</summary>
        public bool InCombat { get; private set; }

        /// <summary>目前接管的環境音 AudioSource；沒有時為 null。</summary>
        public AudioSource Source { get { return source; } }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (source == null)
            {
                gain = null;
                lowPass = null;
                searchTimer -= dt;
                if (searchTimer > 0f) return;
                searchTimer = SearchInterval;
                if (!TryAttach()) return;
            }

            InCombat = DetectCombat();
            float goal = InCombat ? 1f : 0f;
            float seconds = InCombat ? enterCombatSeconds : leaveCombatSeconds;
            combatMix = seconds <= 0f ? goal : Mathf.MoveTowards(combatMix, goal, dt / seconds);

            float wantDb = baseDb + combatDuckDb * combatMix;
            appliedDb = Mathf.MoveTowards(appliedDb, wantDb, DbPerSecond * dt);
            gain.Target = Mathf.Pow(10f, appliedDb / 20f);
            lowPass.cutoffFrequency = CutoffFor(combatMix);
        }

        float CutoffFor(float mix)
        {
            float logCalm = Mathf.Log(CalmCutoffHz);
            float logCombat = Mathf.Log(Mathf.Clamp(combatCutoffHz, 10f, CalmCutoffHz));
            return Mathf.Exp(Mathf.Lerp(logCalm, logCombat, mix));
        }

        bool TryAttach()
        {
            // 只在關卡中尋找；主選單等畫面沒有環境音
            if (LevelManager.Instance == null) return false;

            AudioSource found = FindAmbienceSource();
            if (found == null) return false;

            // 同一個物件上若還有其他 AudioSource（例如音樂），濾波器會一起作用，所以不接管
            if (found.GetComponents<AudioSource>().Length != 1)
            {
                if (!warned)
                {
                    Debug.LogWarning("[AmbienceMix] 環境音的物件上還有其他 AudioSource，為了不影響音樂而不接管。請把環境音的 AudioSource 放到獨立的子物件。");
                    warned = true;
                }
                searchTimer = RejectedRetry;
                return false;
            }

            source = found;
            gain = found.GetComponent<AmbienceGain>();
            if (gain == null) gain = found.gameObject.AddComponent<AmbienceGain>();
            lowPass = found.GetComponent<AudioLowPassFilter>();
            if (lowPass == null) lowPass = found.gameObject.AddComponent<AudioLowPassFilter>();
            lowPass.lowpassResonanceQ = 1f;

            // 從原本的音量（0 dB）平順地降到目標，避免剛接管時音量突然跳動
            combatMix = DetectCombat() ? 1f : 0f;
            appliedDb = 0f;
            gain.Target = 1f;
            lowPass.cutoffFrequency = CutoffFor(combatMix);
            return true;
        }

        AudioSource FindAmbienceSource()
        {
            MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour b = all[i];
                if (b == null || b.GetType().Name != playerTypeName) continue;
                AudioSource pick = PickAmbience(b.GetComponentsInChildren<AudioSource>(true), true);
                if (pick != null) return pick;
            }

            return PickAmbience(FindObjectsByType<AudioSource>(FindObjectsSortMode.None), false);
        }

        AudioSource PickAmbience(AudioSource[] sources, bool allowSingle)
        {
            if (sources == null || sources.Length == 0) return null;

            if (!string.IsNullOrEmpty(clipNamePrefix))
            {
                for (int i = 0; i < sources.Length; i++)
                {
                    AudioSource s = sources[i];
                    if (s == null || !s.loop || s.clip == null) continue;
                    if (s.clip.name.StartsWith(clipNamePrefix, System.StringComparison.OrdinalIgnoreCase)) return s;
                }
            }

            if (allowSingle && sources.Length == 1 && sources[0] != null) return sources[0];
            return null;
        }

        static bool DetectCombat()
        {
            BossController boss = BossController.Current;
            if (boss != null && boss.IsActivated && boss.IsAlive) return true;

            LevelManager level = LevelManager.Instance;
            if (level == null || level.Ended) return false;

            Sector sector = level.CurrentSector;
            return sector != null && sector.State == Sector.Phase.Running;
        }
    }
}
