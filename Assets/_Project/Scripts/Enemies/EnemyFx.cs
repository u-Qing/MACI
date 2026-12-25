using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>小怪與精英怪的特效：依怪物 id 決定顏色與用哪一張圖（docs/ENEMY_FX.md）。沒有圖時回傳 false，保留原本的效果。</summary>
    public static class EnemyFx
    {
        private static readonly Dictionary<string, Color> Colors = new Dictionary<string, Color>
        {
            { "trojan_horse", Hex(0xFFA24A) }, { "packet_blocker", Hex(0xC08AFF) }, { "zombie_process", Hex(0x8DFF66) },
            { "mitm_sniper", Hex(0xFFD24A) }, { "hash_specter", Hex(0x8A9CFF) }, { "adversarial_sniper", Hex(0xFF9AE8) },
            { "overfit_phantom", Hex(0xFF8AB8) }, { "deadlock_stalker", Hex(0x8AC0FF) }, { "nat_phantom", Hex(0x5AFFB4) },
            { "null_pointer", Hex(0xFF4A6E) }, { "root_ghost", Hex(0xC8FF3C) }, { "zero_day", Hex(0xFF4A4A) },
            { "logic_bomb", Hex(0xFFB03C) }, { "apt_stalker", Hex(0x7A9CFF) }, { "replicating_worm", Hex(0xB8FF3A) },
            { "replicating_worm_small", Hex(0xB8FF3A) }, { "sentinel", Hex(0x6AE4FF) }, { "garbage_collector", Hex(0xFF9A3C) },
            { "phishing_packet", Hex(0x4ACBFF) }, { "firewall_stalker", Hex(0xFF8A3C) }, { "golden_ticket_forger", Hex(0xFFD24A) }
        };

        private static Color Hex(int rgb)
        {
            return new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        public static Color ColorOf(EnemyBase enemy)
        {
            Color color;
            return enemy != null && enemy.Data != null && enemy.Data.id != null && Colors.TryGetValue(enemy.Data.id, out color)
                ? color : Color.white;
        }

        private static string IdOf(EnemyBase enemy)
        {
            return enemy != null && enemy.Data != null && enemy.Data.id != null ? enemy.Data.id : string.Empty;
        }

        /// <summary>身體半徑（單位）。</summary>
        public static float RadiusOf(EnemyBase enemy)
        {
            var circle = enemy.GetComponent<CircleCollider2D>();
            return circle != null ? circle.radius * Mathf.Abs(enemy.transform.lossyScale.x) : 0.45f;
        }

        /// <summary>隱形的怪物不顯示，位置才不會洩漏。</summary>
        public static void Spawn(EnemyBase enemy)
        {
            if (enemy.GetComponent<StealthBehaviour>() == null)
            {
                SkillFx.Play("enemy_spawn", enemy.Position + Vector2.down * RadiusOf(enemy), 0.4f, 0f, 1f, SkillFx.Above, ColorOf(enemy));
            }
        }

        public static bool Death(EnemyBase enemy)
        {
            BestiaryEntry entry = Bestiary.Find(IdOf(enemy));
            bool elite = entry != null && entry.Kind == "菁英";
            float scale = IdOf(enemy) == "replicating_worm_small" ? 0.7f : 1f;
            bool shown = SkillFx.Play(elite ? "elite_death" : "enemy_death", enemy.Position, elite ? 0.5f : 0.34f, 0f, scale,
                SkillFx.Above, ColorOf(enemy)) != null;
            if (shown)
            {
                SkillFx.Play("beam_flash", enemy.Position, 0.2f, 0f, (elite ? 1.1f : 0.75f) * scale, SkillFx.Above + 1);
            }

            return shown;
        }

        /// <summary>撲擊與衝刺的拖尾，跟著怪物。</summary>
        public static void Trail(EnemyBase enemy, Vector2 direction, float seconds)
        {
            string key;
            switch (IdOf(enemy))
            {
                case "trojan_horse":
                    key = "trojan_lunge";
                    break;
                case "zombie_process":
                    key = "zombie_lunge";
                    break;
                case "firewall_stalker":
                    key = "firewall_dash";
                    break;
                case "zero_day":
                    key = "zeroday_dash";
                    break;
                case "overfit_phantom":
                    key = "overfit_dash";
                    break;
                default:
                    return;
            }

            SkillFx.Play(key, enemy.Position, seconds, VectorUtil.Angle(direction), 1f, SkillFx.Under, null, enemy.transform);
        }

        /// <summary>發射中的光束用哪張圖。</summary>
        public static string BeamOf(EnemyBase enemy)
        {
            switch (IdOf(enemy))
            {
                case "deadlock_stalker":
                    return "deadlock_beam";
                case "root_ghost":
                    return "rootghost_beam";
                case "sentinel":
                    return "sentinel_beam";
                default:
                    return null;
            }
        }

        public static void Reveal(EnemyBase enemy)
        {
            string key = IdOf(enemy) == "zero_day" ? "zeroday_reveal" : IdOf(enemy) == "apt_stalker" ? "apt_reveal" : null;
            if (key != null)
            {
                SkillFx.Play(key, enemy.Position, 0.36f, 0f, 1f, SkillFx.Above, null, enemy.transform);
            }
        }

        /// <summary>危害區依放置的怪物換圖；沒有對應時回傳 null。</summary>
        public static string ZoneOf(EnemyBase enemy)
        {
            switch (IdOf(enemy))
            {
                case "apt_stalker":
                    return "apt_zone";
                case "garbage_collector":
                    return "garbage_zone";
                default:
                    return null;
            }
        }
    }
}
