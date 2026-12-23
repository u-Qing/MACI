using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 第一關的教學（FR-9.5）：先教移動、射擊、閃避、前進，再於第一次遇到時說明封鎖戰、核心與 Boss 部位。
    /// 只在第一關且沒有看過時出現；看完或通關第一關後就不再顯示。不暫停遊戲，也不限制操作。
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        public const string SeenKey = "tutorial";

        private readonly TutorialFlow _flow = new TutorialFlow();
        private Sector[] _sectors = new Sector[0];
        private BossController _boss;
        private bool _running;
        private bool _entered;
        private bool _coreShown;
        private bool _gateShown;
        private float _busy;

        /// <summary>第一關、沒看過、也沒通關過才需要教學。</summary>
        public static bool ShouldRun(LevelData level, SaveData save)
        {
            return level != null && level.levelNumber == 1 && save != null && !save.HasSeen(SeenKey) && !save.HasCleared(level.levelId);
        }

        private void Start()
        {
            LevelManager manager = LevelManager.Instance;
            SaveData save = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (manager == null || !ShouldRun(manager.Level, save))
            {
                enabled = false;
                return;
            }

            _running = true;
            _boss = manager.Boss;
            _sectors = new Sector[manager.Sectors.Count];
            for (int i = 0; i < _sectors.Length; i++)
            {
                _sectors[i] = manager.Sectors[i];
                _sectors[i].Activated += HandleActivated;
            }

            Invoke(nameof(ShowStep), 1.2f);
        }

        private void OnDestroy()
        {
            foreach (Sector sector in _sectors)
            {
                if (sector != null)
                {
                    sector.Activated -= HandleActivated;
                }
            }
        }

        private void ShowStep()
        {
            LevelOverlayUI overlay = LevelOverlayUI.Instance;
            if (overlay == null || _flow.Step == TutorialStep.Done)
            {
                return;
            }

            overlay.ShowHint(TutorialFlow.Icon(_flow.Step), TutorialFlow.Text(_flow.Step), (int)_flow.Step + 1 + " / 4", 600f);
        }

        private void HandleActivated(Sector sector)
        {
            _entered = true;
            if (sector.Type == SectorType.Lockdown && !_gateShown)
            {
                _gateShown = true;
                Tell("hint_gate", "閘門關上了，清光怪物才會打開", 5f);
            }
            else if (sector.Type == SectorType.Boss)
            {
                Tell("hint_part", "先打亮著的部位：打壞後 Boss 會停住，也不能再用那一招", 12f);
                Finish();
            }
        }

        private void Update()
        {
            PlayerController player = PlayerController.Instance;
            InputHandler input = InputHandler.Instance;
            if (!_running || player == null || input == null || Time.deltaTime <= 0f)
            {
                return;
            }

            bool wasBusy = _busy > 0f;
            _busy = Mathf.Max(0f, _busy - Time.deltaTime);
            if (wasBusy && _busy <= 0f)
            {
                ShowStep(); // 說明結束後接回還沒做完的步驟
            }

            bool changed = _flow.Tick(Time.deltaTime, input.Move.sqrMagnitude > 0.01f, input.FireHeld,
                player.StateName == "Dodge", _entered);
            if (changed)
            {
                if (_flow.Step == TutorialStep.Done)
                {
                    if (_busy <= 0f && LevelOverlayUI.Instance != null)
                    {
                        LevelOverlayUI.Instance.HideHint();
                    }
                }
                else if (_busy <= 0f)
                {
                    ShowStep();
                }

                AudioManager.PlaySfx(Sfx.Click);
            }

            ResourceSystem resources = ResourceSystem.Instance;
            if (!_coreShown && _flow.Step == TutorialStep.Done && _busy <= 0f && resources != null && resources.RunCores > 0)
            {
                _coreShown = true;
                Tell("hint_core", "撿到高能核心了，通關後可以到技能樹解鎖技能", 5f);
            }
        }

        private void Tell(string icon, string text, float seconds)
        {
            _busy = seconds;
            if (LevelOverlayUI.Instance != null)
            {
                LevelOverlayUI.Instance.ShowHint(icon, text, string.Empty, seconds);
            }
        }

        /// <summary>走到 Boss 區就算看完，下次不再顯示。</summary>
        private void Finish()
        {
            _running = false;
            SaveSystem save = SaveSystem.Instance;
            if (save != null && save.Data != null)
            {
                save.Data.MarkSeen(SeenKey);
                save.Save();
            }

            if (_boss != null)
            {
                _boss.OnPartBroken += HidePartHint;
            }
        }

        private void HidePartHint(BodyPart part)
        {
            _boss.OnPartBroken -= HidePartHint;
            if (LevelOverlayUI.Instance != null)
            {
                LevelOverlayUI.Instance.HideHint();
            }
        }
    }
}
