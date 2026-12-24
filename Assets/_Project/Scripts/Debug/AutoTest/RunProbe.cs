#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 重玩玩法量測（FR-10，只在編輯器與測試版）：TC-RUN-01～07。
    /// 精準閃避與強化的數值在 Sandbox 用真正的射擊、受擊與閃避量測；三選一與威脅等級在正式場景按畫面上的按鈕。
    /// </summary>
    public class RunProbe : ProbeBase
    {
        private const float BulletSpeed = 6f;

        private readonly List<float> _shots = new List<float>();
        private Projectile _enemyBullet;
        private IDamageable _watched;
        private int _hits;
        private int _damage;
        private bool _allowed;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/重玩玩法量測（精準閃避、強化、威脅等級，Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<RunProbe>();
        }

        protected override string Prefix
        {
            get { return "[Run]"; }
        }

        private void OnEnable()
        {
            _allowed = Extras.AllowInTests;
            CombatSystem.DamageApplied += HandleDamage;
            AudioManager.SfxPlayed += HandleSfx;
        }

        private void OnDisable()
        {
            CombatSystem.DamageApplied -= HandleDamage;
            AudioManager.SfxPlayed -= HandleSfx;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Extras.AllowInTests = _allowed;
            Extras.Perks = true;
            ThreatLevel.TestLevel = -1;
            ThreatLevel.Select(0);
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            if (ReferenceEquals(target, _watched))
            {
                _hits++;
                _damage += amount;
            }
        }

        private void HandleSfx(Sfx sound)
        {
            if (sound == Sfx.Shoot)
            {
                _shots.Add(Time.time);
            }
        }

        protected override IEnumerator Steps()
        {
            Extras.AllowInTests = true;
            SaveSystem.Instance.Data.playerData.unlockedSkills.Clear(); // 前面的量測會解鎖攻擊 +20%
            SkillSystem.Instance.Reload();
            yield return BulletDodge();
            yield return ThroughAttacks();
            yield return Picks();
            yield return PerkNumbers();
            yield return ThreatScreen();
            yield return ThreatNumbers();
            yield return Obstacle();
        }

        // ---------------- 共用 ----------------

        private static GameState State
        {
            get { return GameStateManager.Instance.State; }
        }

        private static Perk Find(string id)
        {
            foreach (Perk perk in PerkRules.All)
            {
                if (perk.Id == id)
                {
                    return perk;
                }
            }

            return null;
        }

        private static bool About(float value, float expected, float tolerance)
        {
            return Mathf.Abs(value - expected) <= tolerance;
        }

        private static float Shortest(List<float> times)
        {
            float shortest = float.MaxValue;
            for (int i = 1; i < times.Count; i++)
            {
                shortest = Mathf.Min(shortest, times[i] - times[i - 1]);
            }

            return shortest;
        }

        /// <summary>和滑鼠點擊相同：按鈕停用時沒有作用。</summary>
        private static void Click(Component button)
        {
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        /// <summary>站在測試靶左邊連射，記錄射擊時間、命中數與傷害。</summary>
        private IEnumerator Shoot(float distance, float seconds)
        {
            var target = FindAnyObjectByType<TrainingTarget>();
            Player.Teleport((Vector2)target.transform.position + Vector2.left * distance);
            Script.Aim = target.transform.position;
            yield return new WaitForSeconds(0.1f);
            _watched = target;
            _hits = 0;
            _damage = 0;
            _shots.Clear();
            Script.Fire = true;
            yield return new WaitForSeconds(seconds);
            Script.Fire = false;
            yield return new WaitForSeconds(0.45f); // 最後一發飛到目標
            _watched = null;
            Script.Aim = null;
        }

        private float Rate
        {
            get { return _shots.Count < 2 ? 0f : (_shots.Count - 1) / (_shots[_shots.Count - 1] - _shots[0]); }
        }

        private float PerHit
        {
            get { return _hits > 0 ? (float)_damage / _hits : 0f; }
        }

        private float PerShot
        {
            get { return _shots.Count > 0 ? (float)_damage / _shots.Count : 0f; }
        }

        // ---------------- 精準閃避（TC-RUN-01、02）----------------

        /// <summary>Sandbox 不是正式關卡，沒有精準閃避，所以在這裡加上。</summary>
        private IEnumerator DodgeRoom()
        {
            yield return Sandbox();
            _enemyBullet = Get<BossController[]>(FindAnyObjectByType<MonsterLab>(), "bosses")[0].BulletPrefab;
            new GameObject("PerfectDodge").AddComponent<PerfectDodge>();
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>回到原點，等冷卻與上一次的反擊結束；從右邊 distance 單位射來幾發子彈，同時往上閃避。</summary>
        private IEnumerator Dodge(float distance, int bullets)
        {
            PlayerController player = Player;
            yield return new WaitForSeconds(1.2f);
            while (player.Modifiers.Countering)
            {
                yield return null;
            }

            player.Teleport(Vector2.zero);
            player.Heal(999);
            yield return new WaitForSeconds(0.2f);
            for (int i = 0; i < bullets; i++)
            {
                Vector2 from = (Vector2)player.transform.position + Vector2.right * (distance + 0.1f * i);
                PoolRegistry.FireProjectile(_enemyBullet, from, Vector2.left, BulletSpeed, 5, 3f, null);
            }

            Script.Direction = Vector2.up;
            Script.Dodge = true;
            yield return null;
            yield return null;
            Script.Release();
        }

        private IEnumerator BulletDodge()
        {
            yield return DodgeRoom();
            PlayerController player = Player;
            PerfectDodge feature = PerfectDodge.Instance;
            yield return Dodge(0f, 0);
            int none = feature.Count;
            yield return Dodge(5f, 1);
            int early = feature.Count - none;

            yield return Dodge(1.5f, 4);
            int perfect = feature.Count - none - early;
            float start = Time.time;
            float slow = 0f;
            float slowest = 1f;
            for (float left = 0.8f; left > 0f; left -= Time.unscaledDeltaTime)
            {
                slow += Time.timeScale < 0.9f ? Time.unscaledDeltaTime : 0f;
                slowest = Mathf.Min(slowest, Time.timeScale);
                yield return null;
            }

            while (player.Modifiers.Countering && Time.time - start < 5f)
            {
                yield return null;
            }

            float seconds = Time.time - start;
            yield return Shoot(3f, 1.2f);
            float normal = PerHit;
            yield return Dodge(1.5f, 1);
            yield return Shoot(3f, 1.2f);
            float counter = PerHit;
            Check("TC-RUN-01", "沒有威脅時閃避觸發 " + none + " 次、子彈還在 5 單位外 " + early + " 次、快打中（4 發）" + perfect + " 次；慢動作 " +
                               slow.ToString("F2") + " 秒（timeScale " + slowest.ToString("F2") + "）、反擊 " + seconds.ToString("F2") + " 秒；每發傷害平時 " +
                               normal.ToString("F1") + "、反擊中 " + counter.ToString("F1"),
                none == 0 && early == 0 && perfect == 1 && About(slow, 0.35f, 0.1f) && About(slowest, 0.3f, 0.01f) &&
                About(seconds, 2f, 0.1f) && About(normal, 10f, 0.01f) && About(counter, 15f, 0.01f));
        }

        private static EnemyBase BeamPrefab()
        {
            foreach (EnemyBase prefab in Get<EnemyBase[]>(FindAnyObjectByType<MonsterLab>(), "enemies"))
            {
                var beam = prefab.GetComponent<BeamBehaviour>();
                if (beam != null && beam.enabled)
                {
                    return prefab;
                }
            }

            return null;
        }

        private IEnumerator ThroughAttacks()
        {
            yield return DodgeRoom();
            PlayerController player = Player;
            PerfectDodge feature = PerfectDodge.Instance;
            yield return Dodge(0f, 0);
            int hp = player.Hp;
            for (int i = 0; i < 3; i++)
            {
                PoolRegistry.FireProjectile(_enemyBullet, player.transform.position, Vector2.right, 1f, 5, 0.1f, null); // 閃避途中直接打在身上
                yield return null;
            }

            yield return new WaitForSeconds(0.4f);
            int bullets = feature.Count;
            bool safe = player.Hp == hp;

            // 光束已經鎖定、快射出時，迎著光束閃避，全程都在光束裡
            yield return new WaitForSeconds(1.2f);
            while (player.Modifiers.Countering)
            {
                yield return null;
            }

            player.Teleport(Vector2.zero);
            EnemyBase enemy = Spawn(BeamPrefab(), Vector2.right * 5.5f, false);
            var beam = enemy.GetComponent<BeamBehaviour>();
            FieldInfo phase = typeof(BeamBehaviour).GetField("_phase", Hidden);
            FieldInfo timer = typeof(BeamBehaviour).GetField("_timer", Hidden);
            FieldInfo direction = typeof(BeamBehaviour).GetField("_direction", Hidden);
            float limit = 20f;
            while (limit > 0f && ((int)phase.GetValue(beam) != 1 || (float)timer.GetValue(beam) > 0.04f))
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            int before = feature.Count;
            hp = player.Hp;
            Script.Direction = -(Vector2)direction.GetValue(beam);
            Script.Dodge = true;
            yield return null;
            yield return null;
            Script.Release();
            yield return new WaitForSeconds(0.25f);
            bool through = feature.Count == before + 1 && player.Hp == hp;
            Check("TC-RUN-02", "閃避途中被 3 發子彈打到，觸發 " + bullets + " 次、HP 不變：" + safe + "；用閃避穿過" + enemy.Data.displayName + "的光束：" + through,
                bullets == 1 && safe && limit > 0f && through);
            enemy.Kill();
            yield return null;
        }

        // ---------------- 三選一強化（TC-RUN-03）----------------

        private static IEnumerator WaitOpen()
        {
            for (float limit = 8f; limit > 0f && !PerkPicker.Instance.IsOpen; limit -= Time.unscaledDeltaTime)
            {
                yield return null;
            }
        }

        private static bool Different(List<Perk> offer)
        {
            return offer.Count == PerkRules.Choices && new HashSet<Perk>(offer).Count == offer.Count;
        }

        private static string Names(IEnumerable<Perk> perks)
        {
            var names = new List<string>();
            foreach (Perk perk in perks)
            {
                names.Add(perk.Name);
            }

            return string.Join("、", names.ToArray());
        }

        /// <summary>血條下方的小圖示數量。</summary>
        private static int Icons()
        {
            int count = 0;
            foreach (Transform child in GameObject.Find("RunHud").transform)
            {
                count += child.name.StartsWith("Perk") ? 1 : 0;
            }

            return count;
        }

        private static bool Neutral(RunModifiers modifiers)
        {
            var plain = new RunModifiers();
            foreach (PropertyInfo property in typeof(RunModifiers).GetProperties())
            {
                if (!Equals(property.GetValue(modifiers, null), property.GetValue(plain, null)))
                {
                    return false;
                }
            }

            return true;
        }

        private IEnumerator Picks()
        {
            TestSave.Reset();
            yield return Go("Level1");
            PerkPicker picker = PerkPicker.Instance;
            PlayerController player = Player;
            yield return ClearArea(Area(SectorType.Encounter));
            yield return WaitOpen();
            var offer = new List<Perk>(picker.Offered);
            string firstOffer = Names(offer);
            float clock = RankSystem.Instance.ElapsedSeconds;
            bool frozen = Different(offer) && State == GameState.Upgrade && Time.timeScale <= 0f;
            Script.Pause = true;
            yield return null;
            Script.Pause = false;
            yield return null;
            bool escape = State == GameState.Upgrade;
            yield return new WaitForSecondsRealtime(0.25f);
            bool locked = picker.IsOpen && RankSystem.Instance.ElapsedSeconds <= clock;
            yield return WaitState(GameState.Gameplay);
            bool first = picker.Taken.Count == 1 && picker.Taken[0] == offer[0];

            // 第二次：HP 剩 30 左右時一定有緊急修復，用滑鼠點它
            yield return new WaitForSeconds(0.6f);
            player.Heal(999);
            CombatSystem.ApplyDamage(player, Mathf.RoundToInt((player.Hp - 30) / player.Modifiers.DamageTaken));
            int low = player.Hp;
            picker.AutoPick = false;
            yield return ClearArea(Area(SectorType.Lockdown));
            yield return WaitOpen();
            offer = new List<Perk>(picker.Offered);
            int repair = offer.FindIndex(perk => perk.Id == PerkRules.Repair);
            bool fresh = Different(offer) && repair >= 0 && (picker.Taken[0].Id == PerkRules.Repair || !offer.Contains(picker.Taken[0]));
            Click(picker.transform.Find("PerkPicker/Card0")); // 剛出現時點了沒有作用
            yield return new WaitForSecondsRealtime(0.8f);
            bool waits = picker.IsOpen;
            Click(picker.transform.Find("PerkPicker/Card" + Mathf.Max(0, repair)));
            yield return null;
            int healed = player.Hp;
            bool clicked = picker.Taken.Count == 2 && picker.Taken[1].Id == PerkRules.Repair && State == GameState.Gameplay && healed == low + 40;
            yield return null;
            yield return null;
            int icons = Icons();
            string taken = Names(picker.Taken);
            yield return Win(false);
            bool boss = !picker.IsOpen && picker.Taken.Count == 2;

            yield return Go("Level1");
            picker = PerkPicker.Instance;
            picker.AutoPick = false;
            bool reset = picker.Taken.Count == 0 && Neutral(Player.Modifiers);
            yield return ClearArea(Area(SectorType.Encounter));
            yield return WaitOpen();
            yield return new WaitForSecondsRealtime(0.7f);
            Click(picker.transform.Find("PerkPicker/Skip"));
            yield return null;
            bool skipped = picker.Taken.Count == 0 && State == GameState.Gameplay;
            Check("TC-RUN-03", "清完一區出現「" + firstOffer + "」，時間停止：" + frozen + "、按 ESC 沒有作用：" + escape + "、0.5 秒內不收輸入：" + (locked && waits) +
                               "；選完繼續：" + first + "；HP " + low + " 時有緊急修復且不重複：" + fresh + "，點選後 HP " + healed + "：" + clicked +
                               "；這一場「" + taken + "」，圖示 " + icons + " 個；Boss 區不出現：" + boss + "；下一場歸零：" + reset + "；可以不選：" + skipped,
                frozen && escape && locked && waits && first && fresh && clicked && icons == 2 && boss && reset && skipped);
        }

        // ---------------- 強化的數值（TC-RUN-04）----------------

        private IEnumerator With(string id)
        {
            yield return Sandbox();
            if (id != null)
            {
                Find(id).Apply(Player.Modifiers);
            }

            yield return new WaitForSeconds(0.7f);
        }

        private IEnumerator PerkNumbers()
        {
            var notes = new List<string>();
            bool good = true;
            foreach (string id in new[] { null, "heavy", "rapid", "glass", "armor", "split" })
            {
                yield return With(id);
                PlayerController player = Player;
                Script.Direction = Vector2.right;
                yield return new WaitForSeconds(0.3f);
                float speed = Rb2DCompat.GetVelocity(player.GetComponent<Rigidbody2D>()).magnitude;
                Script.Direction = Vector2.zero;
                yield return Shoot(id == "split" ? 8f : 4f, 3f); // 站遠一點，散射彈的側彈才不會也打中靶
                float rate = Rate;
                float far = PerShot;
                int taken = CombatSystem.ApplyDamage(player, 10);
                yield return Shoot(1.4f, 2f);
                float near = PerShot;

                float expectedRate = id == "heavy" ? 2.6f : id == "rapid" ? 5.6f : 4f;
                float expectedFar = id == "heavy" ? 17f : id == "rapid" || id == "split" ? 8f : id == "glass" ? 13f : 10f;
                float expectedNear = id == "split" ? 14f : expectedFar;
                int expectedTaken = id == "glass" ? 13 : id == "armor" ? 8 : 10;
                float expectedSpeed = id == "armor" ? 4.6f : 5f;
                bool passed = About(rate, expectedRate, 0.1f) && About(far, expectedFar, 0.01f) && About(near, expectedNear, 0.01f) &&
                              taken == expectedTaken && About(speed, expectedSpeed, 0.05f);
                good &= passed;
                notes.Add((id == null ? "沒有強化" : Find(id).Name) + "：每秒 " + rate.ToString("F2") + " 發、每發 " + far.ToString("F1") +
                          (id == "split" ? "（貼近 " + near.ToString("F1") + "）" : string.Empty) + "、受到 10 傷害扣 " + taken + "、移動 " + speed.ToString("F2") +
                          (passed ? string.Empty : "（不符）"));
            }

            // 穿透彈：一發打穿第一隻，停在第二隻
            yield return With("pierce");
            EnemyBase prefab = Prefab("zombie_process");
            EnemyBase[] line = { Spawn(prefab, Vector2.right * 3f, true), Spawn(prefab, Vector2.right * 4.5f, true), Spawn(prefab, Vector2.right * 6f, true) };
            yield return new WaitForSeconds(1.2f);
            Script.Aim = line[1].Position;
            _shots.Clear();
            Script.Fire = true;
            for (float limit = 1f; limit > 0f && _shots.Count == 0; limit -= Time.deltaTime)
            {
                yield return null;
            }

            Script.Fire = false;
            yield return new WaitForSeconds(0.5f);
            Script.Aim = null;
            int[] lost = { line[0].MaxHp - line[0].Hp, line[1].MaxHp - line[1].Hp, line[2].MaxHp - line[2].Hp };
            good &= _shots.Count == 1 && lost[0] == 9 && lost[1] == 9 && lost[2] == 0;
            notes.Add("穿透彈：" + _shots.Count + " 發，前後三隻扣 " + lost[0] + "、" + lost[1] + "、" + lost[2]);

            // 快速閃避
            yield return With("dash");
            var starts = new List<float>();
            bool dodging = false;
            Script.Dodge = true;
            for (float left = 2.6f; left > 0f; left -= Time.deltaTime)
            {
                Script.Direction = starts.Count % 2 == 0 ? Vector2.left : Vector2.right;
                bool now = Player.StateName == "Dodge";
                if (now && !dodging)
                {
                    starts.Add(Time.time);
                }

                dodging = now;
                yield return null;
            }

            Script.Release();
            good &= starts.Count >= 3 && About(Shortest(starts), 0.72f, 0.05f);
            notes.Add("快速閃避：最短間隔 " + Shortest(starts).ToString("F2") + " 秒");

            // 反擊強化
            yield return DodgeRoom();
            Find(PerkRules.Counter).Apply(Player.Modifiers);
            yield return Dodge(1.5f, 1);
            float start = Time.time;
            yield return Shoot(3f, 1.2f);
            float hit = PerHit;
            while (Player.Modifiers.Countering && Time.time - start < 6f)
            {
                yield return null;
            }

            float counter = Time.time - start;
            good &= About(hit, 20f, 0.01f) && About(counter, 3f, 0.1f);
            notes.Add("反擊強化：每發 " + hit.ToString("F1") + "、持續 " + counter.ToString("F2") + " 秒");

            // 冷卻優化、淨化衝擊波
            var cooldowns = new float[2];
            var remaining = new int[2];
            for (int i = 0; i < 2; i++)
            {
                yield return With(i == 0 ? null : PerkRules.Cooldown);
                if (i == 1)
                {
                    Find(PerkRules.Purge).Apply(Player.Modifiers);
                }

                var skills = Player.GetComponent<PlayerSkillController>();
                skills.DebugUnlockAll = true;
                for (int b = 0; b < 6; b++)
                {
                    Vector2 outward = VectorUtil.Rotate(Vector2.right, b * 60f);
                    PoolRegistry.FireProjectile(_enemyBullet, (Vector2)Player.transform.position + outward * 1.5f, outward, 0.2f, 5, 4f, null);
                }

                Script.Skill = 0;
                yield return null;
                yield return null;
                Script.Skill = -1;
                cooldowns[i] = skills.CooldownRemaining(0);
                yield return new WaitForSeconds(0.2f);
                var bullets = new List<Projectile>();
                BulletQuery.Collect(bullets);
                remaining[i] = bullets.Count;
            }

            good &= cooldowns[0] > 1f && About(cooldowns[1] / Mathf.Max(0.1f, cooldowns[0]), 0.75f, 0.02f) && remaining[0] == 6 && remaining[1] == 0;
            notes.Add("冷卻優化：Q 冷卻 " + cooldowns[0].ToString("F1") + " → " + cooldowns[1].ToString("F1") + " 秒；淨化衝擊波：範圍內子彈剩 " + remaining[0] + " → " + remaining[1]);
            Check("TC-RUN-04", string.Join("；", notes.ToArray()), good);
        }

        // ---------------- 威脅等級：解鎖、選擇、存檔（TC-RUN-05）----------------

        private static LevelCardView Card(string levelId)
        {
            foreach (LevelCardView view in FindObjectsByType<LevelCardView>(FindObjectsSortMode.None))
            {
                if (view.Level != null && view.Level.levelId == levelId)
                {
                    return view;
                }
            }

            return null;
        }

        private IEnumerator ThreatScreen()
        {
            TestSave.Reset();
            ThreatLevel.Select(0);
            yield return Go(GameStateManager.LevelSelectScene);
            yield return new WaitForSecondsRealtime(0.3f);
            var picker = FindAnyObjectByType<ThreatPicker>();
            bool closed = picker != null && !Get<Button>(picker, "_more").gameObject.activeSelf;
            string hint = Get<TMP_Text>(picker, "_text").text;
            LevelPreviewUI.Instance.Show(Card("level3"));
            bool hidden = !picker.gameObject.activeSelf;

            SaveSystem.Instance.Data.RecordClear("level1", Rank.B, 200);
            yield return Go(GameStateManager.LevelSelectScene);
            yield return new WaitForSecondsRealtime(0.3f);
            picker = FindAnyObjectByType<ThreatPicker>();
            bool second = !Get<Button>(picker, "_more").gameObject.activeSelf; // 預設選還沒通關的關卡 2
            LevelPreviewUI.Instance.Show(Card("level1"));
            var more = Get<Button>(picker, "_more");
            var less = Get<Button>(picker, "_less");
            bool range = more.gameObject.activeSelf && more.interactable && !less.interactable;
            Click(more);
            Click(more); // 只開放到 1，第二次沒有作用
            string shown = Get<TMP_Text>(picker, "_value").text + "（" + Get<TMP_Text>(picker, "_text").text.Replace("\n", "；") + "）";
            range &= ThreatLevel.Selected == 1 && !more.interactable && less.interactable && ThreatLevel.For(SaveSystem.Instance.Data, "level2") == 0;

            Extras.Perks = false;
            Card("level1").Button.onClick.Invoke();
            yield return WaitScene("Level1");
            yield return new WaitForSecondsRealtime(0.3f);
            string card = LevelOverlayUI.Instance.transform.Find("LevelOverlay/TitleCard/Number").GetComponent<TMP_Text>().text;
            bool entered = ThreatLevel.Current == 1 && card.Contains("威脅等級 1") && GameObject.Find("RunHud/Threat") != null;
            Find("harvest").Apply(Player.Modifiers);
            yield return Win(false);
            LevelResult result = LevelManager.Instance.LastResult;
            var ui = FindAnyObjectByType<ResultUI>();
            string title = Get<TMP_Text>(ui, "titleText").text;
            string tip = Get<TMP_Text>(ui, "tipText").text;
            string chips = Get<TMP_Text[]>(ui, "rowNotes")[4].text;
            bool settled = result.Threat == 1 && result.OpenedThreat == 2 && result.ChipsFromExtras == 3 && title.Contains("威脅 1") &&
                           tip.Contains("威脅等級 2") && chips.Contains("額外 +3");
            Extras.Perks = true;

            Reload(); // 等同重開遊戲後讀檔
            yield return Go(GameStateManager.LevelSelectScene);
            yield return new WaitForSecondsRealtime(0.3f);
            LevelPreviewUI.Instance.Show(Card("level1"));
            string record = Get<TMP_Text>(LevelPreviewUI.Instance, "recordText").text;
            bool kept = ThreatLevel.Best(SaveSystem.Instance.Data, "level1") == 1 && ThreatLevel.Unlocked(SaveSystem.Instance.Data, "level1") == 2 &&
                        record.Contains("威脅 1");
            ThreatLevel.Select(0);
            Check("TC-RUN-05", "還沒通關時不能調整，顯示「" + hint + "」：" + (closed && second) + "；鎖定的關卡不顯示：" + hidden + "；通關後可調到 " + shown + "：" + range +
                               "；進入後「" + card + "」：" + entered + "；結算「" + title + "」晶片「" + chips + "」，提示開放 2 級：" + settled + "；重讀存檔後「" + record + "」：" + kept,
                closed && hidden && second && range && entered && settled && kept);
        }

        // ---------------- 威脅等級：數值（TC-RUN-06）----------------

        private static EnemyBase LevelPrefab(bool ranged)
        {
            foreach (SectorConfig config in LevelManager.Instance.Level.sectors)
            {
                foreach (WaveConfig wave in config.waves)
                {
                    foreach (WaveEntry entry in wave.entries)
                    {
                        if (entry.prefab != null && (ranged ? entry.prefab.GetComponent<RangedShootBehaviour>() != null
                                : entry.prefab.GetComponent<ChaseBehaviour>() != null && entry.prefab.GetComponent<RangedShootBehaviour>() == null))
                        {
                            return entry.prefab;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>找一條 8 單位長、沒有牆與掩體的水平線，回傳左端。</summary>
        private static Vector2 OpenRow(Bounds area)
        {
            for (float offset = 0f; offset < area.extents.y - 1f; offset += 0.5f)
            {
                foreach (float y in new[] { area.center.y + offset, area.center.y - offset })
                {
                    var from = new Vector2(area.center.x - 4f, y);
                    if (Physics2D.BoxCast(from, new Vector2(0.4f, 1.2f), 0f, Vector2.right, 8f, 1 << GameLayers.Environment).collider == null)
                    {
                        return from;
                    }
                }
            }

            return new Vector2(area.center.x - 4f, area.center.y);
        }

        private static float BossValue(string property)
        {
            return (float)typeof(BossController).GetProperty(property, Hidden).GetValue(LevelManager.Instance.Boss, null);
        }

        private IEnumerator ThreatNumbers()
        {
            Extras.Perks = false; // 清區時不要跳出選擇
            var taken = new int[2];
            var walk = new float[2];
            var bullet = new float[2];
            var gap = new float[2];
            var attack = new float[2];
            var move = new float[2];
            var hp = new int[2];
            for (int i = 0; i < 2; i++)
            {
                ThreatLevel.TestLevel = i * ThreatLevel.Max;
                yield return Go("Level1");
                yield return new WaitForSeconds(0.5f);
                PlayerController player = Player;
                taken[i] = CombatSystem.ApplyDamage(player, 10);
                attack[i] = BossValue("AttackInterval");
                move[i] = BossValue("MoveSpeed");
                hp[i] = LevelManager.Instance.Boss.MaxHp;
                Sector area = Area(SectorType.Lockdown);
                yield return ClearArea(area);
                Vector2 left = OpenRow(area.GetComponent<Collider2D>().bounds);
                player.Teleport(left);

                // 走路：離玩家還遠（不會撲擊）時的最高速度
                EnemyBase walker = Instantiate(LevelPrefab(false), left + Vector2.right * 8f, Quaternion.identity);
                hp[i] += walker.MaxHp;
                for (float time = 0f; time < 4f && Vector2.Distance(walker.Position, player.transform.position) > 4.5f; time += Time.deltaTime)
                {
                    walk[i] = Mathf.Max(walk[i], Rb2DCompat.GetVelocity(walker.GetComponent<Rigidbody2D>()).magnitude);
                    yield return null;
                }

                walker.Kill();
                yield return new WaitForSeconds(0.5f);

                // 遠程怪：子彈速度與開火間隔
                EnemyBase shooter = Instantiate(LevelPrefab(true), left + Vector2.right * 6f, Quaternion.identity);
                var gun = shooter.GetComponent<RangedShootBehaviour>();
                FieldInfo count = typeof(RangedShootBehaviour).GetField("_shots", Hidden);
                int fired = 0;
                var times = new List<float>();
                var bullets = new List<Projectile>();
                for (float time = 0f; time < 15f && times.Count < 4; time += Time.deltaTime)
                {
                    int now = (int)count.GetValue(gun);
                    if (now != fired)
                    {
                        fired = now;
                        times.Add(Time.time);
                        BulletQuery.Collect(bullets);
                        bullet[i] = bullets.Count > 0 ? bullets[0].Speed : bullet[i];
                    }

                    player.Heal(999);
                    yield return null;
                }

                gap[i] = times.Count > 1 ? (times[times.Count - 1] - times[0]) / (times.Count - 1) : 0f;
                shooter.Kill();
            }

            ThreatLevel.TestLevel = -1;
            Extras.Perks = true;
            Check("TC-RUN-06", "威脅 0 → 5：受到 10 傷害扣 " + taken[0] + " → " + taken[1] + "；走路 " + walk[0].ToString("F2") + " → " + walk[1].ToString("F2") +
                               "；子彈速度 " + bullet[0].ToString("F1") + " → " + bullet[1].ToString("F1") + "；開火間隔 " + gap[0].ToString("F2") + " → " + gap[1].ToString("F2") +
                               " 秒；Boss 出招間隔 " + attack[0].ToString("F2") + " → " + attack[1].ToString("F2") + "、移動 " + move[0].ToString("F2") + " → " + move[1].ToString("F2") +
                               "；怪物與 Boss 的 HP 合計 " + hp[0] + " → " + hp[1],
                taken[0] == 10 && taken[1] == 16 && Ratio(walk, 1.25f, 0.06f) && Ratio(bullet, 1.3f, 0.01f) && Ratio(gap, 0.75f, 0.05f) &&
                Ratio(attack, 0.75f, 0.01f) && Ratio(move, 1.25f, 0.01f) && hp[0] == hp[1]);
        }

        private static bool Ratio(float[] values, float expected, float tolerance)
        {
            return values[0] > 0f && About(values[1] / values[0], expected, tolerance);
        }

        // ---------------- 活動障礙物（TC-RUN-07）----------------

        private IEnumerator Obstacle()
        {
            Extras.Perks = false;
            yield return Go("Level1");
            var car = FindAnyObjectByType<MovingObstacle>();
            if (car == null)
            {
                Extras.Perks = true;
                Check("TC-RUN-07", "關卡 1 沒有活動障礙物，先執行選單「工具/活動障礙物：放入關卡 1」", false);
                yield break;
            }

            yield return ClearArea(LevelManager.Instance.Sectors[2]); // 車輛在「斷裂橋面」，先清掉怪物才不會干擾
            Vector2 axis = car.Travel.normalized;
            Vector2 origin = car.transform.position;
            float low = 0f;
            float high = 0f;
            for (float left = 18f; left > 0f; left -= Time.deltaTime)
            {
                float along = Vector2.Dot((Vector2)car.transform.position - origin, axis);
                low = Mathf.Min(low, along);
                high = Mathf.Max(high, along);
                yield return null;
            }

            GameStateManager.Instance.Pause();
            Vector2 held = car.transform.position;
            yield return new WaitForSecondsRealtime(1f);
            bool still = Vector2.Distance(held, car.transform.position) < 0.001f;
            GameStateManager.Instance.Resume();

            // 開到路線中段時站到它前面
            Vector2 last = car.transform.position;
            float side = 0f;
            for (float limit = 20f; limit > 0f; limit -= Time.deltaTime)
            {
                yield return new WaitForFixedUpdate();
                Vector2 now = car.transform.position;
                side = Mathf.Sign(Vector2.Dot(now - last, axis));
                bool moving = Vector2.Distance(now, last) > 0.005f;
                last = now;
                float along = Vector2.Dot(now - origin, axis);
                if (moving && Mathf.Abs(along - (low + high) * 0.5f) < 1f)
                {
                    break;
                }
            }

            PlayerController player = Player;
            Vector2 heading = axis * side;
            float half = car.GetComponent<BoxCollider2D>().size.x * 0.5f * Mathf.Abs(car.transform.lossyScale.x);
            player.Teleport((Vector2)car.transform.position + heading * (half + 1.2f));
            Vector2 stand = player.transform.position;
            int hp = player.Hp;
            float nearest = float.MaxValue;
            for (float left = 3.5f; left > 0f; left -= Time.deltaTime)
            {
                nearest = Mathf.Min(nearest, Vector2.Dot((Vector2)player.transform.position - (Vector2)car.transform.position, heading) - half);
                yield return null;
            }

            float gone = Vector2.Dot((Vector2)player.transform.position - (Vector2)car.transform.position, heading) - half;
            bool yields = nearest > 0.35f && gone > nearest + 1f && Vector2.Distance(stand, player.transform.position) < 0.05f && player.Hp == hp;

            var prefab = Get<Projectile>(player, "bulletPrefab");
            Vector2 target = car.transform.position;
            Projectile shot = Instantiate(prefab);
            Vector2 toCar = (target - (Vector2)player.transform.position).normalized;
            shot.Launch((Vector2)player.transform.position + toCar * 0.6f, toCar, 18f, 10, 2f, player.transform, null);
            for (float left = 1f; left > 0f && shot.IsFlying; left -= Time.deltaTime)
            {
                yield return null;
            }

            bool blocks = !shot.IsFlying && Vector2.Distance(shot.transform.position, car.transform.position) < half + 1f;
            Destroy(shot.gameObject);
            Extras.Perks = true;
            Check("TC-RUN-07", "來回 " + (high - low).ToString("F1") + " 單位（設定 " + car.Travel.magnitude.ToString("F1") + "）；暫停時停住：" + still +
                              "；站在前面時停在 " + nearest.ToString("F2") + " 單位外再退開，不推人也不扣血：" + yields + "；擋住子彈：" + blocks,
                About(high - low, car.Travel.magnitude, 0.2f) && still && yields && blocks);
        }
    }
}
#endif
