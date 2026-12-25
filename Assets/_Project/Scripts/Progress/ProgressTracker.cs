using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// 記錄擊敗數與成就（FR-9.7、9.8），並顯示解鎖提示（關卡裡在左下角，選單在上方）。遊戲啟動時自動建立並跨場景保留。
    /// 擊敗數不受「失敗時不保留資源」影響；在關卡結束、技能解鎖與離開遊戲時跟著存檔寫入。
    /// </summary>
    public class ProgressTracker : MonoBehaviour
    {
        private const float ToastSeconds = 3.2f;

        private static ProgressTracker _instance;

        private readonly Queue<Achievement> _queue = new Queue<Achievement>();
        private CanvasGroup _group;
        private RectTransform _panel;
        private TMP_Text _name;
        private TMP_Text _description;
        private TMP_Text _label;
        private LevelManager _level;
        private SkillSystem _skills;
        private float _left;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (_instance == null)
            {
                var go = new GameObject("ProgressTracker");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<ProgressTracker>();
            }
        }

        private static SaveData Data
        {
            get { return SaveSystem.Instance != null ? SaveSystem.Instance.Data : null; }
        }

        private void Awake()
        {
            var canvas = new GameObject("AchievementToast", typeof(RectTransform));
            canvas.transform.SetParent(transform, false);
            _group = UiKit.CreateCanvas(canvas, 95);
            _group.alpha = 0f;
            ToastLayout(canvas.transform);
            _panel = (RectTransform)canvas.transform.Find("Panel");
            _name = canvas.transform.Find("Panel/Name").GetComponent<TMP_Text>();
            _description = canvas.transform.Find("Panel/Description").GetComponent<TMP_Text>();
            _label = canvas.transform.Find("Panel/Label").GetComponent<TMP_Text>();
        }

        private static void ToastLayout(Transform ui)
        {
            Transform panel = UiKit.Panel(ui, "Panel", UiKit.BL, 24f, 24f, 500f, 108f, "#0A1228F2", "#FFD24ACC");
            UiKit.Pic(panel, "Icon", "ic_trophy", UiKit.ML, 22f, 0f, 68f, 68f, "#FFD24AFF");
            UiKit.Txt(panel, "Label", "成就解鎖", 19f, UiKit.ML, 110f, 33f, 360f, 26f, "L", "#FFD24AFF");
            UiKit.Txt(panel, "Name", "第一個錯誤", 30f, UiKit.ML, 110f, 4f, 370f, 40f, "LB", "#EAF4FFFF");
            UiKit.Txt(panel, "Description", "擊敗第一隻怪物", 20f, UiKit.ML, 110f, -30f, 370f, 30f, "L", "#9DB0D6FF");
        }

        private void OnEnable()
        {
            CombatSystem.DamageApplied += HandleDamage;
            SceneManager.sceneLoaded += HandleScene;
        }

        private void OnDisable()
        {
            CombatSystem.DamageApplied -= HandleDamage;
            SceneManager.sceneLoaded -= HandleScene;
        }

        private void Start()
        {
            _skills = SkillSystem.Instance;
            if (_skills != null)
            {
                _skills.SkillsChanged += HandleSkills;
            }

            Watch();
        }

        private void OnDestroy()
        {
            if (_skills != null)
            {
                _skills.SkillsChanged -= HandleSkills;
            }

            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void HandleScene(Scene scene, LoadSceneMode mode)
        {
            Watch();
        }

        private void Watch()
        {
            if (_level != null)
            {
                _level.LevelEnded -= HandleLevelEnded;
            }

            _level = LevelManager.Instance;
            if (_level != null)
            {
                _level.LevelEnded += HandleLevelEnded;
            }

            PlaceToast();
            if (Reward() && SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Save(); // 舊存檔補發
            }
        }

        private static bool RewardEnabled
        {
            get { return Extras.AchievementChips && Extras.Active; }
        }

        /// <summary>發放還沒領的成就晶片；直接進持有數，失敗的那一場也保留。</summary>
        private static bool Reward()
        {
            if (!RewardEnabled || ResourceSystem.Instance == null)
            {
                return false;
            }

            int chips = Achievements.ClaimRewards(Data);
            ResourceSystem.Instance.GrantChips(chips);
            return chips > 0;
        }

        /// <summary>選單的左下角是「技能樹」按鈕與劇情文字，提示改放上方，才不會蓋住。</summary>
        private void PlaceToast()
        {
            bool inLevel = _level != null;
            Vector2 anchor = inLevel ? UiKit.BL : UiKit.TC;
            _panel.anchorMin = anchor;
            _panel.anchorMax = anchor;
            _panel.pivot = anchor;
            _panel.anchoredPosition = inLevel ? new Vector2(24f, 24f) : new Vector2(115f, -14f);
        }

        // ---------------- 事件 ----------------

        /// <summary>這一擊是否打倒了怪物或 Boss；回傳牠的 id，沒有則為空字串。</summary>
        internal static string KilledId(IDamageable target)
        {
            var enemy = target as EnemyBase;
            if (enemy != null)
            {
                return enemy.IsAlive || enemy.Data == null ? string.Empty : enemy.Data.id;
            }

            var part = target as BodyPart;
            BossController boss = part != null ? part.Boss : target as BossController;
            return boss == null || boss.IsAlive || boss.Data == null ? string.Empty : boss.Data.id;
        }

        private void HandleDamage(IDamageable target, int amount)
        {
            string id = KilledId(target);
            if (id.Length > 0 && LevelManager.Instance != null && Bestiary.Record(Data, id))
            {
                Check(null);
            }
        }

        private void HandleLevelEnded(LevelResult result)
        {
            Check(result);
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Save(); // 失敗時也要留下擊敗數
            }
        }

        private void HandleSkills()
        {
            if (Check(null) && SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Save();
            }
        }

        private bool Check(LevelResult result)
        {
            List<Achievement> unlocked = Achievements.Evaluate(Data, result);
            foreach (Achievement item in unlocked)
            {
                _queue.Enqueue(item);
            }

            Reward();
            return unlocked.Count > 0;
        }

        // ---------------- 提示 ----------------

        /// <summary>暫停畫面的下方是操作說明，角色技能樹的上方是四個角色分頁，這時先不顯示成就提示。</summary>
        internal static bool ToastHeld
        {
            get
            {
                GameStateManager states = GameStateManager.Instance;
                return states != null && (states.State == GameState.Pause || states.State == GameState.SkillTree && HeroKits.Active);
            }
        }

        private void Update()
        {
            if (ToastHeld)
            {
                _group.alpha = 0f; // 會蓋住畫面上的東西時先收起來，離開後再接著顯示
                return;
            }

            _left = Mathf.Max(0f, _left - Time.unscaledDeltaTime);
            _group.alpha = LevelOverlayUI.Alpha(_left, ToastSeconds);
            if (_left > 0f || _queue.Count == 0)
            {
                return;
            }

            Achievement item = _queue.Dequeue();
            TMP_FontAsset font = UiKit.SceneFont();
            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            {
                if (font != null)
                {
                    text.font = font;
                }
            }

            _label.text = RewardEnabled ? "成就解鎖　晶片 +" + Achievements.RewardChips : "成就解鎖";
            _name.text = item.Name;
            _description.text = item.Description;
            _left = ToastSeconds;
            AudioManager.PlaySfx(Sfx.Achievement);
        }
    }
}
