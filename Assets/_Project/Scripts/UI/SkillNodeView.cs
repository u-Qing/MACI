using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberInvasion
{
    /// <summary>技能樹的一個節點：名稱、說明、花費、狀態與解鎖按鈕。由 SkillTreeUI 複製樣板建立。</summary>
    public class SkillNodeView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button unlockButton;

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

        public void Refresh(bool unlocked, UnlockCheck check)
        {
            if (Node == null)
            {
                return;
            }

            string kind = Node.type == SkillType.Active ? "主動 " + SkillNodeData.SlotKey(Node.slot) : "被動";
            if (nameText != null)
            {
                nameText.text = Node.displayName + "　<size=70%><color=#7FE9FF>" + kind + "</color></size>";
            }

            if (descriptionText != null)
            {
                string cooldown = Node.type == SkillType.Active ? "　冷卻 " + Node.cooldown.ToString("0.#") + " 秒" : string.Empty;
                descriptionText.text = Node.description + cooldown;
            }

            if (statusText != null)
            {
                statusText.text = unlocked ? "<color=#7CFF9A>已解鎖</color>" :
                    (check == UnlockCheck.Ok ? "花費 " + Node.cost + " 核心" :
                        "<color=#FF8A8A>" + SkillRules.Describe(check, Node) + "</color>");
            }

            if (background != null)
            {
                background.color = unlocked ? new Color(0.06f, 0.22f, 0.2f, 0.95f) : new Color(0.06f, 0.1f, 0.2f, 0.95f);
            }

            if (unlockButton != null)
            {
                unlockButton.gameObject.SetActive(!unlocked);
                unlockButton.interactable = check == UnlockCheck.Ok;
            }
        }
    }
}
