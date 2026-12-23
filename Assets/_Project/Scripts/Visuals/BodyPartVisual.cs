using UnityEngine;

namespace CyberInvasion
{
    /// <summary>Boss 部位外觀：受擊閃白；破壞後換成碎裂的圖，電火花明暗閃爍（FR-4.2）。</summary>
    [RequireComponent(typeof(BodyPart))]
    public class BodyPartVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer partRenderer;
        [SerializeField] private SpriteRenderer flash;
        [SerializeField] private Sprite brokenSprite;

        private BodyPart _part;
        private float _flashLeft;
        private bool _shownBroken;

        private void Awake()
        {
            _part = GetComponent<BodyPart>();
            if (flash != null)
            {
                flash.enabled = false;
            }
        }

        private void OnEnable()
        {
            _part.OnHpChanged += HandleHp;
        }

        private void OnDisable()
        {
            _part.OnHpChanged -= HandleHp;
        }

        private void HandleHp(int hp, int max)
        {
            _flashLeft = hp <= 0 ? 0.25f : 0.08f;
        }

        private void LateUpdate()
        {
            if (flash != null)
            {
                _flashLeft -= Time.deltaTime;
                flash.enabled = _flashLeft > 0f;
                flash.color = new Color(1f, 1f, 1f, 0.85f * Mathf.Clamp01(_flashLeft / 0.08f));
            }

            if (!_part.IsBroken || partRenderer == null)
            {
                return;
            }

            if (!_shownBroken)
            {
                _shownBroken = true;
                if (brokenSprite != null)
                {
                    partRenderer.sprite = brokenSprite;
                }
            }

            float spark = Mathf.PerlinNoise(Time.time * 9f, transform.position.x) > 0.45f ? 0.9f : 0.6f;
            partRenderer.color = new Color(spark, spark, spark, 1f);
        }
    }
}
