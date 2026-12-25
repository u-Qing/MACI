#if UNITY_EDITOR || CYBER_AUTOTEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 特效與音效量測（只在編輯器與測試版）：檢查檔案都讀得到，依序放出五隻 Boss 的 25 招與全部小怪，
    /// 每隔一小段時間截圖到 Logs/fx，並計算例外次數。約 4 分鐘。
    /// </summary>
    public class FxProbe : ProbeBase
    {
        private const string Folder = "Logs/fx";
        private bool _allowed;
        private bool _perks;
        private bool _healing;
        private int _errors;
        private int _shots;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/特效與音效量測（Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<FxProbe>();
        }

        protected override string Prefix
        {
            get { return "[Fx]"; }
        }

        private void OnEnable()
        {
            _allowed = Extras.AllowInTests;
            _perks = Extras.Perks;
            Application.logMessageReceived += Watch;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Extras.AllowInTests = _allowed;
            Extras.Perks = _perks;
            Application.logMessageReceived -= Watch;
        }

        private void Watch(string message, string stack, LogType type)
        {
            _errors += type == LogType.Exception || type == LogType.Error ? 1 : 0;
        }

        private void Update()
        {
            if (_healing && Player != null && Player.IsAlive)
            {
                Player.Heal(999);
            }
        }

        protected override IEnumerator Steps()
        {
            Directory.CreateDirectory(Folder);
            Extras.AllowInTests = true;
            Extras.Perks = false;
            yield return Hitch(); // 要在讀過圖之前量
            Files();
            for (int level = 1; level <= 5; level++)
            {
                yield return Boss(level);
            }

            yield return Monsters();
            _healing = false;
            Check("例外", _errors + " 次，截圖 " + _shots + " 張", _errors == 0);
        }

        /// <summary>進關卡後 6 秒內最長的一幀：第一次（要讀圖）與第二次（已經讀過）比較，看預先讀取會不會卡。</summary>
        private IEnumerator Hitch()
        {
            var longest = new float[2];
            var over = new int[2];
            string where = string.Empty;
            for (int i = 0; i < 2; i++)
            {
                yield return Go("Level5");
                float start = Time.realtimeSinceStartup;
                for (float now = start; now - start < 6f; now = Time.realtimeSinceStartup)
                {
                    yield return null;
                    float frame = Time.unscaledDeltaTime;
                    over[i] += frame > 0.034f ? 1 : 0;
                    if (frame > longest[i])
                    {
                        longest[i] = frame;
                        where = i == 0 ? (Time.realtimeSinceStartup - start).ToString("F1") : where;
                    }
                }
            }

            Check("讀圖", string.Format("最長一幀 第一次 {0:F0} ms（第 {1} 秒，超過 34 ms 有 {2} 幀）、第二次 {3:F0} ms（{4} 幀）",
                longest[0] * 1000f, where, over[0], longest[1] * 1000f, over[1]), longest[0] < 0.05f);
        }

        private void Files()
        {
            int pictures = 0;
            string missing = string.Empty;
            foreach (FxTable.Entry entry in FxTable.All)
            {
                int count = SkillFx.Frames(entry.Key).Length;
                pictures += count;
                missing += count == entry.Frames ? string.Empty : entry.Key + " ";
            }

            int sounds = 0;
            foreach (string path in SkillMedia.SoundPaths)
            {
                sounds++;
                missing += Resources.Load<AudioClip>(path) != null ? string.Empty : path + " ";
            }

            Check("檔案", "特效圖 " + pictures + " 張、招式音效 " + sounds + " 項，缺少「" + missing.Trim() + "」", missing.Length == 0);
        }

        private IEnumerator Boss(int level)
        {
            yield return Go("Level" + level);
            Sector sector = Area(SectorType.Boss);
            sector.Activate();
            BossController boss = LevelManager.Instance.Boss;
            Player.Teleport((Vector2)boss.transform.position + Vector2.left * 4.5f);
            _healing = true;
            float limit = 8f;
            while (!boss.IsActivated && limit > 0f)
            {
                limit -= Time.deltaTime;
                yield return null;
            }

            yield return new WaitForSeconds(1.5f);
            var runner = boss.GetComponent<BossSkillRunner>();
            BossSkillSet set = BossSkillSet.For(boss.Data.id);
            if (runner == null || set == null)
            {
                Check("第 " + level + " 關", "沒有 Boss 技能", false);
                yield break;
            }

            int before = _errors;
            var makers = new[] { set.Far, set.Near, set.SmallA, set.SmallB, set.Big };
            for (int i = 0; i < makers.Length; i++)
            {
                Player.Teleport(Steering.ClampToWall(boss.transform.position, (Vector2)boss.transform.position + Vector2.left * (i == 1 ? 2.6f : 4.5f)));
                yield return new WaitForSeconds(0.4f);
                BossSkill skill = makers[i]();
                runner.Force(skill, i == 4);
                int count = i == 4 ? 14 : 9;
                float gap = i == 4 ? 0.5f : 0.3f;
                for (int k = 0; k < count; k++)
                {
                    yield return new WaitForSeconds(gap);
                    yield return Shot("L" + level + "_" + i + "_" + skill.Id + "_" + k.ToString("00"));
                }
            }

            Check("第 " + level + " 關", "5 招放完，新增錯誤 " + (_errors - before) + " 次", _errors == before);
            _healing = false;
        }

        private IEnumerator Monsters()
        {
            yield return Sandbox();
            _healing = true;
            MonsterLab lab = FindAnyObjectByType<MonsterLab>();
            var prefabs = Get<EnemyBase[]>(lab, "enemies");
            lab.enabled = false;
            int before = _errors;
            int index = 0;
            foreach (EnemyBase prefab in prefabs)
            {
                index++;
                Player.Teleport(Vector2.zero);
                EnemyBase enemy = Spawn(prefab, new Vector2(4f, 1f), false);
                EnemyBase mate = Spawn(Prefab("packet_blocker"), new Vector2(5.5f, -2f), true);
                string id = prefab.Data.id;
                if (index <= 3)
                {
                    EliteAffix.Add(mate, (AffixKind)(index - 1));
                }

                float length = id == "root_ghost" ? 17f : id == "logic_bomb" ? 13f : id == "nat_phantom" || id == "golden_ticket_forger" || id == "replicating_worm" ? 7f : 4.5f;
                float gap = length / 14f;
                for (int k = 0; k < 14; k++)
                {
                    yield return new WaitForSeconds(k == 0 ? 0.15f : gap);
                    yield return Shot("E" + index.ToString("00") + "_" + id + "_" + k.ToString("00"));
                }

                if (enemy != null)
                {
                    enemy.Kill();
                }

                if (mate != null)
                {
                    CombatSystem.ApplyDamage(mate, 30);
                    mate.Kill();
                }

                yield return new WaitForSeconds(0.12f);
                yield return Shot("E" + index.ToString("00") + "_" + id + "_death");
                foreach (EnemyBase left in new List<EnemyBase>(EnemyBase.All))
                {
                    left.Kill();
                }

                yield return new WaitForSeconds(0.5f);
            }

            Check("小怪", index + " 種放完，新增錯誤 " + (_errors - before) + " 次", _errors == before);
        }

        private IEnumerator Shot(string label)
        {
            yield return new WaitForEndOfFrame();
            Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Folder + "/" + label + ".jpg", picture.EncodeToJPG(80));
            Destroy(picture);
            _shots++;
        }
    }
}
#endif
