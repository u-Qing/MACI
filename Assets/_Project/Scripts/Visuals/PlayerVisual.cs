using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 玩家外觀：走路（往後退時倒播）、護目鏡看向準星、閃避與倒地姿勢、受擊閃白、開槍後座力與槍口閃光。
    /// 每名角色有自己的身體、槍與近戰姿勢（FR-12）；揮近戰武器時收起槍，武器由 PlayerKit 顯示。
    /// 有動作總圖（HeroActs）時每個動作都有自己的畫格：左右用側身、上下用正面，武器直接畫在圖裡。
    /// 往上瞄準時槍畫在身體後面。槍口（Muzzle）的位置不動，彈道不受影響（TC-AIM-01）。
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerVisual : CharacterVisual
    {
        private const int GunFront = 13;
        private const int GunBehind = 7;
        private const float MuzzleSeconds = 0.05f;
        private const float GunOutSeconds = 1.5f; // 停火多久後把槍收起來
        private const float HurtSeconds = 0.24f;
        private const float BlinkSeconds = 0.12f;
        private const float StepsPerSecond = 10f;
        private const float GunLower = 0.12f;
        private static readonly Vector2 FrontLook = new Vector2(1.6f, 1.3f); // 正面：五官可以明顯往左右、上下看
        private static readonly Vector2 SideLook = new Vector2(0.4f, 1.6f); // 側身已經朝準星那一側，主要看上下
        private const float GunReach = 0.33f;

        [SerializeField] private Sprite dodgeSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private SpriteRenderer gun;
        [SerializeField] private SpriteRenderer muzzleFlash;
        [SerializeField, Min(0f)] private float recoilDistance = 0.12f;

        private Sprite _meleeSprite;
        private PlayerController _player;
        private Vector3 _gunPosition;
        private Vector3 _flashPosition;
        private float _recoil;
        private float _muzzleLeft;
        private int _lastHp;
        private HeroActs _acts;
        private bool _side;
        private bool _wasDodging;
        private Vector2 _dodgeDirection;
        private float _gunOut;
        private float _hurtLeft;
        private float _dodgeTime;
        private float _deadTime;
        private float _winTime;
        private float _stepTime;
        private float _blinkTime;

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
                _flashPosition = muzzleFlash.transform.localPosition;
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

            Sprite idle = HeroSkin.Load(hero, suit, "player");
            Sprite visor = HeroSkin.Load(hero, suit, "player_face");
            Sprite[] moves = HeroSkin.LoadMoves(hero, suit);
            if (idle == null || visor == null || moves == null)
            {
                if (hero == HeroRoster.Default && suit.Price <= 0)
                {
                    return; // 沒有新圖時，特務就是 prefab 原本的外觀
                }

                Debug.LogWarning("缺少角色圖片：" + hero.Id);
                return;
            }

            UseSprites(idle, moves, visor);
            dodgeSprite = HeroSkin.Load(hero, suit, "player_dodge");
            downSprite = HeroSkin.Load(hero, suit, "player_down");
            _meleeSprite = HeroSkin.Load(hero, suit, "player_melee");
            if (_player.Kit != null)
            {
                _acts = HeroActs.Load(hero, suit);
                _player.Kit.WeaponInPose = _acts != null;
            }

            if (gun == null)
            {
                return;
            }

            Sprite own = HeroSkin.Load(hero, "gun");
            if (own != null)
            {
                gun.sprite = own; // 每名角色自己的槍已經有顏色，只有換配色時才染色
                gun.color = suit.Price > 0 ? Color.Lerp(Color.white, UiKit.Hex(suit.Color), 0.35f) : Color.white;
            }
            else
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
            _gunOut = GunOutSeconds;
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
                Flash(_acts != null ? 0.4f : 0.9f, 0.1f);
                Punch(0.16f);
                _hurtLeft = HurtSeconds;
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
            PlayerKit kit = _player.Kit;
            bool melee = !dead && !dodging && kit != null && kit.ShowsMelee;
            if (kit != null)
            {
                Alpha = dead ? 1f : kit.Alpha;
            }

            float speed = 0f;
            if (!dead && state != "Hurt" && move.sqrMagnitude > 0.01f)
            {
                speed = Vector2.Dot(move, aim) < -0.2f ? -1f : 1f;
            }

            float tilt = dead || dodging ? 0f : -move.x * 4f;
            Animate(dt, speed, aim * 4f, false, tilt, 0f);
            if (_acts != null)
            {
                LateUpdateActs(dt, kit, aim, speed, dead, dodging);
                return;
            }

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
            else if (melee)
            {
                ShowPose(_meleeSprite); // 這張圖已經畫了臉
            }

            SyncLayers(!dead && !dodging && !(melee && _meleeSprite != null), Color.white); // 過載的變色由 PlayerSkillController 改 Body，臉會跟著
            UpdateGun(dt, aim, dead || dodging || melee);
        }

        // ---------------- 動作總圖 ----------------

        /// <summary>優先順序：倒下、過關、閃避、技能、近戰與蓄力、受擊、開槍、走路、待機。</summary>
        private void LateUpdateActs(float dt, PlayerKit kit, Vector2 aim, float speed, bool dead, bool dodging)
        {
            Vector2 facing = aim; // 閃避與衝鋒看移動方向，其他時候看準星
            if (dodging)
            {
                if (!_wasDodging)
                {
                    _dodgeDirection = _player.MoveInput.sqrMagnitude > 0.01f ? _player.MoveInput.normalized : aim;
                }

                facing = _dodgeDirection;
            }
            else if (kit.HoldsWeapon)
            {
                facing = _player.DashDirection;
            }

            if (body != null && facing != aim && Mathf.Abs(facing.x) > 0.1f)
            {
                body.flipX = facing.x < 0f; // PlayerController 每幀依準星設定，這裡只蓋過這一幀
            }

            _side = HeroActs.UseSide(facing, _side);
            _gunOut -= dt;
            _hurtLeft -= dt;
            _stepTime += dt * StepsPerSecond * Mathf.Abs(speed); // 往後退由 Step 倒著播
            _blinkTime += dt;
            _dodgeTime = dodging && _wasDodging ? _dodgeTime + dt : 0f;
            _wasDodging = dodging;
            _deadTime = dead ? _deadTime + dt : 0f;
            bool won = GameStateManager.Instance != null && GameStateManager.Instance.State == GameState.Victory;
            _winTime = won ? _winTime + Time.unscaledDeltaTime : 0f; // 過關時遊戲時間是停的

            bool armed = false;
            bool side = _side;
            int elevation = HeroActs.Elevation(facing, side);
            HeroAct act;
            int frame;
            HeroAct casting;
            float cast;
            if (dead)
            {
                act = HeroAct.Down;
                frame = Mathf.FloorToInt(_deadTime / 0.11f);
                if (body != null)
                {
                    body.color = new Color(0.8f, 0.8f, 0.85f, 1f);
                }
            }
            else if (won)
            {
                act = HeroAct.Win;
                frame = Mathf.FloorToInt(_winTime / 0.16f);
                side = false; // 面向鏡頭
            }
            else if (dodging)
            {
                act = HeroAct.Dodge;
                frame = Mathf.FloorToInt(_dodgeTime / Mathf.Max(0.05f, _player.Stats.dodgeDuration) * 4f);
            }
            else if (kit.HoldsWeapon)
            {
                // 開門：舉劍跑，後三格循環；往上衝時劍朝上
                bool upward = !side && elevation > 0;
                act = upward ? HeroAct.MeleeUp : HeroAct.SkillF;
                frame = upward ? 2 : 1 + Mathf.FloorToInt(Time.time * 12f) % 3;
            }
            else if (kit.Performing(out casting, out cast))
            {
                act = casting;
                frame = Mathf.FloorToInt(cast * 4f);
            }
            else if (kit.Melee.Swinging)
            {
                act = MeleeAct(kit, side, elevation);
                frame = HeroActs.SwingFrame(kit.Melee.Progress);
            }
            else if (kit.CanCharge && kit.Melee.Charge > 0.15f)
            {
                act = HeroAct.Charge;
                frame = Mathf.FloorToInt(Time.time * 10f) % 2;
            }
            else if (_hurtLeft > 0f)
            {
                act = HeroAct.Hurt;
                frame = _hurtLeft > HurtSeconds * 0.5f ? 0 : 1;
            }
            else
            {
                bool moving = Mathf.Abs(speed) > 0.01f;
                armed = _gunOut > 0f;
                if (armed && _recoil > 0.3f && !moving && elevation == 0 && kit.StrongShot)
                {
                    act = HeroAct.Special;
                    frame = _recoil > 0.65f ? 0 : 1;
                }
                else if (armed)
                {
                    act = HeroActs.ShootAct(elevation, moving);
                    frame = moving ? Step(speed) : _recoil > 0.3f ? 0 : 1;
                }
                else
                {
                    act = moving ? HeroAct.Move : HeroAct.Idle;
                    frame = moving ? Step(speed) : VisualMath.FrameIndex(Time.time * 4f, HeroActs.CountOf(HeroAct.Idle), false);
                }
            }

            ShowPose(_acts.Get(act, frame, side));
            bool eyes = !HeroActs.HasFace(act);
            if (eyes)
            {
                bool blink = Mathf.Repeat(_blinkTime, 3.7f) < BlinkSeconds;
                bool flip = body != null && body.flipX;
                ShowFace(_acts.Get(HeroAct.Face, blink ? 1 : armed ? 2 : 0, side), HeroFaces.At(act, frame, side, flip), side ? SideLook : FrontLook);
            }

            if (!dead && !dodging && side && act >= HeroAct.Melee0 && act <= HeroAct.SkillF && body != null)
            {
                // 側身的攻擊圖是水平的，往準星方向轉一點，斜著打也對得上
                float angle = Mathf.Asin(Mathf.Clamp(facing.y, -1f, 1f)) * Mathf.Rad2Deg * 0.55f;
                body.transform.localRotation = Quaternion.Euler(0f, 0f, facing.x < 0f ? -angle : angle);
            }

            SyncLayers(eyes, Color.white);
            UpdateGun(dt, aim, !armed);
            HoldGun(aim);
        }

        /// <summary>
        /// 槍對準圖裡的手（和 art_source/frames.py 的 hands 相同）：平舉時放低一點不擋臉，往上時往外伸才不會被頭蓋住。
        /// 只移動圖，槍口（Muzzle）與彈道不變。
        /// </summary>
        private void HoldGun(Vector2 aim)
        {
            Vector3 lower = Vector3.down * (GunLower * Mathf.Abs(aim.x));
            float reach = GunReach * Mathf.Max(0f, aim.y);
            if (gun != null)
            {
                gun.flipY = aim.x < 0f; // 身體左右翻轉時，槍也要翻，握把才會在手的位置
                gun.transform.localPosition += Vector3.right * reach;
                gun.transform.position += lower;
            }

            if (muzzleFlash != null)
            {
                muzzleFlash.transform.localPosition = _flashPosition + Vector3.right * reach;
                muzzleFlash.transform.position += lower;
            }
        }

        private int Step(float speed)
        {
            return VisualMath.FrameIndex(_stepTime, HeroSkin.MoveFrames, speed < 0f);
        }

        private static HeroAct MeleeAct(PlayerKit kit, bool side, int elevation)
        {
            if (!side && elevation > 0)
            {
                return HeroAct.MeleeUp;
            }

            int step = kit.Melee.Step;
            if (step == KitMelee.Heavy)
            {
                return HeroAct.Melee2;
            }

            if (kit.MeleeSteps == 1)
            {
                return HeroAct.Melee0 + kit.Swings % 3; // 獵手只有一段傷害，三種刀法輪流
            }

            return step <= 0 ? HeroAct.Melee0 : step == 1 ? HeroAct.Melee1 : HeroAct.Melee2;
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
