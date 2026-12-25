#if UNITY_EDITOR || CYBER_AUTOTEST
using System.Collections;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 角色專屬戰鬥量測（FR-12，只在編輯器與測試版）：四名角色在 Sandbox 各測一次遠攻、近戰、專屬技能與 Q／E／R，
    /// 再測技能樹的解鎖、重置與舊存檔退還。Play 中從選單執行，約 1.5 分鐘；自動測試計畫用 probe:Kit。
    /// </summary>
    public class KitProbe : ProbeBase
    {
        private const string Target = "overfit_phantom"; // HP 150，打一下不會死

        private bool _allowed;

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CyberInvasion/工具/角色專屬戰鬥量測（Play 中執行）")]
#endif
        public static void Run()
        {
            Launch<KitProbe>();
        }

        protected override string Prefix
        {
            get { return "[Kit]"; }
        }

        private void OnEnable()
        {
            _allowed = HeroKits.AllowInTests;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            HeroKits.AllowInTests = _allowed;
            HeroRoster.TestHero = null;
        }

        private static PlayerKit Kit
        {
            get { return Player.Kit; }
        }

        protected override IEnumerator Steps()
        {
            HeroKits.AllowInTests = false;
            yield return Sandbox();
            Check("TC-KIT-01", "自動測試預設不啟用角色專屬戰鬥", Player.Kit == null && SkillSystem.Instance.Nodes.Count == 12);

            HeroKits.AllowInTests = true;
            foreach (Hero hero in HeroRoster.All)
            {
                HeroRoster.TestHero = hero;
                yield return Sandbox();
                yield return CheckGun(hero);
                yield return CheckMelee(hero);
                yield return CheckExclusive(hero);
                yield return CheckSkills(hero);
                yield return CheckActs(hero);
            }

            HeroRoster.TestHero = null;
            yield return CheckTree();
            yield return CheckRefund();
        }

        /// <summary>等到場上沒有子彈與特效，並把玩家放回中間。</summary>
        private IEnumerator Clear()
        {
            Script.Release();
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                enemy.gameObject.SetActive(false);
            }

            yield return new WaitForSeconds(0.8f);
            Player.Teleport(Vector2.zero);
            Script.Aim = new Vector2(6f, 0f);
            yield return null;
        }

        private IEnumerator CheckGun(Hero hero)
        {
            yield return Clear();
            int expected = hero.Id == "breaker" ? 5 : hero.Id == "phantom" ? 2 : 1;
            Script.Fire = true;
            yield return new WaitForSeconds(0.12f);
            Script.Fire = false;
            int bullets = 0;
            foreach (Projectile bullet in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                bullets += bullet.IsFlying && bullet.gameObject.layer == GameLayers.PlayerBullet ? 1 : 0;
            }

            bool art = HeroSkin.Load(hero, "gun") != null && HeroSkin.Load(hero, "melee") != null && HeroSkin.Load(hero, "bullet") != null;
            Check("TC-KIT-02", hero.Name + "：一次射出 " + bullets + " 顆，武器圖片 " + (art ? "齊全" : "缺少"), bullets == expected && art);
        }

        private IEnumerator CheckMelee(Hero hero)
        {
            yield return Clear();
            EnemyBase enemy = Spawn(Prefab(Target), new Vector2(1.3f, 0f), true);
            yield return new WaitForSeconds(0.6f);
            int before = enemy.Hp;
            Script.Melee = true;
            Script.Fire = true; // 近戰時不能開槍
            yield return new WaitForSeconds(Kit.MeleeSeconds * 0.7f);
            string state = Player.StateName;
            Script.Melee = false;
            Script.Fire = false;
            yield return new WaitForSeconds(Kit.MeleeSeconds);
            int expected = Mathf.RoundToInt(Kit.Kit.Melee.Damage[0] * (hero.Id == "hunter" ? 2f : 1f));
            Check("TC-KIT-03", hero.Name + "：近戰一下造成 " + (before - enemy.Hp) + "（設定 " + expected + "），揮擊時狀態 " + state,
                before - enemy.Hp == expected && state != "Attack");
        }

        private IEnumerator CheckExclusive(Hero hero)
        {
            yield return Clear();
            EnemyBase enemy = Spawn(Prefab(Target), new Vector2(2.2f, 0f), true);
            yield return new WaitForSeconds(0.6f);
            int before = enemy.Hp;
            Script.Aim = enemy.Position;
            Script.Exclusive = true;
            yield return null;
            yield return null;
            Script.Exclusive = false;
            yield return new WaitForSeconds(0.45f);
            float moved = Player.transform.position.magnitude;
            bool effect;
            switch (hero.Id)
            {
                case "phantom":
                    effect = moved > 3f && Lure.Active;
                    break;
                case "breaker":
                    effect = before - enemy.Hp == 80;
                    break;
                case "hunter":
                    effect = FindObjectsByType<KitMark>(FindObjectsSortMode.None).Length == 1;
                    break;
                default:
                    effect = enemy.Affect().Speed < 0.7f && enemy.Affect().Taken > 1.1f;
                    break;
            }

            Check("TC-KIT-04", hero.Name + "：專屬技能「" + Kit.Info.SkillName + "」有效果，冷卻剩 " + Kit.ExclusiveLeft.ToString("0.0") + " 秒",
                effect && Kit.ExclusiveUses == 1 && Kit.ExclusiveLeft > Kit.Info.Cooldown - 3f);
        }

        private IEnumerator CheckSkills(Hero hero)
        {
            var skills = Player.GetComponent<PlayerSkillController>();
            skills.DebugUnlockAll = true;
            for (int slot = 0; slot < 3; slot++)
            {
                yield return Clear();
                EnemyBase enemy = Spawn(Prefab(Target), new Vector2(1.6f, 0f), true);
                yield return new WaitForSeconds(0.6f);
                int before = enemy.Hp;
                bool cast = skills.TryCast(slot);
                if (hero.Id == "hunter" && slot == 0)
                {
                    Script.Fire = true; // 穿甲彈要開一槍
                    yield return new WaitForSeconds(0.15f);
                    Script.Fire = false;
                }

                yield return new WaitForSeconds(1f);
                bool hurts = slot == 0 || hero.Id == "hunter" && slot == 1;
                int dealt = before - (enemy != null ? enemy.Hp : 0);
                Check("TC-KIT-05", hero.Name + " " + SkillNodeData.SlotKey(slot) + "：施放 " + cast + "，造成 " + dealt + " 傷害",
                    cast && skills.CooldownRemaining(slot) > 0f && (!hurts || dealt > 0));
            }

            skills.DebugUnlockAll = false;
        }

        /// <summary>動作總圖：每個狀態顯示的圖要對（圖的名稱是「動作_格_方向」）。</summary>
        private IEnumerator CheckActs(Hero hero)
        {
            yield return Clear();
            yield return new WaitForSeconds(2f); // 等槍收起來
            string idle = Shown();
            Script.Aim = new Vector2(0f, 6f);
            yield return new WaitForSeconds(0.1f);
            string up = Shown();
            Script.Aim = new Vector2(6f, 0f);
            Script.Fire = true;
            yield return new WaitForSeconds(0.1f);
            string shoot = Shown();
            Script.Fire = false;
            yield return new WaitForSeconds(0.3f);
            Script.Melee = true;
            yield return new WaitForSeconds(0.1f);
            string melee = Shown();
            Script.Melee = false;
            yield return new WaitForSeconds(Kit.MeleeSeconds + 0.1f);
            var skills = Player.GetComponent<PlayerSkillController>();
            skills.DebugUnlockAll = true;
            bool cast = skills.TryCast(0);
            yield return new WaitForSeconds(0.1f);
            string skill = Shown();
            skills.DebugUnlockAll = false;
            bool right = idle.StartsWith("Idle") && idle.EndsWith("_side") && up.StartsWith("Idle") && up.EndsWith("_front") &&
                         (shoot.StartsWith("Shoot") || shoot.StartsWith("Special")) && melee.StartsWith("Melee") && cast && skill.StartsWith("SkillQ");
            Check("TC-KIT-09", hero.Name + "：動作圖 " + idle + "、" + up + "、" + shoot + "、" + melee + "、" + skill, right);
        }

        private string Shown()
        {
            SpriteRenderer body = Player.BodyRenderer;
            return body != null && body.sprite != null ? body.sprite.name : "";
        }

        // ---------------- 技能樹 ----------------

        private IEnumerator CheckTree()
        {
            TestSave.Reset();
            ResourceSystem.Instance.GrantCores(100);
            yield return Go(GameStateManager.LevelSelectScene);
            SkillTreeUI tree = FindAnyObjectByType<SkillTreeUI>();
            FindAnyObjectByType<LevelSelectUI>().OpenSkillTree();
            yield return new WaitForSecondsRealtime(0.3f);
            SkillSystem skills = SkillSystem.Instance;
            bool opened = tree.IsOpen && tree.Heroes != null && GameStateManager.Instance.State == GameState.SkillTree;
            bool refused = !skills.TryUnlock("agent_pulse2");
            bool bought = skills.TryUnlock("agent_pulse") && skills.TryUnlock("agent_pulse2") && ResourceSystem.Instance.EnergyCores == 40;
            Check("TC-KIT-06", "技能樹開啟 " + opened + "；進階要先解鎖基礎 " + refused + "；解鎖兩個花 60 核心 " + bought, opened && refused && bought);

            int cores;
            int chips;
            bool reset = skills.ResetHero(HeroRoster.Default, out cores, out chips);
            Check("TC-KIT-07", "重置退還 " + cores + " 核心、" + chips + " 晶片，持有 " + ResourceSystem.Instance.EnergyCores,
                reset && cores == 60 && chips == 0 && ResourceSystem.Instance.EnergyCores == 100 && !skills.IsUnlocked("agent_pulse"));
            tree.Close();
            yield return null;
        }

        /// <summary>舊存檔：衝擊波 Lv2（10 核心、2 晶片）與裝甲強化（10 核心）全部退還。</summary>
        private IEnumerator CheckRefund()
        {
            TestSave.Reset();
            SaveData save = SaveSystem.Instance.Data;
            save.playerData.unlockedSkills["skill_shockwave"] = 2;
            save.playerData.unlockedSkills["skill_armor"] = 1;
            SaveSystem.Instance.Save();
            yield return Go(GameStateManager.LevelSelectScene);
            save = SaveSystem.Instance.Data;
            Check("TC-KIT-08", "舊技能退還：核心 " + save.playerData.energyCores + "、晶片 " + save.playerData.cyberChips,
                save.playerData.energyCores == 20 && save.playerData.cyberChips == 2 && save.playerData.unlockedSkills.Count == 0);
        }
    }
}
#endif
