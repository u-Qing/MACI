using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>技能樹的一個節點：名稱、說明、等級、花費與解鎖／升級按鈕。由 SkillTreeUI 複製樣板建立。</summary>
    public class SkillNodeView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Image outline;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button unlockButton;

        private TMP_Text _buttonLabel;

        public SkillNodeData Node { get; private set; }

        public Button UnlockButton
        {
            get { return unlockButton; }
        }

        public void Bind(SkillNodeData node, Action<SkillNodeData> onUnlock)
        {
            Node = node;
            if (unlockButton != null)
            {
                unlockButton.onClick.RemoveAllListeners();
                unlockButton.onClick.AddListener(() =>
                {
                    if (onUnlock != null)
                    {
                        onUnlock(node);
                    }
                });
            }
        }

        /// <param name="level">0 = 未解鎖，1–3 = 等級。</param>
        public void Refresh(int level, UnlockCheck unlock, UpgradeCheck upgrade)
        {
            if (Node == null)
            {
                return;
            }

            bool unlocked = level > 0;
            int max = SkillRules.MaxLevel(Node);
            string kind = Node.type == SkillType.Active ? "主動 " + SkillNodeData.SlotKey(Node.slot) : "被動";
            if (nameText != null)
            {
                nameText.text = Node.displayName + "\n<size=65%><color=#7FE9FF>" + kind + "</color>" +
                                (unlocked ? "　<color=#FFD84A>Lv" + level + "/" + max + "</color>" : string.Empty) + "</size>";
            }

            if (descriptionText != null)
            {
                // 已解鎖就顯示目前等級的數值，還能升級時再顯示下一級
                string text = unlocked ? SkillLevels.Describe(Node, level) : Node.description;
                if (unlocked && level < max)
                {
                    text += "\n<color=#8A93AE>下一級：" + SkillLevels.Describe(Node, level + 1) + "</color>";
                }

                descriptionText.text = text;
            }

            if (statusText != null)
            {
                statusText.text = StatusText(level, unlock, upgrade);
            }

            if (background != null)
            {
                background.color = unlocked ? new Color(0.06f, 0.22f, 0.2f, 0.95f) : new Color(0.06f, 0.1f, 0.2f, 0.95f);
            }

            if (outline != null)
            {
                // 滿級金色、已解鎖綠色、可解鎖青色、條件不足灰色
                outline.color = level >= max ? new Color(1f, 0.82f, 0.29f, 1f)
                    : unlocked ? new Color(0.34f, 1f, 0.6f, 0.85f)
                    : unlock == UnlockCheck.Ok ? new Color(0.24f, 0.92f, 1f, 1f) : new Color(0.45f, 0.52f, 0.68f, 0.5f);
            }

            if (unlockButton != null)
            {
                unlockButton.gameObject.SetActive(level < max);
                unlockButton.interactable = unlocked ? upgrade == UpgradeCheck.Ok : unlock == UnlockCheck.Ok;
                if (_buttonLabel == null)
                {
                    _buttonLabel = unlockButton.GetComponentInChildren<TMP_Text>(true);
                }

                if (_buttonLabel != null)
                {
                    _buttonLabel.text = unlocked ? "升級" : "解鎖";
                }
            }
        }

        private string StatusText(int level, UnlockCheck unlock, UpgradeCheck upgrade)
        {
            if (level <= 0)
            {
                return unlock == UnlockCheck.Ok ? "花費 " + Node.cost + " 核心"
                    : "<color=#FF8A8A>" + SkillRules.Describe(unlock, Node) + "</color>";
            }

            if (upgrade == UpgradeCheck.MaxLevel)
            {
                return "<color=#7CFF9A>已滿級</color>";
            }

            string cost = "升級 " + SkillRules.UpgradeCost(Node, level) + " 晶片";
            return upgrade == UpgradeCheck.Ok ? cost : "<color=#FF8A8A>" + cost + "</color>";
        }
    }
}
