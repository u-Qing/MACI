using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 除錯鍵（SDD §3.17、規格補充 B）。只在 Editor 與 Development Build 有效，正式版不作用。
    /// F9：觸發測試例外（TC-STB-02）
    /// F2：目標幀率依序切換 30 → 60 → 144 → 不限，並關閉垂直同步（TC-MOV-02、NFR-6）
    /// F10：對玩家造成 999 傷害（TC-FSM-02）
    /// F3：持有核心 +50 並存檔（測試技能樹解鎖，TC-SKL-01）
    /// F4：切換「所有技能可用」（不改存檔，只影響目前關卡的玩家，T18 測試用）
    /// F1：效能監看，於 T25 加入。
    /// 另外：同一方向按住 3 秒會自動回報位移，給 TC-MOV-01、02、03 比較方向、幀率、射擊時的速度。
    /// </summary>
    public class DebugTools : MonoBehaviour
    {
        private static readonly int[] FrameRates = { 30, 60, 144, -1 };
        private const float ProbeSeconds = 3f;

        [SerializeField] private bool showOverlay = true;

        private int _frameRateIndex = -1;
        private string _message = string.Empty;
        private float _messageUntil;
        private float _smoothedFps;

        private bool _probing;
        private bool _probeReported;
        private Vector2 _probeDirection;
        private Vector2 _probeStart;
        private float _probeTime;

        public static DebugTools Instance { get; private set; }

        public static bool Enabled
        {
            get { return Debug.isDebugBuild; }
        }

        public string FrameRateLabel
        {
            get
            {
                if (_frameRateIndex < 0)
                {
                    return "預設";
                }

                int rate = FrameRates[_frameRateIndex];
                return rate < 0 ? "不限" : rate.ToString();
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
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!Enabled)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt > 0f)
            {
                _smoothedFps = _smoothedFps <= 0f ? 1f / dt : Mathf.Lerp(_smoothedFps, 1f / dt, 0.1f);
            }

            UpdateMoveProbe();

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F2))
            {
                CycleFrameRate();
            }

            if (Input.GetKeyDown(KeyCode.F10))
            {
                DamagePlayer(999);
            }

            if (Input.GetKeyDown(KeyCode.F3))
            {
                GrantCores(50);
            }

            if (Input.GetKeyDown(KeyCode.F4))
            {
                ToggleAllSkills();
            }

            // 放在最後：丟出例外後，這一幀的 Update 就不會往下執行
            if (Input.GetKeyDown(KeyCode.F9))
            {
                ThrowTestException();
            }
#endif
        }

        public void CycleFrameRate()
        {
            _frameRateIndex = (_frameRateIndex + 1) % FrameRates.Length;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRates[_frameRateIndex];
            Show("F2：目標幀率 = " + FrameRateLabel + "（垂直同步已關閉）");
        }

        public void DamagePlayer(int amount)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                Show("F10：場景中沒有玩家");
                return;
            }

            int dealt = CombatSystem.ApplyDamage(player, amount);
            if (dealt > 0)
            {
                Show("F10：對玩家造成 " + dealt + " 傷害，HP = " + player.Hp);
            }
            else
            {
                Show("F10：玩家目前無敵或已死亡，這次傷害為 0");
            }
        }

        public void GrantCores(int amount)
        {
            ResourceSystem resources = ResourceSystem.Instance;
            if (resources == null)
            {
                Show("F3：沒有 ResourceSystem（請從 _Systems 啟動）");
                return;
            }

            resources.GrantCores(amount);
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Save();
            }

            Show("F3：持有核心 +" + amount + " = " + resources.EnergyCores);
        }

        public void ToggleAllSkills()
        {
            PlayerController player = PlayerController.Instance;
            PlayerSkillController skills = player != null ? player.GetComponent<PlayerSkillController>() : null;
            if (skills == null)
            {
                Show("F4：場景中沒有玩家技能元件");
                return;
            }

            skills.DebugUnlockAll = !skills.DebugUnlockAll;
            skills.ApplyPassives();
            Show("F4：所有技能可用 = " + (skills.DebugUnlockAll ? "開" : "關"));
        }

        public void ThrowTestException()
        {
            throw new System.InvalidOperationException(
                "DebugTools F9：測試例外（TC-STB-02）。遊戲應繼續執行，並寫入 " + ErrorLogger.LogPath);
        }

        public void Show(string message)
        {
            _message = message;
            _messageUntil = Time.unscaledTime + 4f;
            Debug.Log("[Debug] " + message);
        }

        /// <summary>
        /// 移動量測（TC-MOV-01、02、03）：同一個方向持續按住 3 秒，回報位移（換算成剛好 3 秒）。
        /// 換方向、放開或閃避都會重新開始。
        /// </summary>
        private void UpdateMoveProbe()
        {
            PlayerController player = PlayerController.Instance;
            InputHandler input = InputHandler.Instance;
            if (player == null || input == null || Time.deltaTime <= 0f)
            {
                return;
            }

            Vector2 move = input.Move;
            bool valid = move.sqrMagnitude > 0.25f && player.IsAlive && player.StateName != "Dodge";
            if (!valid || (_probing && (move - _probeDirection).sqrMagnitude > 0.0001f))
            {
                _probing = false;
                if (!valid)
                {
                    return;
                }
            }

            Vector2 position = player.transform.position;
            if (!_probing)
            {
                _probing = true;
                _probeReported = false;
                _probeDirection = move;
                _probeStart = position;
                _probeTime = 0f;
                return;
            }

            _probeTime += Time.deltaTime;
            if (!_probeReported && _probeTime >= ProbeSeconds)
            {
                _probeReported = true;
                float distance = (position - _probeStart).magnitude;
                float perThreeSeconds = distance * ProbeSeconds / _probeTime;
                Show(string.Format(
                    "移動量測：方向 ({0:F2}, {1:F2})，3 秒位移 = {2:F2} 單位（實測 {3:F2}／{4:F2} 秒），目標幀率 {5}{6}",
                    _probeDirection.x, _probeDirection.y, perThreeSeconds, distance, _probeTime, FrameRateLabel,
                    player.StateName == "Attack" ? "，射擊中" : string.Empty));
            }
        }

        private void OnGUI()
        {
            if (!Enabled || !showOverlay ||
                (LevelManager.Instance != null && LevelManager.Instance.Ended))
            {
                return;
            }

            string text = string.Format("[Debug] F9 exception  F2 FPS ({0})  F10 999 dmg   FPS {1:F0}",
                FrameRateLabel, _smoothedFps);

            GameStateManager states = GameStateManager.Instance;
            if (states != null)
            {
                text += "   Game: " + states.State;
            }

            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                text += "   Player: " + player.StateName + "  HP " + player.Hp + "/" + player.MaxHp;
            }

            string second = string.Empty;
            RankSystem rank = RankSystem.Instance;
            if (rank != null && (rank.IsRunning || rank.ElapsedSeconds > 0f))
            {
                second += string.Format("Time {0:F1}s  Dmg {1}  Parts {2}", rank.ElapsedSeconds, rank.DamageTaken, rank.PartsBroken);
            }

            ResourceSystem resources = ResourceSystem.Instance;
            if (resources != null)
            {
                second += "   Cores " + resources.EnergyCores + " +" + resources.RunCores;
            }

            LevelManager level = LevelManager.Instance;
            if (level != null && level.CurrentSector != null)
            {
                Sector sector = level.CurrentSector;
                second += string.Format("   Sector {0} {1} wave {2}/{3} alive {4}", sector.Index, sector.State,
                    sector.CurrentWave, sector.WaveCount, sector.AliveCount);
            }

            BossController boss = BossController.Current;
            if (boss != null)
            {
                second += string.Format("   Boss {0} HP {1}/{2}", boss.StateName, boss.Hp, boss.MaxHp);
                foreach (BodyPart part in boss.Parts)
                {
                    second += string.Format("  [{0} {1}]", part.name, part.IsBroken ? "broken" : part.Hp.ToString());
                }

                if (!string.IsNullOrEmpty(boss.CurrentAttackId))
                {
                    second += "  atk " + boss.CurrentAttackId;
                }
            }

            if (second.Length > 0)
            {
                text += "\n" + second;
            }

            if (Time.unscaledTime < _messageUntil)
            {
                text += "\n" + _message;
            }

            GUI.Label(new Rect(10f, Screen.height - 74f, Screen.width - 20f, 70f), text);
        }
    }
}
