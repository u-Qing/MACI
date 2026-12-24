using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// 每次進入有玩家的場景時自動加上：傷害數字、血條、震動、停頓、低血量警示（FR-9.1–9.4、9.12）；
    /// 正式關卡另外加上字卡、教學與修復包（FR-9.5、9.6、9.9），以及精準閃避、三選一強化、統計與連殺、威脅等級顯示（FR-10）。
    /// 不需要在場景或 Prefab 裡放任何東西。
    /// </summary>
    public static class LevelExtras
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (PlayerController.Instance == null)
            {
                return; // 主選單、關卡選擇
            }

            var root = new GameObject("[LevelExtras]");
            SceneManager.MoveGameObjectToScene(root, scene); // 跟著關卡場景一起銷毀
            root.AddComponent<TimeFx>();
            root.AddComponent<FeelDirector>();
            root.AddComponent<DamageNumbers>();
            root.AddComponent<EnemyHealthBars>();
            root.AddComponent<LowHpAlert>();
            HeroSkin.DressHud();

            Camera view = Camera.main;
            if (view != null && view.GetComponent<CameraShake>() == null)
            {
                view.gameObject.AddComponent<CameraShake>();
            }

            if (LevelManager.Instance != null)
            {
                root.AddComponent<LevelOverlayUI>();
                root.AddComponent<TutorialDirector>();
                root.AddComponent<RepairDirector>();
                root.AddComponent<PerfectDodge>();
                root.AddComponent<PerkPicker>();
                root.AddComponent<RunStats>();
                root.AddComponent<MissionTracker>();
                root.AddComponent<RunHud>();
                root.AddComponent<Blackout>();
            }
        }
    }
}
