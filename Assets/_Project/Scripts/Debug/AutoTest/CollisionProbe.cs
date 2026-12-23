#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// TC-COL-01 量測（只在編輯器與測試版）：用真正的子彈、怪物與區域觸發區驗證圖層規則。
    /// 1. 圖層碰撞矩陣與 GameLayers 一致  2. 玩家子彈與怪物子彈互相穿過
    /// 3. 怪物子彈穿過怪物，不扣血也不消失  4. 子彈與怪物穿過區域觸發區，不會啟動區域；玩家進入才啟動
    /// </summary>
    public class CollisionProbe : MonoBehaviour
    {
        private int _failed;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/碰撞規則量測（TC-COL-01，Play 中執行）")]
#endif
        public static void Run()
        {
            if (LevelManager.Instance == null || PlayerController.Instance == null)
            {
                Debug.LogWarning("[Collision] 請在關卡場景按 Play 後執行");
                return;
            }

            TestSave.Use(false); // 不把測試中的擊敗數記到玩家的存檔
            var probe = new GameObject("CollisionProbe").AddComponent<CollisionProbe>();
            probe.StartCoroutine(probe.Measure());
        }

        private IEnumerator Measure()
        {
            CheckMatrix();
            Projectile playerBullet = (Projectile)typeof(PlayerController)
                .GetField("bulletPrefab", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(PlayerController.Instance);
            Sector sector = FindWaitingSector();
            EnemyBase ranged = FindRangedPrefab();
            if (sector == null || ranged == null)
            {
                Debug.LogWarning("[Collision] 找不到還沒啟動的一般區域或遠程怪");
                yield break;
            }

            Projectile enemyBullet = ranged.GetComponent<RangedShootBehaviour>().BulletPrefab;
            Bounds area = sector.GetComponent<Collider2D>().bounds;
            float y = FindOpenRow(area);
            Vector2 left = new Vector2(area.center.x - 3f, y);
            Vector2 right = new Vector2(area.center.x + 3f, y);

            // 2：對向發射，兩顆都要到達對面
            Projectile a = Shoot(playerBullet, left, Vector2.right, 6f, PlayerController.Instance.transform);
            Projectile b = Shoot(enemyBullet, right, Vector2.left, 6f, null);
            yield return new WaitForSeconds(0.9f);
            Check("玩家子彈與怪物子彈互相穿過", a.IsFlying && b.IsFlying && a.transform.position.x > b.transform.position.x + 2f);
            Check("子彈沒有啟動區域", sector.State == Sector.Phase.Waiting);

            // 3、4：在觸發區內放一隻怪物，讓怪物子彈穿過牠
            EnemyBase enemy = Instantiate(ranged, new Vector3(area.center.x, y, 0f), Quaternion.identity);
            foreach (EnemyBehaviour behaviour in enemy.GetComponents<EnemyBehaviour>())
            {
                behaviour.enabled = false;
            }

            yield return new WaitForSeconds(1f);
            int hp = enemy.Hp;
            Projectile c = Shoot(enemyBullet, left, Vector2.right, 6f, null);
            yield return new WaitForSeconds(0.9f);
            Check("怪物子彈穿過怪物（HP " + hp + " → " + enemy.Hp + "）",
                c.IsFlying && c.transform.position.x > enemy.Position.x + 1f && enemy.Hp == hp);
            Check("怪物在觸發區內沒有啟動區域", sector.State == Sector.Phase.Waiting);
            Projectile d = Shoot(playerBullet, left, Vector2.right, 6f, PlayerController.Instance.transform);
            yield return new WaitForSeconds(0.9f);
            Check("玩家子彈打中怪物會扣血並消失（HP " + hp + " → " + (enemy != null ? enemy.Hp : 0) + "）",
                !d.IsFlying && (enemy == null || enemy.Hp < hp));
            if (enemy != null)
            {
                Destroy(enemy.gameObject);
            }

            PlayerController.Instance.Teleport(new Vector2(area.center.x, y));
            yield return new WaitForSeconds(0.5f);
            Check("玩家進入才啟動區域", sector.State == Sector.Phase.Running);
            Debug.Log("[Collision] 完成：" + (_failed == 0 ? "全部通過" : _failed + " 項不通過"));
            TestSave.Restore();
            Destroy(gameObject);
        }

        private void CheckMatrix()
        {
            int different = 0;
            foreach (int first in GameLayers.All)
            {
                foreach (int second in GameLayers.All)
                {
                    if (GameLayers.ShouldCollide(first, second) == Physics2D.GetIgnoreLayerCollision(first, second))
                    {
                        different++;
                    }
                }
            }

            Check("圖層碰撞矩陣與 GameLayers 一致（不同 " + different + " 組）", different == 0);
        }

        private void Check(string what, bool passed)
        {
            if (!passed)
            {
                _failed++;
            }

            Debug.Log("[Collision] " + (passed ? "通過" : "不通過") + "：" + what);
        }

        private static Projectile Shoot(Projectile prefab, Vector2 from, Vector2 direction, float speed, Transform owner)
        {
            Projectile bullet = Instantiate(prefab);
            bullet.Launch(from, direction, speed, 5, 5f, owner, null);
            return bullet;
        }

        private static Sector FindWaitingSector()
        {
            Sector result = null;
            foreach (Sector sector in FindObjectsByType<Sector>(FindObjectsSortMode.None))
            {
                if (sector.State == Sector.Phase.Waiting && sector.Type != SectorType.Boss && sector.Index > 0 &&
                    (result == null || sector.Index < result.Index))
                {
                    result = sector;
                }
            }

            return result;
        }

        private static EnemyBase FindRangedPrefab()
        {
            foreach (SectorConfig config in LevelManager.Instance.Level.sectors)
            {
                foreach (WaveConfig wave in config.waves)
                {
                    foreach (WaveEntry entry in wave.entries)
                    {
                        if (entry.prefab != null && entry.prefab.GetComponent<RangedShootBehaviour>() != null)
                        {
                            return entry.prefab;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>找一條 6 單位長、沒有牆與掩體的水平線。</summary>
        private static float FindOpenRow(Bounds area)
        {
            for (float offset = 0f; offset < area.extents.y - 1f; offset += 0.5f)
            {
                foreach (float y in new[] { area.center.y + offset, area.center.y - offset })
                {
                    if (Physics2D.BoxCast(new Vector2(area.center.x - 3.5f, y), new Vector2(0.2f, 1.2f), 0f, Vector2.right, 7f,
                            1 << GameLayers.Environment).collider == null)
                    {
                        return y;
                    }
                }
            }

            return area.center.y;
        }
    }
}
#endif
