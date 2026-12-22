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
            public bool Moving;
            public float PixelsPerUnit;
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
                    _shots[bullet] = new Shot
                    {
                        Aim = _crosshair.transform.position,
                        Last = now,
                        Moving = moving,
                        PixelsPerUnit = cam.pixelHeight / (2f * cam.orthographicSize)
                    };
                }
                else if (!float.IsNaN(shot.PixelsPerUnit))
                {
                    Vector2 step = now - shot.Last;
                    if (step.sqrMagnitude > 0f && Vector2.Dot(shot.Aim - now, step) <= 0f)
                    {
                        // 這一幀越過準星：算準星到這段路徑所在直線的垂直距離
                        Vector2 toAim = shot.Aim - shot.Last;
                        float cross = Mathf.Abs(step.x * toAim.y - step.y * toAim.x) / step.magnitude;
                        Add(shot.Moving ? _moving : _still, shot.Moving ? "移動" : "靜止", cross * shot.PixelsPerUnit, cam);
                        shot.PixelsPerUnit = float.NaN;
                    }

                    shot.Last = now;
                }
            }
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
