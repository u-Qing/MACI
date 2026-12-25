#if UNITY_EDITOR || CYBER_AUTOTEST
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>腳本輸入：量測工具指定移動、瞄準與按鍵；沒有指定時站著不動、瞄準正上方，不受實際滑鼠影響。</summary>
    internal sealed class ScriptInput : IInputSource, IKitInputSource
    {
        public Vector2 Direction;
        public bool Fire;
        public bool Dodge;
        public bool Pause;

        /// <summary>按住右鍵（近戰）與按下 F（專屬技能）；F 用完要自己放開。</summary>
        public bool Melee;
        public bool Exclusive;

        /// <summary>0 = Q、1 = E、2 = R；-1 表示沒有按。</summary>
        public int Skill = -1;

        /// <summary>瞄準的世界座標。</summary>
        public Vector2? Aim;

        /// <summary>瞄準的螢幕座標（和實際滑鼠一樣，攝影機移動時世界座標跟著變）；設定後優先於 Aim。</summary>
        public Vector2? Pointer;

        public Vector2 Move
        {
            get { return Direction; }
        }

        public Vector2 AimWorld
        {
            get
            {
                Camera view = Camera.main;
                if (Pointer.HasValue && view != null)
                {
                    return view.ScreenToWorldPoint(new Vector3(Pointer.Value.x, Pointer.Value.y, -view.transform.position.z));
                }

                if (Aim.HasValue)
                {
                    return Aim.Value;
                }

                PlayerController player = PlayerController.Instance;
                return player != null ? (Vector2)player.transform.position + Vector2.up * 3f : Vector2.up;
            }
        }

        public bool FireHeld
        {
            get { return Fire; }
        }

        public bool DodgePressed
        {
            get { return Dodge; }
        }

        public bool SkillPressed(int slot)
        {
            return slot == Skill;
        }

        public bool MeleeHeld
        {
            get { return Melee; }
        }

        public bool ExclusivePressed
        {
            get { return Exclusive; }
        }

        public bool PausePressed
        {
            get { return Pause; }
        }

        /// <summary>放開所有按鍵。</summary>
        public void Release()
        {
            Direction = Vector2.zero;
            Fire = false;
            Dodge = false;
            Pause = false;
            Melee = false;
            Exclusive = false;
            Skill = -1;
        }
    }
}
#endif
