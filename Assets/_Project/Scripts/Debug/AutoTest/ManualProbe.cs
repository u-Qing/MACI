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
    /// 代替手動測試的量測（只在編輯器與測試版）：原本列為手動、但可以用數值判斷的項目。
    /// Boss 技能（TC-SKL2）、詞綴（TC-AFX）、黃金票證偽造者（TC-TKT）、世界地圖（MAP）、成就晶片與新開放通知（TC-RUN-12、24）、
    /// 衝刺與瞬移不穿牆（KIT-M）、無盡模式的 FPS（PLAY-04）、停電區的黑幕（PLAY-05）。
    /// 手感、好不好聽、難度仍然要由人判斷。自動測試計畫用 probe:Man，約 12 分鐘，只跑幾段用 probe:Man-Chips-Affix；分段在 ManualProbeBoss.cs。
    /// </summary>
    public sealed partial class ManualProbe : ProbeBase
    {
        private const int Walls = 1 << GameLayers.Environment;

        private bool _allowed;
        private bool _kits;
        private int _errors;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/代替手動測試的量測（Play 中執行）")]
#endif
        public static void Run()
        {
            Only = null;
            Launch<ManualProbe>();
        }

        /// <summary>只跑名稱列在這裡的段落（計畫 probe:Man-Chips-Affix）；null 為全部。</summary>
        public static string[] Only { get; set; }

        public static void RunOnly(string[] parts)
        {
            Only = parts;
            Launch<ManualProbe>();
        }

        private static bool Wants(string part)
        {
            return Only == null || System.Array.IndexOf(Only, part) >= 0;
        }

        protected override string Prefix
        {
            get { return "[Man]"; }
        }

        private void OnEnable()
        {
            _allowed = Extras.AllowInTests;
            _kits = HeroKits.AllowInTests;
            Application.logMessageReceived += Watch;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Extras.AllowInTests = _allowed;
            Extras.Perks = true;
            HeroKits.AllowInTests = _kits;
            HeroRoster.TestHero = null;
            AffixDirector.Seed = null;
            Application.logMessageReceived -= Watch;
        }

        private void Watch(string message, string stack, LogType type)
        {
            _errors += type == LogType.Exception ? 1 : 0;
        }

        protected override IEnumerator Steps()
        {
            Extras.AllowInTests = true;
            Extras.Perks = false; // 清區後不要跳出三選一
            var parts = new Dictionary<string, System.Func<IEnumerator>>
            {
                { "Chips", AchievementChips }, { "Unlock", UnlockNotice }, { "Map", MapScreens }, { "Affix", Affixes }, { "Forger", Forger },
                { "Walls", Walling }, { "Boss", BossSkills }, { "Blackout", BlackoutCover }, { "Arena", Arenas }
            };
            foreach (KeyValuePair<string, System.Func<IEnumerator>> part in parts)
            {
                if (Wants(part.Key))
                {
                    yield return part.Value();
                }
            }

            Check("例外", _errors + " 次", _errors == 0);
        }

        // ---------------- 共用 ----------------

        private static SaveData Data
        {
            get { return SaveSystem.Instance.Data; }
        }

        private static bool Near(float value, float expected, float tolerance)
        {
            return Mathf.Abs(value - expected) <= tolerance;
        }

        private static void Press(Component button)
        {
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        private static void Submit(GameObject target)
        {
            ExecuteEvents.Execute(target, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }

        private static void Move(MoveDirection direction)
        {
            var data = new AxisEventData(EventSystem.current) { moveDir = direction };
            ExecuteEvents.Execute(EventSystem.current.currentSelectedGameObject, data, ExecuteEvents.moveHandler);
        }

        private static string Selected
        {
            get
            {
                GameObject target = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                return target != null ? target.name : "沒有";
            }
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static void KillMobs(Sector sector)
        {
            foreach (EnemyBase enemy in new List<EnemyBase>(sector.Enemies))
            {
                if (enemy != null && enemy.IsAlive)
                {
                    enemy.Kill();
                }
            }
        }

        private static bool Free(Vector2 point, float radius)
        {
            return Physics2D.OverlapCircle(point, radius, GameLayers.Unwalkable) == null;
        }

        private struct WallSpot
        {
            public Vector2 From;
            public Vector2 Direction;
            public float Distance;
        }

        /// <summary>area 裡離牆或掩體 min 到 max 的站位，彼此相隔 3 單位以上。</summary>
        /// <param name="behind">反方向要空出多少（放 Boss 用）；0 為不檢查。</param>
        private static List<WallSpot> FindWalls(Rect area, float min, float max, float behind, int count)
        {
            var spots = new List<WallSpot>();
            for (float x = area.xMin + 1f; x < area.xMax - 1f && spots.Count < count; x += 1f)
            {
                for (float y = area.yMin + 1f; y < area.yMax - 1f && spots.Count < count; y += 1f)
                {
                    var from = new Vector2(x, y);
                    if (!Free(from, 0.5f) || spots.Exists(spot => Vector2.Distance(spot.From, from) < 3f))
                    {
                        continue;
                    }

                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 direction = VectorUtil.Rotate(Vector2.right, 45f * ((i + spots.Count * 3) % 8)); // 每個站位換方向
                        RaycastHit2D hit = Physics2D.CircleCast(from, 0.42f, direction, max, Walls);
                        if (hit.collider == null || hit.distance < min)
                        {
                            continue;
                        }

                        Vector2 back = from - direction * behind;
                        if (behind > 0f && (!area.Contains(back) || !Free(back, 1.5f) || !EnemyAim.HasLineOfSight(back, from)))
                        {
                            continue;
                        }

                        spots.Add(new WallSpot { From = from, Direction = direction, Distance = hit.distance });
                        break;
                    }
                }
            }

            return spots;
        }

        private static Rect AreaOf(Sector sector)
        {
            Bounds bounds = sector.GetComponent<Collider2D>().bounds;
            return new Rect(bounds.min, bounds.size);
        }

        /// <summary>玩家從 from 移動後沒有穿過牆，也沒有卡在牆裡。</summary>
        private static bool StayedOutside(Vector2 from)
        {
            Vector2 now = Player.transform.position;
            return Free(now, 0.2f) && Physics2D.Linecast(from, now, Walls).collider == null;
        }

        // ---------------- 成就晶片、新開放通知（TC-RUN-12、24）----------------

        private IEnumerator AchievementChips()
        {
            TestSave.Reset();
            yield return Go("Level1");
            Player.Invulnerable = true;
            Sector sector = Area(SectorType.Encounter);
            sector.Activate();
            yield return new WaitForSeconds(1.5f);
            int before = ResourceSystem.Instance.CyberChips;
            var enemies = new List<EnemyBase>(sector.Enemies);
            CombatSystem.ApplyDamage(enemies[0], 999);
            yield return Frames(2);
            int first = ResourceSystem.Instance.CyberChips - before;
            CombatSystem.ApplyDamage(enemies[1], 999);
            yield return Frames(2);
            int second = ResourceSystem.Instance.CyberChips - before;
            bool unlocked = Achievements.IsUnlocked(Data, "first_kill");

            // 舊存檔：成就值是 1（已解鎖、還沒領）
            TestSave.Reset();
            Data.playerData.achievements["first_kill"] = 1;
            Data.playerData.achievements["clear_1"] = 1;
            Data.RecordClear("level1", Rank.B, 200);
            int old = ResourceSystem.Instance.CyberChips; // 讀檔的當下就會補發，要在讀檔前記
            SaveSystem.Instance.Save();
            Reload();
            yield return Go(GameStateManager.LevelSelectScene);
            int granted = ResourceSystem.Instance.CyberChips - old;
            Reload();
            yield return Go(GameStateManager.LevelSelectScene);
            int again = ResourceSystem.Instance.CyberChips - old;
            Check("TC-RUN-12", "第一次擊敗怪物晶片 +" + first + "，再擊敗一隻仍為 +" + second + "；舊存檔 2 個成就補發 +" + granted + "，重讀後共 +" + again,
                unlocked && first == 1 && second == 1 && granted == 2 && again == 2);
        }

        private IEnumerator UnlockNotice()
        {
            TestSave.Reset();
            yield return Go("Level1");
            Player.Invulnerable = true;
            yield return Win(false);
            var titles = new List<string>();
            Transform cards = UnlockRoot();
            for (int i = 0; cards != null && i < cards.childCount; i++)
            {
                titles.Add(cards.GetChild(i).Find("Title").GetComponent<TMP_Text>().text);
            }

            yield return Go("Level1");
            Player.Invulnerable = true;
            yield return Win(false);
            bool gone = UnlockRoot() == null;
            string shown = string.Join("、", titles.ToArray());
            Check("TC-RUN-24", "第一次通關第 1 關列出「" + shown + "」；第二次通關不再出現 " + gone,
                titles.Count == 2 && shown.Contains("新角色") && shown.Contains("每日挑戰") && gone);
        }

        private static Transform UnlockRoot()
        {
            var ui = FindAnyObjectByType<ResultUI>();
            var panel = Get<GameObject>(ui, "panel");
            Transform root = panel != null ? panel.transform.Find("Unlocks") : null;
            return root != null && root.gameObject.activeInHierarchy ? root : null;
        }

        // ---------------- 世界地圖（MAP-03、04、06～08）----------------

        private static IEnumerator OpenMap()
        {
            yield return Go(GameStateManager.LevelSelectScene);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private static Transform Map
        {
            get { return WorldMapUI.Instance.transform.Find("WorldMap"); }
        }

        private static float AlphaOf(string layer)
        {
            return Map.Find(layer).GetComponent<Image>().color.a;
        }

        private static bool LineIsClean(int level)
        {
            Color line = Map.Find("line" + level).GetComponent<Image>().color;
            Color clean = UiKit.Hex("#35E6FFFF");
            return Near(line.r, clean.r, 0.03f) && Near(line.g, clean.g, 0.03f) && Near(line.b, clean.b, 0.03f) && line.a > 0.97f;
        }

        private IEnumerator MapScreens()
        {
            TestSave.Reset();
            yield return OpenMap();
            WorldMapUI map = WorldMapUI.Instance;
            if (map == null)
            {
                Check("MAP", "沒有世界地圖", false);
                yield break;
            }

            // 方向鍵與 Enter
            var visited = new List<string> { Selected };
            for (int i = 0; i < 4; i++)
            {
                Move(MoveDirection.Right);
                visited.Add(Selected);
            }

            Move(MoveDirection.Left);
            visited.Add(Selected);
            string order = string.Join("→", visited.ToArray());
            Submit(EventSystem.current.currentSelectedGameObject);
            yield return new WaitForSecondsRealtime(0.6f);
            var enter = map.transform.Find("Preview/Enter").GetComponent<Button>();
            bool zoomed = !map.IsOverview && !enter.interactable; // 第 4 關還沒解鎖
            Check("MAP-07", "方向鍵 " + order + "；Enter 放大第 4 關 " + zoomed,
                order == "Level1→Level2→Level3→Level4→Level5→Level4" && zoomed);

            // 看全圖、ESC
            Press(map.transform.Find("MapOverview"));
            yield return new WaitForSecondsRealtime(0.6f);
            bool overview = map.IsOverview && map.transform.Find("Preview").GetComponent<CanvasGroup>().alpha < 0.01f;
            map.Focus(1);
            yield return new WaitForSecondsRealtime(0.6f);
            Script.Pause = true;
            yield return null;
            Script.Pause = false;
            float limit = 5f;
            while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameStateManager.MainMenuScene && limit > 0f)
            {
                limit -= Time.unscaledDeltaTime;
                yield return null;
            }

            Check("MAP-06", "「看全圖」回到全圖 " + overview + "；放大時按 ESC 回主選單 " + (limit > 0f) + "（滑鼠右鍵沒有測）", overview && limit > 0f);

            // 進入關卡：按鈕與 Enter 各一次
            var entered = new bool[2];
            for (int i = 0; i < 2; i++)
            {
                yield return OpenMap();
                WorldMapUI.Instance.Focus(1);
                yield return new WaitForSecondsRealtime(0.6f);
                if (i == 0)
                {
                    Press(WorldMapUI.Instance.transform.Find("Preview/Enter"));
                }
                else
                {
                    Submit(EventSystem.current.currentSelectedGameObject); // 放大後焦點應該在「進入關卡」
                }

                limit = 6f;
                while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Level1" && limit > 0f)
                {
                    limit -= Time.unscaledDeltaTime;
                    yield return null;
                }

                entered[i] = limit > 0f;
                while (SceneLoader.Instance.IsLoading)
                {
                    yield return null;
                }
            }

            Check("MAP-03", "按「進入關卡」" + entered[0] + "；放大後直接按 Enter " + entered[1], entered[0] && entered[1]);

            // 解鎖過程：先看過 0 關通關的地圖，再通關第 1 關回來
            yield return OpenMap();
            Data.RecordClear("level1", Rank.B, 200);
            SceneLoader.Load(GameStateManager.LevelSelectScene);
            WorldMapUI old = WorldMapUI.Instance;
            bool waiting = false;
            for (float left = 6f; left > 0f; left -= Time.unscaledDeltaTime)
            {
                yield return null;
                WorldMapUI now = WorldMapUI.Instance;
                if (now != null && now != old && now.transform.Find("WorldMap") != null)
                {
                    waiting = !LineIsClean(1) && AlphaOf("lv2_on") < 0.5f; // 讀取畫面還沒收起來就開始計時，所以要立刻看
                    break;
                }
            }

            yield return new WaitForSecondsRealtime(4f);
            bool done = LineIsClean(1) && AlphaOf("done1") > 0.97f && AlphaOf("lv2_on") > 0.97f && AlphaOf("lv2_off") < 0.03f;
            Check("MAP-04", "剛回來時還是舊的樣子 " + waiting + "；之後第 1 關路線變青並打勾、第 2 關亮起 " + done, waiting && done);

            yield return Windows();
        }

        /// <summary>每個視窗打開時，畫面上 12×8 個點最上層都要是視窗本身。</summary>
        private IEnumerator Windows()
        {
            for (int level = 1; level <= 5; level++)
            {
                Data.RecordClear("level" + level, Rank.B, 400);
            }

            HeroKits.AllowInTests = true;
            SkillSystem.Instance.Reload();
            yield return OpenMap();
            var notes = new List<string>();
            bool good = true;
            ChallengeUI challenge = ChallengeUI.Instance;
            foreach (string name in new[] { "missions", "rules", "daily", "arena" })
            {
                Press(Get<Button>(challenge, "_" + name + "Button"));
                yield return new WaitForSecondsRealtime(0.4f);
                good &= Covered(Get<GameObject>(challenge, "_" + name), name, notes);
                challenge.CloseWindow();
                yield return new WaitForSecondsRealtime(0.2f);
            }

            HeroPicker.Instance.Open();
            yield return new WaitForSecondsRealtime(0.4f);
            good &= Covered(Get<GameObject>(HeroPicker.Instance, "_screen"), "hero", notes);
            HeroPicker.Instance.Close();
            yield return new WaitForSecondsRealtime(0.2f);

            var tree = FindAnyObjectByType<SkillTreeUI>();
            FindAnyObjectByType<LevelSelectUI>().OpenSkillTree();
            yield return new WaitForSecondsRealtime(0.4f);
            good &= tree.Heroes != null && Covered(tree.Heroes.gameObject, "skills", notes);
            tree.Close();
            yield return null;
            HeroKits.AllowInTests = _kits;
            SkillSystem.Instance.Reload();
            Check("MAP-08", "六個視窗各檢查 96 個點：" + string.Join("、", notes.ToArray()), good);
        }

        private static bool Covered(GameObject window, string name, List<string> notes)
        {
            int leaks = 0;
            string first = string.Empty;
            var hits = new List<RaycastResult>();
            for (int i = 0; i < 96; i++)
            {
                var data = new PointerEventData(EventSystem.current)
                {
                    position = new Vector2((i % 12 + 0.5f) / 12f * Screen.width, (i / 12 + 0.5f) / 8f * Screen.height)
                };
                EventSystem.current.RaycastAll(data, hits);
                if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(window.transform))
                {
                    leaks++;
                    first = first.Length == 0 ? (hits.Count == 0 ? "空白" : hits[0].gameObject.name) : first;
                }
            }

            notes.Add(name + (window.activeInHierarchy ? " 漏 " : " 沒有打開，漏 ") + leaks + (leaks > 0 ? "（" + first + "）" : string.Empty));
            return window.activeInHierarchy && leaks == 0;
        }

        // ---------------- 菁英詞綴（TC-AFX-01）----------------

        private int _affixWaves;
        private int _affixSeen;
        private int _affixMost;

        /// <summary>打完一區，每一波開始後數有幾隻帶詞綴。</summary>
        private IEnumerator CountAffixes(Sector sector)
        {
            Player.Invulnerable = true;
            Player.Teleport(sector.EntryPoint.position);
            if (sector.State == Sector.Phase.Waiting)
            {
                sector.Activate();
            }

            for (float left = 40f; left > 0f && sector.State != Sector.Phase.Cleared; left -= Time.deltaTime)
            {
                if (sector.AliveCount > 0)
                {
                    yield return Frames(4);
                    int count = 0;
                    foreach (EnemyBase enemy in sector.Enemies)
                    {
                        count += enemy != null && enemy.GetComponent<EliteAffix>() != null ? 1 : 0;
                    }

                    _affixWaves++;
                    _affixSeen += count > 0 ? 1 : 0;
                    _affixMost = Mathf.Max(_affixMost, count);
                    KillMobs(sector);
                }

                BossController guardian = BossController.Current;
                if (sector.InGuardianWave && guardian != null && guardian.IsGuardian && guardian.IsActivated)
                {
                    CombatSystem.ApplyDamage(guardian, 99999);
                }

                yield return null;
            }
        }

        private IEnumerator Affixes()
        {
            TestSave.Reset();
            _affixWaves = _affixSeen = _affixMost = 0;
            for (int seed = 0; seed < 3; seed++)
            {
                AffixDirector.Seed = seed;
                yield return Go("Level2");
                yield return CountAffixes(Area(SectorType.Lockdown));
            }

            int wavesBefore = _affixWaves;
            int before = _affixSeen;
            Data.RecordClear("level2", Rank.B, 400);
            _affixWaves = _affixSeen = _affixMost = 0;
            for (int seed = 0; seed < 6; seed++)
            {
                AffixDirector.Seed = seed;
                yield return Go("Level2");
                yield return CountAffixes(Area(SectorType.Lockdown));
            }

            AffixDirector.Seed = null;

            // 護盾：先扣 30 點護盾，打完光圈消失
            yield return Sandbox();
            Player.Invulnerable = true;
            EnemyBase shielded = Spawn(Prefab("trojan_horse"), new Vector2(4f, 0f), true);
            yield return new WaitForSeconds(0.7f);
            EliteAffix affix = EliteAffix.Add(shielded, AffixKind.Shield);
            var ring = Get<SkillFx>(affix, "_art").GetComponent<SpriteRenderer>();
            int full = shielded.Hp;
            CombatSystem.ApplyDamage(shielded, 20);
            yield return Frames(3);
            bool absorbs = shielded.Hp == full && ring.color.a > 0.9f;
            CombatSystem.ApplyDamage(shielded, 20);
            yield return Frames(3);
            bool broken = shielded.Hp == full - 10 && ring.color.a < 0.01f;
            shielded.Kill();

            // 爆裂：0.8 秒後爆炸，半徑 1.8、傷害 10
            var times = new float[2];
            var hurts = new int[2];
            bool warned = true;
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(0.8f);
                Player.Teleport(Vector2.zero);
                Player.Heal(999);
                EnemyBase burst = Spawn(Prefab("trojan_horse"), new Vector2(i == 0 ? 1.4f : 2.8f, 0f), true);
                yield return new WaitForSeconds(0.7f);
                EliteAffix.Add(burst, AffixKind.Burst);
                Player.Invulnerable = false;
                int hp = Player.Hp;
                burst.Kill();
                float start = Time.time;
                yield return null;
                warned &= FloorMark.Active.Count == 1;
                while (Player.Hp == hp && Time.time - start < 1.4f)
                {
                    yield return null;
                }

                times[i] = Time.time - start;
                hurts[i] = hp - Player.Hp;
                Player.Invulnerable = true;
            }

            Check("TC-AFX-01", "第一次通關前 " + wavesBefore + " 波出現 " + before + " 波；通關後 " + _affixWaves + " 波中 " + _affixSeen + " 波有，一波最多 " + _affixMost +
                               " 隻；護盾先擋 30：" + absorbs + "，打完光圈消失：" + broken + "；爆裂先顯示範圍 " + warned + "，" + times[0].ToString("F2") +
                               " 秒後爆炸，範圍內扣 " + hurts[0] + "、範圍外扣 " + hurts[1],
                wavesBefore >= 6 && before == 0 && _affixSeen > 0 && _affixMost == 1 && absorbs && broken && warned && Near(times[0], 0.8f, 0.12f) &&
                hurts[0] == 10 && hurts[1] == 0);
        }

        // ---------------- 黃金票證偽造者（TC-TKT-01、02）----------------

        private static List<EnemyBase> Holders(Sector sector)
        {
            var list = new List<EnemyBase>();
            foreach (EnemyBase enemy in sector.Enemies)
            {
                var modifiers = enemy != null ? enemy.GetComponent<EnemyModifiers>() : null;
                if (modifiers != null && modifiers.HasTicket)
                {
                    list.Add(enemy);
                }
            }

            return list;
        }

        private static int Links()
        {
            int count = 0;
            foreach (BeamLine line in FindObjectsByType<BeamLine>(FindObjectsSortMode.None))
            {
                count += line.name == "TicketLink" && line.GetComponent<SpriteRenderer>().enabled ? 1 : 0;
            }

            return count;
        }

        private IEnumerator Forger()
        {
            TestSave.Reset();
            yield return Go("Level5");
            Player.Invulnerable = true;
            Sector sector = null;
            int waveNumber = 0;
            foreach (Sector candidate in LevelManager.Instance.Sectors)
            {
                for (int i = 0; candidate.Config != null && i < candidate.Config.waves.Length; i++)
                {
                    foreach (WaveEntry entry in candidate.Config.waves[i].entries)
                    {
                        if (entry.prefab != null && entry.prefab.Data.id == TicketForger.DataId)
                        {
                            sector = candidate;
                            waveNumber = i + 1;
                        }
                    }
                }
            }

            if (sector == null)
            {
                Check("TC-TKT-01", "第五關沒有黃金票證偽造者", false);
                yield break;
            }

            Player.Teleport(sector.EntryPoint.position);
            yield return null;
            if (sector.State == Sector.Phase.Waiting)
            {
                sector.Activate();
            }

            for (float left = 30f; left > 0f && (sector.CurrentWave < waveNumber || sector.AliveCount == 0); left -= Time.deltaTime)
            {
                if (sector.CurrentWave < waveNumber)
                {
                    KillMobs(sector);
                }

                yield return null;
            }

            var kinds = new Dictionary<string, int> { { "近戰", 0 }, { "遠程", 0 }, { "特化", 0 }, { "菁英", 0 } };
            EnemyBase forger = null;
            foreach (EnemyBase enemy in sector.Enemies)
            {
                BestiaryEntry entry = Bestiary.Find(enemy.Data.id);
                if (entry != null && kinds.ContainsKey(entry.Kind))
                {
                    kinds[entry.Kind]++;
                }

                forger = enemy.Data.id == TicketForger.DataId ? enemy : forger;
            }

            string mix = kinds["近戰"] + "／" + kinds["遠程"] + "／" + kinds["特化"] + "／" + kinds["菁英"];
            if (forger == null)
            {
                Check("TC-TKT-01", "第 " + waveNumber + " 波 " + mix + "，沒有偽造者", false);
                yield break;
            }

            var brain = forger.GetComponent<TicketForger>();
            FieldInfo granting = typeof(TicketForger).GetField("_granting", Hidden);
            float limit = 10f;
            while (Holders(sector).Count == 0 && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            yield return null;
            List<EnemyBase> holders = Holders(sector);
            int tickets = holders.Count;
            int links = Links();
            int dealt = tickets > 0 ? CombatSystem.ApplyDamage(holders[0], 10) : -1;

            // 第二次授權：蓄力時打到硬直
            limit = 10f;
            while (!(bool)granting.GetValue(brain) && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            yield return new WaitForSeconds(0.2f);
            int left2 = Holders(sector).Count;
            CombatSystem.ApplyDamage(forger, 5);
            yield return Frames(2);
            bool stopped = limit > 0f && !(bool)granting.GetValue(brain);
            float quiet = 0f;
            while (quiet < 1.2f && Holders(sector).Count <= left2)
            {
                quiet += Time.deltaTime;
                yield return null;
            }

            bool interrupted = stopped && quiet >= 1.2f;

            // 第三次授權後打倒本體
            limit = 10f;
            while (Holders(sector).Count == 0 && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            int third = Holders(sector).Count;
            DamageSource source = DamageSource.From(forger, DamageWay.Bullet);
            CombatSystem.ApplyDamage(forger, 9999);
            yield return Frames(2);
            int after = Holders(sector).Count;
            int linksAfter = Links();
            Check("TC-TKT-01", sector.DisplayName + "第 " + waveNumber + " 波 " + mix + "；票證 " + tickets + " 張、金線 " + links + " 條；打持票的怪物 10 傷害扣 " + dealt +
                               "；蓄力時打到硬直會中斷 " + interrupted + "；打倒本體前後票證 " + third + " → " + after + "、金線 " + linksAfter,
                mix == "5／2／1／1" && tickets == 2 && links == 2 && dealt == 5 && interrupted && third > 0 && after == 0 && linksAfter == 0);

            // 失敗提示
            Player.Invulnerable = false;
            for (limit = 5f; Player.IsAlive && limit > 0f; limit -= Time.unscaledDeltaTime)
            {
                CombatSystem.ApplyDamage(Player, 9999, source);
                yield return null;
            }

            yield return WaitState(GameState.GameOver);
            yield return new WaitForSecondsRealtime(0.3f);
            string tip = Get<TMP_Text>(FindAnyObjectByType<ResultUI>(), "tipText").text;

            // 圖鑑與成就
            Data.playerData.kills[TicketForger.DataId] = 1;
            yield return Go(GameStateManager.MainMenuScene);
            var database = FindAnyObjectByType<DatabaseUI>();
            database.Open(0);
            yield return null;
            var cells = Get<Button[]>(database, "cells");
            var portraits = Get<Image[]>(database, "portraits");
            int index = System.Array.FindIndex(Bestiary.Entries, entry => entry.Id == TicketForger.DataId);
            bool cell = index >= 0 && index < cells.Length && portraits[index].sprite != null;
            if (cell)
            {
                Press(cells[index]);
            }

            string name = Get<TMP_Text>(database, "detailName").text;
            string counter = Get<TMP_Text>(database, "countText").text;
            string achievement = System.Array.Find(Achievements.All, item => item.Id == "bestiary").Description;
            database.Close();
            Check("TC-TKT-02", "圖鑑 " + cells.Length + " 格，「" + counter + "」，點開是「" + name + "」；成就「" + achievement + "」；失敗提示「" + tip + "」",
                cells.Length == 25 && Bestiary.Entries.Length == 25 && cell && name == "黃金票證偽造者" && achievement.Contains("25") && tip.Contains("黃金票證偽造者"));
        }

        // ---------------- 幻影後門、破壁者衝鋒不穿牆（KIT-M）----------------

        private IEnumerator Walling()
        {
            HeroKits.AllowInTests = true;
            var notes = new List<string>();
            bool good = true;
            foreach (string id in new[] { "phantom", "breaker" })
            {
                HeroRoster.TestHero = HeroRoster.Find(id);
                yield return Go("Level1");
                Player.Invulnerable = true;
                Sector sector = LevelManager.Instance.Sectors[0];
                yield return ClearArea(sector);
                int passed = 0;
                List<WallSpot> spots = FindWalls(AreaOf(sector), 0.8f, 3.5f, 0f, 6);
                foreach (WallSpot spot in spots)
                {
                    Script.Release();
                    Player.Teleport(spot.From);
                    Script.Aim = spot.From + spot.Direction * 6f;
                    Player.Kit.RefundExclusive(1f);
                    yield return new WaitForSeconds(id == "phantom" ? 2.8f : 0.3f); // 等分身消失，才不會變成換位
                    Player.Teleport(spot.From);
                    yield return new WaitForFixedUpdate();
                    yield return null; // 物理步在 Update 之前，直接按會變成連按兩幀，和分身換回原位
                    int uses = Player.Kit.ExclusiveUses;
                    Script.Exclusive = true;
                    yield return null;
                    Script.Exclusive = false;
                    yield return new WaitForSeconds(0.6f);
                    float moved = Vector2.Distance(spot.From, Player.transform.position);
                    passed += Player.Kit.ExclusiveUses == uses + 1 && moved > 0.3f && StayedOutside(spot.From) ? 1 : 0;
                }

                good &= spots.Count >= 4 && passed == spots.Count;
                notes.Add(HeroRoster.TestHero.Name + " " + passed + "/" + spots.Count);
            }

            HeroRoster.TestHero = null;
            HeroKits.AllowInTests = _kits;
            Check("KIT-M", "朝牆與掩體使用 F，停在牆前沒有穿過去：" + string.Join("、", notes.ToArray()) + "（手感仍要試玩）", good);
        }

        // ---------------- 停電區（PLAY-05）----------------

        private readonly List<float> _light = new List<float>();

        /// <summary>畫面左右兩側中段的平均亮度（避開上下的介面）。</summary>
        private IEnumerator Measure(string file)
        {
            yield return new WaitForEndOfFrame();
            Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < 40; i++)
            {
                for (int side = 0; side < 2; side++)
                {
                    float x = side == 0 ? 0.01f + 0.0015f * i : 0.99f - 0.0015f * i;
                    float y = 0.38f + 0.24f * (i * 7 % 40) / 40f;
                    sum += picture.GetPixel(Mathf.RoundToInt(x * picture.width), Mathf.RoundToInt(y * picture.height)).grayscale;
                    count++;
                }
            }

            _light.Add(sum / count);
            System.IO.Directory.CreateDirectory("Logs/man");
            System.IO.File.WriteAllBytes("Logs/man/" + file + ".jpg", picture.EncodeToJPG(85));
            Destroy(picture);
        }

        private IEnumerator BlackoutCover()
        {
            TestSave.Reset();
            _light.Clear();
            bool dark = true;
            float farthest = 0f;
            foreach (int level in new[] { 3, 4 })
            {
                yield return Go("Level" + level);
                Player.Invulnerable = true;
                Sector sector = LevelManager.Instance.Sectors[Blackout.SectorOf("level" + level)];
                Rect area = AreaOf(sector);
                var ends = new[] { sector.EntryPoint.position.x, area.xMin + 1.5f, area.xMax - 1.5f };
                yield return new WaitForSeconds(3.5f); // 等關卡名稱收起來
                Player.Teleport(sector.EntryPoint.position);
                yield return null;
                if (sector.State == Sector.Phase.Waiting)
                {
                    sector.Activate();
                }

                yield return new WaitForSeconds(2.6f);
                dark &= Blackout.IsDark;
                for (int i = 0; i < ends.Length; i++)
                {
                    Vector2 spot = SpawnPlanner.FindFreePosition(new Vector2(ends[i], area.center.y), 0.5f, new List<Vector2>(), SpawnPlanner.BlockingMask);
                    Player.Teleport(spot);
                    yield return new WaitForSeconds(0.9f); // 攝影機跟上
                    Camera view = Camera.main;
                    float half = view.orthographicSize * 21f / 9f;
                    farthest = Mathf.Max(farthest, half + Mathf.Abs(view.transform.position.x - Player.transform.position.x));
                    yield return Measure("blackout_" + level + "_" + i);
                }

                KillMobs(sector);
            }

            float brightest = Mathf.Max(_light.ToArray());
            Check("PLAY-05", "停電中 " + dark + "；六個位置畫面兩側平均亮度最高 " + brightest.ToString("F3") + "；21:9 時畫面邊緣離玩家最遠 " + farthest.ToString("F1") +
                             "（黑幕 40）；截圖在 Logs/man", dark && brightest < 0.1f && farthest < 40f);
        }

        // ---------------- 守關者、Boss 連戰、無盡模式（TC-SKL2-09、PLAY-04）----------------

        private IEnumerator StartArena(ArenaKind kind)
        {
            Data.RecordClear("level5", Rank.B, 600);
            yield return OpenMap();
            Press(Get<Button>(ChallengeUI.Instance, "_arenaButton"));
            yield return null;
            Press(Get<Button>(ChallengeUI.Instance, kind == ArenaKind.Endless ? "_endlessStart" : "_rushStart"));
            yield return WaitScene("Level5");
            yield return new WaitForSecondsRealtime(0.3f);
            Player.Invulnerable = true;
        }

        private static void ClearStage(bool boss)
        {
            KillMobs(LevelManager.Instance.CurrentSector);
            BossController current = ArenaDirector.Instance.Boss;
            if (boss && current != null && current.IsAlive && current.IsActivated)
            {
                CombatSystem.ApplyDamage(current, 99999);
            }
        }

        private IEnumerator Arenas()
        {
            for (int level = 1; level <= 5; level++)
            {
                Data.RecordClear("level" + level, Rank.B, 400);
            }

            // 第五關的守關者
            yield return Go("Level5");
            Player.Invulnerable = true;
            Sector sector = LevelManager.Instance.Sectors[0];
            Player.Teleport(sector.EntryPoint.position);
            if (sector.State == Sector.Phase.Waiting)
            {
                sector.Activate();
            }

            for (float left = 40f; left > 0f && !(sector.InGuardianWave && Guardian != null); left -= Time.deltaTime)
            {
                KillMobs(sector);
                yield return null;
            }

            bool met = Guardian != null;
            bool plain = met && Guardian.GetComponent<BossSkillRunner>() == null;
            string guardianName = met ? Guardian.Data.displayName : "沒有出現";

            // Boss 連戰：每隻都等到第一個技能
            yield return StartArena(ArenaKind.BossRush);
            var used = new List<string>();
            BossController last = null;
            float since = 0f;
            for (float left = 150f; left > 0f && !LevelManager.Instance.Ended; left -= Time.deltaTime)
            {
                BossController boss = ArenaDirector.Instance.Boss;
                if (boss != null && boss.IsAlive && boss.IsActivated)
                {
                    since = boss == last ? since + Time.deltaTime : 0f;
                    last = boss;
                    var runner = boss.GetComponent<BossSkillRunner>();
                    bool skill = runner != null && runner.Current != null && runner.Current.Name.Length > 0;
                    if (skill || runner == null || since > 14f)
                    {
                        used.Add(skill ? runner.Current.Name : boss.Data.displayName + "沒有技能");
                        ClearStage(true);
                    }
                }

                yield return null;
            }

            string rush = string.Join("、", used.ToArray());
            bool rushGood = used.Count == 5 && !rush.Contains("沒有技能");
            yield return WaitState(GameState.Victory);

            // 無盡模式：第 5 波的守關者，再快轉到第 17 波量 FPS
            yield return StartArena(ArenaKind.Endless);
            ArenaDirector arena = ArenaDirector.Instance;
            string endless = "沒有出現";
            for (float left = 150f; left > 0f && arena.Step < 17; left -= Time.unscaledDeltaTime)
            {
                if (arena.Step == 5 && arena.Boss != null && arena.Boss.IsActivated)
                {
                    endless = arena.Boss.Data.displayName + (arena.Boss.GetComponent<BossSkillRunner>() != null ? "有新技能" : "沒有新技能（守關者）");
                }

                ClearStage(true);
                yield return null;
            }

            Check("TC-SKL2-09", "守關者「" + guardianName + "」沒有新技能 " + plain + "；Boss 連戰的第一個技能：" + rush + "；無盡模式第 5 波：" + endless,
                plain && rushGood);

            yield return new WaitForSeconds(2f);
            int most = 0;
            int frames = 0;
            int slow = 0;
            float worst = 0f;
            float start = Time.realtimeSinceStartup;
            Script.Fire = true;
            while (Time.realtimeSinceStartup - start < 30f)
            {
                yield return null;
                frames++;
                slow += Time.unscaledDeltaTime > 1f / 60f + 0.002f ? 1 : 0;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                most = Mathf.Max(most, LevelManager.Instance.CurrentSector.AliveCount);
            }

            Script.Release();
            float fps = frames / (Time.realtimeSinceStartup - start);
            Check("PLAY-04", "無盡模式第 " + arena.Step + " 波，場上最多 " + most + " 隻，30 秒平均 " + fps.ToString("F1") + " FPS，低於 60 FPS 的幀 " +
                             (100f * slow / frames).ToString("F2") + "%，最長一幀 " + (worst * 1000f).ToString("F1") + " ms（" + Screen.width + "×" + Screen.height + "）",
                arena.Step >= 16 && fps >= 60f);
        }

        private static BossController Guardian
        {
            get
            {
                BossController boss = BossController.Current;
                return boss != null && boss.IsGuardian && boss.IsActivated ? boss : null;
            }
        }
    }
}
#endif
