using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 製造假分身：過擬合幻影、位址轉換幽靈、Boss 拜占庭崩解體。分身物件重複使用，不會在戰鬥中一直建立。
    /// Boss 的部位被破壞時，分身全部消失。
    /// </summary>
    public class DecoyCaster : MonoBehaviour
    {
        [SerializeField, Min(1)] private int count = 2;
        [SerializeField, Min(1)] private int decoyHp = 20;
        [SerializeField, Min(0.5f)] private float cooldown = 9f;
        [SerializeField, Min(0.5f)] private float lifetime = 6f;
        [SerializeField, Min(0.5f)] private float orbitRadius = 2.4f;
        [SerializeField, Min(0.1f)] private float colliderRadius = 0.5f;

        private Decoy[] _decoys = new Decoy[0];
        private EnemyBase _enemy;
        private BossController _boss;
        private float _timer;

        private bool Ready
        {
            get { return _boss != null ? _boss.StateName == "Active" : _enemy != null && _enemy.IsActive; }
        }

        private void Start()
        {
            _enemy = GetComponent<EnemyBase>();
            _boss = GetComponent<BossController>();
            if (_boss != null)
            {
                _boss.OnPartBroken += HandlePartBroken;
                _boss.OnDied += VanishAll;
            }

            var visual = GetComponent<CharacterVisual>();
            if (visual == null)
            {
                enabled = false;
                return;
            }

            _decoys = new Decoy[count];
            for (int i = 0; i < count; i++)
            {
                _decoys[i] = Decoy.Create(visual, colliderRadius);
            }

            _timer = Mathf.Min(2f, cooldown * 0.4f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !Ready)
            {
                return;
            }

            _timer -= dt;
            if (_timer > 0f)
            {
                return;
            }

            _timer = cooldown;
            AudioManager.PlaySfx(Sfx.Decoy);
            float start = UnityEngine.Random.Range(0f, 360f);
            for (int i = 0; i < _decoys.Length; i++)
            {
                if (_decoys[i] != null)
                {
                    _decoys[i].Appear(start + 360f * i / _decoys.Length, orbitRadius, decoyHp, lifetime);
                }
            }
        }

        public System.Collections.Generic.IReadOnlyList<Decoy> Decoys
        {
            get { return _decoys; }
        }

        /// <summary>補滿分身並重新計時（Boss 技能使用）；自動召喚的時間往後延，技能期間位置才不會跳動。</summary>
        public void Refill(float seconds)
        {
            float start = UnityEngine.Random.Range(0f, 360f);
            for (int i = 0; i < _decoys.Length; i++)
            {
                if (_decoys[i] != null)
                {
                    _decoys[i].Appear(start + 360f * i / _decoys.Length, orbitRadius, decoyHp, seconds);
                }
            }

            _timer = Mathf.Max(cooldown, seconds + 2f);
        }

        /// <summary>任一個存在中的分身；沒有時回傳 null。</summary>
        public Decoy AnyActive()
        {
            foreach (Decoy decoy in _decoys)
            {
                if (decoy != null && decoy.IsAlive)
                {
                    return decoy;
                }
            }

            return null;
        }

        private void HandlePartBroken(BodyPart part)
        {
            VanishAll();
            _timer = cooldown;
        }

        private void VanishAll()
        {
            foreach (Decoy decoy in _decoys)
            {
                if (decoy != null)
                {
                    decoy.Vanish();
                }
            }
        }

        private void OnDestroy()
        {
            if (_boss != null)
            {
                _boss.OnPartBroken -= HandlePartBroken;
                _boss.OnDied -= VanishAll;
            }

            foreach (Decoy decoy in _decoys)
            {
                if (decoy != null)
                {
                    Destroy(decoy.gameObject);
                }
            }
        }
    }
}
