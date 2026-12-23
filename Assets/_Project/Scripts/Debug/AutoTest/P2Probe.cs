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
    /// P2 功能量測（只在編輯器與測試版）：TC-SAV-01（變更設定）、TC-SAV-02～05、TC-SKL-03、TC-SKL-04、TC-AUD-01、TC-UI-03。
    /// 透過畫面上的按鈕與滑桿操作，使用測試存檔。TC-SAV-05 以「檔案被其他程式鎖住」模擬拒絕寫入。
    /// </summary>
    public class P2Probe : ProbeBase
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/P2 功能量測（存檔、技能、音量、結算，Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<P2Probe>();
        }

        protected override string Prefix
        {
            get { return "[P2]"; }
        }

        protected override IEnumerator Steps()
        {
            yield return Go(GameStateManager.MainMenuScene);
            yield return Volume();
            yield return Settings();
            SaveFiles();
            yield return Skills();
            yield return Result();
        }

        // ---------------- 音量（TC-AUD-01）----------------

        private IEnumerator Volume()
        {
            var ui = FindAnyObjectByType<SettingsUI>();
            ui.Open();
            var slider = Get<Slider>(ui, "volumeSlider");
            AudioSource[] sources = AudioManager.Instance.GetComponents<AudioSource>();
            var levels = new List<string>();
            float full = 0f;
            bool linear = true;
            foreach (float value in new[] { 1f, 0.75f, 0.5f, 0.25f, 0f })
            {
                slider.value = value;
                yield return new WaitForSecondsRealtime(1.2f); // 等淡入結束
                float music = 0f;
                foreach (AudioSource source in sources)
                {
                    music += source.loop && source.isPlaying ? source.volume : 0f;
                }

                if (value >= 1f)
                {
                    full = music;
                }

                linear &= Mathf.Abs(music - full * AudioManager.Gain(value)) < 0.01f;
                levels.Add((value * 100f).ToString("F0") + "%→" + music.ToString("F3"));
            }

            int before = 0;
            Action<Sfx> count = sound => before++;
            AudioManager.SfxPlayed += count;
            AudioManager.PlaySfx(Sfx.Click);
            AudioManager.SfxPlayed -= count;
            Check("TC-AUD-01", "音樂音量 " + string.Join("、", levels.ToArray()) + "；0% 時音效播放 " + before + " 次",
                full > 0f && linear && before == 0);
            slider.value = 0.8f;
            ui.Close();
        }

        // ---------------- 設定存檔（TC-SAV-01）----------------

        private IEnumerator Settings()
        {
            var ui = FindAnyObjectByType<SettingsUI>();
            ui.Open();
            Get<Slider>(ui, "volumeSlider").value = 0.35f;
            Get<Toggle>(ui, "bloomToggle").isOn = false;
            yield return new WaitForSecondsRealtime(1f);
            string text = File.ReadAllText(SaveSystem.Instance.SavePath);
            bool written = text.Contains("\"masterVolume\": 0.35") && text.Contains("\"bloomEnabled\": false");
            ui.Close();
            Reload(); // 等同重開遊戲後讀檔
            ui.Open();
            yield return null;
            bool shown = Mathf.Abs(Get<Slider>(ui, "volumeSlider").value - 0.35f) < 0.001f && !Get<Toggle>(ui, "bloomToggle").isOn;
            Check("TC-SAV-01", "變更設定後 1 秒內寫入 save.json：" + written + "；重新讀檔後畫面數值相同：" + shown, written && shown);
            Get<Slider>(ui, "volumeSlider").value = 0.8f;
            Get<Toggle>(ui, "bloomToggle").isOn = true;
            ui.Close();
            yield return null;
        }

        // ---------------- 備份、損壞、升級、寫入失敗（TC-SAV-02～05）----------------

        private void SaveFiles()
        {
            SaveSystem save = SaveSystem.Instance;
            string main = save.SavePath;
            string backup = Path.Combine(save.Directory, SaveFileStore.BackupFile);
            string corrupt = Path.Combine(save.Directory, SaveFileStore.CorruptFile);

            ResourceSystem.Instance.GrantCores(10);
            save.Save();
            string first = File.ReadAllText(main);
            ResourceSystem.Instance.GrantCores(5);
            save.Save();
            Check("TC-SAV-02", "連續寫入兩次後，備份內容是前一版",
                File.Exists(backup) && File.ReadAllText(backup) == first && File.ReadAllText(main) != first);

            string text = File.ReadAllText(main);
            File.WriteAllText(main, text.Substring(0, text.Length / 2));
            Reload();
            Check("TC-SAV-03", "主檔損壞：" + save.LastReadResult + "，核心 " + save.Data.playerData.energyCores + "（備份為 10），損壞檔另存 " + File.Exists(corrupt),
                save.LastReadResult == SaveReadResult.RecoveredFromBackup && save.Data.playerData.energyCores == 10 && File.Exists(corrupt));

            string samples = Path.Combine(Path.GetDirectoryName(Application.dataPath), "docs/test_saves");
            if (Directory.Exists(samples))
            {
                File.Delete(backup);
                File.Copy(Path.Combine(samples, "save_v0.9.0.json"), main, true);
                Reload();
                bool upgraded = save.LastReadResult == SaveReadResult.Loaded && save.Data.playerData.energyCores == 35 &&
                                SkillSystem.Instance.IsUnlocked("skill_shockwave") && SkillSystem.Instance.IsUnlocked("skill_armor");
                File.Copy(Path.Combine(samples, "save_v9.9.9.json"), main, true);
                Reload();
                bool reset = save.LastReadResult == SaveReadResult.ResetByVersion && save.Data.playerData.energyCores == 0 &&
                             File.ReadAllText(corrupt) == File.ReadAllText(Path.Combine(samples, "save_v9.9.9.json"));
                Check("TC-SAV-04", "0.9.0 升級並保留核心與技能：" + upgraded + "；9.9.9 重置並另存原檔：" + reset, upgraded && reset);
            }

            string failure = null;
            Action<string> failed = message => failure = message;
            save.SaveFailed += failed;
            long log = File.Exists(ErrorLogger.LogPath) ? new FileInfo(ErrorLogger.LogPath).Length : 0;
            using (new FileStream(Path.Combine(save.Directory, SaveFileStore.TempFile), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                save.Save();
            }

            save.SaveFailed -= failed;
            bool notice = false;
            foreach (TMP_Text label in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                notice |= label.text.StartsWith("存檔失敗");
            }

            bool logged = File.Exists(ErrorLogger.LogPath) && new FileInfo(ErrorLogger.LogPath).Length > log;
            save.Save();
            Check("TC-SAV-05", "無法寫入時：顯示提示 " + notice + "，error.log 有紀錄 " + logged + "，解除後可再存檔 " + save.LastSaveSucceeded,
                failure != null && notice && logged && save.LastSaveSucceeded);
        }

        // ---------------- 技能分支與升級（TC-SKL-03、TC-SKL-04）----------------

        private IEnumerator Skills()
        {
            TestSave.Reset();
            ResourceSystem resources = ResourceSystem.Instance;
            resources.GrantCores(100);
            yield return Go(GameStateManager.LevelSelectScene);
            FindAnyObjectByType<LevelSelectUI>().OpenSkillTree();
            yield return new WaitForSecondsRealtime(0.3f);

            SkillNodeView aftershock = View("skill_aftershock");
            string reason = Get<TMP_Text>(aftershock, "statusText").text;
            Click(aftershock);
            int refused = resources.EnergyCores;
            Click(View("skill_shockwave"));
            yield return null;
            int afterFirst = resources.EnergyCores;
            Click(View("skill_aftershock"));
            yield return null;
            Check("TC-SKL-04", "未解鎖前置：提示「" + Plain(reason) + "」、核心 " + refused + "；解鎖後核心 " + afterFirst + " → " + resources.EnergyCores,
                refused == 100 && reason.Contains("衝擊波") && SkillSystem.Instance.IsUnlocked("skill_aftershock") &&
                afterFirst - resources.EnergyCores == 40);

            Click(View("skill_armor"));
            resources.GrantChips(4);
            yield return null;
            int chips = resources.CyberChips;
            Click(View("skill_shockwave"));
            yield return null;
            int once = resources.CyberChips;
            Click(View("skill_armor"));
            yield return null;
            int twice = resources.CyberChips;
            FindAnyObjectByType<SkillTreeUI>().Close();
            Reload(); // 等同重開遊戲後讀檔
            bool kept = SkillSystem.Instance.GetLevel("skill_shockwave") == 2 && SkillSystem.Instance.GetLevel("skill_armor") == 2;

            yield return Go("Sandbox");
            PlayerController player = PlayerController.Instance;
            int maxHp = player.MaxHp;
            EnemyBase target = SpawnTarget(player);
            yield return new WaitForSeconds(1f);
            int before = target.Hp;
            Script.Skill = 0;
            yield return null;
            Script.Skill = -1;
            yield return new WaitForSeconds(0.2f);
            int damage = before - target.Hp;
            Check("TC-SKL-03", "晶片 " + chips + " → " + once + " → " + twice + "；重讀後仍為 Lv2：" + kept + "；最大 HP " + maxHp + "；衝擊波傷害 " + damage,
                chips - once == 2 && once - twice == 2 && kept && maxHp == 130 && damage == 38);
        }

        private static EnemyBase SpawnTarget(PlayerController player)
        {
            var lab = FindAnyObjectByType<MonsterLab>();
            EnemyBase[] prefabs = Get<EnemyBase[]>(lab, "enemies");
            EnemyBase prefab = prefabs[0];
            foreach (EnemyBase candidate in prefabs)
            {
                if (candidate.Data.maxHp >= 60 && candidate.GetComponentInChildren<ShieldBlocker>() == null)
                {
                    prefab = candidate;
                    break;
                }
            }

            EnemyBase target = Instantiate(prefab, player.transform.position + Vector3.right * 1.8f, Quaternion.identity);
            foreach (EnemyBehaviour behaviour in target.GetComponents<EnemyBehaviour>())
            {
                behaviour.enabled = false;
            }

            return target;
        }

        private static SkillNodeView View(string id)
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

        /// <summary>和滑鼠點擊相同：按鈕停用時沒有作用。</summary>
        private static void Click(SkillNodeView view)
        {
            ExecuteEvents.Execute(view.UnlockButton.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        private static string Plain(string text)
        {
            return System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", string.Empty);
        }

        // ---------------- 結算特效（TC-UI-03）----------------

        private IEnumerator Result()
        {
            yield return Go("Level1");
            BossController boss = LevelManager.Instance.Boss;
            boss.Activate();
            yield return null;
            boss.TakeDamage(99999);
            while (GameStateManager.Instance.State != GameState.Victory)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.8f);
            var fx = FindAnyObjectByType<ResultFx>();
            RawImage scan = Get<RawImage>(fx, "_scan");
            RectTransform sweep = Get<RectTransform>(fx, "_sweep");
            Graphic rank = Get<Graphic>(fx, "_rankGraphic");
            float line = scan.uvRect.y;
            float band = sweep.anchoredPosition.y;
            Color glow = rank.color;
            yield return new WaitForSecondsRealtime(0.4f);
            bool moving = Mathf.Abs(scan.uvRect.y - line) > 0.1f && Mathf.Abs(sweep.anchoredPosition.y - band) > 10f && rank.color != glow;

            var values = new List<string>();
            foreach (TMP_Text value in Get<TMP_Text[]>(FindAnyObjectByType<ResultUI>(), "rowValues"))
            {
                values.Add(value.text);
            }

            LevelResult result = LevelManager.Instance.LastResult;
            Check("TC-UI-03", "評級 " + result.Rank + "；時間、傷害比、部位、核心、晶片：" + string.Join("、", values.ToArray()) + "；掃描線、亮帶與評級發光都在變化：" + moving,
                moving && values.Count >= 5 && values[3] == "+" + result.CoresGained && values[4] == "+" + result.ChipsGained);
        }
    }
}
#endif
