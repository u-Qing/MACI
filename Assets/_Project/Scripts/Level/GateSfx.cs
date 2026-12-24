using UnityEngine;

namespace CyberInvasion
{
    /// <summary>閘門開關時播放音效，掛在 Gate 上。</summary>
    [RequireComponent(typeof(Gate))]
    public class GateSfx : MonoBehaviour
    {
        private Gate _gate;
        private bool _wasOpen;

        private void Start()
        {
            _gate = GetComponent<Gate>();
            _wasOpen = _gate.IsOpen;
        }

        private void Update()
        {
            if (_gate.IsOpen == _wasOpen)
            {
                return;
            }

            _wasOpen = _gate.IsOpen;
            AudioManager.PlaySfx(_wasOpen ? Sfx.GateOpen : Sfx.GateClose);
        }
    }
}
