using System;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 補齊 SRS §4.4 的 24 種怪物（含 5 隻 Boss）：建立數值資產、行為組合與 prefab，由選單 7（P2Builder）呼叫。
    /// 數值依 SRS §3：一般怪 HP 30／20、接觸 8、彈幕 5；特化 HP 60、菁英 HP 150、攻擊 10–12、核心 5；Boss HP 1800／2100／2700（第 3–5 關）、部位 200、招式 15–20。
    /// prefab 與資產已存在就不覆蓋；想重建就刪掉再執行。
    /// </summary>
    internal static class MonsterFactory
    {
        internal sealed class Spec
        {
            public string Prefab;
            public string File;
            public string Id;
            public string Name;
            public float Size;
            public Action<EnemyData> Data;
            public Action<GameObject, Kit> Parts;
        }

        internal sealed class BossSpec
        {
            public int Level;
            public int Hp;
            public string Prefab;
            public string File;
            public string Id;
            public string Name;
            public string PartFile;
            public string LeftName;
            public string RightName;
            public float PixelsPerUnit;
            public float Radius;
            public float Interval;
            public int AimedWaves;
            public int SpreadBullets;
            public int RadialBullets;
            public int SpiralWaves;
            public int SpiralArms;
            public Action<GameObject, Kit> Parts;

            public string[] PartObjects
            {
                get { return new[] { "Part_Left", "Part_Right" }; }
            }
        }

        /// <summary>建立怪物時共用的 prefab 與圖。</summary>
        internal sealed class Kit
        {
            public Level1Builder.Assets Assets;
            public EditorKit.Sprites Sprites;
            public Projectile HashBullet;
            public Projectile NoiseBullet;
            public Projectile TicketBullet;
            public HazardZone Trap;
            public HazardZone MemoryShard;
            public HazardZone TrackingField;
            public EnemyBase SmallWorm;
        }

        private const string Art = Paths.Art + "/Game";

        internal static readonly Spec[] Enemies =
        {
            // ---- 關卡 1 高架橋 ----
            new Spec
            {
                Prefab = "Enemy_PhishingPacket", File = "phishing_packet", Id = "phishing_packet", Name = "釣魚包", Size = 1f,
                Data = d => { Special(d, 2f); Keep(d, 5f, 8f); Ability(d, 10, 3.5f, 0.6f, 1.5f, 12f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>();
                    AddZone(root, kit.Trap, ZoneLayerBehaviour.Placement.NearPlayer, 9f);
                }
            },
            new Spec
            {
                Prefab = "Enemy_OverfitPhantom", File = "overfit_phantom", Id = "overfit_phantom", Name = "過擬合幻影", Size = 1.2f,
                Data = d => { Elite(d, 2.4f, 12); Ability(d, 12, 3.2f, 0.45f, 0f, 8f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<ChaseBehaviour>();
                    AddDash(root, 5.5f, 15f, 3, true, 1.2f);
                    AddDecoys(root, 2, 20, 9f, 6f, 2.4f, 0.6f);
                }
            },

            // ---- 關卡 2 資料核心 ----
            new Spec
            {
                Prefab = "Enemy_FirewallStalker", File = "firewall_stalker", Id = "firewall_stalker", Name = "防火牆穿透者", Size = 1.05f,
                Data = d => { Special(d, 2.5f); Ability(d, 10, 3f, 0.5f, 0f, 3f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<GuardBehaviour>();
                    AddDash(root, 2.6f, 12f, 1, false, 0.7f);
                    AddFrontShield(root);
                }
            },
            new Spec
            {
                Prefab = "Enemy_DeadlockStalker", File = "deadlock_stalker", Id = "deadlock_stalker", Name = "無限迴圈死鎖", Size = 1.2f,
                Data = d => { Elite(d, 1.9f, 10); Keep(d, 4f, 7f); Ability(d, 10, 4.5f, 0.9f, 1.2f, 11f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>();
                    AddBeam(root, BeamBehaviour.BeamEffect.Bind, 0.5f, new Color(0.35f, 0.6f, 1f, 1f), true);
                }
            },

            // ---- 關卡 3 伺服器塔 ----
            new Spec
            {
                Prefab = "Enemy_NullPointer", File = "null_pointer", Id = "null_pointer", Name = "野蠻指標錯誤", Size = 0.8f,
                Data = d => { Melee(d, 4f); Ability(d, 12, 1f, 0.55f, 0f, 1.5f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<ChaseBehaviour>();
                    AddExplode(root, 1.4f, 0f, 1.9f, new Color(1f, 0.25f, 0.4f, 1f));
                }
            },
            new Spec
            {
                Prefab = "Enemy_HashSpecter", File = "hash_specter", Id = "hash_specter", Name = "雜湊干擾器", Size = 0.85f,
                Data = d => { Ranged(d, 2f, 7.5f, 1.7f, 10f); Keep(d, 5f, 8f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>();
                    AddShooter(root, kit.HashBullet, 2);
                }
            },
            new Spec
            {
                Prefab = "Enemy_NatPhantom", File = "nat_phantom", Id = "nat_phantom", Name = "位址轉換幽靈", Size = 1f,
                Data = d =>
                {
                    Special(d, 2.2f);
                    Keep(d, 5f, 8f);
                    Ability(d, 10, 5f, 0.6f, 0f, 12f);
                    Shots(d, 10, 7f, 2.2f, 10f);
                },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>();
                    AddShooter(root, kit.Assets.EnemyBullet, 1);
                    AddDecoys(root, 2, 20, 8f, 7f, 2.6f, 0.5f);
                    root.AddComponent<BlinkSwapBehaviour>();
                }
            },
            new Spec
            {
                Prefab = "Enemy_RootGhost", File = "root_ghost", Id = "root_ghost", Name = "Root 幽靈", Size = 1.2f,
                Data = d =>
                {
                    Elite(d, 2f, 10);
                    Keep(d, 4.5f, 7.5f);
                    Ability(d, 12, 3f, 0.8f, 0f, 14f);
                    Shots(d, 10, 8f, 1.8f, 10f);
                },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>();
                    AddShooter(root, kit.Assets.EnemyBullet, 1);
                    AddBeam(root, BeamBehaviour.BeamEffect.Damage, 0.8f, new Color(1f, 0.3f, 0.3f, 1f), false);
                    root.AddComponent<EscalateBehaviour>();
                }
            },

            // ---- 關卡 4 奇點主機 ----
            new Spec
            {
                Prefab = "Enemy_ZeroDay", File = "zero_day", Id = "zero_day", Name = "零日突擊兵", Size = 0.85f,
                Data = d => { Melee(d, 3.4f); Ability(d, 8, 2.6f, 0.4f, 0f, 4f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<ChaseBehaviour>();
                    AddDash(root, 4.5f, 16f, 1, false, 0.7f);
                    root.AddComponent<StealthBehaviour>();
                }
            },
            new Spec
            {
                Prefab = "Enemy_AdversarialSniper", File = "adversarial_sniper", Id = "adversarial_sniper", Name = "對抗性擾動狙擊手", Size = 0.9f,
                Data = d => { Ranged(d, 1.8f, 11f, 2.2f, 14f); Keep(d, 7f, 11f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>();
                    AddShooter(root, kit.NoiseBullet, 1);
                }
            },
            new Spec
            {
                Prefab = "Enemy_LogicBomb", File = "logic_bomb", Id = "logic_bomb", Name = "邏輯炸彈引爆者", Size = 1.1f,
                Data = d => { Special(d, 0f); Ability(d, 12, 1f, 1.2f, 0f, 6f); },
                Parts = (root, kit) => AddExplode(root, 0f, 9f, 5.5f, new Color(1f, 0.6f, 0.15f, 1f))
            },
            new Spec
            {
                Prefab = "Enemy_AptStalker", File = "apt_stalker", Id = "apt_stalker", Name = "APT 幽靈特工", Size = 1.2f,
                Data = d => { Elite(d, 2.8f, 10); Keep(d, 2.5f, 4.5f); Ability(d, 10, 3.5f, 0.5f, 1f, 12f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>();
                    AddZone(root, kit.TrackingField, ZoneLayerBehaviour.Placement.AtPlayer, 4f);
                    root.AddComponent<StealthBehaviour>();
                }
            },

            // ---- 第五關 終局核心 ----
            new Spec
            {
                Prefab = "Enemy_ReplicatingWorm", File = "replicating_worm", Id = "replicating_worm", Name = "自我複製蠕蟲", Size = 0.9f,
                Data = d => { Melee(d, 2.6f); Ability(d, 8, 5f, 0.8f, 0f, 10f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<ChaseBehaviour>();
                    var split = root.AddComponent<SplitBehaviour>();
                    EditorKit.SetRef(split, "copyPrefab", kit.SmallWorm);
                }
            },
            new Spec
            {
                Prefab = "Enemy_Sentinel", File = "sentinel", Id = "sentinel", Name = "自主防衛巡弋者", Size = 0.95f,
                Data = d => { Ranged(d, 2f, 8f, 2f, 12f); Keep(d, 5f, 8f); Ability(d, 5, 2.4f, 0.75f, 0f, 12f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>();
                    AddBeam(root, BeamBehaviour.BeamEffect.Damage, 0.35f, new Color(0.3f, 0.85f, 1f, 1f), true);
                }
            },
            new Spec
            {
                Prefab = "Enemy_GarbageCollector", File = "garbage_collector", Id = "garbage_collector", Name = "核心垃圾回收器", Size = 1.1f,
                Data = d => { Special(d, 1.5f); Ability(d, 10, 0.9f, 0f, 1f, 20f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<ChaseBehaviour>();
                    AddZone(root, kit.MemoryShard, ZoneLayerBehaviour.Placement.Trail, 3.5f);
                }
            },
            new Spec
            {
                Prefab = "Enemy_TicketForger", File = "golden_ticket_forger", Id = "golden_ticket_forger", Name = "黃金票證偽造者", Size = 1.2f,
                Data = d => { Elite(d, 1.8f, 10); Keep(d, 6f, 9f); Ability(d, 10, 6f, 0.8f, 5f, 12f); Shots(d, 10, 7.5f, 3f, 13f); },
                Parts = (root, kit) =>
                {
                    root.AddComponent<KeepDistanceBehaviour>(); // 要在 TicketForger 前面，蓄力時才停得下來
                    EditorKit.SetRef(root.AddComponent<TicketForger>(), "bulletPrefab", kit.TicketBullet);
                }
            }
        };

        /// <summary>小蠕蟲：自我複製蠕蟲複製出來的，不會再複製。外觀沿用同一張圖，不算在 24 種裡。</summary>
        internal static readonly Spec SmallWormSpec = new Spec
        {
            Prefab = "Enemy_ReplicatingWormSmall", File = "replicating_worm", Id = "replicating_worm_small", Name = "小蠕蟲", Size = 0.6f,
            Data = d => { Melee(d, 3f); d.maxHp = 10; d.coreDropMin = 0; d.coreDropMax = 1; },
            Parts = (root, kit) => root.AddComponent<ChaseBehaviour>()
        };

        private const int OldBossHp = 1500;

        internal static readonly BossSpec[] Bosses =
        {
            new BossSpec
            {
                Level = 3, Hp = 1800, Prefab = "Boss_ByzantineCore", File = "byzantine_core", Id = "byzantine_core", Name = "拜占庭崩解體",
                PartFile = "consensus_chip", LeftName = "左共識晶片", RightName = "右共識晶片",
                PixelsPerUnit = 380f, Radius = 1.35f, Interval = 1.6f,
                AimedWaves = 5, SpreadBullets = 7, RadialBullets = 16, SpiralWaves = 16, SpiralArms = 3,
                Parts = (root, kit) => AddDecoys(root, 2, 60, 13f, 9f, 5f, 1.3f)
            },
            new BossSpec
            {
                Level = 4, Hp = 2100, Prefab = "Boss_QuantumMother", File = "quantum_mother", Id = "quantum_mother", Name = "後量子奇點母體",
                PartFile = "quantum_matrix", LeftName = "左量子矩陣", RightName = "右量子矩陣",
                PixelsPerUnit = 380f, Radius = 1.4f, Interval = 1.5f,
                AimedWaves = 6, SpreadBullets = 7, RadialBullets = 18, SpiralWaves = 20, SpiralArms = 4,
                Parts = (root, kit) => AddRingShield(root)
            },
            new BossSpec
            {
                Level = 5, Hp = 2700, Prefab = "Boss_RootGenesis", File = "root_genesis", Id = "root_genesis", Name = "Root Genesis Behemoth",
                PartFile = "sovereign_chip", LeftName = "左主權晶片", RightName = "右主權晶片",
                PixelsPerUnit = 345f, Radius = 1.5f, Interval = 1.5f,
                AimedWaves = 6, SpreadBullets = 9, RadialBullets = 20, SpiralWaves = 24, SpiralArms = 4,
                Parts = (root, kit) => AddSummon(root)
            }
        };

        // =====================================================================
        // 建立
        // =====================================================================

        internal static void EnsureAll(StringBuilder report)
        {
            EditorKit.Sprites sprites = EditorKit.PlaceholderSprites();
            TMP_FontAsset font = EditorKit.FindChineseFont();
            var kit = new Kit { Sprites = sprites, Assets = Level1Builder.CreateAssets(sprites, font, report) };
            kit.HashBullet = EnsureBullet("HashBullet", "bullet_hash", sprites, false, report);
            kit.NoiseBullet = EnsureBullet("NoiseBullet", "bullet_noise", sprites, true, report);
            kit.TicketBullet = EnsureBullet("TicketBullet", "bullet_ticket", sprites, false, report, 160f);
            kit.Trap = EnsureZone("Zone_PhishingTrap", "trap_login", 128f, HazardZone.ZoneKind.Trap, 0.85f, Color.white, report);
            kit.MemoryShard = EnsureZone("Zone_MemoryShard", "zone_glitch", 122f, HazardZone.ZoneKind.Field, 0.95f,
                new Color(1f, 0.6f, 0.2f, 0.9f), report);
            kit.TrackingField = EnsureZone("Zone_TrackingField", "zone_glitch", 100f, HazardZone.ZoneKind.Field, 1.15f,
                new Color(0.4f, 0.5f, 1f, 0.9f), report);

            kit.SmallWorm = EnsureEnemy(SmallWormSpec, kit, report);
            foreach (Spec spec in Enemies)
            {
                EnsureEnemy(spec, kit, report);
            }

            foreach (BossSpec spec in Bosses)
            {
                EnsureBoss(spec, kit, report);
            }
        }

        internal static EnemyBase LoadEnemy(string prefab)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Paths.Prefabs + "/" + prefab + ".prefab");
            var enemy = go != null ? go.GetComponent<EnemyBase>() : null;
            if (enemy == null)
            {
                throw new InvalidOperationException("找不到怪物 prefab：" + prefab);
            }

            return enemy;
        }

        private static EnemyBase EnsureEnemy(Spec spec, Kit kit, StringBuilder report)
        {
            string path = Paths.Prefabs + "/" + spec.Prefab + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<EnemyBase>() != null)
            {
                return existing.GetComponent<EnemyBase>();
            }

            EnemyData data = Level1Builder.EnsureEnemyData(spec.Prefab.Replace("Enemy_", "EnemyData_"), d =>
            {
                d.id = spec.Id;
                d.displayName = spec.Name;
                spec.Data(d);
            }, report);

            var root = new GameObject(spec.Prefab);
            root.layer = GameLayers.Enemy;
            Rigidbody2D rigidbody = EditorKit.AddBody(root, RigidbodyType2D.Dynamic);
            if (data.moveSpeed <= 0f)
            {
                rigidbody.mass = 1000f; // 不會動的怪物也不會被推走
            }

            root.AddComponent<CircleCollider2D>().radius = spec.Size * 0.5f;
            GameObject body = EditorKit.Child(root, "Body", Vector2.zero, Vector2.one * spec.Size);
            SpriteRenderer renderer = EditorKit.AddSprite(body, kit.Sprites.Circle, Color.white, 8);

            var enemy = root.AddComponent<EnemyBase>();
            EditorKit.SetRef(enemy, "data", data);
            EditorKit.SetRef(enemy, "bodyRenderer", renderer);
            EditorKit.SetRef(enemy, "corePickupPrefab", kit.Assets.Core);
            EditorKit.SetRef(enemy, "deathEffect", kit.Assets.DeathFx);
            root.AddComponent<Hitbox>();
            spec.Parts(root, kit);

            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ 怪物 " + spec.Name);
            return prefab.GetComponent<EnemyBase>();
        }

        private static string DataName(BossSpec spec)
        {
            return spec.Prefab.Replace("Boss_", "EnemyData_");
        }

        /// <summary>已建立的專案：Boss 還是舊的 HP 1500 時改成新數值，自己調整過的不動。</summary>
        private static void RaiseHp(BossSpec spec, StringBuilder report)
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(Level1Builder.EnemyDataDir + "/" + DataName(spec) + ".asset");
            if (data != null && data.maxHp == OldBossHp && spec.Hp != OldBossHp)
            {
                data.maxHp = spec.Hp;
                EditorUtility.SetDirty(data);
                report.AppendLine("✔ " + spec.Name + " HP " + OldBossHp + " → " + spec.Hp);
            }
        }

        private static void EnsureBoss(BossSpec spec, Kit kit, StringBuilder report)
        {
            RaiseHp(spec, report);
            string path = Paths.Prefabs + "/" + spec.Prefab + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<BossController>() != null)
            {
                return;
            }

            EnemyData data = Level1Builder.EnsureEnemyData(DataName(spec), d =>
            {
                d.id = spec.Id;
                d.displayName = spec.Name;
                d.maxHp = spec.Hp;
                d.moveSpeed = 1.2f;
                d.contactDamage = 15;
                d.coreDropMin = 20;
                d.coreDropMax = 20;
            }, report);

            string prefix = Level1Builder.BossDataDir + "/";
            string level = "L" + spec.Level;
            BossAttackData aimed = Attack(prefix + "Attack_" + level + "_aimed_single", "aimed_single", BossAttackPattern.AimedBurst,
                spec.AimedWaves, 1, 0f, 0.2f, 16, 10.5f, report);
            BossAttackData spread = Attack(prefix + "Attack_" + level + "_aimed_spread", "aimed_spread", BossAttackPattern.Spread,
                3, spec.SpreadBullets, 70f, 0.38f, 16, 8f, report);
            BossAttackData radial = Attack(prefix + "Attack_" + level + "_radial_burst", "radial_burst", BossAttackPattern.Radial,
                3, spec.RadialBullets, 0f, 0.42f, 18, 6.5f, report);
            BossAttackData spiral = Attack(prefix + "Attack_" + level + "_spiral_storm", "spiral_storm", BossAttackPattern.Spiral,
                spec.SpiralWaves, spec.SpiralArms, 0f, 0.13f, 15, 6f, report);
            BossPhaseData phase = Level1Builder.EnsureAsset<BossPhaseData>(prefix + "Phase_" + level + "_1.asset", p =>
            {
                p.hpThreshold = 1f;
                p.attacks = new[] { aimed, spread, radial, spiral };
                p.attackInterval = spec.Interval;
                p.moveSpeed = 1.2f;
            }, report);
            BodyPartData left = Part(prefix + "Part_" + level + "_Left", "left", spec.LeftName, "aimed_spread", report);
            BodyPartData right = Part(prefix + "Part_" + level + "_Right", "right", spec.RightName, "radial_burst", report);

            var root = new GameObject(spec.Prefab);
            root.layer = GameLayers.Enemy;
            EditorKit.AddBody(root, RigidbodyType2D.Dynamic).mass = 200f;
            root.AddComponent<CircleCollider2D>().radius = spec.Radius;
            GameObject body = EditorKit.Child(root, "Body", Vector2.zero, Vector2.one * 2.6f);
            SpriteRenderer bodyRenderer = EditorKit.AddSprite(body, kit.Sprites.Circle, Color.white, 8);
            Level1Builder.CreatePart(root, spec.PartObjects[0], new Vector2(-2.1f, 0.4f), left, kit.Sprites);
            Level1Builder.CreatePart(root, spec.PartObjects[1], new Vector2(2.1f, 0.4f), right, kit.Sprites);
            GameObject firePoint = EditorKit.Child(root, "FirePoint", Vector2.zero, Vector2.one);

            var boss = root.AddComponent<BossController>();
            EditorKit.SetRef(boss, "data", data);
            EditorKit.SetRefs(boss, "phases", new Object[] { phase });
            EditorKit.SetRef(boss, "bulletPrefab", kit.Assets.BossBullet);
            EditorKit.SetRef(boss, "firePoint", firePoint.transform);
            EditorKit.SetRef(boss, "bodyRenderer", bodyRenderer);
            EditorKit.SetRef(boss, "partBreakEffect", kit.Assets.PartBreakFx);
            EditorKit.SetRef(boss, "deathEffect", kit.Assets.PartBreakFx);
            EditorKit.SetRef(boss, "corePickupPrefab", kit.Assets.Core);
            root.AddComponent<Hitbox>();
            spec.Parts(root, kit);

            EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ Boss " + spec.Name);
        }

        private static BossAttackData Attack(string path, string id, BossAttackPattern pattern, int waves, int bullets, float angle,
            float interval, int damage, float speed, StringBuilder report)
        {
            return Level1Builder.EnsureAsset<BossAttackData>(path + ".asset", a =>
            {
                a.id = id;
                a.pattern = pattern;
                a.waves = waves;
                a.bulletsPerWave = bullets;
                a.spreadAngle = angle;
                a.waveInterval = interval;
                a.damage = damage;
                a.bulletSpeed = speed;
            }, report);
        }

        private static BodyPartData Part(string path, string id, string displayName, string blocked, StringBuilder report)
        {
            return Level1Builder.EnsureAsset<BodyPartData>(path + ".asset", p =>
            {
                p.partId = id;
                p.displayName = displayName;
                p.maxHp = 200;
                p.blockedAttack = blocked;
                p.staggerDuration = 1.5f;
            }, report);
        }

        private static Projectile EnsureBullet(string name, string art, EditorKit.Sprites sprites, bool jam, StringBuilder report,
            float pixelsPerUnit = 68f)
        {
            TestSceneBuilder.EnsureBulletPrefab(name, GameLayers.EnemyBullet, Color.white, sprites.Circle, report);
            string path = Paths.Prefabs + "/" + name + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.GetComponent<SpriteRenderer>().sprite = ArtInstaller.Import(Art + "/Combat/" + art + ".png", pixelsPerUnit);
                if (jam && root.GetComponent<SkillJamEffect>() == null)
                {
                    root.AddComponent<SkillJamEffect>();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Projectile>();
        }

        private static HazardZone EnsureZone(string name, string art, float ppu, HazardZone.ZoneKind kind, float radius, Color color,
            StringBuilder report)
        {
            string path = Paths.Prefabs + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && existing.GetComponent<HazardZone>() != null)
            {
                return existing.GetComponent<HazardZone>();
            }

            var root = new GameObject(name);
            EditorKit.AddSprite(root, ArtInstaller.Import(Art + "/Combat/" + art + ".png", ppu), color, -20);
            var zone = root.AddComponent<HazardZone>();
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("kind").enumValueIndex = (int)kind;
            serialized.FindProperty("radius").floatValue = radius;
            serialized.FindProperty("color").colorValue = color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            GameObject prefab = EditorKit.SavePrefab(root, path);
            report.AppendLine("✔ " + name);
            return prefab.GetComponent<HazardZone>();
        }

        // =====================================================================
        // 數值（SRS §3）
        // =====================================================================

        private static void Melee(EnemyData d, float speed)
        {
            d.maxHp = 30;
            d.moveSpeed = speed;
            d.contactDamage = 8;
            d.coreDropMin = 1;
            d.coreDropMax = 2;
        }

        private static void Ranged(EnemyData d, float speed, float bulletSpeed, float interval, float range)
        {
            d.maxHp = 20;
            d.moveSpeed = speed;
            d.contactDamage = 8;
            d.coreDropMin = 1;
            d.coreDropMax = 2;
            Shots(d, 5, bulletSpeed, interval, range);
        }

        private static void Special(EnemyData d, float speed)
        {
            d.maxHp = 60;
            d.moveSpeed = speed;
            d.contactDamage = 10;
            d.coreDropMin = 5;
            d.coreDropMax = 5;
        }

        private static void Elite(EnemyData d, float speed, int contact)
        {
            d.maxHp = 150;
            d.moveSpeed = speed;
            d.contactDamage = contact;
            d.coreDropMin = 5;
            d.coreDropMax = 5;
        }

        private static void Shots(EnemyData d, int damage, float speed, float interval, float range)
        {
            d.bulletDamage = damage;
            d.bulletSpeed = speed;
            d.fireInterval = interval;
            d.attackRange = range;
        }

        private static void Keep(EnemyData d, float min, float max)
        {
            d.keepDistanceMin = min;
            d.keepDistanceMax = max;
        }

        private static void Ability(EnemyData d, int damage, float cooldown, float windup, float duration, float range)
        {
            d.abilityDamage = damage;
            d.abilityCooldown = cooldown;
            d.abilityWindup = windup;
            d.abilityDuration = duration;
            d.abilityRange = range;
        }

        // =====================================================================
        // 行為元件
        // =====================================================================

        private static void Set(Object target, Action<SerializedObject> edit)
        {
            var serialized = new SerializedObject(target);
            edit(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddShooter(GameObject root, Projectile bullet, int count)
        {
            var shooter = root.AddComponent<RangedShootBehaviour>();
            EditorKit.SetRef(shooter, "bulletPrefab", bullet);
            EditorKit.SetInt(shooter, "bulletsPerShot", count);
        }

        private static void AddDash(GameObject root, float distance, float speed, int count, bool snap, float recover)
        {
            Set(root.AddComponent<DashBehaviour>(), s =>
            {
                s.FindProperty("dashDistance").floatValue = distance;
                s.FindProperty("dashSpeed").floatValue = speed;
                s.FindProperty("dashCount").intValue = count;
                s.FindProperty("snapToEight").boolValue = snap;
                s.FindProperty("recoverTime").floatValue = recover;
            });
        }

        private static void AddBeam(GameObject root, BeamBehaviour.BeamEffect effect, float width, Color color, bool active)
        {
            var beam = root.AddComponent<BeamBehaviour>();
            Sprite bind = effect == BeamBehaviour.BeamEffect.Bind ? ArtInstaller.Import(Art + "/Combat/bind_chain.png", 170f) : null;
            Set(beam, s =>
            {
                s.FindProperty("effect").enumValueIndex = (int)effect;
                s.FindProperty("width").floatValue = width;
                s.FindProperty("color").colorValue = color;
                s.FindProperty("bindSprite").objectReferenceValue = bind;
            });
            beam.enabled = active;
        }

        private static void AddExplode(GameObject root, float trigger, float fuse, float radius, Color color)
        {
            Set(root.AddComponent<ExplodeBehaviour>(), s =>
            {
                s.FindProperty("triggerDistance").floatValue = trigger;
                s.FindProperty("fuseSeconds").floatValue = fuse;
                s.FindProperty("radius").floatValue = radius;
                s.FindProperty("color").colorValue = color;
            });
        }

        private static void AddZone(GameObject root, HazardZone prefab, ZoneLayerBehaviour.Placement placement, float lifetime)
        {
            Set(root.AddComponent<ZoneLayerBehaviour>(), s =>
            {
                s.FindProperty("zonePrefab").objectReferenceValue = prefab;
                s.FindProperty("placement").enumValueIndex = (int)placement;
                s.FindProperty("lifetime").floatValue = lifetime;
            });
        }

        private static void AddDecoys(GameObject root, int count, int hp, float cooldown, float lifetime, float orbit, float radius)
        {
            Set(root.AddComponent<DecoyCaster>(), s =>
            {
                s.FindProperty("count").intValue = count;
                s.FindProperty("decoyHp").intValue = hp;
                s.FindProperty("cooldown").floatValue = cooldown;
                s.FindProperty("lifetime").floatValue = lifetime;
                s.FindProperty("orbitRadius").floatValue = orbit;
                s.FindProperty("colliderRadius").floatValue = radius;
            });
        }

        private static void AddFrontShield(GameObject root)
        {
            GameObject shield = EditorKit.Child(root, "Shield", Vector2.zero, Vector2.one);
            var box = shield.AddComponent<BoxCollider2D>();
            box.offset = new Vector2(0.82f, 0f);
            box.size = new Vector2(0.28f, 1.6f);
            SpriteRenderer visual = EditorKit.AddSprite(shield, ArtInstaller.Import(Art + "/Combat/shield_front.png", 104f),
                new Color(1f, 1f, 1f, 0.95f), 12);
            Set(shield.AddComponent<ShieldBlocker>(), s =>
            {
                s.FindProperty("mode").enumValueIndex = (int)ShieldBlocker.ShieldMode.Front;
                s.FindProperty("durability").intValue = 60;
                s.FindProperty("downSeconds").floatValue = 5f;
                s.FindProperty("visual").objectReferenceValue = visual;
            });
        }

        private static void AddRingShield(GameObject root)
        {
            GameObject shield = EditorKit.Child(root, "QuantumShield", Vector2.zero, Vector2.one);
            var circle = shield.AddComponent<CircleCollider2D>();
            circle.radius = 2.9f;
            circle.isTrigger = true; // 子彈會被擋，玩家不會被推開
            SpriteRenderer visual = EditorKit.AddSprite(shield, ArtInstaller.Import(Art + "/Combat/shield_ring.png", 82f),
                new Color(1f, 1f, 1f, 0.9f), 18);
            Set(shield.AddComponent<ShieldBlocker>(), s =>
            {
                s.FindProperty("mode").enumValueIndex = (int)ShieldBlocker.ShieldMode.Ring;
                s.FindProperty("durability").intValue = 120;
                s.FindProperty("downSeconds").floatValue = 12f;
                s.FindProperty("upSeconds").floatValue = 7f;
                s.FindProperty("visual").objectReferenceValue = visual;
            });
        }

        private static void AddSummon(GameObject root)
        {
            EditorKit.SetRefs(root.AddComponent<BossSummon>(), "prefabs", new Object[]
            {
                LoadEnemy("Enemy_ReplicatingWorm"), LoadEnemy("Enemy_Sentinel"), LoadEnemy("Enemy_GarbageCollector")
            });
        }
    }
}
