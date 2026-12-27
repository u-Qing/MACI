# 素材與授權清單（NFR-5、TC-LIC-01）

每加入一項外部素材就在這裡新增一列；授權未確認的素材不得使用。遊戲中的「製作群」讀 `Assets/_Project/Data/Credits.asset`，新增素材時兩邊都要更新。檔案路徑都在 `Assets/_Project` 底下。

## 外部素材

| 素材 | 用途 | 作者 | 來源網址 | 授權 | 加入日期 |
|---|---|---|---|---|---|
| Noto Sans TC | UI 中文字型（TMP Dynamic Font Asset）、標題字 | Google、Adobe | https://fonts.google.com/noto/specimen/Noto+Sans+TC | SIL Open Font License 1.1 | 2026-12-21 |
| Liberation Sans（TMP Essential Resources 內附） | TMP 預設英數字型 | Red Hat | Unity TextMeshPro 套件 | SIL Open Font License 1.1 | 2026-12-21 |

## 自製素材

作者都是第 14 組。圖片過程中由 AI 協助製作（Claude），原稿與產生程式在 `art_source/`；音樂與音效過程中由 AI 協助製作（Claude 編寫合成程式），沒有取樣素材，程式在 `audio_source/synth.py`。

| 檔案（張／個） | 用途 | 加入日期 |
|---|---|---|
| Art/Game/Player（12） | 玩家待機、走路、護目鏡、閃避、倒地、閃白；槍 | 2026-12-22 |
| Art/Game/Enemies（190） | 19 種小怪，各 10 張 | 2026-12-22 |
| Art/Game/Boss（70） | 5 隻 Boss 各 11 張；5 種部位各 3 張 | 2026-12-22 |
| Art/Game/Combat（16） | 子彈、核心、準星、影子、能量盾、陷阱、危害區、守關者封印 | 2026-12-22 |
| Art/Game/Level（1）、Art/Game/Maps（40） | 閘門；五關主題地磚各 8 張 | 2026-12-22 |
| Art/Game/UI（54） | 標題、按鈕、外框、圖示、HUD、評級徽章、背景、遊戲圖示 | 2026-12-22 |
| Resources/UI（12）、Portraits（24）、LevelMaps（5） | 面板、教學圖示、怪物頭像、關卡縮圖 | 2026-12-22 |
| Resources/Story（7） | 開場 4 張、結局 3 張 | 2026-12-22 |
| Resources/SkillIcons（12） | 技能圖示 | 2026-12-22 |
| Audio/Music（4） | 選單、戰鬥、Boss、Boss 第二階段 | 2026-12-22 |
| Audio/SFX（21） | 音效 | 2026-12-22 |
| Resources/Characters（38） | 四名角色的頭像、立繪，三名新角色的動作圖；程式 `art_source/heroes.py` | 2026-12-23 |
| Resources/Cosmetics（138） | 三種角色配色 132 張、子彈 6 張；程式 `art_source/extras.py` | 2026-12-23 |
| Resources/UI/ex_*（13）、PerkIcons（12）、Fx（1） | 按鈕與規則圖示、強化圖示、掩體痕跡；程式 `art_source/extras.py` | 2026-12-23 |
| Resources/Sfx（13） | 停電、復電、購買、換裝、精準閃避、強化、守關者、岔路、傳送、連殺、任務、新紀錄；程式 `audio_source/extras.py` | 2026-12-23 |
| Resources/Characters（52，取代 38）、Cosmetics 角色配色（144，取代 132） | 四名角色改為新造型，加上近戰姿勢、槍、近戰武器與子彈；程式 `art_source/human_heroes.py`、`gear.py` | 2026-12-24 |
| Resources/Characters（8）、Cosmetics（24）的 `acts_front`、`acts_side` | 四名角色的動作總圖（A 正面、B 側身，各 88 格），原色與三種配色；程式 `art_source/frames.py`、`acts.py`、`styles.py` | 2026-12-24 |
| Resources/SkillIcons（68）、Fx（14） | 四名角色的技能圖示、揮擊與技能特效；程式 `art_source/gear.py` | 2026-12-24 |
| Resources/Story（2，重畫）、遊戲圖示（重畫） | 開場第 4 頁、結局第 3 頁、app_icon | 2026-12-24 |
| Resources/HeroSfx（29） | 四名角色的射擊、近戰與技能音效；程式 `audio_source/synth_heroes.py` | 2026-12-25 |
| Resources/EnemySfx（23） | 怪物與 Boss 的攻擊音效；程式 `audio_source/synth_enemies.py` | 2026-12-25 |
| Resources/BossSfx（36） | Boss 專屬普攻與技能音效；程式 `audio_source/synth_bosses.py` | 2026-12-25 |
| Resources/BossFx（97） | Boss 專屬普攻與技能特效；程式 `art_source/gen_bossfx.py` | 2026-12-25 |
| Resources/EnemyFx（150） | 小怪、菁英與詞綴特效，金色票證的標記與子彈；程式 `art_source/gen_enemyfx.py` | 2026-12-25 |
| Resources/Sfx（11）、Ambience（5） | 陷阱、分身、護盾、干擾、車輛、閘門等場景音效，五關環境音 | 2026-12-25 |
| Art/Game/UI 的 bg_menu_heroes、full_*（5） | 擴充版主選單背景、「角色」頁全身圖；過程中由 AI 協助製作（PixAI、Gemini 生成後修改） | 2026-12-26 |
| Art/Game/Maps/levelN/theme（123）、Resources/City1–5（235 張與 5 份 layers.json）、LevelMaps（5） | 擴充版五關主題地圖：場地切塊、主題掩體、城市背景圖層、關卡縮圖；過程中由 AI 協助製作（Claude，以程式繪製），程式在 `art_source/maps/` | 2026-12-27 |
| Art/Game/UI/title_logo_en（1） | 擴充版英文標題，字形自製 | 2026-12-26 |
| square／circle／ring（EditorKit.cs 產生） | 開發期佔位圖、特效 | 2026-12-06 |
| RingEffect.cs、RingBurst.cs（程式產生） | 衝擊波與護盾光圈、爆炸光圈 | 2026-12-13 |
