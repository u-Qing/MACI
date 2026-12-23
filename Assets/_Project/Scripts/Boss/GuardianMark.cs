using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 守關者的外觀與收尾（FR-1.3），掛在守關者 prefab 上：腳下的金色封印會呼吸發光；
    /// 被擊敗後殘骸停留一下就移除，HUD 的 Boss 血條與音樂才會回到一般戰鬥。
    /// </summary>
    [RequireComponent(typeof(BossController))]
    public class GuardianMark : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.3f, 1f);

        [SerializeField] private SpriteRenderer sigil;
        [SerializeField, Min(0.1f)] private float corpseSeconds = 1.6f;

        private BossController _boss;
        private Color _color = Color.white;
        private float _time;

        private void Start()
        {
            _boss = GetComponent<BossController>();
            _boss.OnDied += HandleDied;
            if (sigil != null)
            {
                _color = sigil.color;
            }

            RingBurst.Play(transform.position, 4f, Gold);
        }

        private void OnDestroy()
        {
            if (_boss != null)
            {
                _boss.OnDied -= HandleDied;
            }
        }

        private void Update()
        {
            if (sigil == null)
            {
                return;
            }

            _time += Time.deltaTime;
            Color color = _color;
            color.a *= 0.7f + 0.3f * Mathf.Sin(_time * 3f);
            sigil.color = color;
        }

        private void HandleDied()
        {
            if (sigil != null)
            {
                sigil.enabled = false;
            }

            RingBurst.Play(transform.position, 5f, Gold);
            Destroy(gameObject, corpseSeconds);
        }
    }
}
