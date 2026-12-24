using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 兩點之間來回移動的規則（純計算，EditMode 測試）。到端點停 pause 秒再折返；
    /// 前方有人就停住，等超過 patience 秒便往回走，所以不會把角色頂在牆上。
    /// </summary>
    public sealed class ShuttleMotion
    {
        private readonly float _length;
        private readonly float _speed;
        private readonly float _pause;
        private readonly float _patience;
        private float _pauseLeft;
        private float _waited;

        public ShuttleMotion(float length, float speed, float pause, float patience)
        {
            _length = Mathf.Max(0f, length);
            _speed = Mathf.Max(0f, speed);
            _pause = Mathf.Max(0f, pause);
            _patience = Mathf.Max(0f, patience);
            Direction = 1;
        }

        /// <summary>離起點多遠（0 到路線長度）。</summary>
        public float Position { get; private set; }

        /// <summary>1 = 往終點，-1 = 往起點。</summary>
        public int Direction { get; private set; }

        /// <summary>推進 deltaTime，回傳新的位置。</summary>
        /// <param name="blocked">移動方向的前方有人。</param>
        public float Tick(float deltaTime, bool blocked)
        {
            if (deltaTime <= 0f || _length <= 0f)
            {
                return Position;
            }

            if (_pauseLeft > 0f)
            {
                _pauseLeft -= deltaTime;
                return Position;
            }

            if (blocked)
            {
                _waited += deltaTime;
                if (_waited >= _patience)
                {
                    _waited = 0f;
                    Direction = -Direction;
                }

                return Position;
            }

            _waited = 0f;
            Position = Mathf.Clamp(Position + Direction * _speed * deltaTime, 0f, _length);
            bool atEnd = Direction > 0 ? Position >= _length : Position <= 0f;
            if (atEnd)
            {
                Direction = -Direction;
                _pauseLeft = _pause;
            }

            return Position;
        }
    }
}
