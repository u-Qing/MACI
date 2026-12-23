#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// TC-LVL-03 量測工具（只在編輯器有作用，不會進建置版）。
    /// Play 中執行選單 CyberInvasion/工具/生成量測：呼叫第一個 Sector 的「生成 10 隻」，
    /// 量出生成當下的最近間距，再追蹤 2 秒（遊戲時間）內的最近間距與最快移動速度。
    /// </summary>
    public class SpawnProbe : MonoBehaviour
    {
        private const float Duration = 2f;

        private readonly List<EnemyBase> _enemies = new List<EnemyBase>();
        private readonly List<Vector2> _last = new List<Vector2>();
        private float _elapsed;
        private float _minDistance = float.MaxValue;
        private float _maxSpeed;

        [MenuItem("CyberInvasion/工具/生成量測（TC-LVL-03，Play 中執行）")]
        private static void Run()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[SpawnProbe] 請先按 Play");
                return;
            }

            Sector first = null;
            foreach (Sector sector in FindObjectsByType<Sector>(FindObjectsSortMode.None))
            {
                if (first == null || sector.Index < first.Index)
                {
                    first = sector;
                }
            }

            MethodInfo spawn = typeof(Sector).GetMethod("DebugSpawnTen", BindingFlags.Instance | BindingFlags.NonPublic);
            if (first == null || spawn == null)
            {
                Debug.LogWarning("[SpawnProbe] 找不到 Sector 或生成程式，請在關卡場景執行");
                return;
            }

            TestSave.Use(false); // 不把測試中的擊敗數記到玩家的存檔
            var before = new HashSet<EnemyBase>(FindObjectsByType<EnemyBase>(FindObjectsSortMode.None));
            spawn.Invoke(first, null);

            var probe = new GameObject("SpawnProbe").AddComponent<SpawnProbe>();
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (!before.Contains(enemy))
                {
                    probe._enemies.Add(enemy);
                    probe._last.Add(enemy.transform.position);
                }
            }

            Debug.Log("[SpawnProbe] 生成 " + probe._enemies.Count + " 隻，生成當下最近間距 "
                + probe.Nearest().ToString("F2") + "，碰撞圓直徑 " + probe.Diameter().ToString("F2"));
        }

        private void FixedUpdate()
        {
            _elapsed += Time.fixedDeltaTime;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i] == null)
                {
                    continue;
                }

                Vector2 now = _enemies[i].transform.position;
                _maxSpeed = Mathf.Max(_maxSpeed, (now - _last[i]).magnitude / Time.fixedDeltaTime);
                _last[i] = now;
            }

            _minDistance = Mathf.Min(_minDistance, Nearest());
            if (_elapsed >= Duration)
            {
                Debug.Log("[SpawnProbe] " + Duration.ToString("F0") + " 秒內最近間距 " + _minDistance.ToString("F2")
                    + "，最快移動速度 " + _maxSpeed.ToString("F2") + " 單位/秒");
                TestSave.Restore();
                Destroy(gameObject);
            }
        }

        private float Nearest()
        {
            float min = float.MaxValue;
            for (int i = 0; i < _enemies.Count; i++)
            {
                for (int j = i + 1; j < _enemies.Count; j++)
                {
                    if (_enemies[i] != null && _enemies[j] != null)
                    {
                        min = Mathf.Min(min, Vector2.Distance(_enemies[i].transform.position, _enemies[j].transform.position));
                    }
                }
            }

            return min;
        }

        private float Diameter()
        {
            var circle = _enemies.Count > 0 ? _enemies[0].GetComponent<CircleCollider2D>() : null;
            return circle != null ? circle.radius * 2f * circle.transform.lossyScale.x : 0f;
        }
    }
}
#endif
