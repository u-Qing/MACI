using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 物件從物件池取出時播放音效（子彈、死亡與部位破壞特效）。
    /// 物件池預先產生時會短暫啟用再停用，所以等到第一次 Update 才播放，預熱就不會出聲。
    /// </summary>
    [DefaultExecutionOrder(-50)] // 比 Projectile 先執行，貼身射擊也有聲音
    public class SfxOnSpawn : MonoBehaviour
    {
        [SerializeField] private Sfx sound = Sfx.Shoot;

        private bool _pending;

        /// <summary>有物件播放出現音效時觸發（PlayerVisual 用來做後座力與槍口閃光）。</summary>
        public static event System.Action<Sfx> Spawned;

        private void OnEnable()
        {
            _pending = true;
        }

        private void OnDisable()
        {
            _pending = false;
        }

        private void Update()
        {
            if (!_pending)
            {
                return;
            }

            _pending = false;
            if (sound != Sfx.Shoot || PlayerController.Instance == null || PlayerController.Instance.Kit == null)
            {
                AudioManager.PlaySfx(sound); // 角色專屬戰鬥的射擊聲由 PlayerKit 播放，一次射擊只有一聲
            }

            if (Spawned != null)
            {
                Spawned(sound);
            }
        }
    }
}
