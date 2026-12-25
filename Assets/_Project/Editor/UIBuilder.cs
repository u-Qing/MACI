using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CyberInvasion.EditorTools
{
    /// <summary>
    /// 介面版面（SDD §3.13）：主選單、資料庫、劇情、關卡選擇、技能樹、設定、製作群、HUD、暫停、結算、載入畫面與遊戲圖示。
    /// 由選單 CyberInvasion/7 在最後呼叫。既有的按鈕與文字只移動位置、換圖片，原本的程式連線不變；可以重複執行。
    /// 名稱結尾是 Layout 的方法只放版面：座標以 1920×1080 為準，錨點與軸心相同。改版面只要改這裡的數字。
    /// docs/preview_ui_*.png 由 art_source/uiview.py 讀取這個檔案畫出，數字一致。
    /// </summary>
    internal static class UIBuilder
    {
        private static readonly Vector2 TL = new Vector2(0f, 1f);
        private static readonly Vector2 TC = new Vector2(0.5f, 1f);
        private static readonly Vector2 TR = new Vector2(1f, 1f);
        private static readonly Vector2 ML = new Vector2(0f, 0.5f);
        private static readonly Vector2 MC = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 MR = new Vector2(1f, 0.5f);
        private static readonly Vector2 BL = new Vector2(0f, 0f);
        private static readonly Vector2 BC = new Vector2(0.5f, 0f);
        private static readonly Vector2 BR = new Vector2(1f, 0f);

        private const string White = "#FFFFFFFF";
        private const string Ink = "#0A1228F0";
        private const string Deep = "#060B1AF0";
        private const string Cyan = "#3DEBFFFF";
        private const string CyanSoft = "#3DEBFF73";
        private const string Pink = "#FF3D8BFF";
        private const string Gold = "#FFD24AFF";
        private const string Violet = "#C9A8FFFF";
        private const string Bright = "#EAF4FFFF";
        private const string Muted = "#9DB0D6FF";

        private const string UI = Paths.Art + "/Game/UI/";
        private const string ResourceUI = Paths.Resources + "/UI/";
        private const float PanelBorder = 60f;

        /// <summary>執行中才載入的介面圖片（Resources/UI）。</summary>
        private static readonly string[] RuntimeArt =
        {
            "ui_panel", "ui_panel_line", "ic_trophy", "warn_stripe", "pickup_repair",
            "hint_move", "hint_fire", "hint_dodge", "hint_arrow", "hint_gate", "hint_core", "hint_part"
        };

        private static TMP_FontAsset _font;

        // =====================================================================
        // 進入點（由 ArtInstaller 呼叫）
        // =====================================================================

        internal static void Prepare(StringBuilder report)
        {
            _font = EditorKit.FindChineseFont();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Paths.Resources + "/Portraits", Paths.Resources + "/Story" }))
            {
                ArtInstaller.Import(AssetDatabase.GUIDToAssetPath(guid), 100f);
            }

            foreach (string name in RuntimeArt)
            {
                Art(name); // 程式執行中用 Resources.Load 讀取，這裡先設定成 Sprite
            }

            SetAppIcon();
            report.AppendLine("✔ 介面圖片、怪物頭像、遊戲圖示");
        }

        internal static bool MainMenu(Scene scene)
        {
            GameObject root = TestSceneBuilder.FindRoot(scene, "UI_MainMenu");
            if (root == null)
            {
                return false;
            }

            _font = EditorKit.FindChineseFont();
            FitScreen(root);
            Transform ui = root.transform;
            MainMenuLayout(ui);
            M4Builder.EnsureExtraSettings(Need(ui, "Settings/Panel"));
            SettingsLayout(Need(ui, "Settings/Panel"));
            WireSettings(ui);
            CreditsLayout(Need(ui, "Credits/Panel"));
            Transform database = Overlay(ui, "Database");
            DatabaseLayout(database);
            BeastLayout(Need(database, "Beasts"));
            AchievementLayout(Need(database, "Achievements"));
            StoryListLayout(Need(database, "StoryList"));
            MenuProgress progress = Ensure<MenuProgress>(Need(ui, "MainMenu/Progress"));
            EditorKit.SetRef(progress, "avatar", Need(ui, "MainMenu/Card/Avatar").GetComponent<Image>());
            EditorKit.SetRef(progress, "heroName", Need(ui, "MainMenu/Card/Hero").GetComponent<TMP_Text>());
            Transform characters = Overlay(ui, "Characters");
            CharactersLayout(characters);
            Transform story = Overlay(ui, "Story"); // 最後建立，疊在資料庫上面
            StoryLayout(story);
            WireStory(ui, story);
            WireDatabase(ui, database);

            WireCharacters(ui, characters);
            return true;
        }

        internal static bool LevelSelect(Scene scene)
        {
            GameObject root = TestSceneBuilder.FindRoot(scene, "UI_LevelSelect");
            if (root == null)
            {
                return false;
            }

            _font = EditorKit.FindChineseFont();
            FitScreen(root);
            Transform ui = root.transform;
            LevelSelectLayout(Need(ui, "LevelSelect"));
            WireLevelSelect(ui);
            SkillTreeLayout(Need(ui, "SkillTree/Panel"));
            WireSkillTree(Need(ui, "SkillTree/Panel"));
            return true;
        }

        internal static void Gameplay(GameObject root)
        {
            _font = EditorKit.FindChineseFont();
            FitScreen(root);
            HudLayout(Need(root.transform, "HUD"));
            WireHud(Need(root.transform, "HUD"));
            M4Builder.EnsureSliders(Node(Need(root.transform, "PauseMenu/Panel"), "Volume", MC, 0f, 0f, 100f, 100f), "Master", "Music", "Sfx");
            PauseLayout(Need(root.transform, "PauseMenu/Panel"));
            WirePause(Need(root.transform, "PauseMenu/Panel/Volume"));
            Ensure<PauseInfo>(Need(root.transform, "PauseMenu/Panel/Window/Info"));
        }

        internal static void Result(GameObject root)
        {
            _font = EditorKit.FindChineseFont();
            FitScreen(root);
            Transform panel = Need(root.transform, "ResultUI/Panel");
            ResultLayout(panel);
            WireResult(root.GetComponentInChildren<ResultUI>(true), panel);
        }

        internal static void Loading(GameObject systems)
        {
            if (systems.GetComponent<SceneLoader>() == null)
            {
                return; // 舊的 _Systems 由 Bootstrap 補上 SceneLoader，載入畫面維持原樣
            }

            LoadingSkin skin = Ensure<LoadingSkin>(systems.transform);
            EditorKit.SetRef(skin, "background", ArtInstaller.Import(UI + "bg_select.png", 100f));
            EditorKit.SetRef(skin, "spinner", Art("ui_spinner"));
            EditorKit.SetRef(skin, "barFill", Art("hud_fill"));
            EditorKit.SetRef(skin, "barLine", Art("ui_panel_line"));
            EditorKit.SetRef(skin, "font", EditorKit.FindChineseFont());
        }

        // =====================================================================
        // 版面：主選單
        // =====================================================================

        private static void MainMenuLayout(Transform ui)
        {
            Hide(ui, "Title");
            Hide(ui, "Subtitle");
            Drop(ui, "Cast"); // 舊版右側的怪物與特務，改用整張四人背景
            Drop(ui, "Shade");
            Pic(ui, "Logo", "title_logo_en", TL, 18f, -8f, 520f, 236f, White);

            Transform menu = Full(ui, "MainMenu");
            Transform card = Panel(menu, "Card", TL, 30f, -270f, 346f, 144f, "#081428E1", CyanSoft);
            Pic(card, "Avatar", "", ML, 18f, 0f, 104f, 104f, White);
            Txt(card, "Hero", "特務", 32f, TL, 138f, -14f, 196f, 44f, "LB", Bright);
            Txt(menu, "Progress", "已通關 2 / 5\n核心 45　晶片 6", 22f, TL, 168f, -330f, 200f, 72f, "L", Gold);

            Btn(menu, "Story", "劇情", "ic_play", TR, -28f, -205f, 238f, 78f, "ui_button", 30f);
            Btn(menu, "Characters", "角色", "ic_people", TR, -28f, -312f, 238f, 78f, "ui_button", 30f);
            Btn(menu, "Database", "怪物圖鑑", "ic_skull", TR, -28f, -419f, 238f, 78f, "ui_button", 30f);
            Btn(menu, "Achievements", "成就", "ic_trophy", TR, -28f, -526f, 238f, 78f, "ui_button", 30f);
            Btn(menu, "Settings", "設定", "ic_gear", TR, -28f, -633f, 238f, 78f, "ui_button", 30f);
            Btn(menu, "Credits", "製作群", "ic_book", TR, -28f, -740f, 238f, 78f, "ui_button", 30f);
            Btn(menu, "Quit", "離開遊戲", "", TR, -28f, -28f, 190f, 54f, "ui_button", 24f);

            Drop(menu, "Quit/Icon");
            Pic(menu, "Footer", "", BC, 0f, 0f, 4000f, 76f, "#05081AD9");
            Pic(menu, "FooterLine", "", BC, 0f, 76f, 4000f, 2f, CyanSoft);
            Transform keys = Node(menu, "Keys", BL, 30f, 0f, 1500f, 76f);
            KeyRow(keys);
            Hide(menu, "Hint");
            Txt(menu, "Version", "v1.1.0", 22f, BR, -30f, 0f, 340f, 76f, "R", Muted);

            Transform start = Btn(menu, "Start", "開始遊戲", "", BR, -28f, 100f, 392f, 118f, "ui_button_main", 46f).transform;
            ((RectTransform)Need(start, "Text")).offsetMin = new Vector2(12f, 30f);
            Txt(start, "Sub", "選擇關卡", 22f, BC, 0f, 14f, 300f, 32f, "C", Bright);

            Full(ui, "Settings");
            Full(ui, "Credits");
        }

        /// <summary>角色頁：上方四個分頁，左邊全身圖，右邊人物設定。</summary>
        private static void CharactersLayout(Transform panel)
        {
            Pic(panel, "Art", "bg_select", MC, 0f, 0f, 2560f, 1080f, "#80808CFF");
            Panel(panel, "Window", MC, 0f, 10f, 1800f, 980f, Ink, CyanSoft);
            Pic(panel, "Header", "ui_header", MC, -596f, 424f, 600f, 92f, "#1A63A6FF");
            Pic(panel, "HeaderIcon", "ic_people", MC, -846f, 424f, 56f, 56f, White);
            Txt(panel, "Title", "角色", 52f, MC, -580f, 424f, 440f, 80f, "LB", Bright);
            Txt(panel, "State", "使用中", 30f, MC, 660f, 424f, 400f, 60f, "R", Gold);
            for (int i = 0; i < HeroRoster.All.Count; i++)
            {
                Transform tab = Btn(panel, "Tab" + i, HeroRoster.All[i].Name, "", MC, -716f + i * 294f, 336f, 280f, 64f, "ui_button", 27f).transform;
                Pic(tab, "Avatar", "", ML, 18f, 0f, 50f, 50f, White);
            }

            Transform page = Node(panel, "Page", MC, 0f, -32f, 1712f, 640f);
            Transform stand = Panel(page, "Stand", TL, 0f, 0f, 480f, 640f, Deep, CyanSoft);
            Pic(stand, "Full", "full_agent", BC, 0f, 16f, 452f, 606f, White).preserveAspect = true;
            Txt(page, "Name", "特務　陸澄", 46f, TL, 508f, 0f, 560f, 60f, "LB", Bright);
            Txt(page, "Role", "標準型・控場", 26f, TL, 508f, -60f, 560f, 40f, "L", Cyan);
            Txt(page, "Quote", "「權限，我一關一關拿回來。」", 30f, TR, 0f, -6f, 620f, 90f, "RB", Cyan);

            Transform facts = Panel(page, "Facts", TL, 504f, -110f, 590f, 530f, Deep, CyanSoft);
            string[] labels = { "身分", "年齡", "身材", "喜歡", "討厭", "習慣", "害怕", "目標" };
            for (int i = 0; i < labels.Length; i++)
            {
                Txt(facts, "Label" + i, labels[i], 23f, TL, 24f, -10f - i * 64f, 70f, 62f, "L", Cyan);
                Txt(facts, CharactersUI.Fields[i], "核心值班工程師，最後一個還能登入的人", 23f, TL, 100f, -10f - i * 64f, 470f, 62f, "L", Bright);
            }

            ProfileBox(page, "Story", "背景", -110f, 172f, "#3DEBFF66");
            ProfileBox(page, "Bonds", "關係", -288f, 200f, "#C9A8FF66");
            ProfileBox(page, "Style", "打法", -494f, 146f, "#FFD24A66");
            Btn(panel, "Back", "返回", "ic_back", MC, 0f, -416f, 420f, 76f, "ui_button", 34f);
            Btn(panel, "Use", "使用這名角色", "", MC, 696f, -416f, 320f, 64f, "ui_button", 27f);
        }

        private static void ProfileBox(Transform page, string name, string label, float y, float height, string line)
        {
            Transform box = Panel(page, name + "Box", TL, 1118f, y, 594f, height, Deep, line);
            Txt(box, "Label", label, 21f, TL, 40f, -9f, 200f, 28f, "L", Cyan);
            Txt(box, name, "內容", 21f, TL, 22f, -38f, 552f, height - 46f, "P", Bright);
            Fit(box, name, 16f);
        }

        private static void WireCharacters(Transform ui, Transform panel)
        {
            CharactersUI target = Ensure<CharactersUI>(panel.parent);
            Transform page = Need(panel, "Page");
            int count = HeroRoster.All.Count;
            var tabs = new Object[count];
            var avatars = new Object[count];
            var arts = new Object[count];
            for (int i = 0; i < count; i++)
            {
                tabs[i] = Need(panel, "Tab" + i).GetComponent<Button>();
                avatars[i] = Need(panel, "Tab" + i + "/Avatar").GetComponent<Image>();
                arts[i] = Art("full_" + HeroRoster.All[i].Id);
            }

            var fields = new Object[CharactersUI.Fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                string name = CharactersUI.Fields[i];
                fields[i] = Need(page, (i < 8 ? "Facts/" : name + "Box/") + name).GetComponent<TMP_Text>();
            }

            EditorKit.SetRef(target, "panel", panel.gameObject);
            EditorKit.SetRef(target, "openButton", Need(ui, "MainMenu/Characters").GetComponent<Button>());
            EditorKit.SetRef(target, "backButton", Need(panel, "Back").GetComponent<Button>());
            EditorKit.SetRef(target, "useButton", Need(panel, "Use").GetComponent<Button>());
            EditorKit.SetRef(target, "progress", Need(ui, "MainMenu/Progress").GetComponent<MenuProgress>());
            EditorKit.SetRefs(target, "tabs", tabs);
            EditorKit.SetRefs(target, "avatars", avatars);
            EditorKit.SetRefs(target, "arts", arts);
            EditorKit.SetRefs(target, "fields", fields);
            EditorKit.SetRef(target, "art", Need(page, "Stand/Full").GetComponent<Image>());
            EditorKit.SetRef(target, "artLine", Need(page, "Stand/Line").GetComponent<Image>());
            EditorKit.SetRef(target, "nameText", Need(page, "Name").GetComponent<TMP_Text>());
            EditorKit.SetRef(target, "roleText", Need(page, "Role").GetComponent<TMP_Text>());
            EditorKit.SetRef(target, "quoteText", Need(page, "Quote").GetComponent<TMP_Text>());
            EditorKit.SetRef(target, "stateText", Need(panel, "State").GetComponent<TMP_Text>());
            panel.gameObject.SetActive(false);
        }

        /// <summary>一排操作說明，主選單與暫停畫面共用；row 的寬度是 1500。</summary>
        private static void KeyRow(Transform row)
        {
            Key(row, "KeyW", "W", ML, 0f, 0f, 44f);
            Key(row, "KeyA", "A", ML, 48f, 0f, 44f);
            Key(row, "KeyS", "S", ML, 96f, 0f, 44f);
            Key(row, "KeyD", "D", ML, 144f, 0f, 44f);
            Txt(row, "LabelMove", "移動", 26f, ML, 198f, 0f, 64f, 40f, "L", Bright);
            Pic(row, "MouseAim", "key_mouse", ML, 274f, 0f, 52f, 52f, White);
            Txt(row, "LabelAim", "瞄準", 26f, ML, 332f, 0f, 64f, 40f, "L", Bright);
            Pic(row, "MouseFire", "key_mouse_left", ML, 408f, 0f, 52f, 52f, White);
            Txt(row, "LabelFire", "射擊", 26f, ML, 466f, 0f, 64f, 40f, "L", Bright);
            Key(row, "KeyMelee", "右鍵", ML, 542f, 0f, 78f);
            Txt(row, "LabelMelee", "近戰", 26f, ML, 630f, 0f, 64f, 40f, "L", Bright);
            Key(row, "KeySpace", "Space", ML, 706f, 0f, 110f);
            Txt(row, "LabelDodge", "閃避", 26f, ML, 826f, 0f, 64f, 40f, "L", Bright);
            Key(row, "KeyF", "F", ML, 902f, 0f, 44f);
            Txt(row, "LabelExclusive", "專屬技能", 26f, ML, 956f, 0f, 112f, 40f, "L", Bright);
            Key(row, "KeyQ", "Q", ML, 1080f, 0f, 44f);
            Key(row, "KeyE", "E", ML, 1128f, 0f, 44f);
            Key(row, "KeyR", "R", ML, 1176f, 0f, 44f);
            Txt(row, "LabelSkill", "技能", 26f, ML, 1230f, 0f, 64f, 40f, "L", Bright);
            Key(row, "KeyEsc", "Esc", ML, 1306f, 0f, 78f);
            Txt(row, "LabelPause", "暫停", 26f, ML, 1394f, 0f, 100f, 40f, "L", Bright);
        }

        private static void SettingsLayout(Transform panel)
        {
            Panel(panel, "Window", MC, 0f, 10f, 1240f, 980f, Ink, CyanSoft);
            Pic(panel, "Header", "ui_header", MC, -316f, 424f, 600f, 92f, "#1A63A6FF");
            Pic(panel, "HeaderIcon", "ic_gear", MC, -566f, 424f, 56f, 56f, White);
            Txt(panel, "Title", "設定", 52f, MC, -300f, 424f, 440f, 80f, "LB", Bright);

            Pic(panel, "VolumeIcon", "ic_volume", MC, -530f, 336f, 50f, 50f, Cyan);
            Txt(panel, "VolumeLabel", "主音量", 32f, MC, -330f, 336f, 320f, 56f, "L", Bright);
            At(panel, "Volume", MC, 120f, 336f, 560f, 42f);
            Txt(panel, "VolumeText", "80%", 32f, MC, 480f, 336f, 120f, 56f, "R", Gold);
            Pic(panel, "MusicIcon", "ic_music", MC, -530f, 268f, 50f, 50f, Cyan);
            Txt(panel, "MusicLabel", "音樂", 32f, MC, -330f, 268f, 320f, 56f, "L", Bright);
            At(panel, "Music", MC, 120f, 268f, 560f, 42f);
            Txt(panel, "MusicText", "100%", 32f, MC, 480f, 268f, 120f, 56f, "R", Gold);
            Pic(panel, "SfxIcon", "ic_spark", MC, -530f, 200f, 50f, 50f, Cyan);
            Txt(panel, "SfxLabel", "音效", 32f, MC, -330f, 200f, 320f, 56f, "L", Bright);
            At(panel, "Sfx", MC, 120f, 200f, 560f, 42f);
            Txt(panel, "SfxText", "100%", 32f, MC, 480f, 200f, 120f, 56f, "R", Gold);

            Pic(panel, "BloomIcon", "ic_sun", MC, -530f, 122f, 50f, 50f, Cyan);
            Txt(panel, "BloomLabel", "泛光（Bloom）", 30f, MC, -370f, 122f, 240f, 56f, "L", Bright);
            At(panel, "Bloom", MC, -216f, 122f, 56f, 56f);
            Txt(panel, "BloomText", "開啟", 26f, MC, -138f, 122f, 80f, 56f, "L", Gold);
            Pic(panel, "ShakeIcon", "ic_shake", MC, -60f, 122f, 50f, 50f, Cyan);
            Txt(panel, "ShakeLabel", "畫面震動", 30f, MC, 52f, 122f, 144f, 56f, "L", Bright);
            At(panel, "Shake", MC, 170f, 122f, 56f, 56f);
            Pic(panel, "FullscreenIcon", "ic_screen", MC, 264f, 122f, 50f, 50f, Cyan);
            Txt(panel, "FullscreenLabel", "全螢幕", 30f, MC, 374f, 122f, 130f, 56f, "L", Bright);
            At(panel, "Fullscreen", MC, 486f, 122f, 56f, 56f);
            Txt(panel, "Hint", "變更會立刻套用並自動儲存。泛光效果在關卡中才看得到。", 23f, MC, 0f, 64f, 1080f, 36f, "L", Muted);

            Pic(panel, "Divider", "", MC, 0f, 34f, 1120f, 2f, CyanSoft);
            Pic(panel, "ControlsIcon", "ic_keyboard", MC, -530f, -14f, 52f, 52f, Cyan);
            Txt(panel, "ControlsTitle", "操作方式（固定鍵位）", 34f, MC, -260f, -14f, 460f, 60f, "L", Bright);
            Transform keys = Node(panel, "Controls", MC, 0f, -196f, 1080f, 256f);
            Key(keys, "KeyWasd", "W A S D", TL, 0f, -4f, 170f);
            Txt(keys, "LabelMove", "移動，共八個方向", 28f, TL, 196f, -4f, 340f, 52f, "L", Bright);
            Pic(keys, "MouseAim", "key_mouse", TL, 56f, -66f, 56f, 56f, White);
            Txt(keys, "LabelAim", "瞄準", 28f, TL, 196f, -68f, 340f, 52f, "L", Bright);
            Pic(keys, "MouseFire", "key_mouse_left", TL, 56f, -130f, 56f, 56f, White);
            Txt(keys, "LabelFire", "按住左鍵連射", 28f, TL, 196f, -132f, 340f, 52f, "L", Bright);
            Key(keys, "KeyMelee", "右鍵", TL, 0f, -196f, 170f);
            Txt(keys, "LabelMelee", "按住右鍵近戰", 28f, TL, 196f, -196f, 340f, 52f, "L", Bright);
            Key(keys, "KeySpace", "Space", TL, 560f, -4f, 170f);
            Txt(keys, "LabelDodge", "閃避，衝刺時無敵", 28f, TL, 756f, -4f, 340f, 52f, "L", Bright);
            Key(keys, "KeyF", "F", TL, 560f, -68f, 170f);
            Txt(keys, "LabelExclusive", "專屬技能，不用解鎖", 28f, TL, 756f, -68f, 340f, 52f, "L", Bright);
            Key(keys, "KeyQ", "Q", TL, 560f, -132f, 52f);
            Key(keys, "KeyE", "E", TL, 619f, -132f, 52f);
            Key(keys, "KeyR", "R", TL, 678f, -132f, 52f);
            Txt(keys, "LabelSkill", "技能樹的主動技能", 28f, TL, 756f, -132f, 340f, 52f, "L", Bright);
            Key(keys, "KeyEsc", "Esc", TL, 560f, -196f, 170f);
            Txt(keys, "LabelPause", "暫停、返回上一頁", 28f, TL, 756f, -196f, 340f, 52f, "L", Bright);

            Btn(panel, "Back", "返回", "ic_back", MC, 0f, -396f, 420f, 78f, "ui_button", 34f);
            Btn(panel, "Reset", "清除進度", "ic_trash", MC, 412f, -404f, 320f, 58f, "ui_button", 23f);
        }

        private static void CreditsLayout(Transform panel)
        {
            Panel(panel, "Window", MC, 0f, 10f, 1440f, 940f, Ink, CyanSoft);
            Pic(panel, "Header", "ui_header", MC, -416f, 400f, 600f, 92f, "#1A63A6FF");
            Pic(panel, "HeaderIcon", "ic_people", MC, -666f, 400f, 56f, 56f, White);
            Txt(panel, "Title", "製作群", 52f, MC, -400f, 400f, 440f, 80f, "LB", Bright);
            At(panel, "Viewport", MC, 0f, 6f, 1320f, 664f);
            Btn(panel, "Back", "返回", "ic_back", MC, 0f, -396f, 420f, 78f, "ui_button", 34f);
        }

        // =====================================================================
        // 版面：資料庫（圖鑑、成就、劇情）與劇情播放
        // =====================================================================

        private static void DatabaseLayout(Transform panel)
        {
            Pic(panel, "Art", "bg_select", MC, 0f, 0f, 2560f, 1080f, "#80808CFF");
            Panel(panel, "Window", MC, 0f, 10f, 1800f, 980f, Ink, CyanSoft);
            Pic(panel, "Header", "ui_header", MC, -596f, 424f, 600f, 92f, "#1A63A6FF");
            Pic(panel, "HeaderIcon", "ic_book", MC, -846f, 424f, 56f, 56f, White);
            Txt(panel, "Title", "資料庫", 52f, MC, -580f, 424f, 440f, 80f, "LB", Bright);
            Txt(panel, "Count", "已收錄 12 / 25", 30f, MC, 660f, 424f, 400f, 60f, "R", Gold);
            Btn(panel, "TabBeasts", "怪物圖鑑", "ic_skull", MC, -716f, 336f, 280f, 64f, "ui_button", 27f);
            Btn(panel, "TabAchievements", "成就", "ic_trophy", MC, -422f, 336f, 280f, 64f, "ui_button", 27f);
            Btn(panel, "TabStory", "劇情", "ic_play", MC, -128f, 336f, 280f, 64f, "ui_button", 27f);
            Node(panel, "Beasts", MC, 0f, -32f, 1712f, 640f);
            Node(panel, "Achievements", MC, 0f, -32f, 1712f, 640f);
            Node(panel, "StoryList", MC, 0f, -32f, 1712f, 640f);
            Btn(panel, "Back", "返回", "ic_back", MC, 0f, -416f, 420f, 76f, "ui_button", 34f);
        }

        /// <summary>左邊 5×5 的格子（列是關卡，欄是類型），右邊是選到的怪物。</summary>
        private static void BeastLayout(Transform page)
        {
            string[] kinds = { "近戰", "遠程", "特化", "菁英", "Boss" };
            for (int c = 0; c < 5; c++)
            {
                Txt(page, "Kind" + c, kinds[c], 22f, TL, 104f + c * 126f, 4f, 116f, 30f, "C", Muted);
            }

            for (int r = 0; r < 5; r++)
            {
                Txt(page, "Row" + r, "第 " + (r + 1) + " 關", 24f, TL, 0f, -34f - r * 122f, 96f, 116f, "L", Muted);
                for (int c = 0; c < 5; c++)
                {
                    Transform cell = Btn(page, "Cell" + r + c, "", "", TL, 104f + c * 126f, -34f - r * 122f, 116f, 116f, "ui_button", 20f).transform;
                    Pic(cell, "Face", "", MC, 0f, 0f, 98f, 98f, White);
                    cell.gameObject.SetActive(true); // 第 5 關菁英那一格以前是隱藏的
                }
            }

            Hide(page, "GuardianNote");

            Transform card = Panel(page, "Detail", TL, 766f, 0f, 946f, 640f, Deep, CyanSoft);
            Panel(card, "FaceBack", TL, 28f, -28f, 292f, 292f, "#101E3CFF", "#3DEBFF59");
            Pic(card, "Face", "", TL, 42f, -42f, 264f, 264f, White);
            Txt(card, "Name", "過擬合幻影", 46f, TL, 352f, -40f, 566f, 70f, "LB", Bright);
            Txt(card, "Kind", "第 1 關　菁英", 30f, TL, 352f, -118f, 566f, 46f, "L", Cyan);
            Txt(card, "Stats", "HP 150　　擊敗 3 次", 28f, TL, 352f, -172f, 566f, 46f, "L", Gold);
            Panel(card, "AbilityBack", TL, 28f, -344f, 890f, 130f, "#101E3CFF", "#FF3D8B66");
            Txt(card, "AbilityLabel", "能力", 22f, TL, 52f, -356f, 200f, 30f, "L", Pink);
            Txt(card, "Ability", "帶 2 個假分身，沿直線連衝 3 次。", 28f, TL, 52f, -390f, 846f, 76f, "P", Bright);
            Panel(card, "CounterBack", TL, 28f, -488f, 890f, 130f, "#101E3CFF", "#57FF9966");
            Txt(card, "CounterLabel", "破解方式", 22f, TL, 52f, -500f, 200f, 30f, "L", "#57FF99FF");
            Txt(card, "Counter", "分身沒有影子；看到方向鎖定就往旁邊移。", 28f, TL, 52f, -534f, 846f, 76f, "P", Bright);
        }

        private static void AchievementLayout(Transform page)
        {
            int count = Achievements.All.Length;
            int rows = (count + 1) / 2;
            float step = Mathf.Min(108f, 648f / rows); // 頁面高 640，成就變多時每列縮小
            for (int i = 0; i < count; i++)
            {
                Transform item = Panel(page, "Item" + i, TL, i / rows * 866f, i % rows * -step, 846f, step - 10f, Deep, "#3DEBFF40");
                Pic(item, "Icon", "ic_trophy", ML, 24f, 0f, step * 0.54f, step * 0.54f, Gold);
                Txt(item, "Name", "第一個錯誤", step * 0.27f, ML, 106f, step * 0.17f, 480f, step * 0.39f, "LB", Bright);
                Txt(item, "Text", "擊敗第一隻怪物", step * 0.21f, ML, 106f, step * -0.19f, 540f, step * 0.32f, "L", Muted);
                Txt(item, "Progress", "42 / 100", 26f, MR, -28f, 0f, 190f, step * 0.46f, "R", Gold);
            }
        }

        private static void StoryListLayout(Transform page)
        {
            Transform opening = Panel(page, "OpeningCard", TL, 0f, 0f, 846f, 560f, Deep, CyanSoft);
            Pic(opening, "Image", "story_open_1", TC, 0f, -24f, 798f, 336f, White);
            Txt(opening, "Title", "開場", 36f, TL, 30f, -374f, 786f, 56f, "LB", Bright);
            Btn(opening, "Play", "播放", "ic_play", BC, 0f, 28f, 360f, 76f, "ui_button", 32f);
            Transform ending = Panel(page, "EndingCard", TL, 866f, 0f, 846f, 560f, Deep, CyanSoft);
            Pic(ending, "Image", "story_end_1", TC, 0f, -24f, 798f, 336f, White);
            Txt(ending, "Title", "結局（通關第五關後解鎖）", 36f, TL, 30f, -374f, 786f, 56f, "LB", Bright);
            Btn(ending, "Play", "播放", "ic_play", BC, 0f, 28f, 360f, 76f, "ui_button", 32f);
        }

        private static void StoryLayout(Transform panel)
        {
            Pic(panel, "Picture", "story_open_1", MC, 0f, 0f, 2560f, 1080f, White);
            Pic(panel, "TextBack", "", BC, 0f, 0f, 4000f, 270f, "#05081AE6");
            Pic(panel, "TextLine", "", BC, 0f, 270f, 4000f, 3f, Cyan);
            Txt(panel, "Title", "同一張網路", 44f, BC, -250f, 188f, 1180f, 64f, "LB", Gold);
            Txt(panel, "Body", "整座城市接在同一個核心上。\n電梯、路燈、醫院，都聽它的指令。", 34f, BC, -250f, 62f, 1180f, 116f, "P", Bright);
            Txt(panel, "Page", "1 / 4", 28f, BC, 700f, 190f, 300f, 50f, "R", Muted);
            Btn(panel, "Next", "下一頁", "ic_play", BC, 700f, 74f, 300f, 88f, "ui_button_main", 36f);
            Btn(panel, "Skip", "略過", "", TR, -40f, -36f, 180f, 62f, "ui_button", 28f);
        }

        // =====================================================================
        // 版面：關卡選擇、技能樹
        // =====================================================================

        private static void LevelSelectLayout(Transform ui)
        {
            Pic(ui, "Header", "ui_header", TL, 0f, -34f, 860f, 96f, "#1A63A6FF");
            Pic(ui, "HeaderIcon", "ic_map", TL, 44f, -54f, 56f, 56f, White);
            Txt(ui, "Title", "選擇關卡", 54f, TL, 120f, -42f, 600f, 80f, "LB", Bright);
            Panel(ui, "CorePill", TR, -330f, -48f, 270f, 64f, Ink, "#FFD24A80");
            Pic(ui, "CoreIcon", "ic_core", TR, -540f, -54f, 52f, 52f, White);
            Txt(ui, "Cores", "高能核心 45", 28f, TR, -350f, -50f, 180f, 60f, "R", Gold);
            Panel(ui, "ChipPill", TR, -44f, -48f, 270f, 64f, Ink, "#C9A8FF80");
            Pic(ui, "ChipIcon", "ic_chip", TR, -254f, -54f, 52f, 52f, White);
            Txt(ui, "Chips", "晶片 6", 28f, TR, -64f, -50f, 180f, 60f, "R", Violet);

            At(ui, "List", MC, -450f, 22f, 860f, 740f);
            LevelPreviewLayout(Panel(ui, "Preview", MC, 450f, -10f, 860f, 804f, Ink, CyanSoft));
            Btn(ui, "SkillTree", "技能樹", "ic_tree", MC, -670f, -410f, 420f, 78f, "ui_button", 34f);
            Btn(ui, "Back", "返回主選單", "ic_home", MC, -230f, -410f, 420f, 78f, "ui_button", 34f);
            Txt(ui, "Message", "", 26f, BC, 0f, 34f, 1600f, 40f, "C", Muted);
            LevelCardLayout(Need(ui, "List/CardTemplate"));
        }

        /// <summary>一張關卡卡片 860×136；底色與文字由 LevelCardView 決定。</summary>
        private static void LevelCardLayout(Transform card)
        {
            Pic(card, "MapBack", "", ML, 18f, 0f, 190f, 104f, Deep);
            Pic(card, "MapThumb", "", ML, 22f, 0f, 182f, 96f, White);
            Txt(card, "Title", "第 1 關　高架橋", 36f, TL, 232f, -22f, 470f, 50f, "LB", Bright);
            Txt(card, "Detail", "最佳時間 03:12　評級門檻 S ≤ 03:00", 23f, BL, 232f, 24f, 480f, 40f, "L", Muted);
            Pic(card, "RankPlate", "rank_badge", MR, -18f, 0f, 120f, 120f, "#3DEBFF59");
            Txt(card, "Rank", "A", 62f, MR, -18f, 2f, 120f, 110f, "CB", Bright);
            Pic(card, "Lock", "ic_lock", MR, -50f, 0f, 56f, 56f, Muted);
        }

        private static void LevelPreviewLayout(Transform panel)
        {
            Pic(panel, "MapBack", "", TL, 24f, -24f, 530f, 280f, Deep);
            Pic(panel, "Map", "", TL, 34f, -34f, 510f, 260f, White);
            Panel(panel, "BossBack", TR, -24f, -24f, 268f, 280f, "#2A0B28F0", "#FF3D8B99");
            Pic(panel, "Boss", "", TR, -58f, -32f, 200f, 200f, White);
            Txt(panel, "BossLabel", "Boss", 20f, TR, -24f, -230f, 268f, 28f, "C", Pink);
            Txt(panel, "BossName", "神經元核心", 24f, TR, -34f, -256f, 248f, 38f, "CB", Bright);

            Txt(panel, "Title", "第 1 關　高架橋", 42f, TL, 30f, -318f, 520f, 60f, "LB", Bright);
            Txt(panel, "Record", "最佳 A　03:12", 28f, TR, -30f, -322f, 300f, 50f, "R", Gold);
            Txt(panel, "Sectors", "入口匝道 → 封鎖橋面 → 監控站 → Boss", 22f, TL, 32f, -374f, 796f, 34f, "L", Muted);

            Transform mobs = Node(panel, "Mobs", TC, 0f, -414f, 812f, 152f);
            for (int i = 0; i < 4; i++)
            {
                Panel(mobs, "MobBack" + i, TL, i * 206f, 0f, 194f, 152f, Deep, "#3DEBFF40");
                Pic(mobs, "Mob" + i, "", TL, i * 206f + 49f, -8f, 96f, 96f, White);
                Txt(mobs, "MobName" + i, "怪物", 19f, TL, i * 206f + 8f, -108f, 178f, 34f, "C", Bright);
            }

            Pic(panel, "TimeIcon", "ic_clock", TL, 32f, -588f, 40f, 40f, Muted);
            Txt(panel, "TimeLabel", "評級時間", 24f, TL, 82f, -588f, 130f, 40f, "L", Muted);
            Txt(panel, "LetterS", "S", 34f, TL, 226f, -586f, 40f, 44f, "CB", Gold);
            Txt(panel, "TimeS", "03:00 內", 25f, TL, 270f, -588f, 140f, 40f, "L", Bright);
            Txt(panel, "LetterA", "A", 34f, TL, 426f, -586f, 40f, 44f, "CB", "#4DFFE6FF");
            Txt(panel, "TimeA", "04:30 內", 25f, TL, 470f, -588f, 140f, 40f, "L", Bright);
            Txt(panel, "LetterB", "B", 34f, TL, 626f, -586f, 40f, 44f, "CB", "#A79BFFFF");
            Txt(panel, "TimeB", "06:40 內", 25f, TL, 670f, -588f, 140f, 40f, "L", Bright);
            Txt(panel, "RankHint", "S 還要受傷低於 20%，並破壞 Boss 的全部部位", 20f, TL, 32f, -634f, 796f, 32f, "L", Muted);
            Btn(panel, "Enter", "進入關卡", "ic_play", BC, 0f, 28f, 812f, 88f, "ui_button_main", 40f);
        }

        private static void SkillTreeLayout(Transform ui)
        {
            Pic(ui, "Header", "ui_header", TL, 0f, -34f, 860f, 96f, "#1A63A6FF");
            Pic(ui, "HeaderIcon", "ic_tree", TL, 44f, -54f, 56f, 56f, White);
            Txt(ui, "Title", "技能樹", 54f, TL, 120f, -42f, 600f, 80f, "LB", Bright);
            Panel(ui, "CorePill", TR, -330f, -48f, 270f, 64f, Ink, "#FFD24A80");
            Pic(ui, "CoreIcon", "ic_core", TR, -540f, -54f, 52f, 52f, White);
            Txt(ui, "Cores", "高能核心 45", 28f, TR, -350f, -50f, 180f, 60f, "R", Gold);
            Panel(ui, "ChipPill", TR, -44f, -48f, 270f, 64f, Ink, "#C9A8FF80");
            Pic(ui, "ChipIcon", "ic_chip", TR, -254f, -54f, 52f, 52f, White);
            Txt(ui, "Chips", "賽博晶片 6", 28f, TR, -64f, -50f, 180f, 60f, "R", Violet);

            Transform lines = At(ui, "Branches", MC, 0f, 10f, 1760f, 720f);
            for (int i = 0; i < 6; i++)
            {
                Pic(lines, "Branch" + (i + 1), "", MC, i * 296f - 740f, 0f, 8f, 60f, Cyan);
            }

            At(ui, "Grid", MC, 0f, 10f, 1780f, 706f);
            Txt(ui, "Message", "核心解鎖技能，晶片提升等級；下排進階節點要先解鎖上排", 26f, BC, 0f, 122f, 1600f, 40f, "C", Muted);
            Btn(ui, "Close", "返回", "ic_back", BC, 0f, 28f, 420f, 78f, "ui_button", 34f);
            SkillNodeLayout(Need(ui, "Grid/NodeTemplate"));
        }

        /// <summary>一個技能節點 280×336；外框顏色由 SkillNodeView 依狀態決定。</summary>
        private static void SkillNodeLayout(Transform card)
        {
            At(card, "Icon", TC, 0f, -12f, 92f, 92f);
            Txt(card, "Name", "衝擊波\n主動 Q", 27f, TC, 0f, -106f, 256f, 64f, "T", Bright);
            Txt(card, "Description", "周圍傷害 30", 18f, TC, 0f, -174f, 256f, 66f, "T", "#C6D4F0FF");
            Txt(card, "Status", "花費 10 核心", 18f, TC, 0f, -242f, 256f, 30f, "C", Gold);
            Btn(card, "Unlock", "解鎖", "", BC, 0f, 12f, 180f, 50f, "ui_button", 24f);
        }

        // =====================================================================
        // 版面：戰鬥 HUD、暫停、結算
        // =====================================================================

        private static void HudLayout(Transform hud)
        {
            Transform vignette = Full(hud, "Vignette");
            vignette.SetAsFirstSibling();

            Panel(hud, "StatusBack", TL, 92f, -24f, 478f, 112f, "#0A1228CC", CyanSoft);
            Pic(hud, "Avatar", "hud_avatar", TL, 18f, -12f, 138f, 138f, White);
            Pic(hud, "HpBack", "", TL, 160f, -40f, 392f, 34f, "#03060FF2");
            At(hud, "HpBar", TL, 160f, -40f, 392f, 34f);
            Pic(hud, "CoreIcon", "ic_core", TL, 160f, -84f, 38f, 38f, White);
            Txt(hud, "CoreText", "核心 45  +3", 24f, TL, 202f, -84f, 170f, 38f, "L", Gold);
            Pic(hud, "ChipIcon", "ic_chip", TL, 368f, -84f, 38f, 38f, White);
            Txt(hud, "ChipText", "晶片 6  +1", 24f, TL, 410f, -84f, 150f, 38f, "L", Violet);

            At(hud, "Minimap", TR, -24f, -24f, 390f, 142f);
            MinimapLayout(Need(hud, "Minimap"));

            Transform bar = At(hud, "SkillBar", BC, 0f, 22f, 560f, 150f);
            Slot(bar, "SlotDodge", "Space", "ic_dash", "閃避", -201f);
            Slot(bar, "SlotQ", "Q", "", "衝擊波", -67f);
            Slot(bar, "SlotE", "E", "", "電磁護盾", 67f);
            Slot(bar, "SlotR", "R", "", "過載", 201f);

            Transform boss = At(hud, "BossBar", TC, 0f, -26f, 730f, 92f);
            Panel(boss, "Plate", MC, 0f, 2f, 764f, 112f, "#0A1228B3", "#FF5C8A59");
            Txt(boss, "Name", "加密勒索母體", 30f, TL, 4f, 0f, 420f, 44f, "LB", Bright);
            Txt(boss, "Parts", "部位破壞 1 / 2", 22f, TR, -92f, -2f, 230f, 42f, "R", Muted);
            Pic(boss, "Pip0", "hud_pip", TR, -46f, -4f, 38f, 38f, Cyan);
            Pic(boss, "Pip1", "hud_pip_broken", TR, -4f, -4f, 38f, 38f, "#FF994DFF");
            At(boss, "Back", BC, 0f, 8f, 730f, 34f);
            BossBackLayout(Need(boss, "Back"));
        }

        /// <summary>一格技能 112×112，下方是名稱。Cooldown 遮罩的填滿比例由 HUD 與 HudExtras 控制。</summary>
        private static void Slot(Transform bar, string name, string key, string icon, string label, float x)
        {
            Transform slot = Node(bar, name, TC, x, 0f, 112f, 112f);
            Pic(slot, "Plate", "hud_slot", MC, 0f, 0f, 112f, 112f, White);
            SlotIcon(slot, icon);
            Mask(slot, "Cooldown");
            Pic(slot, "Ready", "hud_slot_ready", MC, 0f, 0f, 118f, 118f, "#9EFAFF00");
            Txt(slot, "Seconds", "", 34f, MC, 0f, 0f, 112f, 60f, "CB", White);
            Key(slot, "Cap", key, TL, -8f, 10f, KeyWidth(key));
            Pic(slot, "KeyBack", "", BC, 0f, -34f, 124f, 28f, "#060B1AB3");
            Txt(slot, "Key", label, 20f, BC, 0f, -34f, 130f, 30f, "C", Bright);
        }

        private static void MinimapLayout(Transform map)
        {
            Panel(map, "Plate", MC, 0f, 0f, 390f, 142f, "#0A1228CC", CyanSoft);
            At(map, "Nodes", TC, 0f, -14f, 300f, 40f);
            Txt(map, "Label", "區域 2/4　伺服器走廊　第 1/3 波", 20f, TC, 0f, -56f, 370f, 30f, "C", Bright);
            Pic(map, "Arrow", "ui_arrow", TC, -76f, -90f, 42f, 42f, White);
            Txt(map, "Distance", "18 公尺", 22f, TC, 60f, -94f, 200f, 34f, "L", Gold);
        }

        private static void BossBackLayout(Transform back)
        {
            Pic(back, "PhaseMark", "", MC, 0f, 0f, 4f, 34f, White);
            Line(back, 730f, 34f, "#FF5C8AFF");
        }

        private static void PauseLayout(Transform panel)
        {
            Transform window = Panel(panel, "Window", MC, 0f, 64f, 700f, 820f, Ink, CyanSoft);
            Pic(window, "Header", "ui_header", TL, 4f, -36f, 560f, 96f, "#1A63A6FF");
            Txt(window, "Info", "第 2 關　資料核心　區域 2/4　時間 01:48", 25f, TC, 0f, -152f, 640f, 40f, "C", Muted);
            Txt(panel, "Title", "暫停", 54f, MC, -100f, 390f, 420f, 90f, "LB", Bright);
            Btn(panel, "Resume", "繼續", "ic_play", MC, 0f, 212f, 520f, 84f, "ui_button_main", 38f);
            Btn(panel, "Restart", "重新開始", "ic_retry", MC, 0f, 112f, 520f, 78f, "ui_button", 34f);
            Btn(panel, "LevelSelect", "返回關卡選擇", "ic_map", MC, 0f, 18f, 520f, 78f, "ui_button", 34f);
            Txt(panel, "Warning", "重新開始或返回時，這一場撿到的核心與晶片不會保留", 23f, MC, 0f, -52f, 660f, 44f, "C", "#FFB37AFF");

            Transform volume = Node(panel, "Volume", MC, 0f, -208f, 640f, 240f);
            Pic(volume, "Divider", "", MC, 0f, 116f, 600f, 2f, CyanSoft);
            Pic(volume, "MasterIcon", "ic_volume", MC, -278f, 72f, 42f, 42f, Cyan);
            Txt(volume, "MasterLabel", "主音量", 27f, MC, -180f, 72f, 130f, 46f, "L", Bright);
            At(volume, "Master", MC, 42f, 72f, 300f, 34f);
            Txt(volume, "MasterText", "80%", 27f, MC, 252f, 72f, 90f, 46f, "R", Gold);
            Pic(volume, "MusicIcon", "ic_music", MC, -278f, 10f, 42f, 42f, Cyan);
            Txt(volume, "MusicLabel", "音樂", 27f, MC, -180f, 10f, 130f, 46f, "L", Bright);
            At(volume, "Music", MC, 42f, 10f, 300f, 34f);
            Txt(volume, "MusicText", "100%", 27f, MC, 252f, 10f, 90f, 46f, "R", Gold);
            Pic(volume, "SfxIcon", "ic_spark", MC, -278f, -52f, 42f, 42f, Cyan);
            Txt(volume, "SfxLabel", "音效", 27f, MC, -180f, -52f, 130f, 46f, "L", Bright);
            At(volume, "Sfx", MC, 42f, -52f, 300f, 34f);
            Txt(volume, "SfxText", "100%", 27f, MC, 252f, -52f, 90f, 46f, "R", Gold);

            Pic(panel, "Footer", "", BC, 0f, 0f, 4000f, 92f, "#05081AD9");
            Pic(panel, "FooterLine", "", BC, 0f, 92f, 4000f, 2f, CyanSoft);
            Transform keys = Node(panel, "Keys", BC, 0f, 0f, 1500f, 92f);
            KeyRow(keys);
        }

        private static void ResultLayout(Transform panel)
        {
            Panel(panel, "Window", MC, 0f, 20f, 1420f, 800f, Ink, CyanSoft);
            Pic(panel, "Header", "ui_header", MC, -250f, 344f, 900f, 96f, "#1A63A6FF");
            Txt(panel, "Title", "關卡完成：資料核心", 50f, MC, -220f, 344f, 840f, 80f, "LB", Bright);

            Pic(panel, "Badge", "rank_badge", MC, -450f, 70f, 430f, 430f, Gold);
            Txt(panel, "Rank", "S", 230f, MC, -450f, 74f, 400f, 300f, "CB", Gold);
            Txt(panel, "Detail", "最佳評級更新！", 28f, MC, -450f, -178f, 480f, 50f, "C", Gold);

            string[] icons = { "ic_clock", "ic_heart", "ic_part", "ic_core", "ic_chip" };
            string[] labels = { "時間", "傷害比", "破壞部位", "獲得核心", "獲得晶片" };
            string[] values = { "03:52", "12%", "2 / 2", "+44", "+5" };
            string[] notes = { "", "低於 20% 才有 S", "全部破壞才有 S", "含首次通關 +10", "部位 +2、評級 +3" };
            Transform rows = Node(panel, "Rows", MC, 235f, 36f, 830f, 480f);
            for (int i = 0; i < 5; i++)
            {
                Panel(rows, "RowBack" + i, TL, 0f, i * -96f, 830f, 84f, Deep, "#3DEBFF40");
                Pic(rows, "RowIcon" + i, icons[i], TL, 24f, i * -96f - 18f, 48f, 48f, White);
                Txt(rows, "RowLabel" + i, labels[i], 29f, TL, 92f, i * -96f - 16f, 190f, 52f, "L", Muted);
                Txt(rows, "RowValue" + i, values[i], 38f, TL, 290f, i * -96f - 16f, 200f, 52f, "LB", Bright);
                Txt(rows, "RowNote" + i, notes[i], 23f, TL, 500f, i * -96f - 16f, 306f, 52f, "R", Muted);
            }

            Txt(panel, "Tip", "", 25f, MC, 0f, -233f, 1340f, 40f, "C", "#FFB37AFF");
            Btn(panel, "Retry", "重試", "ic_retry", MC, -452f, -304f, 430f, 84f, "ui_button", 35f);
            Btn(panel, "LevelSelect", "返回關卡選擇", "ic_map", MC, 0f, -304f, 430f, 84f, "ui_button", 35f);
            Btn(panel, "Next", "下一關", "ic_play", MC, 452f, -304f, 430f, 84f, "ui_button_main", 35f);
        }

        // =====================================================================
        // 連線：把新元件接到欄位
        // =====================================================================

        private static void WireSettings(Transform ui)
        {
            SettingsUI settings = Need(ui, "Settings").GetComponent<SettingsUI>();
            Transform panel = Need(ui, "Settings/Panel");
            EditorKit.SetRef(settings, "musicSlider", Need(panel, "Music").GetComponent<Slider>());
            EditorKit.SetRef(settings, "musicText", Need(panel, "MusicText").GetComponent<TMP_Text>());
            EditorKit.SetRef(settings, "sfxSlider", Need(panel, "Sfx").GetComponent<Slider>());
            EditorKit.SetRef(settings, "sfxText", Need(panel, "SfxText").GetComponent<TMP_Text>());
            EditorKit.SetRef(settings, "shakeToggle", Need(panel, "Shake").GetComponent<Toggle>());
            EditorKit.SetRef(settings, "fullscreenToggle", Need(panel, "Fullscreen").GetComponent<Toggle>());
            EditorKit.SetRef(Ensure<ResetProgressUI>(Need(panel, "Reset")), "label", Need(panel, "Reset/Text").GetComponent<TMP_Text>());
        }

        private static void WirePause(Transform volume)
        {
            VolumePanel panel = Ensure<VolumePanel>(volume);
            EditorKit.SetRef(panel, "masterSlider", Need(volume, "Master").GetComponent<Slider>());
            EditorKit.SetRef(panel, "masterText", Need(volume, "MasterText").GetComponent<TMP_Text>());
            EditorKit.SetRef(panel, "musicSlider", Need(volume, "Music").GetComponent<Slider>());
            EditorKit.SetRef(panel, "musicText", Need(volume, "MusicText").GetComponent<TMP_Text>());
            EditorKit.SetRef(panel, "sfxSlider", Need(volume, "Sfx").GetComponent<Slider>());
            EditorKit.SetRef(panel, "sfxText", Need(volume, "SfxText").GetComponent<TMP_Text>());
        }

        private static void WireStory(Transform ui, Transform panel)
        {
            StoryUI story = Ensure<StoryUI>(panel.parent);
            EditorKit.SetRef(story, "panel", panel.gameObject);
            EditorKit.SetRef(story, "picture", Need(panel, "Picture").GetComponent<Image>());
            EditorKit.SetRef(story, "titleText", Need(panel, "Title").GetComponent<TMP_Text>());
            EditorKit.SetRef(story, "bodyText", Need(panel, "Body").GetComponent<TMP_Text>());
            EditorKit.SetRef(story, "pageText", Need(panel, "Page").GetComponent<TMP_Text>());
            EditorKit.SetRef(story, "nextButton", Need(panel, "Next").GetComponent<Button>());
            EditorKit.SetRef(story, "skipButton", Need(panel, "Skip").GetComponent<Button>());
            EditorKit.SetRef(ui.GetComponentInChildren<MainMenuUI>(true), "story", story);
            panel.gameObject.SetActive(false);
        }

        private static void WireDatabase(Transform ui, Transform panel)
        {
            DatabaseUI database = Ensure<DatabaseUI>(panel.parent);
            Transform beasts = Need(panel, "Beasts");
            Transform achievements = Need(panel, "Achievements");
            Transform stories = Need(panel, "StoryList");
            EditorKit.SetRef(database, "panel", panel.gameObject);
            EditorKit.SetRefs(database, "openButtons", new Object[]
            {
                Need(ui, "MainMenu/Database").GetComponent<Button>(),
                Need(ui, "MainMenu/Achievements").GetComponent<Button>(),
                Need(ui, "MainMenu/Story").GetComponent<Button>()
            });
            EditorKit.SetRef(database, "backButton", Need(panel, "Back").GetComponent<Button>());
            EditorKit.SetRef(database, "story", Need(ui, "Story").GetComponent<StoryUI>());
            EditorKit.SetRef(database, "countText", Need(panel, "Count").GetComponent<TMP_Text>());
            EditorKit.SetRefs(database, "tabs", new Object[]
            {
                Need(panel, "TabBeasts").GetComponent<Button>(),
                Need(panel, "TabAchievements").GetComponent<Button>(),
                Need(panel, "TabStory").GetComponent<Button>()
            });
            EditorKit.SetRefs(database, "pages", new Object[] { beasts.gameObject, achievements.gameObject, stories.gameObject });

            // 依圖鑑的順序對應格子：列是關卡，欄是類型
            string[] kinds = { "近戰", "遠程", "特化", "菁英", "Boss" };
            var cells = new Object[Bestiary.Entries.Length];
            var faces = new Object[Bestiary.Entries.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                BestiaryEntry entry = Bestiary.Entries[i];
                Transform cell = Need(beasts, "Cell" + (entry.Level - 1) + Array.IndexOf(kinds, entry.Kind));
                cells[i] = cell.GetComponent<Button>();
                faces[i] = Need(cell, "Face").GetComponent<Image>();
            }

            EditorKit.SetRefs(database, "cells", cells);
            EditorKit.SetRefs(database, "portraits", faces);
            Transform card = Need(beasts, "Detail");
            EditorKit.SetRef(database, "detailPortrait", Need(card, "Face").GetComponent<Image>());
            EditorKit.SetRef(database, "detailName", Need(card, "Name").GetComponent<TMP_Text>());
            EditorKit.SetRef(database, "detailKind", Need(card, "Kind").GetComponent<TMP_Text>());
            EditorKit.SetRef(database, "detailStats", Need(card, "Stats").GetComponent<TMP_Text>());
            EditorKit.SetRef(database, "detailAbility", Need(card, "Ability").GetComponent<TMP_Text>());
            EditorKit.SetRef(database, "detailCounter", Need(card, "Counter").GetComponent<TMP_Text>());
            Fit(card, "Name", 30f);
            Fit(card, "Ability", 20f);
            Fit(card, "Counter", 20f);

            int count = Achievements.All.Length;
            var icons = new Object[count];
            var names = new Object[count];
            var texts = new Object[count];
            var progress = new Object[count];
            for (int i = 0; i < count; i++)
            {
                Transform item = Need(achievements, "Item" + i);
                icons[i] = Need(item, "Icon").GetComponent<Image>();
                names[i] = Need(item, "Name").GetComponent<TMP_Text>();
                texts[i] = Need(item, "Text").GetComponent<TMP_Text>();
                progress[i] = Need(item, "Progress").GetComponent<TMP_Text>();
            }

            EditorKit.SetRefs(database, "achievementIcons", icons);
            EditorKit.SetRefs(database, "achievementNames", names);
            EditorKit.SetRefs(database, "achievementTexts", texts);
            EditorKit.SetRefs(database, "achievementProgress", progress);
            EditorKit.SetRef(database, "openingButton", Need(stories, "OpeningCard/Play").GetComponent<Button>());
            EditorKit.SetRef(database, "endingButton", Need(stories, "EndingCard/Play").GetComponent<Button>());
            EditorKit.SetRef(database, "endingImage", Need(stories, "EndingCard/Image").GetComponent<Image>());
            EditorKit.SetRef(database, "endingText", Need(stories, "EndingCard/Title").GetComponent<TMP_Text>());
            panel.gameObject.SetActive(false);
        }

        private static void WireLevelSelect(Transform ui)
        {
            Transform select = Need(ui, "LevelSelect");
            var layout = Need(select, "List").GetComponent<VerticalLayoutGroup>();
            layout.spacing = 15f;

            Transform card = Need(select, "List/CardTemplate");
            ((RectTransform)card).sizeDelta = new Vector2(860f, 136f);
            var background = card.GetComponent<Image>();
            Slice(background, "ui_panel", 860f, 136f);
            Drop(card, "Frame");
            Image outline = Line(card, 860f, 136f, CyanSoft);
            Need(card, "MapThumb").GetComponent<Image>().preserveAspect = true;
            Fit(select, "Cores", 18f);
            Fit(select, "Chips", 18f);
            Fit(card, "Title", 24f);
            Fit(card, "Detail", 16f);
            EditorKit.SetRef(Ensure<SkillButtonHint>(Need(select, "SkillTree")), "label", Need(select, "SkillTree/Text").GetComponent<TMP_Text>());

            LevelMapThumb thumb = Ensure<LevelMapThumb>(card);
            EditorKit.SetRef(thumb, "image", Need(card, "MapThumb").GetComponent<Image>());
            EditorKit.SetRef(thumb, "lockIcon", Need(card, "Lock").GetComponent<Image>());
            EditorKit.SetRef(thumb, "outline", outline);
            EditorKit.SetRef(thumb, "rankText", Need(card, "Rank").GetComponent<TMP_Text>());
            Ensure<LevelCardHover>(card);
            Ensure<ButtonHover>(card);
            EditorKit.SetFloat(card.GetComponent<ButtonHover>(), "scale", 1.015f);

            Transform panel = Need(select, "Preview");
            LevelPreviewUI preview = Ensure<LevelPreviewUI>(panel);
            Image map = Need(panel, "Map").GetComponent<Image>();
            map.preserveAspect = true;
            EditorKit.SetRef(preview, "owner", ui.GetComponentInChildren<LevelSelectUI>(true));
            EditorKit.SetRef(preview, "cardRoot", Need(select, "List"));
            EditorKit.SetRef(preview, "mapImage", map);
            EditorKit.SetRef(preview, "bossImage", Need(panel, "Boss").GetComponent<Image>());
            EditorKit.SetRef(preview, "bossText", Need(panel, "BossName").GetComponent<TMP_Text>());
            EditorKit.SetRef(preview, "titleText", Need(panel, "Title").GetComponent<TMP_Text>());
            EditorKit.SetRef(preview, "recordText", Need(panel, "Record").GetComponent<TMP_Text>());
            EditorKit.SetRef(preview, "sectorText", Need(panel, "Sectors").GetComponent<TMP_Text>());
            EditorKit.SetRef(preview, "enterButton", Need(panel, "Enter").GetComponent<Button>());
            EditorKit.SetRef(preview, "guardianIcon", Art("ic_skull"));

            var images = new Object[4];
            var names = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                images[i] = Need(panel, "Mobs/Mob" + i).GetComponent<Image>();
                names[i] = Need(panel, "Mobs/MobName" + i).GetComponent<TMP_Text>();
                Fit(panel, "Mobs/MobName" + i, 12f);
            }

            EditorKit.SetRefs(preview, "mobImages", images);
            EditorKit.SetRefs(preview, "mobTexts", names);
            EditorKit.SetRefs(preview, "timeTexts", new Object[]
            {
                Need(panel, "TimeS").GetComponent<TMP_Text>(),
                Need(panel, "TimeA").GetComponent<TMP_Text>(),
                Need(panel, "TimeB").GetComponent<TMP_Text>()
            });
            Fit(panel, "BossName", 16f);
            Fit(panel, "Title", 28f);
            Fit(panel, "Sectors", 15f);
            WriteBosses(preview);
        }

        /// <summary>Boss 的 id 與名稱直接讀 prefab 的 EnemyData，改名稱時不會不一致。</summary>
        private static void WriteBosses(LevelPreviewUI preview)
        {
            string[] prefabs = P2Builder.BossPrefabs;
            var ids = new List<string>();
            var names = new List<string>();
            foreach (string prefab in prefabs)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(Paths.Prefabs + "/" + prefab + ".prefab");
                var boss = root != null ? root.GetComponent<BossController>() : null;
                ids.Add(boss != null && boss.Data != null ? boss.Data.id : string.Empty);
                names.Add(boss != null && boss.Data != null ? boss.Data.displayName : string.Empty);
            }

            SetStrings(preview, "bossIds", ids);
            SetStrings(preview, "bossNames", names);
        }

        private static void WireSkillTree(Transform panel)
        {
            Transform card = Need(panel, "Grid/NodeTemplate");
            Slice(card.GetComponent<Image>(), "ui_panel", 280f, 336f);
            Drop(card, "Frame");
            Image outline = Line(card, 280f, 336f, Cyan);
            EditorKit.SetRef(card.GetComponent<SkillNodeView>(), "outline", outline);
            Fit(panel, "Cores", 18f);
            Fit(panel, "Chips", 18f);
            Fit(card, "Status", 12f);
            Fit(card, "Description", 13f);
        }

        private static void WireHud(Transform hud)
        {
            var vignette = Ensure<Image>(Need(hud, "Vignette"));
            vignette.sprite = Art("hud_vignette");
            vignette.color = Hex("#FF1A3300");
            vignette.raycastTarget = false;

            Transform hp = Need(hud, "HpBar");
            hp.GetComponent<Image>().color = Hex("#00000000");
            Drop(hp, "Frame");
            Image fill = Need(hp, "Fill").GetComponent<Image>();
            fill.sprite = Art("hud_fill");
            Line(hp, 392f, 34f, Cyan);
            Need(hp, "HpText").SetAsLastSibling();

            Transform back = Need(hud, "BossBar/Back");
            Drop(back, "Frame");
            Need(back, "Trail").GetComponent<Image>().sprite = Art("hud_fill");
            Need(back, "Fill").GetComponent<Image>().sprite = Art("hud_fill");

            Transform map = Need(hud, "Minimap");
            map.GetComponent<Image>().color = Hex("#00000000");
            Drop(map, "Frame");
            Fit(hud, "CoreText", 16f);
            Fit(hud, "ChipText", 16f);
            Fit(hud, "BossBar/Name", 20f);
            Fit(map, "Label", 13f);

            string[] slots = { "SlotQ", "SlotE", "SlotR", "SlotDodge" };
            var seconds = new Object[3];
            var frames = new Object[4];
            for (int i = 0; i < slots.Length; i++)
            {
                Transform slot = Need(hud, "SkillBar/" + slots[i]);
                var plain = slot.GetComponent<Image>();
                if (plain != null)
                {
                    plain.color = Hex("#00000000"); // 舊的方形底，改用 Plate
                }

                frames[i] = Need(slot, "Ready").GetComponent<Image>();
                Fit(slot, "Key", 13f);
                if (i < 3)
                {
                    seconds[i] = Need(slot, "Seconds").GetComponent<TMP_Text>();
                }
            }

            HudExtras extras = Ensure<HudExtras>(hud);
            EditorKit.SetRef(extras, "hpFill", fill);
            EditorKit.SetRef(extras, "vignette", vignette);
            EditorKit.SetRef(extras, "dodgeMask", Need(hud, "SkillBar/SlotDodge/Cooldown").GetComponent<Image>());
            EditorKit.SetRefs(extras, "skillSeconds", seconds);
            EditorKit.SetRefs(extras, "readyFrames", frames);

            BossBarExtras boss = Ensure<BossBarExtras>(Need(hud, "BossBar"));
            EditorKit.SetRefs(boss, "pips", new Object[]
            {
                Need(hud, "BossBar/Pip0").GetComponent<Image>(),
                Need(hud, "BossBar/Pip1").GetComponent<Image>()
            });
            EditorKit.SetRef(boss, "intact", Art("hud_pip"));
            EditorKit.SetRef(boss, "broken", Art("hud_pip_broken"));
            EditorKit.SetRef(boss, "phaseMark", Need(hud, "BossBar/Back/PhaseMark").GetComponent<Image>());
        }

        private static void WireResult(ResultUI result, Transform panel)
        {
            var values = new Object[5];
            var notes = new Object[5];
            for (int i = 0; i < 5; i++)
            {
                values[i] = Need(panel, "Rows/RowValue" + i).GetComponent<TMP_Text>();
                notes[i] = Need(panel, "Rows/RowNote" + i).GetComponent<TMP_Text>();
                Fit(panel, "Rows/RowNote" + i, 15f);
            }

            Fit(panel, "Title", 30f);
            EditorKit.SetRefs(result, "rowValues", values);
            EditorKit.SetRefs(result, "rowNotes", notes);
            EditorKit.SetRef(result, "rankBadge", Need(panel, "Badge").GetComponent<Image>());
            EditorKit.SetRef(result, "tipText", Need(panel, "Tip").GetComponent<TMP_Text>());
            EditorKit.SetRef(result, "nextButton", Need(panel, "Next").GetComponent<Button>());
        }

        private static void Float(Transform ui, string path, float amplitude, float speed, float phase)
        {
            UIFloat item = Ensure<UIFloat>(Need(ui, path));
            EditorKit.SetFloat(item, "amplitude", amplitude);
            EditorKit.SetFloat(item, "speed", speed);
            EditorKit.SetFloat(item, "phase", phase);
        }

        // =====================================================================
        // 小工具：找到就沿用，沒有才建立，最後移到最上層（呼叫順序 = 疊放順序）
        // =====================================================================

        private static Transform Need(Transform parent, string path)
        {
            Transform found = parent.Find(path);
            if (found == null)
            {
                throw new InvalidOperationException("介面找不到「" + parent.name + "/" + path + "」。請先執行選單 CyberInvasion/1、2、3、4。");
            }

            return found;
        }

        private static T Ensure<T>(Transform target) where T : Component
        {
            var component = target.GetComponent<T>();
            return component != null ? component : target.gameObject.AddComponent<T>();
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform found = parent.Find(name);
            return found != null ? found : TestSceneBuilder.UIObject(parent.gameObject, name).transform;
        }

        private static void Put(Transform target, Vector2 anchor, float x, float y, float width, float height)
        {
            TestSceneBuilder.Place(target.gameObject, anchor, anchor, new Vector2(x, y), new Vector2(width, height));
            target.SetAsLastSibling();
        }

        private static Transform Node(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height)
        {
            Transform node = Child(parent, name);
            Put(node, anchor, x, y, width, height);
            return node;
        }

        /// <summary>只移動既有的物件，不改外觀。</summary>
        private static Transform At(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height)
        {
            Transform node = Need(parent, name);
            Put(node, anchor, x, y, width, height);
            return node;
        }

        /// <summary>填滿父物件。</summary>
        private static Transform Full(Transform parent, string name)
        {
            Transform node = Child(parent, name);
            TestSceneBuilder.Stretch(node.gameObject, 0f);
            node.SetAsLastSibling();
            return node;
        }

        /// <summary>蓋住整個畫面的面板（不透明、擋住後面的按鈕），回傳 {name}/Panel。</summary>
        private static Transform Overlay(Transform ui, string name)
        {
            Transform panel = Full(Full(ui, name), "Panel");
            var image = Ensure<Image>(panel);
            image.color = Hex("#05081AFF");
            image.raycastTarget = true;
            panel.gameObject.SetActive(true);
            return panel;
        }

        private static void Hide(Transform parent, string name)
        {
            Transform found = parent.Find(name);
            if (found != null)
            {
                found.gameObject.SetActive(false);
            }
        }

        private static void Drop(Transform parent, string name)
        {
            Transform found = parent.Find(name);
            if (found != null)
            {
                Object.DestroyImmediate(found.gameObject);
            }
        }

        /// <param name="sprite">圖片檔名，空字串表示純色方塊。</param>
        private static Image Pic(Transform parent, string name, string sprite, Vector2 anchor, float x, float y, float width, float height,
            string color)
        {
            Transform node = Node(parent, name, anchor, x, y, width, height);
            var image = Ensure<Image>(node);
            if (sprite.Length > 0)
            {
                image.sprite = Art(sprite);
            }

            image.type = Image.Type.Simple;
            image.color = Hex(color);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>切角面板：底色加外框。</summary>
        private static Transform Panel(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height,
            string fill, string line)
        {
            Transform node = Node(parent, name, anchor, x, y, width, height);
            var image = Ensure<Image>(node);
            Slice(image, "ui_panel", width, height);
            image.color = Hex(fill);
            image.raycastTarget = false;
            Line(node, width, height, line);
            return node;
        }

        /// <summary>在物件上加一層切角外框，沿用同名的舊外框。</summary>
        private static Image Line(Transform target, float width, float height, string color)
        {
            Transform node = Full(target, "Line");
            var image = Ensure<Image>(node);
            Slice(image, "ui_panel_line", width, height);
            image.color = Hex(color);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>九宮格：尺寸比邊框小時等比例縮小邊角，避免變形。</summary>
        private static void Slice(Image image, string sprite, float width, float height)
        {
            image.sprite = Art(sprite);
            image.type = Image.Type.Sliced;
            image.fillCenter = sprite != "ui_panel_line";
            image.pixelsPerUnitMultiplier = Mathf.Max(1f, PanelBorder * 2f / Mathf.Min(width, height));
        }

        /// <param name="style">L、C、R 為垂直置中的靠左、置中、靠右，T 為靠上置中，P 為靠左上的段落；加上 B 是粗體。</param>
        private static TMP_Text Txt(Transform parent, string name, string text, float size, Vector2 anchor, float x, float y,
            float width, float height, string style, string color)
        {
            Transform node = parent.Find(name);
            TMP_Text label = node != null ? node.GetComponent<TMP_Text>() : null;
            if (label == null)
            {
                label = TestSceneBuilder.UIText(parent.gameObject, name, text, size, _font, TextAlignmentOptions.Center);
            }

            Put(label.transform, anchor, x, y, width, height);
            label.text = text;
            label.enableAutoSizing = false;
            label.fontSize = size;
            label.color = Hex(color);
            label.raycastTarget = false;
            label.alignment = style[0] == 'L' ? TextAlignmentOptions.Left
                : style[0] == 'R' ? TextAlignmentOptions.Right
                : style[0] == 'T' ? TextAlignmentOptions.Top
                : style[0] == 'P' ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center;
            label.fontStyle = style.Length > 1 ? FontStyles.Bold : FontStyles.Normal;
            return label;
        }

        /// <summary>文字太長時自動縮小，最小到 minimum。</summary>
        private static void Fit(Transform parent, string path, float minimum)
        {
            var label = Need(parent, path).GetComponent<TMP_Text>();
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = minimum;
            label.enableAutoSizing = true;
        }

        private static Button Btn(Transform parent, string name, string label, string icon, Vector2 anchor, float x, float y,
            float width, float height, string sprite, float size)
        {
            Transform node = parent.Find(name);
            Button button = node != null ? node.GetComponent<Button>()
                : TestSceneBuilder.UIButton(parent.gameObject, name, label, Vector2.zero, null, _font);
            if (button == null)
            {
                throw new InvalidOperationException("介面的「" + name + "」不是按鈕");
            }

            Transform target = button.transform;
            Put(target, anchor, x, y, width, height);
            var image = (Image)button.targetGraphic;
            Slice(image, sprite, width, height);
            image.color = Color.white;
            image.raycastTarget = true;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.86f, 0.9f, 0.95f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 0.7f, 0.8f, 1f);
            colors.disabledColor = new Color(0.42f, 0.44f, 0.52f, 0.75f);
            button.colors = colors;
            Ensure<ButtonSfx>(target);
            Ensure<ButtonHover>(target);
            Drop(target, "Frame");

            bool hasIcon = icon.Length > 0;
            if (hasIcon)
            {
                Pic(target, "Icon", icon, ML, height * 0.36f, 0f, height * 0.46f, height * 0.46f, White);
            }

            var text = Need(target, "Text").GetComponent<TMP_Text>();
            var rect = (RectTransform)text.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(hasIcon ? height * 1.06f : 12f, 0f);
            rect.offsetMax = new Vector2(-12f, 0f);
            text.text = label;
            text.enableAutoSizing = false;
            text.fontSize = size;
            text.alignment = hasIcon ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            text.color = Color.white;
            return button;
        }

        /// <summary>鍵帽：高 52，寬度自訂。</summary>
        private static void Key(Transform parent, string name, string label, Vector2 anchor, float x, float y, float width)
        {
            Image cap = Pic(parent, name, "key_cap", anchor, x, y, width, KeyHeight(width), White);
            cap.type = Image.Type.Sliced;
            cap.pixelsPerUnitMultiplier = 1.8f;
            Txt(cap.transform, "Text", label, KeyFont(label, width), MC, 0f, 3f, width, KeyHeight(width), "CB", "#1B2747FF");
        }

        private static float KeyHeight(float width)
        {
            return width < 44f ? 36f : width < 50f ? 44f : 52f;
        }

        private static float KeyFont(string label, float width)
        {
            return label.Length > 2 ? Mathf.Min(24f, width * 0.24f) : KeyHeight(width) * 0.46f;
        }

        private static float KeyWidth(string key)
        {
            return key.Length > 1 ? 78f : 36f;
        }

        private static void SlotIcon(Transform slot, string icon)
        {
            if (icon.Length > 0)
            {
                Pic(slot, "Icon", icon, MC, 0f, 0f, 62f, 62f, Cyan);
                return;
            }

            Transform existing = slot.Find("Icon"); // Q、E、R 的圖示由 ArtInstaller 放好
            if (existing != null)
            {
                Put(existing, MC, 0f, 0f, 88f, 88f);
            }
        }

        private static void Mask(Transform slot, string name)
        {
            Image mask = Pic(slot, name, "hud_slot_mask", MC, 0f, 0f, 112f, 112f, "#02040CC7");
            mask.type = Image.Type.Filled;
            mask.fillMethod = Image.FillMethod.Radial360;
            mask.fillOrigin = (int)Image.Origin360.Top;
            mask.fillClockwise = false;
            mask.fillAmount = 0f;
        }

        /// <summary>畫布至少有 1920×1080：21:9 往左右延伸、16:10 往上下延伸，都不裁切（SDD §3.13）。</summary>
        private static void FitScreen(GameObject root)
        {
            foreach (CanvasScaler scaler in root.GetComponentsInChildren<CanvasScaler>(true))
            {
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
        }

        private static void SetStrings(Object target, string field, List<string> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).stringValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite Art(string name)
        {
            if (name.StartsWith("story_"))
            {
                return ArtInstaller.Import(Paths.Resources + "/Story/" + name + ".jpg", 100f);
            }

            bool runtime = Array.IndexOf(RuntimeArt, name) >= 0;
            bool sliced = name.StartsWith("ui_panel") || name.StartsWith("ui_button");
            float border = sliced ? PanelBorder : name == "key_cap" ? 30f : 0f;
            return ArtInstaller.Import((runtime ? ResourceUI : UI) + name + ".png", 100f, border);
        }

        private static Color Hex(string value)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(value, out color))
            {
                throw new FormatException("顏色格式錯誤：" + value);
            }

            return color;
        }

        private static void SetAppIcon()
        {
            const string path = UI + "app_icon.png";
            ArtInstaller.Import(path, 100f);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }
    }
}
