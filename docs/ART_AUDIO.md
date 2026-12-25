# 美術與音樂（2026-12-18）

套用步驟見 `docs/TESTS_M4.md`。執行選單 7 之後，開 MainMenu 按 Play，走一次 主選單 → 設定 → 關卡選擇 → 技能樹 → 關卡 1 → 關卡 2，逐項檢查。

## 檢查項目
**圖片**
- [ ] 玩家、4 種小怪、2 隻 Boss 的動畫與圖層：逐項見 `docs/TESTS_M4.md` 的「角色與怪物動畫」
- [ ] 四種子彈分得出來（玩家藍、封包獸粉紅、狙擊手黃、Boss 橘）
- [ ] 地板、牆、閘門（關閉紅色、打開半透明綠色）、機櫃；走到牆邊不會穿牆，門口可以通過
- [ ] 主選單、設定、關卡選擇、技能樹、暫停、結算的按鈕和外框；16:9 與 21:9 都不變形（TC-UI-01）
- [ ] 技能圖示（HUD 3 個、技能樹 6 個），說明文字沒有重疊

**聲音**
- [ ] 選單曲 → 進關卡換戰鬥曲 → Boss 啟動換 Boss 曲 → Boss 血量低於 50% 再換一首（TC-AUD-02）
- [ ] 暫停時音樂變小聲；過關、失敗有各自的音效
- [ ] 射擊、命中、受傷、閃避、怪物死亡、部位破壞、拾取、Q／E／R、閘門、按鈕、技能解鎖、Boss 警告、修復包、成就、低血量心跳都有聲音（TC-AUD-02）
- [ ] 音量：設定畫面與暫停選單的拉桿調到 0 時完全無聲（TC-AUD-01）

**紀錄**
- [ ] 製作群多了圖片、音樂兩行來源（TC-UI-04、TC-LIC-01）
- [ ] Test Runner 的 EditMode 共 132 個，全部通過

## 素材清單（併入 docs/ASSETS.md）
| 檔案（Assets/_Project 底下） | 用途 | 來源 | 授權 |
|---|---|---|---|
| Art/Game/Player（12） | 玩家：待機、走路 6 格、護目鏡、閃避、倒地、閃白；槍 | 第 14 組，過程中由 AI 協助製作（Claude）；原稿 `art_source/` | 自製 |
| Art/Game/Enemies（190） | 19 種小怪，各 10 張（待機、移動 6 格、臉、蓄力臉、閃白） | 同上 | 自製 |
| Art/Game/Boss（70） | 5 隻 Boss 各 11 張（另含裂痕）；5 種部位各 3 張（完整、破壞、閃白） | 同上 | 自製 |
| Art/Game/Combat（16） | 守關者封印、子彈 ×6、高能核心、準星、影子、槍口閃光、能量盾 ×2、陷阱、危害區、束縛鎖鏈 | 同上 | 自製 |
| Art/Game/Level（1）、Art/Game/Maps（40） | 閘門；五關主題地磚各 8 張（地板 ×3、門口、牆、牆正面、關卡外、掩體） | 同上 | 自製 |
| Resources/LevelMaps（5） | 關卡選擇的地圖縮圖 | 同上 | 自製 |
| Art/Game/UI（54） | 標題、按鈕 ×2、外框、圖示、鍵帽、HUD、評級徽章、主選單角色、背景 ×2、遊戲圖示 | 同上；標題字用 Noto Sans TC（SIL OFL 1.1） | 自製 |
| Resources/UI（12）、Resources/Portraits（24） | 切角面板與外框、教學圖示 ×7、獎盃、警告條紋、修復包；24 種怪物的頭像 | 同上 | 自製 |
| Resources/Story（7） | 劇情圖片：開場 4 張、結局 3 張 | 同上 | 自製 |
| Resources/SkillIcons（12） | 技能圖示（基礎 6、進階 6） | 同上 | 自製 |
| Audio/Music（4） | 選單、戰鬥、Boss、Boss 第二階段 | 第 14 組，過程中由 AI 協助製作（Claude 編寫合成程式），沒有取樣素材；`audio_source/synth.py` | 自製 |
| Audio/SFX（21） | 音效 | 同上 | 自製 |

## 程式
| 檔案 | 說明 |
|---|---|
| Scripts/Systems/AudioManager.cs、Sfx.cs | 音樂切換、音效、音量；由選單 7 加到 `_Systems.prefab` |
| Scripts/Systems/SfxOnSpawn.cs、Scripts/Level/GateSfx.cs、Scripts/UI/ButtonSfx.cs | 子彈與特效、閘門、按鈕的音效 |
| Scripts/UI/SkillIconView.cs | 技能樹圖示 |
| Scripts/Visuals/（CharacterVisual、PlayerVisual、EnemyVisual、BossVisual、BodyPartVisual、DeathGhost、VisualMath） | 角色分層動畫；只改外觀，不碰碰撞與數值 |
| Scripts/Enemies/Behaviours/RangedShootBehaviour.cs | 取代原檔：開火前 0.4 秒預兆 |
| Editor/ArtInstaller.cs、CharacterInstaller.cs、M4Builder.cs、UIBuilder.cs | 選單 7；介面另見 `UI.md` |
| Tests/EditMode/AudioTests.cs、VisualTests.cs | 切歌規則、動畫計算 |

取代的既有檔案見 docs/TESTS_P2.md。在程式裡播放音效：`AudioManager.PlaySfx(Sfx.Click);`
