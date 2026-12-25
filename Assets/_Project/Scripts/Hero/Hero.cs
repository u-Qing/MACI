using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 一名可以選的角色（FR-11.1）。數值取代 PlayerStats 的同名欄位；沒列出的欄位（閃避秒數、受擊無敵等）所有角色相同。
    /// 圖片在 Resources/Characters/{Id}：portrait、avatar，以及遊戲中的 player*.png（特務沿用 Player prefab 的圖）。
    /// </summary>
    public sealed class Hero
    {
        public string Id;
        public string Name;

        /// <summary>定位，例如「標準型」。</summary>
        public string Role;

        /// <summary>特性說明，顯示在選擇畫面。</summary>
        public string Trait;

        /// <summary>人設：身分與個性，選擇畫面最多兩行。</summary>
        public string Bio;

        /// <summary>代表台詞，不含引號。</summary>
        public string Quote;

        /// <summary>#RRGGBB，選擇畫面的外框與槍的染色。</summary>
        public string Color;

        /// <summary>通關第幾關後開放；0 = 一開始就能選。</summary>
        public int UnlockLevel;

        public int MaxHp = 100;
        public float MoveSpeed = 5f;
        public int BulletDamage = 10;
        public float FireRate = 4f;
        public float BulletSpeed = 18f;
        public float BulletLifetime = 0.7f;
        public float DodgeCooldown = 1f;

        /// <summary>每一側多射幾顆散彈，以及散彈相對於主彈的傷害。</summary>
        public int Pellets;
        public float PelletDamage;

        /// <summary>子彈一開始就能打穿幾隻小怪。</summary>
        public int Pierce;

        /// <summary>精準閃避後的傷害倍率與秒數。</summary>
        public float CounterDamage = RunModifiers.BaseCounterDamage;
        public float CounterSeconds = RunModifiers.BaseCounterSeconds;

        /// <summary>全部命中時每秒的傷害（選擇畫面的「火力」）。</summary>
        public float FullDamagePerSecond
        {
            get { return FireRate * (BulletDamage + 2 * Pellets * Mathf.Round(BulletDamage * PelletDamage)); }
        }

        /// <summary>子彈飛多遠（單位）。</summary>
        public float Range
        {
            get { return BulletSpeed * BulletLifetime; }
        }
    }
}
