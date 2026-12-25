using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberInvasion
{
    /// <summary>
    /// 技能系統（FR-3.1、3.2、SDD §3.6），掛在 _Systems。
    /// 技能清單來自 Resources/SkillDatabase；解鎖狀態存在 SaveData.playerData.unlockedSkills（id → 等級），
    /// 重開遊戲後由存檔還原（TC-SKL-02）。
    /// 解鎖流程：檢查前置與核心 → ResourceSystem.Spend → 標記解鎖 → 存檔 → SkillsChanged（TC-SKL-01）。
    /// 啟用角色專屬戰鬥（HeroKits）時，技能清單改成目前角色的技能樹（HeroSkills），並退還舊技能花掉的核心與晶片。
    /// 進入關卡時確保玩家身上有 PlayerSkillController（施放 Q/E/R 與套用被動）。
    /// </summary>
    public class SkillSystem : MonoBehaviour
    {
        public const string DatabaseResource = "SkillDatabase";

        private readonly Dictionary<string, RuntimeSkillState> _states = new Dictionary<string, RuntimeSkillState>();
        private SkillDatabase _database;
        private SaveData _builtFrom;

        public static SkillSystem Instance { get; private set; }

        /// <summary>解鎖狀態改變時觸發（技能樹、玩家被動加成會重新整理）。</summary>
        public event Action SkillsChanged;

        /// <summary>目前可以用的技能：角色專屬戰鬥啟用時是目前角色的技能樹，否則是共用的技能。</summary>
        public IList<SkillNodeData> Nodes
        {
            get { return HeroKits.Active ? HeroSkills.NodesOf(HeroKits.Hero) : Shared; }
        }

        /// <summary>所有技能，包含其他角色的。</summary>
        private IList<SkillNodeData> Everything
        {
            get { return HeroKits.Active ? HeroSkills.AllNodes : Shared; }
        }

        private IList<SkillNodeData> Shared
        {
            get
            {
                if (_database == null || _database.skills == null)
                {
                    return new SkillNodeData[0];
                }

                return _database.skills;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _database = Resources.Load<SkillDatabase>(DatabaseResource);
            if (_database == null)
            {
                Debug.LogWarning("找不到 Resources/SkillDatabase：請執行選單 CyberInvasion/4 建立 M3 內容。");
            }

            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }

        public SkillNodeData GetNode(string id)
        {
            if (HeroKits.Active)
            {
                return HeroSkills.Node(id);
            }

            return _database != null ? _database.Find(id) : null;
        }

        /// <summary>解鎖的技能總數，四名角色合計。</summary>
        public int UnlockedCount
        {
            get
            {
                EnsureStates();
                int count = 0;
                foreach (RuntimeSkillState state in _states.Values)
                {
                    count += state.Unlocked ? 1 : 0;
                }

                return count;
            }
        }

        public RuntimeSkillState GetState(string id)
        {
            EnsureStates();
            RuntimeSkillState state;
            return _states.TryGetValue(id, out state) ? state : null;
        }

        public bool IsUnlocked(string id)
        {
            return GetLevel(id) > 0;
        }

        public int GetLevel(string id)
        {
            RuntimeSkillState state = GetState(id);
            return state != null ? state.Level : 0;
        }

        public UnlockCheck CheckUnlock(string id)
        {
            int cores = ResourceSystem.Instance != null ? ResourceSystem.Instance.EnergyCores : 0;
            return SkillRules.CanUnlock(GetNode(id), IsUnlocked, cores);
        }

        public bool TryUnlock(string id)
        {
            UnlockCheck result;
            return TryUnlock(id, out result);
        }

        public bool TryUnlock(string id, out UnlockCheck result)
        {
            SkillNodeData node = GetNode(id);
            result = CheckUnlock(id);
            if (result != UnlockCheck.Ok)
            {
                Debug.Log("[Skill] 無法解鎖 " + id + "：" + SkillRules.Describe(result, node));
                return false;
            }

            if (ResourceSystem.Instance == null || !ResourceSystem.Instance.Spend(node.cost))
            {
                result = UnlockCheck.NotEnoughCores;
                return false;
            }

            SaveSystem save = SaveSystem.Instance;
            if (save != null && save.Data != null)
            {
                save.Data.playerData.unlockedSkills[id] = 1;
            }

            EnsureStates();
            RuntimeSkillState state;
            if (_states.TryGetValue(id, out state))
            {
                state.Level = 1;
            }

            Debug.Log("[Skill] 解鎖「" + node.displayName + "」，花費 " + node.cost + " 核心");
            if (save != null)
            {
                save.Save();
            }

            Notify();
            return true;
        }

        public UpgradeCheck CheckUpgrade(string id)
        {
            int chips = ResourceSystem.Instance != null ? ResourceSystem.Instance.CyberChips : 0;
            return SkillRules.CanUpgrade(GetNode(id), GetLevel(id), chips);
        }

        /// <summary>用賽博晶片升一級：扣晶片 → 記錄等級 → 存檔 → 通知（FR-3.5、FR-6.5）。</summary>
        public bool TryUpgrade(string id, out UpgradeCheck result)
        {
            result = CheckUpgrade(id);
            if (result != UpgradeCheck.Ok)
            {
                return false;
            }

            SkillNodeData node = GetNode(id);
            RuntimeSkillState state = GetState(id);
            int cost = SkillRules.UpgradeCost(node, state.Level);
            if (!ResourceSystem.Instance.SpendChips(cost))
            {
                result = UpgradeCheck.NotEnoughChips;
                return false;
            }

            state.Level++;
            SaveSystem save = SaveSystem.Instance;
            if (save != null && save.Data != null)
            {
                save.Data.playerData.unlockedSkills[id] = state.Level;
                save.Save();
            }

            Debug.Log("[Skill] 「" + node.displayName + "」升到 Lv" + state.Level + "，花費 " + cost + " 晶片");
            Notify();
            return true;
        }

        /// <summary>存檔重新讀取或重設後呼叫，重建執行期狀態。</summary>
        public void Reload()
        {
            _builtFrom = null;
            EnsureStates();
            Notify();
        }

        /// <summary>換角色後呼叫：畫面上的技能與可強化數量跟著更新。</summary>
        public void Refresh()
        {
            Notify();
        }

        /// <summary>重置一名角色的技能樹，全額退還核心與晶片（FR-12.3）。沒有可以重置的技能時回傳 false。</summary>
        public bool ResetHero(Hero hero, out int cores, out int chips)
        {
            return GiveBack(id =>
            {
                HeroSkill skill = HeroSkills.Find(id);
                return skill != null && hero != null && skill.HeroId == hero.Id;
            }, HeroSkills.Node, out cores, out chips);
        }

        /// <summary>舊的共用技能不再使用：第一次載入時把花掉的核心與晶片全部退還。</summary>
        private void RefundOld()
        {
            int cores;
            int chips;
            if (HeroKits.Active && _database != null && GiveBack(HeroSkills.IsOld, _database.Find, out cores, out chips))
            {
                Debug.Log("[Skill] 退還舊技能：核心 " + cores + "、晶片 " + chips);
            }
        }

        private bool GiveBack(Func<string, bool> match, Func<string, SkillNodeData> find, out int cores, out int chips)
        {
            cores = 0;
            chips = 0;
            SaveSystem save = SaveSystem.Instance;
            ResourceSystem resources = ResourceSystem.Instance;
            if (save == null || save.Data == null || resources == null || !HeroSkills.Refund(save.Data, match, find, out cores, out chips))
            {
                return false;
            }

            if (cores > 0)
            {
                resources.GrantCores(cores);
            }

            resources.GrantChips(chips);
            save.Save();
            Reload();
            return true;
        }

        private void EnsureStates()
        {
            SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (_builtFrom == data && _states.Count == Everything.Count)
            {
                return;
            }

            _builtFrom = data;
            _states.Clear();
            foreach (SkillNodeData node in Everything)
            {
                if (node == null)
                {
                    continue;
                }

                int level = 0;
                if (data != null && data.playerData.unlockedSkills != null)
                {
                    data.playerData.unlockedSkills.TryGetValue(node.id, out level);
                }

                _states[node.id] = new RuntimeSkillState(node, Mathf.Max(0, level));
            }
        }

        private void Notify()
        {
            if (SkillsChanged != null)
            {
                SkillsChanged();
            }
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Instance != null)
            {
                Instance.RefundOld();
            }

            PlayerController player = PlayerController.Instance;
            if (player != null && player.GetComponent<PlayerSkillController>() == null)
            {
                player.gameObject.AddComponent<PlayerSkillController>();
            }
        }
    }
}
