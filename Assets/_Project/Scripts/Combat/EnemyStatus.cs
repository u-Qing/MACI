using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 角色技能對怪物與 Boss 的暫時影響（FR-12）：暈眩、減速、受傷增加、推開。第一次受到影響時自動加上。
    /// 同一種影響重複發生時取較長的時間與較強的效果；Boss 不會被暈眩或推開。
    /// </summary>
    public sealed class EnemyStatus : MonoBehaviour
    {
        private float _stunLeft;
        private float _slow = 1f;
        private float _slowLeft;
        private float _taken = 1f;
        private float _takenLeft;
        private Vector2 _push;
        private float _pushLeft;

        public bool Stunned
        {
            get { return _stunLeft > 0f; }
        }

        /// <summary>移動速度倍率。</summary>
        public float Speed
        {
            get { return _slowLeft > 0f ? _slow : 1f; }
        }

        /// <summary>受到的傷害倍率。</summary>
        public float Taken
        {
            get { return _takenLeft > 0f ? _taken : 1f; }
        }

        /// <summary>被推開的速度。</summary>
        public Vector2 Push
        {
            get { return _pushLeft > 0f ? _push : Vector2.zero; }
        }

        /// <summary>找出目標所屬怪物或 Boss 的狀態；玩家與護盾回傳 null。</summary>
        public static EnemyStatus For(IDamageable target)
        {
            var enemy = target as EnemyBase;
            if (enemy != null)
            {
                return enemy.IsAlive ? enemy.Affect() : null;
            }

            var part = target as BodyPart;
            BossController boss = part != null ? part.Boss : target as BossController;
            return boss != null && boss.IsAlive ? boss.Affect() : null;
        }

        /// <summary>受傷倍率換算後的傷害，至少 1。</summary>
        public static int Scale(EnemyStatus status, int amount)
        {
            return status == null || amount <= 0 || Mathf.Approximately(status.Taken, 1f)
                ? amount : Mathf.Max(1, Mathf.RoundToInt(amount * status.Taken));
        }

        public void Stun(float seconds)
        {
            _stunLeft = Mathf.Max(_stunLeft, seconds);
        }

        /// <param name="speed">剩下的速度比例，0.6 = 減速 40%。</param>
        public void Slow(float speed, float seconds)
        {
            _slow = _slowLeft > 0f ? Mathf.Min(_slow, speed) : speed;
            _slowLeft = Mathf.Max(_slowLeft, seconds);
        }

        /// <param name="taken">受傷倍率，1.15 = +15%。</param>
        public void Expose(float taken, float seconds)
        {
            _taken = _takenLeft > 0f ? Mathf.Max(_taken, taken) : taken;
            _takenLeft = Mathf.Max(_takenLeft, seconds);
        }

        /// <summary>往 direction 推開 distance 單位；撞到牆就停。</summary>
        public void Shove(Vector2 direction, float distance)
        {
            const float Seconds = 0.16f;
            if (distance <= 0f || direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            _push = direction.normalized * (distance / Seconds);
            _pushLeft = Seconds;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _stunLeft = Mathf.Max(0f, _stunLeft - dt);
            _slowLeft = Mathf.Max(0f, _slowLeft - dt);
            _takenLeft = Mathf.Max(0f, _takenLeft - dt);
            _pushLeft = Mathf.Max(0f, _pushLeft - dt);
        }
    }
}
