using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    public enum ArenaKind
    {
        None,

        /// <summary>無盡模式：一波接一波，直到倒下。</summary>
        Endless,

        /// <summary>Boss 連戰：五隻 Boss 依序登場並計時。</summary>
        BossRush
    }

    /// <summary>
    /// 競技場模式（FR-10.14 無盡、FR-10.15 Boss 連戰）的選擇與紀錄。通關第五關後開放，在第五關的 Boss 區進行，不另外做場景。
    /// 不算通關、沒有評級、不保留核心；威脅等級、挑戰規則與每日挑戰都不生效。
    /// 紀錄存在 SaveData.playerData.seen：endless_best（撐過的波數）、endless_paid（已領獎的段數）、rush_best（秒）。
    /// </summary>
    public static class ArenaMode
    {
        public const string LevelId = "level5";
        public const int WavesPerChip = 5;
        public const int MaxEndlessChips = 6;
        public const int RushChips = 3;

        private const string EndlessKey = "endless_best";
        private const string PaidKey = "endless_paid";
        private const string RushKey = "rush_best";

        private static ArenaKind _pending;

        /// <summary>這一場的模式；一般關卡為 None。</summary>
        public static ArenaKind Current { get; private set; }

        public static bool Active
        {
            get { return Current != ArenaKind.None; }
        }

        /// <summary>無盡模式後期的額外傷害倍率，由 ArenaDirector 每波更新。</summary>
        public static float DamageScale { get; set; } = 1f;

        public static bool Unlocked(SaveData save)
        {
            return Extras.Arena && save != null && save.HasCleared(LevelId);
        }

        /// <summary>接下來進入第五關就是這個模式；重試時仍然有效，回到關卡選擇才取消。</summary>
        public static void Select(ArenaKind kind)
        {
            _pending = kind;
        }

        /// <summary>關卡開始時由 LevelManager 最先呼叫。</summary>
        public static void Begin(string levelId)
        {
            DamageScale = 1f;
            Current = Extras.Arena && Extras.Active && levelId == LevelId ? _pending : ArenaKind.None;
            if (Active)
            {
                Debug.Log("[Arena] " + Name(Current));
            }
        }

        public static void End()
        {
            Current = ArenaKind.None;
            DamageScale = 1f;
        }

        public static string Name(ArenaKind kind)
        {
            return kind == ArenaKind.Endless ? "無盡模式" : kind == ArenaKind.BossRush ? "Boss 連戰" : string.Empty;
        }

        // ---------------- 紀錄 ----------------

        public static int BestWave(SaveData save)
        {
            return Read(save, EndlessKey);
        }

        /// <summary>Boss 連戰最快秒數；沒有紀錄為 0。</summary>
        public static int BestRush(SaveData save)
        {
            return Read(save, RushKey);
        }

        /// <summary>撐過第 waves 波：更新最高紀錄，回傳新領到的晶片（每 5 波 1 個，總共最多 6 個）。</summary>
        public static int RecordWave(SaveData save, int waves)
        {
            if (save == null)
            {
                return 0;
            }

            if (waves > BestWave(save))
            {
                Write(save, EndlessKey, waves);
            }

            int paid = Read(save, PaidKey);
            int earned = Mathf.Min(MaxEndlessChips, waves / WavesPerChip);
            if (earned <= paid)
            {
                return 0;
            }

            Write(save, PaidKey, earned);
            return earned - paid;
        }

        /// <summary>完成 Boss 連戰：時間更短才更新，第一次完成回傳 3 個晶片。</summary>
        public static int RecordRush(SaveData save, int seconds)
        {
            if (save == null)
            {
                return 0;
            }

            int best = BestRush(save);
            if (best == 0 || seconds < best)
            {
                Write(save, RushKey, Mathf.Max(1, seconds));
            }

            return best == 0 ? RushChips : 0;
        }

        private static int Read(SaveData save, string key)
        {
            int value;
            return save != null && save.playerData.seen != null && save.playerData.seen.TryGetValue(key, out value) ? value : 0;
        }

        private static void Write(SaveData save, string key, int value)
        {
            if (save.playerData.seen == null)
            {
                save.playerData.seen = new Dictionary<string, int>();
            }

            save.playerData.seen[key] = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _pending = ArenaKind.None;
            End();
        }
    }

    /// <summary>
    /// 無盡模式每一波的內容（純函式）。每 5 波進入下一關的怪物、敵人強度加一級，並由守關者壓陣；
    /// 第 26 波起五關混合，第 31 波起傷害每波再 +5%。場上最多 16 隻（NFR-1）。
    /// </summary>
    public static class EndlessRules
    {
        public const int GuardianEvery = 5;
        private const int Levels = 5;

        public static bool IsGuardianWave(int wave)
        {
            return wave > 0 && wave % GuardianEvery == 0;
        }

        /// <summary>相當於威脅等級 0–5。</summary>
        public static int Threat(int wave)
        {
            return Mathf.Clamp((wave - 1) / GuardianEvery, 0, ThreatLevel.Max);
        }

        public static float DamageScale(int wave)
        {
            return 1f + 0.05f * Mathf.Max(0, wave - 30);
        }

        /// <summary>一般怪數量；守關者那一波，第 15 波起才有小怪助陣。</summary>
        public static int Normals(int wave)
        {
            int count = Mathf.Min(11, 5 + (wave - 1) / 3);
            return !IsGuardianWave(wave) ? count : wave >= 15 ? count / 2 : 0;
        }

        public static int Specials(int wave)
        {
            return IsGuardianWave(wave) ? 0 : Mathf.Min(3, wave / 4);
        }

        public static int Elites(int wave)
        {
            return IsGuardianWave(wave) ? 0 : Mathf.Min(2, wave / 7);
        }

        /// <summary>這一波可以用到第幾關的怪物。</summary>
        public static int Tier(int wave)
        {
            return Mathf.Clamp((wave - 1) / GuardianEvery + 1, 1, Levels);
        }

        /// <summary>抽一隻怪物來自第幾關：七成是目前這一段的關卡，其餘從之前的關卡抽。</summary>
        public static int PickLevel(int wave, Func<int, int> random)
        {
            int tier = Tier(wave);
            if (wave > Levels * GuardianEvery)
            {
                return 1 + random(Levels);
            }

            return random(10) < 7 ? tier : 1 + random(tier);
        }
    }
}
