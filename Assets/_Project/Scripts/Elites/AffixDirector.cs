using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// 每一波最多讓一隻小怪帶詞綴（FR-13.3）。只在通關過的關卡，競技場與 Boss 區不出現。
    /// 每次進關自動建立，不用改場景；看波次開始後場上的怪物，不改出怪的程式。
    /// </summary>
    public sealed class AffixDirector : MonoBehaviour
    {
        private const int DailyStream = 11; // 和每日挑戰其他亂數分開

        private readonly List<string> _ids = new List<string>();
        private Func<int, int> _random;
        private Sector _sector;
        private int _wave;
        private bool _waiting;

        /// <summary>指定後每次都抽到同樣的結果（測試用）；null 為隨機。</summary>
        public static int? Seed { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Seed = null;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (LevelManager.Instance == null || !CombatExtras.AffixesActive)
            {
                return;
            }

            var go = new GameObject("[AffixDirector]");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<AffixDirector>();
        }

        private void Start()
        {
            LevelData level = LevelManager.Instance != null ? LevelManager.Instance.Level : null;
            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (level == null || save == null || ArenaMode.Active || !save.HasCleared(level.levelId))
            {
                enabled = false; // 第一次通關前照原本的怪物，驗收案例不受影響
                return;
            }

            if (Seed.HasValue)
            {
                var random = new System.Random(Seed.Value);
                _random = max => random.Next(max);
            }
            else
            {
                _random = DailyChallenge.Active ? DailyChallenge.Random(DailyStream) : max => UnityEngine.Random.Range(0, max);
            }
        }

        private void Update()
        {
            LevelManager manager = LevelManager.Instance;
            Sector sector = manager != null && !manager.Ended ? manager.CurrentSector : null;
            if (sector == null || sector.Type == SectorType.Boss)
            {
                return;
            }

            if (sector != _sector || sector.CurrentWave != _wave)
            {
                _sector = sector;
                _wave = sector.CurrentWave;
                _waiting = !sector.InGuardianWave;
            }

            if (!_waiting || sector.AliveCount == 0)
            {
                return;
            }

            _waiting = false;
            Choose(sector);
        }

        private void Choose(Sector sector)
        {
            _ids.Clear();
            foreach (EnemyBase enemy in sector.Enemies)
            {
                _ids.Add(enemy != null && enemy.Data != null ? enemy.Data.id : string.Empty);
            }

            int index;
            AffixKind affix;
            if (AffixRules.Pick(_ids, KindOf, _random, out index, out affix))
            {
                EliteAffix.Add(sector.Enemies[index], affix);
                Debug.Log("[Affix] " + _ids[index] + " 帶詞綴 " + affix);
            }
        }

        private static string KindOf(string id)
        {
            BestiaryEntry entry = Bestiary.Find(id);
            return entry != null ? entry.Kind : null;
        }
    }
}
