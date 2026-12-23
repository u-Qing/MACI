using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 怪物頭上的血條（FR-9.3）：第一次受傷後出現，3 秒沒再受傷就隱藏。特化、菁英較寬並換顏色。
    /// 場上還有分身時不顯示，避免血條直接指出本體。血條獨立於怪物物件，不受怪物縮放與左右翻轉影響。
    /// </summary>
    public class EnemyHealthBars : MonoBehaviour
    {
        public const float ShowSeconds = 3f;
        private const float Height = 0.1f;

        private static readonly Color Back = new Color(0.02f, 0.03f, 0.08f, 0.85f);
        private static readonly Color Common = new Color(1f, 0.36f, 0.42f, 1f);
        private static readonly Color Special = new Color(1f, 0.6f, 0.95f, 1f);
        private static readonly Color Elite = new Color(1f, 0.82f, 0.3f, 1f);

        private sealed class Bar
        {
            public GameObject Root;
            public SpriteRenderer Back;
            public SpriteRenderer Fill;
            public EnemyBase Enemy;
            public DecoyCaster Decoys;
            public float Width;
            public float Lift;
            public float Left;
        }

        private readonly Dictionary<EnemyBase, Bar> _used = new Dictionary<EnemyBase, Bar>();
        private readonly Stack<Bar> _free = new Stack<Bar>();
        private readonly List<EnemyBase> _done = new List<EnemyBase>();
        private Sprite _white;

        /// <summary>依最大 HP 判斷大小：一般 0.9、特化（60 以上）1.2、菁英（120 以上）1.6。</summary>
        public static float WidthFor(int maxHp)
        {
            return maxHp >= 120 ? 1.6f : maxHp >= 60 ? 1.2f : 0.9f;
        }

        private void Awake()
        {
            Texture2D texture = Texture2D.whiteTexture;
            _white = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0f, 0.5f), texture.width);
            for (int i = 0; i < 12; i++)
            {
                _free.Push(CreateBar());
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

        private Bar CreateBar()
        {
            var root = new GameObject("EnemyBar");
            root.transform.SetParent(transform, false);
            var bar = new Bar { Root = root };
            bar.Back = Layer(root.transform, "Back", Back, 40);
            bar.Fill = Layer(root.transform, "Fill", Common, 41);
            root.SetActive(false);
            return bar;
        }

        private SpriteRenderer Layer(Transform parent, string objectName, Color color, int order)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = _white;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = order;
            return spriteRenderer;
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            var enemy = target as EnemyBase;
            if (enemy == null || !enemy.IsAlive)
            {
                return;
            }

            Bar bar;
            if (!_used.TryGetValue(enemy, out bar))
            {
                bar = _free.Count > 0 ? _free.Pop() : CreateBar();
                Assign(bar, enemy);
                _used[enemy] = bar;
            }

            bar.Left = ShowSeconds;
            Place(bar);
        }

        private static void Assign(Bar bar, EnemyBase enemy)
        {
            bar.Enemy = enemy;
            bar.Decoys = enemy.GetComponent<DecoyCaster>();
            bar.Width = WidthFor(enemy.MaxHp);
            bar.Lift = bar.Width >= 1.6f ? 1.15f : bar.Width >= 1.2f ? 0.95f : 0.78f;
            bar.Fill.color = bar.Width >= 1.6f ? Elite : bar.Width >= 1.2f ? Special : Common;
            float left = -bar.Width * 0.5f;
            bar.Back.transform.localPosition = new Vector3(left - 0.03f, 0f, 0f);
            bar.Back.transform.localScale = new Vector3(bar.Width + 0.06f, Height + 0.06f, 1f);
            bar.Fill.transform.localPosition = new Vector3(left, 0f, 0f);
        }

        private static void Place(Bar bar)
        {
            bool hidden = bar.Decoys != null && bar.Decoys.AnyActive() != null;
            if (bar.Root.activeSelf == hidden)
            {
                bar.Root.SetActive(!hidden);
            }

            Vector3 position = bar.Enemy.transform.position;
            bar.Root.transform.position = new Vector3(position.x, position.y + bar.Lift, 0f);
            float ratio = bar.Enemy.MaxHp > 0 ? Mathf.Clamp01((float)bar.Enemy.Hp / bar.Enemy.MaxHp) : 0f;
            bar.Fill.transform.localScale = new Vector3(bar.Width * ratio, Height, 1f);
        }

        private void LateUpdate()
        {
            if (_used.Count == 0)
            {
                return;
            }

            _done.Clear();
            foreach (KeyValuePair<EnemyBase, Bar> pair in _used)
            {
                Bar bar = pair.Value;
                bar.Left -= Time.deltaTime;
                if (pair.Key == null || !pair.Key.IsAlive || bar.Left <= 0f)
                {
                    _done.Add(pair.Key);
                    continue;
                }

                Place(bar);
            }

            foreach (EnemyBase enemy in _done)
            {
                Bar bar = _used[enemy];
                _used.Remove(enemy);
                bar.Enemy = null;
                bar.Decoys = null;
                bar.Root.SetActive(false);
                _free.Push(bar);
            }
        }
    }
}
