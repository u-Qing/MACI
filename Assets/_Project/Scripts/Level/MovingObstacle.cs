using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 活動障礙物（例如關卡 1 的失控車輛，P3，不列入驗收）：在兩點之間來回移動，擋路也擋子彈，不造成傷害。
    /// 放在 Environment 圖層，所以子彈、怪物的視線與繞路都會自動避開它，不用另外處理。
    /// 前方有玩家或怪物時會停下，等一下就折返，不會把角色頂在牆上。暫停時 FixedUpdate 不執行，會一起停住。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class MovingObstacle : MonoBehaviour
    {
        private const float LookAhead = 0.35f;
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[4];

        [Tooltip("從起點移動到哪裡（相對位移）。兩端離牆至少 1.5 單位，路線不要穿過閘門與生成點。")]
        [SerializeField] private Vector2 travel = new Vector2(6f, 0f);
        [Tooltip("每秒幾單位；玩家為 5。")]
        [SerializeField, Min(0.1f)] private float speed = 2f;
        [Tooltip("到端點停幾秒。")]
        [SerializeField, Min(0f)] private float pause = 0.6f;
        [Tooltip("前方有人時最多等幾秒，之後折返。")]
        [SerializeField, Min(0f)] private float patience = 0.8f;

        private const float HearDistance = 11f; // 玩家在這個距離內才聽得到喇叭

        [Tooltip("車頭朝右的圖；往左開時左右翻轉。可以不設。")]
        [SerializeField] private SpriteRenderer visual;

        private int _facing = 1;
        private Rigidbody2D _body;
        private ShuttleMotion _motion;
        private ContactFilter2D _people;
        private Vector2 _origin;
        private Vector2 _direction;

        public Vector2 Travel
        {
            get { return travel; }
        }

        private void Awake()
        {
            gameObject.layer = GameLayers.Environment;
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _origin = transform.position;
            _direction = travel.normalized;
            _motion = new ShuttleMotion(travel.magnitude, speed, pause, patience);
            _people = new ContactFilter2D();
            _people.SetLayerMask(GameLayers.Mask(GameLayers.Player) | GameLayers.Mask(GameLayers.Enemy));
            _people.useTriggers = false;
        }

        private void FixedUpdate()
        {
            float position = _motion.Tick(Time.deltaTime, SomeoneAhead(_direction * _motion.Direction));
            _body.MovePosition(_origin + _direction * position);
            if (_motion.Direction != _facing)
            {
                _facing = _motion.Direction;
                TurnAround();
            }
        }

        private void TurnAround()
        {
            if (visual != null)
            {
                visual.flipX = _direction.x * _facing < 0f;
            }

            PlayerController player = PlayerController.Instance;
            if (player != null && Vector2.Distance(player.transform.position, transform.position) < HearDistance)
            {
                AudioManager.PlaySfx(Sfx.Car);
            }
        }

        private bool SomeoneAhead(Vector2 direction)
        {
            return _body.Cast(direction, _people, Hits, LookAhead) > 0;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 from = Application.isPlaying ? (Vector3)_origin : transform.position;
            Vector3 to = from + (Vector3)travel;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 1f);
            Gizmos.DrawLine(from, to);
            Gizmos.DrawWireSphere(to, 0.3f);
        }
    }
}
