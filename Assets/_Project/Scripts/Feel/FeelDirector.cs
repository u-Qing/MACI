using System.Collections;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 決定什麼時候要震動、停頓（FR-9.2）與 Boss 擊敗演出（FR-9.4）。只聽 CombatSystem 的事件，不改戰鬥結果。
    /// </summary>
    public class FeelDirector : MonoBehaviour
    {
        private const int DeathBursts = 7;

        private void OnEnable()
        {
            CombatSystem.DamageApplied += HandleDamage;
        }

        private void OnDisable()
        {
            CombatSystem.DamageApplied -= HandleDamage;
        }

        /// <summary>玩家受傷的震動幅度：傷害占最大 HP 越多越大，0.1–0.28。</summary>
        public static float HurtAmplitude(int damage, int maxHp)
        {
            float ratio = maxHp > 0 ? (float)damage / maxHp : 0f;
            return Mathf.Clamp(0.08f + ratio, 0.1f, 0.28f);
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            var player = target as PlayerController;
            if (player != null)
            {
                CameraShake.Shake(HurtAmplitude(amount, player.MaxHp), 0.22f);
                TimeFx.Slow(0.05f, 0.05f);
                return;
            }

            var part = target as BodyPart;
            BossController boss = part != null ? part.Boss : target as BossController;
            if (boss != null && !boss.IsAlive)
            {
                StartCoroutine(BossDefeated(boss));
                return;
            }

            if (part != null && part.IsBroken)
            {
                CameraShake.Shake(0.24f, 0.3f);
                TimeFx.Slow(0.05f, 0.08f);
            }
        }

        /// <summary>慢動作加連續爆炸。守關者時間較短，避免打斷下一區的節奏。</summary>
        private IEnumerator BossDefeated(BossController boss)
        {
            bool guardian = boss.IsGuardian;
            Vector2 center = boss.transform.position;
            BurstEffect effect = boss.PartBreakEffect;
            CameraShake.Shake(CameraShake.MaxAmplitude, guardian ? 0.5f : 1.2f);
            TimeFx.Slow(0.25f, guardian ? 0.35f : 0.8f);

            int bursts = guardian ? 3 : DeathBursts;
            for (int i = 0; i < bursts; i++)
            {
                Vector2 position = center + Random.insideUnitCircle * 1.6f;
                BurstEffect.Play(effect, position);
                RingBurst.Play(position, Random.Range(0.8f, 1.8f), new Color(1f, 0.75f, 0.35f, 0.9f));
                yield return new WaitForSecondsRealtime(0.16f);
            }

            RingBurst.Play(center, 5f, new Color(0.4f, 0.95f, 1f, 1f));
        }
    }
}
