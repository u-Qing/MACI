using System.Collections.Generic;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 威脅等級（高難度，FR-10.3）。通關某一關後，這一關可以往上調一級，最高 5 級；
    /// 每級怪物傷害 +12%、移動 +5%、子彈 +6%、出招間隔 −5%，通關多得 1 個晶片（每次通關都有）。
    /// 怪物與 Boss 的 HP、波次、招式和評級規則都不變；0 級的數值與 SRS §3 完全相同。
    /// 通關過的最高等級存在 SaveData.playerData.seen，鍵為 threat_{關卡 id}，舊存檔不需要升級。
    /// </summary>
    public static class ThreatLevel
    {
        public const int Max = 5;
        private const string KeyPrefix = "threat_";
        private const float WalkTolerance = 1.05f;

        /// <summary>玩家在關卡選擇挑的等級；換場景後保留，關閉遊戲後回到 0。</summary>
        public static int Selected { get; private set; }

        /// <summary>這一場的等級。不在關卡中時為 0。</summary>
        public static int Current { get; private set; }

        /// <summary>剛才的通關開放了哪一級；沒有新開放時為 0（結算畫面用）。</summary>
        public static int JustOpened { get; private set; }

#if UNITY_EDITOR || CYBER_AUTOTEST
        /// <summary>自動測試指定的等級，不受解鎖限制；-1 表示沒有指定。</summary>
        public static int TestLevel { get; set; } = -1;
#endif

        // ---------------- 數值 ----------------

        public static float DamageAt(int level)
        {
            return 1f + 0.12f * Clamp(level);
        }

        public static float MoveSpeedAt(int level)
        {
            return 1f + 0.05f * Clamp(level);
        }

        public static float BulletSpeedAt(int level)
        {
            return 1f + 0.06f * Clamp(level);
        }

        public static float IntervalAt(int level)
        {
            return 1f - 0.05f * Clamp(level);
        }

        public static int ChipsAt(int level)
        {
            return Clamp(level);
        }

        /// <summary>敵方子彈速度的倍率，含挑戰規則（FR-10.11）。</summary>
        public static float BulletSpeed
        {
            get { return BulletSpeedAt(Current) * RunRules.BulletSpeed; }
        }

        /// <summary>怪物與 Boss 移動速度的倍率，含挑戰規則。</summary>
        public static float MoveSpeed
        {
            get { return MoveSpeedAt(Current) * RunRules.MoveSpeed; }
        }

        /// <summary>射擊與 Boss 出招的間隔倍率。</summary>
        public static float Interval
        {
            get { return IntervalAt(Current); }
        }

        public static int BonusChips
        {
            get { return ChipsAt(Current); }
        }

        /// <summary>玩家受到的傷害；0 級時原樣傳回。</summary>
        public static int ScaleDamage(int amount)
        {
            return amount <= 0 || Current <= 0 ? amount : Mathf.Max(1, Mathf.RoundToInt(amount * DamageAt(Current)));
        }

        /// <summary>只加快走路；衝刺與撲擊維持原速，地上的路徑預兆才會準。</summary>
        public static Vector2 ScaleWalk(Vector2 velocity, float walkSpeed)
        {
            float limit = walkSpeed * WalkTolerance;
            return Mathf.Approximately(MoveSpeed, 1f) || velocity.sqrMagnitude > limit * limit ? velocity : velocity * MoveSpeed;
        }

        // ---------------- 解鎖與紀錄 ----------------

        /// <summary>這一關通關過的最高等級。</summary>
        public static int Best(SaveData save, string levelId)
        {
            int best;
            return save != null && save.playerData.seen != null && save.playerData.seen.TryGetValue(KeyPrefix + levelId, out best)
                ? Clamp(best) : 0;
        }

        /// <summary>這一關目前可以選的最高等級；還沒通關過為 0。</summary>
        public static int Unlocked(SaveData save, string levelId)
        {
            return save != null && save.HasCleared(levelId) ? Mathf.Min(Max, Best(save, levelId) + 1) : 0;
        }

        public static void Select(int level)
        {
            Selected = Clamp(level);
        }

        /// <summary>進入這一關時實際使用的等級：選的比這一關開放的高時，用開放的最高等級。</summary>
        public static int For(SaveData save, string levelId)
        {
            return Extras.Threat ? Mathf.Min(Selected, Unlocked(save, levelId)) : 0;
        }

        /// <summary>關卡開始時由 LevelManager 呼叫。</summary>
        /// <param name="daily">每日挑戰指定的等級，不受解鎖限制；一般關卡為 null。</param>
        public static void Begin(string levelId, int? daily = null)
        {
            JustOpened = 0;
            Current = daily.HasValue ? Clamp(daily.Value) : Extras.Active ? For(SaveSystem.Instance != null ? SaveSystem.Instance.Data : null, levelId) : 0;
#if UNITY_EDITOR || CYBER_AUTOTEST
            if (TestLevel >= 0)
            {
                Current = Clamp(TestLevel);
            }
#endif
            if (Current > 0)
            {
                Debug.Log("[Threat] 威脅等級 " + Current + "：" + Describe(Current));
            }
        }

        /// <summary>無盡模式每 5 波提高一級；不影響解鎖與紀錄。</summary>
        public static void SetArena(int level)
        {
            Current = Clamp(level);
        }

        /// <summary>離開關卡。</summary>
        public static void End()
        {
            Current = 0;
            JustOpened = 0;
        }

        /// <summary>通關時記錄等級；LevelManager 記下這次通關之後、存檔之前呼叫。</summary>
        /// <param name="firstClear">這次之前，這一關是否還沒通關過。</param>
        public static void RecordClear(SaveData save, string levelId, bool firstClear)
        {
            JustOpened = 0;
            if (save == null || !Extras.Threat)
            {
                return;
            }

            int before = firstClear ? 0 : Mathf.Min(Max, Best(save, levelId) + 1);
            if (Current > Best(save, levelId))
            {
                if (save.playerData.seen == null)
                {
                    save.playerData.seen = new Dictionary<string, int>();
                }

                save.playerData.seen[KeyPrefix + levelId] = Current;
            }

            int after = Unlocked(save, levelId);
            JustOpened = after > before ? after : 0;
        }

        // ---------------- 顯示 ----------------

        /// <summary>這一級的效果，分成兩行。</summary>
        public static string Describe(int level)
        {
            if (level <= 0)
            {
                return "標準難度";
            }

            return "怪物傷害 +" + Percent(DamageAt(level)) + "、移動 +" + Percent(MoveSpeedAt(level)) +
                   "、子彈 +" + Percent(BulletSpeedAt(level)) + "\n出招間隔 −" + Mathf.RoundToInt((1f - IntervalAt(level)) * 100f) +
                   "%，通關多得 " + ChipsAt(level) + " 個晶片";
        }

        private static string Percent(float multiplier)
        {
            return Mathf.RoundToInt((multiplier - 1f) * 100f) + "%";
        }

        private static int Clamp(int level)
        {
            return Mathf.Clamp(level, 0, Max);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Selected = 0;
            Current = 0;
            JustOpened = 0;
#if UNITY_EDITOR || CYBER_AUTOTEST
            TestLevel = -1;
#endif
        }
    }
}
