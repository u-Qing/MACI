using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>角色動作（FR-12.7）。順序就是總圖裡的順序，和 art_source/frames.py 的 TABLE 相同。</summary>
    public enum HeroAct
    {
        Idle,
        Hurt,
        Shoot,
        Move,
        ShootUp,
        Run,
        ShootDown,
        RunUp,
        Charge,
        RunDown,
        Special,
        Dodge,
        Down,
        Melee0,
        Melee1,
        Melee2,
        MeleeUp,
        SkillF,
        SkillQ,
        SkillE,
        SkillR,
        Win,
        Face
    }

    /// <summary>
    /// 一名角色的動作總圖：正面（待機、往上下瞄準）與側身（往左右）各一張，10 欄、格子中心就是角色中心。
    /// 執行時才切成 Sprite，所以每名角色只有兩個檔案；配色版的解析度較低，用同樣的方法切。
    /// </summary>
    public sealed class HeroActs
    {
        public const int Columns = 10;
        public const int Rows = 9;

        private const float CellUnits = 2.56f; // 384 像素 ÷ 150 PPU

        private static readonly int[] Counts = { 4, 2, 2, 6, 2, 6, 2, 6, 2, 6, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4 };
        private static readonly Dictionary<string, HeroActs> Cache = new Dictionary<string, HeroActs>();

        private readonly Texture2D _front;
        private readonly Texture2D _side;
        private readonly Sprite[] _sprites = new Sprite[Columns * Rows * 2];

        private HeroActs(Texture2D front, Texture2D side)
        {
            _front = front;
            _side = side;
        }

        /// <summary>讀取角色的動作總圖；有配色版用配色版。缺圖時回傳 null，外觀退回單張姿勢圖。</summary>
        public static HeroActs Load(Hero hero, Cosmetic suit)
        {
            if (hero == null)
            {
                return null;
            }

            string own = HeroSkin.Folder + hero.Id + "/";
            string dressed = Cosmetics.FolderOf(hero, suit);
            HeroActs acts = LoadFrom(dressed);
            return acts ?? LoadFrom(own);
        }

        private static HeroActs LoadFrom(string folder)
        {
            HeroActs acts;
            if (Cache.TryGetValue(folder, out acts) && acts._front != null && acts._side != null)
            {
                return acts;
            }

            var front = Resources.Load<Texture2D>(folder + "acts_front");
            var side = Resources.Load<Texture2D>(folder + "acts_side");
            if (front == null || side == null)
            {
                return null;
            }

            Cache.Clear(); // 一次只留一名角色，換角色時舊的圖可以釋放
            acts = new HeroActs(front, side);
            Cache[folder] = acts;
            return acts;
        }

        public static int CountOf(HeroAct act)
        {
            return Counts[(int)act];
        }

        /// <summary>這一格在總圖裡的編號。</summary>
        public static int IndexOf(HeroAct act, int frame)
        {
            int index = 0;
            for (int i = 0; i < (int)act; i++)
            {
                index += Counts[i];
            }

            return index + Mathf.Clamp(frame, 0, Counts[(int)act] - 1);
        }

        /// <summary>待機、走路、開槍的圖沒有畫眼睛，眼睛是另一層，會跟著準星移動。</summary>
        public static bool HasFace(HeroAct act)
        {
            return act != HeroAct.Idle && act != HeroAct.Move && act != HeroAct.Shoot && act != HeroAct.ShootUp && act != HeroAct.ShootDown &&
                   act != HeroAct.Run && act != HeroAct.RunUp && act != HeroAct.RunDown && act != HeroAct.Special;
        }

        public Sprite Get(HeroAct act, int frame, bool side)
        {
            int index = IndexOf(act, frame);
            int slot = index + (side ? Columns * Rows : 0);
            if (_sprites[slot] == null)
            {
                Texture2D texture = side ? _side : _front;
                float cell = texture.width / (float)Columns;
                var rect = new Rect(index % Columns * cell, texture.height - (index / Columns + 1) * cell, cell, cell);
                _sprites[slot] = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), cell / CellUnits, 0, SpriteMeshType.FullRect);
                _sprites[slot].name = act + "_" + frame + (side ? "_side" : "_front");
            }

            return _sprites[slot];
        }

        // ---------------- 依狀態選圖（純計算，EditMode 測試用） ----------------

        /// <summary>準星在左右兩側時用側身；接近上下時用正面。side 是目前的方向，中間留一段不切換，避免來回跳。</summary>
        public static bool UseSide(Vector2 aim, bool side)
        {
            return Mathf.Abs(aim.x) > (side ? 0.42f : 0.55f);
        }

        /// <summary>舉槍的方向：-1 往下、0 平舉、1 往上。</summary>
        public static int Elevation(Vector2 aim, bool side)
        {
            if (!side)
            {
                return aim.y > 0f ? 1 : -1;
            }

            return aim.y > 0.4f ? 1 : aim.y < -0.4f ? -1 : 0;
        }

        public static HeroAct ShootAct(int elevation, bool moving)
        {
            if (moving)
            {
                return elevation > 0 ? HeroAct.RunUp : elevation < 0 ? HeroAct.RunDown : HeroAct.Run;
            }

            return elevation > 0 ? HeroAct.ShootUp : elevation < 0 ? HeroAct.ShootDown : HeroAct.Shoot;
        }

        /// <summary>揮擊的四格：舉起、打中、收勢、回位。打中的時間點（0.35）落在第二格裡。</summary>
        public static int SwingFrame(float progress)
        {
            return progress < 0.24f ? 0 : progress < 0.52f ? 1 : progress < 0.78f ? 2 : 3;
        }
    }
}
