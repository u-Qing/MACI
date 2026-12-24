using NUnit.Framework;

namespace CyberInvasion.Tests
{
    /// <summary>TC-AUD-02 的切歌規則、TC-AUD-01 的音量換算。</summary>
    public class AudioTests
    {
        [Test]
        public void Music_MenuStates_PlayMenuTrack()
        {
            foreach (GameState state in new[] { GameState.MainMenu, GameState.LevelSelect, GameState.SkillTree, GameState.Credits })
            {
                Assert.AreEqual(MusicTrack.Menu, AudioManager.SelectTrack(state, false, 1f, MusicTrack.Battle));
            }
        }

        [Test]
        public void Music_Gameplay_SwitchesWithBossHp()
        {
            Assert.AreEqual(MusicTrack.Battle, AudioManager.SelectTrack(GameState.Gameplay, false, 1f, MusicTrack.Menu));
            Assert.AreEqual(MusicTrack.Boss, AudioManager.SelectTrack(GameState.Gameplay, true, 0.5f, MusicTrack.Battle));
            Assert.AreEqual(MusicTrack.BossPhase2, AudioManager.SelectTrack(GameState.Gameplay, true, 0.49f, MusicTrack.Boss));
        }

        [Test]
        public void Music_Result_KeepsTrackAndDucks()
        {
            Assert.AreEqual(MusicTrack.BossPhase2, AudioManager.SelectTrack(GameState.Victory, false, 1f, MusicTrack.BossPhase2));
            Assert.Less(AudioManager.DuckFor(GameState.Victory), AudioManager.DuckFor(GameState.Pause));
            Assert.AreEqual(1f, AudioManager.DuckFor(GameState.Gameplay));
        }

        /// <summary>怪物與場景音效、五關環境音都要有檔案，編號和表格要一致（FR-7.2）。</summary>
        [Test]
        public void ExtraSounds_AllHaveClips()
        {
            var used = new System.Collections.Generic.HashSet<string>();
            foreach (Sfx sound in System.Enum.GetValues(typeof(Sfx)))
            {
                if (sound < Sfx.PerfectDodge)
                {
                    continue;
                }

                string path = AudioManager.ResourcePath(sound);
                Assert.IsNotNull(path, sound.ToString());
                Assert.IsTrue(used.Add(path), path + " 重複");
                Assert.AreEqual(sound.ToString().ToLowerInvariant(), path.Substring("Sfx/sfx_".Length).Replace("_", string.Empty));
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.AudioClip>(path), path);
            }

            for (int level = 1; level <= 5; level++)
            {
                string path = AmbiencePlayer.ResourcePath(level);
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.AudioClip>(path), path);
            }
        }

        [Test]
        public void Ambience_OnlyInsideLevels()
        {
            Assert.AreEqual(3, AmbiencePlayer.LevelFor(GameState.Gameplay, 3));
            Assert.AreEqual(3, AmbiencePlayer.LevelFor(GameState.Pause, 3));
            Assert.AreEqual(0, AmbiencePlayer.LevelFor(GameState.MainMenu, 3));
            Assert.AreEqual(0, AmbiencePlayer.LevelFor(GameState.LevelSelect, 3));
        }

        /// <summary>響度約和振幅的 0.6 次方成正比，所以換算後的響度要等於滑桿值（FR-7.3）。</summary>
        [Test]
        public void Volume_LoudnessIsProportionalToSlider()
        {
            Assert.AreEqual(0f, AudioManager.Gain(0f));
            foreach (float value in new[] { 0.25f, 0.5f, 0.75f, 1f })
            {
                Assert.AreEqual(value, UnityEngine.Mathf.Pow(AudioManager.Gain(value), 0.6f), 0.001f);
            }
        }
    }
}
