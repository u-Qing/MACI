using UnityEngine;

namespace CyberInvasion
{
    /// <summary>開發版除錯鍵：F5 賽博晶片 +10（TC-SKL-03）。F1–F4、F9、F10 見 DebugTools 與 PerfMonitor。</summary>
    public class P2Hotkeys : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (Debug.isDebugBuild && Bootstrap.Systems != null && Bootstrap.Systems.GetComponent<P2Hotkeys>() == null)
            {
                Bootstrap.Systems.AddComponent<P2Hotkeys>();
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F5) && ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.GrantChips(10);
                if (SaveSystem.Instance != null)
                {
                    SaveSystem.Instance.Save();
                }

                NoticeUI.Show("除錯：晶片 +10", 1f);
            }
        }
    }
}
