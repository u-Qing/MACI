using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// P3 內容，由選單 CyberInvasion/7 在美術套用之後呼叫：
    /// 把前四關的 Boss prefab 複製成守關者（HP 500、部位 80、傷害七成且最多 12、只有第一階段、體型 0.8），
    /// 放進第五關的抽選池（FR-1.3）；第 3 關抽第 1、2 關的 Boss，第 4 關抽第 1–3 關的（FR-10.8）。守關者 prefab 每次都由原本的 Boss 重建，外觀與招式會跟著 Boss 更新；
    /// 數值資產在 Data/Boss/Guardian，已存在就不覆蓋，可以直接調整。
    /// </summary>
    internal static class P3Builder
    {
        private const float Scale = 0.8f;
        private static readonly string[] Sources = { "Boss_NeuronCore", "Boss_RansomMother", "Boss_ByzantineCore", "Boss_QuantumMother" };
        private static readonly Color BodyTint = new Color(0.9f, 0.76f, 0.55f, 1f);

        private static string Folder
        {
            get { return Level1Builder.BossDataDir + "/Guardian"; }
        }

        private static string PrefabPath(string source)
        {
            return Paths.Prefabs + "/" + source.Replace("Boss_", "Guardian_") + ".prefab";
        }

        internal static void Build(StringBuilder report)
        {
            EditorKit.EnsureFolder(Folder);
            foreach (string source in Sources)
            {
                BuildGuardian(source, report);
            }

            AssetDatabase.SaveAssets();
            BossController[] guardians = LoadGuardians();
            SetBosses(report);
            SetPool(3, guardians, 2, report);
            SetPool(4, guardians, 3, report);
            SetPool(5, guardians, guardians.Length, report);
        }

        /// <summary>每一關記住自己的 Boss prefab，Boss 連戰用（FR-10.15）。</summary>
        private static void SetBosses(StringBuilder report)
        {
            for (int i = 0; i < P2Builder.BossPrefabs.Length; i++)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelData>(Level1Builder.LevelDataDir + "/Level" + (i + 1) + ".asset");
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(Paths.Prefabs + "/" + P2Builder.BossPrefabs[i] + ".prefab");
                var boss = go != null ? go.GetComponent<BossController>() : null;
                if (level == null || boss == null)
                {
                    throw new InvalidOperationException("找不到第 " + (i + 1) + " 關的資料或 Boss prefab。");
                }

                level.bossPrefab = boss;
                EditorUtility.SetDirty(level);
            }

            report.AppendLine("✔ Boss 連戰：" + P2Builder.BossPrefabs.Length + " 隻");
        }

        /// <summary>前 count 隻守關者（依關卡順序）放進第 number 關的抽選池。</summary>
        private static void SetPool(int number, BossController[] guardians, int count, StringBuilder report)
        {
            string file = "Level" + number + ".asset";
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(Level1Builder.LevelDataDir + "/" + file);
            if (level == null)
            {
                throw new InvalidOperationException("找不到 " + file + "。");
            }

            level.guardianPool = new BossController[count];
            Array.Copy(guardians, level.guardianPool, count);
            EditorUtility.SetDirty(level);
            report.AppendLine("✔ 第 " + number + " 關：守關者抽選池 " + count + " 隻");
        }

        private static BossController[] LoadGuardians()
        {
            var guardians = new List<BossController>();
            foreach (string source in Sources)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(source));
                var boss = go != null ? go.GetComponent<BossController>() : null;
                if (boss == null)
                {
                    throw new InvalidOperationException("找不到守關者 prefab：" + PrefabPath(source));
                }

                guardians.Add(boss);
            }

            return guardians.ToArray();
        }

        /// <summary>Sandbox 的怪物測試場加上四隻守關者（TC-LVL-10、TC-ENM-03）。</summary>
        internal static bool AddGuardiansToLab(Scene scene)
        {
            GameObject go = TestSceneBuilder.FindRoot(scene, "MonsterLab");
            var lab = go != null ? go.GetComponent<MonsterLab>() : null;
            if (lab == null)
            {
                return false;
            }

            BossController[] guardians = LoadGuardians();
            var references = new Object[guardians.Length];
            for (int i = 0; i < guardians.Length; i++)
            {
                references[i] = guardians[i];
            }

            EditorKit.SetRefs(lab, "guardians", references);
            return true;
        }

        private static void BuildGuardian(string source, StringBuilder report)
        {
            string sourcePath = Paths.Prefabs + "/" + source + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath) == null)
            {
                throw new InvalidOperationException("找不到 Boss prefab：" + sourcePath);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(sourcePath);
            try
            {
                root.name = source.Replace("Boss_", "Guardian_");
                root.transform.localScale = new Vector3(Scale, Scale, 1f);
                var boss = root.GetComponent<BossController>();
                EnemyData data = Copy(boss.Data, d =>
                {
                    d.id = boss.Data.id + "_guardian";
                    d.displayName = "守關者 " + boss.Data.displayName;
                    d.maxHp = GuardianRules.MaxHp;
                    d.contactDamage = GuardianRules.Damage(boss.Data.contactDamage);
                    d.coreDropMin = GuardianRules.CoreDrop;
                    d.coreDropMax = GuardianRules.CoreDrop;
                });

                SetPhase(boss);
                EditorKit.SetRef(boss, "data", data);
                SetBool(boss, "guardian", true);
                SetBool(boss, "activateOnStart", true);

                foreach (BodyPart part in root.GetComponentsInChildren<BodyPart>(true))
                {
                    EditorKit.SetRef(part, "data", Copy(part.Data, p => p.maxHp = GuardianRules.PartHp));
                }

                var shield = root.GetComponentInChildren<ShieldBlocker>(true);
                if (shield != null)
                {
                    EditorKit.SetInt(shield, "durability", 60);
                    EditorKit.SetFloat(shield, "upSeconds", 4f);
                }

                var decoys = root.GetComponent<DecoyCaster>();
                if (decoys != null)
                {
                    EditorKit.SetInt(decoys, "decoyHp", 30);
                }

                Dress(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(source));
                report.AppendLine("✔ " + data.displayName);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>只留第一階段，招式內容不變、傷害下修。</summary>
        private static void SetPhase(BossController boss)
        {
            var serialized = new SerializedObject(boss);
            SerializedProperty phases = serialized.FindProperty("phases");
            var first = phases.arraySize > 0 ? phases.GetArrayElementAtIndex(0).objectReferenceValue as BossPhaseData : null;
            if (first == null)
            {
                throw new InvalidOperationException(boss.name + " 沒有第一階段資料");
            }

            var attacks = new BossAttackData[first.attacks.Length];
            for (int i = 0; i < attacks.Length; i++)
            {
                attacks[i] = Copy(first.attacks[i], a => a.damage = GuardianRules.Damage(a.damage));
            }

            BossPhaseData phase = Copy(first, p => p.attacks = attacks);
            phases.arraySize = 1;
            phases.GetArrayElementAtIndex(0).objectReferenceValue = phase;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Dress(GameObject root)
        {
            Transform body = root.transform.Find("Body");
            var bodyRenderer = body != null ? body.GetComponent<SpriteRenderer>() : null;
            if (bodyRenderer != null)
            {
                bodyRenderer.color = BodyTint;
            }

            GameObject sigil = EditorKit.Child(root, "GuardianSigil", new Vector2(0f, -1.5f), Vector2.one);
            SpriteRenderer renderer = EditorKit.AddSprite(sigil,
                ArtInstaller.Import(Paths.Art + "/Game/Combat/guardian_sigil.png", 100f), Color.white, 2);
            EditorKit.SetRef(root.AddComponent<GuardianMark>(), "sigil", renderer);
        }

        private static void SetBool(Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new InvalidOperationException(target.GetType().Name + " 找不到欄位 " + field);
            }

            property.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>複製一份資料資產到 Guardian 資料夾；已存在就直接使用，不蓋掉調整過的數值。</summary>
        private static T Copy<T>(T source, Action<T> edit) where T : ScriptableObject
        {
            if (source == null)
            {
                throw new InvalidDataException("守關者的來源資料是空的（" + typeof(T).Name + "）");
            }

            string path = Folder + "/Guardian_" + source.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T copy = Object.Instantiate(source);
            copy.name = "Guardian_" + source.name;
            edit(copy);
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }
    }
}
