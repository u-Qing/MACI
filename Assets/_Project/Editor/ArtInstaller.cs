using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 選單 CyberInvasion/7：把 Art/Game 的圖片與 Audio 的音樂音效套用到選單 1–4 建立的 prefab 與場景。
    /// 先由 P2Builder 建立 24 種怪物、五關地圖、小地圖與技能樹，再由 CharacterInstaller 套用分層動畫，
    /// 並加入設定畫面、F1 效能監看與 Boss 第二階段（M4Builder）。可以重複執行。
    /// </summary>
    public static class ArtInstaller
    {
        private const string Game = Paths.Art + "/Game";
        private const string Icons = Paths.Resources + "/SkillIcons";
        private const string PerkIcons = Paths.Resources + "/PerkIcons";
        private const int RunSounds = 35; // Resources/Sfx：精準閃避與強化 3 個、怪物 Boss 與場景 32 個

        // 閃白由 Flash 圖層負責；底色略暗，Boss 蓄力時 BossController 的明暗閃爍才看得出來。
        private static readonly Color Tint = new Color(0.88f, 0.88f, 0.88f, 1f);

        // 順序必須和 Sfx、MusicTrack 列舉相同。
        private static readonly string[] SfxFiles =
        {
            "sfx_shoot", "sfx_hit", "sfx_hurt", "sfx_dodge", "sfx_enemy_die", "sfx_part_break", "sfx_boss_die", "sfx_pickup",
            "sfx_shockwave", "sfx_shield", "sfx_overload", "sfx_unlock", "sfx_click", "sfx_hover", "sfx_gate",
            "sfx_victory", "sfx_defeat", "sfx_warning", "sfx_heal", "sfx_achievement", "sfx_low_hp"
        };

        private static readonly string[] MusicFiles = { "bgm_menu", "bgm_battle", "bgm_boss", "bgm_boss_phase2" };

        private static readonly string[] ActiveSkillIds = { "skill_shockwave", "skill_shield", "skill_overload" };

        private static readonly string[] AllSkillIds =
        {
            "skill_shockwave", "skill_shield", "skill_overload", "skill_armor", "skill_power", "skill_magnet",
            "skill_aftershock", "skill_barrier", "skill_overclock", "skill_nanites", "skill_rapid", "skill_light"
        };

        [MenuItem("CyberInvasion/7. 套用 M4＋P2＋P3 內容（怪物、地圖、關卡、美術、介面、音效、設定）", priority = 7)]
        public static void Apply()
        {
            if (EditorApplication.isPlaying)
            {
                EditorKit.Dialog("請先停止播放", "停止 Play Mode 後再執行。", "確定");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var report = new StringBuilder();
            try
            {
                AssetDatabase.Refresh();
                foreach (string id in AllSkillIds)
                {
                    Import(Icons + "/" + id + ".png", 256f);
                }

                foreach (Perk perk in PerkRules.All)
                {
                    Import(PerkIcons + "/" + perk.Id + ".png", 100f);
                }

                UIBuilder.Prepare(report);
                P2Builder.Build(report);

                DeathGhost ghost = CharacterInstaller.EnsureGhostPrefab(report);
                EditPrefab("Player", report, root =>
                {
                    CharacterInstaller.SetupPlayer(root);
                    Transform shield = root.transform.Find("ShieldVisual"); // 圓環佔位圖換成能量罩，直徑一樣是 1 單位
                    if (shield != null)
                    {
                        shield.GetComponent<SpriteRenderer>().sprite = Import(Game + "/Combat/shield_bubble.png", 256f);
                    }
                });
                EditPrefab("Enemy_TrojanHorse", report, root =>
                    CharacterInstaller.SetupEnemy(root, "trojan_horse", 170f, Tint, new Vector2(0.026f, 0.02f), -0.46f, ghost));
                EditPrefab("Enemy_PacketBlocker", report, root =>
                    CharacterInstaller.SetupEnemy(root, "packet_blocker", 170f, Tint, new Vector2(0.045f, 0.035f), -0.48f, ghost));
                EditPrefab("Enemy_ZombieProcess", report, root =>
                    CharacterInstaller.SetupEnemy(root, "zombie_process", 175f, Tint, new Vector2(0.035f, 0.03f), -0.5f, ghost));
                EditPrefab("Enemy_MitmSniper", report, root =>
                    CharacterInstaller.SetupEnemy(root, "mitm_sniper", 165f, Tint, new Vector2(0.05f, 0.045f), -0.5f, ghost));
                EditPrefab("Boss_NeuronCore", report, root =>
                {
                    CharacterInstaller.SetupBoss(root, "neuron_core", 396.2f, Tint,
                        new[] { "Part_LeftSynapse", "Part_RightSynapse" }, "synapse_node");
                    HideRenderer(root.transform, "Nucleus"); // 眼睛已經畫在臉部圖層
                    M4Builder.EnsureSecondPhase(root, report);
                });
                EditPrefab("Boss_RansomMother", report, root =>
                {
                    CharacterInstaller.SetupBoss(root, "ransom_mother", 313.5f, Tint,
                        new[] { "Part_LeftLock", "Part_RightLock" }, "crypto_lock");
                    HideRenderer(root.transform, "Cipher");
                    M4Builder.EnsureSecondPhase(root, report);
                });

                foreach (MonsterFactory.Spec spec in MonsterFactory.Enemies)
                {
                    DressEnemy(spec, ghost, report);
                }

                DressEnemy(MonsterFactory.SmallWormSpec, ghost, report);
                foreach (MonsterFactory.BossSpec spec in MonsterFactory.Bosses)
                {
                    EditPrefab(spec.Prefab, report, root =>
                    {
                        CharacterInstaller.SetupBoss(root, spec.File, spec.PixelsPerUnit, Tint, spec.PartObjects, spec.PartFile);
                        M4Builder.EnsureSecondPhase(root, report);
                    });
                }

                P3Builder.Build(report); // 守關者由套好美術的 Boss 複製

                EditPrefab("PlayerBullet", report, root =>
                {
                    Replace(root.transform, null, Import(Game + "/Combat/bullet_player.png", 68f), Color.white);
                    AddSpawnSound(root, Sfx.Shoot);
                });
                EditPrefab("SniperBullet", report, root =>
                    Replace(root.transform, null, Import(Game + "/Combat/bullet_sniper.png", 68f), Color.white));
                EditPrefab("FX_EnemyDeath", report, root =>
                {
                    AddSpawnSound(root, Sfx.EnemyDie);
                    DressBurst(root, 3);
                });
                EditPrefab("FX_PartBreak", report, root =>
                {
                    AddSpawnSound(root, Sfx.PartBreak);
                    DressBurst(root, 4);
                });
                EditPrefab("EnemyBullet", report, root =>
                    Replace(root.transform, null, Import(Game + "/Combat/bullet_enemy.png", 68f), Color.white));
                EditPrefab("BossBullet", report, root =>
                    Replace(root.transform, null, Import(Game + "/Combat/bullet_boss.png", 68f), Color.white));
                EditPrefab("Pickup_Core", report, root =>
                    Replace(root.transform, "Visual", Import(Game + "/Combat/energy_core.png", 76f), Color.white));

                EditPrefab("UI_Gameplay", report, root =>
                {
                    AddHudIcons(root);
                    AddFrame(root.transform.Find("HUD/HpBar"), 3f, false);
                    AddFrame(root.transform.Find("HUD/BossBar/Back"), 3f, false);
                    StyleButtons(root);
                    UIBuilder.Gameplay(root);
                });
                EditPrefab("UI_Result", report, root =>
                {
                    StyleButtons(root);
                    UIBuilder.Result(root);
                });
                EditPrefabAt(Paths.Resources + "/_Systems.prefab", "_Systems（AudioManager、PerfMonitor）", report, root =>
                {
                    InstallAudio(root);
                    M4Builder.InstallPerfMonitor(root);
                    UIBuilder.Loading(root);
                });

                // 開啟場景會釋放沒有被引用的資產，所以圖片一律在場景開啟之後才載入。
                for (int level = 1; level <= 5; level++)
                {
                    EditScene("Level" + level, report, ReplaceCrosshair);
                }

                EditScene("Sandbox", report, ReplaceCrosshair);
                EditScene("Sandbox", report, P3Builder.AddGuardiansToLab);
                EditScene("MainMenu", report, DressMainMenu);
                EditScene("LevelSelect", report, DressLevelSelect);
                EditScene("MainMenu", report, UIBuilder.MainMenu); // 版面最後才套用，蓋過上面的預設位置
                EditScene("LevelSelect", report, UIBuilder.LevelSelect);
                AddCredits(report);

                AssetDatabase.SaveAssets();
                Debug.Log("[CyberInvasion] M4＋P2＋P3 內容套用結果\n" + report);
                EditorKit.Dialog("套用 M4＋P2＋P3 內容", "完成。詳細清單在 Console。\n開啟 MainMenu 場景按 Play 開始測試。", "確定");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorKit.Dialog("套用失敗", exception.Message + "\n\n已完成：\n" + report, "確定");
            }
        }

        private static void DressEnemy(MonsterFactory.Spec spec, DeathGhost ghost, StringBuilder report)
        {
            EditPrefab(spec.Prefab, report, root => CharacterInstaller.SetupEnemy(root, spec.File, 170f, Tint,
                new Vector2(0.035f, 0.028f), -0.575f * spec.Size, ghost, 1.19f * spec.Size));
        }

        // ---------------- 匯入 ----------------

        internal static Sprite Import(string path, float pixelsPerUnit)
        {
            return Import(path, pixelsPerUnit, 0f);
        }

        /// <param name="border">九宮格邊框（像素），0 表示不用。</param>
        /// <param name="fullRect">會以 Sliced 或 Tiled 縮放的圖片要用完整矩形網格，否則 Unity 會警告顯示可能不正確。</param>
        internal static Sprite Import(string path, float pixelsPerUnit, float border, bool fullRect = false)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new FileNotFoundException("找不到圖片：" + path + "。請確認壓縮檔已解壓到專案根目錄。");
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            const TextureWrapMode wrap = TextureWrapMode.Clamp;
            Vector4 borders = Vector4.one * border;
            SpriteMeshType mesh = border > 0f || fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;

            if (settings.textureType != TextureImporterType.Sprite ||
                settings.spriteMode != (int)SpriteImportMode.Single ||
                !Mathf.Approximately(settings.spritePixelsPerUnit, pixelsPerUnit) ||
                !settings.mipmapEnabled || settings.wrapMode != wrap ||
                settings.spriteBorder != borders || settings.spriteMeshType != mesh)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.ReadTextureSettings(settings);
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spritePixelsPerUnit = pixelsPerUnit;
                settings.spriteMeshType = mesh;
                settings.spriteBorder = borders;
                settings.alphaIsTransparency = true;
                settings.mipmapEnabled = true; // 原圖比畫面大，縮小時避免鋸齒
                settings.filterMode = FilterMode.Trilinear;
                settings.wrapMode = wrap;
                importer.SetTextureSettings(settings);
                importer.maxTextureSize = 4096; // 主選單背景寬 2560
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("無法讀取 Sprite：" + path);
            }

            return sprite;
        }

        private static UnityEngine.Object[] ImportClips(string folder, string[] files, string extension, bool music)
        {
            var clips = new UnityEngine.Object[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                string path = Paths.Audio + "/" + folder + "/" + files[i] + extension;
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    throw new FileNotFoundException("找不到音檔：" + path + "。請確認壓縮檔已解壓到專案根目錄。");
                }

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                AudioClipLoadType loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (settings.loadType != loadType)
                {
                    settings.loadType = loadType;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }

                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }

            return clips;
        }

        // ---------------- Prefab ----------------

        private static void EditPrefab(string name, StringBuilder report, Action<GameObject> edit)
        {
            EditPrefabAt(Paths.Prefabs + "/" + name + ".prefab", name, report, edit);
        }

        internal static void EditPrefabAt(string path, string name, StringBuilder report, Action<GameObject> edit)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                report.AppendLine("－ 略過 " + name + "（尚未建立，請先執行選單 1–4）");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                report.AppendLine("✔ " + name);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        internal static SpriteRenderer Replace(Transform root, string childPath, Sprite sprite, Color color)
        {
            Transform target = string.IsNullOrEmpty(childPath) ? root : root.Find(childPath);
            SpriteRenderer renderer = target != null ? target.GetComponent<SpriteRenderer>() : null;
            if (renderer == null)
            {
                throw new InvalidOperationException(root.name + " 找不到 SpriteRenderer：" + childPath);
            }

            renderer.sprite = sprite;
            renderer.color = color;
            return renderer;
        }

        private static void HideRenderer(Transform root, string child)
        {
            Transform target = root.Find(child);
            SpriteRenderer renderer = target != null ? target.GetComponent<SpriteRenderer>() : null;
            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        /// <summary>爆散特效換掉方塊佔位圖：火花用拖尾光條，每 shardEvery 個換成一塊數據碎片；顏色與數量不變。</summary>
        private static void DressBurst(GameObject root, int shardEvery)
        {
            Sprite spark = Import(Game + "/Combat/fx_spark.png", 128f);
            Sprite shard = Import(Game + "/Combat/fx_shard.png", 128f);
            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                int number;
                if (renderer.name.StartsWith("Spark") && int.TryParse(renderer.name.Substring(5), out number))
                {
                    bool piece = number % shardEvery == 0;
                    renderer.sprite = piece ? shard : spark;
                    renderer.transform.localScale = piece ? new Vector3(0.24f, 0.24f, 1f) : new Vector3(0.6f, 0.16f, 1f);
                }
                else if (renderer.name.StartsWith("Bit"))
                {
                    renderer.sprite = shard;
                    renderer.transform.localScale = new Vector3(0.18f, 0.18f, 1f);
                }
            }
        }

        private static void AddSpawnSound(GameObject root, Sfx sound)
        {
            var spawn = root.GetComponent<SfxOnSpawn>();
            if (spawn == null)
            {
                spawn = root.AddComponent<SfxOnSpawn>();
            }

            var serialized = new SerializedObject(spawn);
            serialized.FindProperty("sound").enumValueIndex = (int)sound;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InstallAudio(GameObject systems)
        {
            var audio = systems.GetComponent<AudioManager>();
            if (audio == null)
            {
                audio = systems.AddComponent<AudioManager>();
            }

            EditorKit.SetRefs(audio, "musicClips", ImportClips("Music", MusicFiles, ".ogg", true));
            EditorKit.SetRefs(audio, "sfxClips", ImportClips("SFX", SfxFiles, ".wav", false));
        }

        // ---------------- 介面 ----------------

        private static void StyleButtons(GameObject root)
        {
            Sprite sprite = Import(Game + "/UI/ui_button.png", 100f, 60f);
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<ButtonSfx>() == null)
                {
                    button.gameObject.AddComponent<ButtonSfx>();
                }

                if (button.GetComponent<LevelCardView>() != null)
                {
                    AddFrame(button.transform, 1f, true); // 關卡卡片的底色由程式控制，只加外框
                    continue;
                }

                var image = button.targetGraphic as Image;
                if (image == null)
                {
                    continue;
                }

                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1.6f;
                image.color = Color.white;
                ColorBlock colors = button.colors;
                colors.normalColor = new Color(0.85f, 0.9f, 0.95f, 1f);
                colors.highlightedColor = Color.white;
                colors.selectedColor = Color.white;
                colors.pressedColor = new Color(0.6f, 0.7f, 0.8f, 1f);
                colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.7f);
                button.colors = colors;
            }
        }

        /// <param name="behind">true 時放在文字後面。</param>
        internal static void AddFrame(Transform target, float thinner, bool behind)
        {
            if (target == null)
            {
                return;
            }

            Transform existing = target.Find("Frame");
            Image frame = existing != null ? existing.GetComponent<Image>()
                : TestSceneBuilder.UIImage(target.gameObject, "Frame", null, Color.white);
            frame.sprite = Import(Game + "/UI/ui_frame.png", 100f, 32f);
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.pixelsPerUnitMultiplier = thinner;
            TestSceneBuilder.Stretch(frame.gameObject, 0f);
            if (behind)
            {
                frame.transform.SetAsFirstSibling();
            }
        }

        /// <summary>背景圖寬 21:9；16:9 時等比例放大並裁掉左右，不會變形。</summary>
        private static void SetBackdrop(Image image, string file, Color color)
        {
            image.sprite = Import(Game + "/UI/" + file + ".png", 100f);
            image.type = Image.Type.Simple;
            image.color = color;
            var fitter = image.GetComponent<AspectRatioFitter>();
            if (fitter == null)
            {
                fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            }

            fitter.aspectRatio = 2560f / 1080f;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }

        /// <summary>在全螢幕面板的最底層加一張背景圖（面板改為不透明，後面的內容才不會透出來）。</summary>
        internal static void AddPanelArt(Transform panel, Color color)
        {
            Image background = panel != null ? panel.GetComponent<Image>() : null;
            if (background == null)
            {
                return;
            }

            background.color = new Color(0.02f, 0.03f, 0.08f, 1f);
            Transform existing = panel.Find("Art");
            Image art = existing != null ? existing.GetComponent<Image>()
                : TestSceneBuilder.UIImage(panel.gameObject, "Art", null, color);
            art.transform.SetAsFirstSibling();
            SetBackdrop(art, "bg_select", color);
        }

        private static bool DressMainMenu(Scene scene)
        {
            GameObject ui = TestSceneBuilder.FindRoot(scene, "UI_MainMenu");
            if (ui == null)
            {
                return false;
            }

            Transform background = ui.transform.Find("Background");
            if (background != null)
            {
                SetBackdrop(background.GetComponent<Image>(), "bg_menu", Color.white);
            }

            Transform stripe = ui.transform.Find("Stripe");
            if (stripe != null)
            {
                stripe.gameObject.SetActive(false); // 佔位用的橫線
            }

            M4Builder.BuildSettings(ui);
            AddPanelArt(ui.transform.Find("Credits/Panel"), new Color(0.4f, 0.4f, 0.45f, 1f));
            StyleButtons(ui);
            return true;
        }

        private static bool DressLevelSelect(Scene scene)
        {
            GameObject ui = TestSceneBuilder.FindRoot(scene, "UI_LevelSelect");
            if (ui == null)
            {
                return false;
            }

            Transform background = ui.transform.Find("Background");
            if (background != null)
            {
                SetBackdrop(background.GetComponent<Image>(), "bg_select", Color.white);
            }

            AddPanelArt(ui.transform.Find("SkillTree/Panel"), new Color(0.6f, 0.6f, 0.65f, 1f));
            StyleButtons(ui);
            return true;
        }

        private static void AddHudIcons(GameObject root)
        {
            var hud = root.GetComponentInChildren<HUD>(true);
            if (hud == null)
            {
                throw new InvalidOperationException("UI_Gameplay 找不到 HUD");
            }

            var serialized = new SerializedObject(hud);
            SerializedProperty masks = serialized.FindProperty("skillCooldownMasks");
            SerializedProperty labels = serialized.FindProperty("skillLabels");
            if (masks == null || labels == null)
            {
                throw new InvalidOperationException("HUD 找不到 skillCooldownMasks 或 skillLabels 欄位");
            }

            for (int i = 0; i < ActiveSkillIds.Length && i < masks.arraySize; i++)
            {
                var mask = masks.GetArrayElementAtIndex(i).objectReferenceValue as Image;
                if (mask == null)
                {
                    continue;
                }

                GameObject slot = mask.transform.parent.gameObject;
                Transform existing = slot.transform.Find("Icon");
                Image icon = existing != null ? existing.GetComponent<Image>()
                    : TestSceneBuilder.UIImage(slot, "Icon", null, Color.white);
                icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Icons + "/" + ActiveSkillIds[i] + ".png");
                icon.preserveAspect = true;
                TestSceneBuilder.Stretch(icon.gameObject, 2f);
                icon.transform.SetAsFirstSibling(); // 放在冷卻遮罩底下

                // 文字移到格子下方，才不會蓋住圖示。
                var label = i < labels.arraySize ? labels.GetArrayElementAtIndex(i).objectReferenceValue as TMP_Text : null;
                if (label != null)
                {
                    TestSceneBuilder.Place(label.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -2f), new Vector2(116f, 30f));
                    label.enableAutoSizing = false;
                    label.fontSize = 20f;
                }
            }
        }

        // ---------------- 場景 ----------------

        internal static void EditScene(string name, StringBuilder report, Func<Scene, bool> edit)
        {
            string path = Paths.Scene(name);
            if (!File.Exists(path))
            {
                report.AppendLine("－ 略過場景 " + name + "（不存在）");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!edit(scene))
            {
                report.AppendLine("－ 場景 " + name + " 沒有要套用的物件");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("✔ 場景 " + name);
        }

        private static bool ReplaceCrosshair(Scene scene)
        {
            Sprite sprite = Import(Game + "/Combat/crosshair.png", 100f);
            bool found = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Crosshair crosshair in root.GetComponentsInChildren<Crosshair>(true))
                {
                    var renderer = crosshair.GetComponent<SpriteRenderer>();
                    if (renderer != null)
                    {
                        renderer.sprite = sprite;
                        renderer.color = Color.white;
                        found = true;
                    }
                }
            }

            return found;
        }

        // ---------------- 製作群 ----------------

        private static void AddCredits(StringBuilder report)
        {
            var credits = AssetDatabase.LoadAssetAtPath<CreditsData>(Paths.Data + "/Credits.asset");
            if (credits == null || credits.sections == null)
            {
                report.AppendLine("－ 略過製作群（Credits.asset 不存在）");
                return;
            }

            string[] additions =
            {
                "角色、怪物、場景、劇情、介面與技能圖示｜第 14 組，過程中由 AI 協助製作（Claude）｜art_source｜自製",
                "背景音樂 4 首、音效 " + (SfxFiles.Length + RunSounds) + " 個、環境音 5 段｜第 14 組，過程中由 AI 協助製作（Claude 編寫合成程式）｜audio_source｜自製"
            };
            foreach (CreditsSection section in credits.sections)
            {
                if (section == null || section.heading == null || !section.heading.StartsWith("素材"))
                {
                    continue;
                }

                var lines = new List<string>(section.lines ?? new string[0]);
                lines.RemoveAll(text => text != null && text.StartsWith("角色、怪物、技能圖示等遊戲圖片")); // 第一批的舊寫法
                lines.RemoveAll(text => text != null && (text.StartsWith("角色、怪物、場景、") || text.StartsWith("背景音樂 4 首"))); // 內容會變，重新加入
                foreach (string addition in additions)
                {
                    if (!lines.Contains(addition))
                    {
                        lines.Add(addition);
                    }
                }

                section.lines = lines.ToArray();
                EditorUtility.SetDirty(credits);
                report.AppendLine("✔ 製作群");
                return;
            }

            report.AppendLine("－ 製作群找不到「素材」段落，請手動加入圖片與音樂來源");
        }
    }
}
