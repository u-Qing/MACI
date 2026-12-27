using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 會掉落的破洞（紅橘邊）。每一關一個，洞是子物件的觸發區（Pit 圖層），由 MapBuilder 依 levelN_theme.json 建立。
    /// - 玩家踩進去會掉落、扣 10 HP，回到洞邊最後的安全位置；閃避與技能衝刺中可以越過，停在洞上才掉。
    /// - 怪物自己走路會繞開。小怪被推開或撲過頭會掉落，算擊敗，核心掉在洞邊；菁英只會被擋回洞邊。
    /// - Boss 不受影響。
    /// </summary>
    public sealed class PitZone : MonoBehaviour
    {
        [Tooltip("掉落一次扣的 HP；和其他傷害一樣會影響評級")]
        [SerializeField, Min(0)] private int fallDamage = 10;
        [SerializeField, Min(0.1f)] private float fallTime = 0.6f;
        [Tooltip("離洞多遠才記成安全位置")]
        [SerializeField, Min(0.1f)] private float safeDistance = 0.9f;

        [Header("怪物")]
        [Tooltip("最大 HP 不超過這個值的算小怪：一般 20–30、特化 60；菁英 150")]
        [SerializeField, Min(1)] private int smallMaxHp = 100;
        [Tooltip("速度超過自己走路速度的幾倍，才算被推開或撲擊")]
        [SerializeField, Min(1f)] private float pushedSpeedFactor = 1.6f;
        [SerializeField, Min(0.1f)] private float enemyFallTime = 0.45f;

        private const float Smallest = 0.05f;
        private const float PushMemory = 0.12f;

        private sealed class Tracked
        {
            public Vector2 Last;
            public Vector2 Safe;
            public float PushedUntil;
            public bool HasSafe;
            public bool Falling;
        }

        private readonly Dictionary<EnemyBase, Tracked> _enemies = new Dictionary<EnemyBase, Tracked>();
        private readonly List<EnemyBase> _gone = new List<EnemyBase>();
        private PlayerController _player;
        private Vector2 _safePosition;
        private Vector3 _normalScale;
        private bool _hasSafePosition;
        private bool _falling;
        private bool _wasInvulnerable;

        /// <summary>玩家在這一關掉落的次數。</summary>
        public int PlayerFalls { get; private set; }

        /// <summary>掉進洞裡的小怪數。</summary>
        public int EnemyFalls { get; private set; }

        private void FixedUpdate()
        {
            TickEnemies();
            TickPlayer();
        }

        private void OnDisable()
        {
            if (_falling && _player != null)
            {
                Restore();
            }

            _falling = false;
        }

        // ---------------- 玩家 ----------------

        private void TickPlayer()
        {
            if (_falling)
            {
                return;
            }

            if (_player == null)
            {
                _player = PlayerController.Instance;
                _hasSafePosition = false;
            }

            if (_player == null || !_player.IsAlive || _player.IsDodgeInvincible || _player.Dashing)
            {
                return;
            }

            Vector2 position = _player.transform.position;
            if (_hasSafePosition && Footing.IsOverPit(position))
            {
                StartCoroutine(Fall());
            }
            else if (Footing.IsSafe(position, safeDistance))
            {
                _safePosition = position;
                _hasSafePosition = true;
            }
        }

        private IEnumerator Fall()
        {
            _falling = true;
            PlayerFalls++;
            _wasInvulnerable = _player.Invulnerable;
            _player.Invulnerable = true;
            _normalScale = _player.transform.localScale;
            Vector2 hole = _player.transform.position;
            AudioManager.PlaySfx(Sfx.Dodge);
            for (float time = 0f; time < fallTime && _player != null; time += Time.deltaTime)
            {
                _player.Teleport(hole); // 掉落時不能移動
                _player.transform.localScale = _normalScale * Mathf.Max(Smallest, 1f - time / fallTime);
                yield return null;
            }

            if (_player != null)
            {
                _player.Teleport(_safePosition);
                Restore();
                CombatSystem.ApplyDamage(_player, fallDamage); // 之後沿用原本的受擊無敵
            }

            _falling = false;
        }

        private void Restore()
        {
            _player.transform.localScale = _normalScale;
            _player.Invulnerable = _wasInvulnerable;
        }

        // ---------------- 怪物 ----------------

        private void TickEnemies()
        {
            for (int i = 0; i < EnemyBase.All.Count; i++)
            {
                EnemyBase enemy = EnemyBase.All[i];
                if (enemy != null && enemy.IsAlive && !_enemies.ContainsKey(enemy))
                {
                    _enemies.Add(enemy, new Tracked { Last = enemy.Position });
                }
            }

            _gone.Clear();
            foreach (KeyValuePair<EnemyBase, Tracked> pair in _enemies)
            {
                if (pair.Key == null || !pair.Key.IsAlive)
                {
                    _gone.Add(pair.Key);
                }
                else if (!pair.Value.Falling)
                {
                    Tick(pair.Key, pair.Value);
                }
            }

            foreach (EnemyBase enemy in _gone)
            {
                _enemies.Remove(enemy);
            }
        }

        private void Tick(EnemyBase enemy, Tracked state)
        {
            Vector2 position = enemy.Position;
            float speed = (position - state.Last).magnitude / Time.fixedDeltaTime;
            state.Last = position;
            if (speed > enemy.Data.moveSpeed * pushedSpeedFactor)
            {
                state.PushedUntil = Time.time + PushMemory;
            }

            if (!Footing.IsOverPit(position))
            {
                state.Safe = position;
                state.HasSafe = true;
                return;
            }

            if (!state.HasSafe)
            {
                return;
            }

            if (enemy.MaxHp <= smallMaxHp && Time.time < state.PushedUntil)
            {
                state.Falling = true;
                StartCoroutine(Fall(enemy, state));
                return;
            }

            EnemyTools.Teleport(enemy, state.Safe);
            state.Last = state.Safe;
        }

        private IEnumerator Fall(EnemyBase enemy, Tracked state)
        {
            EnemyFalls++;
            Vector2 hole = enemy.Position;
            Vector3 scale = enemy.transform.localScale;
            for (float time = 0f; time < enemyFallTime && enemy != null && enemy.IsAlive; time += Time.deltaTime)
            {
                EnemyTools.Teleport(enemy, hole);
                enemy.transform.localScale = scale * Mathf.Max(Smallest, 1f - time / enemyFallTime);
                yield return null;
            }

            if (enemy != null && enemy.IsAlive)
            {
                EnemyTools.Teleport(enemy, state.Safe); // 先移回洞邊，核心才撿得到
                enemy.Kill();
            }
        }
    }
}
