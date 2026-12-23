using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 低血量警示（FR-9.12）：HP 剩三成以下時，剛掉進低血量與每次再受傷都播三下心跳。
    /// 畫面邊緣的紅色暈影由 HudExtras 負責，用同一個門檻，越低越明顯。由 LevelExtras 建立。
    /// </summary>
    public class LowHpAlert : MonoBehaviour
    {
        public const float LowRatio = 0.3f;
        public const int Beats = 3;
        private const float BeatSeconds = 0.9f;

        private PlayerController _player;
        private int _lastHp;
        private int _beatsLeft;
        private float _beatLeft;

        public static bool IsLow(int hp, int maxHp)
        {
            return hp > 0 && maxHp > 0 && hp <= maxHp * LowRatio;
        }

        private void Start()
        {
            _player = PlayerController.Instance;
            _lastHp = _player != null ? _player.Hp : 0;
        }

        private void Update()
        {
            GameStateManager state = GameStateManager.Instance;
            if (_player == null || (state != null && state.State != GameState.Gameplay))
            {
                return; // 暫停與結算時不出聲，回到戰鬥再接著播
            }

            int hp = _player.Hp;
            if (!IsLow(hp, _player.MaxHp))
            {
                _beatsLeft = 0;
            }
            else if (hp < _lastHp)
            {
                _beatsLeft = Beats;
                _beatLeft = 0f;
            }

            _lastHp = hp;
            if (_beatsLeft <= 0)
            {
                return;
            }

            _beatLeft -= Time.unscaledDeltaTime;
            if (_beatLeft <= 0f)
            {
                _beatsLeft--;
                _beatLeft = BeatSeconds;
                AudioManager.PlaySfx(Sfx.LowHp);
            }
        }
    }
}
