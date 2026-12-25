using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 讓小怪暫時找錯目標（FR-12）：幻影的分身把小怪引到分身的位置，獵手的「斷線重連」讓小怪暫時找不到玩家。
    /// 只影響小怪的移動與瞄準；Boss 與已經射出的子彈不受影響。
    /// </summary>
    public static class Lure
    {
        private static Vector2 _position;
        private static float _until;
        private static float _hiddenUntil;

        /// <summary>小怪目前把 Position 當成目標。</summary>
        public static bool Active
        {
            get { return Time.time < _until; }
        }

        public static Vector2 Position
        {
            get { return _position; }
        }

        /// <summary>小怪目前找不到玩家。</summary>
        public static bool Hidden
        {
            get { return Time.time < _hiddenUntil; }
        }

        public static void Set(Vector2 position, float seconds)
        {
            _position = position;
            _until = Time.time + seconds;
        }

        public static void Clear()
        {
            _until = 0f;
        }

        public static void Hide(float seconds)
        {
            _hiddenUntil = Time.time + seconds;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _until = 0f;
            _hiddenUntil = 0f;
        }
    }
}
