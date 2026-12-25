# 素材與授權清單（NFR-5、TC-LIC-01）

每加入一項外部素材就在這裡新增一列；授權未確認的素材不得使用。遊戲中的「製作群」讀 `Assets/_Project/Data/Credits.asset`，新增素材時兩邊都要更新。檔案路徑都在 `Assets/_Project` 底下。

## 外部素材

| 素材 | 用途 | 作者 | 來源網址 | 授權 | 加入日期 |
|---|---|---|---|---|---|
| Noto Sans TC | UI 中文字型（TMP Dynamic Font Asset）、標題字 | Google、Adobe | https://fonts.google.com/noto/specimen/Noto+Sans+TC | SIL Open Font License 1.1 | 2026-12-21 |
| Liberation Sans（TMP Essential Resources 內附） | TMP 預設英數字型 | Red Hat | Unity TextMeshPro 套件 | SIL Open Font License 1.1 | 2026-12-21 |

## 自製素材

作者都是第 14 組。圖片過程中由 AI 協助製作（Claude），原稿與產生程式在 `art_source/`；音樂與音效過程中由 AI 協助製作（Claude 編寫合成程式），沒有取樣素材，程式在 `audio_source/`。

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
| Resources/PerkIcons（12） | 三選一強化的圖示；程式 `art_source/extras.py` | 2026-12-23 |
| Resources/Sfx（3） | 精準閃避、強化出現、選好強化的音效；程式 `audio_source/extras.py` | 2026-12-23 |
| Art/Game/Maps（40）、Art/Game/Level（10） | 每關 2 種新掩體、4 種地面痕跡、2 種牆面設備；五關閘門、失控車輛、區域編號；程式 `art_source/gen11.py` | 2026-12-24 |
| Art/Game/Combat（3） | 爆散的火花與碎片、電磁護盾；程式 `art_source/gen11.py` | 2026-12-24 |
| Resources/Sfx（32） | 怪物、Boss、陷阱、護盾、閘門等音效；程式 `audio_source/combat.py` | 2026-12-24 |
| Resources/Ambience（5） | 五關環境音，各 24 秒循環；程式 `audio_source/combat.py` | 2026-12-24 |
| square／circle／ring（EditorKit.cs 產生） | 開發期佔位圖、介面底色 | 2026-12-06 |
| RingEffect.cs、RingBurst.cs（程式產生） | 衝擊波與護盾光圈、爆炸光圈 | 2026-12-13 |
