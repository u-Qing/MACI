#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// TC-SKL-USE、TC-HIT-03、TC-RNK-07 量測工具（只在編輯器有作用，不會進建置版）。
    /// 先在技能樹解鎖 Q、E、R，進入關卡後執行選單 CyberInvasion/工具/技能量測。
    /// 技能由 PlayerSkillController.TryCast 施放（和按 Q、E、R 同一段程式），數值取自遊戲的實際狀態。
    /// </summary>
    public class SkillProbe : MonoBehaviour
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private PlayerController _player;
        private PlayerSkillController _skills;
        private ShieldAbsorber _shield;
        private EnemyBase _trojan;

        [MenuItem("CyberInvasion/工具/技能量測（TC-SKL-USE，Play 中執行）")]
        private static void Run()
        {
            PlayerController player = Application.isPlaying ? PlayerController.Instance : null;
            if (player == null || player.GetComponent<PlayerSkillController>() == null || LevelManager.Instance == null)
            {
                Debug.LogWarning("[SkillProbe] 請在關卡場景按 Play 後執行");
                return;
            }

            new GameObject("SkillProbe").AddComponent<SkillProbe>();
        }

        private IEnumerator Start()
        {
            _player = PlayerController.Instance;
            _skills = _player.GetComponent<PlayerSkillController>();
            _shield = _player.GetComponent<ShieldAbsorber>();
            _trojan = FindMelee();
            Debug.Log(string.Format("[SkillProbe] 開始：HP 上限 {0}，傷害 ×{1}，拾取範圍 ×{2}",
                _player.MaxHp, _player.DamageMultiplier, _player.PickupRangeMultiplier));

            yield return Shockwave();
            yield return Shield();
            yield return ShieldOverflow();
            yield return Overload();
            ShockwaveOnBoss();
            Debug.Log("[SkillProbe] 結束");
            Destroy(gameObject);
        }

        /// <summary>怪物半徑 0.4：中心 2.0、3.3 在範圍內（邊緣 1.6、2.9），3.6 在範圍外（邊緣 3.2）。</summary>
        private IEnumerator Shockwave()
        {
            Vector2 center = _player.transform.position;
            float[] distances = { 2f, 3.3f, 3.6f };
            var enemies = new EnemyBase[distances.Length];
            for (int i = 0; i < distances.Length; i++)
            {
                enemies[i] = Instantiate(_trojan, center + VectorUtil.Rotate(Vector2.right, -40f + 40f * i) * distances[i],
                    Quaternion.identity);
            }

            Physics2D.SyncTransforms();
            bool cast = _skills.TryCast(0);
            string text = string.Empty;
            for (int i = 0; i < distances.Length; i++)
            {
                text += string.Format("　距離 {0} 扣 {1}", distances[i], enemies[i].MaxHp - enemies[i].Hp);
            }

            Debug.Log("[SkillProbe] Q 衝擊波（施放 " + cast + "）：" + text + "（應為 30、30、0）");
            StartCoroutine(MeasureCooldown(0, "Q", 5f));
            foreach (EnemyBase enemy in enemies)
            {
                enemy.Kill();
            }

            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>TC-HIT-03：特洛伊木馬貼身 1.5 秒。</summary>
        private IEnumerator Shield()
        {
            EnemyBase enemy = Instantiate(_trojan, _player.transform.position + Vector3.right, Quaternion.identity);
            while (!enemy.IsActive)
            {
                yield return null;
            }

            int hp = _player.Hp;
            int damage = RankSystem.Instance.DamageTaken;
            bool cast = _skills.TryCast(1);
            StartCoroutine(MeasureCooldown(1, "E", 8f));
            int last = _shield.Remaining;
            int hits = 0;
            string times = string.Empty;
            float time = 0f;
            while (_shield.Active)
            {
                yield return null;
                time += Time.deltaTime;
                if (time <= 1.5f && _shield.Remaining < last)
                {
                    hits++;
                    times += string.Format(" {0:F2}s(-{1})", time, last - _shield.Remaining);
                }

                last = _shield.Remaining;
                if (time > 1.5f && enemy != null && enemy.IsAlive)
                {
                    enemy.Kill();
                }
            }

            Debug.Log(string.Format(
                "[SkillProbe] E 護盾（施放 {0}）：1.5 秒內吸收 {1} 次{2}（應 ≤ 3），HP {3} → {4}，計入受傷 {5}（應為 0），護盾持續 {6:F2} 秒（應為 3）",
                cast, hits, times, hp, _player.Hp, RankSystem.Instance.DamageTaken - damage, time));
        }

        /// <summary>TC-RNK-07：40 傷害打在 30 的護盾上，只有 10 扣 HP 並計入受傷。</summary>
        private IEnumerator ShieldOverflow()
        {
            while (_skills.CooldownRemaining(1) > 0f || _player.IsInvincible)
            {
                yield return null;
            }

            int hp = _player.Hp;
            int damage = RankSystem.Instance.DamageTaken;
            _skills.TryCast(1);
            CombatSystem.ApplyDamage(_player, 40);
            Debug.Log(string.Format("[SkillProbe] 護盾 30 承受 40：HP {0} → {1}，計入受傷 {2}（應為 10）",
                hp, _player.Hp, RankSystem.Instance.DamageTaken - damage));
            yield return new WaitForSeconds(1f);
        }

        private IEnumerator Overload()
        {
            MethodInfo fire = typeof(PlayerController).GetMethod("FireTick", Private);
            FieldInfo cooldown = typeof(PlayerController).GetField("_fireCooldown", Private);
            int normal = 0;
            float time = 0f;
            while (time < 3f)
            {
                normal += Fire(fire, cooldown);
                yield return null;
                time += Time.deltaTime;
            }

            float normalRate = normal / time;
            bool cast = _skills.TryCast(2);
            StartCoroutine(MeasureCooldown(2, "R", 15f));
            int boosted = 0;
            time = 0f;
            while (_skills.OverloadActive)
            {
                boosted += Fire(fire, cooldown);
                yield return null;
                time += Time.deltaTime;
            }

            Debug.Log(string.Format("[SkillProbe] R 過載（施放 {0}）：平時 {1:F2} 發/秒，過載 {2:F2} 發/秒（×{3:F2}，應為 1.5），持續 {4:F2} 秒（應為 5）",
                cast, normalRate, boosted / time, boosted / time / normalRate, time));
            while (_skills.CooldownRemaining(2) > 0f)
            {
                yield return null;
            }

            yield return null;
        }

        private int Fire(MethodInfo fire, FieldInfo cooldown)
        {
            float before = (float)cooldown.GetValue(_player);
            fire.Invoke(_player, null);
            return (float)cooldown.GetValue(_player) > before ? 1 : 0;
        }

        /// <summary>Boss 身體與部位都在範圍內時只扣一次（部位與總 HP 同量）。</summary>
        private void ShockwaveOnBoss()
        {
            BossController boss = LevelManager.Instance.Boss;
            if (boss == null)
            {
                return;
            }

            _player.Teleport((Vector2)boss.transform.position + new Vector2(-1.8f, 2.4f));
            Physics2D.SyncTransforms();
            int hp = boss.Hp;
            int parts = 0;
            foreach (BodyPart part in boss.Parts)
            {
                parts += part.Hp;
            }

            bool cast = _skills.TryCast(0);
            foreach (BodyPart part in boss.Parts)
            {
                parts -= part.Hp;
            }

            Debug.Log(string.Format("[SkillProbe] Q 打 Boss（施放 {0}）：總 HP 扣 {1}，部位合計扣 {2}（應各為 30，只扣一次）",
                cast, hp - boss.Hp, parts));
        }

        private IEnumerator MeasureCooldown(int slot, string key, float expected)
        {
            float time = 0f;
            while (_skills.CooldownRemaining(slot) > 0f)
            {
                yield return null;
                time += Time.deltaTime;
            }

            Debug.Log(string.Format("[SkillProbe] {0} 冷卻 {1:F2} 秒（應為 {2}）", key, time, expected));
        }

        private static EnemyBase FindMelee()
        {
            foreach (SectorConfig sector in LevelManager.Instance.Level.sectors)
            {
                foreach (WaveConfig wave in sector.waves)
                {
                    foreach (WaveEntry entry in wave.entries)
                    {
                        if (entry.prefab.GetComponent<RangedShootBehaviour>() == null)
                        {
                            return entry.prefab;
                        }
                    }
                }
            }

            return null;
        }
    }
}
#endif
