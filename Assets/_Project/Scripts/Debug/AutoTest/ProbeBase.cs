#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// 量測工具共用（只在編輯器與測試版）：使用測試存檔，逐項回報通過或不通過，結束後還原玩家的存檔。
    /// </summary>
    public abstract class ProbeBase : MonoBehaviour
    {
        protected const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        internal readonly ScriptInput Script = new ScriptInput();

        private int _failed;
        private int _count;

        /// <summary>Console 的前綴，例如 [P2]。</summary>
        protected abstract string Prefix { get; }

        protected abstract IEnumerator Steps();

        protected static void Launch<T>() where T : ProbeBase
        {
            if (!Application.isPlaying || SaveSystem.Instance == null)
            {
                Debug.LogWarning(typeof(T).Name + "：請先按 Play");
                return;
            }

            var go = new GameObject(typeof(T).Name);
            DontDestroyOnLoad(go);
            ProbeBase probe = go.AddComponent<T>();
            probe.StartCoroutine(probe.RunAll());
        }

        private IEnumerator RunAll()
        {
            TestSave.Use(true);
            InputHandler.Source = Script;
            yield return Steps();
            Debug.Log(Prefix + " 完成：" + _count + " 項，" + (_failed == 0 ? "全部通過" : _failed + " 項不通過"));
            TestSave.Restore();
            Destroy(gameObject);
        }

        protected virtual void OnDestroy()
        {
            if (ReferenceEquals(InputHandler.Source, Script))
            {
                InputHandler.Source = null;
            }
        }

        protected void Check(string id, string what, bool passed)
        {
            _count++;
            _failed += passed ? 0 : 1;
            Debug.Log(Prefix + " " + (passed ? "通過" : "不通過") + "：" + id + "　" + what);
        }

        // ---------------- 場景與狀態 ----------------

        protected static IEnumerator Go(string scene)
        {
            SceneLoader.Load(scene);
            yield return WaitScene(scene);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        protected static IEnumerator WaitScene(string scene)
        {
            yield return null;
            while (SceneLoader.Instance.IsLoading || SceneManager.GetActiveScene().name != scene)
            {
                yield return null;
            }
        }

        protected static IEnumerator WaitState(GameState state, float limit = 10f)
        {
            while (GameStateManager.Instance.State != state && limit > 0f)
            {
                limit -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>等同重開遊戲後讀檔。</summary>
        protected static void Reload()
        {
            SaveSystem.Instance.Load();
            SkillSystem.Instance.Reload();
        }

        /// <summary>讀取元件的私有欄位（畫面上的文字、按鈕、滑桿）。</summary>
        protected static T Get<T>(object owner, string field) where T : class
        {
            FieldInfo info = owner.GetType().GetField(field, Hidden);
            return info != null ? info.GetValue(owner) as T : null;
        }

        // ---------------- 玩家與測試場 ----------------

        protected static PlayerController Player
        {
            get { return PlayerController.Instance; }
        }

        /// <summary>開啟 Sandbox，關掉測試砲台、接觸傷害假人與原本的怪物，只留下玩家與測試靶。</summary>
        protected IEnumerator Sandbox()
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

        /// <summary>怪物測試場（Sandbox）裡指定 id 的怪物。</summary>
        protected static EnemyBase Prefab(string id)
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

        /// <param name="still">關閉行為，站著不動。</param>
        protected static EnemyBase Spawn(EnemyBase prefab, Vector2 offset, bool still)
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

        // ---------------- 關卡 ----------------

        protected static Sector Area(SectorType type)
        {
            foreach (Sector sector in LevelManager.Instance.Sectors)
            {
                if (sector.Type == type)
                {
                    return sector;
                }
            }

            return null;
        }

        /// <summary>啟動區域，怪物與守關者一出現就打倒，直到清除。</summary>
        protected static IEnumerator ClearArea(Sector sector)
        {
            sector.Activate();
            float limit = 20f;
            while (sector.State != Sector.Phase.Cleared && limit > 0f)
            {
                limit -= Time.unscaledDeltaTime;
                foreach (EnemyBase enemy in new List<EnemyBase>(sector.Enemies))
                {
                    if (enemy != null && enemy.IsAlive)
                    {
                        CombatSystem.ApplyDamage(enemy, 999);
                    }
                }

                BossController guardian = BossController.Current;
                if (sector.InGuardianWave && guardian != null && guardian.IsGuardian && guardian.IsAlive && guardian.IsActivated)
                {
                    CombatSystem.ApplyDamage(guardian, 99999);
                }

                yield return null;
            }
        }

        /// <summary>啟動 Boss 區並打倒 Boss，等到結算畫面。</summary>
        protected static IEnumerator Win(bool parts)
        {
            Area(SectorType.Boss).Activate();
            yield return new WaitForSeconds(0.3f);
            BossController boss = LevelManager.Instance.Boss;
            if (parts)
            {
                foreach (BodyPart part in boss.Parts)
                {
                    CombatSystem.ApplyDamage(part, 9999);
                }

                yield return null;
            }

            CombatSystem.ApplyDamage(boss, 99999);
            yield return WaitState(GameState.Victory);
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}
#endif
