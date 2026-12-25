using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CyberInvasion.Tests
{
    /// <summary>角色專屬戰鬥的單元測試（FR-12、TC-KIT）：技能樹、退還、強化、任務、成就與純計算。</summary>
    public class KitTests
    {
        private const string Resources = "Assets/_Project/Resources/";

        [Test]
        public void Kits_StayOffOutsideTheGame()
        {
            Assert.IsFalse(HeroKits.Active, "單元測試與自動測試沿用共用的技能樹");
        }

        // ---------------- 技能樹 ----------------

        [Test]
        public void Trees_HaveSevenPairsPerHero()
        {
            var ids = new HashSet<string>();
            Assert.AreEqual(HeroRoster.All.Count * HeroSkills.PerHero, HeroSkills.All.Count);
            foreach (Hero hero in HeroRoster.All)
            {
                IList<SkillNodeData> nodes = HeroSkills.NodesOf(hero);
                Assert.AreEqual(HeroSkills.PerHero, nodes.Count, hero.Id);
                int basic = 0;
                int advanced = 0;
                var slots = new HashSet<int>();
                foreach (SkillNodeData node in nodes)
                {
                    HeroSkill skill = HeroSkills.Find(node.id);
                    Assert.IsTrue(ids.Add(node.id), node.id);
                    StringAssert.StartsWith(hero.Id + "_", node.id);
                    Assert.IsNotEmpty(node.displayName);
                    Assert.IsNotEmpty(node.description);
                    if (skill.Advanced)
                    {
                        advanced += node.cost;
                        Assert.AreEqual(skill.Row, HeroSkills.Find(node.prerequisite.id).Row, node.id + " 的前置在同一欄");
                    }
                    else
                    {
                        basic += node.cost;
                    }

                    if (node.type == SkillType.Active)
                    {
                        Assert.IsTrue(slots.Add(node.slot), node.id + " 的按鍵重複");
                        Assert.Greater(node.cooldown, 0f);
                    }
                }

                Assert.AreEqual(3, slots.Count, hero.Id + " 要有 Q、E、R");
                Assert.AreEqual(180, basic, hero.Id);
                Assert.AreEqual(280, advanced, hero.Id);
            }
        }

        [Test]
        public void Levels_GrowAsDescribed()
        {
            Assert.AreEqual(45f, HeroSkills.Value(HeroSkills.Node("agent_pulse"), 3), 0.001f);
            Assert.AreEqual(5f, HeroSkills.Cooldown(HeroSkills.Node("agent_pulse"), 3), 0.001f);
            Assert.AreEqual(6.4f, HeroSkills.Cooldown(HeroSkills.Node("agent_shield"), 3), 0.001f);
            Assert.AreEqual(0.18f, HeroSkills.Value(HeroSkills.Node("phantom_scan"), 2), 0.001f);
            Assert.AreEqual("18% 機率造成 2 倍傷害", SkillLevels.Describe(HeroSkills.Node("phantom_scan"), 2));
            Assert.AreEqual("冷卻 7.2 秒", SkillLevels.Describe(HeroSkills.Node("agent_shield"), 2));
            Assert.AreEqual(1, SkillRules.MaxLevel(HeroSkills.Node("agent_backup")), "只改行為的進階技能沒有等級");
            foreach (HeroSkill skill in HeroSkills.All)
            {
                for (int level = 1; level <= SkillRules.MaxLevel(skill.Node); level++)
                {
                    string text = HeroSkills.Describe(skill.Node, level);
                    Assert.IsNotEmpty(text, skill.Node.id);
                    Assert.IsFalse(text.Contains("{0}"), skill.Node.id);
                }
            }
        }

        [Test]
        public void Refund_GivesBackEverythingOnce()
        {
            SaveData save = SaveData.CreateDefault();
            save.playerData.unlockedSkills["agent_pulse"] = 3; // 20 核心、2 + 4 晶片
            save.playerData.unlockedSkills["agent_pulse2"] = 1; // 40 核心
            save.playerData.unlockedSkills["hunter_scope"] = 1;
            Assert.AreEqual(2, HeroSkills.CountUnlocked(save, HeroRoster.Default));
            Assert.AreEqual(2, HeroSkills.BestCount(save));

            int cores;
            int chips;
            Assert.IsTrue(HeroSkills.Refund(save, id => id.StartsWith("agent_"), HeroSkills.Node, out cores, out chips));
            Assert.AreEqual(60, cores);
            Assert.AreEqual(6, chips);
            Assert.IsTrue(save.playerData.unlockedSkills.ContainsKey("hunter_scope"), "其他角色不受影響");
            Assert.IsFalse(HeroSkills.Refund(save, id => id.StartsWith("agent_"), HeroSkills.Node, out cores, out chips));
            Assert.AreEqual(0, cores);
        }

        [Test]
        public void Refund_OldSkills_KeepsUnknownIds()
        {
            var node = ScriptableObject.CreateInstance<SkillNodeData>();
            node.cost = 15;
            node.levelChipCosts = new[] { 2, 4 };
            SaveData save = SaveData.CreateDefault();
            save.playerData.unlockedSkills["skill_power"] = 2;
            save.playerData.unlockedSkills["skill_removed"] = 1;
            save.playerData.unlockedSkills["agent_power"] = 1;
            int cores;
            int chips;
            Assert.IsTrue(HeroSkills.Refund(save, HeroSkills.IsOld, id => id == "skill_power" ? node : null, out cores, out chips));
            Assert.AreEqual(15, cores);
            Assert.AreEqual(2, chips);
            Assert.AreEqual(2, save.playerData.unlockedSkills.Count, "找不到資料的不動，新技能不動");
        }

        // ---------------- 內容齊全 ----------------

        [Test]
        public void Heroes_HaveNamesAndArt()
        {
            foreach (Hero hero in HeroRoster.All)
            {
                KitInfo info = HeroKits.InfoOf(hero);
                Assert.IsNotNull(info, hero.Id);
                foreach (string text in new[] { info.GunName, info.GunText, info.MeleeName, info.MeleeText, info.SkillName, info.SkillText })
                {
                    Assert.IsNotEmpty(text, hero.Id);
                }

                Assert.Greater(info.Cooldown, 0f);
                string folder = Resources + "Characters/" + hero.Id + "/";
                foreach (string file in new[] { "player", "player_face", "player_melee", "player_dodge", "player_down", "gun", "melee", "bullet" })
                {
                    Assert.IsTrue(File.Exists(folder + file + ".png"), hero.Id + " " + file);
                }

                foreach (string icon in new[] { hero.Id + "_gun", hero.Id + "_melee", info.SkillId })
                {
                    Assert.IsTrue(File.Exists(Resources + "SkillIcons/" + icon + ".png"), icon);
                }
            }

            foreach (HeroSkill skill in HeroSkills.All)
            {
                Assert.IsTrue(File.Exists(Resources + "SkillIcons/" + skill.Node.id + ".png"), skill.Node.id);
            }

            foreach (string file in new[]
                     {
                         "agent_melee_swing", "agent_melee_slam", "agent_override", "phantom_melee_swing", "phantom_melee_spin", "phantom_backdoor",
                         "phantom_blade", "breaker_melee_swing", "breaker_charge", "breaker_door", "breaker_crack", "hunter_melee_swing", "hunter_lock",
                         "hunter_mark"
                     })
            {
                Assert.IsTrue(File.Exists(Resources + "Fx/" + file + ".png"), file);
            }
        }

        // ---------------- 動作總圖 ----------------

        [Test]
        public void Acts_FitTheSheetAndArtExists()
        {
            int total = 0;
            foreach (HeroAct act in System.Enum.GetValues(typeof(HeroAct)))
            {
                Assert.AreEqual(total, HeroActs.IndexOf(act, 0), act.ToString());
                Assert.AreEqual(total + HeroActs.CountOf(act) - 1, HeroActs.IndexOf(act, 99), act + " 超出時停在最後一格");
                total += HeroActs.CountOf(act);
            }

            Assert.AreEqual(88, total, "要和 art_source/frames.py 的 TABLE 相同");
            Assert.LessOrEqual(total, HeroActs.Columns * HeroActs.Rows);
            Assert.AreEqual(HeroSkin.MoveFrames, HeroActs.CountOf(HeroAct.Move));
            Assert.AreEqual(HeroSkin.MoveFrames, HeroActs.CountOf(HeroAct.Run));
            foreach (Hero hero in HeroRoster.All)
            {
                foreach (string side in new[] { "front", "side" })
                {
                    Assert.IsTrue(File.Exists(Resources + "Characters/" + hero.Id + "/acts_" + side + ".png"), hero.Id + " " + side);
                    foreach (Cosmetic suit in Cosmetics.Suits)
                    {
                        Assert.IsTrue(File.Exists(Resources + Cosmetics.FolderOf(hero, suit) + "acts_" + side + ".png"), hero.Id + " " + suit.Id);
                    }
                }
            }
        }

        [Test]
        public void Faces_FollowTheHead()
        {
            foreach (HeroAct act in System.Enum.GetValues(typeof(HeroAct)))
            {
                if (HeroActs.HasFace(act))
                {
                    continue;
                }

                foreach (bool side in new[] { false, true })
                {
                    int count = HeroFaces.CountOf(act, side);
                    Assert.AreEqual(HeroActs.CountOf(act), count, act + " 每一格都要有五官的位置");
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 right = HeroFaces.At(act, i, side, false);
                        Vector3 left = HeroFaces.At(act, i, side, true);
                        Assert.Less(new Vector2(right.x, right.y).magnitude, 0.2f, act + " " + i);
                        Assert.AreEqual(-right.x, left.x, 0.0001f);
                        Assert.AreEqual(right.y, left.y, 0.0001f);
                        Assert.AreEqual(-right.z, left.z, 0.0001f);
                    }
                }
            }
        }

        [Test]
        public void Acts_FollowTheAim()
        {
            Assert.IsTrue(HeroActs.UseSide(Vector2.right, false));
            Assert.IsTrue(HeroActs.UseSide(Vector2.left, false));
            Assert.IsFalse(HeroActs.UseSide(Vector2.up, true));
            Vector2 between = VectorUtil.Rotate(Vector2.right, 61f); // 介於兩個門檻之間：維持原本的方向
            Assert.IsTrue(HeroActs.UseSide(between, true));
            Assert.IsFalse(HeroActs.UseSide(between, false));
            Assert.AreEqual(1, HeroActs.Elevation(Vector2.up, false));
            Assert.AreEqual(-1, HeroActs.Elevation(Vector2.down, false));
            Assert.AreEqual(0, HeroActs.Elevation(Vector2.right, true));
            Assert.AreEqual(HeroAct.RunDown, HeroActs.ShootAct(-1, true));
            Assert.AreEqual(1, HeroActs.SwingFrame(0.35f), "打中的瞬間要是揮出去的那一格");
            Assert.IsFalse(HeroActs.HasFace(HeroAct.Idle));
            Assert.IsTrue(HeroActs.HasFace(HeroAct.SkillQ));
        }

        [Test]
        public void Perks_AddThreePerHero()
        {
            var own = new HashSet<string>();
            foreach (Hero hero in HeroRoster.All)
            {
                List<Perk> perks = KitPerks.For(hero);
                Assert.AreEqual(PerkRules.All.Length + 3, perks.Count, hero.Id);
                var ids = new HashSet<string>();
                foreach (Perk perk in perks)
                {
                    Assert.IsTrue(ids.Add(perk.Id), perk.Id);
                    Assert.IsTrue(File.Exists(Resources + "SkillIcons/" + perk.Icon + ".png"), perk.Id + " 的圖示");
                    if (perk.Id == PerkRules.Purge)
                    {
                        Assert.AreEqual("淨化", perk.Name);
                    }
                }

                for (int i = perks.Count - 2; i < perks.Count; i++)
                {
                    Assert.IsTrue(own.Add(perks[i].Id), perks[i].Id + " 是角色專屬的");
                    var modifiers = new RunModifiers();
                    perks[i].Apply(modifiers);
                    bool changed = modifiers.KitPerks != KitPerk.None || modifiers.ExclusiveCooldown < 1f || modifiers.MeleeDamage > 1f;
                    Assert.IsTrue(changed, perks[i].Id + " 要有效果");
                }
            }
        }

        // ---------------- 任務與成就 ----------------

        [Test]
        public void Missions_KitVersionStillHasThreePerLevel()
        {
            var ids = new HashSet<string>();
            var poor = new MissionStats { LockdownDamage = 99, BossDamage = 99, BossSeconds = 999f, SkillsUsed = 3 };
            for (int level = 1; level <= 5; level++)
            {
                List<MissionInfo> list = Missions.For("level" + level, true);
                Assert.AreEqual(3, list.Count);
                int swapped = 0;
                foreach (MissionInfo mission in list)
                {
                    Assert.IsTrue(ids.Add(mission.Id), mission.Id);
                    Assert.IsNotEmpty(mission.Text);
                    Assert.IsFalse(mission.Met(poor), mission.Id + " 不應該自動達成");
                    swapped += mission.Kind == MissionKind.MeleeKills || mission.Kind == MissionKind.Exclusive ? 1 : 0;
                }

                Assert.AreEqual(1, swapped, "第 " + level + " 關換掉一項");
            }

            Assert.IsTrue(new MissionInfo(1, MissionKind.MeleeKills, 5).Met(new MissionStats { MeleeKills = 5 }));
            Assert.IsFalse(new MissionInfo(2, MissionKind.Exclusive, 4).Met(new MissionStats { ExclusiveUses = 3 }));
        }

        private static int Progress(SaveData save, string id)
        {
            foreach (Achievement item in Achievements.All)
            {
                if (item.Id == id)
                {
                    return Achievements.Progress(save, item);
                }
            }

            Assert.Fail("沒有成就 " + id);
            return 0;
        }

        [Test]
        public void Achievements_CountHeroesAndMelee()
        {
            SaveData save = SaveData.CreateDefault();
            Assert.AreEqual(1, Progress(save, "all_heroes"), "特務一開始就開放");
            for (int level = 1; level <= 3; level++)
            {
                save.RecordClear("level" + level, Rank.B, 200);
            }

            Assert.AreEqual(4, Progress(save, "all_heroes"));
            KitRecords.AddMeleeKill(save);
            KitRecords.AddMeleeKill(save);
            KitRecords.RecordClear(save, HeroRoster.Find("hunter"));
            KitRecords.RecordClear(save, HeroRoster.Find("hunter"));
            SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(save));
            Assert.AreEqual(2, Progress(loaded, "melee_100"));
            Assert.AreEqual(1, Progress(loaded, "four_keys"), "同一名角色只算一次");
        }

        // ---------------- 純計算 ----------------

        [Test]
        public void Rules_ArcAndDistance()
        {
            Assert.IsTrue(KitRules.InArc(new Vector2(1.5f, 0f), Vector2.right, 2f, 100f));
            Assert.IsFalse(KitRules.InArc(new Vector2(2.5f, 0f), Vector2.right, 2f, 100f), "太遠");
            Assert.IsFalse(KitRules.InArc(new Vector2(0f, 1.5f), Vector2.right, 2f, 100f), "在側面");
            Assert.IsTrue(KitRules.InArc(new Vector2(-1.5f, 0f), Vector2.right, 2f, 360f), "整圈");
            Assert.IsTrue(KitRules.InArc(new Vector2(-0.3f, 0f), Vector2.right, 2f, 100f), "貼身不看角度");
            Assert.AreEqual(6f, KitRules.Clamp(Vector2.zero, new Vector2(20f, 0f), 6f).x, 0.001f);
            Assert.AreEqual(3f, KitRules.Clamp(Vector2.zero, new Vector2(3f, 0f), 6f).x, 0.001f);
        }

        [Test]
        public void Rules_ShotsAndSurvival()
        {
            Assert.IsFalse(KitRules.IsSync(4, false, false));
            Assert.IsTrue(KitRules.IsSync(5, false, false));
            Assert.IsTrue(KitRules.IsSync(4, false, true));
            Assert.IsTrue(KitRules.IsSync(3, true, false));
            Assert.AreEqual(1.4f, KitRules.PassBonus(2, 0.2f), 0.001f);
            Assert.AreEqual(1.6f, KitRules.PassBonus(9, 0.2f), 0.001f);
            Assert.AreEqual(29, KitRules.KeepAlive(50, 30));
            Assert.AreEqual(0, KitRules.KeepAlive(50, 1));
            Assert.AreEqual(10, KitRules.KeepAlive(10, 30));
        }

        /// <summary>音效包（n9_sfx）是選用的；裝了就要每個檔名都對得上，否則會悄悄改用舊音效。</summary>
        [Test]
        public void Sounds_MatchTheFileNamesWhenInstalled()
        {
            string folder = Resources + "HeroSfx/";
            if (!Directory.Exists(folder))
            {
                Assert.Ignore("沒有安裝角色音效");
            }

            var names = new List<string> { "agent_shot_sync", "hunter_shot_aimed" };
            foreach (Hero hero in HeroRoster.All)
            {
                names.Add(hero.Id + "_shot");
                names.Add(hero.Id + "_melee");
                names.Add(HeroKits.InfoOf(hero).SkillSound);
                if (hero.Id != "hunter")
                {
                    names.Add(hero.Id + "_melee_finish");
                }
            }

            foreach (HeroSkill skill in HeroSkills.All)
            {
                if (skill.Node.type == SkillType.Active)
                {
                    names.Add(skill.Node.id);
                }
            }

            Assert.AreEqual(29, names.Count);
            foreach (string name in names)
            {
                Assert.IsTrue(File.Exists(folder + name + ".wav"), name);
            }
        }
    }
}
