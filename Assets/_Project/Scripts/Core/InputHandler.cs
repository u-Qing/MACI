using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 統一輸入（SDD §2.2、§3.2）。使用舊版 Input Manager，Player Settings 的
    /// Active Input Handling 必須是 Both。
    /// 所有屬性都在讀取時才查詢 Input，所以不管其他腳本的 Update 先後，同一幀讀到的值都一致；
    /// AimWorld 在攝影機（執行順序 -100）移動之後讀取，準星與彈道一致（規格補充 C）。
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class InputHandler : MonoBehaviour
    {
        [SerializeField] private KeyCode dodgeKey = KeyCode.Space;
        [SerializeField] private KeyCode skillQKey = KeyCode.Q;
        [SerializeField] private KeyCode skillEKey = KeyCode.E;
        [SerializeField] private KeyCode skillRKey = KeyCode.R;
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

#if !ENABLE_LEGACY_INPUT_MANAGER
        private static bool _warnedNoLegacyInput;
#endif
        private Camera _camera;

        public static InputHandler Instance { get; private set; }

        /// <summary>false 時移動、射擊、閃避、技能都讀成「沒有輸入」；暫停鍵不受影響。</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>WASD／方向鍵，斜向已正規化（TC-MOV-01）。</summary>
        public Vector2 Move
        {
            get
            {
                if (!InputEnabled || !LegacyInputAvailable())
                {
                    return Vector2.zero;
                }

                Vector2 value = new Vector2(ReadAxis("Horizontal"), ReadAxis("Vertical"));
                return value.sqrMagnitude > 1f ? value.normalized : value;
            }
        }

        /// <summary>滑鼠指到的世界座標（z = 0 平面）。暫停時仍會更新。</summary>
        public Vector2 AimWorld
        {
            get
            {
                Camera cam = GetCamera();
                if (cam == null)
                {
                    return Vector2.zero;
                }

                Vector3 mouse = ReadMousePosition();
                mouse.z = -cam.transform.position.z;
                Vector3 world = cam.ScreenToWorldPoint(mouse);
                return new Vector2(world.x, world.y);
            }
        }

        public bool FireHeld
        {
            get { return InputEnabled && ReadMouseButton(0); }
        }

        public bool DodgePressed
        {
            get { return InputEnabled && ReadKeyDown(dodgeKey); }
        }

        public bool SkillQ
        {
            get { return InputEnabled && ReadKeyDown(skillQKey); }
        }

        public bool SkillE
        {
            get { return InputEnabled && ReadKeyDown(skillEKey); }
        }

        public bool SkillR
        {
            get { return InputEnabled && ReadKeyDown(skillRKey); }
        }

        /// <summary>ESC。不受 InputEnabled 影響，暫停中也能按。</summary>
        public bool PausePressed
        {
            get { return ReadKeyDown(pauseKey); }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private Camera GetCamera()
        {
            if (_camera == null || !_camera.isActiveAndEnabled)
            {
                _camera = Camera.main;
            }

            return _camera;
        }

        private static bool LegacyInputAvailable()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return true;
#else
            if (!_warnedNoLegacyInput)
            {
                _warnedNoLegacyInput = true;
                Debug.LogError("舊版 Input Manager 未啟用：請到 Edit > Project Settings > Player > Active Input Handling 改成 Both，或執行選單 CyberInvasion/1 專案設定。");
            }

            return false;
#endif
        }

        private static float ReadAxis(string axis)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetAxisRaw(axis);
#else
            return 0f;
#endif
        }

        private static bool ReadKeyDown(KeyCode key)
        {
            if (!LegacyInputAvailable())
            {
                return false;
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }

        private static bool ReadMouseButton(int button)
        {
            if (!LegacyInputAvailable())
            {
                return false;
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(button);
#else
            return false;
#endif
        }

        private static Vector3 ReadMousePosition()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Vector3.zero;
#endif
        }
    }
}
