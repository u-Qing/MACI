using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>
    /// 技能樹畫面（FR-3.1、3.4、SDD §3.13），在關卡選擇場景中開啟。開啟期間 GameState = SkillTree。
    /// 解鎖：SkillSystem.TryUnlock → 扣核心、存檔、刷新畫面（TC-SKL-01）；核心不足時顯示原因、不扣核心（TC-SKL-01）。
    /// </summary>
    public class SkillTreeUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform listRoot;
        [SerializeField] private SkillNodeView nodeTemplate;
        [SerializeField] private TMP_Text coreText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button closeButton;

        private readonly List<SkillNodeView> _views = new List<SkillNodeView>();
        private SkillSystem _subscribed;

        public bool IsOpen
        {
            get { return panel != null && panel.activeSelf; }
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

            panel.SetActive(true);
            Subscribe();
            Build();
            ShowMessage(SkillSystem.Instance == null ? "沒有 SkillSystem：請從 _Systems 啟動（Bootstrap）" : "選擇要解鎖的技能");
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.SetState(GameState.SkillTree);
            }
        }

        public void Close()
        {
            if (panel == null || !panel.activeSelf)
            {
                return;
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
                ShowMessage(SkillRules.Describe(result, node));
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
                    view.Bind(node, Unlock);
                    _views.Add(view);
                }
            }

            RefreshAll();
        }

        private void RefreshAll()
        {
            SkillSystem skills = SkillSystem.Instance;
            foreach (SkillNodeView view in _views)
            {
                if (view == null || view.Node == null || skills == null)
                {
                    continue;
                }

                view.Refresh(skills.IsUnlocked(view.Node.id), skills.CheckUnlock(view.Node.id));
            }

            if (coreText != null)
            {
                coreText.text = "高能核心 " + CurrentCores();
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
        }

        private void Unsubscribe()
        {
            if (_subscribed != null)
            {
                _subscribed.SkillsChanged -= RefreshAll;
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
