using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 怪物測試場（只放在 Sandbox）：畫面左側列出 24 種怪物與 4 隻守關者，按一下就生成，用來逐一驗收機制（TC-ENM-02、03）。
    /// 按 Tab 開關清單；Boss 生成後立刻啟動。
    /// </summary>
    public class MonsterLab : MonoBehaviour
    {
        [SerializeField] private EnemyBase[] enemies = new EnemyBase[0];
        [SerializeField] private BossController[] bosses = new BossController[0];
        [SerializeField] private BossController[] guardians = new BossController[0];

        private Vector2 _scroll;
        private bool _open = true;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                _open = !_open;
            }
        }

        private void OnGUI()
        {
            if (!_open)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(10f, 120f, 230f, Screen.height - 140f), GUI.skin.box);
            GUILayout.Label("怪物測試場（Tab 開關）");
            if (GUILayout.Button("清除全部"))
            {
                ClearAll();
            }

            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (EnemyBase prefab in enemies)
            {
                if (prefab != null && prefab.Data != null && GUILayout.Button(prefab.Data.displayName))
                {
                    Instantiate(prefab, SpawnPoint(6f), Quaternion.identity);
                }
            }

            DrawBossButtons(bosses, "Boss ");
            DrawBossButtons(guardians, string.Empty); // 名稱已經有「守關者」

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawBossButtons(BossController[] prefabs, string prefix)
        {
            foreach (BossController prefab in prefabs)
            {
                if (prefab != null && prefab.Data != null && GUILayout.Button(prefix + prefab.Data.displayName))
                {
                    BossController boss = Instantiate(prefab, SpawnPoint(8f), Quaternion.identity);
                    StartCoroutine(ActivateNextFrame(boss));
                }
            }
        }

        private static System.Collections.IEnumerator ActivateNextFrame(BossController boss)
        {
            yield return null; // 等 BossController.Start 進入待機狀態
            if (boss != null)
            {
                boss.Activate();
            }
        }

        private static Vector3 SpawnPoint(float distance)
        {
            PlayerController player = PlayerController.Instance;
            Vector2 center = player != null ? (Vector2)player.transform.position : Vector2.zero;
            Vector2 side = VectorUtil.Rotate(Vector2.right, Random.Range(-35f, 35f)) * distance;
            return Steering.ClampToWall(center, center + side);
        }

        private static void ClearAll()
        {
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                Destroy(enemy.gameObject);
            }

            foreach (BossController boss in FindObjectsByType<BossController>(FindObjectsSortMode.None))
            {
                Destroy(boss.gameObject);
            }
        }
    }
}
