#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// TC-AIM-01、T05 量測工具（只在編輯器有作用，不會進建置版）。
    /// Play 中執行選單 CyberInvasion/工具/瞄準量測：每 0.25 秒呼叫 PlayerController 的發射程式，
    /// 追蹤子彈每幀的實際位置，量出彈道離「發射當幀準星圖示中心」最近幾個像素，靜止與移動分開統計。
    /// 「瞄準量測：固定準星」由程式指定準星的螢幕像素（換算方式和滑鼠相同），不受使用者移動滑鼠影響，
    /// 依序量靜止、移動、準星掃動、準星貼近槍口與打靶（子彈會先打中靶，用來檢查量測工具本身）五段，約 70 秒後自動結束。
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class AimProbe : MonoBehaviour
    {
        private const float Interval = 0.25f;
        private const int ReportEvery = 10;

        private sealed class Shot
        {
            public Vector2 Aim;
            public Vector2 Last;
            public Vector2 Start;
            public Quaternion Rotation;
            public bool Moving;
            public float PixelsPerUnit;
        }

        /// <summary>以指定的螢幕像素代替滑鼠；世界座標的換算和 InputHandler 讀滑鼠時相同。</summary>
        private sealed class PixelInput : IInputSource
        {
            public Vector2 Pixel;
            public Vector2 Walk;

            public Vector2 Move
            {
                get { return Walk; }
            }

            public Vector2 AimWorld
            {
                get
                {
                    Camera cam = Camera.main;
                    if (cam == null)
                    {
                        return Vector2.zero;
                    }

                    Vector3 world = cam.ScreenToWorldPoint(new Vector3(Pixel.x, Pixel.y, -cam.transform.position.z));
                    return new Vector2(world.x, world.y);
                }
            }

            public bool FireHeld
            {
                get { return false; }
            }

            public bool DodgePressed
            {
                get { return false; }
            }

            public bool SkillPressed(int slot)
            {
                return false;
            }

            public bool PausePressed
            {
                get { return false; }
            }
        }

        private sealed class Stats
        {
            public int Count;
            public float Max;
            public float Sum;
        }

        private readonly Dictionary<Projectile, Shot> _shots = new Dictionary<Projectile, Shot>();
        private readonly Stats _still = new Stats();
        private readonly Stats _moving = new Stats();
        private MethodInfo _fire;
        private Crosshair _crosshair;
        private Vector2 _lastPlayer;
        private float _timer;
        private float _elapsed;
        private float _poolTimer;
        private int _fired;
        private PixelInput _input;
        private int _phase = -1;
        private float _phaseTime;
        private Stats[] _byPhase;
        private int _reused;
        private float _reusedMax;
        private Vector2 _targetPosition;

        private static readonly string[] PhaseNames = { "靜止", "移動", "準星掃動", "準星貼近槍口", "打靶" };
        private const float PhaseSeconds = 9f;
        private const float HitSeconds = 30f;

        [MenuItem("CyberInvasion/工具/瞄準量測：固定準星（TC-AIM-01，Sandbox 按 Play 後執行）")]
        private static void RunFixed()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[AimProbe] 請先按 Play");
                return;
            }

            var probe = new GameObject("AimProbe").AddComponent<AimProbe>();
            probe._input = new PixelInput();
            probe._byPhase = new Stats[PhaseNames.Length];
            for (int i = 0; i < probe._byPhase.Length; i++)
            {
                probe._byPhase[i] = new Stats();
            }

            InputHandler.Source = probe._input;
            Debug.Log("[AimProbe] 固定準星：開始");
        }

        private void OnDestroy()
        {
            if (_input != null && ReferenceEquals(InputHandler.Source, _input))
            {
                InputHandler.Source = null;
            }
        }

        /// <summary>安排這一幀的準星像素與移動；回傳 false 表示全部量完。</summary>
        private bool Drive(PlayerController player)
        {
            _phaseTime += Time.deltaTime;
            if (_phase < 0 || _phaseTime >= (_phase == 4 ? HitSeconds : PhaseSeconds))
            {
                _phase++;
                _phaseTime = 0f;
                foreach (Shot flying in _shots.Values)
                {
                    flying.PixelsPerUnit = float.NaN; // 換段時還在飛的不再計算
                }

                if (_phase >= PhaseNames.Length)
                {
                    FinishFixed();
                    return false;
                }

                TrainingTarget target = FindFirstObjectByType<TrainingTarget>();
                _targetPosition = target != null ? (Vector2)target.transform.position : new Vector2(3f, 1f);
                player.Teleport(Vector2.zero);
            }

            player.Heal(player.MaxHp);
            if (_phase == 4)
            {
                // 變換距離，讓「上一發打中」和「下一發射出」有機會落在同一幀
                Vector2 away = new Vector2(3f, 1f).normalized * (4.6f + 0.06f * (_fired % 24));
                player.Teleport(_targetPosition - away);
            }

            Camera cam = Camera.main;
            float unit = cam.pixelHeight / (2f * cam.orthographicSize);
            Vector2 center = cam.WorldToScreenPoint(player.transform.position);
            float turn = _fired * 137.5f * Mathf.Deg2Rad; // 每一發換方向，平均涵蓋所有角度
            Vector2 around = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
            _input.Walk = Vector2.zero;
            switch (_phase)
            {
                case 0:
                    _input.Pixel = center + around * (unit * (2f + _fired % 3));
                    break;
                case 1:
                    _input.Walk = new Vector2(Mathf.Cos(_phaseTime * 2f), Mathf.Sin(_phaseTime * 2f));
                    _input.Pixel = center + around * (unit * (2f + _fired % 3));
                    break;
                case 2: // 每一幀都在動，等同一邊甩滑鼠一邊射擊
                    float sweep = _phaseTime * 4f;
                    _input.Pixel = center + new Vector2(Mathf.Cos(sweep), Mathf.Sin(sweep)) * (unit * 3f);
                    break;
                case 3:
                    _input.Pixel = center + around * (unit * (0.72f + 0.06f * (_fired % 6)));
                    break;
                default: // 準星在靶的後方，子彈先打中靶就被收回
                    Vector2 behind = _targetPosition + new Vector2(3f, 1f) * 0.6f + around * 0.5f;
                    _input.Pixel = cam.WorldToScreenPoint(behind);
                    break;
            }

            _input.Pixel = new Vector2(Mathf.Round(_input.Pixel.x), Mathf.Round(_input.Pixel.y));
            return true;
        }

        private void FinishFixed()
        {
            Camera cam = Camera.main;
            float worst = 0f;
            for (int i = 0; i < PhaseNames.Length; i++)
            {
                Stats stats = _byPhase[i];
                worst = Mathf.Max(worst, stats.Max);
                Debug.Log(string.Format("[AimProbe] {0}×{1} {2}：{3} 發，最大偏差 {4:F3} 像素，平均 {5:F3}（TC-AIM-01：應 ≤ 1）",
                    cam.pixelWidth, cam.pixelHeight, PhaseNames[i], stats.Count, stats.Max,
                    stats.Count > 0 ? stats.Sum / stats.Count : 0f));
            }

            Debug.Log(string.Format("[AimProbe] 同一幀被收回又射出的子彈 {0} 發；修正前的量法會把它們算成偏差，最大 {1:F3} 像素",
                _reused, _reusedMax));
            Debug.Log(string.Format("[AimProbe] 固定準星：完成，最大偏差 {0:F3} 像素，{1}", worst, worst <= 1f ? "通過" : "不通過"));
            Destroy(gameObject);
        }

        [MenuItem("CyberInvasion/工具/瞄準量測（TC-AIM-01，Play 中執行）")]
        private static void Toggle()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[AimProbe] 請先按 Play");
                return;
            }

            AimProbe existing = FindFirstObjectByType<AimProbe>();
            if (existing != null)
            {
                Destroy(existing.gameObject);
                Debug.Log("[AimProbe] 停止");
                return;
            }

            new GameObject("AimProbe").AddComponent<AimProbe>();
            Debug.Log("[AimProbe] 開始，每 " + ReportEvery + " 發回報一次");
        }

        private void Awake()
        {
            _fire = typeof(PlayerController).GetMethod("FireOne", BindingFlags.Instance | BindingFlags.NonPublic);
            _crosshair = FindFirstObjectByType<Crosshair>();
        }

        private void Update()
        {
            PlayerController player = PlayerController.Instance;
            if (_fire == null || player == null || !player.IsAlive || Time.deltaTime <= 0f)
            {
                return;
            }

            if (_input != null && _phase < 0)
            {
                return; // 等 LateUpdate 排好第一個準星位置
            }

            _elapsed += Time.deltaTime;
            _poolTimer += Time.deltaTime;
            if (_poolTimer >= 5f)
            {
                _poolTimer = 0f;
                ReportPool();
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                _timer = Interval;
                _fire.Invoke(player, null);
                _fired++;
            }
        }

        private void LateUpdate()
        {
            PlayerController player = PlayerController.Instance;
            Camera cam = Camera.main;
            if (player == null || cam == null || _crosshair == null || Time.deltaTime <= 0f)
            {
                return;
            }

            Vector2 position = player.transform.position;
            bool moving = (position - _lastPlayer).magnitude / Time.deltaTime > 0.5f;
            _lastPlayer = position;

            foreach (Projectile bullet in FindObjectsByType<Projectile>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (bullet.gameObject.layer != GameLayers.PlayerBullet)
                {
                    continue;
                }

                Shot shot;
                Vector2 now = bullet.transform.position;
                if (!bullet.IsFlying)
                {
                    _shots.Remove(bullet);
                }
                else if (!_shots.TryGetValue(bullet, out shot))
                {
                    _shots[bullet] = NewShot(now, moving, cam, bullet.transform.rotation);
                }
                else if (Relaunched(bullet, shot, now, player))
                {
                    // 物件池後進先出：打中目標被收回的子彈，同一幀就可能再射出去，這時是新的一發
                    _reused++;
                    Vector2 jump = now - shot.Last;
                    if (!float.IsNaN(shot.PixelsPerUnit) && jump.sqrMagnitude > 0f && Vector2.Dot(shot.Aim - now, jump) <= 0f)
                    {
                        Vector2 aim = shot.Aim - shot.Last;
                        _reusedMax = Mathf.Max(_reusedMax,
                            Mathf.Abs(jump.x * aim.y - jump.y * aim.x) / jump.magnitude * shot.PixelsPerUnit);
                    }

                    _shots[bullet] = NewShot(now, moving, cam, bullet.transform.rotation);
                }
                else if (!float.IsNaN(shot.PixelsPerUnit))
                {
                    Vector2 step = now - shot.Last;
                    if (step.sqrMagnitude > 0f && Vector2.Dot(shot.Aim - now, step) <= 0f)
                    {
                        // 這一幀越過準星：算準星到這段路徑所在直線的垂直距離
                        Vector2 toAim = shot.Aim - shot.Last;
                        float cross = Mathf.Abs(step.x * toAim.y - step.y * toAim.x) / step.magnitude;
                        float pixels = cross * shot.PixelsPerUnit;
                        if (pixels > 1f)
                        {
                            Debug.LogWarning(string.Format("[AimProbe] 超標 {0:F3} 像素：準星 {1}，出發 {2}，目前 {3}，這一幀移動 {4:F3}",
                                pixels, shot.Aim.ToString("F3"), shot.Start.ToString("F3"), now.ToString("F3"), step.magnitude));
                        }

                        if (_input != null && _phase >= 0 && _phase < PhaseNames.Length)
                        {
                            Stats stats = _byPhase[_phase];
                            stats.Count++;
                            stats.Sum += pixels;
                            stats.Max = Mathf.Max(stats.Max, pixels);
                        }
                        else
                        {
                            Add(shot.Moving ? _moving : _still, shot.Moving ? "移動" : "靜止", pixels, cam);
                        }

                        shot.PixelsPerUnit = float.NaN;
                    }

                    shot.Last = now;
                }
                else
                {
                    shot.Last = now;
                }
            }

            // 排下一幀的準星：放在這裡，下一幀所有腳本的 Update 讀到的才會一致，和真的滑鼠相同
            if (_input != null && !Drive(player))
            {
                InputHandler.Source = null;
                _input = null;
                enabled = false;
            }
        }

        private Shot NewShot(Vector2 now, bool moving, Camera cam, Quaternion rotation)
        {
            return new Shot
            {
                Aim = _crosshair.transform.position,
                Last = now,
                Start = now,
                Rotation = rotation,
                Moving = moving,
                PixelsPerUnit = cam.pixelHeight / (2f * cam.orthographicSize)
            };
        }

        /// <summary>方向變了，或這一幀的位移不是「沿原方向前進一步」，就是同一個物件的新一發。</summary>
        private static bool Relaunched(Projectile bullet, Shot shot, Vector2 now, PlayerController player)
        {
            if (Quaternion.Angle(bullet.transform.rotation, shot.Rotation) > 0.01f)
            {
                return true;
            }

            Vector2 step = now - shot.Last;
            float expected = player.Stats.bulletSpeed * Time.deltaTime;
            return Vector2.Dot(step, bullet.transform.right) < 0f || step.magnitude > expected * 1.5f + 0.01f;
        }

        /// <summary>T05：玩家子彈物件總數（含池中停用的），應停在預先建立的數量，不隨發射增加。</summary>
        private void ReportPool()
        {
            int total = 0;
            int flying = 0;
            foreach (Projectile bullet in FindObjectsByType<Projectile>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (bullet.gameObject.layer == GameLayers.PlayerBullet)
                {
                    total++;
                    flying += bullet.IsFlying ? 1 : 0;
                }
            }

            Debug.Log(string.Format("[AimProbe] {0:F0} 秒，已發射 {1} 發：玩家子彈物件 {2} 個（飛行中 {3}）（T05：應停在約 50）",
                _elapsed, _fired, total, flying));
        }

        private static void Add(Stats stats, string label, float pixels, Camera cam)
        {
            stats.Count++;
            stats.Sum += pixels;
            stats.Max = Mathf.Max(stats.Max, pixels);
            if (stats.Count % ReportEvery == 0)
            {
                Debug.Log(string.Format("[AimProbe] {0}×{1} {2} {3} 發：最大偏差 {4:F3} 像素，平均 {5:F3}（TC-AIM-01：應 ≤ 1）",
                    cam.pixelWidth, cam.pixelHeight, label, stats.Count, stats.Max, stats.Sum / stats.Count));
            }
        }
    }
}
#endif
