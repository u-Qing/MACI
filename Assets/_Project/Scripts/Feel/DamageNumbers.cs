using TMPro;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 傷害數字（FR-9.1）：在被打到的目標上方跳出實際扣除量，0.7 秒後消失。
    /// 一般命中白色、部位青色、單次 25 以上金色放大、玩家受傷紅色、回復綠色。
    /// 開場先建好固定數量，用完就從最舊的開始重複使用，戰鬥中不再產生物件（NFR-1）。
    /// </summary>
    public class DamageNumbers : MonoBehaviour
    {
        public const int Capacity = 36;
        public const int BigHit = 25;
        private const float Life = 0.7f;
        private const float Rise = 1f;

        private static readonly Color Normal = new Color(1f, 1f, 1f, 1f);
        private static readonly Color Part = new Color(0.35f, 0.95f, 1f, 1f);
        private static readonly Color Big = new Color(1f, 0.84f, 0.3f, 1f);
        private static readonly Color Hurt = new Color(1f, 0.32f, 0.4f, 1f);
        private static readonly Color Healed = new Color(0.4f, 1f, 0.6f, 1f);

        private sealed class Item
        {
            public TextMeshPro Text;
            public Vector3 From;
            public Color Color;
            public float Scale;
            public float Age;
            public bool Alive;
        }

        private static DamageNumbers _instance;

        private readonly Item[] _items = new Item[Capacity];
        private int _next;

        /// <summary>命中怪物時的顏色。</summary>
        public static Color HitColor(int amount, bool part)
        {
            return amount >= BigHit ? Big : part ? Part : Normal;
        }

        /// <summary>命中時的文字大小倍率：傷害越高越大，上限 1.6。</summary>
        public static float HitScale(int amount)
        {
            return Mathf.Clamp(0.9f + amount * 0.014f, 0.9f, 1.6f);
        }

        public static void ShowHeal(Vector2 position, int amount)
        {
            if (_instance != null && amount > 0)
            {
                _instance.Spawn(position, "+{0}", amount, Healed, 1.25f);
            }
        }

        private void Awake()
        {
            _instance = this;
            TMP_FontAsset font = UiKit.SceneFont();
            for (int i = 0; i < _items.Length; i++)
            {
                var go = new GameObject("DamageNumber");
                go.transform.SetParent(transform, false);
                var text = go.AddComponent<TextMeshPro>();
                if (font != null)
                {
                    text.font = font;
                }

                text.rectTransform.sizeDelta = new Vector2(4f, 1f);
                text.alignment = TextAlignmentOptions.Center;
                text.fontSize = 4.6f;
                text.fontStyle = FontStyles.Bold;
                go.GetComponent<MeshRenderer>().sortingOrder = 120;
                go.SetActive(false);
                _items[i] = new Item { Text = text };
            }
        }

        private void OnEnable()
        {
            CombatSystem.DamageApplied += HandleDamage;
        }

        private void OnDisable()
        {
            CombatSystem.DamageApplied -= HandleDamage;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            var component = target as Component;
            if (component == null)
            {
                return;
            }

            Vector2 position = component.transform.position;
            if (target is PlayerController)
            {
                Spawn(position, "-{0}", amount, Hurt, 1.15f);
                return;
            }

            Spawn(position, "{0}", amount, HitColor(amount, target is BodyPart), HitScale(amount));
        }

        private void Spawn(Vector2 position, string format, int amount, Color color, float scale)
        {
            Item item = _items[_next];
            _next = (_next + 1) % _items.Length;
            if (item == null || item.Text == null)
            {
                return;
            }

            Vector2 jitter = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.45f, 0.75f));
            item.From = new Vector3(position.x + jitter.x, position.y + jitter.y, 0f);
            item.Color = color;
            item.Scale = scale;
            item.Age = 0f;
            item.Alive = true;
            item.Text.SetText(format, amount); // 不產生字串垃圾
            item.Text.gameObject.SetActive(true);
            Apply(item);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            foreach (Item item in _items)
            {
                if (item == null || !item.Alive)
                {
                    continue;
                }

                item.Age += dt;
                if (item.Age >= Life)
                {
                    item.Alive = false;
                    item.Text.gameObject.SetActive(false);
                    continue;
                }

                Apply(item);
            }
        }

        private static void Apply(Item item)
        {
            float t = Mathf.Clamp01(item.Age / Life);
            float eased = 1f - (1f - t) * (1f - t);
            float pop = item.Age < 0.1f ? Mathf.Lerp(1.5f, 1f, item.Age / 0.1f) : 1f;
            item.Text.transform.position = item.From + new Vector3(0f, Rise * eased, 0f);
            item.Text.transform.localScale = Vector3.one * (item.Scale * pop);
            Color color = item.Color;
            color.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            item.Text.color = color;
        }
    }
}
