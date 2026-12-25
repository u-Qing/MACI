using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 子彈的特殊飛行方式：左右擺動、轉彎、停住再瞄準；也負責半透明的假子彈。
    /// 需要時才加到池中的子彈上，子彈收回時恢復原狀，不影響一般子彈。
    /// </summary>
    public sealed class BulletMotion : MonoBehaviour
    {
        private enum Mode
        {
            None,
            Weave,
            Curve,
            Pause
        }

        private Projectile _bullet;
        private SpriteRenderer _renderer;
        private Color _color = Color.white;
        private bool _tinted;
        private Mode _mode;
        private Vector2 _direction;
        private float _amount;
        private float _rate;
        private float _speed;
        private float _wait;
        private float _travel;
        private float _time;
        private bool _released;
        private SpriteRenderer _skin;
        private bool _called;
        private static float _lastCall = -10f;

        private static BulletMotion For(Projectile bullet)
        {
            if (bullet == null)
            {
                return null;
            }

            var motion = bullet.GetComponent<BulletMotion>();
            if (motion == null)
            {
                motion = bullet.gameObject.AddComponent<BulletMotion>();
                motion._bullet = bullet;
                motion._renderer = bullet.GetComponentInChildren<SpriteRenderer>(true);
            }

            motion._mode = Mode.None;
            motion._time = 0f;
            motion._direction = bullet.Direction;
            motion.enabled = true;
            return motion;
        }

        /// <summary>左右擺動前進（腦波彈）。side 為 1 或 -1，兩條相反就會互相交叉。</summary>
        public static void Weave(Projectile bullet, float side)
        {
            BulletMotion motion = For(bullet);
            if (motion != null)
            {
                motion._mode = Mode.Weave;
                motion._amount = 48f * side;
                motion._rate = 6f;
            }
        }

        /// <summary>固定轉彎（引力彎彈），每秒 degrees 度，最多轉 90 度。</summary>
        public static void Curve(Projectile bullet, float degrees)
        {
            BulletMotion motion = For(bullet);
            if (motion != null)
            {
                motion._mode = Mode.Curve;
                motion._rate = degrees;
            }
        }

        /// <summary>飛 distance 單位後停住 wait 秒，再朝玩家以 speed 射出（延遲彈）。</summary>
        public static void Pause(Projectile bullet, float distance, float wait, float speed)
        {
            BulletMotion motion = For(bullet);
            if (motion != null)
            {
                motion._mode = Mode.Pause;
                motion._travel = distance / Mathf.Max(0.1f, bullet.Speed);
                motion._wait = wait;
                motion._speed = speed;
                motion._released = false;
                motion._called = false;
            }
        }

        /// <summary>換成特效圖；收回後恢復原本的外觀。沒有圖時回傳 false。</summary>
        public static bool Skin(Projectile bullet, string key)
        {
            Sprite picture = bullet != null && key != null ? SkillFx.Picture(key) : null;
            if (picture == null)
            {
                return false;
            }

            var motion = bullet.GetComponent<BulletMotion>();
            if (motion == null || !motion.enabled)
            {
                motion = For(bullet);
            }

            return motion.WearSkin(picture);
        }

        private bool WearSkin(Sprite picture)
        {
            if (_renderer == null)
            {
                return false;
            }

            if (_skin == null)
            {
                var go = new GameObject("Skin");
                go.transform.SetParent(transform, false);
                Vector3 outer = transform.lossyScale;
                go.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, outer.x), 1f / Mathf.Max(0.001f, outer.y), 1f);
                _skin = go.AddComponent<SpriteRenderer>();
                _skin.sortingLayerID = _renderer.sortingLayerID;
                _skin.sortingOrder = _renderer.sortingOrder;
            }

            _skin.sprite = picture;
            _skin.enabled = true;
            _renderer.enabled = false;
            return true;
        }

        /// <summary>改變透明度與顏色（分身的假子彈）。</summary>
        public static void Tint(Projectile bullet, Color color)
        {
            if (bullet == null)
            {
                return;
            }

            var motion = bullet.GetComponent<BulletMotion>();
            if (motion == null || !motion.enabled)
            {
                motion = For(bullet);
            }

            if (motion._renderer != null && !motion._tinted)
            {
                motion._color = motion._renderer.color;
                motion._tinted = true;
                motion._renderer.color = color;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _bullet == null || !_bullet.IsFlying)
            {
                return;
            }

            _time += dt;
            switch (_mode)
            {
                case Mode.Weave:
                    _bullet.Steer(VectorUtil.Rotate(_direction, WeaveAngle(_amount, _rate, _time)));
                    break;
                case Mode.Curve:
                    _bullet.Steer(VectorUtil.Rotate(_direction, Mathf.Clamp(_rate * _time, -90f, 90f)));
                    break;
                case Mode.Pause:
                    TickPause();
                    break;
            }
        }

        /// <summary>擺動時偏離原方向的角度；平均為 0，所以整體仍沿原方向前進。</summary>
        public static float WeaveAngle(float amount, float rate, float time)
        {
            return amount * Mathf.Cos(rate * time);
        }

        private void TickPause()
        {
            if (_released)
            {
                return;
            }

            if (_time < _travel)
            {
                return;
            }

            if (_time < _travel + _wait)
            {
                if (_bullet.Speed > 0f)
                {
                    Skin(_bullet, "byz_bullet_hold");
                }

                _bullet.SetSpeed(0f);
                if (!_called && _time > _travel + _wait - 0.12f)
                {
                    _called = true;
                    if (Time.time - _lastCall > 0.3f) // 一批只播一次
                    {
                        _lastCall = Time.time;
                        SkillMedia.Play("delayed_go", Sfx.BossShoot);
                    }
                }

                return;
            }

            if (_skin != null && _skin.enabled)
            {
                Skin(_bullet, "byz_bullet");
            }

            _released = true;
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                _bullet.Steer((Vector2)(player.transform.position - transform.position));
            }

            _bullet.SetSpeed(_speed);
        }

        private void OnDisable()
        {
            _mode = Mode.None;
            if (_tinted && _renderer != null)
            {
                _renderer.color = _color;
            }

            _tinted = false;
            if (_skin != null && _skin.enabled)
            {
                _skin.enabled = false;
                _renderer.enabled = true;
            }

            enabled = false; // 下次從池中拿出來時是一般子彈
        }
    }
}
