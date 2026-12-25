using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>菁英詞綴的種類。</summary>
    public enum AffixKind
    {
        Speed,
        Shield,
        Burst
    }

    /// <summary>菁英詞綴的規則（FR-13.3，純函式，EditMode 測試）。</summary>
    public static class AffixRules
    {
        public const float SpeedBonus = 1.3f;
        public const int ShieldAmount = 30;
        public const float BurstDelay = 0.8f;
        public const float BurstRadius = 1.8f;
        public const int BurstDamage = 10;

        /// <summary>一波出現詞綴的機率。</summary>
        public const float Chance = 0.6f;

        private static readonly AffixKind[] Kinds = { AffixKind.Speed, AffixKind.Shield, AffixKind.Burst };

        /// <summary>這種怪物能不能帶這個詞綴。</summary>
        /// <param name="kind">圖鑑的分類：近戰、遠程、特化可以帶；菁英、Boss 與不在圖鑑裡的（小蠕蟲）不行。</param>
        public static bool Allows(string id, string kind, AffixKind affix)
        {
            if (kind != "近戰" && kind != "遠程" && kind != "特化")
            {
                return false;
            }

            switch (id)
            {
                case "zero_day":
                    return false; // 光圈會洩漏隱形的位置
                case "logic_bomb":
                    return affix == AffixKind.Shield; // 不移動，也已經會爆炸
                case "null_pointer":
                    return affix != AffixKind.Burst;
                case "firewall_stalker":
                    return affix != AffixKind.Shield;
                default:
                    return true;
            }
        }

        /// <summary>這一波選哪一隻、哪個詞綴；這一波沒有時回傳 false。</summary>
        /// <param name="ids">這一波每隻怪物的 id。</param>
        /// <param name="kindOf">id → 圖鑑分類；不在圖鑑裡時回傳 null。</param>
        /// <param name="random">傳入 n，回傳 0 到 n−1 的亂數。</param>
        public static bool Pick(IList<string> ids, Func<string, string> kindOf, Func<int, int> random, out int index, out AffixKind affix)
        {
            index = -1;
            affix = AffixKind.Speed;
            if (random(100) >= Mathf.RoundToInt(Chance * 100f))
            {
                return false;
            }

            affix = Kinds[random(Kinds.Length)];
            var pool = new List<int>();
            for (int i = 0; i < ids.Count; i++)
            {
                if (Allows(ids[i], kindOf(ids[i]), affix))
                {
                    pool.Add(i);
                }
            }

            if (pool.Count == 0)
            {
                return false;
            }

            index = pool[random(pool.Count)];
            return true;
        }
    }

    /// <summary>帶詞綴的怪物：腳下有對應顏色的光圈。</summary>
    [RequireComponent(typeof(EnemyBase))]
    public sealed class EliteAffix : MonoBehaviour
    {
        private EnemyBase _enemy;
        private EnemyModifiers _modifiers;
        private SpriteRenderer _ring;
        private SkillFx _art;
        private Vector2 _last;
        private float _trailLeft;

        public AffixKind Kind { get; private set; }

        public static Color ColorOf(AffixKind kind)
        {
            switch (kind)
            {
                case AffixKind.Speed:
                    return new Color(0.2f, 0.95f, 1f, 1f);
                case AffixKind.Shield:
                    return new Color(0.35f, 0.55f, 1f, 1f);
                default:
                    return new Color(1f, 0.6f, 0.15f, 1f);
            }
        }

        public static EliteAffix Add(EnemyBase enemy, AffixKind kind)
        {
            var affix = enemy.gameObject.AddComponent<EliteAffix>();
            affix.Kind = kind;
            affix._enemy = enemy;
            affix._modifiers = EnemyModifiers.For(enemy);
            if (kind == AffixKind.Speed)
            {
                affix._modifiers.Speed = AffixRules.SpeedBonus;
            }
            else if (kind == AffixKind.Shield)
            {
                affix._modifiers.Shield = AffixRules.ShieldAmount;
            }
            else
            {
                enemy.OnDied += affix.HandleDied;
            }

            affix.CreateRing();
            return affix;
        }

        private void CreateRing()
        {
            // 怪物出現時會由小變大，所以用本身的座標與大小，不換算目前的縮放
            var circle = GetComponent<CircleCollider2D>();
            float radius = circle != null ? circle.radius : 0.45f;
            _art = SkillFx.Hold("affix_" + Kind.ToString().ToLowerInvariant(), _enemy.Position, 1f, -5, transform);
            _art.transform.localPosition = new Vector3(0f, -radius, 0f);
            _art.transform.localScale = Vector3.one * Mathf.Clamp(radius * 2f, 0.7f, 1.4f);
            _art.Fps = Kind == AffixKind.Speed ? 10f : 8f;
            if (_art.Ready)
            {
                return;
            }

            var go = new GameObject("AffixRing");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            _ring = go.AddComponent<SpriteRenderer>();
            _ring.sprite = RingEffect.RingSprite;
            _ring.color = ColorOf(Kind);
            _ring.sortingOrder = -5;
            float size = 1.6f / Mathf.Max(0.01f, _ring.sprite.bounds.size.x);
            go.transform.localScale = new Vector3(size, size * 0.6f, 1f); // 壓扁，看起來在地上
        }

        private void Update()
        {
            bool gone = Kind == AffixKind.Shield && _modifiers.Shield <= 0;
            if (_art.Ready)
            {
                _art.Paint(Color.white, gone ? 0f : 1f);
                Trail();
                return;
            }

            Color color = _ring.color;
            color.a = gone ? 0f : 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
            _ring.color = color;
        }

        /// <summary>加速的怪物移動時的拖尾。</summary>
        private void Trail()
        {
            _trailLeft -= Time.deltaTime;
            if (Kind != AffixKind.Speed || _trailLeft > 0f)
            {
                return;
            }

            _trailLeft = 0.3f;
            Vector2 moved = _enemy.Position - _last;
            _last = _enemy.Position;
            if (moved.magnitude > 0.35f && moved.magnitude < 5f)
            {
                SkillFx.Play("affix_speed_trail", _enemy.Position, 0.3f, VectorUtil.Angle(moved), 0.8f, SkillFx.Under, null, _enemy.transform);
            }
        }

        private void HandleDied(EnemyBase enemy)
        {
            enemy.OnDied -= HandleDied;
            bool ended = LevelManager.Instance != null && LevelManager.Instance.Ended;
            if (!ended)
            {
                AffixBlast.Place(enemy.Position, DamageSource.From(enemy, DamageWay.Blast));
            }
        }

        private void OnDestroy()
        {
            if (_enemy != null)
            {
                _enemy.OnDied -= HandleDied;
            }
        }
    }

    /// <summary>爆裂詞綴：倒下的位置先顯示範圍，0.8 秒後爆炸。</summary>
    public sealed class AffixBlast : MonoBehaviour
    {
        private FloorMark _mark;
        private DamageSource _source;
        private float _time;

        public static void Place(Vector2 position, DamageSource source)
        {
            FloorMark mark = FloorMark.Circle(position, AffixRules.BurstRadius);
            var blast = mark.gameObject.AddComponent<AffixBlast>();
            blast._mark = mark;
            blast._source = source;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            _mark.Warn(_time / AffixRules.BurstDelay);
            if (_time < AffixRules.BurstDelay)
            {
                return;
            }

            EnemyTools.HitPlayer(_mark.Area.Center, AffixRules.BurstRadius, AffixRules.BurstDamage, _source);
            if (SkillFx.Play("affix_explode", _mark.Area.Center, 0.4f) == null)
            {
                RingBurst.Play(_mark.Area.Center, AffixRules.BurstRadius, EliteAffix.ColorOf(AffixKind.Burst));
            }

            SkillMedia.Play("affix_burst", Sfx.PartBreak);
            _mark.Dangerous = false;
            FadeMark.Play(_mark);
            Destroy(this);
        }
    }
}
