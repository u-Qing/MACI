using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// M4 的內容（T25、T26），由選單 CyberInvasion/7 呼叫：
    /// - _Systems 加上 PerfMonitor（F1 效能監看）
    /// - MainMenu 加上「設定」按鈕與設定畫面（主音量、Bloom）
    /// - 兩隻 Boss 加上第二階段（FR-4.3、TC-BRK-05）：總 HP 低於 50% 時出招更密、移動更快
    /// 已存在就略過；想重建就刪掉 UI_MainMenu 底下的 Settings 與 MainMenu/Settings 再執行。
    /// </summary>
    internal static class M4Builder
    {
        private static readonly Color Dark = new Color(0.03f, 0.06f, 0.13f, 0.95f);

        internal static void InstallPerfMonitor(GameObject systems)
        {
            if (systems.GetComponent<PerfMonitor>() == null)
            {
                systems.AddComponent<PerfMonitor>();
            }
        }

        /// <summary>
        /// 由第一階段的資料複製出第二階段：間隔 ×0.75、移速 ×1.35；連射多 2 發、扇形多 2 顆、環狀多 1 輪、螺旋多 8 輪。
        /// 招式 id 不變，部位破壞封鎖的招式在第二階段一樣被封鎖；單發傷害不變。
        /// </summary>
        internal static void EnsureSecondPhase(GameObject bossRoot, StringBuilder report)
        {
            var boss = bossRoot.GetComponent<BossController>();
            if (boss == null)
            {
                return;
            }

            var serialized = new SerializedObject(boss);
            SerializedProperty phases = serialized.FindProperty("phases");
            var first = phases.arraySize > 0 ? phases.GetArrayElementAtIndex(0).objectReferenceValue as BossPhaseData : null;
            if (first == null || phases.arraySize > 1)
            {
                return;
            }

            string firstPath = AssetDatabase.GetAssetPath(first);
            string folder = Path.GetDirectoryName(firstPath).Replace('\\', '/');
            string secondPath = folder + "/" + Path.GetFileNameWithoutExtension(firstPath) + "_HP50.asset";
            var second = AssetDatabase.LoadAssetAtPath<BossPhaseData>(secondPath);
            if (second == null)
            {
                second = ScriptableObject.CreateInstance<BossPhaseData>();
                second.hpThreshold = 0.5f;
                second.attackInterval = first.attackInterval * 0.75f;
                second.moveSpeed = first.moveSpeed * 1.35f;
                second.attacks = new BossAttackData[first.attacks.Length];
                for (int i = 0; i < first.attacks.Length; i++)
                {
                    second.attacks[i] = EnsureStrongerAttack(first.attacks[i], folder);
                }

                AssetDatabase.CreateAsset(second, secondPath);
            }

            phases.arraySize = 2;
            phases.GetArrayElementAtIndex(1).objectReferenceValue = second;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("✔ " + bossRoot.name + " 第二階段（HP < 50%）");
        }

        private static BossAttackData EnsureStrongerAttack(BossAttackData source, string folder)
        {
            if (source == null)
            {
                return null;
            }

            string path = folder + "/" + source.name + "_HP50.asset";
            var existing = AssetDatabase.LoadAssetAtPath<BossAttackData>(path);
            if (existing != null)
            {
                return existing;
            }

            BossAttackData copy = Object.Instantiate(source);
            copy.name = source.name + "_HP50";
            switch (source.pattern)
            {
                case BossAttackPattern.AimedBurst:
                    copy.waves += 2;
                    break;
                case BossAttackPattern.Spread:
                    copy.bulletsPerWave += 2;
                    break;
                case BossAttackPattern.Radial:
                    copy.waves += 1;
                    break;
                case BossAttackPattern.Spiral:
                    copy.waves += 8;
                    break;
            }

            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        /// <param name="canvas">UI_MainMenu。</param>
        internal static void BuildSettings(GameObject canvas)
        {
            Transform menu = canvas.transform.Find("MainMenu");
            if (menu == null || canvas.transform.Find("Settings") != null)
            {
                return;
            }

            Sprite square = EditorKit.PlaceholderSprites().Square;
            TMP_FontAsset font = EditorKit.FindChineseFont();

            // 主選單：開始、設定、製作群、離開
            Button open = TestSceneBuilder.UIButton(menu.gameObject, "Settings", "設定", new Vector2(0f, -110f), square, font);
            MoveButton(menu, "Credits", -210f);
            MoveButton(menu, "Quit", -310f);

            GameObject holder = TestSceneBuilder.UIObject(canvas, "Settings");
            TestSceneBuilder.Stretch(holder, 0f);
            var ui = holder.AddComponent<SettingsUI>();

            Image panelImage = TestSceneBuilder.UIImage(holder, "Panel", square, Dark);
            panelImage.raycastTarget = true;
            GameObject panel = panelImage.gameObject;
            TestSceneBuilder.Stretch(panel, 0f);

            TMP_Text title = TestSceneBuilder.UIText(panel, "Title", "設定", 80f, font, TextAlignmentOptions.Center);
            Center(title.gameObject, 0f, 320f, 800f, 110f);

            TMP_Text volumeLabel = TestSceneBuilder.UIText(panel, "VolumeLabel", "主音量", 38f, font, TextAlignmentOptions.Left);
            Center(volumeLabel.gameObject, -430f, 120f, 380f, 60f);
            Slider slider = BuildSlider(panel, "Volume", square);
            Center(slider.gameObject, 110f, 120f, 620f, 44f);
            TMP_Text volumeText = TestSceneBuilder.UIText(panel, "VolumeText", "80%", 38f, font, TextAlignmentOptions.Right);
            Center(volumeText.gameObject, 530f, 120f, 160f, 60f);

            TMP_Text bloomLabel = TestSceneBuilder.UIText(panel, "BloomLabel", "泛光效果（Bloom）", 38f, font, TextAlignmentOptions.Left);
            Center(bloomLabel.gameObject, -430f, 0f, 380f, 60f);
            Toggle toggle = BuildToggle(panel, "Bloom", square);
            Center(toggle.gameObject, -168f, 0f, 64f, 64f);
            TMP_Text bloomText = TestSceneBuilder.UIText(panel, "BloomText", "開啟", 38f, font, TextAlignmentOptions.Left);
            Center(bloomText.gameObject, 10f, 0f, 240f, 60f);

            TMP_Text hint = TestSceneBuilder.UIText(panel, "Hint", "變更會立刻套用並自動儲存；泛光效果在關卡中才看得到", 26f, font,
                TextAlignmentOptions.Center);
            Center(hint.gameObject, 0f, -130f, 1200f, 50f);
            hint.color = new Color(0.65f, 0.7f, 0.85f, 1f);

            Button back = TestSceneBuilder.UIButton(panel, "Back", "返回", new Vector2(0f, -300f), square, font);

            EditorKit.SetRef(ui, "panel", panel);
            EditorKit.SetRef(ui, "openButton", open);
            EditorKit.SetRef(ui, "backButton", back);
            EditorKit.SetRef(ui, "volumeSlider", slider);
            EditorKit.SetRef(ui, "volumeText", volumeText);
            EditorKit.SetRef(ui, "bloomToggle", toggle);
            EditorKit.SetRef(ui, "bloomText", bloomText);

            ArtInstaller.AddPanelArt(panel.transform, new Color(0.6f, 0.6f, 0.65f, 1f));
            panel.SetActive(false);
        }

        /// <summary>補上後來新增的設定：音樂、音效、畫面震動、全螢幕（FR-7.4、9.2、9.11）。已經有就不重建。</summary>
        internal static void EnsureExtraSettings(Transform panel)
        {
            Sprite square = EditorKit.PlaceholderSprites().Square;
            EnsureSliders(panel, "Music", "Sfx");
            foreach (string name in new[] { "Shake", "Fullscreen" })
            {
                if (panel.Find(name) == null)
                {
                    BuildToggle(panel.gameObject, name, square);
                }
            }
        }

        /// <summary>補上還沒有的滑桿，預設值 100%。設定畫面與暫停選單共用。</summary>
        internal static void EnsureSliders(Transform panel, params string[] names)
        {
            foreach (string name in names)
            {
                if (panel.Find(name) == null)
                {
                    BuildSlider(panel.gameObject, name, EditorKit.PlaceholderSprites().Square).value = 1f;
                }
            }
        }

        private static Slider BuildSlider(GameObject parent, string name, Sprite square)
        {
            GameObject go = TestSceneBuilder.UIObject(parent, name);
            var slider = go.AddComponent<Slider>();

            Image background = TestSceneBuilder.UIImage(go, "Background", square, Dark);
            background.raycastTarget = true; // 點在軌道上也能調整
            TestSceneBuilder.Stretch(background.gameObject, 0f);

            GameObject fillArea = TestSceneBuilder.UIObject(go, "Fill Area");
            TestSceneBuilder.Stretch(fillArea, 8f);
            Image fill = TestSceneBuilder.UIImage(fillArea, "Fill", square, TestSceneBuilder.Cyan);
            TestSceneBuilder.Stretch(fill.gameObject, 0f);

            ArtInstaller.AddFrame(go.transform, 2f, false);

            GameObject handleArea = TestSceneBuilder.UIObject(go, "Handle Slide Area");
            TestSceneBuilder.Stretch(handleArea, 0f);
            Image handle = TestSceneBuilder.UIImage(handleArea, "Handle", square, Color.white);
            handle.raycastTarget = true;
            var handleRect = (RectTransform)handle.transform;
            handleRect.anchorMin = new Vector2(0f, 0f);
            handleRect.anchorMax = new Vector2(0f, 1f);
            handleRect.sizeDelta = new Vector2(18f, 20f);

            slider.fillRect = (RectTransform)fill.transform;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            ColorBlock colors = slider.colors;
            colors.normalColor = new Color(0.85f, 0.95f, 1f, 1f);
            colors.selectedColor = new Color(1f, 0.9f, 0.4f, 1f); // 用鍵盤選到時看得出來
            slider.colors = colors;
            return slider;
        }

        private static Toggle BuildToggle(GameObject parent, string name, Sprite square)
        {
            Image background = TestSceneBuilder.UIImage(parent, name, square, Color.white);
            background.raycastTarget = true;
            var toggle = background.gameObject.AddComponent<Toggle>();
            Image check = TestSceneBuilder.UIImage(background.gameObject, "Checkmark", square, TestSceneBuilder.Cyan);
            TestSceneBuilder.Stretch(check.gameObject, 16f);
            ArtInstaller.AddFrame(background.transform, 1.6f, false);

            toggle.targetGraphic = background;
            toggle.graphic = check;
            toggle.isOn = true;
            ColorBlock colors = toggle.colors;
            colors.normalColor = Dark;
            colors.highlightedColor = new Color(0.1f, 0.2f, 0.35f, 1f);
            colors.selectedColor = new Color(0.15f, 0.25f, 0.4f, 1f);
            colors.pressedColor = new Color(0.05f, 0.1f, 0.2f, 1f);
            toggle.colors = colors;
            background.gameObject.AddComponent<ButtonSfx>();
            return toggle;
        }

        private static void MoveButton(Transform menu, string name, float y)
        {
            Transform target = menu.Find(name);
            if (target != null)
            {
                ((RectTransform)target).anchoredPosition = new Vector2(0f, y);
            }
        }

        private static void Center(GameObject go, float x, float y, float width, float height)
        {
            TestSceneBuilder.Place(go, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(width, height));
        }
    }
}
