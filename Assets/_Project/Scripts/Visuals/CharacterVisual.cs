using UnityEngine;
using UnityEngine.Rendering;

namespace CyberInvasion
{
    /// <summary>
    /// 角色外觀的共用部分：走路影格、看向目標的臉、受擊閃白、呼吸與擠壓、依 y 排前後。
    /// 只改 Body 子物件與圖層，不碰碰撞體、剛體與數值；顏色、閃爍仍由原本的程式控制，臉部跟著 Body。
    /// </summary>
    public abstract class CharacterVisual : MonoBehaviour
    {
        [SerializeField] protected SpriteRenderer body;
        [SerializeField] protected SpriteRenderer face;
        [SerializeField] protected SpriteRenderer flash;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite[] moveSprites = new Sprite[0];
        [SerializeField] private Sprite faceNormal;
        [SerializeField] private Sprite faceCharge;
        [SerializeField, Min(0f)] private float framesPerSecond = 10f;
        [Tooltip("眼睛最多移動多少（Body 的本地單位）。")]
        [SerializeField] private Vector2 lookRange = new Vector2(0.03f, 0.025f);
        [SerializeField, Range(0f, 0.1f)] private float breathe = 0.02f;
        [Tooltip("腳底相對於中心的 y，用來排前後與固定腳的位置。")]
        [SerializeField] private float footOffset = -0.45f;

        private SortingGroup _group;
        private Vector3 _bodyScale = Vector3.one;
        private Vector3 _bodyPosition;
        private Vector2 _look;
        private float _frameTime;
        private float _breatheTime;
        private float _flashLeft;
        private float _flashDuration = 0.08f;
        private float _flashAlpha = 0.85f;
        private float _punch;
        private float _tilt;
        private float _shownAlpha = 1f;

        /// <summary>排前後的基準高度（玩家的 y）；地圖很大時，畫面內的角色與掩體仍分得出前後。</summary>
        public static float ReferenceY
        {
            get { return PlayerController.Instance != null ? PlayerController.Instance.transform.position.y : 0f; }
        }

        /// <summary>整體透明度（隱形怪物用）。</summary>
        public float Alpha { get; set; } = 1f;

        /// <summary>整體顏色（逾時升級變紅）。</summary>
        public Color Tint { get; set; } = Color.white;

        public SpriteRenderer BodyRenderer
        {
            get { return body; }
        }

        public SpriteRenderer FaceRenderer
        {
            get { return face; }
        }

        protected virtual void Awake()
        {
            _group = GetComponent<SortingGroup>();
            if (body != null)
            {
                _bodyScale = body.transform.localScale;
                _bodyPosition = body.transform.localPosition;
            }

            _breatheTime = Random.Range(0f, 6f); // 同一波怪物不要同步呼吸
            _frameTime = Random.Range(0f, 6f);
            if (flash != null)
            {
                flash.enabled = false;
            }
        }

        /// <summary>換成另一個角色的圖（FR-11.1）；圖的大小與中心要和原本相同。</summary>
        protected void UseSprites(Sprite idle, Sprite[] moves, Sprite faceSprite)
        {
            idleSprite = idle;
            moveSprites = moves;
            faceNormal = faceSprite;
            faceCharge = faceSprite;
            if (body != null)
            {
                body.sprite = idle;
            }
        }

        /// <summary>閃白 seconds 秒，逐漸淡出。</summary>
        protected void Flash(float alpha, float seconds)
        {
            _flashAlpha = alpha;
            _flashDuration = Mathf.Max(0.01f, seconds);
            _flashLeft = _flashDuration;
        }

        /// <summary>擠壓一下再彈回（受擊、開火）；負值為拉長。</summary>
        protected void Punch(float amount)
        {
            _punch = Mathf.Abs(amount) > Mathf.Abs(_punch) ? amount : _punch;
        }

        /// <param name="moveSpeed">影格播放倍率；0 = 待機，負值 = 倒著走。</param>
        /// <param name="toTarget">看向的方向（世界座標）。</param>
        /// <param name="tilt">傾斜角度（度）。</param>
        /// <param name="shake">抖動幅度（單位）。</param>
        protected void Animate(float dt, float moveSpeed, Vector2 toTarget, bool charging, float tilt, float shake)
        {
            if (body == null)
            {
                return;
            }

            if (Mathf.Abs(moveSpeed) > 0.01f && moveSprites.Length > 0)
            {
                _frameTime += dt * framesPerSecond * Mathf.Abs(moveSpeed);
                body.sprite = moveSprites[VisualMath.FrameIndex(_frameTime, moveSprites.Length, moveSpeed < 0f)];
            }
            else if (idleSprite != null)
            {
                body.sprite = idleSprite;
            }

            float smooth = 1f - Mathf.Exp(-14f * dt);
            _look = Vector2.Lerp(_look, VisualMath.LookOffset(toTarget, lookRange), smooth);
            _tilt = Mathf.LerpAngle(_tilt, tilt, smooth);
            _punch = Mathf.Lerp(_punch, 0f, 1f - Mathf.Exp(-12f * dt));
            _breatheTime += dt;

            float breath = Mathf.Sin(_breatheTime * 3.2f) * breathe;
            float scaleX = 1f - breath * 0.5f + _punch;
            float scaleY = 1f + breath - _punch * 0.8f;
            Transform t = body.transform;
            t.localScale = new Vector3(_bodyScale.x * scaleX, _bodyScale.y * scaleY, _bodyScale.z);
            Vector2 jitter = shake > 0f && dt > 0f ? Random.insideUnitCircle * shake : Vector2.zero;
            t.localPosition = _bodyPosition + new Vector3(jitter.x, jitter.y + footOffset * (1f - scaleY), 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, _tilt);

            if (face != null)
            {
                face.sprite = charging && faceCharge != null ? faceCharge : faceNormal;
                face.transform.localPosition = new Vector3(_look.x, _look.y, 0f);
            }

            if (_flashLeft > 0f)
            {
                _flashLeft -= dt;
            }
        }

        private static void SetAlpha(SpriteRenderer target, float alpha)
        {
            if (target != null)
            {
                Color c = target.color;
                c.a = alpha;
                target.color = c;
            }
        }

        /// <summary>改用單張圖（閃避、倒地），不播影格。</summary>
        protected void ShowPose(Sprite pose)
        {
            if (body != null && pose != null)
            {
                body.sprite = pose;
            }
        }

        /// <summary>換成另一個表情，並跟著這一格的頭移動；要在 Animate 之後呼叫。</summary>
        /// <param name="head">頭的位移（x、y）與轉動角度（z）。</param>
        /// <param name="lookGain">看向準星的幅度，lookRange 的倍數。</param>
        protected void ShowFace(Sprite expression, Vector3 head, Vector2 lookGain)
        {
            if (face == null || expression == null)
            {
                return;
            }

            face.sprite = expression;
            face.transform.localPosition = new Vector3(head.x + _look.x * lookGain.x, head.y + _look.y * lookGain.y, 0f);
            face.transform.localRotation = Quaternion.Euler(0f, 0f, head.z);
        }

        /// <summary>每幀最後呼叫：臉與閃白跟著 Body 的顯示、顏色與左右翻轉。</summary>
        protected void SyncLayers(bool showFace, Color faceTint)
        {
            if (body == null)
            {
                return;
            }

            if (Tint != Color.white)
            {
                body.color = new Color(Tint.r, Tint.g, Tint.b, body.color.a);
            }

            if (face != null)
            {
                face.enabled = body.enabled && showFace;
                face.flipX = body.flipX;
                face.color = body.color * faceTint;
            }

            if (flash != null)
            {
                flash.enabled = body.enabled && _flashLeft > 0f;
                flash.flipX = body.flipX;
                flash.color = new Color(1f, 1f, 1f, _flashAlpha * Mathf.Clamp01(_flashLeft / _flashDuration));
            }

            if (Alpha < 1f || _shownAlpha < 1f)
            {
                _shownAlpha = Alpha;
                SetAlpha(body, Alpha);
                SetAlpha(face, Alpha);
            }

            if (_group != null)
            {
                _group.sortingOrder = VisualMath.SortingOrder(transform.position.y + footOffset - ReferenceY);
            }
        }
    }
}
