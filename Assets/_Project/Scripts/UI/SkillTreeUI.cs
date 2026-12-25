using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 技能樹畫面（FR-3.1、3.4、SDD §3.13），在關卡選擇場景中開啟。開啟期間 GameState = SkillTree。
    /// 角色專屬戰鬥（HeroKits）啟用時改用 HeroSkillTree 的四分頁畫面，這裡只負責開關與狀態。
    /// 解鎖：SkillSystem.TryUnlock → 扣核心、存檔、刷新畫面（TC-SKL-01）；核心不足時顯示原因、不扣核心（TC-SKL-01）。
    /// </summary>
    public class SkillTreeUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform listRoot;
        [SerializeField] private SkillNodeView nodeTemplate;
        [SerializeField] private TMP_Text coreText;
        [SerializeField] private TMP_Text chipText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button closeButton;

        private readonly List<SkillNodeView> _views = new List<SkillNodeView>();
        private SkillSystem _subscribed;
        private HeroSkillTree _heroes;

        public bool IsOpen
        {
            get { return panel != null && panel.activeSelf || HeroesOpen; }
        }

        private bool HeroesOpen
        {
            get { return _heroes != null && _heroes.gameObject.activeSelf; }
        }

        /// <summary>角色技能樹；沒有開過或沒有啟用時為 null。</summary>
        internal HeroSkillTree Heroes
        {
            get { return _heroes; }
        }

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }

            if (nodeTemplate != null)
            {
                nodeTemplate.gameObject.SetActive(false);
            }

            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Open()
        {
            if (panel == null)
            {
                return;
            }

            if (HeroKits.Active)
            {
                if (_heroes == null)
                {
                    _heroes = HeroSkillTree.Create(this, panel.transform.parent);
                }

                _heroes.Open();
                Subscribe();
                if (GameStateManager.Instance != null)
                {
                    GameStateManager.Instance.SetState(GameState.SkillTree);
                }

                return;
            }

            panel.SetActive(true);
            Subscribe();
            Build();
            ShowMessage(SkillSystem.Instance == null ? "沒有 SkillSystem：請從 _Systems 啟動（Bootstrap）" : "核心解鎖技能，晶片提升等級；下排進階節點要先解鎖上排");
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.SetState(GameState.SkillTree);
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            if (_heroes != null)
            {
                _heroes.Hide();
            }

            panel.SetActive(false);
            Unsubscribe();
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.SetState(GameState.LevelSelect);
            }
        }

        public void Unlock(SkillNodeData node)
        {
            SkillSystem skills = SkillSystem.Instance;
            if (skills == null || node == null)
            {
                return;
            }

            UnlockCheck result;
            if (skills.TryUnlock(node.id, out result))
            {
                ShowMessage("已解鎖「" + node.displayName + "」，剩餘核心 " + CurrentCores());
            }
            else
            {
                AudioManager.PlaySfx(Sfx.Denied);
                ShowMessage(SkillRules.Describe(result, node));
            }

            RefreshAll();
        }

        /// <summary>按鈕：未解鎖就解鎖，已解鎖就升級（FR-3.5）。</summary>
        private void Press(SkillNodeData node)
        {
            SkillSystem skills = SkillSystem.Instance;
            if (skills == null || node == null)
            {
                return;
            }

            if (!skills.IsUnlocked(node.id))
            {
                Unlock(node);
                return;
            }

            UpgradeCheck result;
            if (skills.TryUpgrade(node.id, out result))
            {
                int level = skills.GetLevel(node.id);
                AudioManager.PlaySfx(Sfx.SkillUnlock);
                ShowMessage("「" + node.displayName + "」升到 Lv" + level + "：" + SkillLevels.Describe(node, level));
            }
            else
            {
                AudioManager.PlaySfx(Sfx.Denied);
                ShowMessage(result == UpgradeCheck.MaxLevel ? "已經是最高等級" : "晶片不足：破壞 Boss 部位、提高關卡評級可以獲得");
            }

            RefreshAll();
        }

        private void Build()
        {
            foreach (SkillNodeView view in _views)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            _views.Clear();
            SkillSystem skills = SkillSystem.Instance;
            if (skills != null && nodeTemplate != null && listRoot != null)
            {
                foreach (SkillNodeData node in skills.Nodes)
                {
                    if (node == null)
                    {
                        continue;
                    }

                    SkillNodeView view = Instantiate(nodeTemplate, listRoot);
                    view.name = "Node_" + node.id;
                    view.gameObject.SetActive(true);
                    view.Bind(node, Press);
                    _views.Add(view);
                }
            }

            RefreshAll();
        }

        private void RefreshAll()
        {
            if (HeroesOpen)
            {
                _heroes.Refresh();
                return;
            }

            SkillSystem skills = SkillSystem.Instance;
            foreach (SkillNodeView view in _views)
            {
                if (view == null || view.Node == null || skills == null)
                {
                    continue;
                }

                string id = view.Node.id;
                view.Refresh(skills.GetLevel(id), skills.CheckUnlock(id), skills.CheckUpgrade(id));
            }

            if (coreText != null)
            {
                coreText.text = "高能核心 " + CurrentCores();
            }

            if (chipText != null)
            {
                chipText.text = "賽博晶片 " + (ResourceSystem.Instance != null ? ResourceSystem.Instance.CyberChips : 0);
            }
        }

        private void HandleResources(int held, int run)
        {
            if (IsOpen)
            {
                RefreshAll();
            }
        }

        private void Subscribe()
        {
            SkillSystem skills = SkillSystem.Instance;
            if (skills == null || _subscribed == skills)
            {
                return;
            }

            skills.SkillsChanged += RefreshAll;
            _subscribed = skills;
            if (ResourceSystem.Instance != null)
            {
                ResourceSystem.Instance.CoresChanged += HandleResources; // 核心或晶片變動時，可解鎖的狀態跟著更新
            }
        }

        private void Unsubscribe()
        {
            if (_subscribed != null)
            {
                _subscribed.SkillsChanged -= RefreshAll;
                if (ResourceSystem.Instance != null)
                {
                    ResourceSystem.Instance.CoresChanged -= HandleResources;
                }

                _subscribed = null;
            }
        }

        private void ShowMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message;
            }
        }

        private static int CurrentCores()
        {
            return ResourceSystem.Instance != null ? ResourceSystem.Instance.EnergyCores : 0;
        }
    }
}
