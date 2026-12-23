#if UNITY_EDITOR || CYBER_AUTOTEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// P1 回歸量測（只在編輯器與測試版）：TC-MOV-01～03、TC-AIM-01（編輯器）、TC-AIM-02、TC-DOD-01～03、TC-FSM-01～03、
    /// TC-HIT-01～03、TC-RES-01～03、06、TC-LVL-02、04、05、TC-SKL-01、02、TC-RNK-06、07、TC-PAU-01、02、TC-UI-02、04、
    /// TC-LIC-01、TC-STB-02。用腳本代替鍵盤滑鼠，遊戲程式與玩家操作時相同。
    /// 其餘 P1 案例由單元測試、自動遊玩與其他量測工具執行，見 docs/AUTOTEST.md。
    /// </summary>
    public class CoreProbe : ProbeBase
    {
        private readonly List<float> _hurtTimes = new List<float>();
        private readonly List<int> _hurtAmounts = new List<int>();
        private readonly List<string> _aimReports = new List<string>();
        private readonly List<float> _shotTimes = new List<float>();
        private IDamageable _watched;
        private int _watchedHits;
        private int _watchedDamage;
        private int _shots;
        private int _ignored;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/P1 回歸量測（角色、狀態機、資源、關卡、選單，Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<CoreProbe>();
        }

        protected override string Prefix
        {
            get { return "[P1]"; }
        }

        private void OnEnable()
        {
            CombatSystem.PlayerDamaged += HandlePlayerDamaged;
            CombatSystem.DamageApplied += HandleDamage;
            AudioManager.SfxPlayed += HandleSfx;
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            CombatSystem.PlayerDamaged -= HandlePlayerDamaged;
            CombatSystem.DamageApplied -= HandleDamage;
            AudioManager.SfxPlayed -= HandleSfx;
            Application.logMessageReceived -= HandleLog;
        }

        private void HandlePlayerDamaged(int amount)
        {
            _hurtTimes.Add(Time.time);
            _hurtAmounts.Add(amount);
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            if (!ReferenceEquals(target, _watched))
            {
                return;
            }

            _watchedHits++;
            _watchedDamage += amount;
        }

        private void HandleSfx(Sfx sound)
        {
            if (sound == Sfx.Shoot)
            {
                _shots++;
                _shotTimes.Add(Time.time);
            }
        }

        private void HandleLog(string message, string stack, LogType type)
        {
            _ignored += message.Contains("閃避無敵中，忽略") ? 1 : 0;
            if (message.StartsWith("[AimProbe]") && message.Contains("最大偏差"))
            {
                _aimReports.Add(message);
            }
        }

        protected override IEnumerator Steps()
        {
            yield return Movement();
            yield return Aiming();
            yield return Dodging();
            yield return Exclusive();
            yield return Contact();
            yield return Hurt();
            yield return Shield();
            yield return Death();
            yield return Drops();
            yield return Loading();
            yield return Defeat();
            yield return Clears();
            yield return Skills();
            yield return Pausing();
            yield return Credits();
            yield return Errors();
        }

        // ---------------- 共用 ----------------

        private static PlayerController Player
        {
            get { return PlayerController.Instance; }
        }

        /// <summary>開啟 Sandbox，關掉測試砲台、接觸傷害假人與原本的怪物，只留下玩家與測試靶。</summary>
        private IEnumerator Sandbox()
        {
            Script.Release();
            yield return Go("Sandbox");
            foreach (TestTurret turret in FindObjectsByType<TestTurret>(FindObjectsSortMode.None))
            {
                turret.gameObject.SetActive(false);
            }

            foreach (Hitbox hitbox in FindObjectsByType<Hitbox>(FindObjectsSortMode.None))
            {
                hitbox.gameObject.SetActive(false);
            }

            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                enemy.gameObject.SetActive(false);
            }

            Player.Teleport(Vector2.zero);
            yield return new WaitForSeconds(0.5f);
        }

        private static EnemyBase Prefab(string id)
        {
            foreach (EnemyBase prefab in Get<EnemyBase[]>(FindAnyObjectByType<MonsterLab>(), "enemies"))
            {
                if (prefab.Data.id == id)
                {
                    return prefab;
                }
            }

            return null;
        }

        private static EnemyBase Spawn(EnemyBase prefab, Vector2 offset, bool still)
        {
            EnemyBase enemy = Instantiate(prefab, (Vector2)Player.transform.position + offset, Quaternion.identity);
            if (still)
            {
                foreach (EnemyBehaviour behaviour in enemy.GetComponents<EnemyBehaviour>())
                {
                    behaviour.enabled = false;
                }
            }

            return enemy;
        }

        private void ClearHurt()
        {
            _hurtTimes.Clear();
            _hurtAmounts.Clear();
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

        private static string Seconds(float value)
        {
            return value >= float.MaxValue ? "—" : value.ToString("F2");
        }

        // ---------------- 移動（TC-MOV-01～03）----------------

        private float _speed;
        private float _turn;

        /// <summary>移動穩定後，用 25 個物理步階的位移算出速度，並比較實際方向與輸入方向。</summary>
        private IEnumerator MeasureSpeed(Vector2 direction)
        {
            Player.Teleport(Vector2.zero);
            Script.Direction = direction;
            for (int i = 0; i < 5; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            var body = Player.GetComponent<Rigidbody2D>();
            Vector2 from = body.position;
            for (int i = 0; i < 25; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Vector2 moved = body.position - from;
            Script.Direction = Vector2.zero;
            _speed = moved.magnitude / (25f * Time.fixedDeltaTime);
            _turn = Vector2.Angle(moved, direction);
            yield return new WaitForSeconds(0.1f);
        }

        private IEnumerator Movement()
        {
            yield return Sandbox();
            string[] names = { "W", "WD", "D", "SD", "S", "SA", "A", "WA" };
            float low = float.MaxValue;
            float high = 0f;
            float turn = 0f;
            var speeds = new List<string>();
            for (int i = 0; i < names.Length; i++)
            {
                float angle = (90f - 45f * i) * Mathf.Deg2Rad;
                // 斜向和鍵盤一樣送 (±1, ±1)，由 InputHandler 正規化
                yield return MeasureSpeed(new Vector2(Mathf.Round(Mathf.Cos(angle)), Mathf.Round(Mathf.Sin(angle))));
                low = Mathf.Min(low, _speed);
                high = Mathf.Max(high, _speed);
                turn = Mathf.Max(turn, _turn);
                speeds.Add(names[i] + " " + _speed.ToString("F2"));
            }

            Check("TC-MOV-01", "八方向速度 " + string.Join("、", speeds.ToArray()) + "，方向誤差最大 " + turn.ToString("F1") + " 度",
                high - low < 0.02f * high && turn < 1f && Mathf.Abs(high - Player.Stats.moveSpeed) < 0.1f);

            float plain = _speed;
            _shots = 0;
            Script.Fire = true;
            yield return MeasureSpeed(Vector2.right);
            Script.Fire = false;
            Check("TC-MOV-03", "射擊中移動速度 " + _speed.ToString("F2") + "，不射擊 " + plain.ToString("F2") + "；移動期間發射 " + _shots + " 發",
                Mathf.Abs(_speed - plain) < 0.05f && _shots > 0);

            int vsync = QualitySettings.vSyncCount;
            int target = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            var rates = new List<string>();
            low = float.MaxValue;
            high = 0f;
            foreach (int fps in new[] { 30, 60, 144 })
            {
                Application.targetFrameRate = fps;
                Player.Teleport(new Vector2(-9f, 0f));
                yield return new WaitForSecondsRealtime(0.5f);
                Vector2 from = Player.transform.position;
                float start = Time.time;
                int frames = Time.frameCount;
                Script.Direction = Vector2.right;
                yield return new WaitForSeconds(3f);
                float distance = Vector2.Distance(Player.transform.position, from);
                float seconds = Time.time - start;
                Script.Direction = Vector2.zero;
                low = Mathf.Min(low, distance);
                high = Mathf.Max(high, distance);
                rates.Add(fps + " FPS（實際 " + ((Time.frameCount - frames) / seconds).ToString("F0") + "）" + distance.ToString("F2"));
            }

            QualitySettings.vSyncCount = vsync;
            Application.targetFrameRate = target;
            Check("TC-MOV-02", "往右 3 秒的位移：" + string.Join("、", rates.ToArray()) + "，差異 " + ((high - low) / high * 100f).ToString("F1") + "%",
                high - low <= 0.05f * high);
        }

        // ---------------- 瞄準與射速（TC-AIM-01、02）----------------

        private IEnumerator Aiming()
        {
            yield return Sandbox();
#if UNITY_EDITOR
            _aimReports.Clear();
            Camera view = Camera.main;
            Script.Pointer = new Vector2(view.pixelWidth * 0.72f, view.pixelHeight * 0.63f);
            var probe = new GameObject("AimProbe").AddComponent<AimProbe>();
            yield return new WaitForSeconds(6f);
            for (int i = 0; i < 8; i++)
            {
                Script.Direction = i % 2 == 0 ? Vector2.right : Vector2.left; // 攝影機跟著移動，螢幕上的滑鼠不動
                yield return new WaitForSeconds(0.8f);
            }

            Script.Release();
            Script.Pointer = null;
            Destroy(probe.gameObject);
            float worst = 0f;
            bool still = false;
            bool moving = false;
            foreach (string report in _aimReports)
            {
                string number = report.Substring(report.IndexOf("最大偏差", StringComparison.Ordinal) + 4).Trim().Split(' ')[0];
                worst = Mathf.Max(worst, float.Parse(number, System.Globalization.CultureInfo.InvariantCulture));
                still |= report.Contains("靜止");
                moving |= report.Contains("移動");
            }

            Check("TC-AIM-01", view.pixelWidth + "×" + view.pixelHeight + "，靜止與移動射擊的最大偏差 " + worst.ToString("F3") + " 像素",
                still && moving && worst <= 1f);
#endif

            var target = FindAnyObjectByType<TrainingTarget>();
            Player.Teleport((Vector2)target.transform.position + Vector2.left * 4f);
            Script.Aim = target.transform.position;
            yield return new WaitForSeconds(1.2f); // 等前一項還在飛的子彈消失（存活 0.7 秒），才不會多算命中
            _watched = target;
            _watchedHits = 0;
            _watchedDamage = 0;
            _shotTimes.Clear();
            Script.Fire = true;
            yield return new WaitForSeconds(10f);
            Script.Fire = false;
            yield return new WaitForSeconds(0.8f);
            _watched = null;
            float rate = Rate();
            Check("TC-AIM-02", "按住 10 秒發射 " + _shotTimes.Count + " 發、命中 " + _watchedHits + " 發，平均 " + rate.ToString("F2") + " 發／秒，每發 " +
                               ((float)_watchedDamage / Mathf.Max(1, _watchedHits)).ToString("F1") + " 傷害",
                Mathf.Abs(rate - 4f) < 0.08f && _watchedHits == _shotTimes.Count && _watchedDamage == _watchedHits * 10);

            Player.GetComponent<PlayerSkillController>().DebugUnlockAll = true;
            _shotTimes.Clear();
            Script.Skill = 2;
            Script.Fire = true;
            yield return null;
            yield return null;
            Script.Skill = -1;
            yield return new WaitForSeconds(4.8f);
            bool active = Player.GetComponent<PlayerSkillController>().OverloadActive;
            Script.Release();
            Script.Aim = null;
            rate = Rate();
            Check("TC-SKL-USE", "過載期間按住射擊，平均 " + rate.ToString("F2") + " 發／秒（平時的 1.5 倍）", active && Mathf.Abs(rate - 6f) < 0.12f);
        }

        /// <summary>第一發到最後一發的平均射速。</summary>
        private float Rate()
        {
            return _shotTimes.Count < 2 ? 0f : (_shotTimes.Count - 1) / (_shotTimes[_shotTimes.Count - 1] - _shotTimes[0]);
        }

        // ---------------- 閃避（TC-DOD-01～03）----------------

        private IEnumerator Dodging()
        {
            yield return Sandbox();
            Projectile bullet = Get<BossController[]>(FindAnyObjectByType<MonsterLab>(), "bosses")[0].BulletPrefab;
            PlayerController player = Player;
            yield return new WaitForSeconds(1.2f);
            int hp = player.Hp;
            _ignored = 0;
            Script.Direction = Vector2.right;
            Script.Dodge = true;
            yield return null;
            Script.Dodge = false;
            float limit = 1f;
            while (!player.IsDodgeInvincible && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            float start = Time.time;
            while (player.IsDodgeInvincible)
            {
                if (Time.time - start < 0.25f) // 彈幕下一幀才判定，最後一小段不發射
                {
                    PoolRegistry.FireProjectile(bullet, player.transform.position, Vector2.right, 1f, 5, 0.1f, null); // 直接生在玩家身上
                }

                yield return null;
            }

            float window = Time.time - start;
            Script.Direction = Vector2.zero;
            bool safe = player.Hp == hp;
            int ignored = _ignored;
            yield return new WaitForSeconds(0.2f);
            PoolRegistry.FireProjectile(bullet, player.transform.position, Vector2.right, 1f, 5, 0.1f, null);
            yield return new WaitForSeconds(0.1f);
            Check("TC-DOD-01", "閃避 " + window.ToString("F2") + " 秒內被 " + ignored + " 發彈幕命中，HP 不變：" + safe + "；結束後再命中 HP " + hp + " → " + player.Hp,
                safe && ignored > 0 && Mathf.Abs(window - 0.3f) < 0.05f && player.Hp == hp - 5);

            yield return new WaitForSeconds(1.2f);
            var starts = new List<float>();
            bool dodging = false;
            Script.Dodge = true; // 每一幀都按
            for (float left = 3.4f; left > 0f; left -= Time.deltaTime)
            {
                Script.Direction = starts.Count % 2 == 0 ? Vector2.left : Vector2.right;
                bool now = player.StateName == "Dodge";
                if (now && !dodging)
                {
                    starts.Add(Time.time);
                }

                dodging = now;
                yield return null;
            }

            Script.Release();
            Check("TC-DOD-02", "連續按 3.4 秒只閃避 " + starts.Count + " 次，最短間隔 " + Seconds(Shortest(starts)) + " 秒",
                starts.Count >= 2 && Shortest(starts) >= 0.98f);

            yield return new WaitForSeconds(1.2f);
            Script.Direction = Vector2.up;
            Script.Dodge = true;
            yield return null;
            yield return null;
            Script.Release();
            yield return new WaitForSeconds(0.1f);
            bool started = player.IsDodgeInvincible;
            GameStateManager.Instance.Pause();
            yield return new WaitForSecondsRealtime(1f);
            GameStateManager.Instance.Resume();
            yield return new WaitForSeconds(0.35f);
            bool ended = !player.IsDodgeInvincible;
            hp = player.Hp;
            CombatSystem.ApplyDamage(player, 5);
            Check("TC-DOD-03", "閃避途中暫停 1 秒再繼續：無敵結束 " + ended + "，之後受擊 HP " + hp + " → " + player.Hp, started && ended && player.Hp == hp - 5);
        }

        // ---------------- 狀態機（TC-FSM-01～03）----------------

        private IEnumerator Exclusive()
        {
            yield return Sandbox();
            PlayerController player = Player;
            yield return new WaitForSeconds(1.2f);
            var sequence = new List<string>();
            bool consistent = true;
            Script.Fire = true;
            Script.Dodge = true;
            Script.Direction = Vector2.right;
            CombatSystem.ApplyDamage(player, 5); // 同一幀受擊、攻擊、閃避
            for (float left = 0.8f; left > 0f; left -= Time.deltaTime)
            {
                yield return null;
                string state = player.StateName;
                if (sequence.Count == 0 || sequence[sequence.Count - 1] != state)
                {
                    sequence.Add(state);
                }

                consistent &= (state == "Dodge") == player.IsDodgeInvincible;
            }

            Script.Release();
            Check("TC-FSM-03", "同一幀受擊、射擊與閃避，狀態依序為 " + string.Join(" → ", sequence.ToArray()) + "；閃避無敵只在 Dodge 狀態：" + consistent,
                sequence.Count > 1 && sequence[0] == "Hurt" && consistent);
        }

        private IEnumerator Death()
        {
            yield return Sandbox();
            EnemyBase enemy = Spawn(Prefab("zombie_process"), Vector2.right * 8f, false);
            yield return new WaitForSeconds(1.2f);
            Vector2 before = enemy.Position;
            yield return new WaitForSeconds(0.3f);
            float chasing = Vector2.Distance(enemy.Position, before);
            CombatSystem.ApplyDamage(enemy, 999);
            int enemyHp = enemy.Hp;
            string enemyState = enemy.StateName;
            before = enemy.Position;
            float drift = 0f;
            for (float left = 0.4f; left > 0f && enemy != null; left -= Time.deltaTime)
            {
                drift = Mathf.Max(drift, Vector2.Distance(enemy.Position, before));
                yield return null;
            }

            PlayerController player = Player;
            CombatSystem.ApplyDamage(player, 999);
            Check("TC-FSM-02", "受到 999 傷害後玩家 HP " + player.Hp + "、怪物 HP " + enemyHp, player.Hp == 0 && enemyHp == 0);
            _shots = 0;
            Vector2 place = player.transform.position;
            Script.Direction = Vector2.right;
            Script.Fire = true;
            Script.Dodge = true;
            yield return new WaitForSeconds(0.6f);
            Script.Release();
            float moved = Vector2.Distance(player.transform.position, place);
            Check("TC-FSM-01", "玩家狀態 " + player.StateName + "，死亡後按移動、射擊、閃避：位移 " + moved.ToString("F2") + "、發射 " + _shots +
                               " 發；怪物追擊中（0.3 秒移動 " + chasing.ToString("F2") + "）死亡後狀態 " + enemyState + "、位移 " + drift.ToString("F2"),
                player.StateName == "Die" && moved < 0.01f && _shots == 0 && enemyState == "Die" && chasing > 0.2f && drift < 0.05f);
        }

        // ---------------- 受擊（TC-HIT-01～03）----------------

        private IEnumerator Contact()
        {
            yield return Sandbox();
            PlayerController player = Player;
            Spawn(Prefab("zombie_process"), Vector2.right * 1.5f, false);
            ClearHurt();
            float limit = 6f;
            while (_hurtTimes.Count == 0 && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            float start = Time.time;
            int blinks = 0;
            bool visible = true;
            while (Time.time - start < 1.98f)
            {
                if (player.IsHitInvincible && player.BodyRenderer.enabled != visible)
                {
                    visible = player.BodyRenderer.enabled;
                    blinks++;
                }

                yield return null;
            }

            bool eight = true;
            foreach (int amount in _hurtAmounts)
            {
                eight &= amount == 8;
            }

            Check("TC-HIT-01", "貼著殭屍行程 2 秒受傷 " + _hurtTimes.Count + " 次（每次 8：" + eight + "），最短間隔 " + Seconds(Shortest(_hurtTimes)) + " 秒，閃爍 " + blinks + " 次",
                _hurtTimes.Count >= 2 && _hurtTimes.Count <= 4 && eight && Shortest(_hurtTimes) >= 0.49f && blinks > 2);
        }

        private IEnumerator Hurt()
        {
            yield return Sandbox();
            EnemyBase prefab = null;
            foreach (EnemyBase candidate in Get<EnemyBase[]>(FindAnyObjectByType<MonsterLab>(), "enemies"))
            {
                if (candidate.Data.maxHp >= 150 && candidate.GetComponentInChildren<ShieldBlocker>() == null)
                {
                    prefab = candidate;
                    break;
                }
            }

            EnemyBase enemy = Spawn(prefab, Vector2.right * 8f, false);
            yield return new WaitForSeconds(1.2f);
            var starts = new List<float>();
            bool hurting = false;
            float walked = 0f;
            Vector2 last = enemy.Position;
            float next = 0f;
            int hits = 0;
            for (float time = 0f; time < 3f; time += Time.deltaTime)
            {
                if (time >= next)
                {
                    next += 0.25f;
                    hits += CombatSystem.ApplyDamage(enemy, 10) > 0 ? 1 : 0;
                }

                bool now = enemy.StateName == "Hurt";
                if (now && !hurting)
                {
                    starts.Add(Time.time);
                }

                hurting = now;
                walked += now ? 0f : Vector2.Distance(enemy.Position, last);
                last = enemy.Position;
                yield return null;
            }

            Check("TC-HIT-02", enemy.Data.displayName + "（HP " + enemy.MaxHp + "）3 秒命中 " + hits + " 發，進入 Hurt " + starts.Count + " 次，最短間隔 " +
                               Seconds(Shortest(starts)) + " 秒；其餘時間仍移動 " + walked.ToString("F1") + " 單位",
                hits == 12 && starts.Count >= 1 && starts.Count <= 3 && (starts.Count < 2 || Shortest(starts) >= 0.99f) && walked > 0.5f);
        }

        private IEnumerator Shield()
        {
            yield return Sandbox();
            PlayerController player = Player;
            player.GetComponent<PlayerSkillController>().DebugUnlockAll = true;
            EnemyBase enemy = Spawn(Prefab("zombie_process"), Vector2.right * 5f, false);
            float limit = 8f;
            while (Vector2.Distance(enemy.Position, player.transform.position) > 1.8f && limit > 0f)
            {
                limit -= Time.deltaTime; // 快碰到時才開護盾
                yield return null;
            }

            Script.Skill = 1;
            yield return null;
            yield return null;
            Script.Skill = -1;
            var shield = player.GetComponent<ShieldAbsorber>();
            int full = shield.Remaining;
            int left = full;
            int hp = player.Hp;
            var times = new List<float>();
            bool eight = true;
            int blinks = 0;
            bool visible = true;
            float start = Time.time;
            while (Time.time - start < 1.5f)
            {
                if (shield.Remaining != left)
                {
                    eight &= left - shield.Remaining == 8;
                    left = shield.Remaining;
                    times.Add(Time.time);
                }

                if (player.BodyRenderer.enabled != visible)
                {
                    visible = player.BodyRenderer.enabled;
                    blinks++;
                }

                yield return null;
            }

            Check("TC-HIT-03", "護盾 " + full + " 在 1.5 秒內被扣 " + times.Count + " 次（每次 8：" + eight + "），最短間隔 " + Seconds(Shortest(times)) +
                               " 秒，剩 " + left + "；HP " + hp + " → " + player.Hp + "，閃爍 " + blinks + " 次",
                full == 30 && times.Count >= 1 && times.Count <= 3 && eight && (times.Count < 2 || Shortest(times) >= 0.49f) && player.Hp == hp && blinks > 1);
        }

        // ---------------- 核心掉落（TC-RES-01）----------------

        private IEnumerator Drops()
        {
            yield return Sandbox();
            var wrong = new List<string>();
            int common = 0;
            int special = 0;
            foreach (EnemyBase prefab in Get<EnemyBase[]>(FindAnyObjectByType<MonsterLab>(), "enemies"))
            {
                if (prefab.Data.id.Contains("worm"))
                {
                    continue; // 蠕蟲死亡會分裂，核心分開掉落
                }

                ResourceSystem.Instance.DiscardRun();
                Player.Teleport(Vector2.zero);
                Player.Heal(999);
                EnemyBase enemy = Spawn(prefab, Vector2.right * 3f, true);
                yield return new WaitForSeconds(0.9f);
                Vector2 place = enemy.Position;
                CombatSystem.ApplyDamage(enemy, 9999);
                Player.Teleport(place);
                yield return new WaitForSeconds(0.9f);
                int cores = ResourceSystem.Instance.RunCores;
                bool ordinary = prefab.Data.maxHp < 60;
                common += ordinary ? 1 : 0;
                special += ordinary ? 0 : 1;
                if (ordinary ? cores < 1 || cores > 2 : cores != 5)
                {
                    wrong.Add(prefab.Data.displayName + " " + cores);
                }
            }

            ResourceSystem.Instance.DiscardRun();
            yield return Go("Level1");
            Area(SectorType.Boss).Activate();
            yield return new WaitForSeconds(0.3f);
            CombatSystem.ApplyDamage(LevelManager.Instance.Boss, 99999);
            yield return WaitState(GameState.Victory);
            int boss = LevelManager.Instance.LastResult.CoresFromRun;
            Check("TC-RES-01", "走近自動拾取：普通怪 " + common + " 種各 1–2、特化與菁英 " + special + " 種各 5" +
                               (wrong.Count > 0 ? "，不符：" + string.Join("、", wrong.ToArray()) : string.Empty) + "；Boss " + boss,
                common > 0 && special > 0 && wrong.Count == 0 && boss == 20);
            Check("TC-RES-06", "沒有走近 Boss 掉落的核心，結算獲得 " + LevelManager.Instance.LastResult.CoresGained + "（Boss 20＋首次通關 " +
                               LevelManager.Instance.LastResult.FirstClearBonus + "）", LevelManager.Instance.LastResult.CoresGained == 30);
        }

        // ---------------- 載入（TC-LVL-02）----------------

        private IEnumerator Loading()
        {
            yield return Go(GameStateManager.LevelSelectScene);
            var progress = new List<string>();
            int frames = 0;
            float longest = 0f;
            SceneLoader.Load("Level1");
            do
            {
                yield return null;
                frames++;
                longest = Mathf.Max(longest, Time.unscaledDeltaTime);
                var label = Get<TMP_Text>(SceneLoader.Instance, "_label");
                if (label != null && label.isActiveAndEnabled && (progress.Count == 0 || progress[progress.Count - 1] != label.text))
                {
                    progress.Add(label.text);
                }
            }
            while (SceneLoader.Instance.IsLoading);

            Check("TC-LVL-02", "載入關卡 1 期間更新 " + frames + " 幀，進度文字變化 " + progress.Count + " 次（" + progress[0] + " → " + progress[progress.Count - 1] +
                               "），最長一幀 " + (longest * 1000f).ToString("F0") + " 毫秒",
                frames >= 10 && progress.Count >= 5 && longest < 1f);
        }

        // ---------------- 失敗重試（TC-LVL-04、TC-RES-02）----------------

        private IEnumerator Defeat()
        {
            TestSave.Reset();
            yield return Go("Level1");
            yield return ClearArea(Area(SectorType.Encounter));
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < 10 && ResourceSystem.Instance.RunCores == 0; i++)
            {
                var core = FindAnyObjectByType<CorePickup>();
                if (core != null)
                {
                    Player.Teleport(core.transform.position);
                }

                yield return new WaitForSeconds(0.3f);
            }

            int picked = ResourceSystem.Instance.RunCores;
            CombatSystem.ApplyDamage(Player, 9999);
            yield return WaitState(GameState.GameOver);
            yield return new WaitForSecondsRealtime(0.3f);
            var ui = FindAnyObjectByType<ResultUI>();
            string title = Get<TMP_Text>(ui, "titleText").text;
            string rank = Get<TMP_Text>(ui, "rankText").text;
            Get<Button>(ui, "retryButton").onClick.Invoke();
            yield return WaitScene("Level1");
            yield return null;
            RankSystem system = RankSystem.Instance;
            bool restarted = system.ElapsedSeconds < 1f && system.DamageTaken == 0 && Player.Hp == Player.MaxHp &&
                             Area(SectorType.Encounter).State == Sector.Phase.Waiting;
            Check("TC-LVL-04", "顯示「" + title + "」、評級「" + rank + "」；重試後時間 " + system.ElapsedSeconds.ToString("F1") + " 秒、受傷 " + system.DamageTaken + "、從頭開始：" + restarted,
                title == "任務失敗" && rank == "—" && restarted);
            Check("TC-RES-02", "失敗前撿到 " + picked + " 個核心；重試後本場 " + ResourceSystem.Instance.RunCores + "、持有 " + ResourceSystem.Instance.EnergyCores,
                picked > 0 && ResourceSystem.Instance.RunCores == 0 && ResourceSystem.Instance.EnergyCores == 0);
        }

        // ---------------- 解鎖與首次通關（TC-LVL-05、TC-RES-03）----------------

        private static string Unlocked()
        {
            var names = new List<string>();
            foreach (LevelCardView view in FindObjectsByType<LevelCardView>(FindObjectsSortMode.None))
            {
                if (view.Unlocked)
                {
                    names.Add(view.Level.levelId);
                }
            }

            names.Sort();
            return string.Join("、", names.ToArray());
        }

        private IEnumerator Clears()
        {
            TestSave.Reset();
            yield return Go(GameStateManager.LevelSelectScene);
            string fresh = Unlocked();
            yield return Go("Level1");
            yield return Win(false);
            int first = LevelManager.Instance.LastResult.FirstClearBonus;
            yield return Go(GameStateManager.LevelSelectScene);
            string after = Unlocked();
            Check("TC-LVL-05", "全新存檔解鎖 " + fresh + "；通關關卡 1 後解鎖 " + after, fresh == "level1" && after == "level1、level2");
            yield return Go("Level1");
            yield return Win(false);
            int second = LevelManager.Instance.LastResult.FirstClearBonus;
            Check("TC-RES-03", "首次通關獎勵：第一次 +" + first + "、第二次 +" + second, first == 10 && second == 0);
        }

        // ---------------- 技能樹（TC-SKL-01、02、TC-UI-02）----------------

        private static SkillNodeView Node(string id)
        {
            foreach (SkillNodeView view in FindObjectsByType<SkillNodeView>(FindObjectsSortMode.None))
            {
                if (view.Node != null && view.Node.id == id)
                {
                    return view;
                }
            }

            return null;
        }

        private static void Click(string id)
        {
            ExecuteEvents.Execute(Node(id).UnlockButton.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        private IEnumerator Skills()
        {
            TestSave.Reset();
            yield return Go(GameStateManager.LevelSelectScene);
            FindAnyObjectByType<LevelSelectUI>().OpenSkillTree();
            yield return new WaitForSecondsRealtime(0.3f);
            bool opened = GameStateManager.Instance.State == GameState.SkillTree;
            ResourceSystem resources = ResourceSystem.Instance;
            Click("skill_shield");
            yield return null;
            bool refused = !SkillSystem.Instance.IsUnlocked("skill_shield") && resources.EnergyCores == 0;
            resources.GrantCores(50);
            yield return null;
            Click("skill_shield");
            yield return null;
            int left = resources.EnergyCores;
            bool unlocked = SkillSystem.Instance.IsUnlocked("skill_shield");
            Check("TC-SKL-01", "0 核心時拒絕：" + refused + "；50 核心時解鎖電磁護盾：" + unlocked + "，剩 " + left, refused && unlocked && left == 20);
            Click("skill_armor");
            yield return null;
            int spent = left - resources.EnergyCores;
            Get<Button>(FindAnyObjectByType<SkillTreeUI>(), "closeButton").onClick.Invoke();
            yield return null;
            bool closed = GameStateManager.Instance.State == GameState.LevelSelect && !FindAnyObjectByType<SkillTreeUI>().IsOpen;
            Check("TC-UI-02", "關卡選擇開啟技能樹：" + opened + "；解鎖裝甲強化扣 " + spent + "；關閉後回到關卡選擇：" + closed, opened && spent == 20 && closed);
            Reload();
            Check("TC-SKL-02", "重讀存檔後電磁護盾與裝甲強化仍解鎖，核心 " + resources.EnergyCores,
                SkillSystem.Instance.IsUnlocked("skill_shield") && SkillSystem.Instance.IsUnlocked("skill_armor") && resources.EnergyCores == 0);
        }

        // ---------------- 暫停與評級（TC-PAU-01、02、TC-RNK-06、07）----------------

        private IEnumerator Pausing()
        {
            TestSave.Reset();
            yield return Go("Level1");
            PlayerController player = Player;
            player.GetComponent<PlayerSkillController>().DebugUnlockAll = true;
            yield return new WaitForSeconds(0.5f);
            Script.Skill = 1;
            yield return null;
            yield return null;
            Script.Skill = -1;
            var shield = player.GetComponent<ShieldAbsorber>();
            int full = shield.Remaining;
            for (int i = 0; i < 3; i++)
            {
                CombatSystem.ApplyDamage(player, 10);
                yield return new WaitForSeconds(0.55f);
            }

            Check("TC-RNK-07", "護盾 " + full + " 吸收 30 傷害後剩 " + shield.Remaining + "；HP " + player.Hp + "、評級累計受傷 " + RankSystem.Instance.DamageTaken,
                full == 30 && shield.Remaining == 0 && player.Hp == player.MaxHp && RankSystem.Instance.DamageTaken == 0);

            Area(SectorType.Encounter).Activate();
            var places = new Dictionary<Transform, Vector3>();
            for (float left = 12f; left > 0f; left -= Time.unscaledDeltaTime)
            {
                places.Clear();
                int bullets = 0;
                foreach (Projectile bullet in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                {
                    if (bullet.IsFlying)
                    {
                        bullets++;
                        places[bullet.transform] = bullet.transform.position;
                    }
                }

                if (bullets > 0)
                {
                    break;
                }

                player.Heal(999);
                yield return null;
            }

            int flying = places.Count;
            GameStateManager.Instance.Pause();
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                places[enemy.transform] = enemy.transform.position;
            }

            float elapsed = RankSystem.Instance.ElapsedSeconds;
            yield return new WaitForSecondsRealtime(5f);
            float moved = 0f;
            foreach (KeyValuePair<Transform, Vector3> place in places)
            {
                moved = Mathf.Max(moved, Vector3.Distance(place.Key.position, place.Value));
            }

            bool frozen = moved < 0.0001f && RankSystem.Instance.ElapsedSeconds <= elapsed;
            var menu = FindAnyObjectByType<PauseMenu>();
            var resume = Get<Button>(menu, "resumeButton");
            bool usable = resume.isActiveAndEnabled && resume.interactable;
            yield return new WaitForSecondsRealtime(55f); // 共暫停 60 秒
            float after = RankSystem.Instance.ElapsedSeconds;
            resume.onClick.Invoke();
            yield return null;
            Check("TC-PAU-01", "暫停 5 秒：" + (places.Count - flying) + " 隻怪物與 " + flying + " 發彈幕最大位移 " + moved.ToString("F4") + "、計時不變：" + frozen +
                               "；按「繼續」後恢復：" + (GameStateManager.Instance.State == GameState.Gameplay),
                flying > 0 && places.Count > flying && frozen && usable && GameStateManager.Instance.State == GameState.Gameplay);
            Check("TC-RNK-06", "暫停 60 秒前後的通關時間 " + elapsed.ToString("F2") + " → " + after.ToString("F2") + " 秒", Mathf.Approximately(elapsed, after));

            FieldInfo flag = typeof(GameStateManager).GetField("pauseOnFocusLost", Hidden);
            object original = flag.GetValue(GameStateManager.Instance);
            flag.SetValue(GameStateManager.Instance, true); // 自動測試時會關閉，這裡恢復成正式設定
            GameStateManager.Instance.SendMessage("OnApplicationFocus", false);
            bool paused = GameStateManager.Instance.State == GameState.Pause;
            flag.SetValue(GameStateManager.Instance, original);
            GameStateManager.Instance.Resume();
            Check("TC-PAU-02", "送出失去焦點的事件後自動暫停：" + paused, paused);

            // 從暫停選單重新開始，載入期間一直按 ESC：遊戲不能在載入畫面底下繼續跑
            Script.Pause = true;
            yield return null;
            Script.Pause = false;
            yield return null;
            bool stopped = GameStateManager.Instance.State == GameState.Pause;
            Get<Button>(FindAnyObjectByType<PauseMenu>(), "restartButton").onClick.Invoke();
            int presses = 0;
            int running = 0;
            while (SceneLoader.Instance.IsLoading)
            {
                Script.Pause = !Script.Pause;
                presses += Script.Pause ? 1 : 0;
                yield return null;
                running += player != null && Time.timeScale > 0f ? 1 : 0; // player 是舊場景的玩家，載入完成後就不存在
            }

            Script.Pause = false;
            yield return new WaitForSecondsRealtime(0.3f);
            bool playing = GameStateManager.Instance.State == GameState.Gameplay && Player != player;
            Check("載入中按 ESC", "按 ESC 暫停：" + stopped + "；重新開始的載入期間按 " + presses + " 次，舊場景繼續執行 " + running + " 幀；載入後正常開始：" + playing,
                stopped && presses > 5 && running == 0 && playing);
        }

        // ---------------- 製作群與授權（TC-UI-04、TC-LIC-01）----------------

        private IEnumerator Credits()
        {
            yield return Go(GameStateManager.MainMenuScene);
            var ui = FindAnyObjectByType<CreditsUI>();
            ui.Open();
            yield return null;
            string shown = Get<TMP_Text>(ui, "bodyText").text;
            int assets = 0;
            var incomplete = new List<string>();
            foreach (CreditsSection section in Get<CreditsData>(ui, "data").sections)
            {
                if (!section.heading.Contains("授權"))
                {
                    continue;
                }

                foreach (string line in section.lines)
                {
                    string[] parts = line.Split('｜'); // 名稱｜作者｜來源｜授權
                    assets++;
                    if (parts.Length != 4 || Array.Exists(parts, string.IsNullOrWhiteSpace) || !shown.Contains(line))
                    {
                        incomplete.Add(line);
                    }
                }
            }

            bool font = shown.Contains("Noto Sans TC") && shown.Contains("SIL Open Font License");
            Get<Button>(ui, "backButton").onClick.Invoke();
            yield return null;
            bool closed = !ui.IsOpen && GameStateManager.Instance.State == GameState.MainMenu;
            Check("TC-UI-04", "列出 " + assets + " 項素材（含中文字型：" + font + "），可返回主選單：" + closed, assets > 0 && font && closed);
            Check("TC-LIC-01", assets + " 項素材都有名稱、作者、來源與授權" + (incomplete.Count > 0 ? "，缺漏：" + string.Join("；", incomplete.ToArray()) : string.Empty),
                assets > 0 && incomplete.Count == 0);
        }

        // ---------------- 例外紀錄（TC-STB-02）----------------

        private static IEnumerator Throw(string message)
        {
            yield return null;
            throw new InvalidOperationException(message);
        }

        private IEnumerator Errors()
        {
            string message = "P1 回歸量測的測試例外 " + DateTime.Now.ToString("HHmmss");
            StartCoroutine(Throw(message));
            yield return new WaitForSecondsRealtime(0.5f);
            int frame = Time.frameCount;
            yield return new WaitForSecondsRealtime(0.5f);
            bool written = File.Exists(ErrorLogger.LogPath) && File.ReadAllText(ErrorLogger.LogPath).Contains(message);
            Check("TC-STB-02", "測試例外寫入 error.log：" + written + "；遊戲繼續更新 " + (Time.frameCount - frame) + " 幀", written && Time.frameCount - frame > 5);
        }
    }
}
#endif
