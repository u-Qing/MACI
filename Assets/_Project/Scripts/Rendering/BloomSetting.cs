using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly] // 沒有場景引用這個組件，建置時仍要保留

namespace CyberInvasion
{
    /// <summary>
    /// 依 SaveData.settings.bloomEnabled 開關場景中的 Bloom（T26、SDD §3.13）。
    /// 放在獨立組件，主程式 CyberInvasion 不必參照 URP。遊戲啟動時自動建立，不需要放進場景。
    /// 只改執行期的 Volume 設定檔副本，不會改到 CyberVolumeProfile 資產。
    /// </summary>
    public class BloomSetting : MonoBehaviour
    {
        private static BloomSetting _instance;

        private bool _applied = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (_instance != null)
            {
                return;
            }

            var go = new GameObject("_BloomSetting");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BloomSetting>();
        }

        private static bool Wanted
        {
            get
            {
                SaveSystem save = SaveSystem.Instance;
                return save == null || save.Data == null || save.Data.settings == null || save.Data.settings.bloomEnabled;
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            Apply(Wanted);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Update()
        {
            bool wanted = Wanted;
            if (wanted != _applied)
            {
                Apply(wanted);
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Apply(Wanted);
        }

        private void Apply(bool enabled)
        {
            _applied = enabled;
#if UNITY_2022_2_OR_NEWER
            Volume[] volumes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
#else
            Volume[] volumes = FindObjectsOfType<Volume>();
#endif
            foreach (Volume volume in volumes)
            {
                if (volume.sharedProfile == null || (enabled && !volume.HasInstantiatedProfile()))
                {
                    continue; // 設定檔預設就是開啟，不需要建立副本
                }

                Bloom bloom;
                if (volume.profile.TryGet(out bloom))
                {
                    bloom.active = enabled;
                }
            }
        }
    }
}
