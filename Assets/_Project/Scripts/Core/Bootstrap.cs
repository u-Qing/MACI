using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 遊戲啟動時（任何場景載入前）建立跨場景系統 _Systems，並開始記錄錯誤。
    /// 從任何場景直接按 Play 都能運作。
    /// </summary>
    public static class Bootstrap
    {
        public const string SystemsResourcePath = "_Systems";

        public static GameObject Systems { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            ErrorLogger.Initialize();

            if (Systems != null)
            {
                return;
            }

            GameObject prefab = Resources.Load<GameObject>(SystemsResourcePath);
            GameObject instance;
            if (prefab != null)
            {
                instance = Object.Instantiate(prefab);
            }
            else
            {
                Debug.LogWarning("找不到 Resources/_Systems.prefab，改用程式建立。請執行選單 CyberInvasion/1 專案設定。");
                instance = new GameObject();
            }

            instance.name = "_Systems";

            // prefab 少了必要元件時補上（之後的任務在 prefab 上加 RankSystem 等系統）
            EnsureComponent<InputHandler>(instance);
            EnsureComponent<GameStateManager>(instance);
            EnsureComponent<DebugTools>(instance);
            EnsureComponent<SaveSystem>(instance);
            EnsureComponent<ResourceSystem>(instance);
            EnsureComponent<SkillSystem>(instance);
            EnsureComponent<RankSystem>(instance);
            EnsureComponent<SceneLoader>(instance);
            EnsureComponent<AmbienceMix>(instance);

            Object.DontDestroyOnLoad(instance);
            Systems = instance;
        }

        private static void EnsureComponent<T>(GameObject target) where T : Component
        {
            if (target.GetComponent<T>() == null)
            {
                target.AddComponent<T>();
            }
        }
    }
}
