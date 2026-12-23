#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// TC-BRK-01、03、04、06、07 量測工具（只在編輯器有作用，不會進建置版）。Play 中從選單 CyberInvasion/工具 執行：
    /// - Boss 部位量測：身體 20 發 → 左部位 → 觀察 30 秒 → 右部位 → 觀察 30 秒，回報扣血、硬直時間與出過的招式。
    /// - Boss 只打身體：不碰部位，打到總 HP 0。
    /// 子彈是真正的玩家子彈（傷害 12，等於已解鎖能量加速），由工具在目標上方發射；玩家每幀補滿 HP。
    /// 第一個部位破壞後 0.15 秒會暫停編輯器，方便截圖看特效（TC-BRK-02）。
    /// 停止 Play 後會把 save.json 還原成執行前的內容。
    /// </summary>
    public class BossProbe : MonoBehaviour
    {
        private const int Damage = 12;
        private const float FireInterval = 0.12f;
        private const float ObserveSeconds = 30f;

        private static string _savePath;
        private static string _saveText;

        private readonly List<string> _attacks = new List<string>();
        private BossController _boss;
        private Projectile _bulletPrefab;
        private bool _bodyOnly;
        private int _step;
        private int _shots;
        private float _fireTimer;
        private float _observe;
        private float _pauseTimer = -1f;
        private string _lastAttack = string.Empty;

        private int _bossHp;
        private int[] _partHp;
        private int _mismatch;
        private int _partHits;
        private int _bodyHits;
        private int _staggerOnBody;

        private bool _staggering;
        private float _staggerTime;
        private Vector2 _staggerStart;
        private float _staggerMove;
        private bool _staggerAttacked;

        [MenuItem("CyberInvasion/工具/Boss 部位量測（TC-BRK，Play 中執行）")]
        private static void RunParts()
        {
            Run(false);
        }

        [MenuItem("CyberInvasion/工具/Boss 只打身體（TC-BRK-04，Play 中執行）")]
        private static void RunBody()
        {
            Run(true);
        }

        private static void Run(bool bodyOnly)
        {
            LevelManager level = LevelManager.Instance;
            if (!Application.isPlaying || level == null || level.Boss == null || PlayerController.Instance == null)
            {
                Debug.LogWarning("[BossProbe] 請在有 Boss 的關卡場景按 Play 後執行");
                return;
            }

            ProtectSave();
            foreach (Sector sector in FindObjectsByType<Sector>(FindObjectsSortMode.None))
            {
                if (sector.Type == SectorType.Boss)
                {
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    typeof(LevelManager).GetField("debugStartSector", flags).SetValue(level, sector.Index);
                    typeof(LevelManager).GetMethod("ApplyDebugStart", flags).Invoke(level, null);
                    // 有些關卡的入口在觸發區外，直接站進去
                    PlayerController.Instance.Teleport(sector.GetComponent<Collider2D>().bounds.center + Vector3.left * 6f);
                }
            }

            var probe = new GameObject("BossProbe").AddComponent<BossProbe>();
            probe._bodyOnly = bodyOnly;
            Debug.Log("[BossProbe] 開始：" + (bodyOnly ? "只打身體" : "部位量測"));
        }

        /// <summary>量測會通關並存檔，所以先記下存檔，回到編輯模式時還原。</summary>
        private static void ProtectSave()
        {
            SaveSystem save = SaveSystem.Instance;
            if (_savePath != null || save == null)
            {
                return;
            }

            _savePath = save.SavePath;
            _saveText = File.Exists(_savePath) ? File.ReadAllText(_savePath) : null;
            EditorApplication.playModeStateChanged += RestoreSave;
        }

        private static void RestoreSave(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            EditorApplication.playModeStateChanged -= RestoreSave;
            if (_saveText != null)
            {
                File.WriteAllText(_savePath, _saveText);
            }
            else if (File.Exists(_savePath))
            {
                File.Delete(_savePath);
            }

            Debug.Log("[BossProbe] 已還原執行前的存檔");
            _savePath = null;
            _saveText = null;
        }

        private void Start()
        {
            _boss = LevelManager.Instance.Boss;
            _bulletPrefab = (Projectile)typeof(PlayerController)
                .GetField("bulletPrefab", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(PlayerController.Instance);
            Snapshot();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_boss == null)
            {
                return;
            }

            // 通關後 timeScale 為 0，所以在檢查 dt 之前處理
            if (!_boss.IsAlive)
            {
                CheckDamage();
                Debug.Log(string.Format("[BossProbe] Boss 死亡：總 HP {0}，身體命中 {1}，部位命中 {2}，破壞部位 {3}",
                    _boss.Hp, _bodyHits, _partHits, _boss.PartsBroken));
                Destroy(gameObject);
                return;
            }

            if (dt <= 0f)
            {
                return;
            }

            PlayerController.Instance.Heal(999);
            CheckDamage();
            TrackAttacks();
            TrackStagger(dt);

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= dt;
                if (_pauseTimer <= 0f && !SessionState.GetBool("CyberInvasion.Quiet", false))
                {
                    EditorApplication.isPaused = true; // 停下來看破壞特效；自動測試時不停
                }
            }

            if (!_boss.IsActivated)
            {
                return;
            }

            if (_bodyOnly)
            {
                Fire(dt, _boss.transform.position);
                return;
            }

            RunSteps(dt);
        }

        private void RunSteps(float dt)
        {
            switch (_step)
            {
                case 0:
                    if (_shots < 20)
                    {
                        Fire(dt, _boss.transform.position);
                    }
                    else if (_bodyHits >= 20)
                    {
                        Debug.Log(string.Format("[BossProbe] BRK-03：身體命中 {0} 發，總 HP {1}，期間硬直 {2} 次（應為 0）",
                            _bodyHits, _boss.Hp, _staggerOnBody));
                        _step = 1;
                    }

                    break;
                case 1:
                case 3:
                    BodyPart part = _boss.Parts[_step == 1 ? 0 : 1];
                    if (!part.IsBroken)
                    {
                        Fire(dt, part.transform.position);
                        break;
                    }

                    Debug.Log(string.Format("[BossProbe] BRK-01：「{0}」破壞，部位命中累計 {1} 發，兩邊扣血不同的有 {2} 發（應為 0），總 HP {3}",
                        part.DisplayName, _partHits, _mismatch, _boss.Hp));
                    if (_step == 1)
                    {
                        _pauseTimer = 0.15f;
                    }

                    _attacks.Clear();
                    _observe = 0f;
                    _step++;
                    break;
                case 2:
                case 4:
                    _observe += dt;
                    if (_observe >= ObserveSeconds)
                    {
                        Debug.Log("[BossProbe] BRK-07：破壞 " + _boss.PartsBroken + " 個部位後 30 秒的招式：" + Summary());
                        _step++;
                        if (_step == 5)
                        {
                            Debug.Log("[BossProbe] 部位量測結束");
                            Destroy(gameObject);
                        }
                    }

                    break;
            }
        }

        private void Fire(float dt, Vector2 target)
        {
            _fireTimer -= dt;
            if (_fireTimer > 0f)
            {
                return;
            }

            _fireTimer = FireInterval;
            _shots++;
            Projectile bullet = Instantiate(_bulletPrefab);
            bullet.Launch(target + Vector2.up * 2.5f, Vector2.down, 18f, Damage, 0.7f,
                PlayerController.Instance.transform, b => Destroy(b.gameObject));
        }

        private void Snapshot()
        {
            _bossHp = _boss.Hp;
            _partHp = new int[_boss.Parts.Count];
            for (int i = 0; i < _partHp.Length; i++)
            {
                _partHp[i] = _boss.Parts[i].Hp;
            }
        }

        private void CheckDamage()
        {
            int total = _bossHp - _boss.Hp;
            int part = 0;
            for (int i = 0; i < _partHp.Length; i++)
            {
                part += _partHp[i] - _boss.Parts[i].Hp;
            }

            if (total == 0 && part == 0)
            {
                return;
            }

            if (part > 0)
            {
                _partHits++;
                if (part != total)
                {
                    _mismatch++;
                    Debug.LogWarning("[BossProbe] 部位扣 " + part + "，總 HP 扣 " + total);
                }
            }
            else
            {
                _bodyHits++;
                if (_boss.StateName == "Stagger")
                {
                    _staggerOnBody++;
                }
            }

            Snapshot();
        }

        private void TrackAttacks()
        {
            string id = _boss.CurrentAttackId;
            if (id != _lastAttack && id.Length > 0)
            {
                _attacks.Add(id);
            }

            _lastAttack = id;
        }

        private void TrackStagger(float dt)
        {
            Vector2 position = _boss.transform.position;
            bool now = _boss.StateName == "Stagger";
            if (now && !_staggering)
            {
                _staggerTime = 0f;
                _staggerStart = position;
                _staggerMove = 0f;
                _staggerAttacked = false;
            }
            else if (_staggering)
            {
                _staggerTime += dt;
                _staggerMove = Mathf.Max(_staggerMove, Vector2.Distance(position, _staggerStart));
                _staggerAttacked |= now && _boss.CurrentAttackId.Length > 0;
                if (!now)
                {
                    Debug.Log(string.Format("[BossProbe] BRK-06：硬直 {0:F2} 秒，移動 {1:F2} 單位，期間{2}出招，之後狀態 {3}",
                        _staggerTime, _staggerMove, _staggerAttacked ? "有" : "沒有", _boss.StateName));
                }
            }

            _staggering = now;
        }

        private string Summary()
        {
            var counts = new SortedDictionary<string, int>();
            foreach (string id in _attacks)
            {
                int count;
                counts.TryGetValue(id, out count);
                counts[id] = count + 1;
            }

            var parts = new List<string>();
            foreach (KeyValuePair<string, int> pair in counts)
            {
                parts.Add(pair.Key + " ×" + pair.Value);
            }

            return parts.Count > 0 ? string.Join("、", parts) : "無";
        }
    }
}
#endif
