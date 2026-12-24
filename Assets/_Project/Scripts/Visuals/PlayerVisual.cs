using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 玩家外觀：走路（往後退時倒播）、護目鏡看向準星、閃避與倒地姿勢、受擊閃白、開槍後座力與槍口閃光。
    /// 往上瞄準時槍畫在身體後面。槍口（Muzzle）的位置不動，彈道不受影響（TC-AIM-01）。
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerVisual : CharacterVisual
    {
        private const int GunFront = 13;
        private const int GunBehind = 7;
        private const float MuzzleSeconds = 0.05f;

        [SerializeField] private Sprite dodgeSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private SpriteRenderer gun;
        [SerializeField] private SpriteRenderer muzzleFlash;
        [SerializeField, Min(0f)] private float recoilDistance = 0.12f;

        private PlayerController _player;
        private Vector3 _gunPosition;
        private float _recoil;
        private float _muzzleLeft;
        private int _lastHp;

        protected override void Awake()
        {
            base.Awake();
            _player = GetComponent<PlayerController>();
            if (gun != null)
            {
                _gunPosition = gun.transform.localPosition;
            }

            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = false;
            }
        }

        /// <summary>角色在 PlayerController.Awake 決定，所以等到 Start 才換圖。缺圖時維持特務的外觀。</summary>
        private void Start()
        {
            Hero hero = HeroRoster.Current;
            Cosmetic suit = Cosmetics.CurrentSuit;
            Cosmetic bullet = Cosmetics.CurrentBullet;
            if (muzzleFlash != null && bullet.Price > 0)
            {
                muzzleFlash.color = Color.Lerp(Color.white, UiKit.Hex(bullet.Color), 0.6f);
            }

            if (hero == HeroRoster.Default && suit.Price <= 0)
            {
                return;
            }

            Sprite idle = HeroSkin.Load(hero, suit, "player");
            Sprite visor = HeroSkin.Load(hero, suit, "player_face");
            Sprite[] moves = HeroSkin.LoadMoves(hero, suit);
            if (idle == null || visor == null || moves == null)
            {
                Debug.LogWarning("缺少角色圖片：" + hero.Id);
                return;
            }

            UseSprites(idle, moves, visor);
            dodgeSprite = HeroSkin.Load(hero, suit, "player_dodge");
            downSprite = HeroSkin.Load(hero, suit, "player_down");
            if (gun != null)
            {
                gun.color = Color.Lerp(Color.white, UiKit.Hex(suit.Price > 0 ? suit.Color : hero.Color), 0.45f);
            }
        }

        private void OnEnable()
        {
            SfxOnSpawn.Spawned += HandleSpawned;
            _player.OnHpChanged += HandleHp;
            _lastHp = _player.Hp;
        }

        private void OnDisable()
        {
            SfxOnSpawn.Spawned -= HandleSpawned;
            _player.OnHpChanged -= HandleHp;
        }

        private void HandleSpawned(Sfx sound)
        {
            if (sound != Sfx.Shoot)
            {
                return;
            }

            _recoil = 1f;
            _muzzleLeft = MuzzleSeconds;
            if (muzzleFlash != null)
            {
                muzzleFlash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-12f, 12f));
            }
        }

        private void HandleHp(int hp, int max)
        {
            if (hp < _lastHp)
            {
                Flash(0.9f, 0.1f);
                Punch(0.16f);
            }

            _lastHp = hp;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            string state = _player.StateName;
            Vector2 move = _player.MoveInput;
            Vector2 aim = _player.AimDirection;
            bool dead = !_player.IsAlive;
            bool dodging = state == "Dodge";

            float speed = 0f;
            if (!dead && state != "Hurt" && move.sqrMagnitude > 0.01f)
            {
                speed = Vector2.Dot(move, aim) < -0.2f ? -1f : 1f;
            }

            float tilt = dead || dodging ? 0f : -move.x * 4f;
            Animate(dt, speed, aim * 4f, false, tilt, 0f);
            if (dead)
            {
                ShowPose(downSprite);
                if (body != null)
                {
                    body.color = new Color(0.8f, 0.8f, 0.85f, 1f);
                }
            }
            else if (dodging)
            {
                ShowPose(dodgeSprite);
            }

            SyncLayers(!dead && !dodging, Color.white); // 過載的變色由 PlayerSkillController 改 Body，臉會跟著
            UpdateGun(dt, aim, dead || dodging);
        }

        private void UpdateGun(float dt, Vector2 aim, bool hidden)
        {
            _recoil = Mathf.Lerp(_recoil, 0f, 1f - Mathf.Exp(-22f * dt));
            _muzzleLeft -= dt;
            int order = aim.y > 0.35f ? GunBehind : GunFront;
            if (gun != null)
            {
                gun.enabled = !hidden;
                gun.sortingOrder = order;
                gun.transform.localPosition = _gunPosition + Vector3.left * (_recoil * recoilDistance);
            }

            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = !hidden && _muzzleLeft > 0f;
                muzzleFlash.sortingOrder = order + 1;
            }
        }
    }
}
