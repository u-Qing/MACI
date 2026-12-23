#if UNITY_EDITOR || CYBER_AUTOTEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// P3 功能量測（只在編輯器與測試版）：TC-EXP-01～17、TC-LVL-10，以及第五關 Boss 戰的閘門與通關演出。
    /// 傷害用 CombatSystem.ApplyDamage 施加，按鈕與滑桿操作畫面上的元件，使用測試存檔。
    /// 切換全螢幕（TC-EXP-11）只在測試版檢查。
    /// </summary>
    public class FeelProbe : ProbeBase
    {
        private readonly List<string> _guardians = new List<string>();
        private int _heartbeats;
        private int _clicks;
        private float _peak;
        private float _drift;
        private float _slowest;
        private float _slowSeconds;
        private float _longest;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/P3 功能量測（遊戲體驗、守關者抽選，Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<FeelProbe>();
        }

        protected override string Prefix
        {
            get { return "[P3]"; }
        }

        private void OnEnable()
        {
            AudioManager.SfxPlayed += HandleSfx;
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            AudioManager.SfxPlayed -= HandleSfx;
            Application.logMessageReceived -= HandleLog;
        }

        private void HandleSfx(Sfx sound)
        {
            _heartbeats += sound == Sfx.LowHp ? 1 : 0;
            _clicks += sound == Sfx.Click ? 1 : 0;
        }

        private void HandleLog(string message, string stack, LogType type)
        {
            const string mark = "[Level] 本場守關者：";
            if (message.StartsWith(mark))
            {
                _guardians.Add(message.Substring(mark.Length));
            }
        }

        protected override IEnumerator Steps()
        {
            yield return DamageFeedback();
            yield return Shake();
            yield return BossEnding();
            yield return Tutorial();
            yield return Cards();
            yield return StoryPages();
            yield return Records();
            yield return Repair();
            yield return Heartbeat();
            yield return PauseVolume();
            yield return SettingsScreen();
            OldSave();
            yield return SkillHint();
            yield return Defeat();
            yield return Guardians();
            yield return FinalBoss();
        }

        // ---------------- 共用 ----------------

        private static CanvasGroup Card(string card)
        {
            return LevelOverlayUI.Instance.transform.Find("LevelOverlay/" + card).GetComponent<CanvasGroup>();
        }

        private static string Words(string path)
        {
            return LevelOverlayUI.Instance.transform.Find("LevelOverlay/" + path).GetComponent<TMP_Text>().text;
        }

        private static float Music()
        {
            float volume = 0f;
            foreach (AudioSource source in AudioManager.Instance.GetComponents<AudioSource>())
            {
                volume += source.loop && source.isPlaying ? source.volume : 0f;
            }

            return volume;
        }

        // ---------------- 傷害數字與血條（TC-EXP-01）----------------

        private static TextMeshPro Number(string words, Vector3 near)
        {
            foreach (TextMeshPro label in FindAnyObjectByType<DamageNumbers>().GetComponentsInChildren<TextMeshPro>(false))
            {
                if ((label.GetParsedText() == words || label.text == words) && Vector2.Distance(label.transform.position, near) < 2.5f)
                {
                    return label;
                }
            }

            return null;
        }

        private static bool Same(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.05f;
        }

        private static Transform Bar()
        {
            foreach (Transform child in FindAnyObjectByType<EnemyHealthBars>().transform)
            {
                if (child.name == "EnemyBar" && child.gameObject.activeSelf)
                {
                    return child;
                }
            }

            return null;
        }

        private IEnumerator DamageFeedback()
        {
            yield return Go("Sandbox");
            EnemyBase[] prefabs = Get<EnemyBase[]>(FindAnyObjectByType<MonsterLab>(), "enemies");
            var notes = new List<string>();
            bool good = true;
            foreach (int floor in new[] { 0, 60, 120 })
            {
                EnemyBase prefab = null;
                foreach (EnemyBase candidate in prefabs)
                {
                    int max = candidate.Data.maxHp;
                    int kind = max >= 120 ? 120 : max >= 60 ? 60 : 0;
                    if (prefab == null && kind == floor && candidate.GetComponent<DecoyCaster>() == null)
                    {
                        prefab = candidate;
                    }
                }

                EnemyBase target = Instantiate(prefab, PlayerController.Instance.transform.position + Vector3.right * 4f, Quaternion.identity);
                foreach (EnemyBehaviour behaviour in target.GetComponents<EnemyBehaviour>())
                {
                    behaviour.enabled = false;
                }

                yield return new WaitForSeconds(1f);
                bool hiddenBefore = Bar() == null;
                CombatSystem.ApplyDamage(target, 10);
                yield return null;
                yield return null;
                TextMeshPro number = Number("10", target.transform.position);
                Transform bar = Bar();
                bool shown = number != null && Same(number.color, Color.white) && number.transform.position.y > target.transform.position.y;
                float width = bar != null ? bar.Find("Back").localScale.x - 0.06f : 0f;
                float ratio = bar != null ? bar.Find("Fill").localScale.x / Mathf.Max(0.01f, width) : 0f;
                bool filled = Mathf.Abs(ratio - (float)target.Hp / target.MaxHp) < 0.02f && Mathf.Abs(width - EnemyHealthBars.WidthFor(target.MaxHp)) < 0.01f;
                yield return new WaitForSeconds(2.6f);
                bool stays = Bar() != null;
                yield return new WaitForSeconds(0.7f);
                bool gone = Bar() == null;
                good &= hiddenBefore && shown && filled && stays && gone;
                notes.Add("HP " + target.MaxHp + "：數字 " + (shown ? "白色 10" : "沒有") + "、血條寬 " + width.ToString("F1") + "（3 秒後" + (gone ? "隱藏" : "還在") + "）");
                target.Kill();
                yield return new WaitForSeconds(0.5f);
            }

            yield return Go("Level1");
            Area(SectorType.Boss).Activate();
            yield return new WaitForSeconds(0.5f);
            BodyPart part = LevelManager.Instance.Boss.Parts[0];
            CombatSystem.ApplyDamage(part, 10);
            yield return null;
            yield return null;
            TextMeshPro small = Number("10", part.transform.position);
            CombatSystem.ApplyDamage(part, 26);
            yield return null;
            yield return null;
            TextMeshPro big = Number("26", part.transform.position);
            bool colors = small != null && big != null && Same(small.color, DamageNumbers.HitColor(10, true)) &&
                          Same(big.color, DamageNumbers.HitColor(26, true)) && !Same(small.color, big.color) && !Same(small.color, Color.white);
            Check("TC-EXP-01", string.Join("；", notes.ToArray()) + "；部位 10 青色、26 金色：" + colors + "；Boss 沒有小血條：" + (Bar() == null),
                good && colors && Bar() == null);
        }

        // ---------------- 震動與停頓（TC-EXP-02）----------------

        private IEnumerator Measure(IDamageable target, int amount)
        {
            Transform view = Camera.main.transform;
            Vector3 rest = view.position;
            _peak = 0f;
            _drift = 0f;
            _slowest = 1f;
            _slowSeconds = 0f;
            _longest = 0f;
            CombatSystem.ApplyDamage(target, amount);
            float left = 0.7f;
            while (left > 0f)
            {
                yield return new WaitForEndOfFrame(); // 畫面上看到的位置（含震動）
                _peak = Mathf.Max(_peak, Vector2.Distance(view.position, rest));
                _slowest = Mathf.Min(_slowest, Time.timeScale);
                yield return null; // Update 之後：瞄準與準星使用的位置
                _drift = Mathf.Max(_drift, Vector2.Distance(view.position, rest));
                _slowSeconds += Time.timeScale < 0.9f ? Time.unscaledDeltaTime : 0f;
                _longest = Mathf.Max(_longest, Time.unscaledDeltaTime);
                left -= Time.unscaledDeltaTime;
            }
        }

        private IEnumerator Shake()
        {
            var notes = new List<string>();
            bool good = true;
            foreach (bool enabled in new[] { true, false })
            {
                yield return Go(GameStateManager.MainMenuScene);
                var ui = FindAnyObjectByType<SettingsUI>();
                ui.Open();
                Get<Toggle>(ui, "shakeToggle").isOn = enabled;
                ui.Close();
                yield return Go("Level1");
                yield return new WaitForSeconds(1.5f);
                yield return Measure(PlayerController.Instance, 10);
                if (enabled && _slowest >= 0.2f && _longest > 0.045f) // 電腦忙碌時，一格就比停頓（0.05 秒）還長，量不到，再量一次
                {
                    yield return new WaitForSeconds(1f);
                    yield return Measure(PlayerController.Instance, 10);
                }

                float hurt = _peak;
                float hurtSlowest = _slowest;
                float drift = _drift;
                bool passed = enabled ? _peak > 0.02f && _slowest < 0.2f : _peak < 0.001f && _slowest >= 1f;
                Area(SectorType.Boss).Activate();
                yield return new WaitForSeconds(2f);
                yield return Measure(LevelManager.Instance.Boss.Parts[0], 9999);
                passed &= enabled ? _peak > 0.02f && _slowest < 0.2f : _peak < 0.001f && _slowest >= 1f;
                drift = Mathf.Max(drift, _drift);
                passed &= drift < 0.001f;
                good &= passed;
                notes.Add((enabled ? "開啟" : "關閉") + "：受傷位移 " + hurt.ToString("F3") + "、破壞部位 " + _peak.ToString("F3") +
                          "、停頓 " + _slowSeconds.ToString("F2") + " 秒（timeScale 受傷 " + hurtSlowest.ToString("F2") + "、破壞部位 " + _slowest.ToString("F2") +
                          "，最長一格 " + (_longest * 1000f).ToString("F0") + " 毫秒），瞄準用的攝影機位置偏差 " + drift.ToString("F4"));
            }

            SaveSystem.Instance.Data.settings.screenShake = true;
            Check("TC-EXP-02", string.Join("；", notes.ToArray()), good);
        }

        // ---------------- 擊敗演出（TC-EXP-03）----------------

        private IEnumerator BossEnding()
        {
            yield return Go("Level1");
            Area(SectorType.Boss).Activate();
            yield return new WaitForSeconds(0.5f);
            CombatSystem.ApplyDamage(LevelManager.Instance.Boss, 99999);
            float start = Time.unscaledTime;
            float timer = RankSystem.Instance.ElapsedSeconds;
            yield return WaitState(GameState.Victory);
            float normal = Time.unscaledTime - start;
            bool same = Mathf.Abs(LevelManager.Instance.LastResult.Seconds - timer) < 0.05f;

            yield return Go("Level1");
            Area(SectorType.Boss).Activate();
            yield return new WaitForSeconds(0.5f);
            CombatSystem.ApplyDamage(LevelManager.Instance.Boss, 99999);
            timer = RankSystem.Instance.ElapsedSeconds;
            yield return new WaitForSecondsRealtime(0.6f);
            GameStateManager.Instance.Pause();
            yield return new WaitForSecondsRealtime(2.5f);
            bool held = GameStateManager.Instance.State == GameState.Pause && Time.timeScale <= 0f;
            GameStateManager.Instance.Resume();
            start = Time.unscaledTime;
            yield return WaitState(GameState.Victory);
            float rest = Time.unscaledTime - start;
            same &= Mathf.Abs(LevelManager.Instance.LastResult.Seconds - timer) < 0.05f;
            Check("TC-EXP-03", "擊敗到結算 " + normal.ToString("F2") + " 秒；演出 0.6 秒時暫停 2.5 秒，仍停在暫停：" + held +
                               "，繼續後 " + rest.ToString("F2") + " 秒結算；結算時間等於擊敗當下：" + same,
                Mathf.Abs(normal - 1.8f) < 0.2f && held && Mathf.Abs(rest - 1.2f) < 0.25f && same);
        }

        // ---------------- 教學（TC-EXP-04）----------------

        private IEnumerator Tutorial()
        {
            TestSave.Reset();
            yield return Go("Level1");
            yield return new WaitForSeconds(1.5f);
            var steps = new List<string> { Words("Hint/Step") + " " + Words("Hint/Text") };
            yield return new WaitForSeconds(1.5f);
            bool waits = Words("Hint/Step") == "1 / 4";
            Script.Direction = Vector2.up; // 上下移動，不走進第一區
            yield return new WaitForSeconds(0.5f);
            Script.Direction = Vector2.down;
            yield return new WaitForSeconds(0.5f);
            Script.Direction = Vector2.zero;
            steps.Add(Words("Hint/Step") + " " + Words("Hint/Text"));
            Script.Fire = true;
            yield return new WaitForSeconds(0.8f);
            Script.Fire = false;
            steps.Add(Words("Hint/Step") + " " + Words("Hint/Text"));
            Script.Direction = Vector2.left;
            Script.Dodge = true;
            yield return null;
            yield return null;
            Script.Dodge = false;
            Script.Direction = Vector2.zero;
            yield return new WaitForSeconds(0.4f);
            steps.Add(Words("Hint/Step") + " " + Words("Hint/Text"));
            bool ordered = steps[0].StartsWith("1 / 4") && steps[1].StartsWith("2 / 4") && steps[2].StartsWith("3 / 4") && steps[3].StartsWith("4 / 4");
            yield return ClearArea(Area(SectorType.Encounter));
            yield return new WaitForSeconds(0.6f);
            bool hidden = Card("Hint").alpha <= 0f || !Words("Hint/Step").StartsWith("4 / 4");
            Area(SectorType.Boss).Activate();
            yield return new WaitForSeconds(0.4f);
            string part = Words("Hint/Text");
            bool seen = SaveSystem.Instance.Data.HasSeen(TutorialDirector.SeenKey);

            yield return Go("Level1");
            yield return new WaitForSeconds(2f);
            bool again = Card("Hint").alpha > 0f;
            Check("TC-EXP-04", string.Join("；", steps.ToArray()) + "；沒做到就停在第 1 步：" + waits + "；進入區域後收起：" + hidden +
                               "；Boss 區提示「" + part + "」；重玩時出現：" + again,
                ordered && waits && hidden && part.Contains("部位") && seen && !again);
        }

        // ---------------- 字卡（TC-EXP-05）----------------

        private IEnumerator Cards()
        {
            yield return Go("Level1");
            LevelData level = LevelManager.Instance.Level;
            bool title = Card("TitleCard").alpha > 0.9f && Words("TitleCard/Name") == level.displayName;
            string opening = Words("TitleCard/Number") + "「" + Words("TitleCard/Name") + "」";
            Vector3 from = PlayerController.Instance.transform.position;
            Script.Direction = Vector2.right;
            yield return new WaitForSeconds(0.3f);
            Script.Direction = Vector2.zero;
            bool free = Vector2.Distance(PlayerController.Instance.transform.position, from) > 0.8f;
            yield return new WaitForSeconds(3f);
            title &= Card("TitleCard").alpha <= 0f;

            Sector area = Area(SectorType.Lockdown);
            area.Activate();
            yield return new WaitForSeconds(0.4f);
            bool toast = Card("Toast").alpha > 0.9f && Words("Toast/Title") == area.DisplayName;
            string lockdown = Words("Toast/Title") + "／" + Words("Toast/Text");
            area.ForceClear();
            Area(SectorType.Boss).Activate();
            yield return new WaitForSeconds(0.5f);
            string boss = LevelManager.Instance.Boss.Data.displayName;
            bool warning = Card("Warning").alpha > 0.9f && Words("Warning/Name") == boss;
            Check("TC-EXP-05", "開場 " + opening + "，字卡期間可以移動：" + free + "；區域提示「" + lockdown + "」；Boss 警告「" + Words("Warning/Name") + "」",
                title && free && toast && warning);
        }

        // ---------------- 開場與結局（TC-EXP-06）----------------

        private IEnumerator StoryPages()
        {
            TestSave.Reset();
            yield return Go(GameStateManager.MainMenuScene);
            FindAnyObjectByType<MainMenuUI>().StartGame();
            yield return null;
            var story = FindAnyObjectByType<StoryUI>();
            bool opened = story.IsPlaying && Get<TMP_Text>(story, "pageText").text == "1 / 4";
            int pages = 0;
            while (story != null && story.IsPlaying && pages < 10)
            {
                pages++;
                Get<Button>(story, "nextButton").onClick.Invoke();
                yield return null;
            }

            yield return WaitScene(GameStateManager.LevelSelectScene);
            yield return Go(GameStateManager.MainMenuScene);
            FindAnyObjectByType<MainMenuUI>().StartGame();
            yield return null;
            story = FindAnyObjectByType<StoryUI>();
            bool direct = story == null || !story.IsPlaying;
            yield return WaitScene(GameStateManager.LevelSelectScene);

            yield return Go("Level5");
            yield return Win(false);
            string label = Get<Button>(FindAnyObjectByType<ResultUI>(), "nextButton").GetComponentInChildren<TMP_Text>(true).text;
            FindAnyObjectByType<ResultUI>().GoNext();
            yield return WaitScene(GameStateManager.MainMenuScene);
            yield return new WaitForSecondsRealtime(0.3f);
            story = FindAnyObjectByType<StoryUI>();
            bool ending = story.IsPlaying && Get<TMP_Text>(story, "pageText").text == "1 / 3";
            int last = 0;
            while (story.IsPlaying && last < 10)
            {
                last++;
                Get<Button>(story, "nextButton").onClick.Invoke();
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.2f);
            var credits = FindAnyObjectByType<CreditsUI>();
            bool showsCredits = credits.IsOpen;
            credits.Close();
            var database = FindAnyObjectByType<DatabaseUI>();
            database.Open();
            database.ShowPage(2);
            yield return null;
            Get<Button>(database, "endingButton").onClick.Invoke();
            yield return null;
            bool replay = story.IsPlaying;
            Get<Button>(story, "skipButton").onClick.Invoke();
            yield return null;
            bool skipped = !story.IsPlaying;
            database.Close();
            Check("TC-EXP-06", "第一次播開場 " + pages + " 頁：" + opened + "；第二次直接到關卡選擇：" + direct + "；第五關按鈕「" + label + "」播結局 " + last +
                               " 頁：" + ending + "，接著開啟製作群：" + showsCredits + "；重看可略過：" + (replay && skipped),
                opened && pages == 4 && direct && label == "觀看結局" && ending && last == 3 && showsCredits && replay && skipped);
        }

        // ---------------- 圖鑑、成就、下一關（TC-EXP-07、08、10、TC-RES-05）----------------

        private static CanvasGroup Toast()
        {
            return GameObject.Find("AchievementToast").GetComponent<CanvasGroup>();
        }

        /// <summary>還有成就提示正在顯示或排隊。</summary>
        private static bool ToastBusy()
        {
            var tracker = Toast().GetComponentInParent<ProgressTracker>();
            return Toast().alpha > 0f || Get<Queue<Achievement>>(tracker, "_queue").Count > 0 ||
                   (float)typeof(ProgressTracker).GetField("_left", Hidden).GetValue(tracker) > 0f;
        }

        private static string ToastName()
        {
            return Toast().transform.Find("Panel/Name").GetComponent<TMP_Text>().text;
        }

        private IEnumerator Records()
        {
            TestSave.Reset();
            yield return Go("Level1");
            while (ToastBusy())
            {
                yield return null;
            }

            Sector area = Area(SectorType.Encounter);
            area.Activate();
            float limit = 5f;
            while (area.Enemies.Count == 0 && limit > 0f)
            {
                limit -= Time.unscaledDeltaTime;
                yield return null;
            }

            yield return new WaitForSeconds(1f);
            CombatSystem.ApplyDamage(area.Enemies[0], 999);
            yield return new WaitForSecondsRealtime(0.5f);
            bool first = Toast().alpha > 0.9f && ToastName() == "第一個錯誤";
            yield return ClearArea(area);
            yield return Win(true);
            LevelResult result = LevelManager.Instance.LastResult;
            int chips = result.ChipsFromParts;
            bool breaker = Achievements.IsUnlocked(SaveSystem.Instance.Data, Achievements.Breaker);
            var button = Get<Button>(FindAnyObjectByType<ResultUI>(), "nextButton");
            bool offered = button.gameObject.activeInHierarchy && button.GetComponentInChildren<TMP_Text>(true).text == "下一關";
            button.onClick.Invoke();
            yield return WaitScene("Level2");
            yield return new WaitForSecondsRealtime(0.5f);

            CombatSystem.ApplyDamage(PlayerController.Instance, 99999);
            yield return WaitState(GameState.GameOver);
            yield return new WaitForSecondsRealtime(0.3f);
            var ui = FindAnyObjectByType<ResultUI>();
            bool noNext = !Get<Button>(ui, "nextButton").gameObject.activeInHierarchy;
            string tip = Get<TMP_Text>(ui, "tipText").text;
            Check("TC-EXP-10", "通關第 1 關後「下一關」直接進入第 2 關：" + offered + "；失敗時沒有下一關：" + noNext + "，提示「" + tip + "」",
                offered && noNext && tip.StartsWith("提示"));

            int total = Bestiary.TotalKills(SaveSystem.Instance.Data);
            int unlocked = Achievements.UnlockedCount(SaveSystem.Instance.Data);
            Reload(); // 等同重開遊戲後讀檔
            bool kept = Bestiary.TotalKills(SaveSystem.Instance.Data) == total && total > 0;
            yield return Go(GameStateManager.MainMenuScene);
            var database = FindAnyObjectByType<DatabaseUI>();
            database.Open();
            yield return null;
            Image[] portraits = Get<Image[]>(database, "portraits");
            Button[] cells = Get<Button[]>(database, "cells");
            int known = 0;
            bool matches = true;
            string sample = string.Empty;
            for (int i = 0; i < Bestiary.Entries.Length; i++)
            {
                BestiaryEntry entry = Bestiary.Entries[i];
                int kills = Bestiary.Kills(SaveSystem.Instance.Data, entry.Id);
                cells[i].onClick.Invoke();
                string shown = Get<TMP_Text>(database, "detailName").text;
                string stats = Get<TMP_Text>(database, "detailStats").text;
                bool lit = Same(portraits[i].color, Color.white);
                known += kills > 0 ? 1 : 0;
                matches &= kills > 0 ? lit && shown == entry.Name && stats.Contains("擊敗 " + kills + " 次") : !lit && shown == "？？？";
                if (kills > 0 && sample.Length == 0)
                {
                    sample = shown + "（" + stats + "）";
                }
            }

            Check("TC-EXP-07", "收錄 " + known + " 種，例如 " + sample + "；其餘為剪影：" + matches + "；重讀存檔後保留：" + kept, matches && known >= 3 && kept);
            database.ShowPage(1);
            yield return null;
            string count = Get<TMP_Text>(database, "countText").text;
            database.Close();

            yield return Go("Level1");
            while (ToastBusy())
            {
                yield return null;
            }

            yield return ClearArea(Area(SectorType.Encounter));
            yield return new WaitForSecondsRealtime(0.5f);
            bool quiet = !ToastBusy();
            Check("TC-EXP-08", "擊敗第一隻時提示「第一個錯誤」：" + first + "；全部部位破壞並通關解鎖「拆解專家」：" + breaker + "；資料庫顯示「" + count +
                               "」；重讀存檔後再擊敗不重複提示：" + quiet,
                first && breaker && count == "已解鎖 " + unlocked + " / " + Achievements.All.Length && quiet);

            yield return Win(true);
            result = LevelManager.Instance.LastResult;
            Check("TC-RES-05", "同一關通關兩次、各破壞 2 個部位：部位晶片 +" + chips + "、+" + result.ChipsFromParts, chips == 2 && result.ChipsFromParts == 2);
        }

        // ---------------- 修復包（TC-EXP-09）----------------

        private IEnumerator Repair()
        {
            yield return Go("Level1");
            PlayerController player = PlayerController.Instance;
            yield return ClearArea(Area(SectorType.Lockdown));
            yield return new WaitForSeconds(0.6f);
            var pack = FindAnyObjectByType<RepairPickup>();
            bool dropped = pack != null;
            int full = player.Hp;
            player.Teleport(pack.transform.position);
            yield return new WaitForSeconds(1f);
            bool untouched = player.Hp == full && pack != null && full == player.MaxHp;
            CombatSystem.ApplyDamage(player, 40);
            int low = player.Hp;
            yield return new WaitForSeconds(1f);
            int healed = player.Hp;
            Check("TC-EXP-09", "清光封鎖戰出現修復包：" + dropped + "；全滿時不消耗：" + untouched + "；HP " + low + " → " + healed,
                dropped && untouched && healed - low == RepairPickup.HealAmount && pack == null);
        }

        // ---------------- 低血量心跳（TC-EXP-13）----------------

        private IEnumerator Heartbeat()
        {
            yield return Go("Level1");
            PlayerController player = PlayerController.Instance;
            yield return new WaitForSeconds(0.5f);
            _heartbeats = 0;
            CombatSystem.ApplyDamage(player, 75);
            yield return new WaitForSecondsRealtime(3.4f);
            int three = _heartbeats;

            _heartbeats = 0;
            CombatSystem.ApplyDamage(player, 5);
            yield return new WaitForSecondsRealtime(0.4f);
            int before = _heartbeats;
            GameStateManager.Instance.Pause();
            yield return new WaitForSecondsRealtime(2f);
            int paused = _heartbeats;
            GameStateManager.Instance.Resume();
            yield return new WaitForSecondsRealtime(0.8f);
            int resumed = _heartbeats;
            player.Heal(50);
            yield return new WaitForSecondsRealtime(2f);
            Check("TC-EXP-13", "HP 25 時播 " + three + " 下；再受傷後 " + before + " 下，暫停 2 秒後 " + paused + " 下，繼續後 " + resumed + " 下，回復到 " + player.Hp + " 後 " + _heartbeats + " 下",
                three == 3 && before == 1 && paused == before && resumed == before + 1 && _heartbeats == resumed);
        }

        // ---------------- 暫停選單音量（TC-EXP-14）----------------

        private IEnumerator PauseVolume()
        {
            yield return Go("Level1");
            GameStateManager.Instance.Pause();
            yield return new WaitForSecondsRealtime(1.2f);
            var panel = FindAnyObjectByType<VolumePanel>();
            float before = Music();
            SettingsData settings = SaveSystem.Instance.Data.settings;
            float product = settings.masterVolume * settings.musicVolume;
            Get<Slider>(panel, "masterSlider").value = 0.5f;
            Get<Slider>(panel, "musicSlider").value = 0.4f;
            Get<Slider>(panel, "sfxSlider").value = 0.3f;
            yield return new WaitForSecondsRealtime(0.3f);
            float after = Music();
            bool applied = Mathf.Abs(after / before - AudioManager.Gain(0.2f) / AudioManager.Gain(product)) < 0.03f;
            GameStateManager.Instance.Resume();
            yield return new WaitForSecondsRealtime(0.3f);
            Reload(); // 等同重開遊戲後讀檔
            yield return Go(GameStateManager.MainMenuScene);
            var ui = FindAnyObjectByType<SettingsUI>();
            ui.Open();
            yield return null;
            string shown = Get<TMP_Text>(ui, "volumeText").text + "／" + Get<TMP_Text>(ui, "musicText").text + "／" + Get<TMP_Text>(ui, "sfxText").text;
            ui.Close();
            Check("TC-EXP-14", "音樂音量 " + before.ToString("F3") + " → " + after.ToString("F3") + "，立刻改變：" + applied + "；重讀存檔後設定畫面顯示 " + shown,
                applied && shown == "50%／40%／30%");
        }

        // ---------------- 音樂、音效、全螢幕、清除進度（TC-EXP-11、15）----------------

        private IEnumerator SettingsScreen()
        {
            var ui = FindAnyObjectByType<SettingsUI>();
            ui.Open();
            Get<Slider>(ui, "volumeSlider").value = 0.8f;
            var music = Get<Slider>(ui, "musicSlider");
            var sfx = Get<Slider>(ui, "sfxSlider");
            music.value = 0f;
            sfx.value = 1f;
            yield return new WaitForSecondsRealtime(1f);
            _clicks = 0;
            AudioManager.PlaySfx(Sfx.Click);
            bool onlySfx = Music() <= 0f && _clicks == 1;
            music.value = 1f;
            sfx.value = 0f;
            yield return new WaitForSecondsRealtime(1f);
            _clicks = 0;
            AudioManager.PlaySfx(Sfx.Click);
            bool onlyMusic = Music() > 0f && _clicks == 0;
            sfx.value = 1f;
            string window = "（編輯器不能切換全螢幕）";
            bool switched = true;
            if (!Application.isEditor)
            {
                var toggle = Get<Toggle>(ui, "fullscreenToggle");
                bool initial = Screen.fullScreen;
                toggle.isOn = !initial;
                yield return new WaitForSecondsRealtime(1.5f);
                switched = Screen.fullScreen == !initial;
                toggle.isOn = initial;
                yield return new WaitForSecondsRealtime(1.5f);
                switched &= Screen.fullScreen == initial;
                window = "全螢幕切換正確：" + switched;
            }

            Check("TC-EXP-11", "音樂 0 時只剩音效：" + onlySfx + "；音效 0 時只剩音樂：" + onlyMusic + "；" + window, onlySfx && onlyMusic && switched);

            SaveData data = SaveSystem.Instance.Data;
            data.RecordClear("level1", Rank.A, 100);
            ResourceSystem.Instance.GrantCores(30);
            Get<Slider>(ui, "volumeSlider").value = 0.35f;
            yield return new WaitForSecondsRealtime(0.6f);
            int cores = data.playerData.energyCores;
            var reset = FindAnyObjectByType<ResetProgressUI>();
            var label = Get<TMP_Text>(reset, "label");
            reset.GetComponent<Button>().onClick.Invoke();
            string confirm = label.text;
            yield return new WaitForSecondsRealtime(5f);
            bool cancelled = label.text == ResetProgressUI.IdleText && SaveSystem.Instance.Data.playerData.energyCores == cores;
            reset.GetComponent<Button>().onClick.Invoke();
            yield return null;
            reset.GetComponent<Button>().onClick.Invoke();
            yield return WaitScene(GameStateManager.MainMenuScene);
            yield return new WaitForSecondsRealtime(0.3f);
            data = SaveSystem.Instance.Data;
            bool cleared = data.progress.levelsCleared == 0 && data.playerData.energyCores == 0 && data.playerData.unlockedSkills.Count == 0 && !data.HasCleared("level1");
            bool volume = Mathf.Abs(data.settings.masterVolume - 0.35f) < 0.001f;
            Check("TC-EXP-15", "按一次顯示「" + confirm + "」，5 秒後取消、核心仍為 " + cores + "：" + cancelled + "；連按兩次後進度歸零：" + cleared + "，音量仍為 35%：" + volume,
                confirm == ResetProgressUI.ConfirmText && cancelled && cleared && volume);
        }

        // ---------------- 舊存檔（TC-EXP-12）----------------

        private void OldSave()
        {
            const string text = "{\"saveVersion\":\"1.0.0\",\"progress\":{\"levelsCleared\":2}," +
                                "\"playerData\":{\"energyCores\":35,\"cyberChips\":3,\"unlockedSkills\":{\"skill_shockwave\":2}," +
                                "\"bestRank\":{\"level1\":\"S\",\"level2\":\"B\"},\"bestTimeSec\":{\"level1\":100,\"level2\":200}}," +
                                "\"settings\":{\"masterVolume\":0.6,\"bloomEnabled\":false}}";
            File.WriteAllText(SaveSystem.Instance.SavePath, text);
            Reload();
            SaveData data = SaveSystem.Instance.Data;
            bool kept = SaveSystem.Instance.LastReadResult == SaveReadResult.Loaded && data.HasCleared("level2") && data.playerData.energyCores == 35 &&
                        data.playerData.cyberChips == 3 && SkillSystem.Instance.GetLevel("skill_shockwave") == 2 && !data.settings.bloomEnabled;
            bool defaults = data.settings.musicVolume >= 1f && data.settings.sfxVolume >= 1f && data.settings.screenShake && Bestiary.TotalKills(data) == 0;
            Check("TC-EXP-12", "沒有 P3 欄位的存檔：進度、技能、資源保留 " + kept + "；新欄位使用預設值 " + defaults, kept && defaults);
        }

        // ---------------- 可強化提示（TC-EXP-16）----------------

        private IEnumerator SkillHint()
        {
            TestSave.Reset();
            yield return Go("Level1");
            yield return Win(false);
            string tip = Get<TMP_Text>(FindAnyObjectByType<ResultUI>(), "tipText").text;
            yield return Go(GameStateManager.LevelSelectScene);
            var label = Get<TMP_Text>(FindAnyObjectByType<SkillButtonHint>(), "label");
            string available = label.text;
            int count = SkillHints.CountAvailable(SkillSystem.Instance);
            FindAnyObjectByType<LevelSelectUI>().OpenSkillTree();
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0; i < 20 && SkillHints.CountAvailable(SkillSystem.Instance) > 0; i++)
            {
                foreach (SkillNodeView view in FindObjectsByType<SkillNodeView>(FindObjectsSortMode.None))
                {
                    if (view.UnlockButton.interactable)
                    {
                        view.UnlockButton.onClick.Invoke();
                        break;
                    }
                }

                yield return null;
            }

            FindAnyObjectByType<SkillTreeUI>().Close();
            yield return null;
            Check("TC-EXP-16", "結算提示「" + tip + "」；按鈕「" + available + "」；資源用完後「" + label.text + "」",
                count > 0 && tip.Contains(count + " 個技能") && available == SkillHints.ButtonLabel(count) && label.text == "技能樹");
        }

        // ---------------- 失敗畫面（TC-EXP-17）----------------

        private IEnumerator Defeat()
        {
            yield return Go("Level1");
            yield return new WaitForSeconds(0.5f);
            CombatSystem.ApplyDamage(PlayerController.Instance, 99999);
            float start = Time.unscaledTime;
            yield return WaitState(GameState.GameOver);
            float seconds = Time.unscaledTime - start;
            yield return new WaitForSecondsRealtime(0.2f);
            var ui = FindAnyObjectByType<ResultUI>();
            string ratio = Get<TMP_Text[]>(ui, "rowValues")[1].text;
            Check("TC-EXP-17", "HP 歸零後 " + seconds.ToString("F2") + " 秒出現失敗畫面，傷害比 " + ratio, Mathf.Abs(seconds - 0.9f) < 0.2f && ratio == "100%");

            // 還在連按 Space 閃避時不能直接按到「重試」
            GameObject retry = Get<Button>(ui, "retryButton").gameObject;
            bool early = EventSystem.current.currentSelectedGameObject == retry;
            yield return new WaitForSecondsRealtime(0.7f);
            bool late = EventSystem.current.currentSelectedGameObject == retry;
            Check("結算按鈕", "失敗畫面出現 0.2 秒時已選取「重試」：" + early + "；0.9 秒後：" + late, !early && late);
        }

        // ---------------- 守關者抽選（TC-LVL-10）----------------

        private IEnumerator Guardians()
        {
            _guardians.Clear();
            for (int i = 0; i < 4; i++)
            {
                yield return Go("Level5");
            }

            var pool = new HashSet<string>();
            foreach (BossController prefab in LevelManager.Instance.Level.guardianPool)
            {
                pool.Add(prefab.Data.displayName);
            }

            bool good = _guardians.Count == 4 && pool.Count == 4;
            for (int i = 0; i < _guardians.Count; i++)
            {
                var drawn = new HashSet<string>(_guardians[i].Split(new[] { " → " }, StringSplitOptions.None));
                good &= drawn.Count == 3 && drawn.IsSubsetOf(pool);
                if (i > 0)
                {
                    var missing = new HashSet<string>(pool);
                    missing.ExceptWith(_guardians[i - 1].Split(new[] { " → " }, StringSplitOptions.None));
                    good &= missing.IsSubsetOf(drawn) && _guardians[i] != _guardians[i - 1];
                }
            }

            Check("TC-LVL-10", string.Join("；", _guardians.ToArray()), good);
        }

        // ---------------- 第五關 Boss 戰 ----------------

        /// <summary>打倒召喚物與複製出來的小蠕蟲，Boss 區不能提早清除；打倒 Boss 後召喚物一起消失，演出期間不再受傷。</summary>
        private IEnumerator FinalBoss()
        {
            yield return Go("Level5");
            Sector area = Area(SectorType.Boss);
            BossController boss = LevelManager.Instance.Boss;
            area.Activate();
            yield return new WaitForSeconds(0.5f);
            CombatSystem.ApplyDamage(boss, boss.MaxHp / 4 + 10); // 75% 以下，召喚第一批
            int copies = 0;
            float limit = 15f;
            while (copies < 2 && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
                copies += KillAll("replicating_worm_small");
            }

            KillAll(null);
            yield return new WaitForSeconds(1f);
            bool locked = area.State == Sector.Phase.Running && boss.IsAlive;
            foreach (Gate gate in Get<Gate[]>(area, "lockGates"))
            {
                locked &= !gate.IsOpen;
            }

            CombatSystem.ApplyDamage(boss, boss.MaxHp / 4); // 50% 以下，召喚第二批
            yield return new WaitForSeconds(0.5f);
            int summoned = CountAlive();
            CombatSystem.ApplyDamage(boss, 99999);
            yield return null;
            int left = CountAlive();
            PlayerController player = PlayerController.Instance;
            int hp = player.Hp;
            int dealt = CombatSystem.ApplyDamage(player, 999);
            yield return WaitState(GameState.Victory);
            Check("第五關 Boss 戰", "打倒複製的小蠕蟲 " + copies + " 隻與其餘召喚物後，閘門仍關閉：" + locked + "；擊敗 Boss 時場上 " + summoned +
                                  " 隻 → " + left + " 隻，演出期間受傷 " + dealt + "、HP " + hp + " → " + player.Hp,
                copies >= 2 && locked && summoned > 0 && left == 0 && dealt == 0 && player.Hp == hp && player.IsAlive);
        }

        /// <summary>打倒指定 id 的怪物（null = 全部），回傳數量。</summary>
        private static int KillAll(string id)
        {
            int count = 0;
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (enemy.IsAlive && (id == null || enemy.Data.id == id))
                {
                    CombatSystem.ApplyDamage(enemy, 9999);
                    count++;
                }
            }

            return count;
        }

        private static int CountAlive()
        {
            int count = 0;
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                count += enemy.IsAlive ? 1 : 0;
            }

            return count;
        }
    }
}
#endif
