using UnityEngine;

namespace CyberInvasion
{
    /// <summary>對抗性擾動彈：命中玩家時，已解鎖的主動技能冷卻多等幾秒。被閃避或護盾擋下就沒有效果。</summary>
    public class SkillJamEffect : MonoBehaviour, IHitEffect
    {
        [SerializeField, Min(0f)] private float seconds = 1.5f;

        public void OnHit(IDamageable target, int dealt)
        {
            var player = target as PlayerController;
            var skills = dealt > 0 && player != null ? player.GetComponent<PlayerSkillController>() : null;
            if (skills == null)
            {
                return;
            }

            skills.Jam(seconds);
            AudioManager.PlaySfx(Sfx.Jam);
            SkillFx.Play("noise_hit", player.transform.position, 0.36f, 0f, 1f, SkillFx.Above, null, player.transform);
            SlotMarks.Jam(seconds);
            NoticeUI.Show("技能冷卻被擾動", 1.2f);
        }
    }
}
